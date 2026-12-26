---
title: プロデュースの実装設計（週の進行・乱数・状態・API）
status: draft
updated: 2026-12-26
---

# プロデュースの実装設計（週の進行・乱数・状態・API）

[produce.md](../systems/produce.md)（ゲームの仕様）を、どう作るかを書いた実装設計書。ゲームのルール・値・局面の遷移の正は produce.md、乱数・操作の記録・保存する状態・再現・RPC と DTO の正はこのページ。2026-10-31 に produce.md の 10章と API案を移した（中身は変えていない）。

## 1. 前提 [決定]

- サーバー権威。結果の確定は常にサーバー。クライアントはシードと乱数を持たず、Shared.Domain で使用可否の判定と予測の表示までを行う。乱数が絡む結果は予測しない([ADR 0008](../decisions/0008-shared-domain-and-onion.md))(MVP の使用可否はサーバーの `LessonDto.UsableHand` を使う: [screen-design.md](screen-design.md) 6章)
- 乱数は `xoshiro256**`。`System.Random` は使わない。シードはサーバーが生成する([repository-layout.md](repository-layout.md) 10.3)
- `float` / `double` を使わない([lesson-card.md](../systems/lesson-card.md) 9.6)
- セッションは検索用の列と、状態を丸ごと入れた1列(MessagePack の `bytea`)に分け、バージョン列で楽観ロックをかける([ADR 0010](../decisions/0010-database.md)、[api-design.md](api-design.md) 3章)
- 操作の RPC は局面ごとに分ける(8章)。再送は `x-request-id` + `last_responses` に任せる([api-design.md](api-design.md) 1章、[server-foundation](server/server-foundation.md))
- 同じシードと同じ操作列で、同じ結果を再現できる(完了条件)
- 1ユーザーにつき進行中のセッションは1つ [決定。[api-design.md](api-design.md) 3章]
- 中断(アプリの終了)は期限なしで再開できる。放棄は明示の操作で、報酬なし。**開始したときとアプリのバージョン(または状態の形式のバージョン)が違えば、進行中のセッションを破棄する**(報酬なし) [決定。2026-10-28。[api-design.md](api-design.md) 5章]
- 状態の中身・乱数・操作の記録はこのページが正。セッションの検索用の列と、中断・放棄・破棄の流れは [api-design.md](api-design.md) 3.1・5章が正

以下 2〜7章は [決定]。2026-10-28 に決めた。例外は 2026-12-26 に設計した部分で、[Uta案] とする(4章のサポートイベント・スキルカードサポートの行、5.3・5.4、6.2 のサポートカードの発動と後回しにした効果)。相談・おでかけ・支給の育成pt(4章の行、5章の `CardSelect`、5.2、6.2 の行)は 2026-12-26 に実装済み。

## 2. 処理の単位: 入力待ちから入力待ちまで

- サーバーは1回の操作を受けると、**次にプレイヤーの入力が要る地点(入力待ち)まで**を1回で処理し、その状態を保存して返す。
  - 例: カードを使う → 効果の処理 → (使用数が尽きたら)ターン終了 → 次のターン開始・ドロー → 入力待ち
  - 例: 週の行動を選ぶ → サポートイベント → 行動の結果 → スキルカードの選択肢の提示 → 入力待ち
- 保存される状態は、常にどこかの入力待ち。途中再開は「最後の入力待ちから続ける」だけになり、処理の途中を保存する仕組みは要らない。
- 乱数で決まる提示内容(授業の上昇パラメータ、相談の品ぞろえ、カードの選択肢など)は、**提示する前に引いて状態に保存する**。再接続や `GetState` で引き直さない(リセマラの防止)。

## 3. 乱数ストリーム

セッションのシード(マスターシード)から、用途と場面ごとに独立したストリームを作る。

| ストリーム | キー | 使う場面 |
|---|---|---|
| `Scenario` | なし(1本) | 上級の週パターン、中級11週のイベント([produce.md](../systems/produce.md) 3.2・3.4)。どちらも今は作らない(中級の11週は支給だけ。produce.md 3.2.1) |
| `Week` | 週番号 | 特別レッスンの判定、授業の上昇パラメータと確率分岐、おでかけのイベント、相談の品ぞろえと割引、支給の育成pt、サポートイベントの発生、支給・クリア報酬・おでかけのドリンク、おでかけのチェンジの後のカード、中間試験の合格の育成アイテム |
| `Offer` | 週番号 | スキルカードの選択肢の抽選と再抽選([produce.md](../systems/produce.md) 3.5) |
| `Lesson` | 週番号 + 挑戦回数 | 山札のシャッフルと再シャッフル、不調カードの生成位置、ランダムな効果、スキルカードサポート、試験の審査ターン |

- マスターシード: 64 ビット。プロデュース開始時にサーバーが暗号用の乱数(`RandomNumberGenerator`)で生成する([repository-layout.md](repository-layout.md) 10.3)。
- ストリームの初期化: キーとマスターシードから `xoshiro256**` の状態を作る。式は [lesson-domain-types.md](lesson-domain-types.md) 4章が正(実装済み。テストベクタで守る)
- 挑戦回数は **0 始まり**(初回の挑戦が 0、再挑戦のたびに 1 増える)。レッスンは常に 0
- 1本のストリームにしない理由:
  - あるレッスンで引く回数が変わっても(ドロー効果のあるカードを足すなど)、後の週の結果がずれない。自動プレイでのバランス比較と、不具合の切り分けがしやすい
  - 試験の再挑戦は挑戦回数がキーに入るので、山札の並びが前回と変わる(並びを覚えて再挑戦する攻略を防ぐ)
  - 保存するのは、使用中のストリームの状態だけで済む
- `Offer` を `Week` から分けるのは、再抽選の回数(プレイヤーの操作で変わる)が `Week` の引く回数に混ざらないようにするため。今の順番では同じ週で `Offer` の後に `Week` を引く場面はないので、分けなくても結果は変わらないが、行動の効果を足したときに引く順番を考えなくてよいよう、分けたままにする(実装済み)

乱数の取り出し方(`Uta.Shared.Domain` に置き、同じコードで固定する):

| 操作 | 方法 |
|---|---|
| `NextInt(n)`(0 以上 n 未満) | 64 ビットの値を引き、`(2^64 − n) mod n` 未満なら引き直す(棄却法)。残りを `mod n`。偏りが出ず、64 ビットの演算だけで済む |
| 確率の判定 | 確率は万分率の整数。`NextInt(10000) < 率`。**判定する場面では、率が 0% や 100% でも1回引く**(マスタの値を変えても、引く回数が変わらないようにする) |
| 範囲 `[min, max]` | `min + NextInt(max − min + 1)` |
| 重み付きの抽選 | 重みの合計 `W` に対して `NextInt(W)`。候補はマスタの ID の昇順に並べて累積する |
| 候補から 1 つ | 候補を ID の昇順に並べ、`NextInt(候補の数)` 番目 |
| シャッフル | Fisher–Yates。末尾から、`i` 番目と `NextInt(i + 1)` 番目を入れ替える |

## 4. 乱数を引く順番

決まった順番で引く。どこで何回引いたかは、状態と操作列から一意に決まる。

**プロデュース開始時**(`Scenario`)

1. 上級なら週パターン(A / B / C)
2. 中級なら11週のイベント(今は作らない。[produce.md](../systems/produce.md) 3.2.1)

**週の開始時(提示の前)**(`Week`。前の週の処理を終えた同じ要求の中で行う)

1. 特別レッスンの判定(対象のレッスン週だけ。MVP では作らない): 歌唱 → 律動 → 表現の順に、パラメータごとの率(基本発生率+アビリティの合計)で 1 回ずつ、計 3 回引く
2. 授業: 選択肢の順に、上昇するパラメータ
3. おでかけ: イベントを 1 回(その週のグループのイベントを ID の昇順に並べて `NextInt`)
4. 相談: スキルカードを 4 枠(枠ごとに、下の「行動を選んだ後」の 4 と同じ引き方。ストリームは `Offer` ではなく `Week`)→ ドリンクを 4 枠(残っている候補から 1 つずつ。引いたものは候補から外す)→ 割引の対象を 1 回(`NextInt(品の数)`。品が 0 なら引かない)

その週に出ない行動の分は引かない。

**行動を選んだ後**(`Week`)

1. サポートイベント(行動の前。5.3): 編成の順に、`Card`・`Item` のイベントの発生判定を 1 回ずつ。起きたイベントと、未解放のイベントは判定しない
2. 行動の中の乱数。支給は育成pt(範囲の抽選を 1 回。`MinPt` = `MaxPt` でも引く)→ ドリンクの種類。おでかけの「ドリンク」はドリンクの種類。おでかけの「チェンジ」は、カードを選んだ操作の中で、後のカードを 1 回。授業の「40%で110」は作らない
3. サポートイベント(行動の後。5.3): 編成の順に、同じカードの中は `Order` の順に、`Card`・`Item` 以外のイベントを 1 回ずつ判定。レッスンでは、レッスンが終わった操作の中で、クリア報酬のドリンクの後に引く
4. スキルカードの選択肢(`Offer`): 枠の順に、レアリティを重みで引き、そのレアリティの候補から1枚を引く(カード ID の昇順に並べて `NextInt(候補の数)`)。同じ選択肢の中での重複と、除去したカードと、デッキにすでにある重複不可(lesson-card.md 14章の「重」)のカードは候補から外す。再抽選は同じストリームの続きから引く

**レッスン・試験の開始時**(`Lesson`。[lesson-card.md](../systems/lesson-card.md) 10章の L1・L2)

1. 試験なら審査ターン: 先頭のターンの判定(どの型でも 1 回。[produce.md](../systems/produce.md) 5.1)→ 最後の3ターンと先頭を除いた残りのターンをシャッフル
2. L1 の「レッスン開始時」効果の中の乱数(効果の記載順)
3. L2: 開始時手札のカードが5枚を超えるなら、そのカードの組をインスタンス ID の昇順に並べてからシャッフルして、先頭5枚を手札へ
4. L2: 残りのカード(超えた分を含む)を、カードのインスタンス ID の昇順に並べてからシャッフルし、山札にする

**ターン中**(`Lesson`。lesson-card.md 10章の順)

- T3・T5・T7・P6・E2 などの効果の中の乱数は、効果を処理する順に引く
- T4 のドローや効果のドローで山札が空になったら、その時点で捨札をシャッフルする(捨札は入った順に並べてからシャッフル)
- 山札のランダムな位置への生成は `NextInt(山札の枚数 + 1)`(0 が一番上)
- スキルカードサポート([lesson-domain-types.md](lesson-domain-types.md) 5.2): T4 の直後に、編成の順で発生判定 → 発生したら対象の手札を `NextInt(対象の枚数)` で選ぶ。対象の手札が 0 枚のターンは引かない

**レッスンの後**: クリア報酬のドリンク(`Week`)→ サポートイベント(行動の後。`Week`)→ スキルカードの選択肢(`Offer`)

**ドリンク・育成アイテム** [決定。2026-12-19。作り方は 5.1]: どれも `Week` ストリーム(その週)

1. 支給: 行動を選んだ後の 2 で、育成pt を 1 回、次にドリンクの種類を 1 回引く
2. レッスンのクリア報酬: 率の判定を 1 回 → 当たりなら種類を 1 回
3. 中間試験に合格して次の週へ進むとき: 育成アイテムの候補が 1 つ以上あれば 1 回(順位報酬のあと、次の週の提示の乱数より前)

## 5. 操作の記録

受け付けた操作だけを、受け付けた順に記録する。拒否した操作は記録しない。

| 局面 | 操作 | 引数 | 担当の RPC |
|---|---|---|---|
| 週の選択 | 行動を選ぶ | 行動の枠番号、選択肢の番号(授業・おでかけ)、パラメータ(レッスン) | `ChooseWeekActionAsync` |
| 相談中 | 交換する / 強化する / 削除する / 終える | 品の番号 / カードのインスタンス ID | `ExecuteConsultActionAsync` |
| カードを選ぶ(おでかけ) | 選ぶ / 選ばない | カードのインスタンス ID | `SelectCardAsync` |
| カードの選択肢 | 選ぶ / 再抽選 / 除去 / 受け取らない | 選択肢の番号 | `ResolveCardOfferAsync` |
| ドリンクの整理 | 捨てる | ドリンクの枠番号(0〜3。3 は受け取ろうとしたドリンク) | `DiscardDrinkAsync` |
| 終了以外の入力待ち | ドリンクを捨てる([produce.md](../systems/produce.md) 3.6 の「いつでも捨てられる」) | ドリンクの枠番号(0〜2) | `DiscardDrinkAsync` |
| 試験の結果 | 再挑戦する / しない | — | `DecideExamRetryAsync` |
| レッスン・試験 | カードを使う | カードのインスタンス ID | `ExecuteLessonActionAsync` |
| レッスン・試験 | ドリンクを使う | ドリンクの枠番号 | `ExecuteLessonActionAsync` |
| レッスン・試験 | スキップ | — | `ExecuteLessonActionAsync` |
| 終了以外 | 放棄する | — | `AbandonAsync`(操作の記録には残さない。セッションが終わるため) |

- **操作の表し方は 1 つにする** [決定。2026-11-01。ユーザーの判断]: `Uta.Shared.Domain` の操作のコマンドの型(レッスンの `LessonCommand` と同じ形で、プロデュースの局面ごとの操作を表す型)を、そのまま記録の 1 件にする。記録だけの種類の enum は作らない(コマンドの種類が下の enum `OperationKind`)。型は `ProduceCommand`(種類と引数 3 つ)で、記録 `OperationRecord` はコマンドに操作番号・週・挑戦回数・ターンを付けたもの [決定。2026-11-01。実装済み。実装計画 [2026-11-01-produce-week-progress.md](../../plans/2026-11-01-produce-week-progress.md)]。DTO(`Uta.Shared.Contracts`)からコマンドへの変換はサーバーの `Api` と `Application` だけで行い(`Api` が DTO の種類からコマンドを作り、週の行動の使わない引数の正規化は局面の情報が要るので `Application` の `ProduceCommandNormalizer` が行う。[server/produce-server.md](server/produce-server.md) 5章)、記録の保存の形(MessagePack)はサーバーの `Infrastructure` で作る
- 局面は 6章の「進行」の局面。**試験の結果**は、再挑戦が残るときの入力待ち(合否にかかわらず。[produce.md](../systems/produce.md) 5.1.1)。**ドリンクの整理**は、ドリンクを3つ持っているときに4つ目を受け取ったときの入力待ちで、4つから1つ捨てるまで先へ進まない [決定。2026-10-31]
- **MVP で受ける操作**は、週の選択・カードの選択肢(選ぶ・受け取らないだけ。再抽選・除去は残り回数 0 なので常に拒否)・試験の結果・レッスン・試験(カードを使う・ドリンクを使う・スキップ)・ドリンクの整理・ドリンクを捨てる・放棄。相談中とカードを選ぶ操作は、2026-12-26 に足した(5.2)。ドリンクの整理・使う・捨てるの作り方は 5.1 に決めた(2026-12-19。実装済み)
- 要求の局面が今の局面と違えば拒否する(`PRODUCE_UNEXPECTED_PHASE`)。例外は「ドリンクを捨てる」で、終了以外のどの入力待ちでも受ける

1件の記録: `操作番号(0 から連番)`、`操作の種類(enum)`、`週番号`、`挑戦回数`、`ターン番号`、`引数(int × 3)`。

操作の種類(enum `OperationKind`)と引数 [決定。2026-10-31]。使わない引数は 0(番号・パラメータを入れる引数で、無いときは -1):

| 値 | 名前 | 引数1 | 引数2 | 引数3 |
|---|---|---|---|---|
| 0 | `Nothing` | | | |
| 1 | `ChooseWeekAction` | 行動の枠番号 | 選択肢の番号(無いとき -1) | パラメータ(`ParamKind`。レッスン以外は、Request の `Param` を見ずに -1 を入れる) |
| 2 | `ConsultExchange` | 品の番号 | | |
| 3 | `ConsultEnhance` | カードのインスタンス ID | | |
| 4 | `ConsultRemove` | カードのインスタンス ID | | |
| 5 | `ConsultFinish` | | | |
| 6 | `OfferPick` | 選択肢の番号 | | |
| 7 | `OfferReroll` | | | |
| 8 | `OfferRemove` | 選択肢の番号 | | |
| 9 | `OfferDecline` | | | |
| 10 | `DiscardDrink` | ドリンクの枠番号 | | |
| 11 | `ExamRetry` | | | |
| 12 | `ExamNoRetry` | | | |
| 13 | `UseCard` | カードのインスタンス ID | | |
| 14 | `UseDrink` | ドリンクの枠番号 | | |
| 15 | `Skip` | | | |
| 16 | `CardSelectPick` | カードのインスタンス ID | | |
| 17 | `CardSelectDecline` | | | |

- **カードはインスタンス ID で指す**。手札の位置では指さない(表示の並びに左右されない)。インスタンス ID はセッションの中だけの連番の `int`(初期デッキは [idol-support.md](../systems/idol-support.md) 1.3 の並びで 1 から、以降は入手順。レッスンの中で生成したカードは、レッスンの間だけの番号を使う: [lesson-domain-types.md](lesson-domain-types.md) 5.3)。セッションの外には出ないので ULID にしない([repository-layout.md](repository-layout.md) 10.1 の「サーバーが発行する ID」には当たらない、という整理)
- **要求には次の操作番号を入れる**。サーバーの番号と違えば拒否し、クライアントは `GetState` で取り直す。**番号の判定はサーバーの `Api` が行う**。`Uta.Shared.Domain` の `ProduceEngine.Apply` は要求の番号を見ず、受け付けたとき次の操作番号を 1 増やして記録を足す [決定。2026-11-01。実装済み]。同じターンにカードとドリンクを続けて使うと、ターン番号だけでは古い要求と新しい要求を区別できないため([api-design.md](api-design.md) 1章にも反映)
- **古い要求の拒否は操作番号だけで行う** [決定。2026-10-31]。要求は週・ターン・挑戦回数を持たない(サーバーの状態から分かる)。エラーは `PRODUCE_STALE_OPERATION` の 1 つ
- 記録は状態の1列(6章)の中に持つ。1回のプロデュースで数百件・数 KB の見込み(推測)で、ADR 0010 の「1ターンの読み書きが1行」を変えずに済む。調査で SQL から見たくなったら、別テーブルに追記する形に移す

### 5.1 ドリンク・育成アイテムの処理 [決定。2026-12-19]

- **状態**(`ProduceState`): ドリンクの並び(ドリンク ID。0〜3 個。添字が枠番号)、受け取ろうとした 4 つ目のドリンク(無いときは 0)、育成アイテムの並び(育成アイテム ID。入手順)。試験の開始直前の状態(`ExamBackup`)も、ドリンクの並びを持つ(育成アイテムは試験の間に変わらないので持たない)。保存用の写しは 6.1
- **局面**: ドリンクの整理は `ProducePhase.DrinkOrganize` = 7
- **ドリンクを得る**: 候補(`Drink.Plan` が育成アイドルの `Idol.Plan` と同じもの、または `Plan.Free` のもの。ID の昇順)から `Week` ストリームで 1 つ引く(3章の「候補から 1 つ」)。候補が 0 なら、引かずに得ない。3 つ未満なら並びの末尾に足す。3 つなら「受け取ろうとした 4 つ目」に置く
  - 支給: ドリンクの種類を引く(`Week`)→ スキルカードの選択肢を引く(`Offer`)。支給には、ほかの処理(回復など)は無い
  - レッスンのクリア報酬(得た量がクリア目標以上): 率の判定(`Week`。`NextInt(10000) < Scenario.ClearDrinkRatePerTenThousand` なら当たり。3章の「確率の判定」。0 でも 10000 でも 1 回引く)→ 当たりなら種類を引く(`Week`)→ スキルカードの選択肢を引く(`Offer`)。レッスンの後の処理の中の位置は [produce.md](../systems/produce.md) 4.3(手順 4。局面を決めるのは、手順 5・6 の回復の後)
- **選択肢の抽選と、次の局面の決定を分ける**: `DrawOffer` は、選択肢を引いて状態に置くだけにする(0 枚でもよい)。次の局面は `ProceedAfterRewards` だけが決める。支給・授業・レッスンの後・ドリンクの整理の後が、どれもこれを呼ぶ。決め方: 4 つ目のドリンクがあれば `DrinkOrganize`、無くて選択肢が 1 枚以上なら `CardOffer`、どちらも無ければ週の終わり。スキルカードの選択肢は、`DrinkOrganize` に入る前に引いて状態に持つ(提示の前に引く。2章)
- **操作の受け方と拒否**(拒否の種類は `ProduceApplyResultKind`)

  | 操作 | 受ける局面 | 拒否 |
  |---|---|---|
  | `UseDrink`(引数 1 = 枠番号) | `Lesson`・`Exam` | ほかの局面は `UnexpectedPhase`。枠番号が 0〜(持っている数 − 1)の外は `InvalidArgument`。`LessonEngine.UseDrink` が `Accepted` 以外を返したら `InvalidArgument`(スキルカードと同じ) |
  | `DiscardDrink`(引数 1 = 枠番号) | `Finished` 以外のすべて | `Finished` は `UnexpectedPhase`。枠番号が範囲の外は `InvalidArgument`(範囲は、`DrinkOrganize` では 0〜3、ほかの局面では 0〜(持っている数 − 1)) |
  | ほかの操作 | 今までどおり | 局面が `DrinkOrganize` のときは、局面の判定で `UnexpectedPhase` になる |

  - `DiscardDrink` は、`Apply` の種類の判定(局面ごとの処理へ振り分ける前)で受けて処理する。乱数のストリームは、`DrinkOrganize` から週の終わりへ進むときだけ使う。ほかの局面では、ストリームを取らない
  - `UseDrink` は、レッスンの操作の処理の中で受ける。枠番号の範囲を先に見て、スキルカードと同じ `Lesson` ストリームを `LessonEngine.UseDrink` に渡す
  - 受け付けた操作は、操作の記録に足す。拒否した操作は記録しない
- **ドリンクを捨てる**
  - 局面が `DrinkOrganize`: 枠番号が 0〜2 なら、その枠を消して前に詰め、4 つ目を末尾に入れる。3 なら 4 つ目を消す。そのあと、次の局面を決める処理を呼ぶ(選択肢があれば `CardOffer`、無ければ週の終わり)
  - ほかの局面: その枠を消して前に詰める。局面は変えない。レッスン・試験の間は、レッスンの状態に触らない
- **ドリンクを使う**: カタログから効果を引いて `LessonEngine.UseDrink` を呼ぶ。受け付けられたら、その枠を消して前に詰める。レッスンが終わっていたら(パーフェクト)、スキルカードで終わったときと同じ処理へ進む
- **育成アイテムを持たせる**: 開始のとき、育成アイドルの固有育成アイテム(`Idol.UniqueItemId`)を並びに入れる。中間試験に合格して次の週へ進むとき、順位報酬のあとで、候補(`ProduceItem.Plan` が `Idol.Plan` と同じか `Plan.Free` で、`InExamPool` が真で、まだ持っていないもの。ID の昇順)から `Week` ストリーム(中間試験の週)で 1 つ引いて末尾に足す。候補が 0 なら引かない
- **比べる項目**: `ProduceStateComparer.Describe` に、ドリンクの並び・4 つ目・育成アイテムの並びを入れる

### 5.2 育成pt・相談・おでかけの処理 [2026-12-26 に設計・実装済み]

ルールは [produce.md](../systems/produce.md) 3.8〜3.10・10.2。マスタは [produce-tables.md](master/produce-tables.md) 2.1。

**局面と選べるもの**: `ProducePhase` に `Consult` = 8・`CardSelect` = 9、`WeekChoiceKind` に `Outing` = 5・`Consult` = 6 を足す。どちらの行動もいつも選べる(おでかけには、必ず選べる選択肢がある。相談は、入るだけなら育成pt が要らない)。

**状態**(`ProduceState`)

| 名前 | 中身 | 値がある間 |
|---|---|---|
| `ProducePt` | 育成pt | いつも |
| `OutingEventId` | その週のイベント。無ければ 0 | おでかけがある週の、週の選択から週の終わりまで |
| `OutingOptionIndex` | 選んだ選択肢の番号。無ければ -1 | 局面 `CardSelect` |
| `ConsultCards` / `ConsultDrinks` | 品のカード ID・ドリンク ID の並び(それぞれ 0〜4 個) | 相談がある週の、週の選択から週の終わりまで |
| `ConsultDiscountIndex` | 割引の品の番号。無ければ -1 | 同上 |
| `ConsultSoldIndexes` | 交換した品の番号の並び(交換した順) | 同上 |
| `InConsult` | 相談の途中か。相談に入ると真、「相談を終える」で偽 | いつも |
| `ConsultEnhanced` / `ConsultRemoved` | この相談で強化・削除を使ったか | 相談の途中 |
| `ConsultEnhanceCount` / `ConsultRemoveCount` | プロデュースの中で、相談の強化・削除を使った回数 | いつも |

- 品の番号は、カードを 0 から、ドリンクをその続きから数える(カードが 3 種なら、ドリンクは 3 から)
- `ExamBackup` は変えない。育成pt と上の値は、試験の間に変わらないため(育成アイテムと同じ)

**週の開始**(`BeginWeek`): 授業 → おでかけ → 相談の順に、その週に出る行動の分だけ引く(4章)。おでかけのグループは、週番号が `MidExam` の週より小さければ `BeforeMidExam`、大きければ `AfterMidExam`。相談のカードの候補は `OfferPool.GetCandidates` と同じで、`OfferPool.Draw` に枠の数を引数で渡せるようにして 4 を渡す。

**行動の後の処理を 1 つにする**: 10.2 の 3〜8 を `FinishAction(state, trigger, givesTroubleCard, givesOffer)` に置き、すべての行動の終わりがこれを呼ぶ。

1. `givesTroubleCard` なら不調カードをデッキに足す(5.4)
2. `trigger` のサポートアビリティ(5.3。無い行動は `SupportTrigger.Nothing`)
3. 行動の後のサポートイベント(5.3)
4. `givesOffer` なら、スキルカードの選択肢を引く(`DrawOffer`)
5. 次の局面を決める(`ProceedAfterRewards`)

| 行動 | `FinishAction` の前にすること | `trigger` | `givesOffer` |
|---|---|---|---|
| 支給 | 育成pt を引いて足す → ドリンク | `Supply` | 真 |
| 授業 | 体力を払う → パラメータ | `ClassEnd` | 選択肢の `GivesCard` |
| 休む | 回復 | `Rest` | 偽 |
| おでかけ | 下の「おでかけ」 | `OutingEnd` | 追加の効果が `CardOffer` |
| 相談 | 「相談を終える」 | `Nothing` | 偽 |
| レッスン | [produce.md](../systems/produce.md) 4.3 の 1〜6。育成pt は、クリア報酬のドリンクの前 | `Nothing` | クリアしたとき |

- 試験は `FinishAction` を通らない。中間試験の合格の育成pt は、`ConcludeExam` の順位報酬(`AddRankReward`)で `ExamRankReward.Pt` を足す(最終試験の行は 0)
- サポートカードの発動を作るまでは、2 と 3 は何もしない。`SupportTrigger` の引数も、そのときに足す
- 選択肢を引くのは、今のコードではドリンクの直後。`FinishAction` に移しても、ストリーム(`Offer`)が別なので結果は変わらない

**次の局面**(`ProceedAfterRewards`): 4 つ目のドリンクがあれば `DrinkOrganize`。無くて `InConsult` が真なら `Consult`。どちらでもなければ、今までどおり `CardOffer` か週の終わり。

**おでかけ**: 選択肢の一覧は `ProduceEngine.GetOutingOptions(state)` が返す(番号・`PtCost`・`HpRecoverPercent`・`Effect`・選べるか。`GetClassOptions` と同じ形)。選択肢が選べるのは、`PtCost` ≤ 育成pt で、追加の効果が強化・削除・チェンジなら対象のカードが 1 枚以上あるとき。

1. `PtCost` を払う → `floor(最大体力 × HpRecoverPercent / 100)` を回復する
2. `Drink` はドリンクを 1 つ得る。`CardOffer` は `givesOffer` を真にする
3. `EnhanceCard`・`RemoveCard`・`ChangeCard` は、`OutingOptionIndex` に番号を入れて、局面 `CardSelect` で止まる。「選ぶ」「選ばない」の後に `FinishAction` を呼ぶ

**対象のカード**(`ProduceEngine` の公開の関数。サーバーが DTO を作るのにも使う)

| 関数 | 対象 |
|---|---|
| `GetEnhanceableCards(state)` | 強化版があり、強化していないカード |
| `GetRemovableCards(state)` | 固有スキルカードの 1 枚を除くすべて |
| `GetChangeableCards(state)` | 固有スキルカードの 1 枚と不調カードを除き、後のカードの候補が 1 枚以上あるもの |

- どれもインスタンス ID の昇順で返す
- 固有スキルカードの 1 枚は、カード ID が `Idol.UniqueCardId` のうち、インスタンス ID が最も小さいもの。開始時のカードの ID は、後から手に入れたカードより必ず小さい
- 強化は、同じインスタンス ID のまま強化済みにする。チェンジは、元のカードをデッキから除き、後のカードを新しいインスタンス ID で最後に足す。強化済みかどうかは引き継ぐ
- 後のカードの候補は、`OfferPool.GetCandidates` のうち、元のカードとレアが同じで、カード ID が違うもの。ID の昇順に並べ、`Week` ストリームで 1 回引く

**相談**

- 値段は `ConsultSetting` の値。割引の品は `floor(値段 × (100 − DiscountPercent) / 100)`。強化・削除の費用は `EnhancePt`(`RemovePt`)`+ CostStepPt × 使った回数`
- `ProduceEngine.GetConsultItems(state)` が、品ごとの番号・種類・ID・値段・割引か・交換済みか・選べるかを返す。`GetConsultEnhanceCost(state)`・`GetConsultRemoveCost(state)` が費用を返す

| 操作 | 拒否(`InvalidArgument`) | 受けたとき |
|---|---|---|
| `ConsultExchange` | 番号が範囲の外、交換済み、育成pt が足りない | 払う → カードはデッキへ(`Unique` のカードも、品の中に同じものは無いので二重に入らない)。ドリンクは得る。4 つ目なら `DrinkOrganize` |
| `ConsultEnhance` | この相談で使った、育成pt が足りない、対象でないカード | 払う → 強化 → 回数を 1 足す |
| `ConsultRemove` | 同上 | 払う → 削除 → 回数を 1 足す |
| `ConsultFinish` | なし | `InConsult` を偽にして `FinishAction` |

- 相談の操作は局面 `Consult`、`CardSelectPick`・`CardSelectDecline` は局面 `CardSelect` だけで受ける。ほかは `UnexpectedPhase`
- `CardSelectPick` は、対象でないカードなら `InvalidArgument`
- おでかけを選ぶコマンドは `ProduceCommand.ChooseOuting(slotIndex, optionIndex)`(引数の形は授業と同じ)。相談は `ChooseOther`

### 5.3 サポートカードの発動と信頼度の処理 [Uta案。2026-12-26 に設計。未実装]

ルールは [idol-support.md](../systems/idol-support.md) 2.3.1・2.4・2.5 と [produce.md](../systems/produce.md) 6.2。マスタは [idol-support-tables.md](master/idol-support-tables.md) 2章と [produce-tables.md](master/produce-tables.md) 2.2。

**サポートアビリティ**

- 効くのは、`UnlockLevel` ≤ 開始時のレベルの行だけ。値は枠 1 と同じ `ProduceFormulas.AbilityValue`
- `InitialPt` は `Start` で育成pt に足す。`GainParam`・`RecoverHp` は `FireAbilities(state, trigger, lessonParam)` が、編成の順、`Order` の順に処理する。パラメータは `AddParam`、体力は `Heal` を通す
- `LimitPerProduce` が 1 以上の行は、発動した回数を状態に持ち、上限に届いたら発動しない
- 呼ぶ場所:

| トリガー | 呼ぶ場所 |
|---|---|
| `LessonEnd` | `FinishLesson` の、パラメータの加算の直後。`state.Hp` に `LessonResult` の体力を入れる → アビリティ → パーフェクトと仕上げの回復を `state.Hp` に足す、の順 |
| `ActiveCardGained` / `MentalCardGained` | カードを得た直後(選択肢・相談の交換・サポートイベント)。不調カード・チェンジ・初期デッキでは呼ばない |
| `CardEnhanced` / `CardRemoved` | 相談・おでかけで、強化・削除した直後 |
| `Consult` | 相談に入った直後 |
| `Supply`・`Rest`・`ClassEnd`・`OutingEnd` | `FinishAction` の 2 |
| `ExamEnd` | `ConcludeExam` の先頭(順位報酬・評価の前) |

**サポートイベント**

- 状態に、起きたイベント(サポートカード ID と `Order`)を、起きた順に持つ
- 判定する週は `WeekKind.Action` だけ。`UnlockLevel` ≤ 開始時のレベルで、まだ起きていないものを、4章の順に判定する。率は `SupportEvent.RatePerTenThousand`
- 行動の前のイベントは、選んだ行動の引数の検査がすべて通った後、行動の処理の前に行う。拒否する操作では、乱数を引かない
- `Card` はデッキに足して、獲得のアビリティを呼ぶ。`Item` は育成アイテムに足す。`Param`・`RecoverHp`・`ProducePt` は、`floor(Value × (100 + 枠 6 の値) / 100)` を足す
- `ProduceEngine.GetSupportEvents(state)` が、起きた順に、カード・`Order`・種類・量(枠 6 を掛けた後。上限で止まる前)・得たカードかアイテムの ID を返す。画面は、操作の前後の差で新しいものを見つける
- 専用スキルカード(`SupportEvent.CardId` に出てくるカード)は、`OfferPool.GetCandidates` で候補から外す。相談の品とチェンジの後のカードも、同じ関数を通るので外れる

**スキルカードサポート**: レッスン・試験を始めるときに、編成の順の `LessonSupport` を作って `LessonState` に渡す([lesson-domain-types.md](lesson-domain-types.md) 5.2)。率は `floor(段階の率 × (100 + 枠 3 の値) / 100)`。段階は、アシストが小、ほかは SSR が大、SR が中、R が小。

**信頼度と再抽選**

- `ProduceStartInput` に `TrustLevel`(1 以上)を足す。サーバーが累計から求めて渡す
- 試験の最終スコアボーナスは `floor(スコアボーナス × (100 + TrustLevel の ScoreBonusPercent) / 100)`。`ExamTurnFactory.Create` に % を渡す
- 状態に `RerollLeft` を持つ。開始時は `TrustLevel` の `RerollCount`。`OfferReroll` は、0 なら `InvalidArgument`。1 以上なら 1 減らし、`DrawOffer` をもう一度呼ぶ(`Offer` ストリームの続きから引く)。局面は `CardOffer` のまま
- `ProduceCatalog` に `GetTrustLevel(int points)`(`RequiredPoints` ≤ `points` の最大の Lv)と `MaxTrustPoints`(最後の行の `RequiredPoints`)を足す

### 5.4 不調カードで払う選択肢の処理 [Uta案。2026-12-26 に設計。未実装]

ルールは [produce.md](../systems/produce.md) 3.11。マスタは [produce-tables.md](master/produce-tables.md) 2.3。

- `FinishAction` の 1 で、`ProduceCatalog.TroubleCardId` のカードを、新しいインスタンス ID でデッキに足す。獲得のアビリティは呼ばない
- おでかけの「カードを選ぶ」では、選んでいる間はまだ不調カードが入っていないので、対象に出ない
- `GetClassOptions` と `GetOutingOptions` は、`GivesTroubleCard` も返す。選べる条件は、ほかの選択肢と同じ式でよい(`HpCost`・`PtCost` が 0)
- `GetRemovableCards` には不調カードが入る。`GetEnhanceableCards` には、強化版が無いので入らない

## 6. 保存する状態(途中再開)

状態の1列に入れるもの。検索用の列(ユーザー、状態、週、ターン、開始時のアプリのバージョン、状態の形式のバージョン、楽観ロックのバージョン)は [api-design.md](api-design.md) 3.1 のとおり。

| 区分 | 内容 |
|---|---|
| 形式 | 状態の形式のバージョン |
| 開始時の入力 | セッション ID、ユーザー ID、シナリオ、**育成アイドルとサポートカード(0〜5枚)の開始時点の性能**(育成アイドル: ID・トレーニング・覚醒。MVP は ID だけ持ち、トレーニング・覚醒は作るときに足す [決定。2026-11-01。実装済み]。サポートカード: カード ID・レベル・上限解放回数。所持IDは持たない)、開始時のプレイヤーLv(カードの `unlockLv` の絞り込みに使う。[produce.md](../systems/produce.md) 3.5。プレイヤーは経験値の累計だけを持つので、サーバーが累計から `PlayerLevelCatalog.GetLevel` で求めて渡す。[produce-server.md](server/produce-server.md) 4.1)、マスターシード。開始時の体力は最大体力と同じ |
| 乱数 | 使用中のストリームごとに、種類・キーと `xoshiro256**` の状態(64 ビット × 4)、引いた回数(調査用) |
| 進行 | 局面(週の選択 / カードの選択肢 / レッスン / 試験 / 試験の結果 / 終了。入力待ちの種類のこと)、試験の開始直前の状態(再挑戦の戻り先。[produce.md](../systems/produce.md) 5.1.1)、週番号、**挑戦回数**(今の試験の中で 0 始まり。[produce.md](../systems/produce.md) 5.1.1)、次の操作番号、その週に提示した内容(4章 で引いたもの) |
| 育成 | パラメータ3種、体力・最大体力、デッキ(インスタンス ID・カード ID・強化済みか)、次のインスタンス ID、試験の再挑戦の残り回数、中間試験の結果 |
| レッスン中だけ | `LessonState` の全部の値([lesson-domain-types.md](lesson-domain-types.md) 3章。山札の**並び順**、得たパラメータ(試験ならスコア)、ステータスと印、上昇量増加、発動予約、持続効果と残り回数、付与の順番、育成アイテムの残り回数を含む)と、試験なら審査ターンの列 |
| 記録 | 操作の記録(5章) |

- 上の表は **MVP で持つもの**。MVP の後に足すもの(形式のバージョンを上げて足す。[api-design.md](api-design.md) 3.1): ドリンク・育成アイテム・局面「ドリンクの整理」は 5.1・6.1(実装済み)。相談・おでかけ・育成pt は 5.2・6.2(実装済み)。サポートカードの発動、後回しにした効果は 6.2(未実装)。除去の残り回数と除去したカードは、除去を作るときに決める
- `Uta.Shared.Domain` が持つのは「開始時の入力」のうちプレイヤーLv と性能、「育成」「進行」「レッスン中だけ」の区分。「開始時の入力」のセッション ID・ユーザー ID(ULID)・マスターシードと「乱数」の区分は、サーバーが `Uta.Shared.Domain` の状態を包んで持つ([repository-layout.md](repository-layout.md) 6.1)
- **乱数の受け渡し** [決定。2026-10-31]: `Uta.Shared.Domain` は乱数をポート `IRandomStreamSource`(`IRandom Get(RandomStreamKey key)`。`Uta.Shared.Domain.Rng` に置く)から受け取る。ドメインは週番号・挑戦回数からキーを作って求め、サーバーがポートを実装する(マスターシードと保存済みのストリームの状態から `RandomStreams.Create` で作り、要求の終わりに状態を保存する)。ドメインはシードを持たない([ADR 0008](../decisions/0008-shared-domain-and-onion.md))。テストと再生では、マスターシードを持つテスト用の実装を渡す

- 開始時の性能を写して持つのは、プロデュース中にトレーニングなどをしても、進行中のセッションの結果を変えないため。
- `GetState` で返さないもの: マスターシード、ストリームの状態、**山札の並び順**(枚数と、インスタンス ID の昇順に並べ替えた中身だけを返す。PRD-08)、まだ提示していない乱数の結果。
- `Uta.Shared.Domain` は MessagePack に依存しない。保存の形はサーバーの `Infrastructure` で、共通の状態の型を包んで作る(ADR 0010 の「影響・リスク」、[repository-layout.md](repository-layout.md) 6.1)。
- **区分の持ち主** [決定。2026-11-01。ユーザーの判断]: 「記録」(操作の記録)と「開始時の入力」のシナリオ ID も `Uta.Shared.Domain` の状態に入れる(再生の入力になるため)。サーバーだけが持つのは「形式」(状態の形式のバージョン)、セッション ID・ユーザー ID・マスターシード、「乱数」の区分
- **`ProduceSnapshot` は順 6(サーバーのプロデュース)の計画で作る** [決定。2026-11-01。ユーザーの判断]。`LessonState` の持続効果は `EffectDef`(参照)を持つため、平らにするには「由来のカード ID・面・効果の位置」で持つ設計が要る(6.1)。順 4(週の進行)の `ProduceState` は、保存の形を持たず、メモリの上の状態と再生(7章)だけを受け持つ
- **状態の写しは平らなスナップショット 1 つ** [決定。2026-11-01。ユーザーの判断]: `Uta.Shared.Domain` に、状態を保存・復元するための平らな型(`ProduceSnapshot`。値と配列だけを持ち、参照を持たない)を 1 つ置き、状態からの作成と状態への復元をドメインに書く。**サーバーの保存の形(MessagePack)はこのスナップショットから作る**。DTO は、復元した `ProduceState` とエンジンの表示用の関数(`GetWeekChoices`・`GetClassOptions`)から作る [決定。2026-11-03。ユーザーの判断。「DTO もスナップショットから」としていたのを直した。選べる印と NPC のスコアは `ProduceState` から計算する値で、スナップショットに入れると表示用の値で膨らむため]。手書きの変換の漏れは、「状態 → スナップショット → 状態」の往復が同じになることを `Uta.Shared.Domain` の単体テストで、「スナップショット → 保存 → 復元」の往復をサーバーのテストで見つける(比べ方は 7章)

### 6.1 `ProduceSnapshot` の形 [決定。2026-11-03]

置き場は `shared/Uta.Shared.Domain/Produce/` の `ProduceSnapshot.cs` と `LessonSnapshot.cs`(C# 9)。型は次の 11 個。どれも `public sealed class` で、`{ get; set; }` のプロパティだけを持ち(配列は空の配列で初期化)、ロジックは持たない(`From` / `ToState` を除く)。enum は Domain の enum のまま持つ(保存のときに `int` にする)。

| 型 | 中身(プロパティの宣言順) |
|---|---|
| `SupportCardSnapshot` | `CardId`、`Level`、`LimitBreak`(`SupportCardInput` と同じ) |
| `CardInstanceSnapshot` | `InstanceId`、`CardId`、`Enhanced` |
| `ExamReportSnapshot` | `Kind`(`ExamKind`)、`Attempt`、`Score`、`Rank`、`NpcScores`(`int[]`)、`Passed` |
| `ExamBackupSnapshot` | `Parameters`(`int[3]`)、`Hp`、`Deck`(`CardInstanceSnapshot[]`)、`NextInstanceId`、`Drinks`(`int[]`) |
| `ProduceResultSnapshot` | `ResultKind`(`ExamResultKind`)、`EvaluationValue`、`Rank`(`ProduceRank`)、`FinalScore`、`FinalRank` |
| `OperationSnapshot` | `Number`、`Kind`(`OperationKind`)、`Arg1`、`Arg2`、`Arg3`、`Week`、`Attempt`、`Turn` |
| `ParamBonusSnapshot` | `Percent`、`RemainingTurns`、`SkipNextDecrement` |
| `LessonItemSnapshot` | `ItemId`、`RemainingCount` |
| `PersistentSnapshot` | `OriginKind`(`PersistentOriginKind`: `Nothing` = 0・`Card` = 1・`Drink` = 2)、`OriginId`、`Enhanced`(強化版の面か。ドリンクでは偽)、`EffectIndex`(由来の定義の `Effects` の中の位置)、`RemainingTurns`、`RemainingCount`、`GrantOrder`(`long`)、`SkipNextDecrement`。持続効果の中身(`Trigger`・`Effects`)は、由来の定義(カードの面、またはドリンク)の `Effects[EffectIndex]`(`Op` が `AddPersistent`)の `Trigger` と `Children` から復元する |
| `LessonSnapshot` | `Kind`(`LessonKind`)、`TargetParam`(`ParamKind`)、`MaxTurns`、`ClearTarget`、`PerfectTarget`、`ExamTurnParams`(`ParamKind[]`。試験のときだけ。レッスンは空)、`ExamTurnScoreBonusPercents`(`int[]`。同じ長さ)、`ExamEarlyEndScore`、`Deck`(`CardInstanceSnapshot[]`。`LessonState.Deck` の並びのまま)、`DrawPile` / `Hand` / `Discard` / `Exiled`(`int[]`。インスタンス ID。並びのまま)、`StatusValues`(`int[]`、長さ `StatusSet.KindCount`)、`StatusSkipNextDecrement`(`bool[]`、同じ長さ)、`ParamBonuses`(`ParamBonusSnapshot[]`)、`Persistents`(`PersistentSnapshot[]`)、`LessonEnhanced`(`int[]`、昇順)、`Items`(`LessonItemSnapshot[]`、入手順)、`Turn`、`Phase`(`LessonPhase`)、`Hp`、`MaxHp`、`Shield`、`UsesLeft`、`ParamGained`、`NextGrantOrder`(`long`) |
| `ProduceSnapshot` | `ScenarioId`、`IdolId`、`PlayerLevel`、`SupportCards`(`SupportCardSnapshot[]`)、`Phase`(`ProducePhase`)、`Week`、`Attempt`、`NextOperationNumber`、`NextInstanceId`、`Hp`、`MaxHp`、`ExamRetryLeft`、`Parameters`(`int[3]`)、`BonusPerThousand`(`int[3]`)、`Deck`(`CardInstanceSnapshot[]`)、`ClassOptionParams`(`int[]`)、`OfferCards`(`int[]`)、`Drinks`(`int[]`)、`PendingDrinkId`、`ProduceItems`(`int[]`)、`Lesson`(`LessonSnapshot`。無ければ `null`)、`ExamBackup`(無ければ `null`)、`LastExam`(`ExamReportSnapshot`。無ければ `null`)、`MidExam`(同)、`Result`(`ProduceResultSnapshot`。無ければ `null`)、`Operations`(`OperationSnapshot[]`) |

- 作成と復元: `ProduceSnapshot.From(ProduceState state, ProduceCatalog catalog)` と `ProduceSnapshot.ToState(ProduceCatalog catalog)`。`LessonSnapshot` にも同じ形の `From(LessonState, ProduceCatalog)` と `ToState(ProduceCatalog)` を置く(持続効果の往復を、`ProduceState` を作らずにテストするため)。`ProduceState` のコンストラクタと `internal` のセッターを使うので、同じアセンブリに置く
- **持続効果の由来の見つけ方**: `LessonState` の `PersistentEffect` は由来を持たないが、`Effects` は、カードかドリンクの定義の `AddPersistent` 効果の `Children` と**同じ参照**である。`From` はカード ID の昇順に通常版 → 強化版の順で面を見て、次にドリンク ID の昇順にドリンクを見て、`Op` が `AddPersistent` で `ReferenceEquals(効果.Children, persistent.Effects)` になる最初の効果を選び、`(OriginKind, OriginId, Enhanced, EffectIndex)` にする。どれにも当たらなければ `InvalidOperationException`。`Lesson` の型は変えない。同じ `Children` を通常版と強化版が共有していても、どちらを選んでも復元後の動きは同じ
- **発動予約(`ScheduledEffect`)は、今は持たない**: `ScheduleEffect` はまだ処理されない(`EffectExecutor` が対応していない)ので、常に空。`From` は 1 件でもあれば `NotSupportedException`。処理を足すときの形は 6.2
- 復元の検査: 配列の長さ・`null`・カード定義に無い位置など、復元できない値は `ArgumentException`(メッセージに項目名)。値の妥当性(体力が範囲内など)は、`ProduceState`・`LessonState` のコンストラクタの検査に任せる
- 乱数(マスターシード・ストリームの状態)、状態の形式のバージョン、セッション ID、ユーザー ID はスナップショットに入れない(サーバーの保存の形が持つ。[server/produce-server.md](server/produce-server.md))

### 6.2 スナップショットに足すもの [Uta案。2026-12-26 に設計。相談・おでかけの行は同日に実装済み。ほかは未実装]

プロパティは、それぞれの型の最後に足す。サーバーの Blob も、最後のキーに足す。`ProduceStateComparer.Describe` にも同じ項目を足す。

| 作る機能 | 型 | 足すプロパティ |
|---|---|---|
| 相談・おでかけ(5.2) | `ProduceSnapshot` | `ProducePt`、`OutingEventId`、`OutingOptionIndex`、`ConsultCards`(`int[]`)、`ConsultDrinks`(`int[]`)、`ConsultDiscountIndex`、`ConsultSoldIndexes`(`int[]`)、`InConsult`、`ConsultEnhanced`、`ConsultRemoved`、`ConsultEnhanceCount`、`ConsultRemoveCount` |
| サポートカードの発動(5.3) | `ProduceSnapshot` | `TrustLevel`、`RerollLeft`、`SupportEvents`(`SupportEventSnapshot[]`: `SupportCardId`・`Order`)、`AbilityUses`(`AbilityUseSnapshot[]`: `SupportCardId`・`Order`・`Count`。回数の制限がある行だけ) |
| | `LessonSnapshot` | `Supports`(`LessonSupportSnapshot[]`: `SupportCardId`・`Param`・`RatePerTenThousand`)、`SupportedCardId`、`SupportedInstanceId` |
| 後回しにした効果([lesson-domain-types.md](lesson-domain-types.md) 5.3) | `LessonSnapshot` | `RepeatNext`、`ExtraTurns`、`StatusPercents`(`StatusPercentSnapshot[]`: `Status`・`Percent`・`RemainingTurns`・`SkipNextDecrement`)、`Scheduled`(`ScheduledSnapshot[]`: `OriginKind`・`OriginId`・`Enhanced`・`EffectIndex`・`RemainingTurns`・`GrantOrder`) |
| | `PersistentSnapshot` | `GrantTurn` |

- 発動予約の由来は、持続効果と同じ見つけ方にする(`Op` が `ScheduleEffect` で、`Children` が同じ参照の最初の効果)。持続効果の `Interval` は、由来の定義の `Value` から復元する
- 6.1 の「発動予約は持たない」と、`From` の `NotSupportedException` は、このとき消す

## 7. 再現の確かめ方

- 「開始時の入力+操作の記録」を最初から再生すると、保存した状態と一致する。これを `Uta.Shared.Domain` の単体テストで確かめる([lesson-phases.md](lesson-phases.md) 8章、repository-layout.md 10.4)。
- 再生した状態の比べ方 [決定。2026-10-31]: `Uta.Shared.Domain` の単体テストでは、再生した状態と比べる状態が両方メモリにあるので、**値を項目ごとに比べる**(`Uta.Shared.Domain` の `LessonStateComparer` に、全部の値を比べる関数を置く)。**状態のハッシュは作らない**。IL2CPP との一致の確認([lesson-phases.md](lesson-phases.md) 8章)も、実機で再生した状態と、.NET で再生した状態の値を項目ごとに比べる(.NET の側の値はテストの期待値として持つ)。状態の比べ方の正はこの節
- **マスタの版・ルールの版は、アプリのバージョンと同じ**とする [決定。2026-10-31]。マスタ(サーバーの値を含む)やルールを変えたら、アプリのバージョンを上げる([repository-layout.md](repository-layout.md) 10.5)。再現を保証するのは、開始時と `app_version` が同じ場合だけ。違えばセッションは破棄される(1章)

## 8. API案 [決定。2026-10-31／型の名前は実装時に変えてよい]

RPC の分け方は [api-design.md](api-design.md) 1章が正。**局面ごとに RPC を1つ**にし、同じ局面の操作は Request の「操作の種類」(enum)で分ける。1つの汎用の「操作」RPC に全部の引数を詰めないのは、DTO の型で局面と引数の組み合わせを縛り、使わない引数が混ざらないようにするため。

```csharp
// shared/Uta.Shared.Contracts に置く。MVP で宣言するもの
public interface IProduceService : IService<IProduceService>
{
    UnaryResult<ProduceStateResponse> StartAsync(StartProduceRequest request);
    UnaryResult<ProduceStateResponse> ChooseWeekActionAsync(ChooseWeekActionRequest request);
    UnaryResult<ProduceStateResponse> ResolveCardOfferAsync(ResolveCardOfferRequest request);
    UnaryResult<ProduceStateResponse> DiscardDrinkAsync(DiscardDrinkRequest request);
    UnaryResult<ProduceStateResponse> DecideExamRetryAsync(DecideExamRetryRequest request);
    UnaryResult<ProduceStateResponse> ExecuteLessonActionAsync(ExecuteLessonActionRequest request);
    UnaryResult<ProduceStateResponse> ExecuteConsultActionAsync(ExecuteConsultActionRequest request);
    UnaryResult<ProduceStateResponse> SelectCardAsync(SelectCardRequest request);
    UnaryResult<ProduceStateResponse> GetStateAsync();      // 再開用。[NoSideEffects]
    UnaryResult<ProduceResultResponse> AbandonAsync();      // 進行中のセッションは1つなので引数なし
}
```

- 相談・おでかけなどで足す Response の項目の型とキーは、[produce-server.md](server/produce-server.md) 6.1 が正。下の Response の表には、作ったものを書く
- まだ宣言しない(作るときに足す): `GetRentalCandidatesAsync`。宣言するとサーバーで実装が要るため。RPC は後から足しても、ほかの RPC に影響しない(api-design.md 1章)

Request のフィールド。操作の RPC はすべて、先頭に `OperationNumber` を持つ:

| フィールド | 型 | 内容 |
|---|---|---|
| `OperationNumber` | `int` | 次の操作番号(5章)。サーバーと違えば拒否 |

| Request | フィールド(`OperationNumber` の後) |
|---|---|
| `StartProduceRequest` | `IdolMasterId`(`int`)、`SupportCardUniqueIds`(`string[]`、所持ID 0〜5 個を枠の順に。[idol-support.md](../systems/idol-support.md) 2.1・2.2.1)、`RentalCandidateMasterId`(`int`。MVP は 0＝なし)、`ScenarioMasterId`(`int`。難易度はシナリオが持つ)。`OperationNumber` は持たない |
| `ChooseWeekActionRequest` | `SlotIndex`(`int`)、`OptionIndex`(`int`。無いとき -1)、`Param`(`ParamKind`。レッスン以外は無視) |
| `SelectCardRequest` | `CardInstanceId`(`int`。0 は「選ばない」。インスタンス ID は 1 から) |
| `ExecuteConsultActionRequest` | `Kind`(enum `ConsultActionKind`: `Exchange` / `Enhance` / `Remove` / `Finish`)、`ItemIndex`(`int`。`Exchange` のみ)、`CardInstanceId`(`int`。`Enhance` / `Remove` のみ) |
| `ResolveCardOfferRequest` | `Kind`(enum `CardOfferActionKind`: `Pick` / `Reroll` / `Remove` / `Decline`)、`OfferIndex`(`int`。`Pick` / `Remove` のみ) |
| `DiscardDrinkRequest` | `SlotIndex`(`int`) |
| `DecideExamRetryRequest` | `Retry`(`bool`) |
| `ExecuteLessonActionRequest` | `Kind`(enum `LessonActionKind`: `UseCard` / `UseDrink` / `Skip`)、`CardInstanceId`(`int`。`UseCard` のみ)、`DrinkSlotIndex`(`int`。`UseDrink` のみ) |

- 使わないフィールドは 0(`OptionIndex` は -1)を送り、サーバーは見ない
- Response [決定。2026-10-31]: `ProduceResultResponse` は `produce_results` の行(終わり方・試験の結果・評価値・ランク・付与した報酬)。`ProduceStateResponse` のフィールド(6章 の「`GetState` で返さないもの」を除いた状態):

| フィールド | 型 | 内容・いつ入るか |
|---|---|---|
| `OperationNumber` | `int` | 次の操作番号 |
| `Phase` | enum `ProducePhase` | `Nothing` / `WeekSelect` / `CardOffer` / `Lesson` / `Exam` / `ExamResult` / `Finished` / `DrinkOrganize` / `Consult` / `CardSelect` |
| `Week` | `int` | 週番号 |
| `Singing` / `Rhythm` / `Expression` | `int` | パラメータ |
| `Hp` / `MaxHp` | `int` | 体力(レッスン・試験の間は `LessonState` の値。[produce.md](../systems/produce.md) 4.3) |
| `Deck` | 配列 | インスタンス ID・カード ID・強化済みか |
| `ExamRetryLeft` | `int` | 再挑戦の残り回数 |
| `WeekActions` | 配列 | 週の選択のとき: 枠ごとの行動の種類。休むは最後の枠(選べないときは選べない印) |
| `ClassOptions` | 配列 | 授業の週のとき: 選択肢ごとの `HpCost`・上がるパラメータ・`ParamGain` |
| `CardChoiceMasterIds` | `int[]` | カードの選択肢のとき: カード ID(枠の順) |
| `DrinkMasterIds` | `int[]` | 持っているドリンクのマスタ ID(枠の順) |
| `PendingDrinkMasterId` | `int` | ドリンクの整理のとき: 4 つ目のドリンクのマスタ ID。無ければ 0 |
| `ProduceItemMasterIds` | `int[]` | 持っている育成アイテムのマスタ ID(入手順) |
| `ProducePt` | `int` | 育成pt |
| `Outing` | 型 | 週の選択で、おでかけがある週のとき: イベントのマスタ ID と選択肢。無ければ `null` |
| `Consult` | 型 | 相談のとき: 品、強化・削除の費用と使ったか、対象のカード。無ければ `null` |
| `CardSelect` | 型 | カードを選ぶとき: 効果と、選べるカードのインスタンス ID。無ければ `null` |
| `Lesson` | 型 | レッスン・試験のとき: [lesson-domain-types.md](lesson-domain-types.md) 3章の `LessonState` から山札の並びを除いたもの(手札のインスタンス ID、山札・捨札・除外の中身は ID の昇順)と、試験なら審査ターンの列・スコア・NPC のスコア |
| `ExamResult` | 型 | 試験が終わった操作のレスポンスに入れる: スコア・順位・NPC のスコア・合否。再挑戦が残らず局面「試験の結果」を飛ばしたときも入れる(画面は結果を出してから次の局面に進む。入力は待たない) [2026-11-01] |
| `Result` | `ProduceResultResponse` | 終了の局面に入った操作のレスポンスだけ(ほかは空) |

- 進行中のセッションが無いとき(一度も始めていない・終わった・破棄した・`app_version` か `state_version` が違う)、`GetState` はエラーにせず、`Phase` が `Nothing` で、ほかの項目が空のレスポンスを返す。`PRODUCE_NOT_IN_PROGRESS` を返すのは操作の RPC と `AbandonAsync` だけ [決定。2026-10-31。ユーザーの判断]。結果は終了の局面に入った操作のレスポンスだけで返す。そのレスポンスを受け取る前にアプリが落ちたら、結果の画面は出さずにホームに戻る(報酬は付与済みで、ホームの所持品に反映されている)
- エラーの一覧は [api-design.md](api-design.md) 2章が正。このページの操作で返すのは `PRODUCE_STALE_OPERATION`(操作番号が違う)、`PRODUCE_UNEXPECTED_PHASE`(局面が違う)、`PRODUCE_INVALID_ARGUMENT`(範囲外の番号・ID、使えない操作、`RentalCandidateMasterId` が 0 でない)、`PRODUCE_NOT_IN_PROGRESS`、`PRODUCE_INVALID_FORMATION`(idol-support.md 2.1)、`PRODUCE_ALREADY_IN_PROGRESS`、`PRODUCE_SESSION_DISCARDED`(api-design.md 5章)
- **楽観ロックに失敗したとき**(保存の `UPDATE ... WHERE version = @v` が 0 行) [決定。2026-11-01。ユーザーの判断]: `PRODUCE_STALE_OPERATION` を返す。同じプレイヤーの要求は基盤で直列になるので([api-design.md](api-design.md) 3章)ふつうは起きないが、起きたらクライアントは `GetState` で取り直す(操作番号の食い違いと同じ扱い)

## 未決事項

- 5.2〜5.4・6.2 と 4章の対応する行は、仕様の規則([produce.md](../systems/produce.md)・[idol-support.md](../systems/idol-support.md)・[lesson-card.md](../systems/lesson-card.md)。2026-12-26 にユーザーが了承)を前提にする

## 実装メモ

2026-11-01 に順 4(`Uta.Shared.Domain` の週の進行)を実装した([計画](../../plans/2026-11-01-produce-week-progress.md))。`shared/Uta.Shared.Domain/Produce/`、テストは `shared/Uta.Shared.Domain.Tests/Produce/`。

- 型: `ProduceEngine`(`Start`・`Apply`・`GetWeekChoices`・`GetClassOptions`・`CanUse`)、`ProduceState`、`ProduceCommand`/`OperationRecord`、`ProduceStartInput`、`ProduceCatalog`(マスタの行の型 `ProduceRows` から `Create`。検査は構造と、計算が壊れる列だけ。値の妥当性は masterdata の `IValidatable`)、`OfferPool`(選択肢の候補と抽選)、`ExamTurnFactory`(審査ターンの列)、`ProduceFormulas`(加算・回復・配分・スコアボーナス・NPC・順位・評価)、`FormationValidator`(編成の検証 5・6。プランの適合の `IsPlanCompatible` はクライアントの所持一覧・編成の表示も使う)、`ProduceStateComparer`(状態の比較)
- 5章の操作の表し方(`ProduceCommand` ＋ `OperationRecord`)、操作番号の判定は `Api`、`ProduceStartInput` は育成アイドルの ID だけ、は実装したとおりで確定とする
- `IRandomStreamSource` の契約: 同じ `ProduceState` に対して、要求をまたいでも同じキーには前の続きから引けるストリームを返す。`Apply` は拒否する要求でも `Get` を呼ぶことがある(レッスン・試験中の操作。引かずに拒否する)。サーバーは、受け付けた要求のあとだけストリームの状態を保存する
- `Attempt` は Exam / ExamResult の間だけ意味を持ち、試験を出ると 0 に戻る。直近の試験の挑戦回数は `LastExam.Attempt`
- `Apply` は、レッスン・試験の `LessonApplyResultKind` の拒否(手札にない・使用数なし・条件を満たさない)をすべて `InvalidArgument` にまとめる。ドリンクの枠番号が範囲の外のときも、`ProduceEngine` が `InvalidArgument` を返す。引数は正規形(使わない引数は 0 / -1)かを検査せず、受け付けた値をそのまま記録に残す。正規化はサーバー(`Application` の `ProduceCommandNormalizer`)の責務
- 処理の途中で例外が出たときの `ProduceState` は不定。サーバーは保存せず、保存済みの状態から取り直す
- テストのマスタは `masterdata/csv/` を直接読む(`TestProduceMaster`)。バランス調整で値を変えたら、期待値のテストも直す
- マスタ・乱数の参照で、タプルをキーにした辞書を使わない(IL2CPP の AOT でリフレクション依存の比較子を避けるため。`long` のキーにした)
- 未確認: Unity(IL2CPP)でのコンパイルと再生。`ProduceCatalog.Create`・プロデュースの再生は `SharedDomainReplay` の確認に**含めない**(2026-11-16。ユーザーの判断。MVP の後。テストのマスタ `TestProduceMaster` が `masterdata/csv/` をディスクから読むので、実機に持ち込む仕組みが別に要るため。[build-ci.md](build-ci.md) 5.2)
- 2026-11-03 に順 6 で `ProduceSnapshot`(6.1)を実装した([計画](../../plans/2026-11-03-produce-snapshot.md))。サーバーでの使い方は [server/produce-server.md](server/produce-server.md)
