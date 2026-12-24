---
title: レッスンの実装フェーズ
status: draft
updated: 2026-12-24
---

# レッスンの実装フェーズ

[lesson-card.md](../systems/lesson-card.md)（レッスンのゲームの仕様）を、どの順番で、どのコードを変えて作るかを書いた実装設計書。カード・効果・計算式・ターン処理順の正は lesson-card.md、実装の順番・フェーズごとに変えるコード・テストの置き場・完了条件の正はこのページ。2026-10-31 に lesson-card.md の 15章を移した（中身は変えていない）。型は [lesson-domain-types.md](lesson-domain-types.md)、enum は [lesson-enums.md](lesson-enums.md)。

仕組みは最初から全ステータス分を用意し、カードとして動かす範囲を段階的に広げる。順番: 好印象 → 元気 → 好調 → 集中 → 試験 → 育成アイテム・ドリンク。この章は範囲の定義だけを書き、進み具合は実装メモと `uta_docs/plans/` に書く(フェーズ 0〜4・6 は実装済み。フェーズ 5 は一部を実装済みで、範囲と作り方は 6章。[2026-11-01-shared-lesson-phases.md](../../plans/2026-11-01-shared-lesson-phases.md))。

**先に入れるものと後で足すものの基準** [決定。2026-10-31]: enum の値・ステータスの入れ物・式の項は、参考作品の構造で形が決まっているものを先に全部入れる(集中強化・好印象強化・低下状態無効・パラメータ上昇量増加・発動予約を含む)。カードに置いて動かすのはフェーズごと。式の形が決まっていないもの(低下状態の追加の項。[lesson-card.md](../systems/lesson-card.md) 8章)と、細則の多いプリミティブ([lesson-card.md](../systems/lesson-card.md) 7.6)だけは、使うカードを採用するときに足す

**順番の前提**: フェーズ 2 に入る前に、enum の名前を変える実装計画([2026-10-31-lesson-enums-rename.md](../../plans/2026-10-31-lesson-enums-rename.md))を終える。1章 以降の表は新しい名前で書いている

## 1. フェーズ0: 共通基盤(フェーズ1と同時)

- カード定義の読み込み。全プリミティブ・コスト・条件をスキーマ上は定義しておく
- ゾーンと移動、ターン処理順の全ステップ
- [lesson-card.md](../systems/lesson-card.md) 8章の全ステータスの入れ物と、[lesson-card.md](../systems/lesson-card.md) 11章の数え方
- [lesson-card.md](../systems/lesson-card.md) 9.2 のパイプライン(未実装の項は「倍率1・加算0」で通す)
- 決定的な乱数、固定小数点の数値型

[決定] 未実装のプリミティブを使うカードは、マスタ読み込み時にエラーにする。

**MVP の 36 枚が使わない `Op` は、どのフェーズにも入れない** [決定。2026-11-01。ユーザーの判断]: `AddParamBonus`・`AddStatusPercent`・`ReplaceHand`・`EnhanceHand`・`CreateCard`・`ScheduleEffect`・`EveryNTurns`。enum には定義しておき([lesson-enums.md](lesson-enums.md) のフェーズの列は「採用時」)、そのカード・アイテムを採用するときに仕様を確かめて実装する。[lesson-card.md](../systems/lesson-card.md) 1章の「含める」(発動予約・レッスン中強化など)は仕様の範囲で、実装の時期は採用のときにするフェーズを進めるときは、`CardDefinitionValidator` の対応する `Op` の一覧に足す。

**フェーズごとに変えるコード** [決定。2026-10-31]: 仕組み(全コスト・全条件・全ステータスと [lesson-card.md](../systems/lesson-card.md) 11章の数え方、`GainParam` の連撃と倍率)はフェーズ 1 で先に入れた。以降のフェーズで変えるのは次だけ。

| フェーズ | 変えるコード |
|---|---|
| 2 | `EffectExecutor` に `GainParamByShield`・`GainParamByMotivation`・`ScaleShield`・`SetShield`・`AddFixedShield`・`RecoverHp` を足し、`CardDefinitionValidator` の対応する一覧に足す。`StatusSet.Add` に低下状態無効の打ち消しを足す(ルールは [lesson-card.md](../systems/lesson-card.md) 8章「低下状態」。付与しようとした量が 1 以上のときだけ見る)。`CardDefinitionValidator` に [lesson-card.md](../systems/lesson-card.md) 10章の L1 の検査を足す |
| 3・4 | カード定義とテストを足すだけ |
| 5 | 6章 |
| 6 | 試験(7章) |

**テストのカードの置き場** [決定。2026-10-31。置き場を `shared/Uta.Shared.Domain.Testing/Lesson/` へ移すと 2026-11-16 に決めた（名前空間は `Uta.Shared.Domain.Tests.Lesson` のまま。[build-ci.md](build-ci.md) 5.2）]: テストのカード定義は `shared/Uta.Shared.Domain.Tests/Lesson/` に、フェーズごとに `Phase<N>Cards` を足す。カードを組み立てる補助(今の `Phase1Cards` の `private` な補助メソッド)は、共通の静的クラス `TestCards` に移し、開始時手札(`startInHand`)も渡せるようにする。全フェーズのカードをまとめて返す `ICardCatalog` の実装 `TestCardCatalog` を 1 つ作り、テストはそれを使う。カード ID は [lesson-card.md](../systems/lesson-card.md) 14章の番号から機械的に振る: マスタの `CardId`(`masterdata/csv/card.csv`)と同じ値にする [決定。2026-11-01。ユーザーの判断。それまでは L = 10 + 番号、S = 30 + 番号]: F は番号そのまま(F01 = 1)、S は 100 + 番号(S01 = 101)、L は 200 + 番号(L01 = 201)。テストだけで使う合成カードは 900 以上。(採番の規則としては定めない。[lesson-card.md](../systems/lesson-card.md) 3.2)。マスタができたら、テストのカードとマスタの値が一致することを確かめるテストを 1 本置く。テストとマスタの二重の定義は暫定。一致テストは 2026-11-01 に `server/Uta.Server.Tests/MasterData/TestCardsMatchMasterTests.cs` に置いた（`UnlockLv` は比べない）。二重の定義をなくすかは未決。`TestCards`・`TestCardCatalog` のシグネチャは [2026-11-01-shared-lesson-phases.md](../../plans/2026-11-01-shared-lesson-phases.md) 3.1 で決め、実装した。テストの ID は 2026-11-01 にマスタの値に合わせた(一致テストは別の計画で作る)

**カードのない op の確かめ方** [決定。2026-10-31]: 初期カードセットで使われない op・コスト(`AddFixedShield`・`RecoverHp`・`SetShield`、消費体力増加の付与、好調・絶好調・集中のコストなど)は、テストだけの合成カード(ID 900 以上)で op ごとに単体テストする。F08(不調カード)と `CreateCard` はどのフェーズにも入れない(後回し)。

## 2. フェーズ1: 好印象(理論)

| 区分 | 範囲 |
|---|---|
| ステータス | 好印象、元気(肩代わりのみ)、消費体力減少、消費体力削減、使用数追加 |
| プリミティブ | GainParam、GainParamByImpression、AddShield、AddStatus、DrawCards、AddCardUses、AddPersistent(トリガーは `EveryNTurns` を除く全部。カードで使うのは使用時) |
| コスト | 全種類(仕組みが同じなので先に入れた。カードで使うのは consume、hpDirect) |
| カード | F01〜F06、L01、L02、L04、L07、L10、L14、L15 |

## 3. フェーズ2: 元気(理論)

| 区分 | 追加する範囲 |
|---|---|
| ステータス | やる気、元気増加無効、消費体力増加 |
| プリミティブ | GainParamByShield、GainParamByMotivation、ScaleShield、SetShield、AddFixedShield、RecoverHp |
| カード | F07、L03、L05、L06、L08、L09、L11、L12、L13 |

## 4. フェーズ3: 好調(感性)

| 区分 | 追加する範囲 |
|---|---|
| ステータス | 好調、絶好調 |
| プリミティブ | GainParam の goodScale |
| コスト | goodConditionTurns、excellentTurns |
| カード | S01、S04、S06、S07、S11 |

## 5. フェーズ4: 集中(感性)

| 区分 | 追加する範囲 |
|---|---|
| ステータス | 集中 |
| プリミティブ | GainParam の hits、focusScale |
| コスト | focus |
| カード | S02、S03、S05、S08、S09、S10、S12、S13、S14 |

好調×集中の組み合わせで [lesson-card.md](../systems/lesson-card.md) 9.2 の式全体を検証して完了とする。

フェーズ 3・4 の「コスト」の行(好調・絶好調・集中のコスト)は、フェーズ 1 で実装済み。使うカードがないので、合成カードで確かめる(1章)。

## 6. フェーズ5: 育成アイテム・ドリンク

| 区分 | 範囲 |
|---|---|
| ドリンク | ルールは [produce.md](../systems/produce.md) 3.6 |
| 育成アイテム | ルールは [produce.md](../systems/produce.md) 3.7 |

- MVP では作らない([game-spec.md](../overview/game-spec.md))。上級の次に作る [決定。2026-12-19。ユーザーの判断]
- この章は、ドリンク・育成アイテムの作り方の正 [決定。2026-12-19。6.1〜6.4 は実装済み([1 本目](../../plans/2026-12-24-drink-item-domain.md)・[2 本目](../../plans/2026-12-24-drink-item-produce.md))。6.5 の実装はまだ。型・メソッドの名前は、実装計画でコードを読んで変えてよい]。ルール(処理順・回数の数え方・入手)は produce.md 3.6・3.7、マスタの表は [produce-tables.md](master/produce-tables.md)。実装したら、[lesson-domain-types.md](lesson-domain-types.md)・[produce-domain.md](produce-domain.md)・[api-design.md](api-design.md)・[produce-server.md](server/produce-server.md) の該当の節を、この章から移して直す

### 6.1 定義の型とカタログ(`Uta.Shared.Domain`)

- ドリンクと育成アイテムの定義は `Uta.Shared.Domain.Produce` に置く: `DrinkDefinition`(ID・プラン・効果の並び)、`ProduceItemDefinition`(ID・プラン・トリガー・発動条件の並び・効果の並び・レッスン内の回数・中間試験の抽選に入るか)。読み口は `ProduceCatalog`(ドリンクを 1 つ・育成アイテムを 1 つ引く、ID の一覧)
- 効果の並びは、スキルカードと同じ `EffectDef`・`ConditionDef`。マスタの `Effect`・`Condition` のグループから組み立てる。組み立ては、いま `CardCatalog` の中に閉じている処理を切り出して、`CardCatalog.Create` と `ProduceCatalog.Create` で共用する(同じ処理を 2 つ書かない)
- **行の渡し方**: `ProduceMasterRows` に、効果・条件の行(スキルカードと同じ `EffectRow`・`ConditionRow`)と、ドリンク・育成アイテムの行を足す。サーバーの `ProduceCatalogFactory` とテストの `TestProduceMaster` は、`CardCatalog` に渡しているのと同じ効果・条件の行を入れる
- 検証は読み込み時に行う(`CardDefinitionValidator` の効果の検証を、効果の並びだけでも呼べるようにして使う): ドリンクも育成アイテムも、動かせない `Op`(1章)を使っていればエラー。ドリンクは `AddPersistent` を置ける。育成アイテムは、効果に `AddPersistent`・`ScheduleEffect` があればエラー、トリガーが `LessonStart` で `DrawCards`・`ReplaceHand`・`EnhanceHand`・`CreateCard` があればエラー、トリガーが `Nothing`・`EveryNTurns` ならエラー
- 仕様の「プラン区分が共通」は、コードでは `Plan.Free`
- レッスンの名前空間(`Uta.Shared.Domain.Lesson`)は、プロデュースの名前空間に依存しない(今の向きのまま)。レッスンのエンジンには、定義ではなく効果の並びと、下の `LessonItem` を渡す

### 6.2 レッスンのエンジン

- **育成アイテムの状態**: `LessonState` に、育成アイテムの並び(入手順)を持つ。1 件は `LessonItem`(育成アイテムの ID・トリガー・発動条件・効果・残り回数)。残り回数の「制限なし」は、持続効果と同じ `-1`
- **入口**: `LessonState` のコンストラクター(新規・復元の両方)に育成アイテムの並びを足す。プロデュースのエンジンが、レッスン・試験を始めるたびに、持っている育成アイテムとカタログから作って渡す(残り回数 = マスタの `LimitPerLesson`。0 は制限なし)。これで「レッスン・試験が始まるたびに N に戻る」になる
- **発動**: `TriggerDispatcher` は、トリガーごとに、育成アイテム(並びの順)→ 持続効果(付与順)の順に処理する。育成アイテムは、トリガーが合い、残り回数が 0 でなく、発動条件をすべて満たすときだけ発動し、残り回数が 1 以上なら 1 減らす。カードの種別で 2 つのトリガーを同時に見る場面(P5・P7)も、育成アイテムを並びの順に 1 回ずつ見る
  - 発動条件は、スキルカードの使用条件と同じ関数(`ConditionEvaluator.AreAllSatisfied`)で、レッスンの状態だけから評価する。使ったカードは渡さない(カードの種別は、条件ではなくトリガーの種類で分ける。[lesson-enums.md](lesson-enums.md) 2章)
  - 発動の効果は、持続効果の発動と同じ処理(`EffectExecutor.ExecuteAll`。効果内条件を先にまとめて判定する)で行う。発動の途中でレッスンが終わったとき(パーフェクト)に後続を止める扱いも、持続効果と同じ
  - サポートアビリティのレッスン中の発動は、まだ無い(枠 1 は開始時だけ)
- **ドリンク**: `LessonEngine` に、効果の並びを受け取って使う入口 `UseDrink(LessonState, IReadOnlyList<EffectDef>, IRandom)` を足す。戻り値は `LessonApplyResultKind`。自分が操作できる局面でなければ `NotPlayerPhase`。受けたら、効果内条件をまとめて判定してから効果を上から処理する(`EffectExecutor.ExecuteAll`)だけ。使用数は減らさず、ターンも終えない。P4・P5・P7 のトリガーは呼ばない
  - **終了の判定は足さない**。パーフェクトは、今のコードのとおり、パラメータが上がる処理の中でその時点で終わる([lesson-card.md](../systems/lesson-card.md) 4章)。試験の早期終了は、今のコードのとおり、ターンの終わり(E5 の後)にだけ判定する([lesson-card.md](../systems/lesson-card.md) 9.5)。ドリンクで早期終了スコアに届いても、その場では終わらない
  - `LessonEngine.Apply` の `LessonCommandKind.UseDrink` は、今の `NotSupported` のまま残す(枠番号だけでは、レッスンの状態からドリンクが分からないため。プロデュースのエンジンは `Apply` を通さず `UseDrink` を呼ぶ)
- **比べる項目**: `LessonStateComparer.Describe` に、育成アイテムの行(ID と残り回数)を足す。**育成アイテムが 0 個のときは行を出さない**(IL2CPP の一致の期待値 `LessonReplayExpected` を変えないため。8章)
- **保存**(`Uta.Shared.Domain.Produce` の保存用の写し)
  - `LessonSnapshot` に育成アイテム(ID と残り回数)を足す。復元は、カタログから定義を引いて `LessonItem` を作る
  - `PersistentSnapshot` に、由来の種類 `OriginKind`(enum `PersistentOriginKind`: `Nothing` = 0・`Card` = 1・`Drink` = 2)を足し、`CardId` を `OriginId` に改名する(カードならカード ID、ドリンクならドリンク ID)。ドリンクのとき、`Enhanced` は偽、`EffectIndex` はドリンクの効果の並びの中の位置
  - 由来は、今と同じく参照の一致で探す。探す順は、カードの面 → ドリンク。見つからなければ、今と同じ例外
  - `LessonSnapshot.From`・`ToState` と `ProduceSnapshot.From` は、`ICardCatalog` の代わりに `ProduceCatalog` を受ける(カードは `ProduceCatalog.Cards` から引く)

### 6.3 プロデュースのエンジン

- **状態**(`ProduceState`): ドリンクの並び(ドリンク ID。0〜3 個。添字が枠番号)、受け取ろうとした 4 つ目のドリンク(無いときは 0)、育成アイテムの並び(育成アイテム ID。入手順)。試験の開始直前の状態(`ExamBackup`)に、ドリンクの並びを足す(育成アイテムは試験の間に変わらないので足さない)。保存用の写しも同じ: `ProduceSnapshot` にドリンクの並び・4 つ目・育成アイテムの並び、`ExamBackupSnapshot` にドリンクの並びを足す
- **局面**: `ProducePhase` の末尾に `DrinkOrganize` = 7 を足す
- **ドリンクを得る**: 候補(`Drink.Plan` が育成アイドルの `Idol.Plan` と同じもの、または `Plan.Free` のもの。ID の昇順)から `Week` ストリームで 1 つ引く([produce-domain.md](produce-domain.md) 3章の「候補から 1 つ」)。候補が 0 なら、引かずに得ない。3 つ未満なら並びの末尾に足す。3 つなら「受け取ろうとした 4 つ目」に置く
  - 支給: ドリンクの種類を引く(`Week`)→ スキルカードの選択肢を引く(`Offer`)。支給には、ほかの処理(回復など)は無い
  - レッスンのクリア報酬(得た量がクリア目標以上): 率の判定(`Week`。`NextInt(10000) < Scenario.ClearDrinkRatePerTenThousand` なら当たり。[produce-domain.md](produce-domain.md) 3章の「確率の判定」。0 でも 10000 でも 1 回引く)→ 当たりなら種類を引く(`Week`)→ スキルカードの選択肢を引く(`Offer`)。レッスンの後の処理の中の位置は [produce.md](../systems/produce.md) 4.3(手順 4。局面を決めるのは、手順 5・6 の回復の後)
- **選択肢の抽選と、次の局面の決定を分ける**: 今の `DrawOffer` は、選択肢を引き、0 枚なら週の終わりへ、1 枚以上なら `CardOffer` へ進めるところまでを行う。これを「選択肢を引いて状態に置く」(0 枚でもよい)と「次の局面を決める」に分ける。次の局面を決める処理は 1 つにして、支給・授業・レッスンの後・ドリンクの整理の後が、どれもこれを呼ぶ: 4 つ目のドリンクがあれば `DrinkOrganize`、無くて選択肢が 1 枚以上なら `CardOffer`、どちらも無ければ週の終わり。スキルカードの選択肢は、`DrinkOrganize` に入る前に引いて状態に持つ(提示の前に引く。[produce-domain.md](produce-domain.md) 2章)
- **操作の受け方と拒否**(拒否の種類は `ProduceApplyResultKind`)

  | 操作 | 受ける局面 | 拒否 |
  |---|---|---|
  | `UseDrink`(引数 1 = 枠番号) | `Lesson`・`Exam` | ほかの局面は `UnexpectedPhase`(今の判定のまま)。枠番号が 0〜(持っている数 − 1)の外は `InvalidArgument`。`LessonEngine.UseDrink` が `Accepted` 以外を返したら `InvalidArgument`(スキルカードと同じ) |
  | `DiscardDrink`(引数 1 = 枠番号) | `Finished` 以外のすべて | `Finished` は `UnexpectedPhase`。枠番号が範囲の外は `InvalidArgument`(範囲は、`DrinkOrganize` では 0〜3、ほかの局面では 0〜(持っている数 − 1)) |
  | ほかの操作 | 今までどおり | 局面が `DrinkOrganize` のときは、今の局面の判定で `UnexpectedPhase` になる |

  - `DiscardDrink` は、`Apply` の種類の判定(局面ごとの処理へ振り分ける前)で受けて処理する。乱数のストリームは、`DrinkOrganize` から週の終わりへ進むときだけ使う。ほかの局面では、ストリームを取らない
  - `UseDrink` は、レッスンの操作の処理の中で受ける。枠番号の範囲を先に見て、スキルカードと同じ `Lesson` ストリームを `LessonEngine.UseDrink` に渡す
  - 受け付けた操作は、今までどおり操作の記録に足す。拒否した操作は記録しない
- **ドリンクを捨てる**
  - 局面が `DrinkOrganize`: 枠番号が 0〜2 なら、その枠を消して前に詰め、4 つ目を末尾に入れる。3 なら 4 つ目を消す。そのあと、次の局面を決める処理を呼ぶ(選択肢があれば `CardOffer`、無ければ週の終わり)
  - ほかの局面: その枠を消して前に詰める。局面は変えない。レッスン・試験の間は、レッスンの状態に触らない
- **ドリンクを使う**: カタログから効果を引いて `LessonEngine.UseDrink` を呼ぶ。受け付けられたら、その枠を消して前に詰める。レッスンが終わっていたら(パーフェクト)、スキルカードで終わったときと同じ処理へ進む
- **育成アイテムを持たせる**: 開始のとき、育成アイドルの固有育成アイテム(`Idol.UniqueItemId`)を並びに入れる。中間試験に合格して次の週へ進むとき、順位報酬のあとで、候補(`ProduceItem.Plan` が `Idol.Plan` と同じか `Plan.Free` で、`InExamPool` が真で、まだ持っていないもの。ID の昇順)から `Week` ストリーム(中間試験の週)で 1 つ引いて末尾に足す。候補が 0 なら引かない
- **比べる項目**: `ProduceStateComparer.Describe` に、ドリンクの並び・4 つ目・育成アイテムの並びを足す

### 6.4 保存・DTO・RPC

- **保存の形**: サーバーの MessagePack の型に、Domain の保存用の写し(6.2・6.3)と同じ項目(ドリンクの並び・4 つ目・育成アイテムの並び・`ExamBackup` のドリンク・レッスンの育成アイテム・持続効果の由来の種類)を、キーの末尾に足す。古いバージョンのセッションは、今までと同じく破棄する(移行しない。[produce-server.md](server/produce-server.md) 5章)
- **バージョン**: 状態の形式のバージョン(`ProduceVersions.StateVersion`)を 1 → 2 に、ルールのバージョン(`RuleVersion`)を 4 → 5 に上げた。上げるのは、プロデュースのエンジンとサーバーを変える計画(6.6 の (2))。マスタと定義だけを足す計画((1))は、プロデュースの挙動が変わらないので上げない
- **DTO**: `ProduceStateResponse` に、ドリンクのマスタ ID の並び・4 つ目のドリンクのマスタ ID(無いときは 0)・育成アイテムのマスタ ID の並びを足す。`LessonDto` に、育成アイテムの残り回数の並び(育成アイテムの並びと同じ順。制限なしは `-1`)を足す。`LessonDto` はキーの末尾に足す。`ProduceStateResponse` は 18〜20 に入れ、`Common` を最後の 21 に動かす(`Common` はコンストラクターの引数に無く、その後ろに引数を足せないため)
- **`CardChoiceMasterIds` は、局面が `CardOffer` のときだけ入れる**(今は局面を見ずに入れている)。`DrinkOrganize` の間は、引いてある選択肢を返さない(まだ提示していない乱数の結果を返さない。[produce-domain.md](produce-domain.md) 6章)
- **RPC**: `IProduceService` に `DiscardDrinkAsync`(要求は次の操作番号と枠番号。応答は `ProduceStateResponse`。型の名前は [naming.md](naming.md) に合わせて計画で決める)を足す。手順は、ほかの操作の RPC と同じ([produce-server.md](server/produce-server.md) 5章)。ドリンクを使う操作は、既にある `ExecuteLessonActionAsync`(`LessonActionKind.UseDrink` と `DrinkSlotIndex`)で受ける
- エラーの reason は足さない(局面が違えば `PRODUCE_UNEXPECTED_PHASE`、枠番号が範囲の外なら引数のエラー。[api-design.md](api-design.md) 2章)

### 6.5 クライアント(最小の画面)

- 作るもの [決定。2026-12-19。ユーザーの判断]: レッスン・試験の画面のドリンクの枠(使う・捨てる)、局面 `DrinkOrganize` の画面(4 つから 1 つ捨てる)、持っている育成アイテムの表示。見た目と置き場、得た育成アイテムの見せ方(獲得の画面を挟むか。[screen-wireframes.md](../overview/screen-wireframes.md) 7章)は、クライアントの計画を書くときに [screen-design.md](screen-design.md) で決める
- DTO を変える計画では、クライアントのコンパイルが通るように、受け手(`ProduceMapper`)とテストの偽(`FakeProduceService`)も同じ計画で直す

### 6.6 計画の分け方と確かめ方

- 計画は 3 本を目安にする [決定。2026-12-19]: (1) マスタと、`Uta.Shared.Domain` の定義・カタログ・レッスンのエンジン(6.1・6.2 の「保存」以外。プロデュースのエンジンがまだ使わないので、挙動は変わらない)、(2) プロデュースのエンジンとサーバー(6.2 の「保存」・6.3・6.4)、(3) クライアントの画面(6.5)。**プロデュースのエンジンがドリンク・育成アイテムを状態に持つ変更と、サーバーの保存の変更は、同じ PR に入れる**(片方だけ入ると、保存で項目が落ちる)
- (2) が入ってから (3) が入るまでの間、クライアントは局面 `DrinkOrganize` で先へ進めない(Editor で初級以上を遊ぶと起きうる)。最短シナリオをスキップだけで通す PlayMode のテストは、ドリンクを得ないので通る(2026-12-24 に (2) の変更で回して確かめた。PlayMode の全 4 件、失敗 0)
- 確かめ方: 効果・回数制限・発動条件・順番(育成アイテム → 持続効果)・整理・捨てる・使う・再挑戦で戻ることは `Uta.Shared.Domain` の単体テスト、同じシードと操作列での再生の一致は 8章と同じ方法(操作列にドリンクの操作を混ぜる)、保存の往復とマスタとの一致・RPC の通しはサーバーのテスト、画面はクライアントの EditMode・PlayMode のテスト
- **既存のテストの期待値** [決定。2026-12-19。ユーザーの判断]: 既存のテストは本物のマスタを読む(`TestProduceMaster`、サーバーの結合テスト)。固有育成アイテムとドリンクをマスタに足すと、既存のプロデュースのテストでも発動・入手が起き、期待値が変わりうる(どれだけ変わるかは未確認)。**計画を書くときに下調べをして、変わるテストと期待値を列挙し、計画の「ユーザーの確認が要ること」に載せる。承認をもらってから書き換える**。次の 3 件は、仕様が変わるので必ず載せる: ドリンクを使う・捨てる操作が拒否されることを確かめている `ProduceEngineLessonTests.Lesson_Command_UseDrink_Rejected`、`ProduceEngineWeekTests` の `DiscardDrink` の拒否、`ProduceOperationTests.ExecuteLessonAction_UseDrink_InvalidArgument`
- テストの自動操作(`ProduceBot`、サーバーのテストの `ProduceDriver`)が、局面 `DrinkOrganize` を進められるようにすることも、(2) の計画に入れる
- 実装したら直すページ(計画の wiki の更新対象に入れる): [lesson-domain-types.md](lesson-domain-types.md)(`LessonCommand` の「ドリンクを使う」。実際の入口は `UseDrink`)、[produce-domain.md](produce-domain.md) 8章(`Phase` の値に `DrinkOrganize`)、[api-design.md](api-design.md) 1.3 と [produce-server.md](server/produce-server.md) 5章(操作の RPC に `DiscardDrinkAsync`)、[master/README.md](master/README.md) の索引。api-design.md 1.3 の表は、クライアントが `DiscardDrinkAsync` を呼ぶ (3) で直す

## 7. フェーズ6: 試験

| 区分 | 範囲 |
|---|---|
| 計算 | [lesson-card.md](../systems/lesson-card.md) 9.5 のスコア、[produce.md](../systems/produce.md) 5.2 の式は週の進行が計算し、`ExamTurn` の最終スコアボーナスで渡す(信頼度は 0 固定) |
| 入力 | `ExamSetup`([lesson-domain-types.md](lesson-domain-types.md) 2章)。審査ターンの列は外から渡されたものをそのまま使う。列を作る処理(先頭の判定・シャッフル)は週の進行の実装で行う([produce.md](../systems/produce.md) 5.1、[produce-domain.md](produce-domain.md) 4章) |
| 出力 | `LessonResult`([lesson-card.md](../systems/lesson-card.md) 10.1) |
| 終了 | 規定ターン数、中間試験の早期終了([lesson-card.md](../systems/lesson-card.md) 9.5) |

## 8. 完了条件 [決定。2026-10-31]

- そのフェーズの全カードについて、[lesson-card.md](../systems/lesson-card.md) 9章の式から出した期待値のユニットテストが通る。期待値は、初期状態 → 操作 → 期待値の具体例を実装計画に 3〜5 個書き、計算の途中も計画に書く(実装と同じ丸め方を実装担当が選ばないようにする)
- 同じシードと操作列で、再生した状態が一致する(`Uta.Shared.Domain` の単体テスト。比べ方は [produce-domain.md](produce-domain.md) 7章: 値を項目ごとに比べる。比べる関数は `Uta.Shared.Domain` の `LessonStateComparer` に置き、.NET のテストと IL2CPP の確認で同じものを使う。`LessonEngineTests` の `Summarize` はそれに置き換えた(2026-10-31 に「テストの共通クラス」から直した)。含める項目は `LessonState` の全部(`NextGrantOrder` などの内部の値を含む。例外は育成アイテムの行で、0 個のときは出さない: 6.2))
- IL2CPP との一致は、実機ビルドのときに 1 回確かめる: 固定のシードと操作列で再生した状態を .NET 側で求めてテストに埋め込み、**IL2CPP でビルドした実行物**(Android の実機。または Windows の IL2CPP スタンドアロン)で同じ再生を走らせて比べる。Unity Editor は Mono で動くので、IL2CPP の確認にならない。比べ方は [produce-domain.md](produce-domain.md) 7章(項目ごと。ハッシュは作らない)。入口は Unity Test Runner の実機実行。Windows の IL2CPP のプレイヤーで一致を確かめた（2026-11-17。[unity7-evaluation.md](unity7-evaluation.md) 2章）。Android の実機は、サーバーのクラウド化の後に回す（[build-ci.md](build-ci.md) 4章）。テストの置き場は `client/uta/Assets/Tests/SharedDomainReplay/`(asmdef `Uta.Client.Tests.SharedDomainReplay`。参照は `Uta.Shared.Domain` と Unity Test Framework だけ。**`Uta.Shared.Domain.Testing` を足す**(2026-11-16 に決定): テストのカード・再生のシナリオ・期待値を .NET のテストと共有するため。[build-ci.md](build-ci.md) 5.2)。期待値は .NET の単体テストで出した値を定数で書く(置き場は `Uta.Shared.Domain.Testing` の `LessonReplayExpected`)。CI では回さない(ADR 0008) [決定。2026-11-01。ユーザーの判断]。本番のクライアントはシードを持たない([ADR 0008](../decisions/0008-shared-domain-and-onion.md))。この確認は実機ビルドの手順に入れる([game-spec.md](../overview/game-spec.md) 完了条件 7)

---
