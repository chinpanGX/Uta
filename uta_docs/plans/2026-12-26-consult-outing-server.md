---
title: 実装計画: 相談・おでかけ 1/2 ドメインとサーバー
status: done
updated: 2026-12-26
spec: ../wiki/systems/produce.md, ../wiki/architecture/produce-domain.md, ../wiki/architecture/server/produce-server.md, ../wiki/architecture/master/produce-tables.md
---

# 実装計画: 相談・おでかけ 1/2 ドメインとサーバー

育成pt・相談・おでかけを、マスタ・エンジン・サーバーで動かす。ルールは [produce.md](../wiki/systems/produce.md) 3.8〜3.10・10.2、作り方は [produce-domain.md](../wiki/architecture/produce-domain.md) 5.2・6.2。画面は [2/2](2026-12-26-consult-outing-client.md)。全体は [索引](2026-12-26-ingame-logic-index.md)。

## この計画で決めたこと

1. **マスタの表 → 保存の形 → エンジン → DTO と RPC → 週の枠の CSV、の順に作る。** 週の枠（`weekActionSlot.csv`）を最後に変えるのは、それより前に相談・おでかけが実際の週に出ると、自動操作のテストが途中で落ちるため。エンジンのテスト（タスク 3）は、行を足したマスタをテストの中で作って動かす
2. **`SupplySetting` の行は、最後の週の枠に合わせた 14 行をタスク 1 で入れる。** 行が無い支給の週は、`MinPt`・`MaxPt` を 0 として扱う（1 回引いて 0 を得る）。支給の週と 1 対 1 であることの検査は、タスク 5 で足す
3. **`FinishAction` の引数は、この計画では `(state, givesOffer, streams)` にする。** サポートのトリガーは 3 本目、不調カードは 5 本目で足す
4. **`OfferPool.Draw` に、省略できる引数 `slotCount` を最後に足す。** 既にある呼び出しは変えない
5. **DTO の組み立ては `ProduceStateResult` に持たせた表示用の値から行う。** エンジンの公開の関数を呼ぶのは `ProduceStateResultFactory` だけにする（今の形と同じ）
6. **自動操作は、相談を選んだら何もせずに終える。** `ProduceBot`・`ProduceDriver` は、局面 `Consult` で「終える」、`CardSelect` で「選ばない」を送る。おでかけは、選べる選択肢のうち番号が最も大きいものを選ぶ（追加の効果を通すため）
7. **2/2 が入るまで、クライアントは相談・おでかけを選べない。** 初級 7 週・中級 8 週・上級 4・9・12 週は支給の枠が無くなるので、体力が減っていなければ進めなくなる。上級 4 週は休めない週なので、必ず進めなくなる。続けて 2/2 を実装する
8. **既存のテストの期待値は、3.7 の表のとおりに書き換える** [決定。2026-12-26。ユーザーの判断]。表に無いテストが落ちたら、止まって報告する

## ユーザーの確認が要ること

なし

## 0. ゲート（自動マージの判定）

### 0.1 受け入れ条件

```gate-accept
dotnet build Uta.slnx -warnaserror
dotnet test --project shared/Uta.Shared.Domain.Tests
dotnet test --project server/Uta.Server.Tests
python3 -I .claude/skills/linting-wiki/lint_wiki.py
local: unity recompile --format json
local: EditMode のテスト（全件）
local: PlayMode のテスト（全件）
```

### 0.2 変更してよい範囲

```gate-scope
masterdata/Definitions/Produce/**
masterdata/csv/**
shared/Uta.Shared.Domain/Produce/**
shared/Uta.Shared.Domain.Tests/Produce/**
shared/Uta.Shared.Contracts/Produce/**
server/Uta.Server/Api/**
server/Uta.Server/Application/Produce/**
server/Uta.Server/Infrastructure/MasterData/**
server/Uta.Server/Infrastructure/Produce/**
server/Uta.Server.Tests/**
client/uta/Assets/Scripts/MasterData/Generated/**
client/uta/Assets/StreamingAssets/MasterData/masterdata.bytes
client/uta/Assets/StreamingAssets/MasterData/masterdata.manifest.json
client/uta/Assets/Tests/EditMode/ProduceMapperTests.cs
client/uta/Assets/Tests/EditMode/MasterDataLoaderTests.cs
client/uta/Assets/Tests/EditMode/Fakes/**
```

### 0.3 止まる条件

```gate-stop
- 仕様・ADR と食い違った、仕様に書いていない挙動を決める必要が出た
- テストを消す・緩める・スキップする、許容値を緩めたくなった
- 3.7 の「期待値の書き換え」の表に無い期待値を書き換える必要が出た
- 変更してよい範囲（0.2。この計画のファイルと 0.4 のページは含む）の外を変える必要が出た
- 受け入れ条件（0.1）が、直しても通らない
```

### 0.4 wiki・ADR の更新対象

```gate-wiki
uta_docs/wiki/architecture/master/produce-tables.md
uta_docs/wiki/architecture/master/README.md
uta_docs/wiki/architecture/produce-domain.md
uta_docs/wiki/architecture/server/produce-server.md
uta_docs/wiki/architecture/api-design.md
```

## 1. 目的と前提

- 関係する ADR: [0007](../wiki/decisions/0007-masterdata-with-addons.md)（マスタは `masterdata/` の定義から生成する）、[0008](../wiki/decisions/0008-shared-domain-and-onion.md)（クライアントはシードを持たない）
- 言語とファイルの決まりは [索引](2026-12-26-ingame-logic-index.md)
- 生成物（`Generated/`・`masterdata.bytes`）は手で直さない。`powershell -NoProfile -File masterdata/gen.ps1 master-gen` が作る
- 範囲外: 画面、サポートカードの発動、不調カード、再抽選、相談の値段を下げるアビリティ

## 2. 触るファイル

`D/` は `shared/Uta.Shared.Domain/Produce/`、`DT/` は `shared/Uta.Shared.Domain.Tests/Produce/`、`S/` は `server/Uta.Server/`、`ST/` は `server/Uta.Server.Tests/`、`C/` は `shared/Uta.Shared.Contracts/Produce/` を指す。

| タスク | 操作 | パス | 中身 |
|---|---|---|---|
| 1 | 作成 | `masterdata/Definitions/Produce/` の `SupplySetting.cs`・`ConsultSetting.cs`・`OutingEvent.cs`・`OutingOption.cs`・`OutingGroup.cs`・`OutingEffect.cs` | 3.1 |
| 1 | 作成 | `masterdata/csv/` の `supplySetting.csv`・`consultSetting.csv`・`outingEvent.csv`・`outingOption.csv` | 3.1 |
| 1 | 変更 | `masterdata/Definitions/Produce/Scenario.cs`・`ExamRankReward.cs`、`masterdata/csv/scenario.csv`・`examRankReward.csv` | 3.1 |
| 1 | 変更 | `D/` の `ProduceEnums.cs`・`ProduceRows.cs`・`ProduceMasterRows.cs`・`ProduceDefinitions.cs`・`ProduceCatalog.cs` | 3.2 |
| 1 | 変更 | `S/Infrastructure/MasterData/ProduceCatalogFactory.cs`、`DT/` の `TestProduceMaster.cs`・`ProduceCatalogTests.cs`・`ProduceAdvancedScenarioTests.cs`・`ProduceEngineExamTests.cs`・`ProduceEngineStartTests.cs`・`ProduceEngineDrinkTests.cs`（後ろの 4 つは `ScenarioRow` の引数だけ）、`ST/MasterData/MasterDataTests.cs`・`MasterDataInvariantTests.cs` | 3.2・3.7・5.2 |
| 1 | 生成 | `S/Infrastructure/MasterData/Generated/**`・`masterdata.bytes`、`client/uta/Assets/Scripts/MasterData/Generated/**`、`client/uta/Assets/StreamingAssets/MasterData/masterdata.bytes` | `master-gen` が書く |
| 2 | 変更 | `D/` の `ProduceState.cs`・`ProduceSnapshot.cs`・`ProduceStateComparer.cs`、`S/Infrastructure/Produce/ProduceStateBlobs.cs`・`ProduceStateSerializer.cs`、`S/Application/Produce/ProduceVersions.cs` | 3.3 |
| 2 | 変更 | `DT/ProduceSnapshotTests.cs`、`ST/Infrastructure/ProduceStateSerializerTests.cs`、`ST/Integration/ProduceStartTests.cs` | 3.7・5.2 |
| 3 | 変更 | `D/` の `ProduceEngine.cs`・`ProduceCommand.cs`・`ProduceRules.cs`・`OfferPool.cs`・`ProduceCatalog.cs` | 3.4 |
| 3 | 作成 | `D/ProduceViews.cs`（表示用の値の型） | 3.4 |
| 3 | 作成・変更 | `DT/ProduceEngineConsultTests.cs`・`ProduceEngineOutingTests.cs`（作成）、`ProduceBot.cs`・`ProduceCatalogTests.cs`・`ProduceEngineWeekTests.cs`・`ProduceEngineDrinkTests.cs`・`ProduceReplayTests.cs`・`ProduceSnapshotTests.cs`（変更） | 3.7・5.2 |
| 4 | 作成 | `C/` の `ConsultActionKind.cs`・`ExecuteConsultActionRequest.cs`・`SelectCardRequest.cs`・`OutingDto.cs`・`OutingOptionDto.cs`・`ConsultDto.cs`・`ConsultItemDto.cs`・`CardSelectDto.cs` | 3.5 |
| 4 | 変更 | `C/ProduceStateResponse.cs`・`IProduceService.cs`、`S/Api/ProduceService.cs`・`ProduceResponseMapper.cs`、`S/Application/Produce/` の `ProduceStateResult.cs`・`ProduceStateResultFactory.cs`・`ProduceCommandNormalizer.cs` | 3.5 |
| 4 | 変更 | `ST/Api/ProduceResponseMapperTests.cs`・`Integration/Support/ProduceDriver.cs`、`client/uta/Assets/Tests/EditMode/ProduceMapperTests.cs`・`Fakes/TestProduce.cs`・`Fakes/FakeProduceService.cs` | 3.5・3.7 |
| 5 | 変更・生成 | `masterdata/csv/weekActionSlot.csv` と生成物 | 3.6 |
| 5 | 変更 | `D/ProduceCatalog.cs`、`DT/ProduceAdvancedScenarioTests.cs`・`ProduceIntermediateScenarioTests.cs`・`ProduceCatalogTests.cs`、`ST/MasterData/MasterDataTests.cs`・`MasterDataInvariantTests.cs`、`ST/Integration/ProduceOperationTests.cs`、`client/uta/Assets/Tests/EditMode/MasterDataLoaderTests.cs` | 3.6・3.7・5.2 |
| 6 | 生成 | タスク 1〜4 で足した `shared/`・`client/` の `.cs` の `.meta` | Unity が作る |
| 6 | 変更 | 0.4 の wiki | 3.8 |

## 3. 型とシグネチャ

### 3.1 マスタの定義と CSV

定義は `ClassOption.cs` と同じ形（`[MemoryTable("<先頭小文字の名前>"), MessagePackObject(true)]`、`{ get; init; }`、`IValidatable<T>`）で書く。列・主キー・検証は [produce-tables.md](../wiki/architecture/master/produce-tables.md) 2.1 の表のとおり。列の順は次のとおり。

| 定義 | 列の順（型。書いていないものは `int`） |
|---|---|
| `SupplySetting` | `ScenarioId`（主キー 0。`[Exists]`）、`Week`（主キー 1）、`MinPt`、`MaxPt` |
| `ConsultSetting` | `Id`（主キー）、`CardPtN`、`CardPtR`、`CardPtSR`、`CardPtSSR`、`DrinkPtFree`、`DrinkPtPlan`、`DiscountPercent`、`EnhancePt`、`RemovePt`、`CostStepPt` |
| `OutingEvent` | `OutingEventId`（主キー）、`Name`（`string`。`[Unique]`）、`Group`（`OutingGroup`） |
| `OutingOption` | `OutingEventId`（主キー 0。`[Exists]`）、`Order`（主キー 1）、`PtCost`、`HpRecoverPercent`、`Effect`（`OutingEffect`） |
| `Scenario` に足す | `LessonClearPt`、`FinishingClearPt`（最後の列） |
| `ExamRankReward` に足す | `Pt`（最後の列） |

2 つの enum は `ActionKind.cs` と同じ形で、どのメンバーにも `[InputName]` を付ける。`OutingGroup`: `Nothing` 0・`BeforeMidExam` 1・`AfterMidExam` 2。`OutingEffect`: `Nothing` 0・`Drink` 1・`CardOffer` 2・`EnhanceCard` 3・`RemoveCard` 4・`ChangeCard` 5。

CSV は、既にあるものと同じ 4 行の見出し（表の名前、出典、型、列名）を付ける。出典は `uta_docs/wiki/systems/produce.md`。データの行:

```
supplySetting: 2,2,40,60 / 2,4,40,60 / 2,8,40,60 / 2,11,40,60
               3,2,40,60 / 3,3,40,60 / 3,5,40,60 / 3,9,40,60 / 3,11,40,60 / 3,14,40,60
               4,3,95,105 / 4,6,95,105 / 4,13,145,155 / 4,16,0,0
consultSetting: 1,50,80,150,200,50,80,30,100,100,25
outingEvent: 1,川沿いの散歩,BeforeMidExam / 2,小さな映画館,BeforeMidExam / 3,古い楽器店,BeforeMidExam
             4,高台の公園,AfterMidExam / 5,朝の市場,AfterMidExam / 6,雨やどりの喫茶店,AfterMidExam
outingOption: 1,1,0,20,Nothing / 1,2,50,30,Drink / 1,3,100,40,EnhanceCard
              2,1,0,20,Nothing / 2,2,50,20,CardOffer / 2,3,100,40,ChangeCard
              3,1,0,10,Nothing / 3,2,50,20,RemoveCard / 3,3,100,30,EnhanceCard
              4,1,0,30,Nothing / 4,2,50,40,Drink / 4,3,100,60,EnhanceCard
              5,1,0,30,Nothing / 5,2,50,40,CardOffer / 5,3,100,50,RemoveCard
              6,1,0,20,Nothing / 6,2,50,30,RemoveCard / 6,3,100,50,ChangeCard
scenario の LessonClearPt・FinishingClearPt: 4 行とも 30,50
examRankReward の Pt: Mid 1〜3 位は 125・100・75、Final は 3 行とも 0
```

`/` は行の区切り。ファイルでは 1 行ずつ書く。`Nothing` は、CSV では `Nothing` と書く。

### 3.2 ドメインの行・定義・カタログ

`ProduceEnums.cs` に、3.1 と同じ `OutingGroup`・`OutingEffect` を足す。`ProducePhase` に `Consult = 8`・`CardSelect = 9`、`WeekChoiceKind` に `Outing = 5`・`Consult = 6`、`OperationKind` に `CardSelectPick = 16`・`CardSelectDecline = 17` を足す。

`ProduceRows.cs`（どれも `readonly struct`。引数は列の順。既にある行と同じ形）:

```csharp
SupplySettingRow(int scenarioId, int week, int minPt, int maxPt)
ConsultSettingRow(int id, int cardPtN, int cardPtR, int cardPtSR, int cardPtSSR, int drinkPtFree, int drinkPtPlan, int discountPercent, int enhancePt, int removePt, int costStepPt)
OutingEventRow(int outingEventId, OutingGroup group)            // Name は持たない（ドメインは使わない）
OutingOptionRow(int outingEventId, int order, int ptCost, int hpRecoverPercent, OutingEffect effect)
ScenarioRow(…, int lessonClearPt, int finishingClearPt)         // 最後に 2 つ足す
ExamRankRewardRow(ExamKind examKind, int rank, int paramAll, int pt)
```

`ProduceMasterRows` に、`SupplySettings`・`ConsultSettings`・`OutingEvents`・`OutingOptions` を足す（既にあるものと同じ形。既定値は空の配列）。

`ProduceDefinitions.cs`:

```csharp
public sealed class OutingOptionDefinition { public OutingOptionDefinition(int ptCost, int hpRecoverPercent, OutingEffect effect); /* 同名のプロパティ 3 つ */ }

public sealed class OutingEventDefinition
{
    public OutingEventDefinition(int outingEventId, OutingGroup group, IReadOnlyList<OutingOptionDefinition> options);
    public int OutingEventId { get; }
    public OutingGroup Group { get; }
    public IReadOnlyList<OutingOptionDefinition> Options { get; }   // Order の昇順
}

public sealed class ConsultDefinition
{
    // 引数は ConsultSettingRow の Id を除いた順
    public int GetCardPt(Rarity rarity);        // N・R・SR・SSR のほかは ArgumentOutOfRangeException
    public int GetDrinkPt(Plan plan);           // Free なら DrinkPtFree、ほかは DrinkPtPlan
    public int DiscountPercent { get; }
    public int EnhancePt { get; }
    public int RemovePt { get; }
    public int CostStepPt { get; }
}
```

- `WeekDefinition` の最後の引数に `int supplyMinPt, int supplyMaxPt`（プロパティ `SupplyMinPt`・`SupplyMaxPt`）を足す。行が無ければ 0
- `ScenarioDefinition` の、`clearDrinkRatePerTenThousand` の次に `int lessonClearPt, int finishingClearPt` を足す

`ProduceCatalog` に足す公開のメンバー:

```csharp
public ConsultDefinition Consult { get; }
public IReadOnlyList<int> GetOutingEventIds(OutingGroup group);   // 昇順
public OutingEventDefinition GetOutingEvent(int outingEventId);   // 無ければ KeyNotFoundException
public int GetExamRankPt(ExamKind kind, int rank);                // GetExamRankParamAll と同じ形。無ければ 0
```

`ProduceCatalog.Create` で足す検査（`Problem` に渡す文）。主キーの重複は、足す 4 つの表も、今の表と同じく `Index`・`IndexComposite` で見る:

| 検査 | 文 |
|---|---|
| `ConsultSetting` が 1 行でない | `ConsultSetting: 1 行でなければならない` |
| `ConsultSetting` の `DiscountPercent` が 0〜100 の外、ほかの値が負 | `ConsultSetting: 値が範囲外` |
| `OutingOption` の `OutingEventId` が無い | `OutingOption <EventId>/<Order>: OutingEvent がない` |
| `OutingEvent` の `Group` が `Nothing`、または選択肢が 0 | `OutingEvent <EventId>: Group か選択肢がない` |
| `PtCost` が 0 で `Effect` が `Nothing` の選択肢が、イベントごとにちょうど 1 つでない | `OutingEvent <EventId>: 必ず選べる選択肢が 1 つでない` |
| 2 つのグループのどちらかにイベントが無い | `OutingEvent: <Group> のイベントがない` |
| `SupplySetting` の `MinPt` < 0、`MaxPt` < `MinPt` | `SupplySetting <ScenarioId>/<Week>: 範囲が不正` |

`BuildWeek` の「未対応の行動」の検査は、タスク 1 では変えない（タスク 3 で `Outing`・`Consult` を許す）。

`ProduceCatalogFactory` と `TestProduceMaster.LoadRows` に、足した行と列の詰め替えを足す。`outingEvent.csv` の `Group` は 3 列目（添字 2）。

### 3.3 状態と保存の形

`ProduceState` に足すもの（`set` は `internal`。並びの操作は `internal` のメソッド）:

```csharp
public int ProducePt { get; internal set; }
public int OutingEventId { get; internal set; }                    // 無ければ 0
public int OutingOptionIndex { get; internal set; }                // 無ければ -1。コンストラクターで -1 にする
public IReadOnlyList<int> ConsultCards { get; }
public IReadOnlyList<int> ConsultDrinks { get; }
public int ConsultDiscountIndex { get; internal set; }             // 無ければ -1。コンストラクターで -1 にする
public IReadOnlyList<int> ConsultSoldIndexes { get; }
public bool InConsult { get; internal set; }
public bool ConsultEnhanced { get; internal set; }
public bool ConsultRemoved { get; internal set; }
public int ConsultEnhanceCount { get; internal set; }
public int ConsultRemoveCount { get; internal set; }

internal void SetConsultItems(IReadOnlyList<int> cardIds, IReadOnlyList<int> drinkIds, int discountIndex);   // 交換した品の並びも空にする
internal void AddConsultSold(int itemIndex);
internal void ClearWeekEvents();   // OutingEventId 0、OutingOptionIndex -1、品の並び 3 つを空、ConsultDiscountIndex -1、InConsult・ConsultEnhanced・ConsultRemoved を偽
internal void RemoveCard(int instanceId);
internal void EnhanceCard(int instanceId);   // 同じ位置に、Enhanced が真の CardInstance を置く
```

- `ProduceSnapshot`: [produce-domain.md](../wiki/architecture/produce-domain.md) 6.2 の表の「相談・おでかけ」の 12 個を、`Operations` の次に、表の順で足す。`OutingOptionIndex`・`ConsultDiscountIndex` の既定値は `-1`。`From` と `ToState` で写す
- `ToState` の検査: 並び 3 つが `null` でない。`ConsultCards` は `catalog.Cards.CardIds`、`ConsultDrinks` は `catalog.DrinkIds` に、`LessonSnapshot.RequireId` で通す。`OutingEventId` が 0 でなければ `GetOutingEvent` で引けること（`KeyNotFoundException` を `ArgumentException` に替える）
- `ProduceStateComparer.Describe`: `produceItems=` の次に、次の 3 行を足す

```csharp
lines.Add("producePt=" + Text(state.ProducePt));
lines.Add("outing=" + Text(state.OutingEventId) + "," + Text(state.OutingOptionIndex));
lines.Add("consult=" + Ids(state.ConsultCards) + ";" + Ids(state.ConsultDrinks) + ";" + Text(state.ConsultDiscountIndex) + ";" + Ids(state.ConsultSoldIndexes)
    + ";" + (state.InConsult ? "1" : "0") + (state.ConsultEnhanced ? "1" : "0") + (state.ConsultRemoved ? "1" : "0")
    + ";" + Text(state.ConsultEnhanceCount) + "," + Text(state.ConsultRemoveCount));
```

- `ProduceSnapshotBlob` の最後のキーに、同じ 12 個を同じ順で足す。`ProduceStateSerializer` の両方向の変換にも足す
- `ProduceVersions`: `StateVersion` 2 → 3、`RuleVersion` 5 → 6

### 3.4 エンジン

`ProduceCommand` に足すもの:

```csharp
public static ProduceCommand ChooseOuting(int slotIndex, int optionIndex);   // ChooseWeekAction, slotIndex, optionIndex, -1
public static ProduceCommand ConsultExchange(int itemIndex);
public static ProduceCommand ConsultEnhance(int instanceId);
public static ProduceCommand ConsultRemove(int instanceId);
public static ProduceCommand ConsultFinish();
public static ProduceCommand CardSelectPick(int instanceId);
public static ProduceCommand CardSelectDecline();
```

使わない引数は 0（`ChooseOuting` の 3 つ目だけ -1）。

`ProduceViews.cs`（どちらも `readonly struct`。引数はプロパティの順）:

```csharp
public readonly struct OutingOption { int Index; int PtCost; int HpRecoverPercent; OutingEffect Effect; bool Selectable; }
public readonly struct ConsultItem { int Index; bool IsDrink; int ItemId; int Price; bool Discounted; bool Sold; bool Selectable; }
```

`OfferPool.Draw(ProduceCatalog catalog, IReadOnlyList<int> candidates, IRandom random, int slotCount = ProduceRules.OfferSlotCount)`。`ProduceRules` に `public const int ConsultCardCount = 4;` と `public const int ConsultDrinkCount = 4;` を足す。

`ProduceEngine` の公開の関数（局面が違えば `InvalidOperationException`。`RequireWeekSelect` と同じ形の `RequirePhase(state, phase)` を足す）:

| 関数 | 局面 | 返すもの |
|---|---|---|
| `IReadOnlyList<OutingOption> GetOutingOptions(ProduceState state)` | `WeekSelect` | その週のイベントの選択肢。`OutingEventId` が 0 なら空 |
| `IReadOnlyList<ConsultItem> GetConsultItems(ProduceState state)` | `Consult` | カード、ドリンクの順 |
| `int GetConsultEnhanceCost(ProduceState state)` / `GetConsultRemoveCost` | 問わない | `EnhancePt + CostStepPt × ConsultEnhanceCount`（削除も同じ形） |
| `IReadOnlyList<int> GetEnhanceableCards(ProduceState state)` / `GetRemovableCards` / `GetChangeableCards` | 問わない | インスタンス ID の昇順 |
| `IReadOnlyList<int> GetSelectableCards(ProduceState state)` | `CardSelect` | 選んだ選択肢の `Effect` に合う上の 3 つのどれか |

処理は [produce-domain.md](../wiki/architecture/produce-domain.md) 5.2 のとおり。今のコードから変えるところ:

- **`Apply`** の局面の `switch` に、`Consult`・`CardSelect` の `case` を足す（今の `default` は `ApplyLesson`）
- **`ApplyWeekSelect`** の `Outing`・`Consult` は、支給・休むと同じく、最初に `state.ClearClassOptionParams()` を呼ぶ
- `ConsultItem.Selectable` は、`Sold` が偽で、`Price` ≤ `state.ProducePt`
- **`GetWeekChoices`**: `ActionKind.Outing` → `WeekChoiceKind.Outing`、`ActionKind.Consult` → `WeekChoiceKind.Consult`。どちらも選べる
- **`BeginWeek`** の `WeekKind.Action`: 授業の抽選の後に、次を行う。どれも `Week` ストリーム
  1. `week.Actions` に `Outing` があれば、グループを決めてイベントを 1 回引く。中間試験の週は、`scenario.Weeks` の中の `Kind` が `MidExam` の週。`state.Week` がそれより小さければ `BeforeMidExam`、ほかは `AfterMidExam`（中間試験の週が無いシナリオは、`MasterDataInvariantTests` の検査により `Outing` を持たない。コードの上では `AfterMidExam` にする）
  2. `week.Actions` に `Consult` があれば、カードを引く（`OfferPool.GetCandidates` → `OfferPool.Draw(…, ConsultCardCount)`）→ ドリンクを最大 `ConsultDrinkCount` 回、残っている候補から `NextInt` で引いて外す → 品の数が 1 以上なら割引の番号を `NextInt(品の数)` で引く → `SetConsultItems`
- **`GainDrink`** から、候補を作る部分を `List<int> GetDrinkCandidates(ProduceState state)` に分ける。相談でも使う
- **`FinishAction(ProduceState state, bool givesOffer, IRandomStreamSource streams)`**（`private`）: `givesOffer` なら `DrawOffer` → `ProceedAfterRewards`。授業・支給・休む・レッスンの終わりが、`DrawOffer`・`ProceedAfterRewards`・`EndWeek` を直接呼ぶ代わりにこれを呼ぶ
- **支給**: `state.ProducePt += week.SupplyMinPt + NextInt(week.SupplyMaxPt − week.SupplyMinPt + 1)` → `GainDrink` → `FinishAction(state, true, streams)`
- **`FinishLesson`**: クリアしたとき、ドリンクの率の判定の前に、`setup.Kind` が `Finishing` なら `scenario.FinishingClearPt`、ほかは `scenario.LessonClearPt` を足す
- **`AddRankReward`**: `state.ProducePt += catalog.GetExamRankPt(report.Kind, report.Rank)`
- **`ProceedAfterRewards`**: `PendingDrinkId != 0` → `DrinkOrganize`、次に `InConsult` → `Consult`、次に選択肢 → `CardOffer`、最後に `EndWeek`
- **`EndWeek`**: `state.ClearWeekEvents()` を足す
- **`ApplyWeekSelect`** の `Outing`: `Arg2` が範囲の外か、選べない選択肢なら `InvalidArgument`。受けたら、払う → 回復（`ProduceFormulas.Heal(state.Hp, state.MaxHp * percent / 100, state.MaxHp)`）→ 効果。強化・削除・チェンジは `OutingOptionIndex` を入れ、局面を `CardSelect` にして止まる
- **`ApplyWeekSelect`** の `Consult`: `InConsult` を真にして `ProceedAfterRewards`
- **`Apply`** の種類の判定: 相談の 4 種は `Consult`、`CardSelectPick`・`CardSelectDecline` は `CardSelect` でなければ `UnexpectedPhase`
- **`CardSelectPick`**: `GetSelectableCards` に無ければ `InvalidArgument`。受けたら効果 → `OutingOptionIndex` を -1 → `FinishAction(state, false, streams)`。`CardSelectDecline` は効果を行わずに同じ
- **チェンジ**: 後のカードの候補 = `OfferPool.GetCandidates`（元のカードが入ったままのデッキで求める）のうち、レアが同じで、ID が違うもの。`NextInt` で 1 枚引く → 元のカードを `RemoveCard` → `new CardInstance(state.NextInstanceId, 後のカード, 元の Enhanced)` を足す → `NextInstanceId` を 1 足す
- 固有スキルカードの 1 枚は、`Idol.UniqueCardId` と同じ `CardId` のうち、`InstanceId` が最も小さいもの

`BuildWeek` の「未対応の行動」の検査から、`Outing`・`Consult` を外す。

### 3.5 DTO と RPC

型とキーは [produce-server.md](../wiki/architecture/server/produce-server.md) 6.1 の段 A の表のとおり。形は `DiscardDrinkRequest`（`[SerializationConstructor]`、キーは 0 から）。

- `ProduceStateResponse`: コンストラクターの最後に `int producePt, OutingDto outing, ConsultDto consult, CardSelectDto cardSelect`（キー 21〜24）。`Common` は `[Key(25)]`
- `IProduceService` の最後に `ExecuteConsultActionAsync(ExecuteConsultActionRequest request)`・`SelectCardAsync(SelectCardRequest request)`（どちらも `UnaryResult<ProduceStateResponse>`）
- `ProduceService.ExecuteConsultActionAsync`: `Exchange` → `ConsultExchange(request.ItemIndex)`、`Enhance`・`Remove` → `request.CardInstanceId`、`Finish` → `ConsultFinish()`、ほかは `BusinessException(ProduceErrors.InvalidArgument, "invalid kind")`
- `ProduceService.SelectCardAsync`: `CardInstanceId` が 0 なら `CardSelectDecline()`、ほかは `CardSelectPick`
- `ProduceCommandNormalizer`: `WeekChoiceKind.Outing => ProduceCommand.ChooseOuting(slot, raw.Arg2)`
- `ProduceStateResult` の最後に、`IReadOnlyList<OutingOption> OutingOptions`、`ConsultView? Consult`、`IReadOnlyList<int> SelectableCards`、`OutingEffect SelectEffect` を足す。同じファイルに `public sealed record ConsultView(IReadOnlyList<ConsultItem> Items, int EnhanceCost, int RemoveCost, IReadOnlyList<int> EnhanceableCards, IReadOnlyList<int> RemovableCards);` を置く。`ProduceStateResultFactory` が、局面が合うときだけエンジンの関数で埋める。`SelectEffect` は、`CardSelect` のとき、選んだ選択肢の `Effect`（ほかは `Nothing`）。進行中のセッションが無いとき（`State` が `null`）の組み立ても直す
- `ProduceResponseMapper`: `Outing` は、`WeekSelect` で `OutingOptions` が 1 つ以上あるときだけ作る。`Consult`・`CardSelect` は、その局面のときだけ作る。`EnhanceUsed`・`RemoveUsed` は `State` の `ConsultEnhanced`・`ConsultRemoved` から写す。無いときは `null!`。`State` が `null` の応答は `0, null!, null!, null!`
- `FakeProduceService`・`TestProduce` は、新しい引数を既定値（0・`null`）で通す

### 3.6 週の枠

`weekActionSlot.csv` を、次の 13 週だけ置き直す。`Order` は書いた順に 1 から。ほかの行は変えない。

| シナリオ | 週と行動 |
|---|---|
| 2（初級） | 4: Supply・Outing・Consult ／ 7: Outing・Consult ／ 11: Supply・Outing・Consult |
| 3（中級） | 3: Supply・Outing ／ 5: Supply・Outing・Consult ／ 8: Outing・Consult ／ 11: Supply・Outing ／ 14: Supply・Outing・Consult |
| 4（上級） | 4: Outing・Consult ／ 6: Supply・Consult ／ 9: Outing・Consult ／ 12: Outing ／ 13: Supply・Outing ／ 16: Supply・Outing・Consult |

合計は 70 行。`ProduceCatalog.BuildWeek` に、`Supply` の枠がある週に `SupplySetting` の行が無ければ `<週>: SupplySetting がない`、枠が無いのに行があれば `<週>: Supply の枠がないのに SupplySetting がある` を足す。

### 3.7 期待値の書き換え

書き換えてよいのは、この表だけ。

| タスク | テスト | 変更 |
|---|---|---|
| 1 | `ScenarioRow`・`ExamRankRewardRow`・`ScenarioDefinition`・`WeekDefinition` を直に作っているテスト（`ProduceCatalogTests` と、2章のタスク 1 で「引数だけ」とした 4 つ） | 引数を足すだけ（期待値は変えない） |
| 2 | `ProduceStartTests.Start_InitialHoldings_ReturnsWeekSelect` | `state_version` 2 → 3、`rule_version` 5 → 6 |
| 3 | `ProduceEngineWeekTests.Choose_UnsupportedKind_Rejected` の `ConsultFinish` の行 | `InvalidArgument` → `UnexpectedPhase`（週の選択では局面が違うため） |
| 3 | `ProduceEngineDrinkTests.Supply_DrawsDrinkBeforeOffer` | 引いたストリームの並びの先頭に、育成pt の `Week` の 1 回を足す |
| 3 | `ProduceEngineDrinkTests.Supply_NoCandidate_GainsNothingAndDrawsNothing` | 同じ。`Offer` の前に、育成pt の `Week` の 1 回を足す |
| 3 | `ProduceCatalogTests.Create_OutingSlot_Throws` と、`AddOutingSlot` を使う 342 行のテスト | 「未対応」になる行動を、`Outing` から `(ActionKind)99` に替える。名前も `Create_UnsupportedActionSlot_Throws`・`AddUnsupportedSlot` に変える |
| 4 | `ProduceMapperTests`・`ProduceResponseMapperTests` | 引数を足すだけ |
| 5 | `MasterDataTests`（191 行） | `WeekActionSlotTable.Count` 52 → 70 |
| 5 | client の `MasterDataLoaderTests`（34 行） | 同じ |
| 5 | `ProduceIntermediateScenarioTests.Week_MatchesSpec` の 3・5・8・11・14 週 | `ActionKind[]` を 3.6 のとおりにする |
| 5 | `ProduceAdvancedScenarioTests.Week_MatchesSpec` の 4・6・9・12・13・16 週 | 同じ |

### 3.8 wiki

- `produce-tables.md` 2.1、`produce-domain.md` 5.2・6.2（相談・おでかけの行）・5章の `CardSelect`、`produce-server.md` 6.1（段 A）の「未実装」を外し、実装済みの日付を書く。`produce-server.md` の `Common`・バージョン・Contracts の enum の数を直す
- `produce-domain.md` 8章の RPC の一覧と Response の表に、足したものを書く。「まだ宣言しない」から 2 つの RPC を外す
- `produce-tables.md` 2章: 見出しの「未実装」を、2.2・2.3 の見出しへ移す。1章の「MVP の行動は 3 種類だけで」を、今の 5 種類に合わせて直す
- `produce-domain.md` 1章の末尾の「例外は 2026-12-26 に設計した部分」から、相談・おでかけ・支給の育成pt の分を外す
- `produce-domain.md` 5章の「相談中は MVP の後」、6章の「6.2(未実装)」のうち相談・おでかけの分も直す
- `produce-server.md` 5章の操作の RPC の一覧と、引数をそろえる処理の説明に、足したものを書く
- `api-design.md`: 「MVP で作らない RPC」から 2 つの RPC を外す。`Common` の説明とエラーの表の「操作の 5 つ」を「操作の 7 つ」にし、「足したら」「未実装」の文を消す
- `master/README.md`: 表の数、合計、索引の表に 4 つの表を足し、「設計だけ」から外す

## 4. タスク

### タスク 1: マスタの表とカタログ

参照: 3.1・3.2・3.7。

1. 3.1 の定義と CSV を作り、`powershell -NoProfile -File masterdata/gen.ps1 master-gen` を回す
2. 3.2 のとおり、行・定義・カタログ・詰め替えを足す
3. 5.2 のタスク 1 のテストを足す

境界の扱い: `SupplySetting` の行が無い週は 0〜0。支給の枠が無い週に行があっても、このタスクではエラーにしない。

### タスク 2: 状態と保存の形

参照: 3.3・3.7。

1. 3.3 のとおり、状態・写し・比べる行・Blob を足し、バージョンを上げる
2. 5.2 のタスク 2 のテストを足す

境界の扱い: 並びが空なら空の配列を保存する。無い番号の -1 は、そのまま往復させる。

### タスク 3: エンジン

参照: 3.4・3.7。

1. 3.4 のとおり直す
2. `ProduceBot.Next` に、`Outing`・`Consult` の選び方と 2 つの局面を足す（決めたこと 6）。`choices[0]` で決める今の形は変えない
3. 5.2 のタスク 3 のテストを足す

境界の扱い:

| 場面 | 扱い |
|---|---|
| 育成pt がちょうど費用と同じ | 選べる |
| 相談のカードの候補が 4 枚より少ない | 引けた分だけ並べる。品が 0 なら割引を引かない |
| 交換で 4 つ目のドリンクを得た | `DrinkOrganize` に入り、捨てると `Consult` に戻る |
| `CardSelectPick` で対象でないカード | `InvalidArgument`。状態も乱数も変えない |
| おでかけでドリンクの候補が 0 | 乱数を引かずに得ない |
| 試験の再挑戦 | 育成pt は変わらない |

### タスク 4: DTO と RPC

参照: 3.5・3.7。

1. 3.5 の型を作り、応答・RPC・写しを直す
2. `ProduceDriver` に、`Outing`・`Consult` の選び方と 2 つの局面を足す（決めたこと 6）
3. 5.2 のタスク 4 のテストを足す

境界の扱い: 相談の品は、局面が `Consult` になるまで返さない。

### タスク 5: 週の枠

参照: 3.6・3.7。

1. `weekActionSlot.csv` を直し、`master-gen` を回す
2. `ProduceCatalog.BuildWeek` の検査と、`MasterDataInvariantTests` の検査を足す
3. 3.7 のタスク 5 の期待値を書き換え、5.2 のタスク 5 のテストを足す

### タスク 6: Unity の確認と wiki

参照: 3.8。進行役が行う。コマンドは [running-unity](../../.claude/skills/running-unity/SKILL.md)。

1. `client/uta` で `unity recompile --format json` を回し、作られた `.meta` をコミットに入れる
2. EditMode のテストを全件回す
3. ローカルのサーバーを、この変更のコードで起動する。PlayMode のテストを全件回し、サーバーを止める
4. 3.8 のとおり wiki を直す

## 5. 動作検証

### 5.1 タスクごとの確かめ方

タスク 1〜5 は、どれも次の 3 つを回す。サーバーのテストは Docker が要る。

| コマンド | 期待する結果 |
|---|---|
| `dotnet build Uta.slnx -warnaserror` | 警告 0・エラー 0 |
| `dotnet test --project shared/Uta.Shared.Domain.Tests` | 失敗 0。そのタスクで足したテストが走っている |
| `dotnet test --project server/Uta.Server.Tests` | 失敗 0。そのタスクで足したテストが走っている |

タスク 1・5 は、`powershell -NoProfile -File masterdata/gen.ps1 check` が終了コード 0 で終わることも見る。タスク 6 は、`unity recompile` がエラー 0、EditMode・PlayMode が失敗 0（`ProduceShortestScenarioTests` を含む）、Lint が終了コード 0。

### 5.2 足すテストケース

| タスク | テスト | 見ること |
|---|---|---|
| 1 | `ProduceCatalogTests` に 7 件 | 3.2 の検査の表の 1 行ごとに、崩した行でその文の例外が出る |
| 1 | `MasterDataInvariantTests` に 3 件 | `ConsultSetting` が 1 行。2 つのグループのどちらにもイベントがある。必ず選べる選択肢が、イベントごとに 1 つ |
| 1 | `ProduceCatalogTests.Create_ConsultAndOuting_MatchesSpec` | 値段（N 50・R 80・SR 150・SSR 200、ドリンク 50・80）、前半のイベントが 1〜3、後半が 4〜6、O03 の 50pt が回復 20% と `RemoveCard` |
| 1 | `MasterDataTests` に 1 件 | 足した 4 表の行数（14・1・6・18） |
| 1 | `MasterDataTests.EnumMirrors_MatchDomain` に追加 | `OutingGroup`・`OutingEffect` |
| 2 | `ProduceSnapshotTests.RoundTrip_ConsultAndOuting_SameState` | 12 個の項目に既定でない値を入れ、写して戻しても `Diff` が空 |
| 2 | `ProduceStateSerializerTests.Serializer_ConsultAndOuting_RoundTrip` | サーバーの保存の往復で落ちない |
| 3 | `ProduceEngineConsultTests` | 次の 12 件: 品がカード 4・ドリンク 4 で重ならない。割引の値段が切り捨て（80 → 56）。交換でデッキに未強化で入り、同じ品は 2 回目に拒否。育成pt の不足で拒否。4 つ目のドリンクで整理に入り、相談に戻る。強化が 1 回の相談で 1 回まで。費用が 100 → 125 と上がり、次の相談に引き継ぐ。強化と削除を別々に数える。固有スキルカードの最初の 1 枚は削除できず、2 枚目はできる。強化済みのカードは強化できない。「終える」で次の週へ進む。相談の外の操作は `UnexpectedPhase` |
| 3 | `ProduceEngineOutingTests` | 次の 10 件: 前半の週は 1〜3、後半の週は 4〜6 から引く。回復が `floor(最大体力 × %)` で最大体力で止まる。育成pt の不足で選べない。ドリンク。カード獲得で `CardOffer`。強化・削除・チェンジで `CardSelect` に止まる。選ばないと育成pt が戻らない。チェンジで同じレアの違うカードになり、強化を引き継ぎ、新しいインスタンス ID になる。対象が無い選択肢は選べない。イベントの引き方が、同じシードで同じになる |
| 3 | `ProduceEngineWeekTests.Supply_GainsProducePt` ほか 3 件 | 支給の量が範囲の中（100 個のシード）。クリア報酬が 30・50。中間試験の 1 位で 125。最終試験で増えない |
| 3 | `ProduceReplayTests.Replay_ConsultAndOuting_SameState` | 相談とおでかけを含む操作列を、同じシードで再生して同じ状態になる |
| 3 | `ProduceSnapshotTests.RoundTrip_ConsultPhases_SameState` | 局面 `Consult`・`CardSelect` の途中で写して戻しても同じ |
| 4 | `ProduceResponseMapperTests` に 4 件 | 3 つの項目が、その局面のときだけ入る。`WeekSelect` の間、相談の品を返さない。相談の 1 件は、`ConsultEnhanceCount`・`ConsultRemoveCount` に違う値を入れ、`EnhanceCost`・`RemoveCost`・`EnhanceableInstanceIds`・`RemovableInstanceIds` が入れ替わっていないことも見る（対象の並びの 2 つは、違う中身になるデッキで比べる） |
| 5 | `ProduceOperationTests` に 6 件 | RPC で、相談の交換と終わり、おでかけの「カードを選ぶ」、「選ばない」ができる。`Kind` が `Nothing` なら `PRODUCE_INVALID_ARGUMENT`。週の選択で相談の操作を送ると `PRODUCE_UNEXPECTED_PHASE`。相談の強化と削除を 1 回ずつ送る: 強化は、対象のカードの `Enhanced` が真になり、デッキの枚数が変わらない。削除は、対象のカードだけが消える。どちらも `ProducePt` が 100 減る |
| 5 | `ProduceCatalogTests` に 2 件 | 3.6 の 2 つの検査の例外が、崩した行で出る |
| 5 | `MasterDataInvariantTests` に 2 件 | `SupplySetting` が支給の週と 1 対 1。`Outing` を出すシナリオに `MidExam` の週がある |

`ProduceOperationTests` の 6 件のうち 5 件は、保存した状態を書き換えて作る。初級（`ScenarioId` 2）で `StartAsync` → `produce_sessions.state` を `ProduceStateSerializer.Deserialize` で読む → `Snapshot` を書き換える → `Serialize` して `UPDATE` で書き戻す → RPC を呼ぶ。読み方は `ProducePlayTests.Replay_FromSavedOperations_MatchesSavedState` と同じ。書き換える値:

| テスト | `Snapshot` の値 |
|---|---|
| カードを選ぶ、選ばない（2 件） | `Week` 4、`ProducePt` 200、`OutingEventId` 3、`ClassOptionParams` は空。`SlotIndex` 1（おでかけ）、`OptionIndex` 1（50pt の `RemoveCard`）を選ぶ |
| 相談の交換と終わり、強化と削除、`Kind` が `Nothing`（3 件） | `Week` 4、`ProducePt` 200、`ConsultCards` は `{ 1, 2 }`、`ConsultDrinks` は空、`ConsultDiscountIndex` は 0。`SlotIndex` 2 で相談に入る。交換は `ItemIndex` 1 を送り、2 番目の品が交換されることを見る |

残りの 1 件（局面が違う）は、状態を書き換えず、`StartAsync` の直後に送る。

自動操作は、相談より前の枠を選ぶので、局面 `Consult` を通らない。相談は上の個別のテストで確かめる。

エンジンのテストのマスタは、`TestProduceMaster.LoadRows()` の `WeekActionSlots` のうち、使う週の行を 3.6 と同じ形に替えて作る（タスク 5 の後も、同じ値なので動く）。

### 5.3 受け入れ

全部のタスクが終わった後に、進行役が 0.1 を回す。画面は 2/2 で作るので、Editor で遊ぶ確かめはしない。

## 6. 未決事項

なし

## 7. 実装メモ

| タスク | コミット | ズレ・確認できていないこと |
|---|---|---|
| 1 | `3ac2cb9` | `master-gen` が `client/uta/Assets/StreamingAssets/MasterData/masterdata.manifest.json` も書き直す。0.2 の範囲に無いので、0.3 の止まる条件に当たり、一度人に返した（範囲に足して解消。#114）。`ConsultDefinition` のコンストラクターは `public` にした。生成した client の `.cs` の `.meta` はまだ無い（タスク 6） |
| 2 | `c0d5c79` | なし |
| 3 | `3529f49` | なし。`ProduceViews.cs` の `.meta` はまだ無い（タスク 6） |
| 4 | `1ff7145` | なし。Unity でのコンパイルと、足した `.cs` の `.meta` はまだ（タスク 6） |
| 5 | `3bd539f` | なし。client のテストの実行はまだ（タスク 6） |
| 6 | `711aa4e`・`27357a7` | なし。`unity recompile` はエラー 0。EditMode 676 件、PlayMode 6 件が失敗 0。`.meta` は 15 個 |

| レビュー対応 | `4295db0` | 5.2 に、相談の強化・削除を RPC で送るテストが漏れていた。計画に足して実装した |

PR は #115（タスク 1 は #113 でマージ済み）。受け入れ（5.3）は通った。IL2CPP のビルドと実機は未確認。

コードレビューは、Critical 0・Important 1（対応済み）・Minor 10。残した Minor:

- shared: おでかけのチェンジの対象の絞り込み・強化の結果・チェンジの再生・4 つ目のドリンクは、テストが無いか緩い（`ProduceEngineOutingTests`・`ProduceReplayTests`）
- shared: `ScenarioWeek` に無い週の `SupplySetting` の行を、`ProduceCatalog` が黙って捨てる。今の CSV は `MasterDataInvariantTests` が見ている
- shared: `ProduceEngine` に、自前の `Contains` が 2 つある
- server: 選んだ選択肢の効果を引く式が、`ProduceStateResultFactory` と `ProduceEngine.GetSelectedEffect` の 2 か所にある
- client: `MasterDataLoaderTests` が、足した 4 表の行数を見ていない
- client: `FakeProduceService` のコメントの「8 つの操作」は、正しくは 7 つ
- [2/2 の計画](2026-12-26-consult-outing-client.md) の `FakeProduceService` の記録の書式が、実装と違う。実装は `ExecuteConsultAction:<操作番号>,<Kind>,<ItemIndex>,<CardInstanceId>` と `SelectCard:<操作番号>,<CardInstanceId>`。2/2 を始める前に、2/2 の計画を実装に合わせる
