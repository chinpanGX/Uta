---
title: 実装計画: ドリンク・育成アイテム 3/3 クライアントの画面
status: done
updated: 2026-12-25
spec: ../wiki/systems/produce.md, ../wiki/architecture/screen-design.md
---

# 実装計画: ドリンク・育成アイテム 3/3 クライアントの画面

ドリンクと育成アイテムを、クライアントの画面で使えるようにする。仕様は [produce.md](../wiki/systems/produce.md) 3.6・3.7、作り方は [lesson-phases.md](../wiki/architecture/lesson-phases.md) 6章。2 本目は [2026-12-24-drink-item-produce.md](2026-12-24-drink-item-produce.md)。

**この計画のコードは、`main` の a013c3d と同じ中身の上で一度試作した**（2026-12-25）。試作は全部戻してある。確かめた範囲は 5.4。

## この計画で決めたこと

「ユーザーの判断」と書いていないものは、推奨案で進める。

1. **3 本に分けた 3 本目。** `server/`・`shared/`・`masterdata/` は触らない
2. **計画と実装は 1 つの PR にする**（2026-12-24。ユーザーの判断）。base は `main`。計画が `main` に無いので、`gate` は不合格になる。`systems/`・`overview/` も直すので、`needs-human` も付く。自動マージは予約しない
3. **1 本で進める。** タスク 3 の後でセッションを区切る
4. **応答の新しい項目を Application の型に写す。** `ProduceStateResult` に `Drinks`・`PendingDrinkId`・`ProduceItems` を足す。`ProduceLesson` に `ProduceItemRemainingCounts` を足す。どれもコンストラクターの末尾に置く
5. **ドリンクの予測は出さない**（2026-12-24。ユーザーの判断）。使えるかは局面だけで決める。局面が `Lesson` か `Exam` で、1 つ以上持っていれば押せる。使えたかの確定はサーバー
6. **ドリンクの整理は新しいモーダル `DrinkOrganizeModal`。** `CardOfferModal` と同じ形にする。行は `SkillCardRow` を使い回す
7. **レッスンのドリンクは 1 つのボタンから選ぶ。** 山札のボタンと、新しい行 `ActionRow` で横に並べる（2026-12-24。ユーザーの判断）
    - `ChooseAsync` で 1 つ選び、次に「使う・捨てる・やめる」を選ぶ。`ChooseAsync` のボタンは 4 つまで。ドリンク 3 つと「やめる」で、ちょうど 4 つになる
8. **ドリンクの入手は、操作の前後の `Drinks` の数で見つける。** 応答に入手の記録が無いため。ドリンクを使ってレッスンが終わり、報酬で 1 つ得ると、数は変わらない。だから、使ったときは前の数から 1 を引いて比べる
    - 操作が `Succeeded` のときだけ比べる。取り直し（`Recovered`）と再開の直後は出さない
    - 再挑戦でドリンクが戻るのは入手ではない。この経路では比べない
9. **育成アイテムの発動は、残り回数の減りで見つける**（2026-12-24。ユーザーの判断）。「直前の結果」の行に名前を出す。次の発動は出ない: 回数制限なし（今は「メトロノーム」だけ）、レッスンの開始時と 1 ターン目の開始時、レッスン・試験を終えた操作
10. **育成アイテムの入手はダイアログで見せる。** 試験結果の「次へ」の後に出す
11. **持っている育成アイテムは、一覧のモーダルの先頭に出す。** 0 個なら区分を出さない。週の画面には、ドリンクも育成アイテムも出さない。画面で作る範囲を、レッスン・試験と整理に決めてあるため（[lesson-phases.md](../wiki/architecture/lesson-phases.md) 6章。2026-12-19。ユーザーの判断）。サーバーは、仕様どおり終了以外のどの局面でも捨てる操作を受ける
12. **プロデュース結果の画面では、残ったドリンクを並べない**（2026-12-24。ユーザーの判断）。`ProduceResultDtoFactory` は触らない
13. **新しい DtoFactory は 3 つ。** `DrinkDtoFactory`（ドリンク 1 つの表示と入手の文）、`ProduceItemDtoFactory`（育成アイテムの表示・入手・発動の文）、`DrinkOrganizeDtoFactory`（整理の画面）。前の 2 つは画面の名前を持たない。[naming.md](../wiki/architecture/naming.md) 6章の `LessonCardDtoFactory` の例外と同じ扱いにする
14. **文字が消える既存の不具合を、一緒に直す**（3.5）。`SkillCardRow` の名前とコスト、`CardOfferModal`・`DeckListModal` の見出しが、画面に出ていない。文字の枠が 1 行の高さより低く、`Ellipsis` の文字が全部消えるため。`SkillCardRow` を使う整理の画面でも、ドリンクの名前が見えない
15. **lesson-phases.md 6章の本文は、もう各ページへ移してある**（このブランチの、計画を直したコミット）。実装で残るのは、3.10 の直しだけ

## ユーザーの確認が要ること

なし。

## 0. ゲート（自動マージの判定）

### 0.1 受け入れ条件

```gate-accept
python3 -I .claude/skills/linting-wiki/lint_wiki.py
local: unity recompile --format json
local: Prefab の生成（BuildAll）
local: EditMode のテスト（全件）
local: PlayMode のテスト（全件）
```

### 0.2 変更してよい範囲

```gate-scope
client/uta/Assets/Scripts/Application/Produce/**
client/uta/Assets/Scripts/Infrastructure/Produce/**
client/uta/Assets/Scripts/Presentation/Produce/**
client/uta/Assets/Scripts/Bootstrap/BootstrapEntry.cs
client/uta/Assets/Scripts/Editor/Prefabs/Screens/Produce/**
client/uta/Assets/Prefabs/Parts/SkillCardRow.prefab
client/uta/Assets/Prefabs/Screens/Produce/**
client/uta/Assets/AddressableAssetsData/AssetGroups/Screens.asset
client/uta/Assets/Tests/EditMode/**
client/uta/Assets/Tests/PlayMode/**
```

### 0.3 止まる条件

```gate-stop
- 仕様・ADR と食い違った、仕様に書いていない挙動を決める必要が出た
- テストを消す・緩める・スキップする、許容値を緩めたくなった
- 3.9 の「期待値の書き換え」の表に無い期待値を書き換える必要が出た
- 変更してよい範囲（0.2。この計画のファイルと 0.4 のページは含む）の外を変える必要が出た（server・shared・masterdata は範囲の外）
- 受け入れ条件（0.1）が、直しても通らない
```

### 0.4 wiki・ADR の更新対象

```gate-wiki
uta_docs/wiki/architecture/screen-design.md
uta_docs/wiki/architecture/api-design.md
uta_docs/wiki/architecture/naming.md
uta_docs/wiki/architecture/README.md
uta_docs/wiki/architecture/lesson-phases.md
uta_docs/wiki/architecture/lesson-domain-types.md
uta_docs/wiki/architecture/produce-domain.md
uta_docs/wiki/architecture/server/produce-server.md
uta_docs/wiki/architecture/master/masterdata-pipeline.md
uta_docs/wiki/architecture/master/produce-tables.md
uta_docs/wiki/overview/game-spec.md
uta_docs/wiki/overview/screen-wireframes.md
uta_docs/wiki/systems/produce.md
uta_docs/wiki/systems/lesson-card.md
```

## 1. 目的と前提

- 前提: 1/3（#105）と 2/3（#106）は `main` に入っている。ブランチは `claude/drink-item-client`
- 使うもの: `ProduceStateResponse.DrinkMasterIds`（添字 = 枠番号）・`PendingDrinkMasterId`（無ければ 0）・`ProduceItemMasterIds`（入手順）、`LessonDto.ProduceItemRemainingCounts`（同じ順。制限なしは -1）、`IProduceService.DiscardDrinkAsync(DiscardDrinkRequest)`、`ProducePhase.DrinkOrganize`、`ProduceRules.DrinkLimit`（3）
- 枠番号の範囲: 局面 `DrinkOrganize` では 0〜3（3 は 4 つ目）。ほかの局面では 0〜（持っている数 − 1）
- `IProduceUseCase.UseDrinkAsync` は既にある。足すのは `DiscardDrinkAsync`
- Unity 7 の Editor が `client/uta` を開いている環境が要る。無ければ、確かめを「未検証」と書いて止まる
- 新しい `.cs` は BOM 付き UTF-8・LF にする。`.meta` は Editor に作らせ、同じコミットに入れる
- LINQ を使うファイルには `using System.Linq;` と `using ZLinq;` を書く

## 2. 触るファイル

`A/` は `client/uta/Assets/`、`P/` は `client/uta/Assets/Scripts/Presentation/Produce/`、`T/` は `client/uta/Assets/Tests/EditMode/` を指す。

| タスク | 操作 | パス | 中身 |
|---|---|---|---|
| 1 | 変更 | `A/Scripts/Application/Produce/ProduceStateResult.cs`・`ProduceLesson.cs` | 3.1 |
| 1 | 変更 | `A/Scripts/Application/Produce/IProduceUseCase.cs` | 3.2 |
| 1 | 変更 | `A/Scripts/Infrastructure/Produce/ProduceMapper.cs`・`ProduceUseCase.cs` | 3.1・3.2 |
| 1 | 変更 | `T/Support/LessonTestData.cs`、`T/Fakes/TestProduce.cs`・`FakeProduceUseCase.cs`、`T/ProduceStateResultTests.cs`・`ProduceMapperTests.cs`・`ProduceUseCaseTests.cs` | 3.9・5.2 |
| 2 | 作成 | `P/DrinkDtoFactory.cs`・`ProduceItemDtoFactory.cs` | 3.3 |
| 2 | 変更 | `P/SupplyPresenter.cs`・`ExamResultPresenter.cs`・`DeckListDtoFactory.cs`、`BootstrapEntry.cs` | 3.4・3.8 |
| 2 | 作成・変更 | `T/DrinkDtoFactoryTests.cs`・`ProduceItemDtoFactoryTests.cs`（作成）、`LessonTestData.cs`・`SupplyPresenterTests.cs`・`ExamResultPresenterTests.cs`・`DeckListDtoFactoryTests.cs`・`DeckListPresenterTests.cs`（変更） | 3.9・5.2 |
| 3 | 作成 | `P/DrinkOrganizeViewDto.cs`・`DrinkOrganizeDtoFactory.cs`・`IDrinkOrganizeView.cs`・`DrinkOrganizeModal.cs`・`DrinkOrganizePresenter.cs` | 3.5 |
| 3 | 作成 | `A/Scripts/Editor/Prefabs/Screens/Produce/DrinkOrganizeModalBuilder.cs` | 3.5 |
| 3 | 変更 | `A/Scripts/Editor/Prefabs/Screens/Produce/SkillCardRowBuilder.cs`・`CardOfferModalBuilder.cs`・`DeckListModalBuilder.cs` | 3.5 の「文字の枠の高さ」 |
| 3 | 生成 | `A/Prefabs/Screens/Produce/DrinkOrganizeModal.prefab`・`CardOfferModal.prefab`・`DeckListModal.prefab`、`A/Prefabs/Parts/SkillCardRow.prefab`、`A/AddressableAssetsData/AssetGroups/Screens.asset` | `BuildAll` が書く。手で書かない |
| 3 | 変更 | `P/ProduceFlow.cs`、`BootstrapEntry.cs` | 3.5・3.8 |
| 3 | 作成・変更 | `T/DrinkOrganizeDtoFactoryTests.cs`・`DrinkOrganizePresenterTests.cs`（作成）、`ProduceFlowTests.cs`・`ProducePrefabTests.cs`（変更） | 5.2 |
| 3 | 作成・変更 | `A/Tests/PlayMode/Support/ScreenProbe.cs`・`A/Tests/PlayMode/DrinkOrganizeScreenTests.cs`（作成）、`ProduceShortestScenarioTests.cs`（変更） | 3.7 |
| 4 | 変更 | `P/LessonDtoFactory.cs`・`LessonViewDto.cs`・`ILessonView.cs`・`LessonPage.cs`・`LessonPresenter.cs`、`A/Scripts/Editor/Prefabs/Screens/Produce/LessonPageBuilder.cs` | 3.6 |
| 4 | 生成 | `A/Prefabs/Screens/Produce/LessonPage.prefab` | `BuildAll` が書く |
| 4 | 変更 | `T/LessonDtoFactoryTests.cs`・`LessonPresenterTests.cs`・`ProducePrefabTests.cs` | 3.9・5.2 |
| 5 | 作成 | `A/Tests/PlayMode/ProduceDrinkTests.cs` | 3.7 |
| 6 | 変更 | 0.4 の wiki | 3.10 |

## 3. 型とシグネチャ

### 3.1 応答の写し（タスク 1）

`ProduceStateResult` のコンストラクターの末尾（`ProduceEndResult result` の後）に、3 つの引数を足す。

```csharp
IReadOnlyList<int> drinks, int pendingDrinkId, IReadOnlyList<int> produceItems
```

本体の `Result = result;` の後に足す。

```csharp
            Drinks = drinks ?? throw new ArgumentNullException(nameof(drinks));
            PendingDrinkId = pendingDrinkId;
            ProduceItems = produceItems ?? throw new ArgumentNullException(nameof(produceItems));
```

`Result` プロパティの後に足す。

```csharp
        /// <summary>持っているドリンクのマスタ ID。添字が枠番号。終了後も最後の所持が残る。</summary>
        public IReadOnlyList<int> Drinks { get; }

        /// <summary>受け取ろうとした 4 つ目のドリンクのマスタ ID。無ければ 0。</summary>
        public int PendingDrinkId { get; }

        /// <summary>持っている育成アイテムのマスタ ID（入手順）。</summary>
        public IReadOnlyList<int> ProduceItems { get; }
```

`ProduceLesson` のコンストラクターの末尾（`npcScores` の後）に `IReadOnlyList<int> produceItemRemainingCounts` を足す。本体とプロパティは次のとおり。

```csharp
            ProduceItemRemainingCounts = produceItemRemainingCounts ?? throw new ArgumentNullException(nameof(produceItemRemainingCounts));
```

```csharp
        /// <summary>このレッスンで発動できる残り回数。ProduceStateResult.ProduceItems と同じ順。-1 は制限なし。</summary>
        public IReadOnlyList<int> ProduceItemRemainingCounts { get; }
```

`ProduceMapper` の差分。

```diff
-                response.Result == null ? null : ToEndResult(response.Result));
+                response.Result == null ? null : ToEndResult(response.Result),
+                ToList(response.DrinkMasterIds), response.PendingDrinkMasterId, ToList(response.ProduceItemMasterIds));
```

```diff
-                ToList(dto.LessonEnhanced), ToList(dto.NpcScores));
+                ToList(dto.LessonEnhanced), ToList(dto.NpcScores), ToList(dto.ProduceItemRemainingCounts));
```

### 3.2 ドリンクを捨てる操作（タスク 1）

`IProduceUseCase` の `UseDrinkAsync` の後に足す。

```csharp
        /// <summary>slotIndex は局面 DrinkOrganize では 0〜3（3 は 4 つ目）、ほかの局面では 0〜（持っている数 − 1）。</summary>
        UniTask<ProduceStepResultKind> DiscardDrinkAsync(int slotIndex);
```

`ProduceUseCase` の `UseDrinkAsync` の後に足す。

```csharp
        public UniTask<ProduceStepResultKind> DiscardDrinkAsync(int slotIndex)
        {
            return RunAsync(op => produce.WithHandledCodes(StepHandled)
                .DiscardDrinkAsync(new DiscardDrinkRequest(op, slotIndex)).ToResult());
        }
```

`FakeProduceUseCase` の `UseDrinkAsync` の後に足す。`StepResults` のコメントの「7 つの操作」は「8 つの操作」に直す。

```csharp
        public UniTask<ProduceStepResultKind> DiscardDrinkAsync(int slotIndex)
        {
            return Step("DiscardDrink:" + slotIndex);
        }
```

### 3.3 ドリンクと育成アイテムの文字（タスク 2）

`DrinkDtoFactory.cs`（全文）。

```csharp
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Common;
using Uta.Shared.Domain.Lesson;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>ドリンク 1 つの表示の値と、入手の文を作る。状態を持たない。</summary>
    public sealed class DrinkDtoFactory
    {
        private readonly Uta.MasterData.MemoryDatabase memoryDatabase;

        public DrinkDtoFactory(Uta.MasterData.MemoryDatabase memoryDatabase)
        {
            this.memoryDatabase = memoryDatabase;
        }

        /// <summary>スキルカードの行と同じ形。コストの欄にはプランの名前を入れる。無い ID は KeyNotFoundException のまま。</summary>
        public SkillCardRowViewDto Create(int drinkId)
        {
            var drink = memoryDatabase.DrinkTable.FindByDrinkId(drinkId);
            return new SkillCardRowViewDto(drink.Name, DisplayText.PlanName((Plan)(int)drink.Plan), drink.Description);
        }

        /// <summary>1 回の操作で得たドリンクの文。得ていなければ ""。</summary>
        /// <param name="usedDrink">その操作でドリンクを使ったか。使って報酬で得ると、持っている数が変わらないため</param>
        public string GainedText(ProduceStateResult before, ProduceStateResult after, bool usedDrink = false)
        {
            if (before == null || after == null)
            {
                return "";
            }

            var id = after.PendingDrinkId;
            var kept = before.Drinks.Count - (usedDrink ? 1 : 0);
            if (id == 0 && after.Drinks.Count > kept)
            {
                id = after.Drinks[after.Drinks.Count - 1];
            }

            if (id == 0)
            {
                return "";
            }

            var row = Create(id);
            return "ドリンク「" + row.Title + "」を獲得\n" + row.Description;
        }
    }
}
```

`ProduceItemDtoFactory.cs`（全文）。

```csharp
using System.Collections.Generic;
using Uta.Client.Application.Produce;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>育成アイテムの一覧の区分と、入手・発動の文を作る。状態を持たない。</summary>
    public sealed class ProduceItemDtoFactory
    {
        private readonly Uta.MasterData.MemoryDatabase memoryDatabase;

        public ProduceItemDtoFactory(Uta.MasterData.MemoryDatabase memoryDatabase)
        {
            this.memoryDatabase = memoryDatabase;
        }

        /// <summary>1 つも持っていなければ null。</summary>
        public DeckSectionHeaderRowViewDto CreateSection(ProduceStateResult state)
        {
            if (state.ProduceItems.Count == 0)
            {
                return null;
            }

            var rows = new List<string>();
            for (var i = 0; i < state.ProduceItems.Count; i++)
            {
                var item = memoryDatabase.ProduceItemTable.FindByProduceItemId(state.ProduceItems[i]);
                rows.Add(item.Name + Remaining(state.Lesson, i) + "\n" + item.Description);
            }

            return new DeckSectionHeaderRowViewDto("育成アイテム " + rows.Count + " 個", rows);
        }

        /// <summary>前の状態より増えていれば、最後の 1 つの入手の文。無ければ ""。</summary>
        public string GainedText(ProduceStateResult before, ProduceStateResult after)
        {
            if (before == null || after == null || after.ProduceItems.Count <= before.ProduceItems.Count)
            {
                return "";
            }

            var item = memoryDatabase.ProduceItemTable.FindByProduceItemId(after.ProduceItems[after.ProduceItems.Count - 1]);
            return "育成アイテム「" + item.Name + "」を獲得\n" + item.Description;
        }

        /// <summary>
        /// 残り回数が減った育成アイテムの名前を「、」でつなぐ。無ければ ""。同じレッスンの中の 2 つの状態を渡す。
        /// 応答に発動の記録が無いので、回数制限なしのものは分からない。
        /// </summary>
        public string TriggeredText(ProduceStateResult before, ProduceStateResult after)
        {
            if (before == null || before.Lesson == null || after == null || after.Lesson == null)
            {
                return "";
            }

            var names = new List<string>();
            var oldCounts = before.Lesson.ProduceItemRemainingCounts;
            var newCounts = after.Lesson.ProduceItemRemainingCounts;
            for (var i = 0; i < after.ProduceItems.Count && i < oldCounts.Count && i < newCounts.Count; i++)
            {
                if (newCounts[i] < oldCounts[i])
                {
                    names.Add(memoryDatabase.ProduceItemTable.FindByProduceItemId(after.ProduceItems[i]).Name);
                }
            }

            return string.Join("、", names);
        }

        private static string Remaining(ProduceLesson lesson, int index)
        {
            if (lesson == null || index >= lesson.ProduceItemRemainingCounts.Count)
            {
                return "";
            }

            var count = lesson.ProduceItemRemainingCounts[index];
            return count < 0 ? "　回数制限なし" : "　残り " + count + " 回";
        }
    }
}
```

### 3.4 支給・試験結果・一覧（タスク 2）

**`SupplyPresenter`**: 2 つのコンストラクターの末尾に `ProduceSessionState produceSessionState, DrinkDtoFactory drinkDtoFactory` を足し、`private readonly` のフィールドに入れる。`ReceiveAsync` の `try` の中を次に置き換える。

```csharp
                var before = produceSessionState.Current;
                var kind = await produceUseCase.ChooseWeekActionAsync(weekSlotArgs.SlotIndex, -1, ParamKind.Nothing);
                if (disposed)
                {
                    return;
                }

                if (kind == ProduceStepResultKind.Succeeded)
                {
                    var text = drinkDtoFactory.GainedText(before, produceSessionState.Current);
                    if (text != "")
                    {
                        await dialogOpener.ShowInfoAsync(text);
                        if (disposed)
                        {
                            return;
                        }
                    }
                }

                // このページは自分では閉じない。以後は View・screenNavigator に触らない
                await produceFlow.HandleStepAsync(kind);
```

**`ExamResultPresenter`**: 2 つのコンストラクターの `ExamResultDtoFactory examResultDtoFactory` の後に `ProduceItemDtoFactory produceItemDtoFactory` を足し、フィールドに入れる。`NextAsync` の 2 つの経路を直す。

```diff
-                    var kind = await produceUseCase.DecideExamRetryAsync(false);
+                    var before = produceSessionState.Current;
+                    var kind = await produceUseCase.DecideExamRetryAsync(false);
                     if (disposed)
                     {
                         return;
                     }
 
+                    if (kind == ProduceStepResultKind.Succeeded && !await ShowGainedItemAsync(before))
+                    {
+                        return;
+                    }
+
                     await produceFlow.HandleStepAsync(kind);
                 }
                 else
                 {
                     produceUseCase.MarkExamResultShown();
+
+                    // 再挑戦が残っていないときは、試験を終えた操作の応答に、もう入っている
+                    if (!await ShowGainedItemAsync(produceSessionState.Previous))
+                    {
+                        return;
+                    }
+
                     await produceFlow.ShowCurrentAsync();
                 }
```

`OnRetryClicked` の前に足す。

```csharp
        /// <summary>育成アイテムを得ていれば知らせる。待つ間に画面が閉じたら false。</summary>
        private async UniTask<bool> ShowGainedItemAsync(ProduceStateResult before)
        {
            var text = produceItemDtoFactory.GainedText(before, produceSessionState.Current);
            if (text != "")
            {
                await dialogOpener.ShowInfoAsync(text);
            }

            return !disposed;
        }
```

`RetryAsync` の確認文は「体力・デッキは」を「体力・デッキ・ドリンクは」に直す。`ExamResultPresenterTests` の `RetryConfirm` も同じに直す（3.9）。

**`DeckListDtoFactory`**: コンストラクターを `(LessonCardDtoFactory lessonCardDtoFactory, ProduceItemDtoFactory produceItemDtoFactory)` にし、フィールドに入れる。`Create` の `return new DeckListViewDto(sections);` の前に足す。

```csharp
            // 山札が長いと下まで送らないと見えないので、先頭に置く
            var items = produceItemDtoFactory.CreateSection(state);
            if (items != null)
            {
                sections.Insert(0, items);
            }
```

### 3.5 ドリンクの整理のモーダル（タスク 3）

`DrinkOrganizeViewDto.cs`（全文）。

```csharp
using System;
using System.Collections.Generic;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>ドリンクの整理のモーダルの表示の値。Drinks の添字が、捨てるときに送る枠番号。</summary>
    public sealed class DrinkOrganizeViewDto
    {
        public DrinkOrganizeViewDto(IReadOnlyList<SkillCardRowViewDto> drinks)
        {
            Drinks = drinks ?? throw new ArgumentNullException(nameof(drinks));
        }

        public IReadOnlyList<SkillCardRowViewDto> Drinks { get; }
    }
}
```

`DrinkOrganizeDtoFactory.cs`（全文）。

```csharp
using System;
using System.Collections.Generic;
using Uta.Client.Application.Produce;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>ドリンクの整理のモーダルの表示の値と文字を作る。状態を持たず、通信・遷移・View に触れない。</summary>
    public sealed class DrinkOrganizeDtoFactory
    {
        private readonly DrinkDtoFactory drinkDtoFactory;

        public DrinkOrganizeDtoFactory(DrinkDtoFactory drinkDtoFactory)
        {
            this.drinkDtoFactory = drinkDtoFactory;
        }

        /// <summary>持っているものを枠の順に、最後に 4 つ目を並べる。state が null なら ArgumentNullException。</summary>
        public DrinkOrganizeViewDto Create(ProduceStateResult state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            var drinks = new List<SkillCardRowViewDto>();
            foreach (var id in state.Drinks)
            {
                drinks.Add(drinkDtoFactory.Create(id));
            }

            if (state.PendingDrinkId != 0)
            {
                var row = drinkDtoFactory.Create(state.PendingDrinkId);
                drinks.Add(new SkillCardRowViewDto(row.Title + "（今回の獲得）", row.Costs, row.Description));
            }

            return new DrinkOrganizeViewDto(drinks);
        }

        /// <summary>row が null なら ArgumentNullException。</summary>
        public string DiscardConfirmText(SkillCardRowViewDto row)
        {
            if (row == null)
            {
                throw new ArgumentNullException(nameof(row));
            }

            return row.Title + " を捨てます。よろしいですか？";
        }
    }
}
```

`IDrinkOrganizeView.cs`（全文）。

```csharp
using System;

namespace Uta.Client.Presentation.Produce
{
    public interface IDrinkOrganizeView
    {
        void Set(DrinkOrganizeViewDto dto);
        event Action<int> DrinkClicked; // 枠番号
    }
}
```

`DrinkOrganizeModal.cs`（全文）。

```csharp
using System;
using UnityEngine;
using Uta.Client.Presentation.Common;

namespace Uta.Client.Presentation.Produce
{
    /// <summary>ドリンクの整理のモーダル（Prefab DrinkOrganizeModal のルート）。</summary>
    public sealed class DrinkOrganizeModal : ModalBase, IDrinkOrganizeView
    {
        [SerializeField] private RectTransform drinkList;
        [SerializeField] private SkillCardRowView drinkRowPrefab; // Parts/SkillCardRow.prefab のアセットの参照

        public event Action<int> DrinkClicked;

        public void Set(DrinkOrganizeViewDto dto)
        {
            if (dto == null)
            {
                throw new ArgumentNullException(nameof(dto));
            }

            UiObjects.ClearChildren(drinkList);
            for (var i = 0; i < dto.Drinks.Count; i++)
            {
                var row = UiObjects.AddRow(drinkRowPrefab, drinkList, "Drink" + i);
                row.Set(dto.Drinks[i]);
                row.SetInteractable(true);
                var index = i;
                row.Button.onClick.AddListener(() => DrinkClicked?.Invoke(index));
            }
        }
    }
}
```

`DrinkOrganizePresenter.cs`（全文）。

```csharp
using System;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityScreenNavigator;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Common;
using VContainer;

namespace Uta.Client.Presentation.Produce
{
    [AssetAddress(nameof(DrinkOrganizeModal))]
    public sealed class DrinkOrganizePresenter : IPresenter
    {
        private readonly IDrinkOrganizeView drinkOrganizeView;
        private readonly ProduceSessionState produceSessionState;
        private readonly DrinkOrganizeDtoFactory drinkOrganizeDtoFactory;
        private readonly IProduceUseCase produceUseCase;
        private readonly ProduceFlow produceFlow;
        private readonly DialogOpener dialogOpener;
        private DrinkOrganizeViewDto dto;
        private bool running;
        private bool disposed;

        [Inject]
        public DrinkOrganizePresenter(DrinkOrganizeModal drinkOrganizeModal, ProduceSessionState produceSessionState,
            DrinkOrganizeDtoFactory drinkOrganizeDtoFactory, IProduceUseCase produceUseCase, ProduceFlow produceFlow, DialogOpener dialogOpener)
            : this((IDrinkOrganizeView)drinkOrganizeModal, produceSessionState, drinkOrganizeDtoFactory, produceUseCase, produceFlow, dialogOpener)
        {
        }

        public DrinkOrganizePresenter(IDrinkOrganizeView drinkOrganizeView, ProduceSessionState produceSessionState,
            DrinkOrganizeDtoFactory drinkOrganizeDtoFactory, IProduceUseCase produceUseCase, ProduceFlow produceFlow, DialogOpener dialogOpener)
        {
            this.drinkOrganizeView = drinkOrganizeView;
            this.produceSessionState = produceSessionState;
            this.drinkOrganizeDtoFactory = drinkOrganizeDtoFactory;
            this.produceUseCase = produceUseCase;
            this.produceFlow = produceFlow;
            this.dialogOpener = dialogOpener;
        }

        public UniTask InitializeAsync()
        {
            drinkOrganizeView.DrinkClicked += OnDrinkClicked;
            dto = drinkOrganizeDtoFactory.Create(produceSessionState.Current);
            drinkOrganizeView.Set(dto);
            return UniTask.CompletedTask;
        }

        public void Dispose()
        {
            disposed = true;
            drinkOrganizeView.DrinkClicked -= OnDrinkClicked;
        }

        public async UniTask DiscardAsync(int slotIndex)
        {
            if (running)
            {
                return;
            }

            running = true;
            try
            {
                if (dto == null || slotIndex < 0 || slotIndex >= dto.Drinks.Count)
                {
                    return;
                }

                if (await dialogOpener.ConfirmAsync(drinkOrganizeDtoFactory.DiscardConfirmText(dto.Drinks[slotIndex])) != DialogResult.Positive)
                {
                    return;
                }

                if (disposed)
                {
                    return;
                }

                var kind = await produceUseCase.DiscardDrinkAsync(slotIndex);
                if (disposed)
                {
                    return;
                }

                // モーダルは自分では閉じない（ShowCurrentAsync が閉じる）。以後は View に触らない
                await produceFlow.HandleStepAsync(kind);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                await dialogOpener.ShowInfoAsync("エラーが発生しました: " + e.Message);
            }
            finally
            {
                running = false;
            }
        }

        private void OnDrinkClicked(int slotIndex)
        {
            DiscardAsync(slotIndex).Forget();
        }
    }
}
```

`DrinkOrganizeModalBuilder.cs`（全文）。閉じるボタンは置かない。1 つ捨てるまで先へ進まない局面のため。

```csharp
using TMPro;
using Uta.Client.Presentation.Common;
using Uta.Client.Presentation.Produce;

namespace Uta.Client.Editor.Prefabs.Screens
{
    /// <summary>ドリンクの整理のモーダル（Screens/Produce/DrinkOrganizeModal.prefab）を作る。Addressables の Screens に登録する。</summary>
    public sealed class DrinkOrganizeModalBuilder : IPrefabBuilder
    {
        public int Order => 2000;

        public string AssetPath => PrefabBuildUtil.ScreenPath("Produce", "DrinkOrganizeModal");

        public void Build(PrefabBuildSession session)
        {
            var modal = PrefabBuildUtil.CreateModal<DrinkOrganizeModal>(session, "DrinkOrganizeModal", out var panel);

            // 固定の文言（View のフィールドにしない）
            ScreenLayout.AddLabel(panel, "TitleText", "ドリンクを1つ捨てる", ScreenLayout.Title, 84f);
            ScreenLayout.AddLabel(panel, "NoteText", "持てるのは 3 つまでです",
                new TextSpec(UiTheme.FontSmall, UiTheme.TextMuted, TextAlignmentOptions.MidlineLeft, false, true), 50f);
            var drinkList = ProduceLayout.AddRuntimeList(panel, "DrinkList", 24f);

            PrefabBuildUtil.SetRef(modal, "drinkList", drinkList);
            PrefabBuildUtil.SetRef(modal, "drinkRowPrefab", ScreenLayout.LoadPart<SkillCardRowView>("SkillCardRow"));

            PrefabBuildUtil.SavePrefab(modal.gameObject, AssetPath);
            PrefabBuildUtil.RegisterScreen(AssetPath);
        }
    }
}
```

一覧の高さは、行 232 × 4 と間隔 24 × 3 で 1000。1080×1920 の画像で、4 行が収まることを見た。

`ProduceFlow.PushForPhaseAsync` の `case ProducePhase.CardOffer:` の組の後に足す。

```csharp
                case ProducePhase.DrinkOrganize:
                    await screenNavigator.PushModalAsync<DrinkOrganizePresenter>(playAnimation: false);
                    return;
```

**文字の枠の高さ**（既存の不具合の修正）: 枠が 1 行の高さ（フォントの大きさの約 1.45 倍）より低いと、`Ellipsis` の文字は 1 字も出ない。

| 生成クラス | 今 | 新しい値 |
|---|---|---|
| `SkillCardRowBuilder` の `TitleText`（40） | 52 | 58 |
| `SkillCardRowBuilder` の `CostsText`（32） | 44 | 48 |
| `SkillCardRowBuilder` の `DescriptionText`（32。2 行） | 92 | 94 |
| `SkillCardRowBuilder` のルート | 220 | 232 |
| `CardOfferModalBuilder`・`DeckListModalBuilder` の `TitleText`（56） | 80 | 84 |

`minHeight` と `preferredHeight` の両方を変える。`SkillCardRowBuilder` の高さのコメントは、次の 2 行にする。

```csharp
            // 文字の枠が 1 行の高さ（フォントの大きさの約 1.45 倍）より低いと、Ellipsis の文字は全部消える
            // 高さ: 上下 24 + 58 + 48 + 94 + spacing 8 = 232
```

### 3.6 レッスン・試験の画面（タスク 4）

**`LessonViewDto`**: コンストラクターの `string pilesLabel` の後に `string drinksLabel, bool drinksEnabled` を足す。同じ名前の読み取り専用プロパティ `DrinksLabel`・`DrinksEnabled` を足す。

**`ILessonView`**: `event Action PilesClicked;` の後に `event Action DrinksClicked;` を足す。

**`LessonPage`**: 次の 4 か所に足す。

```csharp
        [SerializeField] private ButtonView drinksButton;                                  // pilesButton の後
        public event Action DrinksClicked;                                                 // PilesClicked の後
            drinksButton.Button.onClick.AddListener(() => DrinksClicked?.Invoke());        // Awake の最後
            drinksButton.SetLabel(dto.DrinksLabel);                                        // Set の pilesButton.SetLabel の後
            drinksButton.SetInteractable(dto.DrinksEnabled);
```

（行の右のコメントは置き場の説明。コードには書かない）

**`LessonPageBuilder`**: 山札のボタンを新しい行に入れ、ドリンクのボタンを横に置く。行の高さはボタンと同じにする。1080×1920 の画像で、手札 3 枚と 2 桁の枚数が切れないことを見た。

```diff
-            var piles = PrefabBuildUtil.AddButtonPart(main, "PilesButton", "山札 0　捨札 0　除外 0", ButtonStyle.Secondary);
+            // 縦に並べると手札の 3 枚目が切れるので、横に並べる
+            var actionRow = ScreenLayout.AddRow(main, "ActionRow", UiTheme.ButtonHeight);
+            var piles = PrefabBuildUtil.AddButtonPart(actionRow, "PilesButton", "山札 0　捨札 0　除外 0", ButtonStyle.Secondary);
+            PrefabBuildUtil.SetLayout(piles.gameObject, preferredWidth: 0f, flexibleWidth: 2f);
+            var drinks = PrefabBuildUtil.AddButtonPart(actionRow, "DrinksButton", "ドリンク 0 / 3", ButtonStyle.Secondary);
+            PrefabBuildUtil.SetLayout(drinks.gameObject, preferredWidth: 0f, flexibleWidth: 1f);
```

```diff
             PrefabBuildUtil.SetRef(page, "pilesButton", piles);
+            PrefabBuildUtil.SetRef(page, "drinksButton", drinks);
```

**`LessonDtoFactory`**: コンストラクターを `(LessonCardDtoFactory lessonCardDtoFactory, DrinkDtoFactory drinkDtoFactory, ProduceItemDtoFactory produceItemDtoFactory)` にし、フィールドに入れる。クラスの先頭に `private const string NoChange = "変化なし";` を足し、`DiffText` の `"変化なし"` をこれに替える。`Create` の最後の `return` を次にする。

```csharp
            // 局面がレッスン・試験の間は、いつも自分の番。使えるかの確定はサーバー
            var drinksLabel = $"ドリンク {state.Drinks.Count} / {ProduceRules.DrinkLimit}";
            var drinksEnabled = state.Drinks.Count > 0 && (state.Phase == ProducePhase.Lesson || state.Phase == ProducePhase.Exam);
            return new LessonViewDto(title, turnText, progress, status, pilesLabel, drinksLabel, drinksEnabled, hand);
```

`DiffText` の後に足す。

```csharp
        /// <summary>「直前の結果」の行。action（ドリンクの使用など。無ければ ""）・差・発動した育成アイテムの順。何も無ければ「変化なし」。</summary>
        public string StepResultText(ProduceStateResult before, ProduceStateResult after, string action)
        {
            var parts = new List<string>();
            if (action != "")
            {
                parts.Add(action);
            }

            var diff = DiffText(before, after);
            if (diff != NoChange)
            {
                parts.Add(diff);
            }

            var triggered = produceItemDtoFactory.TriggeredText(before, after);
            if (triggered != "")
            {
                parts.Add("発動 " + triggered);
            }

            return parts.Count == 0 ? NoChange : string.Join("　", parts);
        }

        /// <summary>どのドリンクにするかを選ぶダイアログの文。</summary>
        public string ChooseDrinkText(ProduceStateResult state)
        {
            var lines = new List<string>();
            foreach (var id in state.Drinks)
            {
                var row = drinkDtoFactory.Create(id);
                lines.Add(row.Title + ": " + row.Description);
            }

            return "どのドリンクにしますか？\n" + string.Join("\n", lines);
        }

        /// <summary>選ぶダイアログのボタン。添字は枠番号。最後は「やめる」。</summary>
        public string[] ChooseDrinkLabels(ProduceStateResult state)
        {
            var labels = new string[state.Drinks.Count + 1];
            for (var i = 0; i < state.Drinks.Count; i++)
            {
                labels[i] = drinkDtoFactory.Create(state.Drinks[i]).Title;
            }

            labels[state.Drinks.Count] = "やめる";
            return labels;
        }
```

`LessonEndText` は、引数の末尾に `bool usedDrink = false` を足し、最後の `return` を次にする。

```csharp
            var end = text == "" ? "レッスン終了" : "レッスン終了\n" + text;
            var gained = drinkDtoFactory.GainedText(before, after, usedDrink);
            return gained == "" ? end : end + "\n\n" + gained;
```

**`LessonPresenter`**: `InitializeAsync` に `lessonView.DrinksClicked += OnDrinksClicked;`、`Dispose` に `-=` の行を足す。`OnPilesClicked` の後に足す。

```csharp
        private void OnDrinksClicked()
        {
            OpenDrinksAsync().Forget();
        }
```

`StepAsync` の形を変える。呼び出し側は次のとおり。

- `UseCardAsync`: `await StepAsync(() => produceUseCase.UseCardAsync(instanceId), "そのカードは使えません。");`
- `SkipAsync`: `await StepAsync(() => produceUseCase.SkipLessonTurnAsync(), "その操作はできません。");`

```diff
-        private async UniTask StepAsync(bool useCard, int instanceId)
+        /// <param name="action">「直前の結果」の先頭に出す文。無ければ ""</param>
+        private async UniTask StepAsync(Func<UniTask<ProduceStepResultKind>> operation, string rejectedText, string action = "", bool usedDrink = false)
         {
@@
-            var kind = useCard ? await produceUseCase.UseCardAsync(instanceId) : await produceUseCase.SkipLessonTurnAsync();
+            var kind = await operation();
@@
-                await dialogOpener.ShowInfoAsync(useCard ? "そのカードは使えません。" : "その操作はできません。");
+                await dialogOpener.ShowInfoAsync(rejectedText);
@@
-                var text = lessonDtoFactory.LessonEndText(before, after, lessonStartHp);
+                var text = lessonDtoFactory.LessonEndText(before, after, lessonStartHp, usedDrink);
@@
-                lessonView.SetLastResult(lessonDtoFactory.DiffText(before, after));
+                lessonView.SetLastResult(lessonDtoFactory.StepResultText(before, after, action));
```

`SkipAsync` の後に足す。

```csharp
        /// <summary>ドリンクを 1 つ選び、使うか捨てる。</summary>
        public async UniTask OpenDrinksAsync()
        {
            if (running)
            {
                return;
            }

            running = true;
            try
            {
                if (dto == null || !dto.DrinksEnabled)
                {
                    return;
                }

                var state = produceSessionState.Current;
                var labels = lessonDtoFactory.ChooseDrinkLabels(state);
                var slotIndex = await dialogOpener.ChooseAsync(lessonDtoFactory.ChooseDrinkText(state), labels);
                if (disposed || slotIndex < 0 || slotIndex >= state.Drinks.Count)
                {
                    return;
                }

                var name = labels[slotIndex];
                var choice = await dialogOpener.ChooseAsync("「" + name + "」をどうしますか？", new[] { "使う", "捨てる", "やめる" });
                if (disposed)
                {
                    return;
                }

                if (choice == 0)
                {
                    await StepAsync(() => produceUseCase.UseDrinkAsync(slotIndex), "そのドリンクは使えません。", "「" + name + "」を使用", true);
                }
                else if (choice == 1)
                {
                    if (await dialogOpener.ConfirmAsync(name + " を捨てます。よろしいですか？") != DialogResult.Positive || disposed)
                    {
                        return;
                    }

                    await StepAsync(() => produceUseCase.DiscardDrinkAsync(slotIndex), "その操作はできません。", "「" + name + "」を捨てた");
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                await dialogOpener.ShowInfoAsync("エラーが発生しました: " + e.Message);
            }
            finally
            {
                running = false;
            }
        }
```

### 3.7 PlayMode のテスト（タスク 3・5）

**`Support/ScreenProbe.cs`（タスク 3）**: `ProduceShortestScenarioTests` の `private static` の `Active<T>`・`Child`・`Text`・`InTransition`・`RootResolver`・`IsHomeReady` を、中身を変えずに `public static class ScreenProbe`（名前空間 `Uta.Client.Tests`）へ移す。`ProduceShortestScenarioTests` は `using static Uta.Client.Tests.ScreenProbe;` を足して呼ぶ。`Step`・`TryClick`・`Progress` と期待値は動かさない。

`ScreenProbe.cs` の `using` は、`TMPro`・`UnityEngine`・`UnityEngine.SceneManagement`・`UnityScreenNavigator.Runtime.Core.Modal`・`UnityScreenNavigator.Runtime.Core.Page`・`Uta.Client.Presentation.Common.Parts`・`Uta.Client.Presentation.Home`・`VContainer`・`VContainer.Unity`・`NUnit.Framework`。移した後に `ProduceShortestScenarioTests` で使わなくなった `using` は消す（`UnityEngine.SceneManagement`・`UnityScreenNavigator.Runtime.Core.Modal`・同 `Page`・`VContainer.Unity` の 4 つ）。

**`DrinkOrganizeScreenTests.cs`（タスク 3。全文）**: 通信しない。セッションに状態を直接入れて、`Produce` シーンを開く。

```csharp
using System.Collections;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine.TestTools;
using Uta.Client.Application.Navigation;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Produce;
using Uta.Shared.Domain.Produce;
using VContainer;

namespace Uta.Client.Tests
{
    /// <summary>局面「ドリンクの整理」の画面が開くこと。サーバーは要らない。</summary>
    public sealed class DrinkOrganizeScreenTests
    {
        private const float TimeoutSeconds = 30f;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return TestScenes.DestroyPersistentScopes();
        }

        [UnityTest]
        [Category("Smoke")]
        public IEnumerator DrinkOrganize_ShowsFourDrinks()
        {
            yield return TestScenes.BootToTitle();

            // Title を積んでいる途中でシーンを移すと、破棄されたコンテナーに触れて例外になる
            yield return TestWait.Until(() => !ScreenProbe.InTransition(), TimeoutSeconds, "Title の遷移の終わり");
            var resolver = ScreenProbe.RootResolver();
            resolver.Resolve<ProduceSessionState>().Set(new ProduceStateResult(
                0, ProducePhase.DrinkOrganize, 2, 1, 4, 100, 100, 100, 30, 30, 1,
                new List<ProduceDeckCard>(), new List<ProduceWeekAction>(), new List<ProduceClassOption>(), new List<int>(),
                null, null, null, new[] { 1, 2, 3 }, 4, new List<int>()));
            yield return resolver.Resolve<ISceneNavigator>().GoToProduceAsync().ToCoroutine();

            yield return TestWait.Until(
                () => ScreenProbe.Active<DrinkOrganizeModal>() != null && !ScreenProbe.InTransition(), TimeoutSeconds, "ドリンクの整理のモーダル");

            var modal = ScreenProbe.Active<DrinkOrganizeModal>();
            Assert.AreEqual(4, modal.transform.Find("Panel/DrinkList").childCount);
            Assert.AreEqual("レモンスカッシュ", ScreenProbe.Text(modal, "Panel/DrinkList/Drink0/TitleText"));
            Assert.AreEqual("エナジーゼリー（今回の獲得）", ScreenProbe.Text(modal, "Panel/DrinkList/Drink3/TitleText"));
        }
    }
}
```

**`ProduceDrinkTests.cs`（タスク 5。全文）**: 初級（シナリオ 2）を通信して進める。週 2・週 4 の支給でドリンクを得る。週 3 のレッスンで使い、次のレッスンで捨てる。育成アイドル 1 は、サインアップで必ず得る。

```csharp
using System;
using System.Collections;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using Uta.Client.Application.Navigation;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Common.Parts;
using Uta.Client.Presentation.Produce;
using Uta.Client.Presentation.Title;
using Uta.Shared.Domain.Produce;
using VContainer;

namespace Uta.Client.Tests
{
    /// <summary>支給で得たドリンクを、レッスンで使う・捨てる。ローカルのサーバー（http://localhost:5000）が要る。</summary>
    public sealed class ProduceDrinkTests
    {
        private const float HomeTimeoutSeconds = 30f;
        private const float RunTimeoutSeconds = 300f;
        private const int BeginnerScenarioId = 2;
        private const int IdolId = 1;

        // 0 番のボタン（進む・はい・最初のドリンク）を押すダイアログの、文の始まり
        private static readonly string[] FirstButtonMessages =
        {
            "ドリンク「", "どのレッスンにしますか？", "どのドリンクにしますか？", "レッスン終了", "スキルカードを受け取りません。",
        };

        private enum Stage
        {
            Use,
            Discard,
            Done,
        }

        private sealed class Progress
        {
            public Stage Stage;
            public int DrinksBefore = -1; // 使う・捨てるを押したときの数。押していなければ -1
            public int GainedDialogs;
            public string LastKey;
            public string Failure;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return TestScenes.DestroyPersistentScopes();
        }

        [UnityTest]
        [Category("Server")]
        public IEnumerator Beginner_SuppliedDrinks_AreUsedThenDiscarded()
        {
            yield return TestScenes.BootToTitle();
            TestScenes.StartButton(UnityEngine.Object.FindAnyObjectByType<TitlePage>()).onClick.Invoke();
            yield return TestWait.Until(
                () => ScreenProbe.IsHomeReady() && !ScreenProbe.InTransition(), HomeTimeoutSeconds, "Home のページ。ローカルのサーバーが起動しているか確かめる");

            var resolver = ScreenProbe.RootResolver();
            var session = resolver.Resolve<ProduceSessionState>();
            var produce = resolver.Resolve<IProduceUseCase>();
            yield return produce.AbandonAsync().ToCoroutine();
            var started = ProduceStartResultKind.Failed;
            yield return produce.StartAsync(IdolId, new string[0], BeginnerScenarioId).ToCoroutine(x => started = x);
            Assert.AreEqual(ProduceStartResultKind.Succeeded, started);
            yield return resolver.Resolve<ISceneNavigator>().GoToProduceAsync().ToCoroutine();

            var progress = new Progress();
            yield return TestWait.Until(
                () => Step(session, progress), RunTimeoutSeconds, "支給 → 使う → 支給 → 捨てる（どこで止まったかは [DrinkTest] のログを見る）",
                () => progress.Failure);

            Assert.GreaterOrEqual(progress.GainedDialogs, 2);
            yield return produce.AbandonAsync().ToCoroutine();
        }

        private static bool Step(ProduceSessionState session, Progress p)
        {
            var state = session.Current;
            if (state == null)
            {
                p.Failure = "セッションが無い";
                return false;
            }

            if (p.DrinksBefore >= 0 && state.Drinks.Count == p.DrinksBefore - 1)
            {
                p.DrinksBefore = -1;
                p.Stage = p.Stage == Stage.Use ? Stage.Discard : Stage.Done;
            }

            if (p.Stage == Stage.Done)
            {
                return !ScreenProbe.InTransition();
            }

            var dialog = ScreenProbe.Active<DialogView>();
            if (dialog != null)
            {
                StepDialog(state, dialog, p);
                return false;
            }

            var offer = ScreenProbe.Active<CardOfferModal>();
            if (offer != null)
            {
                Click(p, "offer:" + state.OperationNumber, ScreenProbe.Child(offer, "Panel/DeclineButton"));
                return false;
            }

            var lesson = ScreenProbe.Active<LessonPage>();
            if (lesson != null)
            {
                var path = state.Drinks.Count > 0 ? "Body/Main/ActionRow/DrinksButton" : "Body/Main/SkipButton";
                Click(p, "lesson:" + state.OperationNumber, ScreenProbe.Child(lesson, path));
                return false;
            }

            var supply = ScreenProbe.Active<SupplyPage>();
            if (supply != null)
            {
                Click(p, "supply:" + state.OperationNumber, ScreenProbe.Child(supply, "Body/Main/ReceiveButton"));
                return false;
            }

            var week = ScreenProbe.Active<WeekPage>();
            if (week != null)
            {
                Click(p, "week:" + state.OperationNumber, FindAction(week));
            }

            return false;
        }

        private static void StepDialog(ProduceStateResult state, DialogView dialog, Progress p)
        {
            var buttons = dialog.GetComponentsInChildren<ButtonView>();
            if (buttons.Length == 0)
            {
                return;
            }

            var message = ScreenProbe.Text(dialog, "MessageText");
            var key = "dialog:" + state.OperationNumber + ":" + message;
            if (key == p.LastKey)
            {
                return;
            }

            var index = Array.Exists(FirstButtonMessages, x => message.StartsWith(x, StringComparison.Ordinal))
                || message.EndsWith(" を捨てます。よろしいですか？", StringComparison.Ordinal) ? 0 : -1;
            if (index < 0 && buttons[0].GetComponentInChildren<TMP_Text>().text == "使う")
            {
                index = p.Stage == Stage.Use ? 0 : 1;
                p.DrinksBefore = state.Drinks.Count;
            }

            if (index < 0)
            {
                p.Failure = "想定外のダイアログ: " + message;
                return;
            }

            if (Click(p, key, buttons[index]) && message.StartsWith("ドリンク「", StringComparison.Ordinal))
            {
                p.GainedDialogs++;
            }
        }

        /// <summary>支給があれば支給、無ければレッスン。</summary>
        private static ButtonView FindAction(WeekPage week)
        {
            ButtonView lesson = null;
            foreach (var view in week.transform.Find("Body/Main/ActionList").GetComponentsInChildren<ButtonView>())
            {
                var label = view.GetComponentInChildren<TMP_Text>().text;
                if (label == "支給")
                {
                    return view;
                }

                if (label == "レッスン" || label == "仕上げレッスン")
                {
                    lesson = view;
                }
            }

            return lesson;
        }

        /// <summary>同じ鍵では 1 回だけ押す。押したら true。</summary>
        private static bool Click(Progress p, string key, ButtonView view)
        {
            if (view == null)
            {
                p.Failure = key + " のボタンが無い";
                return false;
            }

            if (key == p.LastKey || !view.Button.interactable || !view.gameObject.activeInHierarchy || ScreenProbe.InTransition())
            {
                return false;
            }

            p.LastKey = key;
            Debug.Log("[DrinkTest] " + key);
            view.Button.onClick.Invoke();
            return true;
        }
    }
}
```

局面 `DrinkOrganize` で捨てる通信は、PlayMode では確かめない。4 つ目を必ず得る手順をサーバー相手に組めないため。画面は `DrinkOrganizeScreenTests`、操作は `DrinkOrganizePresenterTests` と `ProduceUseCaseTests`、サーバーは計画 2/3 のテストで分けて見る。

### 3.8 登録（`BootstrapEntry`）

`CardOfferDtoFactory` の行の後に足す。上の 2 行はタスク 2、最後の行はタスク 3。Presenter は登録しない。

```csharp
            builder.Register<DrinkDtoFactory>(Lifetime.Singleton);
            builder.Register<ProduceItemDtoFactory>(Lifetime.Singleton);
            builder.Register<DrinkOrganizeDtoFactory>(Lifetime.Singleton);
```

### 3.9 テストの組み立て

- `LessonTestData.Lesson`（タスク 1）: 引数の末尾に `int[] produceItemRemainingCounts = null`。`ProduceLesson` に `produceItemRemainingCounts ?? Array.Empty<int>()` を渡す
- `LessonTestData.State`・`TestProduce.StateResult`（タスク 1）: 引数の末尾に `int[] drinks = null, int pendingDrinkId = 0, int[] produceItems = null`。`ProduceStateResult` に `drinks ?? new int[0], pendingDrinkId, produceItems ?? new int[0]` を渡す
- `TestProduce.StateResponse`（タスク 1）: 引数の末尾に `int[] drinks = null, int pendingDrinkId = 0, int[] produceItems = null`。最後の `new int[0], 0, new int[0]` を `drinks ?? new int[0], pendingDrinkId, produceItems ?? new int[0]` にする
- `ProduceStateResultTests`（タスク 1）: `new ProduceLesson` の末尾に `new List<int>()`、`new ProduceStateResult` の末尾に `new List<int>(), 0, new List<int>()` を足す
- `LessonTestData.Db`（タスク 2）: 次の行を足す

```csharp
                b.Append(new[]
                {
                    new Uta.MasterData.Drink { DrinkId = 1, Name = "テストドリンク", Plan = Uta.MasterData.Plan.Free, EffectGroupId = 10, Description = "ドリンクの説明" },
                    new Uta.MasterData.Drink { DrinkId = 2, Name = "理論ドリンク", Plan = Uta.MasterData.Plan.Logic, EffectGroupId = 10, Description = "理論の説明" },
                });
                b.Append(new[]
                {
                    new Uta.MasterData.ProduceItem { ProduceItemId = 1, Name = "テストアイテム", Plan = Uta.MasterData.Plan.Free, Trigger = Uta.MasterData.PersistentTrigger.TurnEnd, EffectGroupId = 10, LimitPerLesson = 2, Description = "アイテムの説明" },
                    new Uta.MasterData.ProduceItem { ProduceItemId = 2, Name = "常駐アイテム", Plan = Uta.MasterData.Plan.Free, Trigger = Uta.MasterData.PersistentTrigger.LessonStart, EffectGroupId = 10, Description = "常駐の説明" },
                });
```

- `LessonTestData`（タスク 2）: `Drinks()` が `new DrinkDtoFactory(Db())`、`Items()` が `new ProduceItemDtoFactory(Db())` を返す
- 組み立ての引数: `new DeckListDtoFactory(LessonTestData.Cards(), LessonTestData.Items())`（タスク 2。3 か所）、`new SupplyPresenter(…, navigator, session, LessonTestData.Drinks())`（タスク 2。`SetUp` の `new ProduceSessionState()` をフィールド `session` にして共用する）、`new ExamResultPresenter(view, session, new ExamResultDtoFactory(), LessonTestData.Items(), produce, flow, dialogs)`（タスク 2）、`new LessonDtoFactory(LessonTestData.Cards(), LessonTestData.Drinks(), LessonTestData.Items())`（タスク 4。2 か所）
- `LessonPresenterTests.FakeLessonView`（タスク 4）: `public event Action DrinksClicked;` と、それを呼ぶ `RaiseDrinksClicked()` を足す

- `ProducePrefabTests.LessonPage_FieldsPointToChildren`（タスク 4）: `pilesButton` の行の後に `ScreenPrefabAssert.FieldIsChild(view, "drinksButton", "Body/Main/ActionRow/DrinksButton");` を足す

**期待値の書き換え**（2026-12-24。ユーザーが承認）。これ以外の期待値は変えない。

| タスク | テスト | 今の値 | 新しい値 |
|---|---|---|---|
| 4 | `ProducePrefabTests.LessonPage_TurnTextIsFirstInMain` | `"PilesButton"` | `"ActionRow"` |
| 4 | `ProducePrefabTests.ProduceScreens_HaveNamedChildren`（`NamedChildren` の LessonPage） | `"Body/Main/PilesButton"` | `"Body/Main/ActionRow/PilesButton"` |
| 4 | `ProducePrefabTests.LessonPage_FieldsPointToChildren` | `pilesButton` → `"Body/Main/PilesButton"` | `"Body/Main/ActionRow/PilesButton"` |
| 2 | `ExamResultPresenterTests` の定数 `RetryConfirm` | `…体力・デッキは試験の開始前に戻ります。…` | `…体力・デッキ・ドリンクは試験の開始前に戻ります。…` |

### 3.10 wiki（タスク 6）

**`screen-design.md`**

- 2章の表の「レッスン」と「試験」の行: 機能 ID に「、PRD-10」、呼ぶ API に「、DiscardDrink」、マスタに「、ドリンク、育成アイテム」を足す。「授業・おでかけ・支給」の行のマスタに「、ドリンク」、「試験結果」の行のマスタに「、育成アイテム」を足す
- 2章の表の下の箇条書き「山札・捨札・除外の確認（PRD-08）は…」の「山札・捨札・除外の確認」を「山札・捨札・除外と、持っている育成アイテムの確認」にする
- 2章の表の「スキルカード獲得」の行の後に足す: `| ドリンクの整理 | モーダル | PRD-10 | DiscardDrink | ドリンク |`
- 6章の最後に足す: 「**ドリンクも、使う前の予測を出さない** [決定。2026-12-24。ユーザーの判断]: 使えるかは局面（レッスン・試験）だけで決め、確定はサーバーが返す」
- 7.6 の局面の対応: 「`CardOffer` → スキルカード獲得（モーダル）」の後に「、`DrinkOrganize` → ドリンクの整理（モーダル）」を足す
- 7.6 の「MVP の支給は値が変わらないので結果を出さない。」を「支給は、得たドリンクをダイアログで見せる。」にする
- 7.6 の「叩き台との差」の「支給は「受け取る」だけで、結果を出さない（MVP の支給は値が変わらない）」を「支給は「受け取る」を押した後に、得たドリンクのダイアログを出す」にする
- 7.6 の本体の箇条書き（「叩き台との差」より前）の最後に足す
    - 「ドリンクの入手は、操作の前後の数で見つける（応答に入手の記録が無い）。支給はダイアログ、レッスンのクリア報酬は「レッスン終了」のダイアログに出す。取り直しと再開の直後は出さない」
    - 「育成アイテムの発動は、残り回数の減りで見つけて「直前の結果」の行に出す [決定。2026-12-24。ユーザーの判断]。回数制限なしのもの、レッスンの開始時と 1 ターン目の開始時の発動、レッスン・試験を終えた操作での発動は出ない（応答に発動の記録が無い）」
    - 「中間試験の合格で得た育成アイテムは、試験結果の「次へ」の後にダイアログで見せる。持っているものは、レッスンの一覧のモーダルの先頭に出す」
    - 「プロデュース結果の画面では、残ったドリンクを並べない [決定。2026-12-24。ユーザーの判断]」
- 7.6 の「叩き台との差」の箇条書きの最後に足す
    - 「レッスン・試験のドリンクは、枠を並べず、山札のボタンの横の 1 つのボタンからダイアログで選ぶ（使う・捨てる） [決定。2026-12-24。ユーザーの判断]」
    - 「週の画面には、ドリンクの枠と育成アイテムの一覧を出さない。サーバーは終了以外のどの局面でも捨てる操作を受けるが（produce.md 3.6）、画面から捨てられるのはレッスン・試験と整理だけ」
- 実装メモの「Prefab 3/3」の「見た目」: 「動的フォントのアトラスに字を足した直後に描いたためと推測する（確かめていない）」を「原因は、文字の枠が 1 行の高さより低いこと。`Ellipsis` の文字は全部消える。2026-12-25 に確かめ、ドリンク・育成アイテムの 3 本目で直した」にする
- 実装メモの先頭に、この計画の節を足す。中身は、実際に回した件数と計画とのズレ

**`api-design.md`** 1.3: 「操作の 4 つ（週の行動・スキルカード獲得・試験の再挑戦・レッスンの行動）」を「操作の 5 つ（週の行動・スキルカード獲得・ドリンクを捨てる・試験の再挑戦・レッスンの行動）」にする

**`naming.md`** 6章: `LessonCardDtoFactory` の例外の後に「ドリンク 1 つ・育成アイテムの文字を作る `DrinkDtoFactory`・`ProduceItemDtoFactory` も同じ」と足す

**`lesson-phases.md`**（6章の本文は移し終えている）

- 6章の「計算とサーバーは実装済み(…)。画面は[3 本目](…)で作る。」を「実装済み([1 本目](…)・[2 本目](…)・[3 本目](…))。」にする（リンク先は今のまま）
- 6章の「画面で作るもの」の「ドリンクの枠(使う・捨てる)」を「ドリンクの操作(使う・捨てる。形は、枠を並べず 1 つのボタンから選ぶと 2026-12-24 に決めた: `screen-design.md` 7.6 へのリンク)」にする
- 先頭の段落の「(フェーズ 0〜4・6 は実装済み。フェーズ 5 は画面だけ未実装。6章。」を「(フェーズ 0〜6 は実装済み。」にする

**`overview/game-spec.md`**: 「上級の次に作るのはインゲームのロジック」の 1 を、次の行にする（日付は直した日。行の先頭の字下げは今のまま残す）。MVP の範囲の表は、当時の範囲の記録なので直さない

```markdown
1. ドリンク・育成アイテム（PRD-10。[produce.md](../systems/produce.md) 3.6・3.7）。実装済み（YYYY-MM-DD、[計画](../../plans/2026-12-24-drink-item-client.md)）。次は 2
```

**`overview/screen-wireframes.md`**

- 7章の「上の画面の「育成アイテムを1つ獲得」の出し方(獲得の画面を挟むか)は、クライアントの計画を書くときに決める。」を「見せ方は、試験結果の「次へ」の後のダイアログ（獲得の画面は挟まない）。」にする
- 未決事項の「育成アイテムの獲得の見せ方(PRD-10。得方は抽選に決めた: produce.md 3.7)、」を消す

**`systems/produce.md`**

- 「決まっていること」の節の「上級の次にドリンク・育成アイテムを作る(3.6・3.7)[決定。2026-12-19。ユーザーの判断]」の後に「。実装済み」を足す
- 3.6 と 3.7 の「MVP では作らない。上級の次に作る [決定。2026-12-19。ユーザーの判断]。」を「MVP の後に作った [決定。2026-12-19。ユーザーの判断。実装済み]。」にする
- 9章の PRD-10 の「次点(上級の次に作る。2026-12-19)」を「次点(実装済み。直した日)」にする
- ほかの「作った後は」「MVP では使わない」は、条件を書いた文なので直さない（idol-support.md も同じ）

**`systems/lesson-card.md`** 実装メモ: 「2026-12-24: ドリンクと育成アイテムを実装した（…）。クライアントの画面はまだ」の「クライアントの画面はまだ」を次にする

```markdown
クライアントの画面は[次の計画](../../plans/2026-12-24-drink-item-client.md)で作った
```

## 4. タスク

どのタスクも、終わりに 5.1 の行を回す。ビルドとテストが通る状態で終える。

### タスク 1. 応答の写しと、ドリンクを捨てる操作

- 触るファイル: 2章のタスク 1 の行。参照: 3.1・3.2・3.9
- 手順: ① 3.1 のとおり 2 つの型と `ProduceMapper` に足す ② 3.2 のとおり `DiscardDrinkAsync` を 3 か所に足す ③ 3.9 の「タスク 1」の組み立てを直す ④ 5.2 のタスク 1 のテストを足す
- 境界: 応答の配列が `null` なら空のリストにする（今の `ToList` のまま）

### タスク 2. 支給・試験結果・一覧

- 触るファイル: 2章のタスク 2 の行。参照: 3.3・3.4・3.8・3.9
- 手順: ① 3.3 の 2 つの DtoFactory を作って登録する ② 3.4 のとおり 3 つのファイルを直す ③ 3.9 の「タスク 2」の組み立てと `RetryConfirm` を直す ④ 5.2 のタスク 2 のテストを足す
- 境界: 前の状態が `null` なら、入手の文を出さない。`Succeeded` 以外では出さない

### タスク 3. ドリンクの整理のモーダル

- 触るファイル: 2章のタスク 3 の行。参照: 3.5・3.7 の `ScreenProbe` と `DrinkOrganizeScreenTests`・3.8
- 手順: ① 3.5 の 5 つの C# と生成クラスを作る ② 3.5 の「文字の枠の高さ」を直す ③ `ProduceFlow` に足して登録する ④ `unity recompile` のあと `BuildAll` を回す ⑤ 下の「生成の後片付け」をする。残すのは `DrinkOrganizeModal`・`CardOfferModal`・`DeckListModal`・`SkillCardRow` と `Screens.asset` ⑥ `ScreenProbe` へ移し、テストを足す
- 境界: 通信の失敗（`Failed`）ではモーダルを開いたままにする。`Rejected` は `ProduceFlow` が知らせる

**生成の後片付け**（タスク 3・4・5 と、受け入れの後）: `git status -s` を見て、残すもの以外の差分を `git restore` で戻す。タスク 5 で残すのは `ProduceDrinkTests.cs` と `.meta` だけ。受け入れの後は何も残さない。戻すのは自分の作業で出た差分だけ。未追跡の `client/uta/.vsconfig` と `resource/` には触らない。試作では、次の差分が出た。

- `client/uta/Assets/Fonts/NotoSansJP/`（毎回。PlayMode のテストの後も出る）
- 触っていない Prefab（`OwnedPage`・`FormationSlotRow`・`FormationPage`・`GachaResultModal`・`HomePage`・`ExamResultPage`）。回ごとに変わる
- `client/uta/ProjectSettings/ProjectSettings.asset`。Editor が Android の `scriptingDefineSymbols` を足す

### タスク 4. レッスン・試験の画面

- 触るファイル: 2章のタスク 4 の行。参照: 3.6・3.9
- 手順: ① 3.6 のとおり C# を直す ② `LessonPageBuilder` を直し、`BuildAll` を回す ③ タスク 3 の「生成の後片付け」をする。残すのは `LessonPage` だけ ④ 3.9 の `ProducePrefabTests` の 3 行を直す ⑤ テストを足す
- 境界: ドリンクが 0 個か、局面が `Lesson`・`Exam` でなければ、ボタンを押せない。ダイアログが押されずに消えたら（-1）何もしない。ドリンクでレッスンが終わったら、スキルカードと同じ「レッスン終了」へ進む

### タスク 5. 通信を通すテスト

- 触るファイル: `ProduceDrinkTests.cs`。参照: 3.7
- 手順: 3.7 の全文を書き、ローカルのサーバーを上げて回す
- 境界: レッスンの報酬でドリンクが増えることがある（引きしだい）。テストは「押す前の数から 1 減る」だけを見る

### タスク 6. wiki

- 触るファイル: 3.10 に挙げたページ（0.4 のほかのページは、計画のコミットで直し終えている）。参照: 3.10・7章（実装メモに書く件数とズレ）
- 手順: 3.10 のとおり直す。`updated:` を直した日にする。[決定] の印は 3.10 の文面のとおりに付ける

## 5. 動作検証

### 5.1 タスクごとの確かめ方

コマンドの全文と回す順は、[unity7-evaluation.md](../wiki/architecture/unity7-evaluation.md) 4章。`client/uta` で、Editor を開いたまま回す。始める前は EditMode 629 件・PlayMode 4 件。

| タスク | コマンド | 期待する結果 |
|---|---|---|
| 1 | `unity recompile --format json`、EditMode の全件 | エラー 0。失敗 0、633 件 |
| 2 | 同上 | エラー 0。失敗 0、651 件 |
| 3 | 同上と、`unity command eval 'return Uta.Client.Editor.Prefabs.PrefabBuildCommands.BuildAll();'`、PlayMode の `Smoke` | `built 36`。EditMode は失敗 0、663 件。`Smoke` は失敗 0、3 件 |
| 4 | `unity recompile --format json`、上の `BuildAll`、EditMode の全件、ローカルのサーバーを上げて PlayMode の全件 | `built 36`。EditMode は失敗 0、676 件。PlayMode は失敗 0、5 件 |
| 5 | ローカルのサーバーを上げて（4章の「ローカルのサーバーの上げ下げ」）、PlayMode の全件 | 失敗 0、6 件。`ShortestScenario_SkipOnly_ReachesResultThenHome` と `Beginner_SuppliedDrinks_AreUsedThenDiscarded` を含む |
| 6 | `python -I .claude/skills/linting-wiki/lint_wiki.py`（リポジトリのルートで） | エラー 0（終了コード 0） |

`unity recompile` の途中で Editor が落ちることがある（5.4）。`unity status` に出なければ、`unity open .` で開き直し、止まった所から回す。

### 5.2 足すテストケース

**タスク 1（4 件）**

| テスト | 入力 | 期待 |
|---|---|---|
| `ProduceMapperTests.ToStateResult_MapsDrinksAndItems` | `StateResponse(drinks: {3, 1}, pendingDrinkId: 4, produceItems: {301, 2})` | `Drinks` {3, 1}、`PendingDrinkId` 4、`ProduceItems` {301, 2} |
| `ProduceMapperTests.ToStateResult_MapsItemRemainingCounts` | `LessonDto` の末尾が {1, -1} | `Lesson.ProduceItemRemainingCounts` が {1, -1} |
| `ProduceMapperTests.ToStateResult_NullDrinksAndItems_BecomeEmpty` | 3 つの配列が `null` | 3 つとも空 |
| `ProduceUseCaseTests.DiscardDrink_MapsToService` | `StartSession(5)`、`DiscardDrinkAsync(3)` | 記録が `DiscardDrink:5,3`、`Succeeded` |

**タスク 2（18 件）**

| テスト | 入力 | 期待 |
|---|---|---|
| `DrinkDtoFactoryTests.Create_ReturnsNamePlanDescription` | ID 2 | `理論ドリンク`・`理論`・`理論の説明` |
| `….GainedText_Added_ReturnsLast` | {2} → {2, 1} | `ドリンク「テストドリンク」を獲得\nドリンクの説明` |
| `….GainedText_Pending_ReturnsPending` | {1, 1, 1} → 同じ・4 つ目 2 | `ドリンク「理論ドリンク」を獲得\n理論の説明` |
| `….GainedText_SameCount_ReturnsEmpty` | {1} → {1} | `""` |
| `….GainedText_UsedAndGained_ReturnsLast` | {1} → {2}、`usedDrink: true` | `理論ドリンク` の文 |
| `….GainedText_NullBefore_ReturnsEmpty` | `null` → {1} | `""` |
| `ProduceItemDtoFactoryTests.CreateSection_InLesson_ShowsRemaining` | {1, 2}、残り {2, -1} | 見出し `育成アイテム 2 個`、行 `テストアイテム　残り 2 回\nアイテムの説明`・`常駐アイテム　回数制限なし\n常駐の説明` |
| `….CreateSection_None_ReturnsNull` | {} | `null` |
| `….GainedText_Added_ReturnsLast` | {1} → {1, 2} | `育成アイテム「常駐アイテム」を獲得\n常駐の説明` |
| `….GainedText_SameOrNull_ReturnsEmpty` | {1} → {1}、`null` → {1} | どちらも `""` |
| `….TriggeredText_Decreased_ReturnsName` | {1, 2}、残り {2, -1} → {1, -1} | `テストアイテム` |
| `….TriggeredText_NoDecrease_ReturnsEmpty` | 残り {2} → {2} | `""` |
| `….TriggeredText_NoLesson_ReturnsEmpty` | 後の `Lesson` が `null` | `""` |
| `SupplyPresenterTests.Receive_DrinkGained_ShowsInfoThenHandlesStep` | {} → {1}、`Succeeded` | `ChooseWeekAction:3,-1,Nothing` → `Info:ドリンク「テストドリンク」を獲得\nドリンクの説明` → `Flow.HandleStep:Succeeded` |
| `SupplyPresenterTests.Receive_Recovered_DoesNotShowDrink` | {} → {1}、`Recovered` | `Info:` が無い |
| `ExamResultPresenterTests.Next_DeclinesRetry_ShowsGainedItem` | 再挑戦が残る合格。応答で {1} → {1, 2} | `DecideExamRetry:False` → `Info:育成アイテム「常駐アイテム」を獲得\n常駐の説明` → `Flow.HandleStep:Succeeded` |
| `ExamResultPresenterTests.Next_NoRetry_ShowsGainedItem` | 前の状態 {1}、今の状態（`WeekSelect`・試験結果あり）{1, 2} | `MarkExamResultShown` → `Info:…` → `Flow.ShowCurrent` |
| `DeckListDtoFactoryTests.Create_WithItems_PutsItemsFirst` | {1}、残り {2} | 区分が 5 つ。先頭の見出しが `育成アイテム 1 個`、2 つ目が `手札 …` |

**タスク 3（EditMode 12 件、PlayMode 1 件）**

| テスト | 期待 |
|---|---|
| `DrinkOrganizeDtoFactoryTests.Create_FourDrinks_PendingIsLast` | {1, 2, 1} と 4 つ目 2 で 4 行。最後の名前が `理論ドリンク（今回の獲得）` |
| `….Create_Null_Throws` | `ArgumentNullException` |
| `….DiscardConfirmText_ReturnsName` | `テストドリンク を捨てます。よろしいですか？` |
| `DrinkOrganizePresenterTests.Initialize_SetsDto` | 偽の View に 4 行が渡る |
| `….Discard_Confirmed_CallsThenHandlesStep` | 枠 3 で `Confirm:…` → `DiscardDrink:3` → `Flow.HandleStep:Succeeded` |
| `….Discard_Declined_DoesNothing` | `DiscardDrink:` が無い |
| `….Discard_OutOfRange_DoesNothing` | 枠 -1 と 4 で、記録が増えない |
| `….Discard_Exception_ShowsError` | `Info:エラーが発生しました: …`。`Flow.` が無い（書き方は `SupplyPresenterTests.Receive_Exception_ShowsError`） |
| `….Dispose_Unsubscribes` | 破棄の後にイベントを出しても、記録が増えない |
| `ProduceFlowTests.ShowCurrent_DrinkOrganize_PushesModal` | 最後の記録が `PushModal:DrinkOrganizePresenter` |
| `ProducePrefabTests.DrinkOrganizeModal_FieldsPointToChildren` | `drinkList` → `Panel/DrinkList` |
| `ProducePrefabTests.EllipsisLabels_AreTallerThanOneLine` | `Screens` と `Rows` の Prefab で、`Ellipsis` の文字の `LayoutElement.preferredHeight` が 1 行の高さ以上。対象は `GetComponentsInChildren<TMP_Text>(true)` のうち `overflowMode == TextOverflowModes.Ellipsis` のもの。1 行の高さは `faceInfo` の `lineHeight / pointSize * scale` × `fontSize`。`LayoutElement` が無いか、高さが 0 以下なら見ない |
| `DrinkOrganizeScreenTests.DrinkOrganize_ShowsFourDrinks`（PlayMode・Smoke） | 3.7 |

`ProducePrefabTests` の既存の表にも行を足す（期待値の追加。書き換えではない）。`Screens` に `(DrinkOrganizeModalPath, typeof(DrinkOrganizeModal))`、`NamedChildren` に `Panel/TitleText`・`Panel/NoteText`・`Panel/DrinkList`、`RowPrefabFields_ReferencePartAssets` に `drinkRowPrefab` → `SkillCardRowPath`、`RuntimeLists_AreEmpty` に `Panel/DrinkList`。

**タスク 4（13 件）**

| テスト | 入力 | 期待 |
|---|---|---|
| `LessonDtoFactoryTests.Create_Drinks_LabelAndEnabled` | {1, 2} | `ドリンク 2 / 3`、有効 |
| `….Create_DrinksInExam_Enabled` | 試験で {1} | 有効 |
| `….Create_NoDrinks_Disabled` | {} | `ドリンク 0 / 3`、無効 |
| `….Create_DrinksInOtherPhase_Disabled` | 局面 `ExamResult`、`Lesson` あり、{1} | 無効 |
| `….ChooseDrink_TextAndLabels` | {1, 2} | 文 `どのドリンクにしますか？\nテストドリンク: ドリンクの説明\n理論ドリンク: 理論の説明`、ボタン `テストドリンク`・`理論ドリンク`・`やめる` |
| `….StepResultText_ActionDiffAndTriggered` | 獲得 +10、持っている育成アイテム {1}、残り {2} → {1}、`「テストドリンク」を使用` | `「テストドリンク」を使用　獲得 +10　発動 テストアイテム` |
| `….LessonEndText_DrinkGained_AppendsLine` | {} → {1}、ほかの差なし | `レッスン終了\n\nドリンク「テストドリンク」を獲得\nドリンクの説明` |
| `LessonPresenterTests.Drinks_Use_CallsAndShowsResult` | 選択 0 → 0、獲得 +10 | `Choose:` 2 回 → `UseDrink:0` → `Set:…` → `SetLastResult:「テストドリンク」を使用　獲得 +10` |
| `….Drinks_Discard_ConfirmsAndShowsResult` | {2, 1}、選択 1 → 1 | `Confirm:テストドリンク を捨てます。よろしいですか？` → `DiscardDrink:1` → `Set:…` → `SetLastResult:「テストドリンク」を捨てた` |
| `….Drinks_None_DoesNothing` | {} | 記録が増えない |
| `….Drinks_Cancelled_DoesNothing` | 選択 -1、「やめる」、0 → 2 の 3 回 | `UseDrink:`・`DiscardDrink:` が無い |
| `….Drinks_UseRejected_ShowsInfoAndRefreshes` | `Rejected` | `Info:そのドリンクは使えません。` → `Set:…` |
| `….Drinks_UseEndsLesson_ShowsRewardDrink` | {1} → レッスンが終わり {2} | `Info:` の文に `ドリンク「理論ドリンク」を獲得` を含み、`Flow.HandleStep:Succeeded` で終わる |

**タスク 5（PlayMode 1 件）**: `ProduceDrinkTests.Beginner_SuppliedDrinks_AreUsedThenDiscarded`（3.7）。

### 5.3 受け入れ

1. 進行役が 0.1 を回す。EditMode 676 件、PlayMode 6 件
2. ユーザーに頼む手動の確かめ。結果が来るまで、PR の「未検証」に書く
    - ローカルのサーバーを上げて Play する。初級を始め、週 2 で「支給」→「受け取る」を押す。ドリンクのダイアログが出る
    - 週 3 のレッスンで「ドリンク 1 / 3」を押す。使うと「直前の結果」の行に出る
    - 使わずに「支給」とレッスンのクリアを続け、ドリンクを 3 つ持って 4 つ目を得る。レッスンの報酬は抽選なので、届かない回もある。「ドリンクを1つ捨てる」のモーダルで 1 つ捨てると、次の画面へ進む
    - 中間試験に合格して「次へ」を押す。育成アイテムの獲得のダイアログが出る。次のレッスンで山札のボタンを押すと、一覧の先頭に育成アイテムが出る
3. コードレビューは、1 が通ってから出す

### 5.4 試作で確かめたこと（2026-12-25）

- **通った**: タスク 1〜5 のコードを順に当てた。`unity recompile` はエラー 0。EditMode は 633 → 651 → 662 → 675 件で、どれも失敗 0。最後に「文字の枠の高さ」とそのテストを足して 676 件、失敗 0。PlayMode は 6 件、失敗 0。`BuildAll` は `built 36`
    - 5.1 のタスク 3 の 663 件は計算（662 + 高さのテスト 1）。試作では、高さのテストをタスク 4 の後に足した
    - `EllipsisLabels_AreTallerThanOneLine` は、Prefab を作り直す前に落ち（80 < 81.1）、作り直した後に通った
- **画像で見た**（1080×1920。名前と説明が長いものを入れた）: レッスン（試験）の画面、ドリンクを選ぶダイアログ、使う・捨てるのダイアログ、一覧のモーダル、整理のモーダルと確認、育成アイテムの獲得のダイアログ。手札 3 枚が見え、`山札 11　捨札 11　除外 10` と `ドリンク 3 / 3` も切れない。日本語は豆腐にならない
- **末尾が「…」になる場合がある**: 「直前の結果」の行は、画像では「「グレープフルーツジュース」を使用　スコア +120　体力 +6　元気…」で切れた。名前の長いドリンクで差が 3 つ以上出ると、後ろが切れる。ドリンクは今のマスタでは差が 1〜2 つなので収まる見込み
- **Editor が 2 回落ちた**（1 回目は試作の途中、2 回目は試作を戻した後の再コンパイル）。2 回とも、記録に `Unity.AI.Assistant.Editor` の `RelayService` があった。開き直すと続けられた
- **未検証**: 局面 `DrinkOrganize` で実際に捨てる通信（3.7 の最後）、実機と 9:16 以外の画面、IL2CPP、タスク 6 の wiki

## 6. 未決事項

なし。

## 7. 実装メモ

| タスク | コミット | 確かめ | ズレ・確認できていないこと |
|---|---|---|---|
| 1. 応答の写しと捨てる操作 | 410c6ee | `unity recompile` エラー 0。EditMode 633 件、失敗 0 | ズレなし |
| 2. 支給・試験結果・一覧 | 63afe25 | `unity recompile` エラー 0。EditMode 651 件、失敗 0 | ズレなし |
| 3. ドリンクの整理のモーダル | b3a418e・8c33e3f | `unity recompile` エラー 0。`BuildAll` は `built 36`。EditMode 663 件、失敗 0。PlayMode の `Smoke` 3 件、失敗 0 | ズレなし。`Smoke` の 1 回目は、スクリプトの再読み込みと重なって始まらなかった。回し直して通った |
| 4. レッスン・試験の画面 | 758adb2 | `unity recompile` エラー 0。`BuildAll` は `built 36`。EditMode 676 件、失敗 0。PlayMode の全件 5 件、失敗 0 | ズレなし。EditMode の直後の PlayMode は、結果のファイルができないことがあった。回し直して通った |
| 5. 通信を通すテスト | 9943417 | `unity recompile` エラー 0。PlayMode の全件 6 件、失敗 0（2 回） | ズレなし。再コンパイルやスクリプトの再読み込み、EditMode の全件の直後に、PlayMode の結果のファイルができないことが、タスク 3〜5 で 1 回ずつあった。ログではテストは最後まで進んでいた。原因は分かっていない。結果が出なかった回の合否は数えていない |
| 6. wiki | b5b1add | `lint_wiki.py` エラー 0、警告 0 | ズレなし |
| 受け入れ（1 回目） | | `unity recompile` エラー 0、`BuildAll` は `built 36` で差分なし、EditMode 676 件・PlayMode 6 件、失敗 0 | 5.3 の 2（手動の確かめ）は未確認 |
| コードレビュー（client、1 回目） | | Critical 0・Important 0・Minor 6。マージしてよい | 下の Minor を残した |

コードレビューの Minor（直していない。1 つ目から順に M1〜M6）:

- `LessonPresenterTests` の `RaiseDrinksClicked()` をどのテストも呼んでいない。破棄の後にドリンクのボタンのイベントを受けないことを、EditMode で確かめていない
- 「 を捨てます。よろしいですか？」の文が、`LessonPresenter` と `DrinkOrganizeDtoFactory` の 2 か所にある
- 整理のモーダルの「持てるのは 3 つまでです」は、`ProduceRules.DrinkLimit` を使わない固定の文。上限を 4 以上にすると、`ChooseAsync` のボタンの上限（4 つ）も超える
- 一覧のモーダルの見出し（「山札・捨札・除外」）とボタンから、育成アイテムがあると分からない。文言はユーザーの判断が要る
- `SkillCardRowView`・`SkillCardRowBuilder` のコメントの「手札・獲得の選択肢で共有」に、ドリンクの整理が入っていない
- 「直前の結果」の行が長いと、最後に付く育成アイテムの発動から切れる（`screen-design.md` の実装メモにも書いた）
