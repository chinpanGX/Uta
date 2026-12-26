---
title: レッスン・カードのマスタ
status: draft
updated: 2026-12-26
---

# レッスン・カードのマスタ

ゲームの仕様は [lesson-card.md](../../systems/lesson-card.md) 3章（カード定義の考え方）。ここはテーブル・列の正（2026-10-31 に [masterdata-pipeline.md](masterdata-pipeline.md) 3章「難所: カード定義の入れ子」から移した。中身は変えていない）。この形を選んだ理由と、効果の列（`Value` / `Arg`）の規約は masterdata-pipeline.md 3章、`Op` ごとの列の対応と enum の名前・数値は [lesson-enums.md](../lesson-enums.md)。全テーブルの索引は [README.md](README.md)。

## 1. テーブルと列 [決定。2026-10-28。名前は仮]

| テーブル | 主キー | 主な列 |
|---|---|---|
| `Card` | `CardId` | `Name`（`string`。表示名。空でなく、表の中で重ならない）、プラン、種別、レアリティ、`UnlockLv`、`OnceInLesson`、`Unique`、`StartInHand` |
| `CardFace` | `CardId` + `Face`（通常 / 強化） | `EffectGroupId`、`UseConditionGroupId`（空欄＝条件なし）、`Description`（`string`。その面の効果の説明文。空でない。消費は書かない） |
| `CardCost` | `CardId` + `Face` + `Order` | `Kind`（enum `CostKind`）、`Value` |
| `Effect` | `EffectGroupId` + `Order` | `Op`（enum）、`Status`（enum）、`Trigger`（enum）、`Value`、`Arg1`〜`Arg3`（`int`）、`RefConditionGroupId`、`RefEffectGroupId`、`RefCardId` |
| `Condition` | `ConditionGroupId` + `Order` | `Subject`（enum）、`Comparator`（enum）、`Value`。グループ内はすべて満たすと真（AND） |

- 区分はすべて Common（スキルカードは表示と判定に使う。[masterdata-pipeline.md](masterdata-pipeline.md) 4章）
- グループの参照は、`Effect`・`Condition` の列を `[Exists]` で指す（`CardFace.EffectGroupId` と `Effect.RefEffectGroupId` は `[Exists(typeof(Effect), nameof(Effect.EffectGroupId))]`、`UseConditionGroupId`・`RefConditionGroupId` は `Condition` の `ConditionGroupId` を同じ形で。空欄を許す列は `AllowEmpty = true`）。グループの見出しテーブル（`EffectGroup`・`ConditionGroup`）は置かない [決定。2026-11-01。ユーザーの判断]。アドオンの `[Exists]` は主キー以外の列も参照できる（[defining-master-data.md](https://github.com/chinpanGX/MasterMemoryAddons/blob/main/docs/guide/defining-master-data.md)）ので、見出しが無くても属性で検証でき、テーブルが 2 つ減る
- `Card.Name`・`CardFace.Description` は人が書いた文。値は `card.csv`・`cardFace.csv` が正。説明文が `Effect`・`CardCost`・`Condition` の数値と食い違わないことは自動では検証しない（CSV を変えたらレビューで突き合わせる）[決定。2026-11-03。[計画](../../../plans/2026-11-03-masterdata-card-text.md)]
- グループで持つ形（効果・条件を 1 つの ID でまとめる）はそのまま。MVP の 36 枚でグループ ID を手で振る手間（約 90）は受け入れる [決定。2026-11-01]

## 2. 検証 [決定。2026-11-01]

- 自分の行の列だけで決まる検査は、行のクラスの `IValidatable<T>`（`Card`・`CardFace`・`CardCost`・`Condition`・`Effect`）。`Effect` の `Op` ごとの列の規則は [lesson-enums.md](../lesson-enums.md)「マスタの検証の規則」
- `Effect` の入れ子の深さ（1）だけは、`IValidatable` の `CallOnce()` で `Effect` の全行を読んで検査する
- 表をまたぐ検査はサーバーのテスト `MasterDataInvariantTests`: すべてのカードに `Normal` と `Enhanced` の `CardFace` が 1 行ずつある。すべての `CardFace` に同じ `(CardId, Face)` の `CardCost` が 1 行以上あり、すべての `CardCost` に同じ `(CardId, Face)` の `CardFace` がある
- 参照は属性（`[Exists]`）
- `Card` の `IValidatable` は `Name` が空・空白だけでないこと、`CardFace` の `IValidatable` は `Description` が空・空白だけでないことを見る。`Card.Name` の重複は `[Unique]`

## 3. MVP の後に足すカード [Uta案。2026-12-26 に設計。未実装]

X01〜X03 と IE01・IE02 は、サポートカードの発動と一緒に足す。F08〜F13・S15〜S18・L16〜L19 と、下の検証・`CardCatalog` の変更は、フェーズ 7([lesson-phases.md](../lesson-phases.md) 7.1)で行う。

- **ID**: F08〜F13 は 8〜13、S15〜S18 は 115〜118、L16〜L19 は 216〜219。専用スキルカード X01〜X03 は 301〜303。グループの ID の振り方は今のカードと同じ(`CardId × 100 + 面 × 10 + 1`。子は + 1)
- **専用育成アイテム**: IE01 は 401、IE02 は 402(固有育成アイテムの 301〜304 と分ける)。グループの ID は [produce-tables.md](produce-tables.md) 1章の式のとおり
- **不調カード(F08)**: `Card` は `Plan` = `Free`、`Type` = `Trouble`、`Rarity` = `Nothing`、`UnlockLv` = 1、`OnceInLesson` = `TRUE`、`Unique`・`StartInHand` = `FALSE`。`CardFace`・`CardCost` は `Normal` の 1 行だけ。`CardFace.EffectGroupId` は空欄、`CardCost` は `Consume` の 0
- **検証の変更**: `Card.Rarity` は、`Type` が `Trouble` なら `Nothing`、ほかなら `Nothing` 以外。`CardFace.EffectGroupId` は `AllowEmpty = true` にして、`IValidatable` の「0 でない」を消す。代わりに `MasterDataInvariantTests` で、`EffectGroupId` が空欄の面は `Trouble` のカードだけであること、`Trouble` のカードは `Normal` の面だけを持つこと、ほかのカードは両方の面を持つことを見る(2章の「両面が 1 行ずつ」は、これに置き換わる)
- **`Op` の追加**: `EffectOp.cs` に 20〜23 を足し、`Effect.cs` の列の規則を [lesson-enums.md](../lesson-enums.md)「マスタの検証の規則」のとおりに直す(`AddPersistent` の `EveryNTurns` を許し、そのときだけ `Value` を 1 以上にする)
- **`AddLessonTurn` の置き場所**: `MasterDataInvariantTests` で、`AddLessonTurn` の行があるグループを、ドリンク・育成アイテム・ほかの効果の `RefEffectGroupId` が指していないことを見る
- **レッスン開始時に置けない `Op`**: `MasterDataInvariantTests.ProduceItems_EffectsHaveNoPersistentNorScheduleNorZoneOpAtLessonStart` の対象に、`MoveActiveToDeckTop`・`MoveMentalToDeckTop` を足す
- **`CardCatalog` の変更**: `EffectGroupId` が 0 の面は、効果が 0 個の面にする。強化版の面が無いことは、今までどおりエラーにしない(両面の検査は `MasterDataInvariantTests` だけが行う)。`Trouble` の `Rarity.Nothing` を許す変更は [lesson-domain-types.md](../lesson-domain-types.md) 5.3
- `unlockLv` は、X01〜X03 が 1、ほかは今のカードと同じ仮の値(R = 1、SR = 5、SSR = 10)

## 未決事項

なし（各システムのページと [masterdata-pipeline.md](masterdata-pipeline.md) の未決事項を見る）

## 実装メモ

2026-11-01（[計画](../../../plans/2026-11-01-masterdata-first.md)）:

- 5 テーブルの定義は `masterdata/Definitions/Lesson/`（1 型 1 ファイル）、CSV は `masterdata/csv/`（`card` 36 行、`cardFace` 72、`cardCost` 72、`effect` 129、`condition` 14）。`CardFace.Face` の enum は `CardFaceKind`（`Nothing`・`Normal`・`Enhanced`）。元の enum が `Uta.Shared.Domain` にまだないので、写しとの比較テストはない
- `unlockLv` は**仮の値**（N・R = 1、SR = 5、SSR = 10）
- 参照の列（`UseConditionGroupId`・`RefConditionGroupId`・`RefEffectGroupId`・`RefCardId`）は、使わないとき CSV のセルを空にする（`0` は「ID 0 を探す」ことになって失敗する）
- 効果内条件は、直前の 1 効果の行にだけ付ける。持続効果の子のグループは `EffectGroupId = 親グループ + 1`（面ごとの `… × 100 + 面 × 10 + 2`）

2026-11-08（[計画](../../../plans/2026-11-03-masterdata-card-text.md)。計画は 2026-11-03）: `Card.Name`（`card.csv` の 2 列目）・`CardFace.Description`（`cardFace.csv` の 5 列目）を足した。36 枚の名前と 72 面の説明文は計画の 3.4。列を足したので `MasterDataSchema.Hash` が変わり、サーバー・クライアントのバイナリを作り直した。`[Unique]` と `Card` の `bool Unique` プロパティの名前の衝突は起きなかった（完全修飾は要らない）。計画で推測とした `CardFaceTable.FindByCardIdAndFace((cardId, face))` の名前は、サーバーのテスト（`CardTexts_SpotCheck`）で確かめた。クライアントの生成ソースの置き場所は `client/uta/Assets/Scripts/MasterData/Generated/`（計画 2章の当初の `Infrastructure/MasterData/Generated/` は誤りで、計画も直した）
