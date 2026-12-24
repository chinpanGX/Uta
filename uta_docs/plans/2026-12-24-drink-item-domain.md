---
title: 実装計画: ドリンク・育成アイテム 1/3 マスタとレッスンのエンジン
status: done
updated: 2026-12-24
spec: ../wiki/systems/produce.md, ../wiki/systems/lesson-card.md
---

# 実装計画: ドリンク・育成アイテム 1/3 マスタとレッスンのエンジン

ドリンク 12 種と育成アイテム 10 種をマスタに足し、`Uta.Shared.Domain` のレッスンのエンジンが、育成アイテムの発動とドリンクの使用を処理できるようにする。仕様は [produce.md](../wiki/systems/produce.md) 3.6・3.7、作り方は [lesson-phases.md](../wiki/architecture/lesson-phases.md) 6章。

## この計画で決めたこと

1. **3 本に分けた 1 本目。** 2 本目はプロデュースのエンジンとサーバー、3 本目はクライアントの画面（[lesson-phases.md](../wiki/architecture/lesson-phases.md) 6.6）。この計画が終わっても、ゲームの挙動は変わらない。プロデュースのエンジンが、まだ育成アイテムを渡さず、ドリンクも使わないため
2. **保存用の写し（`LessonSnapshot`・`PersistentSnapshot`）は 2 本目で変える。** 写しの項目は、サーバーの MessagePack の型と 1 対 1 で対応する。片方だけを変えると、保存で項目が落ちる
3. **`LessonState` の育成アイテムは、コンストラクターの最後の省略できる引数で渡す。** 既にある呼び出しを書き換えずに済む
4. **レッスン開始時（L1）の効果でパーフェクトに届いたら、そこでレッスンを終える。** 今の `LessonEngine.Start` は、L1 の後に終了を見ないまま 1 ターン目を始める。今までは L1 で発動するものが無かったので、問題にならなかった
5. **効果・条件のグループの組み立ては、`EffectGroupBuilder` に切り出して共用する。** エラーの文言は変えない
6. **`DrinkRow`・`ProduceItemRow` は、名前と説明文を持たない。** 計算に使わないため（`CardRow` と同じ）
7. **`RuleVersion`・`StateVersion` は上げない**（[lesson-phases.md](../wiki/architecture/lesson-phases.md) 6.4）。2 本目で上げる
8. この計画のコードと件数は、2026-12-24 に `main`（ae3d88e）へ試しに当てて確かめた。タスクの切れ目ごとに、ビルドは警告 0、`Uta.Shared.Domain.Tests` と `Uta.Server.Tests.MasterData` は失敗 0。Unity と、Docker が要る結合テストは回していない
9. **マスタの行数を固定している既存のテストの期待値を、次の値に書き換える**（2026-12-24。ユーザーの判断）。`Uta.Shared.Domain.Tests` の既存の 536 件（プロデュースの進行のテストを含む）の期待値は変えない

| テスト | 項目 | 今 | 変更後 |
|---|---|---|---|
| `MasterDataTests.Cards_HaveExpectedCounts`、EditMode の `MasterDataLoaderTests.Load_Bundled_ReturnsDatabase` | `EffectTable` の行数 | 129 | 155 |
| 同じ 2 つ | `ConditionTable` の行数 | 14 | 22 |
| `MasterDataTests.Effects_CountAndValueSumByOp` | `GainParam` の行数・値の合計 | 26・329 | 29・348 |
| 同じ | `GainParamByImpression` | 6・840 | 8・990 |
| 同じ | `AddShield` | 24・98 | 29・125 |
| 同じ | `AddStatus` | 53・148 | 64・170 |
| 同じ | `AddCardUses` | 2・2 | 3・3 |
| 同じ | `AddPersistent` | 4・0 | 6・0 |

## ユーザーの確認が要ること

なし（9 は 2026-12-24 に確認した）。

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

```gate-scope
masterdata/Definitions/Produce/**
masterdata/Definitions/Idol/Idol.cs
masterdata/csv/**
server/Uta.Server/Infrastructure/MasterData/**
server/Uta.Server.Tests/MasterData/**
client/uta/Assets/Scripts/MasterData/Generated/**
client/uta/Assets/StreamingAssets/MasterData/**
client/uta/Assets/Tests/EditMode/MasterDataLoaderTests.cs
shared/Uta.Shared.Domain/Lesson/**
shared/Uta.Shared.Domain/Produce/**
shared/Uta.Shared.Domain.Tests/**
```

### 0.3 止まる条件

```gate-stop
- 仕様・ADR と食い違った、仕様に書いていない挙動を決める必要が出た
- テストを消す・緩める・スキップする、許容値を緩めたくなった
- 「この計画で決めたこと」9 の表に無い期待値を変える必要が出た
- 変更してよい範囲（0.2）の外を変える必要が出た
- 受け入れ条件（0.1）が、直しても通らない
```

### 0.4 wiki・ADR の更新対象

```gate-wiki
uta_docs/wiki/architecture/master/produce-tables.md
uta_docs/wiki/architecture/master/idol-support-tables.md
uta_docs/wiki/architecture/master/README.md
uta_docs/wiki/architecture/lesson-domain-types.md
uta_docs/wiki/architecture/lesson-phases.md
```

## 1. 目的と前提

2 本目の計画が、プロデュースのエンジンからドリンクと育成アイテムを扱えるように、マスタ・定義・レッスンの処理を先に用意する。

- 関係する ADR: [0007](../wiki/decisions/0007-masterdata-with-addons.md)（マスタの生成）、[0008](../wiki/decisions/0008-shared-domain-and-onion.md)（Shared.Domain）、[0013](../wiki/decisions/0013-commit-masterdata-binary.md)（バイナリもコミットする）
- `shared/` と `masterdata/` のコードは C# 9 の範囲で書く。`.cs` は BOM 付き UTF-8・LF、CSV は BOM なし・LF
- 範囲外: ドリンク・育成アイテムの入手、ドリンクの所持と整理、保存、DTO、RPC、画面。[lesson-card.md](../wiki/systems/lesson-card.md) 10章・実装メモの「実装はまだ」は、プロデュースから使えるようになる 2 本目で直す

## 2. 触るファイル

| 操作 | パス | 中身 | タスク |
|---|---|---|---|
| 変更 | `shared/Uta.Shared.Domain/Lesson/LessonState.cs`・`EffectExecutor.cs`・`LessonEngine.cs`・`LessonStateComparer.cs` | 3.1 | 1 |
| 変更 | `shared/Uta.Shared.Domain.Tests/Lesson/TestStates.cs` | 3.1 | 1 |
| 作成 | `shared/Uta.Shared.Domain.Tests/Lesson/LessonItemTests.cs` | 3.2 | 1 |
| 作成 | `masterdata/Definitions/Produce/Drink.cs`・`ProduceItem.cs` | 3.3 | 2 |
| 変更 | `masterdata/Definitions/Produce/Scenario.cs`、`masterdata/Definitions/Idol/Idol.cs` | 3.3 | 2 |
| 作成 | `masterdata/csv/drink.csv`・`produceItem.csv` | 3.4 | 2 |
| 変更 | `masterdata/csv/effect.csv`・`condition.csv`・`scenario.csv`・`idol.csv` | 3.4 | 2 |
| 作成（生成） | `Drink.cs`・`ProduceItem.cs`（`server/Uta.Server/Infrastructure/MasterData/Generated/Produce/` と `client/uta/Assets/Scripts/MasterData/Generated/Produce/`） | `gen.ps1 code-gen` の出力 | 2 |
| 変更（生成） | 同じ 2 つの `Generated/` の `MasterDataSchema.cs`・`Idol/Idol.cs`・`Produce/Scenario.cs` | 同上 | 2 |
| 変更（生成） | `masterdata.bytes`・`masterdata.manifest.json`（`server/Uta.Server/Infrastructure/MasterData/` と `client/uta/Assets/StreamingAssets/MasterData/`） | `gen.ps1 master-gen` の出力 | 2 |
| 変更 | `server/Uta.Server.Tests/MasterData/MasterDataTests.cs`・`MasterDataInvariantTests.cs`、`client/uta/Assets/Tests/EditMode/MasterDataLoaderTests.cs` | 3.5 | 2 |
| 作成 | `shared/Uta.Shared.Domain/Lesson/EffectGroupBuilder.cs` | 3.6 | 3 |
| 変更 | `shared/Uta.Shared.Domain/Lesson/CardCatalog.cs`・`CardDefinitionValidator.cs` | 3.7 | 3 |
| 変更 | `shared/Uta.Shared.Domain/Produce/ProduceRows.cs`・`ProduceMasterRows.cs`・`ProduceDefinitions.cs` | 3.7 | 3 |
| 変更 | `shared/Uta.Shared.Domain/Produce/ProduceCatalog.cs` | 3.8 | 3 |
| 変更 | `server/Uta.Server/Infrastructure/MasterData/CardCatalogFactory.cs`・`ProduceCatalogFactory.cs` | 3.9 | 3 |
| 変更 | `shared/Uta.Shared.Domain.Tests/Produce/` の 5 ファイル、`server/Uta.Server.Tests/MasterData/ProduceCatalogFactoryTests.cs` | 3.10 | 3 |
| 作成（生成） | `.meta` 3 つ（`EffectGroupBuilder.cs`、クライアントの `Drink.cs`・`ProduceItem.cs`） | Unity が作る | 4 |
| 変更 | 0.4 の wiki 5 ページ | 3.11 | 4 |

## 3. 型とシグネチャ

差分は `git diff` の形で書く。`#` の行はファイルのパス、`-` は消す行、`+` は足す行。

### 3.1 レッスンのエンジン

育成アイテムは、同じタイミングの持続効果より先に、入手順で 1 つずつ見る。発動条件は、自分の番が来たときの状態で判定する。

```diff
# shared/Uta.Shared.Domain.Tests/Lesson/TestStates.cs
@@ -89,5 +89,6 @@ namespace Uta.Shared.Domain.Tests.Lesson
                 s.UsesLeft,
                 s.ParamGained,
-                s.NextGrantOrder);
+                s.NextGrantOrder,
+                s.Items.Select(x => new LessonItem(x.ItemId, x.Trigger, x.Conditions, x.Effects, x.RemainingCount)).ToList());
         }
 
# shared/Uta.Shared.Domain/Lesson/EffectExecutor.cs
@@ -162,5 +162,5 @@ namespace Uta.Shared.Domain.Lesson
     /// <summary>
     /// 同じタイミングの発動を順に処理する（lesson-card.md 10章）。
-    /// 順番はサポートアビリティ → 育成アイテム → 持続効果（付与順）。いまは持続効果だけ。
+    /// 順番はサポートアビリティ → 育成アイテム → 持続効果（付与順）。サポートアビリティのレッスン中の発動はまだない。
     /// </summary>
     internal static class TriggerDispatcher
@@ -171,5 +171,5 @@ namespace Uta.Shared.Domain.Lesson
         }
 
-        /// <summary>2種類のトリガー（「使用時」と「アクティブ使用時」など）を、付与順でまとめて処理する。</summary>
+        /// <summary>2種類のトリガー（「使用時」と「アクティブ使用時」など）を、まとめて処理する。</summary>
         public static void Fire(LessonState state, IRandom random, PersistentTrigger first, PersistentTrigger second)
         {
@@ -184,4 +184,6 @@ namespace Uta.Shared.Domain.Lesson
             }
 
+            FireItems(state, random, first, second);
+
             foreach (var persistent in targets)
             {
@@ -206,4 +208,30 @@ namespace Uta.Shared.Domain.Lesson
             state.RemoveExpired();
         }
+
+        // 持続効果と違い、発動条件を満たさなかったときは回数を減らさない（produce.md 3.7）
+        private static void FireItems(LessonState state, IRandom random, PersistentTrigger first, PersistentTrigger second)
+        {
+            foreach (var item in state.Items)
+            {
+                if (state.IsFinished)
+                {
+                    return;
+                }
+
+                if ((item.Trigger != first && item.Trigger != second)
+                    || item.RemainingCount == 0
+                    || !ConditionEvaluator.AreAllSatisfied(state, item.Conditions))
+                {
+                    continue;
+                }
+
+                if (item.RemainingCount > 0)
+                {
+                    item.RemainingCount--;
+                }
+
+                EffectExecutor.ExecuteAll(state, item.Effects, random);
+            }
+        }
     }
 }
# shared/Uta.Shared.Domain/Lesson/LessonEngine.cs
@@ -30,4 +30,8 @@ namespace Uta.Shared.Domain.Lesson
             // L1. 「レッスン開始時」効果
             TriggerDispatcher.Fire(state, random, PersistentTrigger.LessonStart);
+            if (state.IsFinished)
+            {
+                return;
+            }
 
             // L2. 山札のシャッフルと、開始時手札カードの配置（produce.md 10.3）
@@ -107,5 +111,5 @@ namespace Uta.Shared.Domain.Lesson
                     return LessonApplyResultKind.Accepted;
                 case LessonCommandKind.UseDrink:
-                    // ドリンクはフェーズ5
+                    // 枠番号だけではドリンクの効果が分からないので、呼び出し側が効果を引いて UseDrink を呼ぶ
                     return LessonApplyResultKind.NotSupported;
                 default:
@@ -114,4 +118,24 @@ namespace Uta.Shared.Domain.Lesson
         }
 
+        /// <summary>
+        /// ドリンクの効果を処理する（P2 と P6 だけ。lesson-card.md 10章）。使用数を減らさず、ターンも終えない。
+        /// Accepted 以外を返したときは、状態を変えていない。
+        /// </summary>
+        public LessonApplyResultKind UseDrink(LessonState state, IReadOnlyList<EffectDef> effects, IRandom random)
+        {
+            if (effects == null)
+            {
+                throw new ArgumentNullException(nameof(effects));
+            }
+
+            if (state.Phase != LessonPhase.Player)
+            {
+                return LessonApplyResultKind.NotPlayerPhase;
+            }
+
+            EffectExecutor.ExecuteAll(state, effects, random);
+            return LessonApplyResultKind.Accepted;
+        }
+
         private LessonApplyResultKind UseCard(LessonState state, int instanceId, IRandom random)
         {
# shared/Uta.Shared.Domain/Lesson/LessonState.cs
@@ -88,4 +88,39 @@ namespace Uta.Shared.Domain.Lesson
     }
 
+    /// <summary>レッスン・試験に持ち込んだ育成アイテム（produce.md 3.7）。レッスンの間は増えも減りもしない。</summary>
+    public sealed class LessonItem
+    {
+        /// <param name="remainingCount">このレッスンで発動できる残り回数。<see cref="PersistentEffect.Unlimited"/> は無制限</param>
+        public LessonItem(
+            int itemId,
+            PersistentTrigger trigger,
+            IReadOnlyList<ConditionDef> conditions,
+            IReadOnlyList<EffectDef> effects,
+            int remainingCount)
+        {
+            if (remainingCount < PersistentEffect.Unlimited)
+            {
+                throw new ArgumentOutOfRangeException(nameof(remainingCount));
+            }
+
+            ItemId = itemId;
+            Trigger = trigger;
+            Conditions = conditions ?? throw new ArgumentNullException(nameof(conditions));
+            Effects = effects ?? throw new ArgumentNullException(nameof(effects));
+            RemainingCount = remainingCount;
+        }
+
+        public int ItemId { get; }
+        public PersistentTrigger Trigger { get; }
+
+        /// <summary>発動条件。すべて満たすときだけ発動する</summary>
+        public IReadOnlyList<ConditionDef> Conditions { get; }
+
+        public IReadOnlyList<EffectDef> Effects { get; }
+
+        /// <summary>残り回数。発動したときだけ減る。<see cref="PersistentEffect.Unlimited"/> は無制限</summary>
+        public int RemainingCount { get; internal set; }
+    }
+
     /// <summary>
     /// 1回のレッスン・試験の状態。エンジンがその場で書き換える。
@@ -100,7 +135,9 @@ namespace Uta.Shared.Domain.Lesson
         private readonly List<PersistentEffect> persistents;
         private readonly SortedSet<int> lessonEnhanced;
+        private readonly List<LessonItem> items;
 
         /// <summary>これから始めるレッスンの状態。</summary>
-        public LessonState(LessonSetup setup, IReadOnlyList<CardInstance> deck, int hp, int maxHp)
+        /// <param name="items">育成アイテム（入手順）。null は無し</param>
+        public LessonState(LessonSetup setup, IReadOnlyList<CardInstance> deck, int hp, int maxHp, IEnumerable<LessonItem> items = null)
             : this(
                 setup,
@@ -119,9 +156,11 @@ namespace Uta.Shared.Domain.Lesson
                 0,
                 0,
-                0)
+                0,
+                items)
         {
         }
 
         /// <summary>保存した状態から作り直す。</summary>
+        /// <param name="items">育成アイテム（入手順）。null は無し</param>
         public LessonState(
             LessonSetup setup,
@@ -140,5 +179,6 @@ namespace Uta.Shared.Domain.Lesson
             int usesLeft,
             int paramGained,
-            long nextGrantOrder)
+            long nextGrantOrder,
+            IEnumerable<LessonItem> items = null)
         {
             if (maxHp <= 0 || hp < 0 || hp > maxHp)
@@ -161,4 +201,5 @@ namespace Uta.Shared.Domain.Lesson
             this.persistents = new List<PersistentEffect>(persistents);
             this.lessonEnhanced = new SortedSet<int>(lessonEnhanced);
+            this.items = items == null ? new List<LessonItem>() : new List<LessonItem>(items);
             Turn = turn;
             Phase = phase;
@@ -182,4 +223,7 @@ namespace Uta.Shared.Domain.Lesson
         public IReadOnlyList<PersistentEffect> Persistents => persistents;
 
+        /// <summary>育成アイテム（入手順。同じタイミングではこの順に発動する）</summary>
+        public IReadOnlyList<LessonItem> Items => items;
+
         /// <summary>レッスン中強化したカードのインスタンス ID（昇順）</summary>
         public IReadOnlyCollection<int> LessonEnhanced => lessonEnhanced;
# shared/Uta.Shared.Domain/Lesson/LessonStateComparer.cs
@@ -87,4 +87,9 @@ namespace Uta.Shared.Domain.Lesson
             }
 
+            for (var i = 0; i < state.Items.Count; i++)
+            {
+                lines.Add("item." + Text(i) + "=" + Join(state.Items[i].ItemId, state.Items[i].RemainingCount));
+            }
+
             return lines;
         }
```

### 3.2 `LessonItemTests.cs`（全文）

```csharp
using System.Collections.Generic;
using System.Linq;
using Uta.Shared.Domain.Lesson;
using Xunit;
using static Uta.Shared.Domain.Tests.Lesson.TestCards;

namespace Uta.Shared.Domain.Tests.Lesson
{
    /// <summary>育成アイテムの発動（produce.md 3.7）。</summary>
    public sealed class LessonItemTests
    {
        private static readonly ConditionDef[] NoConditions = new ConditionDef[0];

        private static readonly LessonEngine Engine = new LessonEngine(new TestCardCatalog());

        private static LessonItem Item(int id, PersistentTrigger trigger, EffectDef effect, int remaining = PersistentEffect.Unlimited, params ConditionDef[] conditions)
        {
            return new LessonItem(id, trigger, conditions, new[] { effect }, remaining);
        }

        private static LessonState NewLesson(int cardId, LessonSetup setup, params LessonItem[] items)
        {
            return new LessonState(setup, TestStates.Deck(Enumerable.Repeat(cardId, 9)), 30, 30, items);
        }

        [Fact]
        public void Start_LessonStartItem_FiresOnce()
        {
            var state = NewLesson(Phase1Cards.F01, TestStates.NormalLesson, Item(1, PersistentTrigger.LessonStart, Shield(5)));

            Engine.Start(state, TestStates.NewRandom());

            Assert.Equal(5, state.Shield);
            Assert.Equal(PersistentEffect.Unlimited, state.Items[0].RemainingCount);
        }

        [Fact]
        public void Start_LessonStartItemReachesPerfect_StaysFinished()
        {
            var state = NewLesson(Phase1Cards.F01, TestStates.NormalLesson, Item(1, PersistentTrigger.LessonStart, Param(80)));

            Engine.Start(state, TestStates.NewRandom());

            Assert.True(state.IsFinished);
            Assert.Equal(80, state.ParamGained);
            Assert.Equal(0, state.Turn);
        }

        [Fact]
        public void TurnEnd_LimitedItem_StopsAtZero()
        {
            var state = NewLesson(Phase1Cards.F01, TestStates.NormalLesson, Item(1, PersistentTrigger.TurnEnd, Shield(3), 2));
            var random = TestStates.NewRandom();
            Engine.Start(state, random);

            var shields = new List<int>();
            var remaining = new List<int>();
            for (var i = 0; i < 3; i++)
            {
                Engine.Apply(state, LessonCommand.Skip(), random);
                shields.Add(state.Shield);
                remaining.Add(state.Items[0].RemainingCount);
            }

            Assert.Equal(new[] { 3, 6, 6 }, shields);
            Assert.Equal(new[] { 1, 0, 0 }, remaining);
        }

        [Fact]
        public void TurnEnd_ConditionNotMet_DoesNotFireNorConsumeCount()
        {
            var item = Item(1, PersistentTrigger.TurnEnd, Shield(3), 1, AtLeast(ConditionSubject.Focus, 5));
            var state = NewLesson(Phase1Cards.F01, TestStates.NormalLesson, item);
            var random = TestStates.NewRandom();
            Engine.Start(state, random);

            Engine.Apply(state, LessonCommand.Skip(), random);

            Assert.Equal(0, state.Shield);
            Assert.Equal(1, state.Items[0].RemainingCount);
        }

        [Fact]
        public void SameTrigger_ItemsFireInOrderBeforePersistents()
        {
            // SetShield は上書きなので、最後の値で順番が分かる: アイテム1（4）→ アイテム2（7）→ 持続効果（半分の 3）
            var persistent = new PersistentEffect(PersistentTrigger.TurnEnd, new[] { ScaleShield(50) }, PersistentEffect.Unlimited, PersistentEffect.Unlimited, 0, false);
            var s = TestStates.PlayerState(new[] { Phase1Cards.F01 }, new[] { 1 }, new int[0], 30, persistents: new[] { persistent });
            var state = WithItems(s, Item(1, PersistentTrigger.TurnEnd, SetShield(4)), Item(2, PersistentTrigger.TurnEnd, SetShield(7)));

            Engine.Apply(state, LessonCommand.Skip(), TestStates.NewRandom());

            Assert.Equal(3, state.Shield);
        }

        [Fact]
        public void LaterItem_ConditionSeesEarlierItemEffect()
        {
            var s = TestStates.PlayerState(new[] { Phase1Cards.F01 }, new[] { 1 }, new int[0], 30);
            var state = WithItems(
                s,
                Item(1, PersistentTrigger.TurnEnd, Status(StatusKind.Focus, 5)),
                Item(2, PersistentTrigger.TurnEnd, Shield(3), 1, AtLeast(ConditionSubject.Focus, 5)));

            Engine.Apply(state, LessonCommand.Skip(), TestStates.NewRandom());

            Assert.Equal(3, state.Shield);
        }

        [Theory]
        [InlineData(PersistentTrigger.OnActiveCardUse, 3)]
        [InlineData(PersistentTrigger.AfterActiveCardUse, 3)]
        [InlineData(PersistentTrigger.OnCardUse, 3)]
        [InlineData(PersistentTrigger.OnMentalCardUse, 0)]
        [InlineData(PersistentTrigger.AfterMentalCardUse, 0)]
        public void ActiveCardUse_FiresMatchingTriggerOnly(PersistentTrigger trigger, int impression)
        {
            // 使用数を 2 にして、ターンを終わらせない
            var s = TestStates.PlayerState(new[] { Phase1Cards.F01 }, new[] { 1 }, new int[0], 30, usesLeft: 2);
            var state = WithItems(s, Item(1, trigger, Impression(3)));

            Engine.Apply(state, LessonCommand.UseCard(1), TestStates.NewRandom());

            Assert.Equal(impression, state.Statuses.Get(StatusKind.Impression));
        }

        [Fact]
        public void PerfectByItem_LaterItemsDoNotFire()
        {
            var s = TestStates.PlayerState(new[] { Phase1Cards.F01 }, new[] { 1 }, new int[0], 30, paramGained: 79);
            var state = WithItems(s, Item(1, PersistentTrigger.TurnEnd, Param(1)), Item(2, PersistentTrigger.TurnEnd, Shield(3), 1));

            Engine.Apply(state, LessonCommand.Skip(), TestStates.NewRandom());

            Assert.True(state.IsFinished);
            Assert.Equal(0, state.Shield);
            Assert.Equal(1, state.Items[1].RemainingCount);
        }

        [Fact]
        public void UseDrink_AppliesEffectsWithoutConsumingUsesOrTurn()
        {
            var s = TestStates.PlayerState(new[] { Phase1Cards.F01 }, new[] { 1 }, new int[0], 30);
            var state = WithItems(s, Item(1, PersistentTrigger.OnCardUse, Shield(3)), Item(2, PersistentTrigger.AfterCardUse, Shield(3)));

            var result = Engine.UseDrink(state, new[] { Param(10) }, TestStates.NewRandom());

            Assert.Equal(LessonApplyResultKind.Accepted, result);
            Assert.Equal(10, state.ParamGained);
            Assert.Equal(0, state.Shield);
            Assert.Equal(1, state.UsesLeft);
            Assert.Equal(1, state.Turn);
            Assert.Equal(LessonPhase.Player, state.Phase);
            Assert.Equal(new[] { 1 }, state.Zones.Hand);
        }

        [Fact]
        public void UseDrink_EffectConditionsAreJudgedBeforeEffects()
        {
            var state = TestStates.PlayerState(new[] { Phase1Cards.F01 }, new[] { 1 }, new int[0], 30);

            Engine.UseDrink(state, new[] { Status(StatusKind.Focus, 3), If(Shield(3), AtLeast(ConditionSubject.Focus, 3)) }, TestStates.NewRandom());

            Assert.Equal(3, state.Statuses.Get(StatusKind.Focus));
            Assert.Equal(0, state.Shield);
        }

        [Fact]
        public void UseDrink_Persistent_LastsUntilLessonEnd()
        {
            var state = NewLesson(Phase1Cards.F01, TestStates.NormalLesson);
            var random = TestStates.NewRandom();
            Engine.Start(state, random);
            var drink = new[] { new EffectDef(EffectOp.AddPersistent, trigger: PersistentTrigger.TurnEnd, children: new[] { Status(StatusKind.Focus, 1) }) };

            Engine.UseDrink(state, drink, random);
            Engine.Apply(state, LessonCommand.Skip(), random);
            Engine.Apply(state, LessonCommand.Skip(), random);

            Assert.Equal(2, state.Statuses.Get(StatusKind.Focus));
        }

        [Fact]
        public void UseDrink_ReachesPerfect_FinishesLesson()
        {
            var state = TestStates.PlayerState(new[] { Phase1Cards.F01 }, new[] { 1 }, new int[0], 30, paramGained: 75);

            Engine.UseDrink(state, new[] { Param(10), Shield(3) }, TestStates.NewRandom());

            Assert.True(state.IsFinished);
            Assert.Equal(80, state.ParamGained);
            Assert.Equal(0, state.Shield);
        }

        [Fact]
        public void UseDrink_ExamEarlyEndScoreReached_StaysInPlayerPhase()
        {
            var exam = new LessonSetup(LessonKind.MidExam, ParamKind.Nothing, 2, 0, 0, new ExamSetup(new[] { new ExamTurn(ParamKind.Singing, 100), new ExamTurn(ParamKind.Singing, 100) }, 10));
            var state = TestStates.PlayerState(new[] { Phase1Cards.F01 }, new[] { 1 }, new int[0], 30, setup: exam);

            Engine.UseDrink(state, new[] { Param(10) }, TestStates.NewRandom());

            Assert.Equal(10, state.ParamGained);
            Assert.Equal(LessonPhase.Player, state.Phase);
        }

        [Fact]
        public void UseDrink_NotStarted_Rejected()
        {
            var state = NewLesson(Phase1Cards.F01, TestStates.NormalLesson);

            Assert.Equal(LessonApplyResultKind.NotPlayerPhase, Engine.UseDrink(state, new[] { Param(10) }, TestStates.NewRandom()));
            Assert.Equal(0, state.ParamGained);
        }

        [Fact]
        public void Describe_ItemsOnlyWhenPresent()
        {
            var s = TestStates.PlayerState(new[] { Phase1Cards.F01 }, new[] { 1 }, new int[0], 30);

            Assert.DoesNotContain(LessonStateComparer.Describe(s), l => l.StartsWith("item.", System.StringComparison.Ordinal));
            Assert.Contains("item.0=7,2", LessonStateComparer.Describe(WithItems(s, new LessonItem(7, PersistentTrigger.TurnEnd, NoConditions, new[] { Shield(1) }, 2))));
        }

        private static LessonState WithItems(LessonState s, params LessonItem[] items)
        {
            return new LessonState(
                s.Setup, s.Deck, s.Zones, s.Statuses, s.ParamBonuses, s.Scheduled, s.Persistents, s.LessonEnhanced,
                s.Turn, s.Phase, s.Hp, s.MaxHp, s.Shield, s.UsesLeft, s.ParamGained, s.NextGrantOrder, items);
        }
    }
}
```

### 3.3 マスタの定義

`masterdata/Definitions/Produce/Drink.cs`（全文）:

```csharp
using MasterMemory;
using MasterMemory.Addons;
using MessagePack;

namespace Uta.MasterData
{
    [MemoryTable("drink"), MessagePackObject(true)]
    public class Drink : IValidatable<Drink>
    {
        [PrimaryKey]
        public int DrinkId { get; init; }

        [Unique]
        public string Name { get; init; } = "";

        public Plan Plan { get; init; }

        [Exists(typeof(Effect), nameof(Effect.EffectGroupId))]
        public int EffectGroupId { get; init; }

        public string Description { get; init; } = "";

        void IValidatable<Drink>.Validate(IValidator<Drink> validator)
        {
            validator.Validate(x => !string.IsNullOrWhiteSpace(x.Name), "drink: Name が空");
            validator.Validate(x => x.Plan != Plan.Nothing, "drink: Plan が Nothing");
            validator.Validate(x => x.EffectGroupId != 0, "drink: EffectGroupId が 0");
            validator.Validate(x => !string.IsNullOrWhiteSpace(x.Description), "drink: Description が空");
        }
    }
}
```

`masterdata/Definitions/Produce/ProduceItem.cs`（全文）:

```csharp
using MasterMemory;
using MasterMemory.Addons;
using MessagePack;

namespace Uta.MasterData
{
    [MemoryTable("produceItem"), MessagePackObject(true)]
    public class ProduceItem : IValidatable<ProduceItem>
    {
        [PrimaryKey]
        public int ProduceItemId { get; init; }

        [Unique]
        public string Name { get; init; } = "";

        public Plan Plan { get; init; }

        public PersistentTrigger Trigger { get; init; }

        [Exists(typeof(Condition), nameof(Condition.ConditionGroupId), AllowEmpty = true)]
        public int ConditionGroupId { get; init; }

        [Exists(typeof(Effect), nameof(Effect.EffectGroupId))]
        public int EffectGroupId { get; init; }

        public int LimitPerLesson { get; init; }

        public bool InExamPool { get; init; }

        public string Description { get; init; } = "";

        void IValidatable<ProduceItem>.Validate(IValidator<ProduceItem> validator)
        {
            validator.Validate(x => !string.IsNullOrWhiteSpace(x.Name), "produceItem: Name が空");
            validator.Validate(x => x.Plan != Plan.Nothing, "produceItem: Plan が Nothing");
            validator.Validate(
                x => x.Trigger != PersistentTrigger.Nothing && x.Trigger != PersistentTrigger.EveryNTurns,
                "produceItem: Trigger が Nothing か EveryNTurns");
            validator.Validate(x => x.EffectGroupId != 0, "produceItem: EffectGroupId が 0");
            validator.Validate(x => x.LimitPerLesson >= 0, "produceItem: LimitPerLesson が負");
            validator.Validate(x => !string.IsNullOrWhiteSpace(x.Description), "produceItem: Description が空");
        }
    }
}
```

`Scenario.cs`・`Idol.cs`:

```diff
# masterdata/Definitions/Idol/Idol.cs
@@ -45,4 +45,7 @@ namespace Uta.MasterData
         public int UniqueCardId { get; init; }
 
+        [Exists(typeof(ProduceItem), nameof(ProduceItem.ProduceItemId))]
+        public int UniqueItemId { get; init; }
+
         void IValidatable<Idol>.Validate(IValidator<Idol> validator)
         {
@@ -56,4 +59,5 @@ namespace Uta.MasterData
                 "idol: Recommend が Nothing か、Plan と合わない");
             validator.Validate(x => x.MaxHp >= 1, "idol: MaxHp が 1 未満");
+            validator.Validate(x => x.UniqueItemId != 0, "idol: UniqueItemId が 0");
             validator.Validate(
                 x => x.InitialSinging >= 0 && x.InitialRhythm >= 0 && x.InitialExpression >= 0
# masterdata/Definitions/Produce/Scenario.cs
@@ -22,4 +22,6 @@ namespace Uta.MasterData
         public int RestStartWeek { get; init; }
 
+        public int ClearDrinkRatePerTenThousand { get; init; }
+
         void IValidatable<Scenario>.Validate(IValidator<Scenario> validator)
         {
@@ -29,4 +31,7 @@ namespace Uta.MasterData
             validator.Validate(x => x.RetryCount >= 0, "scenario: RetryCount が負");
             validator.Validate(x => x.RestStartWeek >= 1, "scenario: RestStartWeek が 1 未満");
+            validator.Validate(
+                x => x.ClearDrinkRatePerTenThousand >= 0 && x.ClearDrinkRatePerTenThousand <= 10000,
+                "scenario: ClearDrinkRatePerTenThousand が 0〜10000 の外");
         }
     }
```

### 3.4 CSV

`masterdata/csv/drink.csv`（全文。ファイルの最後は改行）:

```
Drink,,,,
出典: uta_docs/wiki/systems/produce.md 3.6,,,,
int,string,Plan,int,string
DrinkId,Name,Plan,EffectGroupId,Description
1,レモンスカッシュ,Free,500011,パラメータ+10
2,ほうじ茶,Free,500021,元気+7
3,はちみつミルク,Free,500031,体力回復6
4,エナジーゼリー,Free,500041,スキルカード使用数追加+1
101,グレープフルーツジュース,Sense,501011,好調3ターン
102,抹茶ラテ,Sense,501021,集中+3
103,ジンジャーエール,Sense,501031,絶好調1ターン、元気+9
104,カフェモカ,Sense,501041,以降、ターン終了時、集中+1
201,ピーチティー,Logic,502011,好印象+3
202,ココア,Logic,502021,やる気+3
203,カモミールティー,Logic,502031,好印象の100%分パラメータ上昇、元気+3
204,ミルクティー,Logic,502041,以降、ターン終了時、好印象+1
```

`masterdata/csv/produceItem.csv`（全文）:

```
ProduceItem,,,,,,,,
出典: uta_docs/wiki/systems/produce.md 3.7,,,,,,,,
int,string,Plan,PersistentTrigger,int,int,int,bool,string
ProduceItemId,Name,Plan,Trigger,ConditionGroupId,EffectGroupId,LimitPerLesson,InExamPool,Description
1,メトロノーム,Free,LessonStart,,600011,0,TRUE,レッスン開始時、元気+5
2,保温ボトル,Free,TurnStart,600021,600021,2,TRUE,ターン開始時、体力が50%以下の場合、体力回復3（レッスン内2回）
101,ピンバッジ,Sense,AfterActiveCardUse,601011,601011,2,TRUE,アクティブスキルカード使用後、好調が1ターン以上の場合、パラメータ+3（レッスン内2回）
102,手鏡,Sense,TurnEnd,601021,601021,1,TRUE,ターン終了時、集中が5以上の場合、集中+2（レッスン内1回）
201,しおり,Logic,TurnEnd,602011,602011,2,TRUE,ターン終了時、好印象が6以上の場合、好印象の50%分パラメータ上昇（レッスン内2回）
202,砂時計,Logic,OnMentalCardUse,,602021,3,TRUE,メンタルスキルカード使用時、やる気+1（レッスン内3回）
301,仮アイテム1,Sense,TurnStart,603011,603011,1,FALSE,ターン開始時、好調が1ターン以上の場合、パラメータ+6（レッスン内1回）
302,仮アイテム2,Logic,TurnEnd,603021,603021,2,FALSE,ターン終了時、好印象が3以上の場合、好印象+2（レッスン内2回）
303,仮アイテム3,Sense,TurnStart,603031,603031,2,FALSE,ターン開始時、集中が3以上の場合、集中+2（レッスン内2回）
304,仮アイテム4,Logic,AfterMentalCardUse,603041,603041,3,FALSE,メンタルスキルカード使用後、やる気が3以上の場合、元気+3（レッスン内3回）
```

`masterdata/csv/scenario.csv`（全文を置き換える）:

```
Scenario,,,,,,,
出典: uta_docs/wiki/systems/produce.md,,,,,,,
int,string,Difficulty,int,int,int,int,int
ScenarioId,Name,Difficulty,WeekCount,ParamCap,RetryCount,RestStartWeek,ClearDrinkRatePerTenThousand
1,最短シナリオ（仮）,Beginner,3,1000,3,1,5000
2,初級（仮）,Beginner,13,1000,3,1,5000
3,中級（仮）,Intermediate,16,1500,3,1,5000
4,上級（仮）,Advanced,18,1800,3,6,5000
```

`masterdata/csv/idol.csv`（全文を置き換える）:

```
Idol,,,,,,,,,,,,,,,,,
出典: uta_docs/wiki/systems/idol-support.md,,,,,,,,,,,,,,,,,
int,string,Rarity,Plan,RecommendKind,int,int,int,int,int,int,int,int,ParamKind,ParamKind,ParamKind,int,int
IdolId,Name,Rarity,Plan,Recommend,MaxHp,InitialSinging,InitialRhythm,InitialExpression,BonusSingingPerThousand,BonusRhythmPerThousand,BonusExpressionPerThousand,ExamPatternId,FirstParam,SecondParam,ThirdParam,UniqueCardId,UniqueItemId
1,仮アイドル1（感性R）,R,Sense,GoodCondition,30,30,20,10,50,30,20,1,Singing,Rhythm,Expression,107,301
2,仮アイドル2（理論R）,R,Logic,Impression,30,10,30,20,20,50,30,2,Rhythm,Expression,Singing,207,302
3,仮アイドル3（感性SR）,SR,Sense,Focus,32,40,30,20,70,50,30,3,Expression,Singing,Rhythm,107,303
4,仮アイドル4（理論SSR）,SSR,Logic,Motivation,35,50,40,30,100,70,50,4,Singing,Expression,Rhythm,207,304
```

`masterdata/csv/effect.csv`・`condition.csv` は、2 行目の「14章」を「14章・produce.md 3.6・3.7」に直す（列の数は変えない）。

`masterdata/csv/effect.csv` の末尾に足す 26 行:

```
500011,1,GainParam,,,10,,,,,,
500021,1,AddShield,,,7,,,,,,
500031,1,RecoverHp,,,6,,,,,,
500041,1,AddCardUses,,,1,,,,,,
501011,1,AddStatus,GoodCondition,,3,,,,,,
501021,1,AddStatus,Focus,,3,,,,,,
501031,1,AddStatus,Excellent,,1,,,,,,
501031,2,AddShield,,,9,,,,,,
501041,1,AddPersistent,,TurnEnd,,,,,,501042,
501042,1,AddStatus,Focus,,1,,,,,,
502011,1,AddStatus,Impression,,3,,,,,,
502021,1,AddStatus,Motivation,,3,,,,,,
502031,1,GainParamByImpression,,,100,,,,,,
502031,2,AddShield,,,3,,,,,,
502041,1,AddPersistent,,TurnEnd,,,,,,502042,
502042,1,AddStatus,Impression,,1,,,,,,
600011,1,AddShield,,,5,,,,,,
600021,1,RecoverHp,,,3,,,,,,
601011,1,GainParam,,,3,,,,,,
601021,1,AddStatus,Focus,,2,,,,,,
602011,1,GainParamByImpression,,,50,,,,,,
602021,1,AddStatus,Motivation,,1,,,,,,
603011,1,GainParam,,,6,,,,,,
603021,1,AddStatus,Impression,,2,,,,,,
603031,1,AddStatus,Focus,,2,,,,,,
603041,1,AddShield,,,3,,,,,,
```

`masterdata/csv/condition.csv` の末尾に足す 8 行:

```
600021,1,HpPercent,LessOrEqual,50
601011,1,GoodConditionTurns,GreaterOrEqual,1
601021,1,Focus,GreaterOrEqual,5
602011,1,Impression,GreaterOrEqual,6
603011,1,GoodConditionTurns,GreaterOrEqual,1
603021,1,Impression,GreaterOrEqual,3
603031,1,Focus,GreaterOrEqual,3
603041,1,Motivation,GreaterOrEqual,3
```

### 3.5 マスタのテスト

```diff
# client/uta/Assets/Tests/EditMode/MasterDataLoaderTests.cs
@@ -28,6 +28,6 @@ namespace Uta.Client.Tests
             Assert.AreEqual(72, db.CardFaceTable.Count, "CardFaceTable");
             Assert.AreEqual(72, db.CardCostTable.Count, "CardCostTable");
-            Assert.AreEqual(129, db.EffectTable.Count, "EffectTable");
-            Assert.AreEqual(14, db.ConditionTable.Count, "ConditionTable");
+            Assert.AreEqual(155, db.EffectTable.Count, "EffectTable");
+            Assert.AreEqual(22, db.ConditionTable.Count, "ConditionTable");
             Assert.AreEqual(4, db.ScenarioTable.Count, "ScenarioTable");
             Assert.AreEqual(50, db.ScenarioWeekTable.Count, "ScenarioWeekTable");
@@ -41,4 +41,6 @@ namespace Uta.Client.Tests
             Assert.AreEqual(4, db.OfferRarityWeightTable.Count, "OfferRarityWeightTable");
             Assert.AreEqual(100, db.PlayerLevelExpTable.Count, "PlayerLevelExpTable");
+            Assert.AreEqual(12, db.DrinkTable.Count, "DrinkTable");
+            Assert.AreEqual(10, db.ProduceItemTable.Count, "ProduceItemTable");
             Assert.AreEqual(4, db.IdolTable.Count, "IdolTable");
             Assert.AreEqual(12, db.IdolRecommendDeckTable.Count, "IdolRecommendDeckTable");
# server/Uta.Server.Tests/MasterData/MasterDataTests.cs
@@ -45,6 +45,6 @@ public class MasterDataTests
         Assert.Equal(72, Db.CardFaceTable.Count);
         Assert.Equal(72, Db.CardCostTable.Count);
-        Assert.Equal(129, Db.EffectTable.Count);
-        Assert.Equal(14, Db.ConditionTable.Count);
+        Assert.Equal(155, Db.EffectTable.Count);
+        Assert.Equal(22, Db.ConditionTable.Count);
     }
 
@@ -87,14 +87,15 @@ public class MasterDataTests
 
     [Theory]
-    [InlineData(EffectOp.GainParam, 26, 329)]
-    [InlineData(EffectOp.GainParamByImpression, 6, 840)]
+    [InlineData(EffectOp.GainParam, 29, 348)]
+    [InlineData(EffectOp.GainParamByImpression, 8, 990)]
     [InlineData(EffectOp.GainParamByShield, 8, 890)]
     [InlineData(EffectOp.GainParamByMotivation, 2, 270)]
-    [InlineData(EffectOp.AddShield, 24, 98)]
-    [InlineData(EffectOp.AddStatus, 53, 148)]
-    [InlineData(EffectOp.AddCardUses, 2, 2)]
+    [InlineData(EffectOp.AddShield, 29, 125)]
+    [InlineData(EffectOp.RecoverHp, 2, 9)]
+    [InlineData(EffectOp.AddStatus, 64, 170)]
+    [InlineData(EffectOp.AddCardUses, 3, 3)]
     [InlineData(EffectOp.DrawCards, 2, 4)]
     [InlineData(EffectOp.ScaleShield, 2, 100)]
-    [InlineData(EffectOp.AddPersistent, 4, 0)]
+    [InlineData(EffectOp.AddPersistent, 6, 0)]
     public void Effects_CountAndValueSumByOp(EffectOp op, int count, int valueSum)
     {
@@ -198,4 +199,6 @@ public class MasterDataTests
         Assert.Equal(4, Db.OfferRarityWeightTable.Count);
         Assert.Equal(100, Db.PlayerLevelExpTable.Count);
+        Assert.Equal(12, Db.DrinkTable.Count);
+        Assert.Equal(10, Db.ProduceItemTable.Count);
     }
 
```

```diff
# server/Uta.Server.Tests/MasterData/MasterDataInvariantTests.cs
@@ -329,3 +329,32 @@ public class MasterDataInvariantTests
         Assert.True(Db.DuplicateConversionTable.Count == 6, $"duplicateConversion が 6 行でない ({Db.DuplicateConversionTable.Count} 行)");
     }
+
+    [Fact]
+    public void ProduceItems_EffectsHaveNoPersistentNorScheduleNorZoneOpAtLessonStart()
+    {
+        foreach (var item in Db.ProduceItemTable.All)
+        {
+            foreach (var effect in Db.EffectTable.All.Where(x => x.EffectGroupId == item.EffectGroupId))
+            {
+                Assert.True(
+                    effect.Op != EffectOp.AddPersistent && effect.Op != EffectOp.ScheduleEffect,
+                    $"produceItem {item.ProduceItemId} の効果に {effect.Op} がある");
+                Assert.True(
+                    item.Trigger != PersistentTrigger.LessonStart
+                        || effect.Op is not (EffectOp.DrawCards or EffectOp.ReplaceHand or EffectOp.EnhanceHand or EffectOp.CreateCard),
+                    $"produceItem {item.ProduceItemId} は LessonStart なのに、効果に {effect.Op} がある");
+            }
+        }
+    }
+
+    [Fact]
+    public void Idols_UniqueItemIsOutOfExamPoolAndPlanMatches()
+    {
+        foreach (var idol in Db.IdolTable.All)
+        {
+            var item = Db.ProduceItemTable.FindByProduceItemId(idol.UniqueItemId);
+            Assert.False(item.InExamPool, $"idol {idol.IdolId} の UniqueItemId {idol.UniqueItemId} が中間試験の抽選に入っている");
+            Assert.True(item.Plan == idol.Plan, $"idol {idol.IdolId} の UniqueItemId {idol.UniqueItemId} の Plan ({item.Plan}) が idol の Plan ({idol.Plan}) と違う");
+        }
+    }
 }
```

### 3.6 `EffectGroupBuilder.cs`（全文）

```csharp
using System;
using System.Collections.Generic;
using System.Linq;

namespace Uta.Shared.Domain.Lesson
{
    /// <summary>
    /// マスタの効果・条件の行を、グループ ID ごとに定義へ組み立てる。
    /// カードとプロデュース（ドリンク・育成アイテム）で同じ組み立て方にするために共用する。
    /// </summary>
    internal sealed class EffectGroupBuilder
    {
        // 効果のグループをたどる深さの上限（最初のグループを 1 と数え、これに入ろうとしたらエラー）
        private const int MaxEffectDepth = 5;

        private readonly Dictionary<int, List<EffectRow>> effectsByGroup = new Dictionary<int, List<EffectRow>>();
        private readonly Dictionary<int, List<ConditionRow>> conditionsByGroup = new Dictionary<int, List<ConditionRow>>();
        private readonly Action<string> addError;

        public EffectGroupBuilder(IReadOnlyList<EffectRow> effects, IReadOnlyList<ConditionRow> conditions, Action<string> addError)
        {
            this.addError = addError;
            foreach (var row in effects)
            {
                Add(effectsByGroup, row.EffectGroupId, row);
            }

            foreach (var row in conditions)
            {
                Add(conditionsByGroup, row.ConditionGroupId, row);
            }
        }

        /// <summary>作れなければ（エラーを足して）null。</summary>
        public IReadOnlyList<ConditionDef> BuildConditions(int groupId)
        {
            if (!conditionsByGroup.TryGetValue(groupId, out var rows))
            {
                addError("条件グループ " + groupId + " がない");
                return null;
            }

            var result = new List<ConditionDef>();
            foreach (var row in rows.OrderBy(x => x.Order))
            {
                result.Add(new ConditionDef(row.Subject, row.Comparator, row.Value));
            }

            return result;
        }

        /// <summary>作れなければ（エラーを足して）null。</summary>
        public IReadOnlyList<EffectDef> BuildEffects(int groupId)
        {
            return BuildEffects(groupId, 1);
        }

        private IReadOnlyList<EffectDef> BuildEffects(int groupId, int depth)
        {
            if (depth >= MaxEffectDepth)
            {
                addError("効果グループ " + groupId + ": 入れ子が深すぎる（循環の疑い）");
                return null;
            }

            if (!effectsByGroup.TryGetValue(groupId, out var rows))
            {
                addError("効果グループ " + groupId + " がない");
                return null;
            }

            var result = new List<EffectDef>();
            var failed = false;
            foreach (var row in rows.OrderBy(x => x.Order))
            {
                var conditions = row.RefConditionGroupId == 0 ? null : BuildConditions(row.RefConditionGroupId);
                var children = row.RefEffectGroupId == 0 ? null : BuildEffects(row.RefEffectGroupId, depth + 1);
                if ((row.RefConditionGroupId != 0 && conditions == null) || (row.RefEffectGroupId != 0 && children == null))
                {
                    failed = true;
                    continue;
                }

                result.Add(new EffectDef(
                    row.Op,
                    row.Status,
                    row.Trigger,
                    row.Value,
                    row.Arg1,
                    row.Arg2,
                    row.Arg3,
                    row.RefCardId,
                    conditions,
                    children));
            }

            return failed ? null : result;
        }

        private static void Add<TRow>(Dictionary<int, List<TRow>> map, int key, TRow row)
        {
            if (!map.TryGetValue(key, out var list))
            {
                list = new List<TRow>();
                map.Add(key, list);
            }

            list.Add(row);
        }
    }
}
```

### 3.7 カードの組み立て・検証と、プロデュースの行・定義の型

```diff
# shared/Uta.Shared.Domain/Lesson/CardCatalog.cs
@@ -11,7 +11,4 @@ namespace Uta.Shared.Domain.Lesson
     public sealed class CardCatalog : ICardCatalog
     {
-        // 効果のグループをたどる深さの上限（面から呼ぶ最初のグループを 1 と数え、これに入ろうとしたらエラー）
-        private const int MaxEffectDepth = 5;
-
         private readonly Dictionary<int, CardDefinition> cards;
 
@@ -113,6 +110,5 @@ namespace Uta.Shared.Domain.Lesson
             private readonly Dictionary<int, List<CardFaceRow>> facesByCard = new Dictionary<int, List<CardFaceRow>>();
             private readonly Dictionary<long, List<CardCostRow>> costsByFace = new Dictionary<long, List<CardCostRow>>();
-            private readonly Dictionary<int, List<EffectRow>> effectsByGroup = new Dictionary<int, List<EffectRow>>();
-            private readonly Dictionary<int, List<ConditionRow>> conditionsByGroup = new Dictionary<int, List<ConditionRow>>();
+            private readonly EffectGroupBuilder groups;
 
             public Builder(
@@ -132,13 +128,5 @@ namespace Uta.Shared.Domain.Lesson
                 }
 
-                foreach (var row in effects)
-                {
-                    Add(effectsByGroup, row.EffectGroupId, row);
-                }
-
-                foreach (var row in conditions)
-                {
-                    Add(conditionsByGroup, row.ConditionGroupId, row);
-                }
+                groups = new EffectGroupBuilder(effects, conditions, AddError);
             }
 
@@ -236,5 +224,5 @@ namespace Uta.Shared.Domain.Lesson
                 if (row.UseConditionGroupId != 0)
                 {
-                    var built = BuildConditions(row.UseConditionGroupId);
+                    var built = groups.BuildConditions(row.UseConditionGroupId);
                     if (built == null)
                     {
@@ -245,5 +233,5 @@ namespace Uta.Shared.Domain.Lesson
                 }
 
-                var effects = BuildEffects(row.EffectGroupId, 1);
+                var effects = groups.BuildEffects(row.EffectGroupId);
                 if (effects == null)
                 {
@@ -253,63 +241,4 @@ namespace Uta.Shared.Domain.Lesson
                 return new CardFace(costs, useConditions, effects);
             }
-
-            private IReadOnlyList<ConditionDef> BuildConditions(int groupId)
-            {
-                if (!conditionsByGroup.TryGetValue(groupId, out var rows) || rows.Count == 0)
-                {
-                    AddError("条件グループ " + groupId + " がない");
-                    return null;
-                }
-
-                var result = new List<ConditionDef>();
-                foreach (var row in rows.OrderBy(x => x.Order))
-                {
-                    result.Add(new ConditionDef(row.Subject, row.Comparator, row.Value));
-                }
-
-                return result;
-            }
-
-            private IReadOnlyList<EffectDef> BuildEffects(int groupId, int depth)
-            {
-                if (depth >= MaxEffectDepth)
-                {
-                    AddError("効果グループ " + groupId + ": 入れ子が深すぎる（循環の疑い）");
-                    return null;
-                }
-
-                if (!effectsByGroup.TryGetValue(groupId, out var rows) || rows.Count == 0)
-                {
-                    AddError("効果グループ " + groupId + " がない");
-                    return null;
-                }
-
-                var result = new List<EffectDef>();
-                var failed = false;
-                foreach (var row in rows.OrderBy(x => x.Order))
-                {
-                    var conditions = row.RefConditionGroupId == 0 ? null : BuildConditions(row.RefConditionGroupId);
-                    var children = row.RefEffectGroupId == 0 ? null : BuildEffects(row.RefEffectGroupId, depth + 1);
-                    if ((row.RefConditionGroupId != 0 && conditions == null) || (row.RefEffectGroupId != 0 && children == null))
-                    {
-                        failed = true;
-                        continue;
-                    }
-
-                    result.Add(new EffectDef(
-                        row.Op,
-                        row.Status,
-                        row.Trigger,
-                        row.Value,
-                        row.Arg1,
-                        row.Arg2,
-                        row.Arg3,
-                        row.RefCardId,
-                        conditions,
-                        children));
-                }
-
-                return failed ? null : result;
-            }
         }
     }
# shared/Uta.Shared.Domain/Lesson/CardDefinitionValidator.cs
@@ -50,4 +50,43 @@ namespace Uta.Shared.Domain.Lesson
         }
 
+        /// <summary>カード以外（ドリンク・育成アイテム）の効果の並びを検査する。問題には prefix を付ける。</summary>
+        internal static IReadOnlyList<string> ValidateEffects(IReadOnlyList<EffectDef> effects, string prefix)
+        {
+            var errors = new List<string>();
+            foreach (var effect in effects)
+            {
+                ValidateEffect(effect, prefix, errors, false);
+            }
+
+            return errors;
+        }
+
+        /// <summary>カード以外（育成アイテム）の条件の並びを検査する。問題には prefix を付ける。</summary>
+        internal static IReadOnlyList<string> ValidateConditions(IReadOnlyList<ConditionDef> conditions, string prefix)
+        {
+            var errors = new List<string>();
+            foreach (var condition in conditions)
+            {
+                ValidateCondition(condition, prefix, errors);
+            }
+
+            return errors;
+        }
+
+        /// <summary>ゾーンを操作する Op か。レッスン開始時（L1）はゾーンが空なので置けない。</summary>
+        internal static bool IsZoneOp(EffectOp op)
+        {
+            return op == EffectOp.DrawCards || op == EffectOp.ReplaceHand
+                || op == EffectOp.EnhanceHand || op == EffectOp.CreateCard;
+        }
+
+        /// <summary>持続効果・育成アイテムのトリガーに使えるか。</summary>
+        internal static bool IsPersistentTrigger(PersistentTrigger value)
+        {
+            return value >= PersistentTrigger.LessonStart
+                && value <= PersistentTrigger.TurnEnd
+                && value != PersistentTrigger.EveryNTurns;
+        }
+
         private static void ValidateFace(CardDefinition card, CardFace face, string faceName, List<string> errors)
         {
@@ -146,6 +185,5 @@ namespace Uta.Shared.Domain.Lesson
                     foreach (var child in effect.Children)
                     {
-                        if (child.Op == EffectOp.DrawCards || child.Op == EffectOp.ReplaceHand
-                            || child.Op == EffectOp.EnhanceHand || child.Op == EffectOp.CreateCard)
+                        if (IsZoneOp(child.Op))
                         {
                             errors.Add(prefix + "レッスン開始時の効果が " + child.Op + " でゾーンを操作している");
@@ -170,11 +208,4 @@ namespace Uta.Shared.Domain.Lesson
         }
 
-        private static bool IsPersistentTrigger(PersistentTrigger value)
-        {
-            return value >= PersistentTrigger.LessonStart
-                && value <= PersistentTrigger.TurnEnd
-                && value != PersistentTrigger.EveryNTurns;
-        }
-
         private static bool IsDefined(CostKind value)
         {
# shared/Uta.Shared.Domain/Produce/ProduceDefinitions.cs
@@ -80,4 +80,5 @@ namespace Uta.Shared.Domain.Produce
             int retryCount,
             int restStartWeek,
+            int clearDrinkRatePerTenThousand,
             IReadOnlyList<WeekDefinition> weeks)
         {
@@ -89,4 +90,5 @@ namespace Uta.Shared.Domain.Produce
             RetryCount = retryCount;
             RestStartWeek = restStartWeek;
+            ClearDrinkRatePerTenThousand = clearDrinkRatePerTenThousand;
             Weeks = weeks;
         }
@@ -102,4 +104,7 @@ namespace Uta.Shared.Domain.Produce
         public int RestStartWeek { get; }
 
+        /// <summary>レッスンのクリア報酬でドリンクが出る率（万分率。produce.md 3.6）</summary>
+        public int ClearDrinkRatePerTenThousand { get; }
+
         /// <summary>週 1 から</summary>
         public IReadOnlyList<WeekDefinition> Weeks { get; }
@@ -169,4 +174,5 @@ namespace Uta.Shared.Domain.Produce
             ParamKind thirdParam,
             int uniqueCardId,
+            int uniqueItemId,
             IReadOnlyList<int> recommendCardIds,
             int[] initialParams,
@@ -184,4 +190,5 @@ namespace Uta.Shared.Domain.Produce
             ThirdParam = thirdParam;
             UniqueCardId = uniqueCardId;
+            UniqueItemId = uniqueItemId;
             RecommendCardIds = recommendCardIds;
             this.initialParams = initialParams;
@@ -201,4 +208,7 @@ namespace Uta.Shared.Domain.Produce
         public int UniqueCardId { get; }
 
+        /// <summary>固有育成アイテム</summary>
+        public int UniqueItemId { get; }
+
         /// <summary>おすすめデッキ。Order の昇順</summary>
         public IReadOnlyList<int> RecommendCardIds { get; }
@@ -283,3 +293,61 @@ namespace Uta.Shared.Domain.Produce
         public int MaxLevelAtFullLimitBreak { get; }
     }
+
+    /// <summary>ドリンク（produce.md 3.6）。</summary>
+    public sealed class DrinkDefinition
+    {
+        internal DrinkDefinition(int drinkId, Plan plan, IReadOnlyList<EffectDef> effects)
+        {
+            DrinkId = drinkId;
+            Plan = plan;
+            Effects = effects;
+        }
+
+        public int DrinkId { get; }
+
+        /// <summary>Free は全プラン共通</summary>
+        public Plan Plan { get; }
+
+        public IReadOnlyList<EffectDef> Effects { get; }
+    }
+
+    /// <summary>育成アイテム（produce.md 3.7）。</summary>
+    public sealed class ProduceItemDefinition
+    {
+        internal ProduceItemDefinition(
+            int produceItemId,
+            Plan plan,
+            PersistentTrigger trigger,
+            IReadOnlyList<ConditionDef> conditions,
+            IReadOnlyList<EffectDef> effects,
+            int limitPerLesson,
+            bool inExamPool)
+        {
+            ProduceItemId = produceItemId;
+            Plan = plan;
+            Trigger = trigger;
+            Conditions = conditions;
+            Effects = effects;
+            LimitPerLesson = limitPerLesson;
+            InExamPool = inExamPool;
+        }
+
+        public int ProduceItemId { get; }
+
+        /// <summary>Free は全プラン共通</summary>
+        public Plan Plan { get; }
+
+        public PersistentTrigger Trigger { get; }
+
+        /// <summary>発動条件。空なら条件なし</summary>
+        public IReadOnlyList<ConditionDef> Conditions { get; }
+
+        public IReadOnlyList<EffectDef> Effects { get; }
+
+        /// <summary>レッスン内で発動できる回数。0 は制限なし</summary>
+        public int LimitPerLesson { get; }
+
+        /// <summary>中間試験の合格の抽選に入るか。固有育成アイテムは偽</summary>
+        public bool InExamPool { get; }
+    }
 }
# shared/Uta.Shared.Domain/Produce/ProduceMasterRows.cs
@@ -1,3 +1,4 @@
 using System.Collections.Generic;
+using Uta.Shared.Domain.Lesson;
 
 namespace Uta.Shared.Domain.Produce
@@ -25,4 +26,13 @@ namespace Uta.Shared.Domain.Produce
         public IReadOnlyList<SupportLevelCapRow> SupportLevelCaps { get; set; } = new SupportLevelCapRow[0];
         public IReadOnlyList<CommonDeckCardRow> CommonDeckCards { get; set; } = new CommonDeckCardRow[0];
+
+        /// <summary>CardCatalog.Create に渡すものと同じ行（ドリンク・育成アイテムの効果を引くため）</summary>
+        public IReadOnlyList<EffectRow> Effects { get; set; } = new EffectRow[0];
+
+        /// <summary>CardCatalog.Create に渡すものと同じ行</summary>
+        public IReadOnlyList<ConditionRow> Conditions { get; set; } = new ConditionRow[0];
+
+        public IReadOnlyList<DrinkRow> Drinks { get; set; } = new DrinkRow[0];
+        public IReadOnlyList<ProduceItemRow> ProduceItems { get; set; } = new ProduceItemRow[0];
     }
 }
# shared/Uta.Shared.Domain/Produce/ProduceRows.cs
@@ -9,5 +9,5 @@ namespace Uta.Shared.Domain.Produce
     public readonly struct ScenarioRow
     {
-        public ScenarioRow(int scenarioId, string name, Difficulty difficulty, int weekCount, int paramCap, int retryCount, int restStartWeek)
+        public ScenarioRow(int scenarioId, string name, Difficulty difficulty, int weekCount, int paramCap, int retryCount, int restStartWeek, int clearDrinkRatePerTenThousand)
         {
             ScenarioId = scenarioId;
@@ -18,4 +18,5 @@ namespace Uta.Shared.Domain.Produce
             RetryCount = retryCount;
             RestStartWeek = restStartWeek;
+            ClearDrinkRatePerTenThousand = clearDrinkRatePerTenThousand;
         }
 
@@ -27,4 +28,5 @@ namespace Uta.Shared.Domain.Produce
         public int RetryCount { get; }
         public int RestStartWeek { get; }
+        public int ClearDrinkRatePerTenThousand { get; }
     }
 
@@ -211,5 +213,5 @@ namespace Uta.Shared.Domain.Produce
     public readonly struct IdolRow
     {
-        public IdolRow(int idolId, string name, Rarity rarity, Plan plan, RecommendKind recommend, int maxHp, int initialSinging, int initialRhythm, int initialExpression, int bonusSingingPerThousand, int bonusRhythmPerThousand, int bonusExpressionPerThousand, int examPatternId, ParamKind firstParam, ParamKind secondParam, ParamKind thirdParam, int uniqueCardId)
+        public IdolRow(int idolId, string name, Rarity rarity, Plan plan, RecommendKind recommend, int maxHp, int initialSinging, int initialRhythm, int initialExpression, int bonusSingingPerThousand, int bonusRhythmPerThousand, int bonusExpressionPerThousand, int examPatternId, ParamKind firstParam, ParamKind secondParam, ParamKind thirdParam, int uniqueCardId, int uniqueItemId)
         {
             IdolId = idolId;
@@ -230,4 +232,5 @@ namespace Uta.Shared.Domain.Produce
             ThirdParam = thirdParam;
             UniqueCardId = uniqueCardId;
+            UniqueItemId = uniqueItemId;
         }
 
@@ -249,4 +252,5 @@ namespace Uta.Shared.Domain.Produce
         public ParamKind ThirdParam { get; }
         public int UniqueCardId { get; }
+        public int UniqueItemId { get; }
     }
 
@@ -333,3 +337,43 @@ namespace Uta.Shared.Domain.Produce
         public int CardId { get; }
     }
+
+    /// <summary>drink テーブルの 1 行。名前と説明文は計算に使わないので持たない。</summary>
+    public readonly struct DrinkRow
+    {
+        public DrinkRow(int drinkId, Plan plan, int effectGroupId)
+        {
+            DrinkId = drinkId;
+            Plan = plan;
+            EffectGroupId = effectGroupId;
+        }
+
+        public int DrinkId { get; }
+        public Plan Plan { get; }
+        public int EffectGroupId { get; }
+    }
+
+    /// <summary>produceItem テーブルの 1 行。名前と説明文は計算に使わないので持たない。</summary>
+    public readonly struct ProduceItemRow
+    {
+        /// <param name="conditionGroupId">0 は発動条件なし</param>
+        /// <param name="limitPerLesson">0 は制限なし</param>
+        public ProduceItemRow(int produceItemId, Plan plan, PersistentTrigger trigger, int conditionGroupId, int effectGroupId, int limitPerLesson, bool inExamPool)
+        {
+            ProduceItemId = produceItemId;
+            Plan = plan;
+            Trigger = trigger;
+            ConditionGroupId = conditionGroupId;
+            EffectGroupId = effectGroupId;
+            LimitPerLesson = limitPerLesson;
+            InExamPool = inExamPool;
+        }
+
+        public int ProduceItemId { get; }
+        public Plan Plan { get; }
+        public PersistentTrigger Trigger { get; }
+        public int ConditionGroupId { get; }
+        public int EffectGroupId { get; }
+        public int LimitPerLesson { get; }
+        public bool InExamPool { get; }
+    }
 }
```

### 3.8 `ProduceCatalog.cs`

```diff
# shared/Uta.Shared.Domain/Produce/ProduceCatalog.cs
@@ -23,4 +23,6 @@ namespace Uta.Shared.Domain.Produce
         private readonly int scoreBonusA;
         private readonly int[] scoreBonusB;
+        private readonly Dictionary<int, DrinkDefinition> drinks;
+        private readonly Dictionary<int, ProduceItemDefinition> produceItems;
 
         private ProduceCatalog(
@@ -37,5 +39,7 @@ namespace Uta.Shared.Domain.Produce
             int[] scoreBonusB,
             IReadOnlyList<EvaluationScoreBandRow> scoreBands,
-            IReadOnlyList<EvaluationRankRow> evaluationRanks)
+            IReadOnlyList<EvaluationRankRow> evaluationRanks,
+            Dictionary<int, DrinkDefinition> drinks,
+            Dictionary<int, ProduceItemDefinition> produceItems)
         {
             Cards = cards;
@@ -52,4 +56,8 @@ namespace Uta.Shared.Domain.Produce
             EvaluationScoreBands = scoreBands;
             EvaluationRanks = evaluationRanks;
+            this.drinks = drinks;
+            this.produceItems = produceItems;
+            DrinkIds = drinks.Keys.OrderBy(x => x).ToArray();
+            ProduceItemIds = produceItems.Keys.OrderBy(x => x).ToArray();
         }
 
@@ -68,4 +76,10 @@ namespace Uta.Shared.Domain.Produce
         public IReadOnlyList<EvaluationRankRow> EvaluationRanks { get; }
 
+        /// <summary>全ドリンクの ID。昇順</summary>
+        public IReadOnlyList<int> DrinkIds { get; }
+
+        /// <summary>全育成アイテムの ID。昇順</summary>
+        public IReadOnlyList<int> ProduceItemIds { get; }
+
         /// <summary>行から組み立てる。問題があれば InvalidOperationException（メッセージに問題を全部、改行区切りで入れる）。</summary>
         public static ProduceCatalog Create(ProduceMasterRows rows, ICardCatalog cards)
@@ -104,4 +118,14 @@ namespace Uta.Shared.Domain.Produce
         }
 
+        public DrinkDefinition GetDrink(int drinkId)
+        {
+            return drinks[drinkId];
+        }
+
+        public ProduceItemDefinition GetProduceItem(int produceItemId)
+        {
+            return produceItems[produceItemId];
+        }
+
         /// <summary>OfferRarityWeight の Weight</summary>
         public int GetOfferWeight(Rarity rarity)
@@ -187,8 +211,10 @@ namespace Uta.Shared.Domain.Produce
                 var bandRows = Index(rows.EvaluationScoreBands, r => r.Order, k => "EvaluationScoreBand " + k);
                 var rankRows = Index(rows.EvaluationRanks, r => r.Rank, k => "EvaluationRank " + k);
+                var drinkRows = Index(rows.Drinks, r => r.DrinkId, k => "Drink " + k);
+                var itemRows = Index(rows.ProduceItems, r => r.ProduceItemId, k => "ProduceItem " + k);
 
                 var patterns = BuildExamPatterns(patternRows);
                 var scenarios = BuildScenarios(scenarioRows, weekRows, slotRows, optionRows);
-                var idols = BuildIdols(idolRows, recommendRows, patternRows);
+                var idols = BuildIdols(idolRows, recommendRows, patternRows, itemRows);
                 var supports = BuildSupportCards(supportRows, abilityRows, capRows);
                 var maxLevels = BuildMaxLevels(capRows);
@@ -199,4 +225,7 @@ namespace Uta.Shared.Domain.Produce
                 var bands = BuildBands(bandRows);
                 var ranks = BuildRanks(rankRows);
+                var groups = new EffectGroupBuilder(rows.Effects, rows.Conditions, Problem);
+                var drinks = BuildDrinks(drinkRows, groups);
+                var produceItems = BuildProduceItems(itemRows, groups);
 
                 if (problems.Count > 0)
@@ -218,5 +247,7 @@ namespace Uta.Shared.Domain.Produce
                     new[] { scoreBonus.BFirst, scoreBonus.BSecond, scoreBonus.BThird },
                     bands,
-                    ranks);
+                    ranks,
+                    drinks,
+                    produceItems);
             }
 
@@ -380,4 +411,9 @@ namespace Uta.Shared.Domain.Produce
                     }
 
+                    if (scenario.ClearDrinkRatePerTenThousand < 0 || scenario.ClearDrinkRatePerTenThousand > 10000)
+                    {
+                        Problem(name + ": ClearDrinkRatePerTenThousand が 0〜10000 の外");
+                    }
+
                     var weeks = new List<WeekDefinition>();
                     for (var w = 1; w <= scenario.WeekCount; w++)
@@ -401,5 +437,5 @@ namespace Uta.Shared.Domain.Produce
                     result.Add(
                         scenario.ScenarioId,
-                        new ScenarioDefinition(scenario.ScenarioId, scenario.Name, scenario.Difficulty, scenario.WeekCount, scenario.ParamCap, scenario.RetryCount, scenario.RestStartWeek, weeks));
+                        new ScenarioDefinition(scenario.ScenarioId, scenario.Name, scenario.Difficulty, scenario.WeekCount, scenario.ParamCap, scenario.RetryCount, scenario.RestStartWeek, scenario.ClearDrinkRatePerTenThousand, weeks));
                 }
 
@@ -486,5 +522,6 @@ namespace Uta.Shared.Domain.Produce
                 Dictionary<int, IdolRow> idolRows,
                 Dictionary<long, IdolRecommendDeckRow> recommendRows,
-                Dictionary<int, ExamPatternRow> patternRows)
+                Dictionary<int, ExamPatternRow> patternRows,
+                Dictionary<int, ProduceItemRow> itemRows)
             {
                 var result = new Dictionary<int, IdolDefinition>();
@@ -533,4 +570,9 @@ namespace Uta.Shared.Domain.Produce
                     }
 
+                    if (!itemRows.ContainsKey(idol.UniqueItemId))
+                    {
+                        Problem(name + ": UniqueItemId " + idol.UniqueItemId + " が育成アイテムにない");
+                    }
+
                     var recommend = new List<int>();
                     for (var o = 1; o <= 3; o++)
@@ -564,4 +606,5 @@ namespace Uta.Shared.Domain.Produce
                             idol.ThirdParam,
                             idol.UniqueCardId,
+                            idol.UniqueItemId,
                             recommend,
                             new[] { idol.InitialSinging, idol.InitialRhythm, idol.InitialExpression },
@@ -572,4 +615,89 @@ namespace Uta.Shared.Domain.Produce
             }
 
+            private Dictionary<int, DrinkDefinition> BuildDrinks(Dictionary<int, DrinkRow> drinkRows, EffectGroupBuilder groups)
+            {
+                var result = new Dictionary<int, DrinkDefinition>();
+                foreach (var row in drinkRows.Values)
+                {
+                    var name = "Drink " + row.DrinkId;
+                    if (row.Plan == Plan.Nothing)
+                    {
+                        Problem(name + ": Plan が Nothing");
+                    }
+
+                    var effects = groups.BuildEffects(row.EffectGroupId);
+                    if (effects == null)
+                    {
+                        Problem(name + ": 効果を組み立てられない");
+                        continue;
+                    }
+
+                    AddProblems(CardDefinitionValidator.ValidateEffects(effects, name + ": "));
+                    result.Add(row.DrinkId, new DrinkDefinition(row.DrinkId, row.Plan, effects));
+                }
+
+                return result;
+            }
+
+            private Dictionary<int, ProduceItemDefinition> BuildProduceItems(Dictionary<int, ProduceItemRow> itemRows, EffectGroupBuilder groups)
+            {
+                var result = new Dictionary<int, ProduceItemDefinition>();
+                foreach (var row in itemRows.Values)
+                {
+                    var name = "ProduceItem " + row.ProduceItemId;
+                    if (row.Plan == Plan.Nothing)
+                    {
+                        Problem(name + ": Plan が Nothing");
+                    }
+
+                    if (!CardDefinitionValidator.IsPersistentTrigger(row.Trigger))
+                    {
+                        Problem(name + ": トリガーが不正");
+                    }
+
+                    if (row.LimitPerLesson < 0)
+                    {
+                        Problem(name + ": LimitPerLesson が負");
+                    }
+
+                    var conditions = row.ConditionGroupId == 0 ? new ConditionDef[0] : groups.BuildConditions(row.ConditionGroupId);
+                    var effects = groups.BuildEffects(row.EffectGroupId);
+                    if (conditions == null || effects == null)
+                    {
+                        Problem(name + ": 発動条件か効果を組み立てられない");
+                        continue;
+                    }
+
+                    AddProblems(CardDefinitionValidator.ValidateConditions(conditions, name + ": "));
+                    AddProblems(CardDefinitionValidator.ValidateEffects(effects, name + ": "));
+                    foreach (var effect in effects)
+                    {
+                        if (effect.Op == EffectOp.AddPersistent || effect.Op == EffectOp.ScheduleEffect)
+                        {
+                            Problem(name + ": 育成アイテムの効果に " + effect.Op + " は置けない");
+                        }
+
+                        if (row.Trigger == PersistentTrigger.LessonStart && CardDefinitionValidator.IsZoneOp(effect.Op))
+                        {
+                            Problem(name + ": レッスン開始時の効果が " + effect.Op + " でゾーンを操作している");
+                        }
+                    }
+
+                    result.Add(
+                        row.ProduceItemId,
+                        new ProduceItemDefinition(row.ProduceItemId, row.Plan, row.Trigger, conditions, effects, row.LimitPerLesson, row.InExamPool));
+                }
+
+                return result;
+            }
+
+            private void AddProblems(IReadOnlyList<string> messages)
+            {
+                foreach (var message in messages)
+                {
+                    Problem(message);
+                }
+            }
+
             // V6
             private Dictionary<int, SupportCardDefinition> BuildSupportCards(
```

### 3.9 サーバーの読み込み

```diff
# server/Uta.Server/Infrastructure/MasterData/CardCatalogFactory.cs
@@ -28,5 +28,11 @@ public static class CardCatalogFactory
             .Select(x => new CardCostRow(x.CardId, (CardFaceKind)(int)x.Face, x.Order, (CostKind)(int)x.Kind, x.Value))
             .ToList();
-        var effects = db.EffectTable.All
+        return CardCatalog.Create(cards, faces, costs, CreateEffectRows(db), CreateConditionRows(db));
+    }
+
+    /// <summary>カードと、プロデュースのドリンク・育成アイテムで同じ行を使う。</summary>
+    internal static IReadOnlyList<EffectRow> CreateEffectRows(Uta.MasterData.MemoryDatabase db)
+    {
+        return db.EffectTable.All
             .Select(x => new EffectRow(
                 x.EffectGroupId,
@@ -43,5 +49,9 @@ public static class CardCatalogFactory
                 x.RefCardId))
             .ToList();
-        var conditions = db.ConditionTable.All
+    }
+
+    internal static IReadOnlyList<ConditionRow> CreateConditionRows(Uta.MasterData.MemoryDatabase db)
+    {
+        return db.ConditionTable.All
             .Select(x => new ConditionRow(
                 x.ConditionGroupId,
@@ -51,5 +61,4 @@ public static class CardCatalogFactory
                 x.Value))
             .ToList();
-        return CardCatalog.Create(cards, faces, costs, effects, conditions);
     }
 }
# server/Uta.Server/Infrastructure/MasterData/ProduceCatalogFactory.cs
@@ -15,5 +15,6 @@ public static class ProduceCatalogFactory
         {
             Scenarios = db.ScenarioTable.All
-                .Select(x => new ScenarioRow(x.ScenarioId, x.Name, (Difficulty)(int)x.Difficulty, x.WeekCount, x.ParamCap, x.RetryCount, x.RestStartWeek))
+                .Select(x => new ScenarioRow(x.ScenarioId, x.Name, (Difficulty)(int)x.Difficulty, x.WeekCount, x.ParamCap, x.RetryCount, x.RestStartWeek,
+                    x.ClearDrinkRatePerTenThousand))
                 .ToList(),
             ScenarioWeeks = db.ScenarioWeekTable.All
@@ -54,5 +55,5 @@ public static class ProduceCatalogFactory
                     x.InitialSinging, x.InitialRhythm, x.InitialExpression, x.BonusSingingPerThousand, x.BonusRhythmPerThousand,
                     x.BonusExpressionPerThousand, x.ExamPatternId, (ParamKind)(int)x.FirstParam, (ParamKind)(int)x.SecondParam,
-                    (ParamKind)(int)x.ThirdParam, x.UniqueCardId))
+                    (ParamKind)(int)x.ThirdParam, x.UniqueCardId, x.UniqueItemId))
                 .ToList(),
             IdolRecommendDecks = db.IdolRecommendDeckTable.All
@@ -72,4 +73,14 @@ public static class ProduceCatalogFactory
                 .Select(x => new CommonDeckCardRow(x.Order, x.CardId))
                 .ToList(),
+            Effects = CardCatalogFactory.CreateEffectRows(db),
+            Conditions = CardCatalogFactory.CreateConditionRows(db),
+            Drinks = db.DrinkTable.All
+                .Select(x => new DrinkRow(x.DrinkId, (Plan)(int)x.Plan, x.EffectGroupId))
+                .ToList(),
+            ProduceItems = db.ProduceItemTable.All
+                .Select(x => new ProduceItemRow(
+                    x.ProduceItemId, (Plan)(int)x.Plan, (PersistentTrigger)(int)x.Trigger, x.ConditionGroupId, x.EffectGroupId,
+                    x.LimitPerLesson, x.InExamPool))
+                .ToList(),
         };
         return ProduceCatalog.Create(rows, cards);
```

### 3.10 テスト

```diff
# server/Uta.Server.Tests/MasterData/ProduceCatalogFactoryTests.cs
@@ -1,3 +1,4 @@
 using Uta.Server.Infrastructure;
+using Uta.Shared.Domain.Lesson;
 using Uta.Shared.Domain.Produce;
 using Uta.Shared.Domain.Tests.Produce;
@@ -18,4 +19,11 @@ public class ProduceCatalogFactoryTests
         Assert.Equal(6, Catalog.GetScenario(4).RestStartWeek);
         Assert.NotNull(Catalog.GetIdol(1));
+        Assert.Equal(12, Catalog.DrinkIds.Count);
+        Assert.Equal(10, Catalog.ProduceItemIds.Count);
+        Assert.Equal(301, Catalog.GetIdol(1).UniqueItemId);
+        Assert.Equal(5000, Catalog.GetScenario(1).ClearDrinkRatePerTenThousand);
+        Assert.Equal(PersistentTrigger.TurnStart, Catalog.GetProduceItem(2).Trigger);
+        Assert.Equal(2, Catalog.GetProduceItem(2).LimitPerLesson);
+        Assert.True(Catalog.GetProduceItem(2).InExamPool);
     }
 
# shared/Uta.Shared.Domain.Tests/Produce/ProduceAdvancedScenarioTests.cs
@@ -31,5 +31,5 @@ namespace Uta.Shared.Domain.Tests.Produce
             rows.Scenarios = rows.Scenarios
                 .Select(s => s.ScenarioId == ScenarioId
-                    ? new ScenarioRow(s.ScenarioId, s.Name, s.Difficulty, s.WeekCount, s.ParamCap, s.RetryCount, restStartWeek)
+                    ? new ScenarioRow(s.ScenarioId, s.Name, s.Difficulty, s.WeekCount, s.ParamCap, s.RetryCount, restStartWeek, s.ClearDrinkRatePerTenThousand)
                     : s)
                 .ToArray();
# shared/Uta.Shared.Domain.Tests/Produce/ProduceCatalogTests.cs
@@ -134,5 +134,5 @@ namespace Uta.Shared.Domain.Tests.Produce
             var rows = TestProduceMaster.LoadRows();
             rows.Scenarios = rows.Scenarios
-                .Select(s => s.ScenarioId == 1 ? new ScenarioRow(s.ScenarioId, s.Name, s.Difficulty, s.WeekCount, s.ParamCap, s.RetryCount, 0) : s)
+                .Select(s => s.ScenarioId == 1 ? new ScenarioRow(s.ScenarioId, s.Name, s.Difficulty, s.WeekCount, s.ParamCap, s.RetryCount, 0, s.ClearDrinkRatePerTenThousand) : s)
                 .ToArray();
 
@@ -140,4 +140,117 @@ namespace Uta.Shared.Domain.Tests.Produce
         }
 
+        [Fact]
+        public void Create_RealMaster_DrinksAndItems()
+        {
+            Assert.Equal(new[] { 1, 2, 3, 4, 101, 102, 103, 104, 201, 202, 203, 204 }, Catalog.DrinkIds.ToArray());
+            Assert.Equal(new[] { 1, 2, 101, 102, 201, 202, 301, 302, 303, 304 }, Catalog.ProduceItemIds.ToArray());
+
+            var cafeMocha = Catalog.GetDrink(104);
+            Assert.Equal(Plan.Sense, cafeMocha.Plan);
+            var persistent = Assert.Single(cafeMocha.Effects);
+            Assert.Equal(EffectOp.AddPersistent, persistent.Op);
+            Assert.Equal(PersistentTrigger.TurnEnd, persistent.Trigger);
+            Assert.Equal(StatusKind.Focus, Assert.Single(persistent.Children).Status);
+
+            var bottle = Catalog.GetProduceItem(2);
+            Assert.Equal(Plan.Free, bottle.Plan);
+            Assert.Equal(PersistentTrigger.TurnStart, bottle.Trigger);
+            Assert.Equal(2, bottle.LimitPerLesson);
+            Assert.True(bottle.InExamPool);
+            var condition = Assert.Single(bottle.Conditions);
+            Assert.Equal(ConditionSubject.HpPercent, condition.Subject);
+            Assert.Equal(Comparator.LessOrEqual, condition.Comparator);
+            Assert.Equal(50, condition.Value);
+
+            Assert.Empty(Catalog.GetProduceItem(1).Conditions);
+            Assert.Equal(new[] { 301, 302, 303, 304 }, new[] { 1, 2, 3, 4 }.Select(x => Catalog.GetIdol(x).UniqueItemId).ToArray());
+            Assert.All(new[] { 1, 2, 3, 4 }, x => Assert.Equal(5000, Catalog.GetScenario(x).ClearDrinkRatePerTenThousand));
+        }
+
+        [Theory]
+        [InlineData(-1)]
+        [InlineData(10001)]
+        public void Create_ClearDrinkRateOutOfRange_Throws(int rate)
+        {
+            var rows = TestProduceMaster.LoadRows();
+            rows.Scenarios = rows.Scenarios
+                .Select(s => s.ScenarioId == 1 ? new ScenarioRow(s.ScenarioId, s.Name, s.Difficulty, s.WeekCount, s.ParamCap, s.RetryCount, s.RestStartWeek, rate) : s)
+                .ToArray();
+
+            AssertThrowsContaining(rows, "Scenario 1", "ClearDrinkRatePerTenThousand");
+        }
+
+        [Fact]
+        public void Create_UnknownUniqueItem_Throws()
+        {
+            var rows = TestProduceMaster.LoadRows();
+            rows.ProduceItems = rows.ProduceItems.Where(x => x.ProduceItemId != 301).ToList();
+
+            AssertThrowsContaining(rows, "Idol 1", "UniqueItemId");
+        }
+
+        [Theory]
+        [InlineData(EffectOp.ScheduleEffect, "未対応の効果")]
+        [InlineData(EffectOp.CreateCard, "未対応の効果")]
+        public void Create_DrinkWithUnsupportedOp_Throws(EffectOp op, string word)
+        {
+            var rows = TestProduceMaster.LoadRows();
+            AddEffect(rows, 900001, op, PersistentTrigger.Nothing, 0);
+            rows.Drinks = rows.Drinks.Concat(new[] { new DrinkRow(900, Plan.Free, 900001) }).ToList();
+
+            AssertThrowsContaining(rows, "Drink 900", word);
+        }
+
+        [Fact]
+        public void Create_DrinkWithMissingEffectGroup_Throws()
+        {
+            var rows = TestProduceMaster.LoadRows();
+            rows.Drinks = rows.Drinks.Concat(new[] { new DrinkRow(900, Plan.Free, 900001) }).ToList();
+
+            AssertThrowsContaining(rows, "Drink 900", "効果グループ 900001 がない");
+        }
+
+        [Fact]
+        public void Create_ItemWithPersistent_Throws()
+        {
+            var rows = TestProduceMaster.LoadRows();
+            AddEffect(rows, 900001, EffectOp.AddPersistent, PersistentTrigger.TurnEnd, 500021);
+            AddItem(rows, PersistentTrigger.TurnEnd, 0);
+
+            AssertThrowsContaining(rows, "ProduceItem 900", "AddPersistent は置けない");
+        }
+
+        [Fact]
+        public void Create_LessonStartItemDrawsCards_Throws()
+        {
+            var rows = TestProduceMaster.LoadRows();
+            AddEffect(rows, 900001, EffectOp.DrawCards, PersistentTrigger.Nothing, 0);
+            AddItem(rows, PersistentTrigger.LessonStart, 0);
+
+            AssertThrowsContaining(rows, "ProduceItem 900", "ゾーンを操作");
+        }
+
+        [Theory]
+        [InlineData(PersistentTrigger.Nothing)]
+        [InlineData(PersistentTrigger.EveryNTurns)]
+        public void Create_ItemWithInvalidTrigger_Throws(PersistentTrigger trigger)
+        {
+            var rows = TestProduceMaster.LoadRows();
+            AddEffect(rows, 900001, EffectOp.AddShield, PersistentTrigger.Nothing, 0);
+            AddItem(rows, trigger, 0);
+
+            AssertThrowsContaining(rows, "ProduceItem 900", "トリガーが不正");
+        }
+
+        [Fact]
+        public void Create_ItemWithMissingConditionGroup_Throws()
+        {
+            var rows = TestProduceMaster.LoadRows();
+            AddEffect(rows, 900001, EffectOp.AddShield, PersistentTrigger.Nothing, 0);
+            AddItem(rows, PersistentTrigger.TurnEnd, 900001);
+
+            AssertThrowsContaining(rows, "ProduceItem 900", "条件グループ 900001 がない");
+        }
+
         [Fact]
         public void Create_OutingSlot_Throws()
@@ -233,4 +346,19 @@ namespace Uta.Shared.Domain.Tests.Produce
         }
 
+        private static void AddEffect(ProduceMasterRows rows, int groupId, EffectOp op, PersistentTrigger trigger, int refEffectGroupId)
+        {
+            rows.Effects = rows.Effects
+                .Concat(new[] { new EffectRow(groupId, 1, op, StatusKind.Nothing, trigger, 1, 0, 0, 0, 0, refEffectGroupId, 0) })
+                .ToList();
+        }
+
+        // 効果のグループは 900001
+        private static void AddItem(ProduceMasterRows rows, PersistentTrigger trigger, int conditionGroupId)
+        {
+            rows.ProduceItems = rows.ProduceItems
+                .Concat(new[] { new ProduceItemRow(900, Plan.Free, trigger, conditionGroupId, 900001, 0, true) })
+                .ToList();
+        }
+
         private static IdolRow WithIdol(IdolRow x, ParamKind? secondParam = null, int? uniqueCardId = null)
         {
@@ -239,5 +367,5 @@ namespace Uta.Shared.Domain.Tests.Produce
                 x.InitialSinging, x.InitialRhythm, x.InitialExpression,
                 x.BonusSingingPerThousand, x.BonusRhythmPerThousand, x.BonusExpressionPerThousand,
-                x.ExamPatternId, x.FirstParam, secondParam ?? x.SecondParam, x.ThirdParam, uniqueCardId ?? x.UniqueCardId);
+                x.ExamPatternId, x.FirstParam, secondParam ?? x.SecondParam, x.ThirdParam, uniqueCardId ?? x.UniqueCardId, x.UniqueItemId);
         }
     }
# shared/Uta.Shared.Domain.Tests/Produce/ProduceEngineExamTests.cs
@@ -29,5 +29,5 @@ namespace Uta.Shared.Domain.Tests.Produce
             rows.Scenarios = rows.Scenarios
                 .Select(s => s.ScenarioId == 1
-                    ? new ScenarioRow(s.ScenarioId, s.Name, s.Difficulty, s.WeekCount, paramCap > 0 ? paramCap : s.ParamCap, retryCount >= 0 ? retryCount : s.RetryCount, s.RestStartWeek)
+                    ? new ScenarioRow(s.ScenarioId, s.Name, s.Difficulty, s.WeekCount, paramCap > 0 ? paramCap : s.ParamCap, retryCount >= 0 ? retryCount : s.RetryCount, s.RestStartWeek, s.ClearDrinkRatePerTenThousand)
                     : s)
                 .ToArray();
# shared/Uta.Shared.Domain.Tests/Produce/ProduceEngineStartTests.cs
@@ -131,5 +131,5 @@ namespace Uta.Shared.Domain.Tests.Produce
             var rows = TestProduceMaster.LoadRows();
             rows.Scenarios = rows.Scenarios
-                .Select(s => s.ScenarioId == 1 ? new ScenarioRow(s.ScenarioId, s.Name, s.Difficulty, s.WeekCount, 35, s.RetryCount, s.RestStartWeek) : s)
+                .Select(s => s.ScenarioId == 1 ? new ScenarioRow(s.ScenarioId, s.Name, s.Difficulty, s.WeekCount, 35, s.RetryCount, s.RestStartWeek, s.ClearDrinkRatePerTenThousand) : s)
                 .ToArray();
             var catalog = TestProduceMaster.Create(rows);
# shared/Uta.Shared.Domain.Tests/Produce/TestProduceMaster.cs
@@ -22,5 +22,5 @@ namespace Uta.Shared.Domain.Tests.Produce
             {
                 Scenarios = Read(dir, "scenario", c => new ScenarioRow(
-                    Int(c, 0), c[1], Enum<Difficulty>(c, 2), Int(c, 3), Int(c, 4), Int(c, 5), Int(c, 6))),
+                    Int(c, 0), c[1], Enum<Difficulty>(c, 2), Int(c, 3), Int(c, 4), Int(c, 5), Int(c, 6), Int(c, 7))),
                 ScenarioWeeks = Read(dir, "scenarioWeek", c => new ScenarioWeekRow(
                     Int(c, 0), Int(c, 1), Enum<WeekKind>(c, 2), Int(c, 3), Int(c, 4), Int(c, 5), Int(c, 6), Int(c, 7), Int(c, 8))),
@@ -45,5 +45,5 @@ namespace Uta.Shared.Domain.Tests.Produce
                     Int(c, 0), c[1], Enum<Rarity>(c, 2), Enum<Plan>(c, 3), Enum<RecommendKind>(c, 4), Int(c, 5),
                     Int(c, 6), Int(c, 7), Int(c, 8), Int(c, 9), Int(c, 10), Int(c, 11), Int(c, 12),
-                    Enum<ParamKind>(c, 13), Enum<ParamKind>(c, 14), Enum<ParamKind>(c, 15), Int(c, 16))),
+                    Enum<ParamKind>(c, 13), Enum<ParamKind>(c, 14), Enum<ParamKind>(c, 15), Int(c, 16), Int(c, 17))),
                 IdolRecommendDecks = Read(dir, "idolRecommendDeck", c => new IdolRecommendDeckRow(
                     Enum<RecommendKind>(c, 0), Int(c, 1), Int(c, 2))),
@@ -56,4 +56,13 @@ namespace Uta.Shared.Domain.Tests.Produce
                 CommonDeckCards = Read(dir, "commonDeckCard", c => new CommonDeckCardRow(
                     Int(c, 0), Int(c, 1))),
+                Effects = Read(dir, "effect", c => new EffectRow(
+                    Int(c, 0), Int(c, 1), Enum<EffectOp>(c, 2), Enum<StatusKind>(c, 3), Enum<PersistentTrigger>(c, 4),
+                    Int(c, 5), Int(c, 6), Int(c, 7), Int(c, 8), Int(c, 9), Int(c, 10), Int(c, 11))),
+                Conditions = Read(dir, "condition", c => new ConditionRow(
+                    Int(c, 0), Int(c, 1), Enum<ConditionSubject>(c, 2), Enum<Comparator>(c, 3), Int(c, 4))),
+                Drinks = Read(dir, "drink", c => new DrinkRow(
+                    Int(c, 0), Enum<Plan>(c, 2), Int(c, 3))),
+                ProduceItems = Read(dir, "produceItem", c => new ProduceItemRow(
+                    Int(c, 0), Enum<Plan>(c, 2), Enum<PersistentTrigger>(c, 3), Int(c, 4), Int(c, 5), Int(c, 6), Bool(c, 7))),
             };
         }
```

### 3.11 wiki

どのページも、frontmatter の `updated` を実装した日にする。

| ページ | 直すこと |
|---|---|
| `architecture/master/produce-tables.md` | 1章の表の `Scenario` の行の「[2026-12-19 に決定。実装はまだ]」を「[2026-12-24 の計画で足した]」にする。`Drink`・`ProduceItem` の行の見出しから「 [2026-12-19 に決定。実装はまだ]」を消す。「ドリンク・育成アイテムの表」の「実装はまだ。」を消す |
| `architecture/master/idol-support-tables.md` | `Idol` の行の `UniqueItemId` の「2026-12-19 に決定。実装はまだ」を「2026-12-19 に決定」にする |
| `architecture/master/README.md` | 一覧の `produce-tables.md` の行を「プロデュースのマスタ（14 テーブル）」にする。「### 2. プロデュース（12 テーブル）」を「（14 テーブル）」にし、表の末尾に `Drink`（`DrinkId`、Common、「ドリンク」）と `ProduceItem`（`ProduceItemId`、Common、「育成アイテム」）の行を足す。「決定済みで、まだ実装していないテーブル」の項目を消す。5章の「合計 31 テーブル」を「合計 33 テーブル」にし、表示名・説明文の列の並びの `CardFace.Description` の後に「・`Drink.Name`・`Drink.Description`・`ProduceItem.Name`・`ProduceItem.Description`」を足す |
| `architecture/lesson-domain-types.md` | 3章の表に `LessonItem`（レッスンに持ち込んだ育成アイテム。ID・トリガー・発動条件・効果・残り回数）の行を足す。5章の表の `LessonEngine` に `UseDrink`（ドリンクの効果を処理する。P2 と P6 だけ）を足し、`Start` の説明に「L1 の効果でパーフェクトに届いたら、L2 へ進まずに終わる。このとき `Turn` と `LessonResult.LastTurn` は 0」を足す。`LessonCommand` の「ドリンクを使う」の後に「（`Apply` は `NotSupported` を返す。入口は `LessonEngine.UseDrink`）」を足す。5章の表に `EffectGroupBuilder`（効果・条件のグループを定義に組み立てる。`CardCatalog` と `ProduceCatalog` で共用）の行を足す |
| `architecture/lesson-phases.md` | 冒頭の「フェーズ 5 は未着手で、作り方は 6章に書いた(2026-12-19)」を「フェーズ 5 は一部を実装済みで、範囲と作り方は 6章」にする。6章の冒頭の「実装はまだ。」を「6.1 と、6.2 の「保存」以外は実装済み（この計画へのリンクを付ける）。ほかの実装はまだ。」にする。6.1・6.2 の本文は残し、ほかのページへ移すのは 3 本の計画が全部終わってからにする |

## 4. タスク

### タスク 1: レッスンのエンジンに育成アイテムとドリンクを足す

参照: 3.1・3.2。

1. 3.1 の差分を 5 ファイルに当てる
2. 3.2 のファイルを作る

境界の扱い: 残り回数 0 は発動しない。発動条件を満たさないときは回数を減らさない。レッスンが終わったら、後ろの育成アイテムと持続効果は発動しない。

### タスク 2: マスタに足す

参照: 3.3・3.4・3.5。

1. 3.3 のとおり定義を作る・直す
2. 3.4 のとおり CSV を作る・直す
3. `powershell -NoProfile -ExecutionPolicy Bypass -File masterdata/gen.ps1 code-gen` を回す
4. `... gen.ps1 check` がエラーなしで終わることを確かめる
5. `... gen.ps1 master-gen` を回す。変わる生成物は次だけ。ほかが変わったら止まって報告する
   - `server/Uta.Server/Infrastructure/MasterData/Generated/` と `client/uta/Assets/Scripts/MasterData/Generated/` の、`MasterDataSchema.cs`・`Idol/Idol.cs`・`Produce/Scenario.cs`・`Produce/Drink.cs`・`Produce/ProduceItem.cs`
   - `server/Uta.Server/Infrastructure/MasterData/` と `client/uta/Assets/StreamingAssets/MasterData/` の、`masterdata.bytes`・`masterdata.manifest.json`
6. 3.5 の差分を当てる

境界の扱い: 空の列は 0・`Nothing` になる。検証は 3.3 のコードのとおり。

### タスク 3: `ProduceCatalog` でドリンクと育成アイテムを読む

参照: 3.6・3.7・3.8・3.9・3.10。行の型を変えると呼び出し元が全部ビルドで落ちるので、1 タスクにまとめる。

1. 3.6 のファイルを作り、3.7 の差分を当てる
2. 3.8・3.9 の差分を当てる
3. 3.10 の差分を当てる

境界の扱い: 問題は 1 つ目で止めずに全部集め、`InvalidOperationException` のメッセージに並べる（今の `ProduceCatalog.Create` と同じ）。

テストが落ちたら、期待値を変えずに止まって報告する。

### タスク 4: Unity の確認と wiki

参照: 3.11。進行役が行う。

1. `unity recompile --format json` を回す（[running-unity](../../.claude/skills/running-unity/SKILL.md)）。Unity が 2章の `.meta` 3 つを作る。作られた `.meta` をコミットに入れる
2. EditMode のテストを全件回す
3. 3.11 のとおり wiki を直す

## 5. 動作検証

### 5.1 タスクごとの確かめ方

どのタスクも `dotnet build Uta.slnx -warnaserror` が警告 0・エラー 0 で終わること。

| タスク | コマンド | 期待する結果 |
|---|---|---|
| 1 | `dotnet test --project shared/Uta.Shared.Domain.Tests` | 失敗 0（555 件。`LessonItemTests` の 19 件を含む） |
| 2 | `powershell -NoProfile -ExecutionPolicy Bypass -File masterdata/gen.ps1 check` | 終了コード 0。「検証のみ(--check): エラーはありません。」と出る |
| 2 | `dotnet test --project server/Uta.Server.Tests --filter-namespace Uta.Server.Tests.MasterData` | 失敗 0（135 件） |
| 2 | `dotnet test --project shared/Uta.Shared.Domain.Tests` | 失敗 0（555 件） |
| 3 | `dotnet test --project shared/Uta.Shared.Domain.Tests` | 失敗 0（567 件） |
| 3 | `dotnet test --project server/Uta.Server.Tests --filter-namespace Uta.Server.Tests.MasterData` | 失敗 0（135 件） |
| 3 | `dotnet test --project server/Uta.Server.Tests`（Docker が要る。無ければ CI の `build-test` で確かめる） | 失敗 0 |
| 4 | `unity recompile --format json` | エラー 0 |
| 4 | EditMode のテスト（[running-unity](../../.claude/skills/running-unity/SKILL.md) の形） | 失敗 0 |
| 4 | `python -I .claude/skills/linting-wiki/lint_wiki.py` | 終了コード 0 |

件数は、ほかの PR が先に入ると変わる。合否は、失敗 0 と、5.2 のテストが走っていることで決める。

### 5.2 足すテストケース

| テスト | 見ること | タスク |
|---|---|---|
| `LessonItemTests` の育成アイテム（12 件） | レッスン開始時に発動する。L1 でパーフェクトなら始まらずに終わる。回数制限と、条件を満たさないときに回数が減らないこと。育成アイテム（入手順）→ 持続効果の順。カードの種別ごとのトリガー。パーフェクトの後は発動しない | 1 |
| `LessonItemTests` の `UseDrink`（6 件） | 使用数・ターン・手札が変わらず、カード使用のトリガーが発動しない。効果内条件を先に判定する。持続効果が続く。パーフェクトで終わる。試験の早期終了はその場で判定しない。操作できない局面は拒否する | 1 |
| `LessonItemTests.Describe_ItemsOnlyWhenPresent` | 育成アイテムが無ければ、比較の行を出さない（IL2CPP の期待値を変えない） | 1 |
| `MasterDataTests`（変更）、`Effects_CountAndValueSumByOp` の `RecoverHp` | 行数と値の合計 | 2 |
| `MasterDataInvariantTests` の 2 件 | 育成アイテムに置けない効果が無い。固有育成アイテムが抽選に入らず、プランが育成アイドルと同じ | 2 |
| `ProduceCatalogTests` に足す 12 件 | 本物の CSV から 12 種・10 種が組み立つ。率の範囲外、無い ID、動かせない `Op`、置けない効果、不正なトリガー、無いグループを弾く | 3 |
| `ProduceCatalogFactoryTests.Create_FromMaster_Succeeds`（変更） | サーバーのバイナリから、足した列と行が読める | 3 |

PlayMode のテストは足さない。画面・遷移・通信のコードを変えないため。

### 5.3 受け入れ

全部のタスクが終わった後に、進行役が 0.1 を回す。ゲームの挙動は変わらないので、Editor で遊ぶ確かめはしない。

## 6. 未決事項

なし。

## 7. 実装メモ

| タスク | 状態 | コミット | 計画とのズレ・確認できていないこと |
|---|---|---|---|
| 1 | 完了 | `07cf077` | なし |
| 2 | 完了 | `b9932f5` | なし |
| 3 | 完了 | `cff3a93` | なし |
| 4 | 完了 | `5228507` | なし。EditMode は 629 件・失敗 0。`unity recompile` は Editor の起動時にコンパイルが済んでいたので `up_to_date`（エラー 0） |

- 未確認: PlayMode のテスト、IL2CPP のプレイヤー（画面・遷移・通信のコードは変えていない）
- コードレビュー（shared・server・client）: Critical 0・Important 0・Minor 7。文書の 2 件（lesson-phases.md 6章の冒頭の読み方、produce-tables.md の実装メモ）は直した。残りは 2 本目の計画で扱う:
  - `LessonSnapshot.From` は、育成アイテムを持つ状態を写すと、エラーなしで落とす。2 本目で写しに足すまで、プロデュースのエンジンから育成アイテムを渡さない
  - `LimitPerLesson` の 0（制限なし）は、`LessonItem` を作るときに `-1` へ変える。0 のまま渡すと発動しない
  - `ProduceCatalog` の検証のうち、`Plan` が `Nothing`・`LimitPerLesson` が負・発動条件の中身が不正、を弾くテストが無い
  - `DrawCards` を持つ育成アイテム・ドリンクで、同じシードなら同じ結果になることのテストが無い
  - `ProduceCatalogFactoryTests` は、ドリンクと育成アイテムの効果・発動条件の中身を見ていない
  - `EffectGroupBuilder` の名前が naming.md 7章（`Builder` は Editor 専用）と合わない。改名するか、naming.md に例外を足すかを決める
