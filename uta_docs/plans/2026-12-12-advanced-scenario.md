---
title: 実装計画: 上級シナリオ
status: done
updated: 2026-12-12
auto: true
spec: ../wiki/systems/produce.md
---

# 実装計画: 上級シナリオ

中級の次に、18 週の上級シナリオを足す（2026-12-12。ユーザーの判断）。仕様は [produce.md](../wiki/systems/produce.md) 3.2.2。中級（[計画](2026-12-12-intermediate-scenario.md)）と同じくマスタの行を足して作り、上級だけの「6 週まで休むを選べない」のために、`Scenario` に列を 1 つ足す。

## この計画で決めたこと

1. **上級はマスタの行を足して作る。** シナリオ 4 として CSV 4 つに 47 行を足す（`scenario` 1・`scenarioWeek` 18・`weekActionSlot` 17・`classOption` 11）。名前は `上級（仮）`、`Difficulty` は `Advanced`、パラメータ上限 1,800、再挑戦 3 回
2. **3 パターンの抽選は作らず、相談・おでかけ・支給の週（3・4・6・9・12・13・16 週）を全部支給に固定する**（2026-12-12。ユーザーの判断）。相談・おでかけを除くとパターンの違いが 9 週だけになり、抽選の意味がほぼ残らないため
3. **授業は、中級の形に収まる選択肢だけを作る**（2026-12-12。ユーザーの判断）。1・2 週は 体力5で50 / 体力5で50 / コストなしで25（カードの種類の縛りは持たない）、10 週は 体力8で80 / 体力4で55 / コストなしで30、15 週は 体力8で110 / コストなしで45 の 2 択。**12 週は支給だけ**（中級の 11 週と同じ）。どれもスキルカードを付ける
4. **休むは 6 週から選べる**（2026-12-12。ユーザーの判断）。`Scenario` に列 `RestStartWeek`（`int`。休むを選べる最初の週。1 ＝制限なし）を足し、上級は 6、ほかの 3 つは 1 にする。`ProduceEngine.GetWeekChoices` の休むの「選べる」を「週番号が `RestStartWeek` 以上で、体力が最大体力より少ない」にする。列にした理由は [produce-tables.md](../wiki/architecture/master/produce-tables.md) の「休むを選べる最初の週」（`Difficulty` で分けるとシナリオを足すたびにコードが変わる）
5. **解放条件は付けない**（2026-12-12。ユーザーの判断）。最初から選べる。編成の画面のシナリオの「変更」は、マスタのシナリオを全部回すので、画面のコードは変えない
6. 中間試験（8 週）は早期終了しない（`ExamEarlyEndScore` 0。produce.md 5.1）。NPC の R は中級と同じ（中間 1,800・最終 4,500）。育成アイテムの上乗せは持たない
7. **`RuleVersion` を 3 → 4 に上げる**（[repository-layout.md](../wiki/architecture/repository-layout.md) 10.5。マスタと `Uta.Shared.Domain` を変えるため）。進行中のプロデュースは破棄される。`x-app-version` は上げない（同じ節。リリース前は運用しない。マスタの定義の変更も、中級・プレイヤー Lv のときと同じく上げていない）
8. この計画ではバランスを調整しない（produce.md 8章の調整は別の作業）。自動プレイで中間試験に落ちるかどうかは見ない

## ユーザーの確認が要ること

なし（2〜5 は 2026-12-12 に確認した）。

## 0. ゲート（自動マージの判定）

### 0.1 受け入れ条件

```gate-accept
dotnet build Uta.slnx -warnaserror
dotnet test --project shared/Uta.Shared.Domain.Tests
dotnet test --project server/Uta.Server.Tests
python3 -I .claude/skills/linting-wiki/lint_wiki.py
local: unity recompile --format json
local: EditMode のテスト（全件）
```

### 0.2 変更してよい範囲

このほかに、0.4 の wiki のページと、この計画のファイルも変えてよい（ゲートも範囲に含める）。

```gate-scope
masterdata/Definitions/Produce/Scenario.cs
masterdata/csv/scenario.csv
masterdata/csv/scenarioWeek.csv
masterdata/csv/weekActionSlot.csv
masterdata/csv/classOption.csv
server/Uta.Server/Infrastructure/MasterData/Generated/MasterDataSchema.cs
server/Uta.Server/Infrastructure/MasterData/Generated/Produce/Scenario.cs
server/Uta.Server/Infrastructure/MasterData/masterdata.bytes
server/Uta.Server/Infrastructure/MasterData/masterdata.manifest.json
client/uta/Assets/Scripts/MasterData/Generated/MasterDataSchema.cs
client/uta/Assets/Scripts/MasterData/Generated/Produce/Scenario.cs
client/uta/Assets/StreamingAssets/MasterData/masterdata.bytes
client/uta/Assets/StreamingAssets/MasterData/masterdata.manifest.json
client/uta/Assets/Tests/EditMode/MasterDataLoaderTests.cs
shared/Uta.Shared.Domain/Produce/ProduceRows.cs
shared/Uta.Shared.Domain/Produce/ProduceDefinitions.cs
shared/Uta.Shared.Domain/Produce/ProduceCatalog.cs
shared/Uta.Shared.Domain/Produce/ProduceEngine.cs
shared/Uta.Shared.Domain.Tests/Produce/TestProduceMaster.cs
shared/Uta.Shared.Domain.Tests/Produce/ProduceEngineExamTests.cs
shared/Uta.Shared.Domain.Tests/Produce/ProduceEngineStartTests.cs
shared/Uta.Shared.Domain.Tests/Produce/ProduceCatalogTests.cs
shared/Uta.Shared.Domain.Tests/Produce/ProduceAdvancedScenarioTests.cs
server/Uta.Server/Infrastructure/MasterData/ProduceCatalogFactory.cs
server/Uta.Server/Application/Produce/ProduceVersions.cs
server/Uta.Server.Tests/MasterData/MasterDataTests.cs
server/Uta.Server.Tests/MasterData/ProduceCatalogFactoryTests.cs
server/Uta.Server.Tests/Integration/ProducePlayTests.cs
server/Uta.Server.Tests/Integration/ProduceStartTests.cs
```

### 0.3 止まる条件

```gate-stop
- 仕様・ADR と食い違った、仕様に書いていない挙動を決める必要が出た
- テストを消す・緩める・スキップする、許容値を緩めたくなった
- 変更してよい範囲（0.2・0.4）の外を変える必要が出た（画面のコード、DTO、DB、ほかのマスタの定義を含む）
- `gen.ps1 code-gen` が 0.2 にない生成物を変えた、または `gen.ps1 master-gen` が生成ソース（.cs）を変えた
- 受け入れ条件（0.1）が、直しても通らない
- Unity の Editor につながらず、recompile・EditMode のテストを回せない
```

### 0.4 wiki・ADR の更新対象

```gate-wiki
uta_docs/wiki/architecture/master/produce-tables.md
uta_docs/wiki/architecture/server/produce-server.md
```

仕様（produce.md 3.2.2）と、`RestStartWeek` の設計（produce-tables.md）は、この計画の PR で先に書いた。実装の PR は実装メモと版の記述だけを直す。

## 1. 目的と前提

上級（18 週、パラメータ上限 1,800）を、最初から最後まで遊べるようにする。週の構成と Uta での扱いは [produce.md](../wiki/systems/produce.md) 3.2.2、レッスンの値は 4.1・4.2、試験は 5.1・5.3。マスタの列の意味は [produce-tables.md](../wiki/architecture/master/produce-tables.md)。

- 前提: 中級（[計画](2026-12-12-intermediate-scenario.md)、#100）が `main` に入っている（シナリオ 3 があり、`RuleVersion` が 3）
- 関係する ADR: [0007](../wiki/decisions/0007-masterdata-with-addons.md)（マスタの生成）、[0013](../wiki/decisions/0013-commit-masterdata-binary.md)（バイナリもコミットする）、[0016](../wiki/decisions/0016-reference-game-values.md)（参考作品の値を使う）
- `Uta.Shared.Domain` は、マスタの行の型（`ProduceRows.cs` の `ScenarioRow`）を各側の Infrastructure が詰めて `ProduceCatalog.Create` に渡す。列を足すと、`ScenarioRow` を作るところ（サーバーの `ProduceCatalogFactory`、テストの `TestProduceMaster` と 2 つのテスト）が全部変わる
- 範囲外: 3 パターンの抽選、相談、おでかけ、ドリンク、育成アイテム、特別レッスン、信頼度、授業のカードの種類の縛り・確率の上昇量・不調カードで払う選択肢、難易度の解放条件、バランスの調整

## 2. 触るファイル

| 操作 | パス | 中身 | タスク |
|---|---|---|---|
| 変更 | `masterdata/Definitions/Produce/Scenario.cs` | 列 `RestStartWeek` と検証（3.1） | 1 |
| 変更 | `masterdata/csv/scenario.csv` | 列と行（3.2） | 1 |
| 変更 | `masterdata/csv/scenarioWeek.csv`・`weekActionSlot.csv`・`classOption.csv` | 上級の行（3.2） | 1 |
| 変更（生成） | `server/.../MasterData/Generated/MasterDataSchema.cs`・`Generated/Produce/Scenario.cs` | `gen.ps1 code-gen` の出力 | 1 |
| 変更（生成） | `client/uta/Assets/Scripts/MasterData/Generated/MasterDataSchema.cs`・`Generated/Produce/Scenario.cs` | `gen.ps1 code-gen` の出力 | 1 |
| 変更（生成） | `server/.../MasterData/masterdata.bytes`・`masterdata.manifest.json`、`client/uta/Assets/StreamingAssets/MasterData/` の同じ 2 つ | `gen.ps1 master-gen` の出力 | 1 |
| 変更 | `shared/Uta.Shared.Domain/Produce/ProduceRows.cs`・`ProduceDefinitions.cs`・`ProduceCatalog.cs`・`ProduceEngine.cs` | 3.3 | 1 |
| 変更 | `server/Uta.Server/Infrastructure/MasterData/ProduceCatalogFactory.cs` | 3.3 | 1 |
| 変更 | `shared/Uta.Shared.Domain.Tests/Produce/TestProduceMaster.cs`・`ProduceEngineExamTests.cs`・`ProduceEngineStartTests.cs` | 3.3 | 1 |
| 変更 | `server/Uta.Server/Application/Produce/ProduceVersions.cs` | `RuleVersion` を 4 に（3.4） | 1 |
| 変更 | `server/Uta.Server.Tests/MasterData/MasterDataTests.cs`・`Integration/ProduceStartTests.cs`、`client/uta/Assets/Tests/EditMode/MasterDataLoaderTests.cs` | 3.4 | 1 |
| 作成 | `shared/Uta.Shared.Domain.Tests/Produce/ProduceAdvancedScenarioTests.cs` | 3.5 | 2 |
| 変更 | `shared/Uta.Shared.Domain.Tests/Produce/ProduceCatalogTests.cs` | 3.6 | 2 |
| 変更 | `server/Uta.Server.Tests/MasterData/ProduceCatalogFactoryTests.cs`・`Integration/ProducePlayTests.cs` | 3.6 | 2 |
| 変更 | `uta_docs/wiki/architecture/master/produce-tables.md`・`server/produce-server.md` | 3.7 | 3 |

`server/...` は `server/Uta.Server/Infrastructure`。

## 3. 型とシグネチャ

### 3.1 マスタの定義（`masterdata/Definitions/Produce/Scenario.cs`）

`RetryCount` の行の後にプロパティを 1 つ、`Validate` の最後に検証を 1 行足す（ほかは変えない）:

```csharp
        public int RetryCount { get; init; }
        public int RestStartWeek { get; init; }
```

```csharp
            validator.Validate(x => x.RetryCount >= 0, "scenario: RetryCount が負");
            validator.Validate(x => x.RestStartWeek >= 1, "scenario: RestStartWeek が 1 未満");
```

### 3.2 CSV

文字コード・BOM の有無・改行（LF）は、いまのファイルのままにする。ファイルの最後は改行。空の列の書き方は中級（`ScenarioId` 3）の行と同じで、0 になる。

`masterdata/csv/scenario.csv` は、全文を次にする（先頭 4 行の見出しにも列を 1 つ足す。既にある 3 行の末尾に `,1`）:

```
Scenario,,,,,,
出典: uta_docs/wiki/systems/produce.md,,,,,,
int,string,Difficulty,int,int,int,int
ScenarioId,Name,Difficulty,WeekCount,ParamCap,RetryCount,RestStartWeek
1,最短シナリオ（仮）,Beginner,3,1000,3,1
2,初級（仮）,Beginner,13,1000,3,1
3,中級（仮）,Intermediate,16,1500,3,1
4,上級（仮）,Advanced,18,1800,3,6
```

ほかの 3 つは、末尾に次の行をそのまま足す。

`masterdata/csv/scenarioWeek.csv`（18 行）:

```
4,1,Action,,,,,,
4,2,Action,,,,,,
4,3,Action,,,,,,
4,4,Action,,,,,,
4,5,Action,5,6,30,60,,
4,6,Action,,,,,,
4,7,Finishing,9,9,90,360,,
4,8,MidExam,,,,,,1800
4,9,Action,,,,,,
4,10,Action,,,,,,
4,11,Action,6,7,55,110,,
4,12,Action,,,,,,
4,13,Action,,,,,,
4,14,Action,6,7,60,120,,
4,15,Action,6,7,75,150,,
4,16,Action,,,,,,
4,17,Finishing,12,11,165,600,,
4,18,FinalExam,,,,,,4500
```

`masterdata/csv/weekActionSlot.csv`（17 行）:

```
4,1,1,Class
4,2,1,Class
4,3,1,Supply
4,4,1,Supply
4,5,1,Lesson
4,6,1,Supply
4,7,1,Lesson
4,9,1,Supply
4,10,1,Class
4,11,1,Lesson
4,12,1,Supply
4,13,1,Supply
4,14,1,Lesson
4,15,1,Lesson
4,15,2,Class
4,16,1,Supply
4,17,1,Lesson
```

`masterdata/csv/classOption.csv`（11 行）:

```
4,1,1,5,50,TRUE
4,1,2,5,50,TRUE
4,1,3,0,25,TRUE
4,2,1,5,50,TRUE
4,2,2,5,50,TRUE
4,2,3,0,25,TRUE
4,10,1,8,80,TRUE
4,10,2,4,55,TRUE
4,10,3,0,30,TRUE
4,15,1,8,110,TRUE
4,15,2,0,45,TRUE
```

### 3.3 `Uta.Shared.Domain` とサーバーの読み込み

`ProduceRows.cs` の `ScenarioRow`: コンストラクタの最後に引数 `int restStartWeek` を足し、`RetryCount` の後にプロパティを足す（コンストラクタの引数は CSV の列の順）:

```csharp
        public ScenarioRow(int scenarioId, string name, Difficulty difficulty, int weekCount, int paramCap, int retryCount, int restStartWeek)
        // 本体に RestStartWeek = restStartWeek; を足す
        public int RestStartWeek { get; }
```

`ProduceDefinitions.cs` の `ScenarioDefinition`: コンストラクタの `int retryCount` と `IReadOnlyList<WeekDefinition> weeks` の間に `int restStartWeek` を足し、`RetryCount` の後にプロパティを足す:

```csharp
        /// <summary>休むを選べる最初の週。1 なら制限なし（produce.md 3.2.2）</summary>
        public int RestStartWeek { get; }
```

`ProduceCatalog.cs`（シナリオを組み立てるところ）:

- `RetryCount` の検査の後に、同じ形（Allman の波かっこ）で足す:

  ```csharp
                    if (scenario.RestStartWeek < 1)
                    {
                        Problem(name + ": RestStartWeek が 1 未満");
                    }
  ```
- `new ScenarioDefinition(scenario.ScenarioId, scenario.Name, scenario.Difficulty, scenario.WeekCount, scenario.ParamCap, scenario.RetryCount, weeks)` を、`scenario.RetryCount` と `weeks` の間に `scenario.RestStartWeek` を入れた形にする

`ProduceEngine.cs` の `GetWeekChoices`: 休むの行 `choices.Add(new WeekChoice(week.Actions.Count, WeekChoiceKind.Rest, state.Hp < state.MaxHp));` を次にする（`scenario` はメソッドの先頭で取ってある変数）:

```csharp
            choices.Add(new WeekChoice(week.Actions.Count, WeekChoiceKind.Rest, state.Week >= scenario.RestStartWeek && state.Hp < state.MaxHp));
```

`ApplyWeekSelect` は `choices[...].Selectable` で拒むので、変えない。

`ScenarioRow` を作っているところに、最後の引数を足す:

| ファイル | 足す引数 |
|---|---|
| `server/Uta.Server/Infrastructure/MasterData/ProduceCatalogFactory.cs` | `x.RestStartWeek`（`x.RetryCount` の後） |
| `shared/Uta.Shared.Domain.Tests/Produce/TestProduceMaster.cs` | `Int(c, 6)`（`Int(c, 5)` の後） |
| `shared/Uta.Shared.Domain.Tests/Produce/ProduceEngineExamTests.cs`（`new ScenarioRow(` の 1 か所） | `s.RestStartWeek`（最後の引数の後） |
| `shared/Uta.Shared.Domain.Tests/Produce/ProduceEngineStartTests.cs`（`Start_ParamCapApplied` の 1 か所） | `s.RestStartWeek`（`s.RetryCount` の後） |

### 3.4 値が変わるところ

| ファイル | 変更前 | 変更後 |
|---|---|---|
| `ProduceVersions.cs` | `public const int RuleVersion = 3;` | `public const int RuleVersion = 4;` |
| `ProduceStartTests.cs`（`Start_InitialHoldings_ReturnsWeekSelect`） | `Assert.Equal(3, await Scalar<int>("SELECT rule_version ...` | 期待値を `4` に |
| `MasterDataTests.cs`（`Produce_HaveExpectedCounts`） | `ScenarioTable` 3、`ScenarioWeekTable` 32、`WeekActionSlotTable` 35、`ClassOptionTable` 24 | 4、50、52、35 |
| `MasterDataLoaderTests.cs`（`Load_Bundled_ReturnsDatabase`） | 同じ 4 つの件数 | 4、50、52、35 |

`MasterDataLoaderTests.cs` の `Load_Bundled_ReturnsDatabase` の、`"中級（仮）"` を確かめる行の後に次の 2 行を足す:

```csharp
            Assert.AreEqual("上級（仮）", db.ScenarioTable.FindByScenarioId(4).Name, "ScenarioTable 4 の Name");
            Assert.AreEqual(6, db.ScenarioTable.FindByScenarioId(4).RestStartWeek, "ScenarioTable 4 の RestStartWeek");
```

### 3.5 `ProduceAdvancedScenarioTests.cs`

全文（BOM 付き UTF-8・LF）:

```csharp
using System.Linq;
using Uta.Shared.Domain.Lesson;
using Uta.Shared.Domain.Produce;
using Xunit;

namespace Uta.Shared.Domain.Tests.Produce
{
    /// <summary>上級（シナリオ 4）の週の構成・休むの制限と、最後までの通し。</summary>
    public class ProduceAdvancedScenarioTests
    {
        private const int ScenarioId = 4;

        private static readonly ProduceCatalog Catalog = TestProduceMaster.Create();

        // 中間試験（週 8）の RivalBaseScore を差し替える
        private static ProduceCatalog CreateWithMidRival(int rival)
        {
            var rows = TestProduceMaster.LoadRows();
            rows.ScenarioWeeks = rows.ScenarioWeeks
                .Select(w => w.ScenarioId == ScenarioId && w.Week == 8
                    ? new ScenarioWeekRow(w.ScenarioId, w.Week, w.Kind, w.TurnsSense, w.TurnsLogic, w.ClearTarget, w.PerfectTarget, w.ExamEarlyEndScore, rival)
                    : w)
                .ToArray();
            return TestProduceMaster.Create(rows);
        }

        // 上級の RestStartWeek を差し替える
        private static ProduceCatalog CreateWithRestStartWeek(int restStartWeek)
        {
            var rows = TestProduceMaster.LoadRows();
            rows.Scenarios = rows.Scenarios
                .Select(s => s.ScenarioId == ScenarioId
                    ? new ScenarioRow(s.ScenarioId, s.Name, s.Difficulty, s.WeekCount, s.ParamCap, s.RetryCount, restStartWeek)
                    : s)
                .ToArray();
            return TestProduceMaster.Create(rows);
        }

        private static ProduceState Start(ProduceEngine engine, TestRandomStreamSource streams)
        {
            return engine.Start(new ProduceStartInput(ScenarioId, 1, 1, new SupportCardInput[0]), streams);
        }

        [Fact]
        public void Scenario_HasEighteenWeeksAndCap1800()
        {
            var scenario = Catalog.GetScenario(ScenarioId);

            Assert.Equal(Difficulty.Advanced, scenario.Difficulty);
            Assert.Equal(18, scenario.WeekCount);
            Assert.Equal(18, scenario.Weeks.Count);
            Assert.Equal(1800, scenario.ParamCap);
            Assert.Equal(3, scenario.RetryCount);
            Assert.Equal(6, scenario.RestStartWeek);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        public void OtherScenarios_RestStartWeekIsOne(int scenarioId)
        {
            Assert.Equal(1, Catalog.GetScenario(scenarioId).RestStartWeek);
        }

        [Theory]
        [InlineData(1, WeekKind.Action, 0, 0, 0, 0, 0, 0, new[] { ActionKind.Class })]
        [InlineData(2, WeekKind.Action, 0, 0, 0, 0, 0, 0, new[] { ActionKind.Class })]
        [InlineData(3, WeekKind.Action, 0, 0, 0, 0, 0, 0, new[] { ActionKind.Supply })]
        [InlineData(4, WeekKind.Action, 0, 0, 0, 0, 0, 0, new[] { ActionKind.Supply })]
        [InlineData(5, WeekKind.Action, 5, 6, 30, 60, 0, 0, new[] { ActionKind.Lesson })]
        [InlineData(6, WeekKind.Action, 0, 0, 0, 0, 0, 0, new[] { ActionKind.Supply })]
        [InlineData(7, WeekKind.Finishing, 9, 9, 90, 360, 0, 0, new[] { ActionKind.Lesson })]
        [InlineData(8, WeekKind.MidExam, 0, 0, 0, 0, 0, 1800, new ActionKind[0])]
        [InlineData(9, WeekKind.Action, 0, 0, 0, 0, 0, 0, new[] { ActionKind.Supply })]
        [InlineData(10, WeekKind.Action, 0, 0, 0, 0, 0, 0, new[] { ActionKind.Class })]
        [InlineData(11, WeekKind.Action, 6, 7, 55, 110, 0, 0, new[] { ActionKind.Lesson })]
        [InlineData(12, WeekKind.Action, 0, 0, 0, 0, 0, 0, new[] { ActionKind.Supply })]
        [InlineData(13, WeekKind.Action, 0, 0, 0, 0, 0, 0, new[] { ActionKind.Supply })]
        [InlineData(14, WeekKind.Action, 6, 7, 60, 120, 0, 0, new[] { ActionKind.Lesson })]
        [InlineData(15, WeekKind.Action, 6, 7, 75, 150, 0, 0, new[] { ActionKind.Lesson, ActionKind.Class })]
        [InlineData(16, WeekKind.Action, 0, 0, 0, 0, 0, 0, new[] { ActionKind.Supply })]
        [InlineData(17, WeekKind.Finishing, 12, 11, 165, 600, 0, 0, new[] { ActionKind.Lesson })]
        [InlineData(18, WeekKind.FinalExam, 0, 0, 0, 0, 0, 4500, new ActionKind[0])]
        public void Week_MatchesSpec(int number, WeekKind kind, int turnsSense, int turnsLogic, int clear, int perfect, int earlyEnd, int rival, ActionKind[] actions)
        {
            var week = Catalog.GetScenario(ScenarioId).GetWeek(number);

            Assert.Equal(kind, week.Kind);
            Assert.Equal(turnsSense, week.TurnsSense);
            Assert.Equal(turnsLogic, week.TurnsLogic);
            Assert.Equal(clear, week.ClearTarget);
            Assert.Equal(perfect, week.PerfectTarget);
            Assert.Equal(earlyEnd, week.ExamEarlyEndScore);
            Assert.Equal(rival, week.RivalBaseScore);
            Assert.Equal(actions, week.Actions.ToArray());
        }

        [Theory]
        [InlineData(1, new[] { 5, 5, 0 }, new[] { 50, 50, 25 })]
        [InlineData(2, new[] { 5, 5, 0 }, new[] { 50, 50, 25 })]
        [InlineData(10, new[] { 8, 4, 0 }, new[] { 80, 55, 30 })]
        [InlineData(15, new[] { 8, 0 }, new[] { 110, 45 })]
        public void ClassOptions_MatchSpec(int number, int[] hpCosts, int[] gains)
        {
            var options = Catalog.GetScenario(ScenarioId).GetWeek(number).ClassOptions;

            Assert.Equal(hpCosts, options.Select(o => o.HpCost).ToArray());
            Assert.Equal(gains, options.Select(o => o.ParamGain).ToArray());
            Assert.All(options, o => Assert.True(o.GivesCard));
        }

        [Fact]
        public void Rest_UnselectableUntilWeek5_FromWeek6FollowsHp()
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);
            var state = Start(engine, streams);

            for (var number = 2; number <= 6; number++)
            {
                ProduceBot.RunUntil(engine, Catalog, state, streams, s => s.Phase == ProducePhase.WeekSelect && s.Week == number);
                Assert.Equal(number, state.Week);
                var rest = engine.GetWeekChoices(state).Last();
                Assert.Equal(WeekChoiceKind.Rest, rest.Kind);
                Assert.Equal(number >= 6 && state.Hp < state.MaxHp, rest.Selectable);

                if (number == 2)
                {
                    // 週 1 の授業（体力5）で体力が減っていても、休むは選べない
                    Assert.True(state.Hp < state.MaxHp);
                    Assert.Equal(ProduceApplyResultKind.InvalidArgument, engine.Apply(state, ProduceCommand.ChooseOther(rest.SlotIndex), streams));
                }
            }
        }

        [Fact]
        public void Rest_RestStartWeekOne_SelectableAtWeek2()
        {
            var catalog = CreateWithRestStartWeek(1);
            var engine = new ProduceEngine(catalog);
            var streams = new TestRandomStreamSource(1);
            var state = Start(engine, streams);

            ProduceBot.RunUntil(engine, catalog, state, streams, s => s.Phase == ProducePhase.WeekSelect && s.Week == 2);

            Assert.True(state.Hp < state.MaxHp);
            var rest = engine.GetWeekChoices(state).Last();
            Assert.Equal(WeekChoiceKind.Rest, rest.Kind);
            Assert.True(rest.Selectable);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        public void BotPlay_MidExamPassed_VisitsEveryWeekAndFinishes(int idol)
        {
            var catalog = CreateWithMidRival(1);
            var engine = new ProduceEngine(catalog);
            var streams = new TestRandomStreamSource(1);
            var state = engine.Start(new ProduceStartInput(ScenarioId, idol, 1, new SupportCardInput[0]), streams);

            ProduceBot.Run(engine, catalog, state, streams);

            Assert.Equal(ProducePhase.Finished, state.Phase);
            Assert.Equal(18, state.Week);
            Assert.Equal(Enumerable.Range(1, 18).ToArray(), state.Operations.Select(o => o.Week).Distinct().ToArray());
            Assert.True(state.MidExam.Passed);
            Assert.Equal(ExamKind.Final, state.LastExam.Kind);
            Assert.Equal(new[] { 3600, 2925, 2250, 1575, 900 }, state.LastExam.NpcScores.ToArray());
        }

        [Fact]
        public void BotPlay_UntilMidExam_HasNineTurnsAndNoEarlyEnd()
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);
            var state = Start(engine, streams);

            ProduceBot.RunUntil(engine, Catalog, state, streams, s => s.Phase == ProducePhase.Exam);

            Assert.Equal(8, state.Week);
            Assert.Equal(LessonKind.MidExam, state.Lesson.Setup.Kind);
            Assert.Equal(9, state.Lesson.Setup.Exam.Turns.Count);
            Assert.Equal(0, state.Lesson.Setup.Exam.EarlyEndScore);
        }
    }
}
```

### 3.6 足すテスト（既にあるファイル）

`ProduceCatalogTests.cs`: `Create_LastWeekNotFinalExam_Throws` の後に足す:

```csharp
        [Fact]
        public void Create_RestStartWeekZero_Throws()
        {
            var rows = TestProduceMaster.LoadRows();
            rows.Scenarios = rows.Scenarios
                .Select(s => s.ScenarioId == 1 ? new ScenarioRow(s.ScenarioId, s.Name, s.Difficulty, s.WeekCount, s.ParamCap, s.RetryCount, 0) : s)
                .ToArray();

            AssertThrowsContaining(rows, "Scenario 1", "RestStartWeek");
        }
```

`ProduceCatalogFactoryTests.cs`:

- `Create_FromMaster_Succeeds` の `Assert.Equal(16, Catalog.GetScenario(3).WeekCount);` の後に `Assert.Equal(18, Catalog.GetScenario(4).WeekCount);` と `Assert.Equal(6, Catalog.GetScenario(4).RestStartWeek);` を足す（サーバーのバイナリから `RestStartWeek` が詰まることを見る）
- `BotPlay_FromMaster_ReachesFinished` の `[InlineData(3, 4)]` の後に `[InlineData(4, 1)]`・`[InlineData(4, 2)]`・`[InlineData(4, 3)]`・`[InlineData(4, 4)]` を足す

`ProducePlayTests.cs`: `IntermediateScenario_PlaysToEnd_Completes` の後に足す:

```csharp
    [Fact]
    public async Task AdvancedScenario_PlaysToEnd_Completes()
    {
        await using var factory = NewFactory(postgres);
        using var channel = factory.CreateGrpcChannel();
        var (player, _) = await NewPlayerAsync(channel);

        var started = await StartProduceAsync(player, "req-4", [], 4);
        var final = await new ProduceDriver(player).PlayToEndAsync(started);

        Assert.Equal(4, started.ScenarioMasterId);
        Assert.Equal(ProducePhase.Finished, final.Phase);
        Assert.Equal(ProduceEnding.Completed, final.Result.Ending);
        Assert.Equal(1, await Scalar<long>("SELECT count(*) FROM produce_results WHERE player_id = $1", player));
    }
```

自動プレイは中間試験で不合格になることがあるので、最終試験まで届くかは見ない（3.5 の `BotPlay_MidExamPassed_VisitsEveryWeekAndFinishes` が見る）。

### 3.7 wiki

- `architecture/master/produce-tables.md` の「実装メモ」の 1 つ目の項目の末尾「2026-12 に中級（シナリオ 3。16 週）を足した」の後に「。2026-12 に上級（シナリオ 4。18 週）と `Scenario.RestStartWeek` を足した」を足す。表の `Scenario` の行の末尾の「[2026-12-12 に決定。実装は計画 …]」（この計画へのリンクを含む角かっこ全体）を「[2026-12-12 に足した]」に直す。frontmatter の `updated` を実装した日にする
- `architecture/server/produce-server.md` の 3章「バージョンの定数」の「`RuleVersion = 3`(2026-11-09 に 1 → 2(4.1)、中級シナリオを足したときに 2 → 3。」を「`RuleVersion = 4`(2026-11-09 に 1 → 2(4.1)、中級シナリオを足したときに 2 → 3、上級シナリオを足したときに 3 → 4。」に直す。`updated` も実装した日にする

## 4. タスク

### タスク 1: 列 `RestStartWeek` と上級のマスタ

参照: 3.1・3.2・3.3・3.4。列を足すと `ScenarioRow` を作るところが全部ビルドで落ちるので、マスタと Domain とテストの直しを 1 タスクにまとめる。

1. 3.1 のとおり `Scenario.cs` を直し、`powershell -NoProfile -ExecutionPolicy Bypass -File masterdata/gen.ps1 code-gen` を回す。変わる生成ソースは 2章の 4 ファイル（サーバーと client の `MasterDataSchema.cs`・`Produce/Scenario.cs`）だけ。ほかが変わったら止まって報告する
2. 3.2 のとおり CSV 4 つを直し、`... gen.ps1 check` がエラーなしで終わることを確かめ、続けて `... gen.ps1 master-gen` を回す。変わる生成物は 2章のバイナリと manifest の 4 ファイルだけ（生成ソースは変わらない）
3. 3.3 のとおり Domain・サーバーの読み込み・テストの 3 ファイルを直す
4. 3.4 の表と 2 行を直す

EditMode のテストと `unity recompile` は実装担当が回さず、進行役が受け入れ（5.3）で回す。

### タスク 2: 上級のテストを足す

参照: 3.5・3.6。3.5 のファイルを作り、3.6 のテストを足す。テストが落ちたら、期待値を変えずに止まって報告する。

### タスク 3: wiki を直す

参照: 3.7。進行役が行う。

## 5. 動作検証

### 5.1 タスクごとの確かめ方

結合テスト（`Uta.Server.Tests.Integration`）は Docker が要る。手元で Docker が動いていなければ、その旨を報告し、結合テストは CI（`build-test`）の結果で確かめる。

| タスク | コマンド | 期待する結果 |
|---|---|---|
| 1 | `powershell -NoProfile -ExecutionPolicy Bypass -File masterdata/gen.ps1 check` | 終了コード 0。最後の行に「検証のみ(--check): エラーはありません。」と出る |
| 1 | `dotnet build Uta.slnx -warnaserror` | 警告 0・エラー 0 |
| 1 | `dotnet test --project shared/Uta.Shared.Domain.Tests` | 失敗 0（502 件。件数は変わらない） |
| 1 | `dotnet test --project server/Uta.Server.Tests --filter-namespace Uta.Server.Tests.MasterData` | 失敗 0（128 件） |
| 1 | `dotnet test --project server/Uta.Server.Tests`（Docker） | 失敗 0（319 件） |
| 2 | `dotnet build Uta.slnx -warnaserror` | 警告 0・エラー 0 |
| 2 | `dotnet test --project shared/Uta.Shared.Domain.Tests` | 失敗 0（536 件。`ProduceAdvancedScenarioTests` の 33 件と `Create_RestStartWeekZero_Throws` を含む） |
| 2 | `dotnet test --project server/Uta.Server.Tests --filter-namespace Uta.Server.Tests.MasterData` | 失敗 0（132 件） |
| 2 | `dotnet test --project server/Uta.Server.Tests`（Docker） | 失敗 0（324 件） |
| 3 | `python -I .claude/skills/linting-wiki/lint_wiki.py` | 終了コード 0 |

件数は目安（中級の PR #100 の後の件数 502・128・319 に、足す件数を加えたもの。ほかの PR が先に入ると変わる）。合否は、失敗 0 であることと、5.2 のテストが走っていることで決める。

### 5.2 足すテストケース

| テスト | 見ること | タスク |
|---|---|---|
| `ProduceAdvancedScenarioTests`（33 件） | 週の構成・授業の値・`RestStartWeek` が仕様と同じ。1〜5 週は体力が減っていても休むを選べず（Apply も拒む）、6 週からは体力しだい。`RestStartWeek` を 1 にすると 2 週で選べる（列が判定を決める）。4 人とも、中間試験に合格すれば 18 週を最後まで進められる。中間試験は 9 ターンで早期終了しない | 2 |
| `ProduceCatalogTests.Create_RestStartWeekZero_Throws` | `RestStartWeek` が 0 の行を弾く | 2 |
| `ProduceCatalogFactoryTests.Create_FromMaster_Succeeds`（変更）・`BotPlay_FromMaster_ReachesFinished`（4 件） | サーバーのバイナリから上級と `RestStartWeek` が読め、終了まで進む | 2 |
| `ProducePlayTests.AdvancedScenario_PlaysToEnd_Completes` | RPC だけで上級を最後まで進められ、結果が保存される | 2 |
| `MasterDataLoaderTests.Load_Bundled_ReturnsDatabase`（変更） | クライアントのバイナリに上級と `RestStartWeek` が入っている | 1 |

PlayMode のテストは足さない。画面・遷移・通信のコードを変えない（休むの「選べる」はサーバーの `WeekActionDto.Selectable` で届き、画面はそれを出すだけ）。

### 5.3 受け入れ

全部のタスクが終わった後に、進行役が 0.1 を回す。`unity recompile --format json` がエラー 0、EditMode のテストは [running-unity](../../.claude/skills/running-unity/SKILL.md) の形で失敗 0 を確かめる（生成した `Scenario.cs`・`MasterDataSchema.cs` を client でコンパイルし、同梱のバイナリを読むため）。

Editor で遊ぶ確かめ（任意。しなければ PR 本文の「未検証」に書く）: ローカルのサーバーを起動（CLAUDE.md「ビルド・テスト・実行」）→ Play → ホーム →「プロデュース」→ 編成でシナリオの「変更」を押して「シナリオ: 上級（仮）」→「プロデュース開始」→「週 1 / 18」と「歌唱 … / 1800」が出る → 週 1 の授業（体力5）を選ぶ → 週 2 で「休む」が押せない。

## 6. 未決事項

なし。

## 7. 実装メモ

ブランチ: `claude/advanced-scenario`

| タスク | コミット | ズレ |
|---|---|---|
| 1 | 664f4cf | なし（`gen.ps1` は生成ソース・manifest を CRLF で書き、中身の変わらない生成ファイルも変更に見えるが、`git add` で LF に戻り差分は 2章の 8 ファイルだけ） |
| 2 | 1ffe3ce | なし |
| 3 | 9cc4f80 | なし |

受け入れ（5.3。2026-12-12）: `dotnet build Uta.slnx -warnaserror` 警告 0・エラー 0、Domain のテスト 536 件・サーバーのテスト 324 件（結合テストを含む）失敗 0、lint エラー 0、`unity recompile` エラー 0、EditMode 629 件失敗 0。Editor で遊ぶ確かめは未実施。

コードレビュー（2026-12-12。shared・server・client）: 3 レイヤーとも Critical 0・Important 0。Minor は直さずに残す:

- shared M1: `Rest_UnselectableUntilWeek5_FromWeek6FollowsHp` は、週 6 で体力が減っていることを確かめていない（体力が最大なら `false == false` で通る）。週 6 で選べる側を確かめるなら、`Assert.True(state.Hp < state.MaxHp)` を足す
- shared M2: `RestStartWeek > WeekCount` を弾いていない（仕様は 1 以上だけを決めている）
- server M1: RPC の結合テストは、週 1〜5 の休むが `Selectable = false` で届くことを見ていない（判定は shared のテストが見ていて、Mapper は値を写すだけ）

判断しなかったこと（編成の画面に 4 つ目のシナリオが出たときの見た目、1〜5 週に休めない理由の表示）は、画面のコードを変えない計画なので扱わない。
