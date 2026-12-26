---
title: 育成アイドル・サポートカードのマスタ
status: draft
updated: 2026-12-26
---

# 育成アイドル・サポートカードのマスタ

ゲームの仕様は [idol-support.md](../../systems/idol-support.md)。ここはテーブル・列・区分の正（2026-10-31 に idol-support.md 6章から移した。中身は変えていない）。全テーブルの索引は [README.md](README.md)。

## 1. テーブルと列 [決定。2026-10-31。名前は仮]

列の型は [masterdata-pipeline.md](masterdata-pipeline.md) 3章の規約(`int` / `long` / `string` / `bool` / enum)。enum はすべて 0 を `Nothing` にする([lesson-enums.md](../lesson-enums.md)「決まっていること」)。`Rarity`・`Plan`・`ParamKind` は `Uta.Shared.Domain` の enum の写しを `masterdata/Definitions` に置く([masterdata-pipeline.md](masterdata-pipeline.md) 2章。2026-10-31 に「`Uta.Shared.Domain` の enum をそのまま使う」から直した)。空欄は `Nothing` になるので、必須の列は `Nothing` でないことを検証する。そのうえで `Idol.Plan` は `Free` 以外、`Idol.Rarity`・`SupportCard.Rarity` は R 以上。`SupportAbility` の `MaxHp` の行の `Param` は `Nothing` にする(ほかの `Kind` では `Nothing` 以外。2.1 を作ったら、2.1 の検証に置き換わる)。MVP で使うものだけを書く。具体の行は masterdata の最初の実装計画で作る([game-spec.md](../../overview/game-spec.md) MVP の最小のコンテンツ)。

| テーブル | 主キー | 列 | 区分 |
|---|---|---|---|
| `Idol` | `IdolId` | `Name`、`Rarity`(enum)、`Plan`(enum)、`Recommend`(enum: `Nothing` / `GoodCondition` / `Focus` / `Impression` / `Motivation`)、`MaxHp`、`InitialSinging` / `InitialRhythm` / `InitialExpression`、`BonusSingingPerThousand` / `BonusRhythmPerThousand` / `BonusExpressionPerThousand`、`ExamPatternId`、`FirstParam` / `SecondParam` / `ThirdParam`(`ParamKind`。審査比率の 1〜3 番)、`UniqueCardId`、`UniqueItemId`(固有育成アイテム。`ProduceItem` の ID。空欄不可。`IdolId` 1〜4 に 301〜304。CSV の列は `UniqueCardId` の次。[produce-tables.md](produce-tables.md)。2026-12-19 に決定) | Common |
| `IdolRecommendDeck` | `Recommend` + `Order` | `CardId`([idol-support.md](../../systems/idol-support.md) 1.3 の表。1 つのおすすめ効果に 3 行。同じカードは 2 行) | Common |
| `SupportCard` | `SupportCardId` | `Name`、`Rarity`、`Type`(enum `SupportType`: `Nothing` / `Singing` / `Rhythm` / `Expression` / `Assist`)、`Plan` | Common |
| `SupportAbility` | `SupportCardId` + `Order` | `Kind`(enum `SupportAbilityKind`: `Nothing` / `InitialParam` / `ParamBonus` / `MaxHp`)、`Param`(`ParamKind`。`MaxHp` の行は `Nothing`)、`ValueAtLv1`、`ValueAtMax`(`ParamBonus` は千分率) | Common |
| `SupportLevelCost` | `Rarity` + `Level` | `SupportPoints`、`Gold`(Level → Level+1 に要る量) | Common |
| `SupportLevelCap` | `Rarity` + `LimitBreak` | `MaxLevel` | Common |
| `InitialSupportCard` | `Order` | `SupportCardId` | Common |
| `InitialSetting` | `Id`(1 行だけ) | `GachaCurrency`(初期付与。2,500)、`Gold`(10,000 [仮])、`SupportPoints`(10,000 [仮]) | Common |
| `CommonDeckCard` | `Order` | `CardId`(初期デッキの共通の 5 枚。[idol-support.md](../../systems/idol-support.md) 1.3 の F01×2・F02×1・F03×2 の 5 行) | Common |

- 完凸後の重複の変換量は、ガチャの `DuplicateConversion`([gacha-tables.md](gacha-tables.md))に置く
- [決定。2026-11-01。ユーザーの判断]
  - enum の名前は列の名前と分ける(`SupportType`・`SupportAbilityKind`)。`Type` は `System.Type` とぶつかり、`Kind` はほかのテーブルの列の enum と同じ名前空間でぶつかるため
  - `SupportAbility` は縦持ち(アビリティ 1 つで 1 行)のままにする。`MaxHp` の行の `Param` は `Nothing` で、ほかの `Kind` では `Nothing` 以外(`IValidatable`。2.1 を作ったら、2.1 の検証に置き換わる)
  - `InitialSupportCard`・`InitialSetting` は MVP では Common にする(それまでは ServerOnly)。クライアントに見えても困る値ではなく、ServerOnly の検証がアドオンでまだ確かめられていないため
- 初期デッキのカード ID は、[lesson-card.md](../../systems/lesson-card.md) 14章の記号に対応するマスタのカード ID を `CommonDeckCard`・`IdolRecommendDeck`・`UniqueCardId` に書く

## 2. サポートカードの発動で足す表と列 [Uta案。2026-12-26 に設計。未実装]

値は仕様([idol-support.md](../../systems/idol-support.md) 2.3.1・2.4・2.5)が正。区分はどれも Common。定義の置き場は `masterdata/Definitions/Support/`。足す enum(`SupportTrigger`・`SupportEventKind` と、`SupportAbilityKind` の 4〜8)は、`Uta.Shared.Domain.Produce` にも同じ名前・数値で足し、`MasterDataTests.EnumMirrors_MatchDomain` で確かめる。

### 2.1 `SupportAbility`(枠 2〜6)

枠 2〜6 も、枠 1 と同じ表に 1 つ 1 行で置く。`Order` は、枠 1 の行の後ろに、枠 2 → 6 の順で続ける。10 種 × 5 枠で 50 行増え、66 行になる。例: カード 10 は、枠 1 が `Order` 1〜3、枠 2〜6 が 4〜8。

| 足す列(最後に、この順) | 中身 |
|---|---|
| `UnlockLevel` | 解放レベル(1 / 1 / 2 / 5 / 10 / R 21・SR と SSR 25)。既にある枠 1 の行は 1 |
| `Trigger`(enum `SupportTrigger`) | 発動するとき。`GainParam`・`RecoverHp` だけが使い、ほかは `Nothing` |
| `TriggerParam`(`ParamKind`) | `Trigger` が `LessonEnd` のとき、レッスンのパラメータを絞る。`Nothing` は絞らない |
| `LimitPerProduce` | プロデュース中の回数。0 は制限なし |

`SupportAbilityKind` に足す値:

| 値 | 名前 | 中身 | `Param` | 値の単位 |
|---|---|---|---|---|
| 4 | `InitialPt` | 初期育成pt | `Nothing` | pt |
| 5 | `GainParam` | パラメータ上昇 | 上げるパラメータ | 整数 |
| 6 | `RecoverHp` | 体力回復 | `Nothing` | 整数 |
| 7 | `SkillSupportRateUp` | スキルカードサポートの発生率を増やす(枠 3) | `Nothing` | % |
| 8 | `SupportEventUp` | サポートイベントの上昇量を増やす(枠 6) | `Nothing` | % |

`SupportTrigger`: `Nothing` = 0、`LessonEnd` = 1、`ActiveCardGained` = 2、`MentalCardGained` = 3、`CardEnhanced` = 4、`CardRemoved` = 5、`Consult` = 6、`Supply` = 7、`Rest` = 8、`ClassEnd` = 9、`OutingEnd` = 10、`ExamEnd` = 11。

- 検証(`IValidatable`): `UnlockLevel` ≥ 1、`LimitPerProduce` ≥ 0。`Param` は `InitialParam`・`ParamBonus`・`GainParam` で必須、ほかは `Nothing`。`Trigger` は `GainParam`・`RecoverHp` で必須、ほかは `Nothing`。`TriggerParam` は `Trigger` が `LessonEnd` のときだけ置ける。`Uta.Shared.Domain` の `ProduceCatalog` の検査も、同じ規則に直す
- 所持カードの詳細画面は `SupportAbility` の全行を並べるので、行を足すのと同じ変更で文言を足す([screen-design.md](../screen-design.md) 7.6.1「サポートカードの詳細」)

### 2.2 サポートイベントとスキルカードサポート

| テーブル | 主キー | 列 |
|---|---|---|
| `SupportEvent` | `SupportCardId` + `Order` | `UnlockLevel`(1 / 20 / 40)、`Kind`(enum `SupportEventKind`: `Card` = 1 / `Item` = 2 / `Param` = 3 / `RecoverHp` = 4 / `ProducePt` = 5)、`Value`(`Param`・`RecoverHp`・`ProducePt` の量)、`CardId`(`Card` のとき。X01〜X03 は 301〜303)、`ProduceItemId`(`Item` のとき。IE01・IE02 は 401・402)、`RatePerTenThousand`(発生率。どの行も 1500) |
| `SupportSetting` | `Id`(1 行だけ) | `SkillSupportLargePerTenThousand` / `SkillSupportMiddlePerTenThousand` / `SkillSupportSmallPerTenThousand`(1500 / 1000 / 500) |

- `SupportEvent` は 22 行(R 5 種 × 2、SR 3 種 × 2、SSR 2 種 × 3)
- 行動の前か後かは、列に持たず `Kind` で決める(`Card`・`Item` が前、ほかが後)
- `Param` のイベントで上げるパラメータも、列に持たない。カードのタイプから決める(アシストは表現)
- 参照: `SupportCardId` は `SupportCard`、`CardId` は `Card`、`ProduceItemId` は `ProduceItem`。`CardId`・`ProduceItemId` は `AllowEmpty = true`
- 検証(`IValidatable`): `Order` ≥ 1、`UnlockLevel` ≥ 1。`Card` は `CardId` だけ、`Item` は `ProduceItemId` だけ、ほかは `Value`(1 以上)だけを持つ。`SupportEvent`・`SupportSetting` の率は 0〜10000
- 表をまたぐ検査(`MasterDataInvariantTests`): `SupportEvent` は、すべてのサポートカードに `Order` 1 から連続の行がある。`ProduceItemId` が指す育成アイテムは `InExamPool` が偽。`CardId` が指すカードは `Unique` が真。`CardId`・`ProduceItemId` が指すものの `Plan` は、サポートカードの `Plan` と同じか `Free`。`SupportSetting` は 1 行
- 専用スキルカードかどうかの列は `Card` に足さない。`SupportEvent.CardId` に出てくるカードを専用とみなす([produce-domain.md](../produce-domain.md) 5.3)

## 未決事項

なし（各システムのページと [masterdata-pipeline.md](masterdata-pipeline.md) の未決事項を見る）

## 実装メモ

- 実装 [2026-11-01。計画 `plans/2026-11-01-masterdata-rest.md`]: `masterdata/Definitions/Idol/`・`Support/`（2026-11-03 に 1 型 1 ファイルに分けた。`InitialSetting` は `Common/`）、CSV 9 ファイル。育成アイドル 4 人・サポートカード 10 種。**名前とステータス・アビリティは仮の値**（ユーザーの許可。レアリティごとに段階を付け、SSR は参考作品の最大値に合わせた）
- この計画で名前を付けた enum: `RecommendKind`（`GoodCondition` / `Focus` / `Impression` / `Motivation`）、`SupportType`（`Singing` / `Rhythm` / `Expression` / `Assist`）、`SupportAbilityKind`（`InitialParam` / `ParamBonus` / `MaxHp`）。0 は `Nothing`、あとは書かれた順に 1 から
- 検証の置き場: 行の検査は `IValidatable`、表をまたぐ検査はサーバーのテスト（`MasterDataInvariantTests`）。上に加えて次を検査する: `Idol.Recommend` はプランと合う（`Sense` は `GoodCondition` / `Focus`、`Logic` は `Impression` / `Motivation`）、`UniqueCardId` のカードの `Plan` はアイドルと同じか `Free`、`IdolRecommendDeck` は 4 つのおすすめ効果それぞれに `Order` 1〜3、`CommonDeckCard` は 5 行、`SupportLevelCost` の最後の `Level` + 1 が `SupportLevelCap` の `LimitBreak` 4 の `MaxLevel` と等しい、`SupportLevelCap` はレアごとに 5 行で `MaxLevel` が単調増加、`InitialSupportCard` は重複なし
- `supportLevelCost`（147 行）は `基準 × Level`（R 39・SR 65・SSR 117）で、`Gold` は `SupportPoints` と同じ。テストで全行の式を確かめる
