---
title: 実装計画: サポートカードの発動 1/2 ドメインとサーバー
status: ready
updated: 2026-12-26
spec: ../wiki/systems/idol-support.md, ../wiki/systems/produce.md, ../wiki/systems/lesson-card.md, ../wiki/architecture/produce-domain.md, ../wiki/architecture/lesson-domain-types.md, ../wiki/architecture/server/produce-server.md, ../wiki/architecture/master/idol-support-tables.md, ../wiki/architecture/master/produce-tables.md, ../wiki/architecture/master/lesson-tables.md
---

# 実装計画: サポートカードの発動 1/2 ドメインとサーバー

サポートアビリティの枠 2〜6、サポートイベント、スキルカードサポート、信頼度、再抽選を動かす。ルールは [idol-support.md](../wiki/systems/idol-support.md) 2.3.1・2.4・2.5 と [produce.md](../wiki/systems/produce.md) 6.2、作り方は [produce-domain.md](../wiki/architecture/produce-domain.md) 5.3 と [lesson-domain-types.md](../wiki/architecture/lesson-domain-types.md) 5.2。画面は [2/2](2026-12-26-support-activation-client.md)。全体は [索引](2026-12-26-ingame-logic-index.md)。

## この計画で決めたこと

1. **専用のカードとアイテム → マスタの表 → 保存の形 → スキルカードサポート → アビリティ → イベント → 信頼度と再抽選 → サーバー、の順に作る。**
2. **`ProduceStartInput` の `trustLevel` は、最後の省略できる引数（既定 1）にする。** Lv 1 はボーナスも再抽選も 0 なので、既にあるテストの結果が変わらない
3. **`ExamTurnFactory.Create` の `trustScorePercent` も、最後の省略できる引数（既定 0）にする。**
4. **専用スキルカードのテストの定義は、`Uta.Shared.Domain.Testing` の新しいファイル `SupportEventCards.cs` に置く。** `LessonReplayScenario` は `Phase1〜4Cards` だけを読むので、IL2CPP の期待値は変わらない
5. **専用スキルカードの名前は仮のもの。** X01「はじける合図」、X02「静かな約束」、X03「ゆるやかな支度」
6. **サポートカードの詳細の文言も、この計画で足す。** 詳細は `SupportAbility` の全行を並べるので、行だけを先に足すと `-` の行が並ぶ
7. **カードの獲得のアビリティと、強化・削除のアビリティは、カードを足す・変える 3 つの関数の中で呼ぶ。** 呼び忘れを防ぐため
8. **既存のテストの期待値は、3.9 の表のとおりに書き換える** [決定。2026-12-26。ユーザーの判断]。表に無いテストが落ちたら、止まって報告する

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
masterdata/Definitions/Support/**
masterdata/Definitions/Produce/**
masterdata/csv/**
shared/Uta.Shared.Domain/Produce/**
shared/Uta.Shared.Domain/Lesson/**
shared/Uta.Shared.Domain.Testing/Lesson/**
shared/Uta.Shared.Domain.Tests/**
shared/Uta.Shared.Contracts/Produce/**
server/Uta.Server/Api/**
server/Uta.Server/Application/Produce/**
server/Uta.Server/Domain/Idol/**
server/Uta.Server/Domain/Produce/**
server/Uta.Server/Infrastructure/**
server/Uta.Server/Migrations/**
server/Uta.Server.Tests/**
client/uta/Assets/Scripts/MasterData/Generated/**
client/uta/Assets/StreamingAssets/MasterData/masterdata.bytes
client/uta/Assets/StreamingAssets/MasterData/masterdata.manifest.json
client/uta/Assets/Scripts/Presentation/Common/DisplayText.cs
client/uta/Assets/Scripts/Presentation/Owned/SupportDetailDtoFactory.cs
client/uta/Assets/Tests/EditMode/DisplayTextTests.cs
client/uta/Assets/Tests/EditMode/SupportDetailDtoFactoryTests.cs
client/uta/Assets/Tests/EditMode/SupportDetailPresenterTests.cs
client/uta/Assets/Tests/EditMode/ProduceMapperTests.cs
client/uta/Assets/Tests/EditMode/MasterDataLoaderTests.cs
client/uta/Assets/Tests/EditMode/CardCatalogFactoryTests.cs
client/uta/Assets/Tests/EditMode/Fakes/**
client/uta/Assets/Tests/EditMode/Support/**
```

### 0.3 止まる条件

```gate-stop
- 仕様・ADR と食い違った、仕様に書いていない挙動を決める必要が出た
- テストを消す・緩める・スキップする、許容値を緩めたくなった
- 3.9 の「期待値の書き換え」の表に無い期待値を書き換える必要が出た
- 変更してよい範囲（0.2。この計画のファイルと 0.4 のページは含む）の外を変える必要が出た
- 受け入れ条件（0.1）が、直しても通らない
```

### 0.4 wiki・ADR の更新対象

```gate-wiki
uta_docs/wiki/architecture/master/idol-support-tables.md
uta_docs/wiki/architecture/master/lesson-tables.md
uta_docs/wiki/architecture/master/produce-tables.md
uta_docs/wiki/architecture/master/README.md
uta_docs/wiki/architecture/lesson-domain-types.md
uta_docs/wiki/architecture/produce-domain.md
uta_docs/wiki/architecture/server/produce-server.md
uta_docs/wiki/architecture/server/server-foundation.md
uta_docs/wiki/architecture/api-design.md
uta_docs/wiki/architecture/lesson-phases.md
uta_docs/wiki/architecture/screen-design.md
```

## 1. 目的と前提

- 関係する ADR: [0007](../wiki/decisions/0007-masterdata-with-addons.md)、[0008](../wiki/decisions/0008-shared-domain-and-onion.md)、[0012](../wiki/decisions/0012-migration-dbup.md)（マイグレーションは DbUp）
- 相談・おでかけの [1/2](2026-12-26-consult-outing-server.md)・[2/2](2026-12-26-consult-outing-client.md) が `main` に入っていること
- 言語とファイルの決まりは [索引](2026-12-26-ingame-logic-index.md)
- 範囲外: 画面（サポートカードの詳細の文言を除く）、特別レッスンに関係するアビリティ、不調カード、所持アイドルの一覧への信頼度の表示

## 2. 触るファイル

`D/` は `shared/Uta.Shared.Domain/Produce/`、`L/` は `shared/Uta.Shared.Domain/Lesson/`、`DT/` は `shared/Uta.Shared.Domain.Tests/`、`S/` は `server/Uta.Server/`、`ST/` は `server/Uta.Server.Tests/`、`C/` は `shared/Uta.Shared.Contracts/Produce/`、`CT/` は `client/uta/Assets/Tests/EditMode/` を指す。

| タスク | 操作 | パス | 節 |
|---|---|---|---|
| 1 | 変更 | `masterdata/csv/` の `card.csv`・`cardFace.csv`・`cardCost.csv`・`effect.csv`・`condition.csv`・`produceItem.csv` と生成物 | 3.1 |
| 1 | 作成 | `shared/Uta.Shared.Domain.Testing/Lesson/SupportEventCards.cs` | 3.1 |
| 1 | 変更 | `shared/Uta.Shared.Domain.Testing/Lesson/TestCardCatalog.cs`、`ST/MasterData/` の `TestCardsMatchMasterTests.cs`・`MasterDataTests.cs`・`CardCatalogFactoryTests.cs`・`ProduceCatalogFactoryTests.cs`、`DT/Produce/ProduceCatalogTests.cs`、`CT/MasterDataLoaderTests.cs`・`CardCatalogFactoryTests.cs` | 3.1・3.9 |
| 1 | 作成 | `masterdata/Definitions/Support/` の `SupportTrigger.cs`・`SupportEventKind.cs`・`SupportEvent.cs`・`SupportSetting.cs`、`masterdata/Definitions/Produce/TrustLevel.cs`、`masterdata/csv/` の `supportEvent.csv`・`supportSetting.csv`・`trustLevel.csv` | 3.2 |
| 1 | 変更 | `masterdata/Definitions/Support/` の `SupportAbility.cs`・`SupportAbilityKind.cs`、`masterdata/Definitions/Produce/EvaluationRankReward.cs`、`masterdata/csv/` の `supportAbility.csv`・`evaluationRankReward.csv` と生成物 | 3.2 |
| 1 | 変更 | `D/` の `ProduceEnums.cs`・`ProduceRows.cs`・`ProduceMasterRows.cs`・`ProduceDefinitions.cs`・`ProduceCatalog.cs`・`OfferPool.cs`、`S/Infrastructure/MasterData/ProduceCatalogFactory.cs`、`DT/Produce/TestProduceMaster.cs` | 3.3 |
| 1 | 変更 | `DT/Produce/OfferPoolTests.cs`、`ST/MasterData/` の `MasterDataTests.cs`・`MasterDataInvariantTests.cs`、`CT/MasterDataLoaderTests.cs` | 3.9・5.2 |
| 2 | 変更 | `client/uta/Assets/Scripts/Presentation/Common/DisplayText.cs`・`Owned/SupportDetailDtoFactory.cs`、`CT/` の `DisplayTextTests.cs`・`SupportDetailDtoFactoryTests.cs`・`SupportDetailPresenterTests.cs` | 3.11 |
| 3 | 変更 | `L/LessonState.cs`・`L/LessonStateComparer.cs`、`D/` の `ProduceInputs.cs`・`ProduceState.cs`・`ProduceSnapshot.cs`・`LessonSnapshot.cs`・`ProduceStateComparer.cs`、`S/Infrastructure/Produce/` の `ProduceStateBlobs.cs`・`ProduceStateSerializer.cs`、`S/Application/Produce/ProduceVersions.cs` | 3.4 |
| 3 | 作成 | `L/LessonSupport.cs` | 3.4 |
| 3 | 変更 | `DT/Produce/ProduceSnapshotTests.cs`・`DT/Lesson/LessonStateComparerTests.cs`、`ST/Infrastructure/ProduceStateSerializerTests.cs`、`ST/Integration/ProduceStartTests.cs` | 3.9・5.2 |
| 4 | 変更 | `L/LessonEngine.cs`、`D/ProduceEngine.cs`、`DT/Produce/ProduceEngineLessonTests.cs` | 3.5 |
| 4 | 作成 | `DT/Lesson/LessonSupportTests.cs` | 5.2 |
| 5 | 変更 | `D/ProduceEngine.cs` | 3.6 |
| 5 | 作成 | `DT/Produce/ProduceEngineAbilityTests.cs` | 5.2 |
| 6 | 変更 | `D/ProduceEngine.cs`・`D/ProduceViews.cs` | 3.7 |
| 6 | 作成 | `DT/Produce/ProduceEngineSupportEventTests.cs` | 5.2 |
| 7 | 変更 | `D/ProduceEngine.cs`・`D/ExamTurnFactory.cs`、`DT/Produce/` の `ExamTurnFactoryTests.cs`・`ProduceEngineWeekTests.cs`・`ProduceReplayTests.cs` | 3.7 |
| 8 | 作成 | `S/Migrations/0009_add_trust_points.sql`、`C/SupportEventDto.cs` | 3.8 |
| 8 | 変更 | `S/Domain/Idol/IIdolRepository.cs`、`S/Infrastructure/IdolRepository.cs`・`ProduceSessionRepository.cs`、`S/Domain/Produce/ProduceSessionData.cs`、`S/Application/Produce/` の `StartProduceUseCase.cs`・`ProduceCompletion.cs`・`ProduceEndResult.cs`・`AbandonProduceUseCase.cs`・`ProduceStateResult.cs`・`ProduceStateResultFactory.cs`、`S/Api/ProduceResponseMapper.cs`、`C/` の `ProduceStateResponse.cs`・`LessonDto.cs`・`ProduceResultResponse.cs` | 3.8 |
| 8 | 変更 | `ST/Api/ProduceResponseMapperTests.cs`、`ST/Integration/` の `ProducePlayTests.cs`・`MigrationTests.cs`・`ProduceOperationTests.cs`・`Support/ProduceDriver.cs`、`CT/ProduceMapperTests.cs`・`CT/Fakes/**`・`CT/Support/**` | 3.8・5.2 |
| 9 | 生成・変更 | 足した `.cs` の `.meta`（Unity が作る）、0.4 の wiki | 3.10 |

## 3. 型とシグネチャ

### 3.1 専用のカードとアイテム

値は [lesson-card.md](../wiki/systems/lesson-card.md) 14.4 と [idol-support.md](../wiki/systems/idol-support.md) 2.4。ID とグループの ID は [lesson-tables.md](../wiki/architecture/master/lesson-tables.md) 3章。足す行（ファイルの最後に、ID の順で足す）:

```
card:      301,はじける合図,Sense,Active,SR,1,TRUE,TRUE,FALSE
           302,静かな約束,Logic,Mental,SR,1,TRUE,TRUE,FALSE
           303,ゆるやかな支度,Free,Mental,SR,1,TRUE,TRUE,FALSE
cardFace:  301,Normal,30111,,パラメータ+8、集中+2、好調2ターン
           301,Enhanced,30121,,パラメータ+12、集中+3、好調3ターン
           302,Normal,30211,,元気+4、好印象+2、やる気+2
           302,Enhanced,30221,,元気+6、好印象+3、やる気+3
           303,Normal,30311,,元気+5、体力回復2
           303,Enhanced,30321,,元気+8、体力回復3
cardCost:  各カードの Normal・Enhanced に Order 1 の Consume を 1 行。301 は 4、302 は 3、303 は 0（強化も同じ値）
effect:    30111,1,GainParam,,,8 / 30111,2,AddStatus,Focus,,2 / 30111,3,AddStatus,GoodCondition,,2
           30121 は同じ形で 12・3・3
           30211,1,AddShield,,,4 / 30211,2,AddStatus,Impression,,2 / 30211,3,AddStatus,Motivation,,2
           30221 は同じ形で 6・3・3
           30311,1,AddShield,,,5 / 30311,2,RecoverHp,,,2
           30321 は同じ形で 8・3
           604011,1,AddStatus,Focus,,1
           604021,1,AddShield,,,4
condition: 604011,1,Focus,GreaterOrEqual,3
           604021,1,Impression,GreaterOrEqual,3
produceItem: 401,仮アイテム5,Sense,OnActiveCardUse,604011,604011,3,FALSE,アクティブスキルカード使用時、集中が3以上の場合、集中+1（レッスン内3回）
             402,仮アイテム6,Logic,TurnStart,604021,604021,3,FALSE,ターン開始時、好印象が3以上の場合、元気+4（レッスン内3回）
```

`/` は行の区切り。残りの列は空にして、列の数を見出しにそろえる。`effect.csv` の行は、グループの ID の昇順の位置に入れる。

`SupportEventCards`（`Phase4Cards` と同じ形の `static class`。`Uta.Shared.Domain.Tests.Lesson`）: 定数 `X01` = 301・`X02` = 302・`X03` = 303、`AllIds`、`All()`。`TestCardCatalog` のコンストラクターで、`SyntheticCards` の前に足す。`TestCardsMatchMasterTests` の 2 か所の連結にも足す。

### 3.2 マスタの表

列・検証は [idol-support-tables.md](../wiki/architecture/master/idol-support-tables.md) 2章と [produce-tables.md](../wiki/architecture/master/produce-tables.md) 2.2。定義の書き方は、既にある `SupportAbility.cs` と同じ。

| 定義 | 列の順（型。書いていないものは `int`） |
|---|---|
| `SupportAbility` に足す | `UnlockLevel`、`Trigger`（`SupportTrigger`）、`TriggerParam`（`ParamKind`）、`LimitPerProduce` |
| `SupportEvent` | `SupportCardId`（主キー 0。`[Exists]`）、`Order`（主キー 1）、`UnlockLevel`、`Kind`（`SupportEventKind`）、`Value`、`CardId`（`[Exists(…, AllowEmpty = true)]`）、`ProduceItemId`（同じ）、`RatePerTenThousand` |
| `SupportSetting` | `Id`（主キー）、`SkillSupportLargePerTenThousand`、`SkillSupportMiddlePerTenThousand`、`SkillSupportSmallPerTenThousand` |
| `TrustLevel` | `Level`（主キー）、`RequiredPoints`、`ScoreBonusPercent`、`RerollCount` |
| `EvaluationRankReward` に足す | `TrustPoints` |

`supportAbility.csv`: 既にある 16 行の最後に `,1,,,0` を足す。次の 50 行を、カードごとに `Order` の順で差し込む（列は `SupportCardId,Order,Kind,Param,ValueAtLv1,ValueAtMax,UnlockLevel,Trigger,TriggerParam,LimitPerProduce`）。

```
1,2,GainParam,Singing,1,3,1,LessonEnd,Singing,0
1,3,SkillSupportRateUp,,10,30,2,,,0
1,4,GainParam,Singing,1,3,5,ClassEnd,,0
1,5,GainParam,Singing,1,4,10,CardEnhanced,,0
1,6,SupportEventUp,,10,50,21,,,0
2,2,GainParam,Rhythm,1,3,1,LessonEnd,Rhythm,0
2,3,SkillSupportRateUp,,10,30,2,,,0
2,4,GainParam,Rhythm,3,8,5,Supply,,0
2,5,GainParam,Rhythm,2,5,10,CardRemoved,,0
2,6,SupportEventUp,,10,50,21,,,0
3,2,GainParam,Expression,1,3,1,LessonEnd,Expression,0
3,3,SkillSupportRateUp,,10,30,2,,,0
3,4,GainParam,Expression,2,7,5,OutingEnd,,0
3,5,GainParam,Expression,1,2,10,MentalCardGained,,0
3,6,SupportEventUp,,10,50,21,,,0
4,2,InitialPt,,7,20,1,,,0
4,3,SkillSupportRateUp,,10,30,2,,,0
4,4,RecoverHp,,1,2,5,LessonEnd,,0
4,5,GainParam,Expression,3,8,10,Consult,,0
4,6,SupportEventUp,,10,50,21,,,0
5,2,GainParam,Singing,3,10,1,Rest,,0
5,3,SkillSupportRateUp,,10,30,2,,,0
5,4,GainParam,Singing,1,2,5,ActiveCardGained,,0
5,5,GainParam,Singing,3,10,10,ExamEnd,,2
5,6,SupportEventUp,,10,50,21,,,0
6,3,GainParam,Singing,1,4,1,LessonEnd,Singing,0
6,4,SkillSupportRateUp,,15,50,2,,,0
6,5,GainParam,Singing,1,2,5,ActiveCardGained,,0
6,6,GainParam,Singing,2,6,10,CardEnhanced,,0
6,7,SupportEventUp,,20,75,25,,,0
7,3,GainParam,Rhythm,1,4,1,LessonEnd,Rhythm,0
7,4,SkillSupportRateUp,,15,50,2,,,0
7,5,GainParam,Rhythm,1,2,5,MentalCardGained,,0
7,6,GainParam,Rhythm,4,12,10,Consult,,0
7,7,SupportEventUp,,20,75,25,,,0
8,3,InitialPt,,9,28,1,,,0
8,4,SkillSupportRateUp,,15,50,2,,,0
8,5,GainParam,Expression,3,10,5,OutingEnd,,0
8,6,GainParam,Expression,2,5,10,ClassEnd,,0
8,7,SupportEventUp,,20,75,25,,,0
9,3,GainParam,Singing,2,6,1,LessonEnd,Singing,0
9,4,SkillSupportRateUp,,25,75,2,,,0
9,5,GainParam,Singing,3,9,5,CardEnhanced,,0
9,6,GainParam,Singing,7,22,10,ExamEnd,,2
9,7,SupportEventUp,,30,100,25,,,0
10,4,GainParam,Expression,2,6,1,LessonEnd,Expression,0
10,5,SkillSupportRateUp,,25,75,2,,,0
10,6,GainParam,Expression,4,11,5,CardRemoved,,0
10,7,GainParam,Expression,6,18,10,Consult,,0
10,8,SupportEventUp,,30,100,25,,,0
```

`supportEvent.csv`（列は `SupportCardId,Order,UnlockLevel,Kind,Value,CardId,ProduceItemId,RatePerTenThousand`）:

```
1,1,1,Param,10,,,1500
1,2,20,ProducePt,10,,,1500
2,1,1,Param,10,,,1500
2,2,20,ProducePt,10,,,1500
3,1,1,Param,10,,,1500
3,2,20,ProducePt,10,,,1500
4,1,1,Param,10,,,1500
4,2,20,ProducePt,10,,,1500
5,1,1,Param,10,,,1500
5,2,20,ProducePt,10,,,1500
6,1,1,Card,,301,,1500
6,2,20,Param,15,,,1500
7,1,1,Card,,302,,1500
7,2,20,Param,15,,,1500
8,1,1,Card,,303,,1500
8,2,20,ProducePt,25,,,1500
9,1,1,Item,,,401,1500
9,2,20,Param,20,,,1500
9,3,40,RecoverHp,7,,,1500
10,1,1,Item,,,402,1500
10,2,20,Param,20,,,1500
10,3,40,RecoverHp,7,,,1500
```

ほかの表の行:

```
supportSetting: 1,1500,1000,500
trustLevel: 1,0,0,0 / 2,20,5,0 / 3,60,10,0 / 4,120,15,0 / 5,200,15,1
            6,300,20,1 / 7,420,30,1 / 8,560,40,1 / 9,720,50,1 / 10,900,50,2
evaluationRankReward の TrustPoints: F から SS+ の順に 10,15,20,30,35,40,50,60,70,80,90,100,120
```

### 3.3 ドメインの行・定義・カタログ

- `ProduceEnums.cs`: `SupportAbilityKind` に `InitialPt` 4・`GainParam` 5・`RecoverHp` 6・`SkillSupportRateUp` 7・`SupportEventUp` 8。`SupportTrigger`（1〜11）と `SupportEventKind`（1〜5）を足す。名前と数値は [idol-support-tables.md](../wiki/architecture/master/idol-support-tables.md) 2章
- `ProduceRows.cs`: `SupportAbilityRow` の最後に `int unlockLevel, SupportTrigger trigger, ParamKind triggerParam, int limitPerProduce`。新しい `SupportEventRow`・`SupportSettingRow`・`TrustLevelRow`（引数は 3.2 の列の順）
- `ProduceMasterRows` に `SupportEvents`・`SupportSettings`・`TrustLevels`
- `ProduceDefinitions.cs`:

```csharp
// SupportAbilityDefinition: 引数の先頭に int order、最後に int unlockLevel, SupportTrigger trigger, ParamKind triggerParam, int limitPerProduce
public sealed class SupportEventDefinition   // Order, UnlockLevel, Kind, Value, CardId, ProduceItemId, RatePerTenThousand（引数もこの順）
public sealed class SupportCardDefinition    // 最後の引数に IReadOnlyList<SupportEventDefinition> events。Events は Order の昇順
public sealed class TrustLevelDefinition     // Level, RequiredPoints, ScoreBonusPercent, RerollCount
public sealed class SupportSettingDefinition // SkillSupportLargePerTenThousand, …Middle…, …Small…
```

- `ProduceCatalog` に足す公開のメンバー:

```csharp
public SupportSettingDefinition SupportSetting { get; }
public int GetTrustLevel(int points);                      // RequiredPoints ≤ points の最大の Level。points が負なら ArgumentOutOfRangeException
public TrustLevelDefinition GetTrustLevelDefinition(int level); // 無ければ KeyNotFoundException
public int MaxTrustPoints { get; }                         // 最後の行の RequiredPoints
public bool IsSupportEventCard(int cardId);                // SupportEvent.CardId に出てくるか
```

- `ProduceCatalog.Create` の検査（`Problem` の文）:

| 検査 | 文 |
|---|---|
| `InitialParam`・`ParamBonus`・`GainParam` の `Param` が歌唱・律動・表現でない | 今の文のまま |
| `MaxHp` の `Param` が `Nothing` でない | 今の文のまま |
| `InitialPt`・`RecoverHp`・`SkillSupportRateUp`・`SupportEventUp` の `Param` が `Nothing` でない | `<name>: <Kind> の行は Param が Nothing でなければならない` |
| `GainParam`・`RecoverHp` の `Trigger` が `Nothing`、ほかの `Trigger` が `Nothing` でない | `<name>: Trigger の有無が Kind と合わない` |
| `TriggerParam` が `Nothing` でなく、`Trigger` が `LessonEnd` でない | `<name>: TriggerParam は LessonEnd だけに置ける` |
| `UnlockLevel` < 1、`LimitPerProduce` < 0 | `<name>: UnlockLevel か LimitPerProduce が範囲外` |
| `SupportEvent` の `SupportCardId`・`CardId`・`ProduceItemId` が無い | `SupportEvent <id>/<order>: <参照先> がない`。`<参照先>` は `SupportCard`・`Card`・`ProduceItem` |
| `SupportEvent` の `Kind` と、値を持つ列が合わない | `SupportEvent <id>/<order>: Kind と列が合わない` |
| `SupportSetting` が 1 行でない、率が 0〜10000 の外 | `SupportSetting: 1 行で、率は 0〜10000 でなければならない` |
| `TrustLevel` が 1 から連続でない、Lv 1 の `RequiredPoints` が 0 でない、単調増加でない | `TrustLevel: Level か RequiredPoints の並びが不正` |

- `OfferPool.GetCandidates`: `catalog.IsSupportEventCard(card.Id)` なら候補に入れない

### 3.4 状態と保存の形

```csharp
public sealed class LessonSupport { public LessonSupport(int supportCardId, ParamKind param, int ratePerTenThousand); /* 同名のプロパティ */ }
```

- `LessonState`: 新規のコンストラクターの最後に `IEnumerable<LessonSupport> supports = null`。復元のコンストラクターの最後に `IEnumerable<LessonSupport> supports = null, int supportedCardId = 0, int supportedInstanceId = 0`。プロパティ `Supports`（読み取り専用の並び）、`SupportedCardId`・`SupportedInstanceId`（`internal set`）
- `LessonStateComparer.Describe`: `item.` の後に、`Supports` が 1 件以上のときだけ `support.<i>=<ID>,<Param>,<率>` を件数分と、`supported=<SupportedCardId>,<SupportedInstanceId>` を出す
- `ProduceStartInput`: 最後の引数に `int trustLevel = 1`。1 より小さければ `ArgumentOutOfRangeException`。プロパティ `TrustLevel`
- `ProduceState`:

```csharp
public readonly struct SupportEventRecord { int SupportCardId; int Order; }           // 引数もこの順
public readonly struct AbilityUse { int SupportCardId; int Order; int Count; }        // 引数もこの順
public int RerollLeft { get; internal set; }
public IReadOnlyList<SupportEventRecord> SupportEvents { get; }
public IReadOnlyList<AbilityUse> AbilityUses { get; }      // 初めて発動した順
internal void AddSupportEvent(int supportCardId, int order);
internal int GetAbilityUseCount(int supportCardId, int order);   // 無ければ 0
internal void AddAbilityUse(int supportCardId, int order);       // 無ければ Count 1 で足し、あれば 1 増やす
```

- `ProduceSnapshot`・`LessonSnapshot`・Blob: [produce-domain.md](../wiki/architecture/produce-domain.md) 6.2 の「サポートカードの発動」の行を、表の順で最後に足す。`TrustLevel` の既定値は 1。写しの型 `SupportEventSnapshot`・`AbilityUseSnapshot`・`LessonSupportSnapshot` と、同じ形の Blob を作る
- 復元の検査: 並びとその要素が `null` でない。サポートカードの ID は、その編成（`SupportCards`）にあること（`SupportedCardId` の 0 は除く）。`LessonSnapshot` は編成を持たないので、`Supports` と `SupportedCardId` の検査も `ProduceSnapshot.ToState` に置く。違えば `ArgumentException`
- `ProduceStateComparer.Describe`: 1/2（相談・おでかけ）で足した行の次に、`trustLevel=`・`rerollLeft=`・`supportEvents=<ID>/<Order>,…`・`abilityUses=<ID>/<Order>:<Count>,…` の 4 行
- `ProduceVersions`: `StateVersion` 3 → 4、`RuleVersion` 6 → 7

### 3.5 スキルカードサポート

- `LessonEngine.BeginTurn`: `state.Turn++` の次に `SupportedCardId`・`SupportedInstanceId` を 0 に戻す。T4 のドローの次に `ApplySkillSupport(state, random)` を呼ぶ。中身は [lesson-domain-types.md](../wiki/architecture/lesson-domain-types.md) 5.2 の「処理」の 2〜4
- レッスン中強化にするため、`LessonState` に `internal void EnhanceInLesson(int instanceId)`（`lessonEnhanced` に足す）を作る
- `ProduceEngine.CreateLessonSupports(ProduceState state)`（`private`）: 編成の順に 1 枚ずつ `LessonSupport` を作る。`Param` は、`SupportType` の歌唱・律動・表現がそれぞれの `ParamKind`、アシストが `Nothing`。率は、段階の率 × `(100 + 解放済みの SkillSupportRateUp の値の合計) / 100`（整数の切り捨て）。段階は、アシストが小、ほかは SSR が大、SR が中、R が小
- 解放済みの値の合計は、次の 2 つを `ProduceEngine` に足して求める。3.6・3.7 でも使う

```csharp
// ProduceFormulas.AbilityValue(ability.ValueAtLv1, ability.ValueAtMax, level, card.MaxLevelAtFullLimitBreak)
private static int AbilityValue(SupportCardDefinition card, SupportAbilityDefinition ability, int level);
// state.Input.SupportCards[supportIndex] のカードの、kind が同じで UnlockLevel ≤ レベルの行の、AbilityValue の合計
private int GetAbilityTotal(ProduceState state, int supportIndex, SupportAbilityKind kind);
```

- `Start` に既にある同じ式も、`AbilityValue` に替える
- `StartLesson`・`StartExam` の `new LessonState(…)` の最後の引数に渡す

### 3.6 サポートアビリティ

`ProduceEngine` に足す `private` の関数:

```csharp
private void FireAbilities(ProduceState state, SupportTrigger trigger, ParamKind lessonParam = ParamKind.Nothing);
private void GainCard(ProduceState state, int cardId);          // デッキに未強化で足し、ActiveCardGained か MentalCardGained を呼ぶ
private void EnhanceDeckCard(ProduceState state, int instanceId); // 強化して CardEnhanced を呼ぶ
private void RemoveDeckCard(ProduceState state, int instanceId);  // 削除して CardRemoved を呼ぶ
```

- 値は `AbilityValue(card, ability, level)`（3.5 で足した関数）で求める
- `Start`: `MaxHp`・`ParamBonus`・`InitialParam` のループに `UnlockLevel` ≤ レベルの条件を足す。`InitialPt` は `state` を作った後、`BeginWeek` の前に `state.ProducePt` へ足す
- `FireAbilities` は [produce-domain.md](../wiki/architecture/produce-domain.md) 5.3 のとおり。`TriggerParam` が `Nothing` でなければ、`lessonParam` と同じときだけ発動する。`LimitPerProduce` が 1 以上の行だけ回数を数える。上限や最大体力で値が増えなくても、発動として数える
- `GainCard` を使うのは、`OfferPick`・相談の交換・`Card` のイベント。チェンジは今までどおり `AddCard` を直接使う
- 相談の強化・削除と、おでかけの `CardSelectPick` の `EnhanceCard`・`RemoveCard` は、`EnhanceDeckCard`・`RemoveDeckCard` を使う。`ChangeCard` は今のまま `state.RemoveCard` と `state.AddCard` を使い、獲得と削除のアビリティを呼ばない

呼ぶ場所は [produce-domain.md](../wiki/architecture/produce-domain.md) 5.3 の表のとおり。`FinishAction` は `(ProduceState state, SupportTrigger trigger, bool givesOffer, IRandomStreamSource streams)` に変える。渡す `trigger` は、同じページの 5.2 の表のとおり。

`FinishLesson` の順: パラメータの加算 → `state.Hp = result.Hp`・`state.Lesson = null` → `FireAbilities(state, SupportTrigger.LessonEnd, setup.TargetParam)` → パーフェクトの回復 → 仕上げの回復（どちらも `state.Hp` に `ProduceFormulas.Heal`）→ クリア報酬 → `FinishAction(state, SupportTrigger.Nothing, クリアしたか, streams)`。

### 3.7 サポートイベント・信頼度・再抽選

- `private void FireSupportEvents(ProduceState state, bool beforeAction, IRandomStreamSource streams)`: 週の `Kind` が `Action` でなければ何もしない。編成の順、`Order` の順に、解放済みで、まだ起きていない行を見る。`beforeAction` なら `Card`・`Item` だけ、偽ならほかだけ。`streams.Get` は、判定する行があるときだけ呼ぶ。1 行ごとに `Week` ストリームで `RandomOps.NextInt(random, 10000) < RatePerTenThousand` を判定する
- 起きたら `AddSupportEvent` → 種類ごとの処理（[produce-domain.md](../wiki/architecture/produce-domain.md) 5.3）。`Param` で上げるのは、`SupportType` が歌唱・律動・表現ならそのパラメータ、アシストなら表現（`ProduceFormulas.AddParam`。パラメータボーナスは掛けない）、`RecoverHp` は `ProduceFormulas.Heal`、`Item` は `state.AddProduceItem`、`Card` は `GainCard`。`Param`・`RecoverHp`・`ProducePt` の量は `Value × (100 + GetAbilityTotal(state, i, SupportEventUp)) / 100`（整数の切り捨て）
- 呼ぶ場所: `ApplyWeekSelect` の各行動で、拒否の検査がすべて終わった直後に `beforeAction: true`。`FinishAction` の、アビリティの直後に `beforeAction: false`
- `ProduceViews.cs` に `public readonly struct SupportEventView { int SupportCardId; int Order; SupportEventKind Kind; int Value; int GainedId; }`（引数はプロパティの順）。`public IReadOnlyList<SupportEventView> GetSupportEvents(ProduceState state)` が、起きた順に返す。`Value` は枠 6 を掛けた後の量（`Card`・`Item` は 0）
- `ExamTurnFactory.Create(…, IRandom random, int trustScorePercent = 0)`: ターンのスコアボーナスを `ProduceFormulas.ScoreBonusPercent(…) * (100 + trustScorePercent) / 100` にする（引数は今のまま）。`StartExam` は `GetTrustLevelDefinition(state.Input.TrustLevel).ScoreBonusPercent` を渡す
- `Start`: `state.RerollLeft = GetTrustLevelDefinition(input.TrustLevel).RerollCount`
- `ApplyCardOffer` の `OfferReroll`: `RerollLeft` が 0 なら `InvalidArgument`。1 以上なら 1 減らす → `ClearOfferCards` → `DrawOffer`。局面は `CardOffer` のまま

### 3.8 サーバー

`0009_add_trust_points.sql`:

```sql
-- 信頼度は累計のポイントだけを持つ。Lv はマスタの表から求める
ALTER TABLE player_idols ADD COLUMN trust_points int NOT NULL DEFAULT 0;
ALTER TABLE produce_results ADD COLUMN trust_points int NOT NULL DEFAULT 0;
```

- `IIdolRepository`: `Task<int> FindTrustPointsAsync(TxContext tx, Ulid playerId, int idolId)`（行が無ければ `InvalidOperationException`）、`Task SetTrustPointsAsync(TxContext tx, Ulid playerId, int idolId, int points)`。書き方は `ExistsAsync`・`AddShardsAsync` と同じ。`TouchIdol` は呼ばない
- `StartProduceUseCase`: `ProduceStartInput` の最後に `catalog.GetTrustLevel(await idols.FindTrustPointsAsync(tx, playerId, idolId))`
- `ProduceCompletion`: コンストラクターに `IIdolRepository idols, ProduceCatalog catalog` を足す。`GrantProduceRewardAsync` の次に、累計を読む → `PlayerExpRules.AddExp(今の累計, row.TrustPoints, catalog.MaxTrustPoints)` → 変わったときだけ書く。アイドルの ID は `state.Input.IdolId`
- `ProduceResultRecord` の最後に `int TrustPoints`（`Empty` は 0）。`InsertResultAsync` の SQL と引数に足す
- `ProduceEndResult` の最後に `int TrustPoints, int TrustLevel`。放棄は 0・0
- ゲームログ `produce_reward` に `trust_points`・`trust_points_after`・`trust_level_after`
- DTO のキーは [produce-server.md](../wiki/architecture/server/produce-server.md) 6.1 の段 B。`ProduceStateResponse` の `Common` は `[Key(27)]`。`ProduceStateResult` の最後に `IReadOnlyList<SupportEventView> SupportEvents, int RerollLeft`。`State` が `null` の応答は空の配列と 0
- `ProduceService` は変えない（再抽選の分岐は、もうある）
- `ProduceDriver`: 変えない。サポートイベントは入力を待たない

### 3.9 期待値の書き換え

| タスク | テスト | 変更 |
|---|---|---|
| 1 | `MasterDataTests.Cards_HaveExpectedCounts`・`Cards_NamesAreDistinct`・`CardFaces_DescriptionIsNotBlank` | カード 36 → 39、面 72 → 78、コスト 72 → 78、効果 155 → 173、条件 22 → 24 |
| 1 | `MasterDataTests.Effects_CountAndValueSumByOp` | `GainParam` 29・348 → 31・368、`AddShield` 29・125 → 34・152、`RecoverHp` 2・9 → 4・14、`AddStatus` 64・170 → 73・191 |
| 1 | `MasterDataTests.CardCosts_SumByKind` | `Consume` 176 → 190 |
| 1 | サーバーの `CardCatalogFactoryTests.Create_Mvp_Has36Cards`（13・15 行）、client の `CardCatalogFactoryTests`（45 行） | 枚数 36 → 39、最後の ID 215 → 303。サーバーと client の `Create_Mvp_Has36Cards` は、どちらも `Create_Master_Has39Cards` に名前を変える |
| 1 | `ProduceCatalogFactoryTests`（22 行） | `ProduceItemIds.Count` 10 → 12 |
| 1 | `ProduceCatalogTests.Create_RealMaster_DrinksAndItems`（146 行） | 育成アイテムの ID の並びの最後に 401・402 を足す |
| 1 | `ProduceCatalogTests.Create_RealMaster_IdolAndSupport`（68 行） | カード 9 の `Abilities.Count` 2 → 7 |
| 1 | `MasterDataTests`（202 行） | `ProduceItemTable.Count` 10 → 12 |
| 1 | `TestCardsMatchMasterTests.CardIds_MatchBetweenTestCardsAndMaster`、client の `CardCatalogFactoryTests`（43 行） | 36 → 39 |
| 1 | client の `MasterDataLoaderTests`（27〜31・44・117 行） | 上と同じ件数 |
| 1 | `MasterDataTests`（232 行）、client の `MasterDataLoaderTests`（49 行） | `SupportAbilityTable.Count` 16 → 66 |
| 2 | `SupportDetailDtoFactoryTests`（38 行） | `"1 初期歌唱 +"` → `"初期歌唱 +"` |
| 2 | `SupportDetailPresenterTests`（142 行） | `"SetAbilities:1 初期歌唱 +"` → `"SetAbilities:初期歌唱 +"` |
| 3 | `ProduceStartTests.Start_InitialHoldings_ReturnsWeekSelect` | `state_version` 3 → 4、`rule_version` 6 → 7 |
| 1・8 | 行・DTO・`ProduceEndResult`・`ProduceResultRecord` を直に作っているテスト | 引数を足すだけ |

### 3.10 wiki

0.4 のページのうち、サポートカードの発動・サポートイベント・信頼度の節の「未実装」を外し、実装済みの日付を書く。後回しのカード効果・不調カードの節（`lesson-domain-types.md` 5.3、`produce-domain.md` 5.4、`produce-server.md` 6.1 の段 C など）と、画面の節は外さない。`idol-support-tables.md` 1章の「2.1 を作ったら」と書いた検証の文は、2.1 の検証に置き換える。`produce-server.md` 3章のバージョンとマイグレーションの番号を直す。

- `api-design.md` の `player_idols`・`produce_results` の行の「PRD-11 を作るときに足す」を、足した列の説明に替える
- `produce-domain.md` 5章の「再抽選・除去は残り回数 0 なので常に拒否」を、再抽選は信頼度の回数だけ受ける、除去は拒否、に直す
- `master/README.md`: 「設計だけ」から `TrustLevel`・`SupportEvent`・`SupportSetting` を外して索引の表に足し、表の数と合計を直す
- `server-foundation.md` の「信頼度。…未実装」から「未実装」を外す
- `lesson-phases.md` 7章の「信頼度は 0 固定」を、信頼度のボーナスを掛けた値を渡す、に直す
- `screen-design.md` 7.6.1 の「サポートカードの詳細」に、実装済みの日付を書く

### 3.11 サポートカードの詳細の文言

`DisplayText.Ability(SupportAbilityKind kind, ParamKind param, int value, SupportTrigger trigger = SupportTrigger.Nothing, ParamKind triggerParam = ParamKind.Nothing, int limitPerProduce = 0)`。5 種の文は [screen-design.md](../wiki/architecture/screen-design.md) 7.6.1 の表のとおり。「（とき）」に入る文:

| `SupportTrigger` | 文 |
|---|---|
| `LessonEnd` | レッスン終了時（`TriggerParam` があれば「歌唱レッスン終了時」の形） |
| `ActiveCardGained` | アクティブ獲得時 |
| `MentalCardGained` | メンタル獲得時 |
| `CardEnhanced` | スキルカード強化時 |
| `CardRemoved` | スキルカード削除時 |
| `Consult` | 相談に入ったとき |
| `Supply` | 支給を選んだとき |
| `Rest` | 休んだとき |
| `ClassEnd` | 授業の終了時 |
| `OutingEnd` | おでかけの終了時 |
| `ExamEnd` | 試験の終了時 |

例: `歌唱レッスン終了時、歌唱 +3`、`試験の終了時、歌唱 +10（プロデュース中 2 回）`。

`SupportDetailDtoFactory`: 行は `DisplayText.Ability(…)` だけにして、先頭の `Order` を外す。`UnlockLevel` が `card.Level` より大きければ、先頭に `（Lv N で解放）` を付ける。

## 4. タスク

各タスクの終わりで、5.1 のそのタスクのコマンドが通ること。

### タスク 1: 専用のカード、マスタの表、カタログ

参照: 3.1・3.2・3.3・3.9。`master-gen` を回す。カードの行と、`OfferPool` で専用スキルカードを外す変更を分けると、途中で選択肢の候補が変わってテストが落ちる。そのため 1 つのタスクにする。

### タスク 2: サポートカードの詳細の文言

参照: 3.11・3.9。進行役が、Editor を開いた環境で確かめる。

### タスク 3: 状態と保存の形

参照: 3.4・3.9。

### タスク 4: スキルカードサポート

参照: 3.5。

境界の扱い:

| 場面 | 扱い |
|---|---|
| 対象の手札が 0 枚 | 乱数を引かない。`SupportedCardId` は 0 |
| 編成が 0 枚 | 乱数を引かない |
| 1 枚目が外れて 2 枚目が当たる | 発生の判定を 2 回と、手札の選択を 1 回引く |

### タスク 5: サポートアビリティ

参照: 3.6。境界の扱い: 試験を再挑戦した回では `ExamEnd` を呼ばない。`ConcludeExam` に来た回だけ呼ぶ。

### タスク 6: サポートイベント

参照: 3.7 の最初の 4 項目。

境界の扱い:

| 場面 | 扱い |
|---|---|
| 行動の引数が不正 | イベントを判定しない。乱数も引かない |
| 相談の途中 | 判定しない。「相談を終える」の `FinishAction` で、行動の後の分だけ判定する |
| 仕上げ・試験の週 | 判定しない |

### タスク 7: 信頼度のボーナスと再抽選

参照: 3.7 の残りの項目。

### タスク 8: サーバー

参照: 3.8・3.9。

### タスク 9: Unity の確認と wiki

参照: 3.10。進行役が行う。[1 本目](2026-12-26-consult-outing-server.md)のタスク 6 と同じ手順で行う。

## 5. 動作検証

### 5.1 タスクごとの確かめ方

タスク 1 と 3〜8 は、どれも次の 3 つを回す。サーバーのテストは Docker が要る。タスク 2 は、`unity recompile` がエラー 0、EditMode が失敗 0。タスク 1・8 で変える client のテストは、タスク 2・9 の EditMode で初めて確かめる。

| コマンド | 期待する結果 |
|---|---|
| `dotnet build Uta.slnx -warnaserror` | 警告 0・エラー 0 |
| `dotnet test --project shared/Uta.Shared.Domain.Tests` | 失敗 0。そのタスクで足したテストが走っている |
| `dotnet test --project server/Uta.Server.Tests` | 失敗 0。そのタスクで足したテストが走っている |

タスク 1 は、`powershell -NoProfile -File masterdata/gen.ps1 check` が終了コード 0 で終わることも見る。タスク 9 は、`unity recompile` がエラー 0、EditMode・PlayMode が失敗 0、Lint が終了コード 0。

### 5.2 足すテストケース

| タスク | テスト | 見ること |
|---|---|---|
| 1 | `TestCardsMatchMasterTests`（既にある `Theory`） | 301〜303 がマスタと一致する |
| 1 | `ProduceCatalogTests` に 10 件 | 3.3 の検査の表のうち、文が新しい 8 行を 1 件ずつ。`GetTrustLevel` の境（19 → 1、20 → 2、900 → 10、5000 → 10）。`MaxTrustPoints` が 900 |
| 1 | `OfferPoolTests.GetCandidates_ExcludesSupportEventCards` | 301〜303 が候補に無い |
| 1 | `MasterDataTests` に 2 件 | 足した 3 表の行数（22・1・10）。枠 2〜6 が、どのカードにも 5 行ずつある |
| 1 | `MasterDataTests.EnumMirrors_MatchDomain` に追加 | `SupportTrigger`・`SupportEventKind`・`SupportAbilityKind` |
| 1 | `MasterDataInvariantTests` に 6 件 | [idol-support-tables.md](../wiki/architecture/master/idol-support-tables.md) 2.2 の「表をまたぐ検査」の 5 つと、`TrustLevel` の並び |
| 2 | `DisplayTextTests` に 5 件と、トリガーの `[TestCase]` 11 行 | 5 種の文、回数の制限、3.11 の表の 1 行ごと |
| 2 | `SupportDetailDtoFactoryTests` に 1 件 | 未解放の行の先頭に `（Lv 10 で解放）` が付く。マスタはこのテストの中で組む（`OwnedFixtures.CreateMaster` は変えない） |
| 3 | `ProduceSnapshotTests` に 2 件、`ProduceStateSerializerTests` に 1 件 | 足した項目の往復。編成に無いサポートカードの ID で `ArgumentException` |
| 3 | `LessonStateComparerTests` に 1 件 | サポートが 0 件なら、行が増えない |
| 4 | `LessonSupportTests` に 8 件 | 決めた乱数（`ScriptedRandom`）で、発生・外れ・1 ターンに 1 回・タイプ違いは判定しない・アシストは全ターン・試験は審査のパラメータ・対象 0 枚・次のターンで ID が 0 に戻る |
| 4 | `ProduceEngineLessonTests` に 1 件 | 枠 3 の上乗せ（カード 1 の Lv 3 で 11%: `500 × 111 / 100 = 555`） |
| 5 | `ProduceEngineAbilityTests.Change_DoesNotTriggerGainNorRemove` | おでかけのチェンジで、獲得・削除のアビリティが発動しない |
| 5 | `ProduceEngineAbilityTests` に 14 件 | `InitialPt`、11 個のトリガーを 1 件ずつ、未解放は発動しない、`LimitPerProduce` 2 回で止まる |
| 5 | `ProduceEngineAbilityTests.LessonEnd_RecoverHpAndPerfectRecover_StopsAtMax` | アビリティの回復とパーフェクトの回復が両方入り、最大体力で止まる |
| 6 | `ProduceEngineSupportEventTests` に 12 件 | 率を 10000 にしたマスタで、5 種類の結果を 1 件ずつ、アシストの `Param` が表現に入る、行動の前と後の順、2 回目は起きない、未解放は起きない、レッスンの前に得たカードがその山札に入る、枠 6 の上乗せ。率 0 のマスタで、判定の回数ぶん `Week` を引く |
| 7 | `ExamTurnFactoryTests` に 1 件 | 50% で `floor(値 × 1.5)` |
| 7 | `ProduceEngineWeekTests` に 2 件 | Lv 5 で 1 回だけ引き直せて、2 回目は `InvalidArgument`。引き直しても局面が `CardOffer` のまま |
| 7 | `ProduceReplayTests.Replay_WithSupportsAndTrust_SameState` | サポート 5 枚・Lv 10 の自動操作を再生して同じ状態になる |
| 8 | `ProduceResponseMapperTests` に 3 件 | サポートイベント、今のターンのサポート、信頼度の 2 項目 |
| 8 | `ProducePlayTests` に 2 件 | 最後まで遊ぶと、`player_idols.trust_points` と `produce_results.trust_points` が、ランクの `TrustPoints` になる。累計が 895 なら 900 で止まり、応答の `TrustPoints` は減らさない値 |
| 8 | `ProduceOperationTests` に 1 件 | 累計 200 のアイドルで始めると `RerollLeft` が 1。引き直すと 0 |
| 8 | `MigrationTests` に 1 件 | 2 つの表に `trust_points` の列がある |

### 5.3 受け入れ

全部のタスクが終わった後に、進行役が 0.1 を回す。画面は 2/2 で作るので、Editor で遊ぶ確かめはしない。サポートカードの詳細は行が 6〜8 に増える。枠からあふれないかは「未検証」と PR に書き、2/2 の受け入れで見る。

## 6. 未決事項

なし

## 7. 実装メモ

（実装のときに書く）
