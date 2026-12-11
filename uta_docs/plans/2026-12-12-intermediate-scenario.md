---
title: 実装計画: 中級シナリオ
status: draft
updated: 2026-12-12
spec: ../wiki/systems/produce.md
---

# 実装計画: 中級シナリオ

MVP の次に、16 週の中級シナリオを足す（2026-12-10。ユーザーの判断）。仕様は [produce.md](../wiki/systems/produce.md) 3.2.1。

## この計画で決めたこと

1. **中級はマスタの行を足すだけで作る。** シナリオ 3 として CSV 4 つに 47 行を足す。`Uta.Shared.Domain`・DTO・DB・画面のコードは変えない（週構成はマスタで定義してある。編成の画面のシナリオの「変更」は、マスタにあるシナリオを全部回す）。「ユーザーの確認が要ること」の案が、どれも推奨のとおりになることを前提にしている
2. 名前は `中級（仮）`（初級と同じ形）。`ScenarioId` は 3
3. **`RuleVersion` を 2 → 3 に上げる**（[repository-layout.md](../wiki/architecture/repository-layout.md) 10.5。マスタを変えたコミットで上げる）。進行中のプロデュースは破棄される。`x-app-version` は上げない（同じ節。リリース前は運用しない）
4. バランスは調整しない（[produce.md](../wiki/systems/produce.md) 8章）。自動プレイで中間試験に落ちるかどうかは見ない

## ユーザーの確認が要ること

3 つとも推奨でよければ、計画の中身を変えずに `ready` にできる。

### 1. 11 週をどうするか

参考作品の 11 週は「授業 / ※」で、授業は 5 つのイベントから 1 つがランダムに選ばれ、そのうち 1 つは通常レッスンに変わる（[produce.md](../wiki/systems/produce.md) 3.2・3.4・4.1）。次の 4 つが wiki にないので、このままでは作れない。

- 5 つのイベントの出やすさ（等しいのか）
- 「40% で 110、60% で 40」の選択肢に、体力の支払いがあるか
- 同じ選択肢の「カードなし」が、110 のほうにもかかるか
- 5 つのイベントのうち、レッスンに変わらない 4 つの中身に違いがあるか

| 案 | 仕組み | 得失 | 失敗する条件 |
|---|---|---|---|
| **A（推奨）** | 11 週は支給だけ。授業は出さない | マスタだけで済み、値の推測が要らない。B・C に後から変えられる | 中級の育成値が参考作品より低くなり、それを問題にするとき |
| B | 11 週は通常レッスン（45 / 90。6・7 ターン）と支給 | これもマスタだけで済む。確率で起きるレッスンが必ず選べる | 参考作品より育てやすくなるのを問題にするとき |
| C | 参考作品のとおり、イベントの抽選と確率の授業を作る | 仕組みがそろう。上の 4 つの値が要り、shared・server・client のコード、マスタの列、保存する状態と DTO、画面の表示が増える（別の計画に分ける） | 4 つの値が分からないとき |

### 2. 「※」の週（2・3・5・8・9・14 週）を支給に固定してよいか

初級と同じ扱い（[produce.md](../wiki/systems/produce.md) 3.1）を中級にも当てる。3.1 は「中級を作るときに決める」としている。

| 案 | 仕組み | 得失 | 失敗する条件 |
|---|---|---|---|
| **A（推奨）** | 全アイドルで支給に固定 | 相談・おでかけを作らないので、残るのは支給だけ | 相談・おでかけを先に作ることにしたとき |
| B | アイドルごとに変えられるマスタにしておく | 相談・おでかけを作るときの手間が減る | いまはどのアイドルも支給になり、確かめようがない |

### 3. 解放条件を付けないでよいか

参考作品に解放条件があるかは wiki にない。

| 案 | 仕組み | 得失 | 失敗する条件 |
|---|---|---|---|
| **A（推奨）** | 最初から選べる | コードを変えない | 初めて遊ぶ人に中級を見せたくないとき |
| B | 初級の合格など、条件を満たすまで選べない | 段階が付く。条件の値・サーバーの判定・編成の画面の表示が要る | 条件の値が決まっていないとき |

## 0. ゲート（自動マージの判定）

### 0.1 受け入れ条件

```gate-accept
dotnet build Uta.slnx -warnaserror
dotnet test --project shared/Uta.Shared.Domain.Tests
dotnet test --project server/Uta.Server.Tests
python3 -I .claude/skills/linting-wiki/lint_wiki.py
local: EditMode のテスト（全件）
```

### 0.2 変更してよい範囲

```gate-scope
masterdata/csv/scenario.csv
masterdata/csv/scenarioWeek.csv
masterdata/csv/weekActionSlot.csv
masterdata/csv/classOption.csv
server/Uta.Server/Infrastructure/MasterData/masterdata.bytes
server/Uta.Server/Infrastructure/MasterData/masterdata.manifest.json
client/uta/Assets/StreamingAssets/MasterData/masterdata.bytes
client/uta/Assets/StreamingAssets/MasterData/masterdata.manifest.json
client/uta/Assets/Tests/EditMode/MasterDataLoaderTests.cs
server/Uta.Server/Application/Produce/ProduceVersions.cs
server/Uta.Server.Tests/MasterData/MasterDataTests.cs
server/Uta.Server.Tests/MasterData/ProduceCatalogFactoryTests.cs
server/Uta.Server.Tests/Integration/ProducePlayTests.cs
server/Uta.Server.Tests/Integration/ProduceStartTests.cs
shared/Uta.Shared.Domain.Tests/Produce/ProduceIntermediateScenarioTests.cs
```

### 0.3 止まる条件

```gate-stop
- 仕様・ADR と食い違った、仕様に書いていない挙動を決める必要が出た
- テストを消す・緩める・スキップする、許容値を緩めたくなった
- 変更してよい範囲（0.2）の外を変える必要が出た（Uta.Shared.Domain・画面のコード・マスタの定義を含む）
- 受け入れ条件（0.1）が、直しても通らない
- Unity の Editor につながらず、EditMode のテストを回せない
```

### 0.4 wiki・ADR の更新対象

```gate-wiki
uta_docs/wiki/architecture/master/produce-tables.md
uta_docs/wiki/architecture/server/produce-server.md
```

## 1. 目的と前提

中級（16 週、パラメータ上限 1,500）を、最初から最後まで遊べるようにする。週の構成は [produce.md](../wiki/systems/produce.md) 3.2.1、授業の値は 3.4、レッスンの値は 4.1・4.2、試験は 5.1・5.3。マスタの列の意味は [produce-tables.md](../wiki/architecture/master/produce-tables.md)。

関係する ADR: [0007](../wiki/decisions/0007-masterdata-with-addons.md)（マスタの生成）、[0013](../wiki/decisions/0013-commit-masterdata-binary.md)（バイナリもコミットする）、[0016](../wiki/decisions/0016-reference-game-values.md)（参考作品の値を使う）。

範囲外: 上級、相談、おでかけ、ドリンク、育成アイテム、特別レッスン、信頼度、11 週のイベント、難易度の解放条件、バランスの調整。

## 2. 触るファイル

| 操作 | パス | 中身 | タスク |
|---|---|---|---|
| 変更 | `masterdata/csv/scenario.csv`・`scenarioWeek.csv`・`weekActionSlot.csv`・`classOption.csv` | 中級の行（3.1） | 1 |
| 変更（生成） | `server/Uta.Server/Infrastructure/MasterData/masterdata.bytes`・`masterdata.manifest.json` | `gen.ps1` の出力 | 1 |
| 変更（生成） | `client/uta/Assets/StreamingAssets/MasterData/masterdata.bytes`・`masterdata.manifest.json` | `gen.ps1` の出力 | 1 |
| 変更 | `server/Uta.Server/Application/Produce/ProduceVersions.cs` | `RuleVersion` を 3 に | 1 |
| 変更 | `server/Uta.Server.Tests/MasterData/MasterDataTests.cs` | 件数（3.2） | 1 |
| 変更 | `server/Uta.Server.Tests/Integration/ProduceStartTests.cs` | `rule_version` の期待値（3.2） | 1 |
| 変更 | `client/uta/Assets/Tests/EditMode/MasterDataLoaderTests.cs` | 件数と名前（3.2） | 1 |
| 作成 | `shared/Uta.Shared.Domain.Tests/Produce/ProduceIntermediateScenarioTests.cs` | 3.3 | 2 |
| 変更 | `server/Uta.Server.Tests/MasterData/ProduceCatalogFactoryTests.cs` | 3.4 | 2 |
| 変更 | `server/Uta.Server.Tests/Integration/ProducePlayTests.cs` | 3.4 | 2 |
| 変更 | `uta_docs/wiki/architecture/master/produce-tables.md`・`server/produce-server.md` | 3.5 | 3 |

## 3. 型とシグネチャ

足す型・メソッド・列・DTO はない。

### 3.1 CSV に足す行

それぞれのファイルの末尾に、次の行をそのまま足す（UTF-8・BOM なし・LF。ファイルの最後は改行）。空の列は 0 になる。

`masterdata/csv/scenario.csv`（1 行）:

```
3,中級（仮）,Intermediate,16,1500,3
```

`masterdata/csv/scenarioWeek.csv`（16 行）:

```
3,1,Action,5,6,30,60,,
3,2,Action,,,,,,
3,3,Action,,,,,,
3,4,Action,5,6,30,60,,
3,5,Action,,,,,,
3,6,Finishing,9,9,90,360,,
3,7,MidExam,,,,,1800,1800
3,8,Action,,,,,,
3,9,Action,,,,,,
3,10,Action,6,7,55,110,,
3,11,Action,,,,,,
3,12,Action,6,7,60,120,,
3,13,Action,6,7,75,150,,
3,14,Action,,,,,,
3,15,Finishing,12,11,165,600,,
3,16,FinalExam,,,,,,4500
```

`masterdata/csv/weekActionSlot.csv`（18 行）:

```
3,1,1,Lesson
3,2,1,Class
3,2,2,Supply
3,3,1,Supply
3,4,1,Lesson
3,4,2,Class
3,5,1,Supply
3,6,1,Lesson
3,8,1,Supply
3,9,1,Class
3,9,2,Supply
3,10,1,Lesson
3,11,1,Supply
3,12,1,Lesson
3,13,1,Lesson
3,13,2,Class
3,14,1,Supply
3,15,1,Lesson
```

`masterdata/csv/classOption.csv`（12 行）:

```
3,2,1,8,40,TRUE
3,2,2,4,30,TRUE
3,2,3,0,15,TRUE
3,4,1,8,40,TRUE
3,4,2,4,30,TRUE
3,4,3,0,15,TRUE
3,9,1,8,80,TRUE
3,9,2,4,55,TRUE
3,9,3,0,30,TRUE
3,13,1,8,80,TRUE
3,13,2,4,55,TRUE
3,13,3,0,30,TRUE
```

### 3.2 値が変わるところ

| ファイル | 変更前 | 変更後 |
|---|---|---|
| `ProduceVersions.cs` | `public const int RuleVersion = 2;` | `public const int RuleVersion = 3;` |
| `ProduceStartTests.cs`（`Start_InitialHoldings_ReturnsWeekSelect`） | `Assert.Equal(2, await Scalar<int>("SELECT rule_version ...` | 期待値を `3` に |
| `MasterDataTests.cs`（`Produce_HaveExpectedCounts`） | `ScenarioTable` 2、`ScenarioWeekTable` 16、`WeekActionSlotTable` 17、`ClassOptionTable` 12 | 3、32、35、24 |
| `MasterDataLoaderTests.cs`（`Load_Bundled_ReturnsDatabase`） | 同じ 4 つの件数 | 3、32、35、24 |

`MasterDataLoaderTests.cs` の `Load_Bundled_ReturnsDatabase` には、`DuplicateConversionTable` の行の後に次の 1 行も足す:

```csharp
            Assert.AreEqual("中級（仮）", db.ScenarioTable.FindByScenarioId(3).Name, "ScenarioTable 3 の Name");
```

### 3.3 `ProduceIntermediateScenarioTests.cs`

全文（BOM 付き UTF-8・LF）:

```csharp
using System.Linq;
using Uta.Shared.Domain.Lesson;
using Uta.Shared.Domain.Produce;
using Xunit;

namespace Uta.Shared.Domain.Tests.Produce
{
    /// <summary>中級（シナリオ 3）の週の構成と、最後までの通し。</summary>
    public class ProduceIntermediateScenarioTests
    {
        private const int ScenarioId = 3;

        private static readonly ProduceCatalog Catalog = TestProduceMaster.Create();

        // 中間試験（週 7）の RivalBaseScore を差し替える
        private static ProduceCatalog CreateWithMidRival(int rival)
        {
            var rows = TestProduceMaster.LoadRows();
            rows.ScenarioWeeks = rows.ScenarioWeeks
                .Select(w => w.ScenarioId == ScenarioId && w.Week == 7
                    ? new ScenarioWeekRow(w.ScenarioId, w.Week, w.Kind, w.TurnsSense, w.TurnsLogic, w.ClearTarget, w.PerfectTarget, w.ExamEarlyEndScore, rival)
                    : w)
                .ToArray();
            return TestProduceMaster.Create(rows);
        }

        [Fact]
        public void Scenario_HasSixteenWeeksAndCap1500()
        {
            var scenario = Catalog.GetScenario(ScenarioId);

            Assert.Equal(16, scenario.WeekCount);
            Assert.Equal(16, scenario.Weeks.Count);
            Assert.Equal(1500, scenario.ParamCap);
            Assert.Equal(3, scenario.RetryCount);
        }

        [Theory]
        [InlineData(1, WeekKind.Action, 5, 6, 30, 60, 0, 0, new[] { ActionKind.Lesson })]
        [InlineData(2, WeekKind.Action, 0, 0, 0, 0, 0, 0, new[] { ActionKind.Class, ActionKind.Supply })]
        [InlineData(3, WeekKind.Action, 0, 0, 0, 0, 0, 0, new[] { ActionKind.Supply })]
        [InlineData(4, WeekKind.Action, 5, 6, 30, 60, 0, 0, new[] { ActionKind.Lesson, ActionKind.Class })]
        [InlineData(5, WeekKind.Action, 0, 0, 0, 0, 0, 0, new[] { ActionKind.Supply })]
        [InlineData(6, WeekKind.Finishing, 9, 9, 90, 360, 0, 0, new[] { ActionKind.Lesson })]
        [InlineData(7, WeekKind.MidExam, 0, 0, 0, 0, 1800, 1800, new ActionKind[0])]
        [InlineData(8, WeekKind.Action, 0, 0, 0, 0, 0, 0, new[] { ActionKind.Supply })]
        [InlineData(9, WeekKind.Action, 0, 0, 0, 0, 0, 0, new[] { ActionKind.Class, ActionKind.Supply })]
        [InlineData(10, WeekKind.Action, 6, 7, 55, 110, 0, 0, new[] { ActionKind.Lesson })]
        [InlineData(11, WeekKind.Action, 0, 0, 0, 0, 0, 0, new[] { ActionKind.Supply })]
        [InlineData(12, WeekKind.Action, 6, 7, 60, 120, 0, 0, new[] { ActionKind.Lesson })]
        [InlineData(13, WeekKind.Action, 6, 7, 75, 150, 0, 0, new[] { ActionKind.Lesson, ActionKind.Class })]
        [InlineData(14, WeekKind.Action, 0, 0, 0, 0, 0, 0, new[] { ActionKind.Supply })]
        [InlineData(15, WeekKind.Finishing, 12, 11, 165, 600, 0, 0, new[] { ActionKind.Lesson })]
        [InlineData(16, WeekKind.FinalExam, 0, 0, 0, 0, 0, 4500, new ActionKind[0])]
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
        [InlineData(2, 40, 30, 15)]
        [InlineData(4, 40, 30, 15)]
        [InlineData(9, 80, 55, 30)]
        [InlineData(13, 80, 55, 30)]
        public void ClassOptions_MatchSpec(int number, int hp8, int hp4, int free)
        {
            var options = Catalog.GetScenario(ScenarioId).GetWeek(number).ClassOptions;

            Assert.Equal(new[] { 8, 4, 0 }, options.Select(o => o.HpCost).ToArray());
            Assert.Equal(new[] { hp8, hp4, free }, options.Select(o => o.ParamGain).ToArray());
            Assert.All(options, o => Assert.True(o.GivesCard));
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
            Assert.Equal(16, state.Week);
            Assert.Equal(Enumerable.Range(1, 16).ToArray(), state.Operations.Select(o => o.Week).Distinct().ToArray());
            Assert.True(state.MidExam.Passed);
            Assert.Equal(ExamKind.Final, state.LastExam.Kind);
            Assert.Equal(new[] { 3600, 2925, 2250, 1575, 900 }, state.LastExam.NpcScores.ToArray());
            Assert.NotEqual(ExamResultKind.MidFailed, state.Result.ResultKind);
        }

        [Fact]
        public void BotPlay_UntilMidExam_HasNineTurnsAndEarlyEnd1800()
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);
            var state = engine.Start(new ProduceStartInput(ScenarioId, 1, 1, new SupportCardInput[0]), streams);

            ProduceBot.RunUntil(engine, Catalog, state, streams, s => s.Phase == ProducePhase.Exam);

            Assert.Equal(7, state.Week);
            Assert.Equal(LessonKind.MidExam, state.Lesson.Setup.Kind);
            Assert.Equal(9, state.Lesson.Setup.Exam.Turns.Count);
            Assert.Equal(1800, state.Lesson.Setup.Exam.EarlyEndScore);
        }
    }
}
```

### 3.4 サーバーのテスト

`ProduceCatalogFactoryTests.cs`:

- `Create_FromMaster_Succeeds` の `Catalog.GetScenario(2).WeekCount` の行の後に `Assert.Equal(16, Catalog.GetScenario(3).WeekCount);` を足す
- `BotPlay_FromMaster_ReachesFinished` の `[InlineData(2, 4)]` の後に `[InlineData(3, 1)]`・`[InlineData(3, 2)]`・`[InlineData(3, 3)]`・`[InlineData(3, 4)]` を足す

`ProducePlayTests.cs`: `ShortestScenario_PlaysToEnd_GrantsRewards` の後に足す:

```csharp
    [Fact]
    public async Task IntermediateScenario_PlaysToEnd_Completes()
    {
        await using var factory = NewFactory(postgres);
        using var channel = factory.CreateGrpcChannel();
        var (player, _) = await NewPlayerAsync(channel);

        var started = await StartProduceAsync(player, "req-3", [], 3);
        var final = await new ProduceDriver(player).PlayToEndAsync(started);

        Assert.Equal(3, started.ScenarioMasterId);
        Assert.Equal(ProducePhase.Finished, final.Phase);
        Assert.Equal(ProduceEnding.Completed, final.Result.Ending);
        Assert.Equal(1, await Scalar<long>("SELECT count(*) FROM produce_results WHERE player_id = $1", player));
    }
```

自動プレイは中間試験で不合格になることがあるので、最終試験まで届くかは見ない（それは 3.3 の `BotPlay_MidExamPassed_VisitsEveryWeekAndFinishes` が見る）。

### 3.5 wiki

- `architecture/master/produce-tables.md` の「実装メモ」の 1 つ目の項目の「MVP はシナリオ 2 つ（最短 3 週、初級 13 週）」の後に「。2026-12 に中級（シナリオ 3。16 週）を足した」を足す。frontmatter の `updated` を実装した日にする
- `architecture/server/produce-server.md` の 3章「バージョンの定数」の `` `RuleVersion = 2`(2026-11-09 に 1 から上げた。4.1。 `` を、`` `RuleVersion = 3`(2026-11-09 に 1 → 2(4.1)、中級シナリオを足したときに 2 → 3。 `` に直す。4.1 の「1 → 2 に上げる」は、そのときの決定の記録なので直さない。`updated` も実装した日にする

## 4. タスク

### タスク 1: マスタに中級を足す

参照: 3.1・3.2。

1. CSV 4 つに 3.1 の行を足す
2. `powershell -NoProfile -ExecutionPolicy Bypass -File masterdata/gen.ps1 check` がエラーなしで終わることを確かめ、続けて `powershell -NoProfile -ExecutionPolicy Bypass -File masterdata/gen.ps1 master-gen` を回す。変わる生成物は 2章の 4 ファイルだけ（生成ソース `.cs` は変わらない。変わったら止まって報告する）
3. 3.2 の表と 1 行を直す

EditMode のテストは実装担当が回さず、進行役が受け入れ（5.3）で回す。

### タスク 2: 中級のテストを足す

参照: 3.3・3.4。3.3 のファイルを作り、3.4 のテストを足す。テストが落ちたら、期待値を変えずに止まって報告する。

### タスク 3: wiki を直す

参照: 3.5。進行役が行う。

## 5. 動作検証

### 5.1 タスクごとの確かめ方

結合テスト（`Uta.Server.Tests.Integration`）は Docker が要る。手元で Docker が動いていなければ、その旨を報告し、結合テストは CI（`build-test`）の結果で確かめる。

| タスク | コマンド | 期待する結果 |
|---|---|---|
| 1 | `powershell -NoProfile -ExecutionPolicy Bypass -File masterdata/gen.ps1 check` | 終了コード 0。「エラーはありません」 |
| 1 | `dotnet build Uta.slnx -warnaserror` | 警告 0・エラー 0 |
| 1 | `dotnet test --project shared/Uta.Shared.Domain.Tests` | 失敗 0（476 件） |
| 1 | `dotnet test --project server/Uta.Server.Tests --filter-namespace Uta.Server.Tests.MasterData` | 失敗 0（124 件） |
| 1 | `dotnet test --project server/Uta.Server.Tests`（Docker） | 失敗 0（314 件） |
| 2 | `dotnet test --project shared/Uta.Shared.Domain.Tests` | 失敗 0（502 件。`ProduceIntermediateScenarioTests` の 26 件を含む） |
| 2 | `dotnet test --project server/Uta.Server.Tests --filter-namespace Uta.Server.Tests.MasterData` | 失敗 0（128 件） |
| 2 | `dotnet test --project server/Uta.Server.Tests`（Docker） | 失敗 0（319 件） |
| 3 | `python -I .claude/skills/linting-wiki/lint_wiki.py` | 終了コード 0 |

件数は、ほかの PR が先に入ると変わる。失敗 0 であることと、足したテストが走っていることを見る。

### 5.2 足すテストケース

| テスト | 見ること | タスク |
|---|---|---|
| `ProduceIntermediateScenarioTests`（26 件） | 週の構成・授業の値が仕様と同じ。4 人とも、中間試験に合格すれば 16 週を最後まで進められる。中間試験の早期終了スコア | 2 |
| `ProduceCatalogFactoryTests.BotPlay_FromMaster_ReachesFinished`（4 件） | サーバーのバイナリから読んだ中級で、終了まで進む | 2 |
| `ProducePlayTests.IntermediateScenario_PlaysToEnd_Completes` | RPC だけで中級を最後まで進められ、結果が保存される | 2 |
| `MasterDataLoaderTests.Load_Bundled_ReturnsDatabase`（変更） | クライアントのバイナリに中級が入っている | 1 |

PlayMode のテストは足さない。画面・遷移・通信のコードを変えないため。

### 5.3 受け入れ

全部のタスクが終わった後に、進行役が 0.1 を回す。EditMode のテストは [running-unity](../../.claude/skills/running-unity/SKILL.md) の形で、失敗 0 を確かめる。

Editor で遊ぶ確かめ（任意。しなければ PR 本文の「未検証」に書く）: ローカルのサーバーを起動（CLAUDE.md「ビルド・テスト・実行」）→ Play → ホーム →「プロデュース」→ 編成でシナリオの「変更」を押して「シナリオ: 中級（仮）」→「プロデュース開始」→「週 1 / 16」と「歌唱 … / 1500」が出る。

## 6. 未決事項

「ユーザーの確認が要ること」の 3 つ。

## 7. 実装メモ
