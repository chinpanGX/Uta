---
title: レッスンの実装フェーズ
status: draft
updated: 2026-12-26
---

# レッスンの実装フェーズ

[lesson-card.md](../systems/lesson-card.md)（レッスンのゲームの仕様）を、どの順番で、どのコードを変えて作るかを書いた実装設計書。カード・効果・計算式・ターン処理順の正は lesson-card.md、実装の順番・フェーズごとに変えるコード・テストの置き場・完了条件の正はこのページ。2026-10-31 に lesson-card.md の 15章を移した（中身は変えていない）。型は [lesson-domain-types.md](lesson-domain-types.md)、enum は [lesson-enums.md](lesson-enums.md)。

仕組みは最初から全ステータス分を用意し、カードとして動かす範囲を段階的に広げる。順番: 好印象 → 元気 → 好調 → 集中 → 試験 → 育成アイテム・ドリンク。この章は範囲の定義だけを書き、進み具合は実装メモと `uta_docs/plans/` に書く(フェーズ 0〜6 は実装済み。[2026-11-01-shared-lesson-phases.md](../../plans/2026-11-01-shared-lesson-phases.md))。

**先に入れるものと後で足すものの基準** [決定。2026-10-31]: enum の値・ステータスの入れ物・式の項は、参考作品の構造で形が決まっているものを先に全部入れる(集中強化・好印象強化・低下状態無効・パラメータ上昇量増加・発動予約を含む)。カードに置いて動かすのはフェーズごと。式の形が決まっていないもの(低下状態の追加の項。[lesson-card.md](../systems/lesson-card.md) 8章)と、細則の多いプリミティブ([lesson-card.md](../systems/lesson-card.md) 7.6)だけは、使うカードを採用するときに足す

**順番の前提**: フェーズ 2 に入る前に、enum の名前を変える実装計画([2026-10-31-lesson-enums-rename.md](../../plans/2026-10-31-lesson-enums-rename.md))を終える。1章 以降の表は新しい名前で書いている

## 1. フェーズ0: 共通基盤(フェーズ1と同時)

- カード定義の読み込み。全プリミティブ・コスト・条件をスキーマ上は定義しておく
- ゾーンと移動、ターン処理順の全ステップ
- [lesson-card.md](../systems/lesson-card.md) 8章の全ステータスの入れ物と、[lesson-card.md](../systems/lesson-card.md) 11章の数え方
- [lesson-card.md](../systems/lesson-card.md) 9.2 のパイプライン(未実装の項は「倍率1・加算0」で通す)
- 決定的な乱数、固定小数点の数値型

[決定] 未実装のプリミティブを使うカードは、マスタ読み込み時にエラーにする。

**MVP の 36 枚が使わない `Op` は、フェーズ 1〜6 に入れない** [決定。2026-11-01。ユーザーの判断。10 種をフェーズ 7 で作ることは 2026-12-25 にユーザーが決めた]: `AddParamBonus`・`AddStatusPercent`・`ReplaceHand`・`EnhanceHand`・`CreateCard`・`ScheduleEffect`・`EveryNTurns`。enum には定義しておき([lesson-enums.md](lesson-enums.md) のフェーズの列は `7`)、フェーズ 7(7.1)で実装する。[lesson-card.md](../systems/lesson-card.md) 1章の「含める」(発動予約・レッスン中強化など)は仕様の範囲で、実装の時期はフェーズの表で決める。フェーズを進めるときは、`CardDefinitionValidator` の対応する `Op` の一覧に足す。

**フェーズごとに変えるコード** [決定。2026-10-31]: 仕組み(全コスト・全条件・全ステータスと [lesson-card.md](../systems/lesson-card.md) 11章の数え方、`GainParam` の連撃と倍率)はフェーズ 1 で先に入れた。以降のフェーズで変えるのは次だけ。

| フェーズ | 変えるコード |
|---|---|
| 2 | `EffectExecutor` に `GainParamByShield`・`GainParamByMotivation`・`ScaleShield`・`SetShield`・`AddFixedShield`・`RecoverHp` を足し、`CardDefinitionValidator` の対応する一覧に足す。`StatusSet.Add` に低下状態無効の打ち消しを足す(ルールは [lesson-card.md](../systems/lesson-card.md) 8章「低下状態」。付与しようとした量が 1 以上のときだけ見る)。`CardDefinitionValidator` に [lesson-card.md](../systems/lesson-card.md) 10章の L1 の検査を足す |
| 3・4 | カード定義とテストを足すだけ |
| 5 | 6章 |
| 6 | 試験(7章) |
| 7 | 後回しにした効果と不調カード(7.1) |

**テストのカードの置き場** [決定。2026-10-31。置き場を `shared/Uta.Shared.Domain.Testing/Lesson/` へ移すと 2026-11-16 に決めた（名前空間は `Uta.Shared.Domain.Tests.Lesson` のまま。[build-ci.md](build-ci.md) 5.2）]: テストのカード定義は `shared/Uta.Shared.Domain.Tests/Lesson/` に、フェーズごとに `Phase<N>Cards` を足す。カードを組み立てる補助(今の `Phase1Cards` の `private` な補助メソッド)は、共通の静的クラス `TestCards` に移し、開始時手札(`startInHand`)も渡せるようにする。全フェーズのカードをまとめて返す `ICardCatalog` の実装 `TestCardCatalog` を 1 つ作り、テストはそれを使う。カード ID は [lesson-card.md](../systems/lesson-card.md) 14章の番号から機械的に振る: マスタの `CardId`(`masterdata/csv/card.csv`)と同じ値にする [決定。2026-11-01。ユーザーの判断。それまでは L = 10 + 番号、S = 30 + 番号]: F は番号そのまま(F01 = 1)、S は 100 + 番号(S01 = 101)、L は 200 + 番号(L01 = 201)。テストだけで使う合成カードは 900 以上。(採番の規則としては定めない。[lesson-card.md](../systems/lesson-card.md) 3.2)。マスタができたら、テストのカードとマスタの値が一致することを確かめるテストを 1 本置く。テストとマスタの二重の定義は暫定。一致テストは 2026-11-01 に `server/Uta.Server.Tests/MasterData/TestCardsMatchMasterTests.cs` に置いた（`UnlockLv` は比べない）。二重の定義をなくすかは未決。`TestCards`・`TestCardCatalog` のシグネチャは [2026-11-01-shared-lesson-phases.md](../../plans/2026-11-01-shared-lesson-phases.md) 3.1 で決め、実装した。テストの ID は 2026-11-01 にマスタの値に合わせた(一致テストは別の計画で作る)

**カードのない op の確かめ方** [決定。2026-10-31]: 初期カードセットで使われない op・コスト(`AddFixedShield`・`RecoverHp`・`SetShield`、消費体力増加の付与、好調・絶好調・集中のコストなど)は、テストだけの合成カード(ID 900 以上)で op ごとに単体テストする。F08(不調カード)と `CreateCard` はフェーズ 7 に入れる。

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

MVP の後、上級の次に作る [決定。2026-12-19。ユーザーの判断]。実装済み([1 本目](../../plans/2026-12-24-drink-item-domain.md)・[2 本目](../../plans/2026-12-24-drink-item-produce.md)・[3 本目](../../plans/2026-12-24-drink-item-client.md))。

| 知りたいこと | 正 |
|---|---|
| ルール | [produce.md](../systems/produce.md) 3.6・3.7 |
| 定義の型とカタログ、レッスンのエンジン | [lesson-domain-types.md](lesson-domain-types.md) 2.2・5.1 |
| プロデュースのエンジン、保存する状態 | [produce-domain.md](produce-domain.md) 5.1・6章 |
| DTO・RPC・バージョン | [produce-server.md](server/produce-server.md) 3・5・6章 |
| 画面 | [screen-design.md](screen-design.md) 6章・7.6 |
| マスタの表 | [produce-tables.md](master/produce-tables.md) |

- 画面で作るもの [決定。2026-12-19。ユーザーの判断]: レッスン・試験の画面のドリンクの操作(使う・捨てる。形は、枠を並べず 1 つのボタンから選ぶと 2026-12-24 に決めた: [screen-design.md](screen-design.md) 7.6)、局面 `DrinkOrganize` の画面(4 つから 1 つ捨てる)、持っている育成アイテムの表示

## 7. フェーズ6: 試験

| 区分 | 範囲 |
|---|---|
| 計算 | [lesson-card.md](../systems/lesson-card.md) 9.5 のスコア、[produce.md](../systems/produce.md) 5.2 の式は週の進行が計算し、`ExamTurn` の最終スコアボーナスで渡す(信頼度は 0 固定) |
| 入力 | `ExamSetup`([lesson-domain-types.md](lesson-domain-types.md) 2章)。審査ターンの列は外から渡されたものをそのまま使う。列を作る処理(先頭の判定・シャッフル)は週の進行の実装で行う([produce.md](../systems/produce.md) 5.1、[produce-domain.md](produce-domain.md) 4章) |
| 出力 | `LessonResult`([lesson-card.md](../systems/lesson-card.md) 10.1) |
| 終了 | 規定ターン数、中間試験の早期終了([lesson-card.md](../systems/lesson-card.md) 9.5) |

### 7.1 フェーズ7: 後回しにした効果と不調カード [2026-12-26 に設計。未実装]

相談・おでかけと、サポートカードの発動の後に作る([game-spec.md](../overview/game-spec.md)「上級の次」の 4)。

| 知りたいこと | 正 |
|---|---|
| ルールとカード | [lesson-card.md](../systems/lesson-card.md) 7.7・12.1・14.5、[produce.md](../systems/produce.md) 3.11 |
| `Op`・トリガーの名前と列 | [lesson-enums.md](lesson-enums.md) 1・2章 |
| レッスンの状態と処理 | [lesson-domain-types.md](lesson-domain-types.md) 5.3 |
| 不調カードで払う選択肢 | [produce-domain.md](produce-domain.md) 5.4 |
| 保存する状態 | [produce-domain.md](produce-domain.md) 6.2 |
| マスタ | [lesson-tables.md](master/lesson-tables.md) 3章、[produce-tables.md](master/produce-tables.md) 2.3 |
| DTO・バージョン | [produce-server.md](server/produce-server.md) 6.1 |

- テスト: `Op` ごとに合成カード(ID 900 以上)で確かめる。1章の「カードのない op の確かめ方」と同じ形にする。F08〜F13・S15〜S18・L16〜L19 は、`TestCardCatalog` にも足して、マスタと一致することを確かめる
- IL2CPP の一致の期待値(`LessonReplayExpected`)は変えない。0 のものを行に出さないので、既にある再生の結果は同じになる

## 8. 完了条件 [決定。2026-10-31]

- そのフェーズの全カードについて、[lesson-card.md](../systems/lesson-card.md) 9章の式から出した期待値のユニットテストが通る。期待値は、初期状態 → 操作 → 期待値の具体例を実装計画に 3〜5 個書き、計算の途中も計画に書く(実装と同じ丸め方を実装担当が選ばないようにする)
- 同じシードと操作列で、再生した状態が一致する(`Uta.Shared.Domain` の単体テスト。比べ方は [produce-domain.md](produce-domain.md) 7章: 値を項目ごとに比べる。比べる関数は `Uta.Shared.Domain` の `LessonStateComparer` に置き、.NET のテストと IL2CPP の確認で同じものを使う。`LessonEngineTests` の `Summarize` はそれに置き換えた(2026-10-31 に「テストの共通クラス」から直した)。含める項目は `LessonState` の全部(`NextGrantOrder` などの内部の値を含む。例外は、後から足した項目の行で、値が無いときは出さない: [lesson-domain-types.md](lesson-domain-types.md) 5.1〜5.3))
- IL2CPP との一致は、実機ビルドのときに 1 回確かめる: 固定のシードと操作列で再生した状態を .NET 側で求めてテストに埋め込み、**IL2CPP でビルドした実行物**(Android の実機。または Windows の IL2CPP スタンドアロン)で同じ再生を走らせて比べる。Unity Editor は Mono で動くので、IL2CPP の確認にならない。比べ方は [produce-domain.md](produce-domain.md) 7章(項目ごと。ハッシュは作らない)。入口は Unity Test Runner の実機実行。Windows の IL2CPP のプレイヤーで一致を確かめた（2026-11-17。[unity7-evaluation.md](unity7-evaluation.md) 2章）。Android の実機は、サーバーのクラウド化の後に回す（[build-ci.md](build-ci.md) 4章）。テストの置き場は `client/uta/Assets/Tests/SharedDomainReplay/`(asmdef `Uta.Client.Tests.SharedDomainReplay`。参照は `Uta.Shared.Domain` と Unity Test Framework だけ。**`Uta.Shared.Domain.Testing` を足す**(2026-11-16 に決定): テストのカード・再生のシナリオ・期待値を .NET のテストと共有するため。[build-ci.md](build-ci.md) 5.2)。期待値は .NET の単体テストで出した値を定数で書く(置き場は `Uta.Shared.Domain.Testing` の `LessonReplayExpected`)。CI では回さない(ADR 0008) [決定。2026-11-01。ユーザーの判断]。本番のクライアントはシードを持たない([ADR 0008](../decisions/0008-shared-domain-and-onion.md))。この確認は実機ビルドの手順に入れる([game-spec.md](../overview/game-spec.md) 完了条件 7)

---
