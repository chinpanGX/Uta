---
title: 実装計画: ドリンク・育成アイテム 2/3 プロデュースのエンジンとサーバー
status: done
updated: 2026-12-24
spec: ../wiki/systems/produce.md, ../wiki/systems/lesson-card.md
---

# 実装計画: ドリンク・育成アイテム 2/3 プロデュースのエンジンとサーバー

プロデュースのエンジンとサーバーで、ドリンクの入手・使用・整理と、育成アイテムの入手・発動を動かす。仕様は [produce.md](../wiki/systems/produce.md) 3.6・3.7、作り方は [lesson-phases.md](../wiki/architecture/lesson-phases.md) 6.2 の「保存」・6.3・6.4。1 本目は [2026-12-24-drink-item-domain.md](2026-12-24-drink-item-domain.md)。

## この計画で決めたこと

1. **3 本に分けた 2 本目。** この計画が終わると、ゲームの挙動が変わる。画面は 3 本目で作る
2. **保存の形 → 育成アイテム → DTO と RPC → ドリンク、の順に作る。** 保存を先に作るのは、状態に足した項目が保存で落ちる時間を作らないため。DTO と RPC をドリンクより先に作るのは、結合テストの `ProduceDriver` が局面 `DrinkOrganize` を進めるのに `DiscardDrinkAsync` を使うため。全部を 1 つの PR に入れる
3. **`LessonSnapshot` に育成アイテムを足す**（1 本目の申し送り）。今の `LessonSnapshot.From` は、育成アイテムをエラーなしで落とす。タスク 1 で直し、育成アイテムを渡し始めるのはタスク 2 にする
4. **マスタの `LimitPerLesson` の 0 は、`LessonItem` を作るときに -1（`PersistentEffect.Unlimited`）へ変える**（1 本目の申し送り）。`LessonItem` の 0 は「使い切った」なので、そのまま渡すと発動しない。変えるのは `ProduceEngine.CreateLessonItems` の 1 か所だけ
5. **`StateVersion` を 1 → 2、`RuleVersion` を 4 → 5 に上げる。** どちらもタスク 1 で上げる。進行中のセッションは、今までと同じく破棄する。移行はしない
6. **テストの自動操作は、局面 `DrinkOrganize` で枠 0 を捨てる。** `ProduceDriver` はタスク 3、`ProduceBot` はタスク 4 で直す。`ProduceBot.Next` に、ドリンクを使うかの省略できる引数 `useDrinks`（既定は `false`）を足す。既定では、今のテストの操作列が変わらない
7. **クリア報酬の率は、0 でも 10000 でも 1 回引いて判定する。** 率の値を変えても、後の抽選が引く順番は変わらない
8. **`DrawOffer` は、選択肢を引いて状態に置くだけにする。** 次の局面は `ProceedAfterRewards` が決める。支給・授業・レッスンの後・ドリンクの整理の後が、これを呼ぶ
9. **要求の型は `DiscardDrinkRequest`（`OperationNumber`・`SlotIndex`）。** RPC の名前から `Async` を除いて `Request` を付ける規則による
10. **1 本目のコードレビューで見つかったテストの不足を、タスク 4 で埋める。** `Plan` が `Nothing`、`LimitPerLesson` が負、発動条件が不正、カードを引く効果を持つドリンクと育成アイテムの再生、サーバーで読んだ定義の中身
11. **この計画のコードと件数は、2026-12-24 に `main`（da5b065）へ試しに当てて確かめた。** タスク 1〜5 のどの切れ目でも、ビルドは警告 0、`Uta.Shared.Domain.Tests` と `Uta.Server.Tests`（Docker の結合テストを含む）は失敗 0。タスク 4 の時点で、`unity recompile` はエラー 0、EditMode は 629 件・失敗 0。PlayMode と IL2CPP は回していない。試したコードは戻した
12. **既存のテストの期待値は、次の 2 行だけを書き換える**（2026-12-24。ユーザーの判断）。`ProduceStartTests.Start_InitialHoldings_ReturnsWeekSelect` の `state_version` を 1 → 2、`rule_version` を 4 → 5 にする。ほかの期待値を変える必要が出たら、止まって確認する
    - `ProduceEngineLessonTests.Lesson_Command_UseDrink_Rejected`、`ProduceEngineWeekTests.Choose_UnsupportedKind_Rejected` の `DiscardDrink` の行、`ProduceOperationTests.ExecuteLessonAction_UseDrink_InvalidArgument` は、期待値が変わらない。どれもドリンクを持たない状態で枠 0 を指すので、枠番号が範囲の外として同じ拒否が返る
    - 呼び出しの形だけを直すもの: `ProduceSnapshotTests`・`ProduceStateSerializerTests`（渡すカタログを `ProduceCatalog` にする。`ProduceSnapshotTests` は `CardId` を `OriginId` にする）、`ProduceMapperTests` と偽の `TestProduce`・`FakeProduceService`（DTO の引数と `DiscardDrinkAsync` を足す）
13. **`EffectGroupBuilder` を `EffectGroupFactory` に改名する。** [naming.md](../wiki/architecture/naming.md) 7章の「組み立て = `<名詞>Factory`」に合わせる（タスク 5）
14. **`ProduceStateResponse` の新しい 3 項目をキー 18〜20 に入れ、`Common` を 18 → 21 に動かす**（2026-12-24。ユーザーの判断）。`Common` はコンストラクターの引数に無いので、その後ろに引数を足すとビルドが `MsgPack007` で落ちる。lesson-phases.md 6.4 の「どれもキーの末尾に足す」も直す（3.12）
15. **プロデュースが終わったとき、残ったドリンクを状態から消さない**（2026-12-24。ユーザーの判断）。最後の所持を、保存した状態から調べられるようにするため。次のプロデュースには持ち越さない。終わったときの応答の `DrinkMasterIds` にも残るので、3 本目の結果の画面では並べない。produce.md 3.6 の「残ったドリンクは無くなる」も、この判断に合わせて直す（3.12）
16. **この計画と実装を 1 つの PR にする**（2026-12-24。ユーザーの判断）。ブランチは `claude/drink-item-produce`。計画が `main` にないので `gate` は不合格になる。lesson-card.md と produce.md（ゲームの仕様）も直すので `needs-human` も付く。自動マージは予約しない。ユーザーが確かめてマージする
17. **3 本目が入るまで、クライアントは局面 `DrinkOrganize` で先へ進めない。** 「この局面の画面は準備中です」と出て、ホームへ戻る。ドリンクを 3 つ持って 4 つ目を得ると起きる。lesson-phases.md 6.6 のとおりで、対応は足さない。ドリンクの入手と育成アイテムの発動も、3 本目まで画面に出ない。screen-design.md の「支給は値が変わらないので結果を出さない」（2 か所）は 3 本目で直す
18. **3章の差分は `git diff` の形で書く。** `#` の行はファイルのパス。行番号は、前のタスクまでを当てた後のもの。文脈が合わなければ、行番号ではなく前後の行で場所を決める。`.cs` の 1 行目にある BOM は、差分に書いていない
19. **レビューの後に、`ExamBackup.Drinks` の復元の検査とそのテストを足した**（3.1 の `ProduceSnapshot.cs` と 3.3）。足した後のタスク 1 を試しに当て、ビルドの警告 0、`Uta.Shared.Domain.Tests` 573 件、`Uta.Server.Tests` 328 件の通過を確かめた。タスク 2 以降は、足した後には回し直していない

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
shared/Uta.Shared.Domain/Produce/**
shared/Uta.Shared.Domain/Lesson/CardCatalog.cs
shared/Uta.Shared.Domain/Lesson/EffectGroupBuilder.cs
shared/Uta.Shared.Domain/Lesson/EffectGroupBuilder.cs.meta
shared/Uta.Shared.Domain/Lesson/EffectGroupFactory.cs
shared/Uta.Shared.Domain/Lesson/EffectGroupFactory.cs.meta
shared/Uta.Shared.Domain.Tests/Produce/**
shared/Uta.Shared.Contracts/Produce/**
server/Uta.Server/Api/**
server/Uta.Server/Application/Produce/**
server/Uta.Server/Infrastructure/Produce/**
server/Uta.Server.Tests/**
client/uta/Assets/Tests/EditMode/ProduceMapperTests.cs
client/uta/Assets/Tests/EditMode/Fakes/**
```

### 0.3 止まる条件

`lesson-card.md` と `produce.md` を直すので、PR は必ず人に返る（決めたこと 16）。それ以外の条件は次のとおり。

```gate-stop
- 仕様・ADR と食い違った、仕様に書いていない挙動を決める必要が出た
- テストを消す・緩める・スキップする、許容値を緩めたくなった
- 決めたこと 12 の 2 行のほかに、既存のテストの期待値を変える必要が出た
- 変更してよい範囲（0.2。この計画のファイルと 0.4 のページは含む）の外を変える必要が出た
- 受け入れ条件（0.1）が、直しても通らない
```

### 0.4 wiki・ADR の更新対象

```gate-wiki
uta_docs/wiki/systems/lesson-card.md
uta_docs/wiki/systems/produce.md
uta_docs/wiki/architecture/lesson-phases.md
uta_docs/wiki/architecture/lesson-domain-types.md
uta_docs/wiki/architecture/produce-domain.md
uta_docs/wiki/architecture/api-design.md
uta_docs/wiki/architecture/server/produce-server.md
```

## 1. 目的と前提

1 本目で足したマスタ・定義・レッスンの処理を、プロデュースの進行から使えるようにし、サーバーで保存して RPC で操作できるようにする。

- 関係する ADR: [0008](../wiki/decisions/0008-shared-domain-and-onion.md)（Shared.Domain。クライアントはシードを持たない）
- `shared/`・`client/` の C# は C# 9 の範囲で書く。`server/` は C# 14 でよい。`.cs` は BOM 付き UTF-8・LF
- 値が変わる static を持たない
- 範囲外: クライアントの画面と、`ProduceMapper`・`ProduceStateResult` に新しい項目を写すこと（3 本目）。相談・おでかけでの入手。ドリンクとアイテムのマスタの値の変更

## 2. 触るファイル

| 操作 | パス | 中身 | タスク |
|---|---|---|---|
| 変更 | `shared/Uta.Shared.Domain/Produce/` の `LessonSnapshot.cs`・`ProduceCommand.cs`・`ProduceEngine.cs`・`ProduceEnums.cs`・`ProduceRules.cs`・`ProduceSnapshot.cs`・`ProduceState.cs`・`ProduceStateComparer.cs` | 3.1 | 1 |
| 変更 | `server/Uta.Server/Application/Produce/` の `ProduceOperationUseCase.cs`・`ProduceVersions.cs`・`StartProduceUseCase.cs`、`server/Uta.Server/Infrastructure/Produce/` の `ProduceStateBlobs.cs`・`ProduceStateSerializer.cs` | 3.2 | 1 |
| 変更 | `shared/Uta.Shared.Domain.Tests/Produce/ProduceSnapshotTests.cs`、`server/Uta.Server.Tests/Infrastructure/ProduceStateSerializerTests.cs`、`server/Uta.Server.Tests/Integration/ProduceStartTests.cs` | 3.3 | 1 |
| 変更 | `shared/Uta.Shared.Domain/Produce/ProduceEngine.cs` | 3.4 | 2 |
| 作成 | `shared/Uta.Shared.Domain.Tests/Produce/ProduceEngineItemTests.cs` | 3.5 | 2 |
| 作成 | `shared/Uta.Shared.Contracts/Produce/DiscardDrinkRequest.cs` | 3.6 | 3 |
| 変更 | `shared/Uta.Shared.Contracts/Produce/` の `IProduceService.cs`・`LessonDto.cs`・`ProduceStateResponse.cs`、`server/Uta.Server/Api/` の `ProduceResponseMapper.cs`・`ProduceService.cs` | 3.6 | 3 |
| 作成 | `server/Uta.Server.Tests/Api/ProduceResponseMapperTests.cs` | 3.7 | 3 |
| 変更 | `server/Uta.Server.Tests/Integration/Support/ProduceDriver.cs`、`client/uta/Assets/Tests/EditMode/` の `ProduceMapperTests.cs`・`Fakes/FakeProduceService.cs`・`Fakes/TestProduce.cs` | 3.7 | 3 |
| 変更 | `shared/Uta.Shared.Domain/Produce/ProduceEngine.cs` | 3.8 | 4 |
| 変更 | `shared/Uta.Shared.Domain.Tests/Produce/` の `ProduceBot.cs`・`ProduceCatalogTests.cs`・`ProduceReplayTests.cs`・`ProduceSnapshotTests.cs`、`server/Uta.Server.Tests/` の `Integration/ProduceOperationTests.cs`・`MasterData/ProduceCatalogFactoryTests.cs` | 3.9 | 4 |
| 作成 | `shared/Uta.Shared.Domain.Tests/Produce/ProduceEngineDrinkTests.cs` | 3.10 | 4 |
| 改名 | `shared/Uta.Shared.Domain/Lesson/EffectGroupBuilder.cs` → `EffectGroupFactory.cs`（`.meta` も） | 3.11 | 5 |
| 変更 | `shared/Uta.Shared.Domain/Lesson/CardCatalog.cs`、`shared/Uta.Shared.Domain/Produce/ProduceCatalog.cs` | 3.11 | 5 |
| 作成（生成） | `shared/Uta.Shared.Contracts/Produce/DiscardDrinkRequest.cs.meta` | Unity が作る | 6 |
| 変更 | 0.4 の wiki 7 ページ | 3.12 | 6 |

## 3. 型とシグネチャ

差分は `git diff` の形で書く。`#` の行はファイルのパス、`-` は消す行、`+` は足す行。行番号は、前のタスクまでを当てた後のもの。

### 3.1 状態と保存用の写し（`Uta.Shared.Domain`）

- 足す enum の値: `ProducePhase.DrinkOrganize = 7`、`PersistentOriginKind { Nothing = 0, Card = 1, Drink = 2 }`
- `ProduceState` に足す: `Drinks`（添字が枠番号）、`PendingDrinkId`（無ければ 0）、`ProduceItems`（入手順）
- 持続効果の由来は、参照の一致で探す。順はカードの面 → ドリンク。見つからなければ `InvalidOperationException`
- 復元のとき、カタログに無い ID（`ExamBackup.Drinks` を含む）・由来の種類が不正なら `ArgumentException`

```diff
# shared/Uta.Shared.Domain/Produce/LessonSnapshot.cs
@@ -21,13 +21,25 @@ namespace Uta.Shared.Domain.Produce
     }
 
-    /// <summary>持続効果の保存用の写し。中身は由来のカード定義の Effects[EffectIndex] から復元する。</summary>
+    /// <summary>育成アイテムの保存用の写し。中身は育成アイテムの定義から復元する。</summary>
+    public sealed class LessonItemSnapshot
+    {
+        public int ItemId { get; set; }
+
+        /// <summary>残り回数。-1 は無制限</summary>
+        public int RemainingCount { get; set; }
+    }
+
+    /// <summary>持続効果の保存用の写し。中身は由来の定義の Effects[EffectIndex] から復元する。</summary>
     public sealed class PersistentSnapshot
     {
-        public int CardId { get; set; }
+        public PersistentOriginKind OriginKind { get; set; }
+
+        /// <summary>由来がカードならカード ID、ドリンクならドリンク ID</summary>
+        public int OriginId { get; set; }
 
-        /// <summary>強化版の面か</summary>
+        /// <summary>強化版の面か。ドリンクでは偽</summary>
         public bool Enhanced { get; set; }
 
-        /// <summary>その面の Effects の中の位置</summary>
+        /// <summary>由来の Effects の中の位置</summary>
         public int EffectIndex { get; set; }
 
@@ -59,4 +71,5 @@ namespace Uta.Shared.Domain.Produce
         public PersistentSnapshot[] Persistents { get; set; } = new PersistentSnapshot[0];
         public int[] LessonEnhanced { get; set; } = new int[0];
+        public LessonItemSnapshot[] Items { get; set; } = new LessonItemSnapshot[0];
         public int Turn { get; set; }
         public LessonPhase Phase { get; set; }
@@ -69,7 +82,7 @@ namespace Uta.Shared.Domain.Produce
 
         /// <summary>
-        /// 状態から写しを作る。持続効果の由来は cards から見つける（cards は状態を動かしたエンジンのカタログと同じインスタンスであること）。
+        /// 状態から写しを作る。持続効果の由来は catalog から見つける（catalog は状態を動かしたエンジンのカタログと同じインスタンスであること）。
         /// </summary>
-        public static LessonSnapshot From(LessonState state, ICardCatalog cards)
+        public static LessonSnapshot From(LessonState state, ProduceCatalog catalog)
         {
             if (state == null)
@@ -78,7 +91,7 @@ namespace Uta.Shared.Domain.Produce
             }
 
-            if (cards == null)
+            if (catalog == null)
             {
-                throw new ArgumentNullException(nameof(cards));
+                throw new ArgumentNullException(nameof(catalog));
             }
 
@@ -150,5 +163,5 @@ namespace Uta.Shared.Domain.Produce
             {
                 var persistent = state.Persistents[i];
-                var snap = FindOrigin(cards, persistent);
+                var snap = FindOrigin(catalog, persistent);
                 snap.RemainingTurns = persistent.RemainingTurns;
                 snap.RemainingCount = persistent.RemainingCount;
@@ -159,13 +172,19 @@ namespace Uta.Shared.Domain.Produce
 
             snapshot.LessonEnhanced = CopyInts(state.LessonEnhanced);
+            snapshot.Items = new LessonItemSnapshot[state.Items.Count];
+            for (var i = 0; i < snapshot.Items.Length; i++)
+            {
+                snapshot.Items[i] = new LessonItemSnapshot { ItemId = state.Items[i].ItemId, RemainingCount = state.Items[i].RemainingCount };
+            }
+
             return snapshot;
         }
 
         /// <summary>写しから状態を作り直す。復元できない値は ArgumentException。</summary>
-        public LessonState ToState(ICardCatalog cards)
+        public LessonState ToState(ProduceCatalog catalog)
         {
-            if (cards == null)
+            if (catalog == null)
             {
-                throw new ArgumentNullException(nameof(cards));
+                throw new ArgumentNullException(nameof(catalog));
             }
 
@@ -182,7 +201,9 @@ namespace Uta.Shared.Domain.Produce
             RequireNotNull(Persistents, nameof(Persistents));
             RequireNotNull(LessonEnhanced, nameof(LessonEnhanced));
+            RequireNotNull(Items, nameof(Items));
             RequireNoNullElement(Deck, nameof(Deck));
             RequireNoNullElement(ParamBonuses, nameof(ParamBonuses));
             RequireNoNullElement(Persistents, nameof(Persistents));
+            RequireNoNullElement(Items, nameof(Items));
 
             if (StatusValues.Length != StatusSet.KindCount)
@@ -219,22 +240,11 @@ namespace Uta.Shared.Domain.Produce
             {
                 var p = Persistents[i];
-                if (!ContainsCardId(cards, p.CardId))
-                {
-                    throw new ArgumentException(nameof(Persistents) + ": 未知のカード ID " + p.CardId + " です。");
-                }
-
-                var def = cards.Get(p.CardId);
-                if (p.Enhanced && def.Enhanced == null)
-                {
-                    throw new ArgumentException(nameof(Persistents) + ": カード " + p.CardId + " に強化版の面がありません。");
-                }
-
-                var face = p.Enhanced ? def.Enhanced : def.Base;
-                if (p.EffectIndex < 0 || p.EffectIndex >= face.Effects.Count)
+                var effects = OriginEffects(catalog, p);
+                if (p.EffectIndex < 0 || p.EffectIndex >= effects.Count)
                 {
                     throw new ArgumentException(nameof(Persistents) + ": EffectIndex が範囲外です。");
                 }
 
-                var effect = face.Effects[p.EffectIndex];
+                var effect = effects[p.EffectIndex];
                 if (effect.Op != EffectOp.AddPersistent)
                 {
@@ -252,4 +262,11 @@ namespace Uta.Shared.Domain.Produce
             }
 
+            var items = new LessonItem[Items.Length];
+            for (var i = 0; i < items.Length; i++)
+            {
+                RequireId(catalog.ProduceItemIds, Items[i].ItemId, nameof(Items));
+                items[i] = CreateItem(catalog.GetProduceItem(Items[i].ItemId), Items[i].RemainingCount);
+            }
+
             return new LessonState(
                 setup,
@@ -268,10 +285,45 @@ namespace Uta.Shared.Domain.Produce
                 UsesLeft,
                 ParamGained,
-                NextGrantOrder);
+                NextGrantOrder,
+                items);
         }
 
-        private static bool ContainsCardId(ICardCatalog cards, int cardId)
+        internal static LessonItem CreateItem(ProduceItemDefinition item, int remainingCount)
+        {
+            return new LessonItem(item.ProduceItemId, item.Trigger, item.Conditions, item.Effects, remainingCount);
+        }
+
+        /// <summary>昇順の ids に id が無ければ ArgumentException。</summary>
+        internal static void RequireId(IReadOnlyList<int> ids, int id, string name)
+        {
+            if (!ContainsId(ids, id))
+            {
+                throw new ArgumentException(name + ": 未知の ID " + id + " です。");
+            }
+        }
+
+        private static IReadOnlyList<EffectDef> OriginEffects(ProduceCatalog catalog, PersistentSnapshot persistent)
+        {
+            switch (persistent.OriginKind)
+            {
+                case PersistentOriginKind.Card:
+                    RequireId(catalog.Cards.CardIds, persistent.OriginId, nameof(Persistents));
+                    var card = catalog.Cards.Get(persistent.OriginId);
+                    if (persistent.Enhanced && card.Enhanced == null)
+                    {
+                        throw new ArgumentException(nameof(Persistents) + ": カード " + persistent.OriginId + " に強化版の面がありません。");
+                    }
+
+                    return (persistent.Enhanced ? card.Enhanced : card.Base).Effects;
+                case PersistentOriginKind.Drink:
+                    RequireId(catalog.DrinkIds, persistent.OriginId, nameof(Persistents));
+                    return catalog.GetDrink(persistent.OriginId).Effects;
+                default:
+                    throw new ArgumentException(nameof(Persistents) + ": 由来の種類が不正です。");
+            }
+        }
+
+        private static bool ContainsId(IReadOnlyList<int> ids, int id)
         {
-            var ids = cards.CardIds;
             var low = 0;
             var high = ids.Count - 1;
@@ -279,10 +331,10 @@ namespace Uta.Shared.Domain.Produce
             {
                 var mid = low + (high - low) / 2;
-                if (ids[mid] == cardId)
+                if (ids[mid] == id)
                 {
                     return true;
                 }
 
-                if (ids[mid] < cardId)
+                if (ids[mid] < id)
                 {
                     low = mid + 1;
@@ -349,31 +401,46 @@ namespace Uta.Shared.Domain.Produce
         }
 
-        /// <summary>由来のカード・面・効果の位置だけを埋めた PersistentSnapshot を返す。</summary>
-        private static PersistentSnapshot FindOrigin(ICardCatalog cards, PersistentEffect persistent)
+        /// <summary>由来と効果の位置だけを埋めた PersistentSnapshot を返す。</summary>
+        private static PersistentSnapshot FindOrigin(ProduceCatalog catalog, PersistentEffect persistent)
         {
-            foreach (var id in cards.CardIds)
+            foreach (var id in catalog.Cards.CardIds)
             {
-                var def = cards.Get(id);
+                var card = catalog.Cards.Get(id);
                 for (var face = 0; face < 2; face++)
                 {
                     var enhanced = face == 1;
-                    var cardFace = enhanced ? def.Enhanced : def.Base;
-                    if (cardFace == null)
+                    var cardFace = enhanced ? card.Enhanced : card.Base;
+                    var index = cardFace == null ? -1 : FindEffectIndex(cardFace.Effects, persistent);
+                    if (index >= 0)
                     {
-                        continue;
+                        return new PersistentSnapshot { OriginKind = PersistentOriginKind.Card, OriginId = id, Enhanced = enhanced, EffectIndex = index };
                     }
+                }
+            }
 
-                    for (var i = 0; i < cardFace.Effects.Count; i++)
-                    {
-                        var effect = cardFace.Effects[i];
-                        if (effect.Op == EffectOp.AddPersistent && ReferenceEquals(effect.Children, persistent.Effects))
-                        {
-                            return new PersistentSnapshot { CardId = id, Enhanced = enhanced, EffectIndex = i };
-                        }
-                    }
+            foreach (var id in catalog.DrinkIds)
+            {
+                var index = FindEffectIndex(catalog.GetDrink(id).Effects, persistent);
+                if (index >= 0)
+                {
+                    return new PersistentSnapshot { OriginKind = PersistentOriginKind.Drink, OriginId = id, EffectIndex = index };
+                }
+            }
+
+            throw new InvalidOperationException("持続効果の由来が見つかりません。");
+        }
+
+        /// <summary>無ければ -1。</summary>
+        private static int FindEffectIndex(IReadOnlyList<EffectDef> effects, PersistentEffect persistent)
+        {
+            for (var i = 0; i < effects.Count; i++)
+            {
+                if (effects[i].Op == EffectOp.AddPersistent && ReferenceEquals(effects[i].Children, persistent.Effects))
+                {
+                    return i;
                 }
             }
 
-            throw new InvalidOperationException("持続効果の由来のカードが見つかりません。");
+            return -1;
         }
     }
# shared/Uta.Shared.Domain/Produce/ProduceCommand.cs
@@ -57,4 +57,10 @@ namespace Uta.Shared.Domain.Produce
         }
 
+        /// <summary>ドリンクを捨てる。DrinkOrganize の間は、ProduceRules.DrinkLimit が受け取ろうとしたドリンクを指す。</summary>
+        public static ProduceCommand DiscardDrink(int slotIndex)
+        {
+            return new ProduceCommand(OperationKind.DiscardDrink, slotIndex, 0, 0);
+        }
+
         public static ProduceCommand ExamRetry()
         {
# shared/Uta.Shared.Domain/Produce/ProduceEngine.cs
@@ -368,5 +368,5 @@ namespace Uta.Shared.Domain.Produce
                     state.Attempt = 0;
                     state.ClearClassOptionParams();
-                    state.ExamBackup = new ExamBackup(state.CopyParams(), state.Hp, state.Deck, state.NextInstanceId);
+                    state.ExamBackup = new ExamBackup(state.CopyParams(), state.Hp, state.Deck, state.NextInstanceId, state.Drinks);
                     StartExam(state, streams);
                     break;
# shared/Uta.Shared.Domain/Produce/ProduceEnums.cs
@@ -99,4 +99,7 @@
         ExamResult = 5,
         Finished = 6,
+
+        /// <summary>ドリンクの整理。4 つ目を得て、4 つから 1 つ捨てるまでの入力待ち</summary>
+        DrinkOrganize = 7,
     }
 
@@ -122,4 +125,12 @@
     }
 
+    /// <summary>持続効果の由来の種類（値を保存に使うので変えない）。</summary>
+    public enum PersistentOriginKind
+    {
+        Nothing = 0,
+        Card = 1,
+        Drink = 2,
+    }
+
     /// <summary>操作を受け付けたかどうか。</summary>
     public enum ProduceApplyResultKind
# shared/Uta.Shared.Domain/Produce/ProduceRules.cs
@@ -15,4 +15,7 @@ namespace Uta.Shared.Domain.Produce
         public const int OfferSlotCount = 3;
 
+        /// <summary>ドリンクの所持上限（produce.md 3.6）</summary>
+        public const int DrinkLimit = 3;
+
         /// <summary>休む（produce.md 3.3）</summary>
         public const int RestRecoverPercent = 70;
# shared/Uta.Shared.Domain/Produce/ProduceSnapshot.cs
@@ -30,4 +30,5 @@ namespace Uta.Shared.Domain.Produce
         public CardInstanceSnapshot[] Deck { get; set; } = new CardInstanceSnapshot[0];
         public int NextInstanceId { get; set; }
+        public int[] Drinks { get; set; } = new int[0];
     }
 
@@ -77,4 +78,7 @@ namespace Uta.Shared.Domain.Produce
         public int[] ClassOptionParams { get; set; } = new int[0];
         public int[] OfferCards { get; set; } = new int[0];
+        public int[] Drinks { get; set; } = new int[0];
+        public int PendingDrinkId { get; set; }
+        public int[] ProduceItems { get; set; } = new int[0];
         public LessonSnapshot Lesson { get; set; }
         public ExamBackupSnapshot ExamBackup { get; set; }
@@ -85,7 +89,7 @@ namespace Uta.Shared.Domain.Produce
 
         /// <summary>
-        /// 状態から写しを作る。cards は状態を動かしたエンジンの ProduceCatalog.Cards と同じインスタンスであること。
+        /// 状態から写しを作る。catalog は状態を動かしたエンジンの ProduceCatalog と同じインスタンスであること。
         /// </summary>
-        public static ProduceSnapshot From(ProduceState state, ICardCatalog cards)
+        public static ProduceSnapshot From(ProduceState state, ProduceCatalog catalog)
         {
             if (state == null)
@@ -94,7 +98,7 @@ namespace Uta.Shared.Domain.Produce
             }
 
-            if (cards == null)
+            if (catalog == null)
             {
-                throw new ArgumentNullException(nameof(cards));
+                throw new ArgumentNullException(nameof(catalog));
             }
 
@@ -116,4 +120,7 @@ namespace Uta.Shared.Domain.Produce
                 ClassOptionParams = LessonSnapshot.CopyInts(state.ClassOptionParams),
                 OfferCards = LessonSnapshot.CopyInts(state.OfferCards),
+                Drinks = LessonSnapshot.CopyInts(state.Drinks),
+                PendingDrinkId = state.PendingDrinkId,
+                ProduceItems = LessonSnapshot.CopyInts(state.ProduceItems),
             };
 
@@ -136,5 +143,5 @@ namespace Uta.Shared.Domain.Produce
             }
 
-            snapshot.Lesson = state.Lesson == null ? null : LessonSnapshot.From(state.Lesson, cards);
+            snapshot.Lesson = state.Lesson == null ? null : LessonSnapshot.From(state.Lesson, catalog);
 
             if (state.ExamBackup != null)
@@ -146,4 +153,5 @@ namespace Uta.Shared.Domain.Produce
                     Deck = LessonSnapshot.CopyCards(state.ExamBackup.Deck),
                     NextInstanceId = state.ExamBackup.NextInstanceId,
+                    Drinks = LessonSnapshot.CopyInts(state.ExamBackup.Drinks),
                 };
             }
@@ -198,4 +206,6 @@ namespace Uta.Shared.Domain.Produce
             LessonSnapshot.RequireNotNull(ClassOptionParams, nameof(ClassOptionParams));
             LessonSnapshot.RequireNotNull(OfferCards, nameof(OfferCards));
+            LessonSnapshot.RequireNotNull(Drinks, nameof(Drinks));
+            LessonSnapshot.RequireNotNull(ProduceItems, nameof(ProduceItems));
             LessonSnapshot.RequireNotNull(Operations, nameof(Operations));
             LessonSnapshot.RequireNoNullElement(SupportCards, nameof(SupportCards));
@@ -234,13 +244,36 @@ namespace Uta.Shared.Domain.Produce
             state.SetClassOptionParams(ClassOptionParams);
             state.SetOfferCards(OfferCards);
+            foreach (var id in Drinks)
+            {
+                LessonSnapshot.RequireId(catalog.DrinkIds, id, nameof(Drinks));
+                state.AddDrink(id);
+            }
+
+            if (PendingDrinkId != 0)
+            {
+                LessonSnapshot.RequireId(catalog.DrinkIds, PendingDrinkId, nameof(PendingDrinkId));
+                state.PendingDrinkId = PendingDrinkId;
+            }
+
+            foreach (var id in ProduceItems)
+            {
+                LessonSnapshot.RequireId(catalog.ProduceItemIds, id, nameof(ProduceItems));
+                state.AddProduceItem(id);
+            }
 
             if (Lesson != null)
             {
-                state.Lesson = Lesson.ToState(catalog.Cards);
+                state.Lesson = Lesson.ToState(catalog);
             }
 
             if (ExamBackup != null)
             {
+                LessonSnapshot.RequireNotNull(ExamBackup.Drinks, nameof(ExamBackup) + "." + nameof(ExamBackup.Drinks));
+                foreach (var id in ExamBackup.Drinks)
+                {
+                    LessonSnapshot.RequireId(catalog.DrinkIds, id, nameof(ExamBackup) + "." + nameof(ExamBackup.Drinks));
+                }
+
-                state.ExamBackup = new ExamBackup(ExamBackup.Parameters, ExamBackup.Hp, LessonSnapshot.ToInstances(ExamBackup.Deck), ExamBackup.NextInstanceId);
+                state.ExamBackup = new ExamBackup(ExamBackup.Parameters, ExamBackup.Hp, LessonSnapshot.ToInstances(ExamBackup.Deck), ExamBackup.NextInstanceId, ExamBackup.Drinks);
             }
 
# shared/Uta.Shared.Domain/Produce/ProduceState.cs
@@ -40,5 +40,5 @@ namespace Uta.Shared.Domain.Produce
     public sealed class ExamBackup
     {
-        public ExamBackup(IReadOnlyList<int> parameters, int hp, IReadOnlyList<CardInstance> deck, int nextInstanceId)
+        public ExamBackup(IReadOnlyList<int> parameters, int hp, IReadOnlyList<CardInstance> deck, int nextInstanceId, IReadOnlyList<int> drinks)
         {
             if (parameters == null)
@@ -57,4 +57,9 @@ namespace Uta.Shared.Domain.Produce
             }
 
+            if (drinks == null)
+            {
+                throw new ArgumentNullException(nameof(drinks));
+            }
+
             var paramCopy = new int[parameters.Count];
             for (var i = 0; i < paramCopy.Length; i++)
@@ -73,4 +78,5 @@ namespace Uta.Shared.Domain.Produce
             Deck = deckCopy;
             NextInstanceId = nextInstanceId;
+            Drinks = new List<int>(drinks).ToArray();
         }
 
@@ -81,4 +87,7 @@ namespace Uta.Shared.Domain.Produce
         public IReadOnlyList<CardInstance> Deck { get; }
         public int NextInstanceId { get; }
+
+        /// <summary>ドリンク ID（枠の順）</summary>
+        public IReadOnlyList<int> Drinks { get; }
     }
 
@@ -117,4 +126,6 @@ namespace Uta.Shared.Domain.Produce
         private readonly List<int> classOptionParams = new List<int>();
         private readonly List<int> offerCards = new List<int>();
+        private readonly List<int> drinks = new List<int>();
+        private readonly List<int> produceItems = new List<int>();
         private readonly List<OperationRecord> operations = new List<OperationRecord>();
 
@@ -171,7 +182,16 @@ namespace Uta.Shared.Domain.Produce
         public IReadOnlyList<int> ClassOptionParams => classOptionParams;
 
-        /// <summary>CardOffer のときだけ値あり</summary>
+        /// <summary>CardOffer と、CardOffer の前の DrinkOrganize のときだけ値あり</summary>
         public IReadOnlyList<int> OfferCards => offerCards;
 
+        /// <summary>持っているドリンクの ID。添字が枠番号。最大 ProduceRules.DrinkLimit 個</summary>
+        public IReadOnlyList<int> Drinks => drinks;
+
+        /// <summary>受け取ろうとした 4 つ目のドリンクの ID。無ければ 0</summary>
+        public int PendingDrinkId { get; internal set; }
+
+        /// <summary>持っている育成アイテムの ID（入手順）</summary>
+        public IReadOnlyList<int> ProduceItems => produceItems;
+
         /// <summary>Lesson / Exam のときだけ。ほかは null</summary>
         public LessonState Lesson { get; internal set; }
@@ -243,4 +263,26 @@ namespace Uta.Shared.Domain.Produce
         }
 
+        internal void AddDrink(int drinkId)
+        {
+            drinks.Add(drinkId);
+        }
+
+        /// <summary>枠を消し、後ろのドリンクを前に詰める。</summary>
+        internal void RemoveDrinkAt(int slotIndex)
+        {
+            drinks.RemoveAt(slotIndex);
+        }
+
+        internal void ReplaceDrinks(IReadOnlyList<int> drinkIds)
+        {
+            drinks.Clear();
+            drinks.AddRange(drinkIds);
+        }
+
+        internal void AddProduceItem(int produceItemId)
+        {
+            produceItems.Add(produceItemId);
+        }
+
         internal void AddOperation(OperationRecord record)
         {
# shared/Uta.Shared.Domain/Produce/ProduceStateComparer.cs
@@ -50,4 +50,7 @@ namespace Uta.Shared.Domain.Produce
             lines.Add("classParams=" + Ids(state.ClassOptionParams));
             lines.Add("offer=" + Ids(state.OfferCards));
+            lines.Add("drinks=" + Ids(state.Drinks));
+            lines.Add("pendingDrink=" + Text(state.PendingDrinkId));
+            lines.Add("produceItems=" + Ids(state.ProduceItems));
 
             if (state.ExamBackup == null)
@@ -58,5 +61,5 @@ namespace Uta.Shared.Domain.Produce
             {
                 var backup = state.ExamBackup;
-                lines.Add("backup=" + Ids(backup.Parameters) + "," + Text(backup.Hp) + "," + Text(backup.NextInstanceId) + ";" + Deck(backup.Deck));
+                lines.Add("backup=" + Ids(backup.Parameters) + "," + Text(backup.Hp) + "," + Text(backup.NextInstanceId) + ";" + Deck(backup.Deck) + ";" + Ids(backup.Drinks));
             }
 
```

### 3.2 サーバーの保存

キーは末尾に足す。`PersistentSnapshotBlob` のキー 0 は、番号と型を変えずに `CardId` から `OriginId` へ改名する。

```diff
# server/Uta.Server/Application/Produce/ProduceOperationUseCase.cs
@@ -46,5 +46,5 @@ public sealed class ProduceOperationUseCase(
         }
 
-        var data = new ProduceSessionData(session.Data.MasterSeed, streams.Export(), ProduceSnapshot.From(state, catalog.Cards));
+        var data = new ProduceSessionData(session.Data.MasterSeed, streams.Export(), ProduceSnapshot.From(state, catalog));
         if (!await sessions.TryUpdateAsync(tx, session.SessionId, session.Version, status, data))
         {
# server/Uta.Server/Application/Produce/ProduceVersions.cs
@@ -6,8 +6,8 @@ public static class ProduceVersions
 {
     /// <summary>state 列の形を変えたら上げる。</summary>
-    public const int StateVersion = 1;
+    public const int StateVersion = 2;
 
     /// <summary>Uta.Shared.Domain・マスタ・サーバーのルールを変えたコミットで上げる。</summary>
-    public const int RuleVersion = 4;
+    public const int RuleVersion = 5;
 
     /// <summary>Data == null（state_version が違う・state が読めない）も古いセッション扱い。</summary>
# server/Uta.Server/Application/Produce/StartProduceUseCase.cs
@@ -88,5 +88,5 @@ public sealed class StartProduceUseCase(
         var state = engine.Start(input, streams);
 
-        var data = new ProduceSessionData(seed, streams.Export(), ProduceSnapshot.From(state, catalog.Cards));
+        var data = new ProduceSessionData(seed, streams.Export(), ProduceSnapshot.From(state, catalog));
         await sessions.InsertAsync(tx, Ulid.NewUlid(), playerId, appVersion, data);
         return resultFactory.Create(state, null, null);
# server/Uta.Server/Infrastructure/Produce/ProduceStateBlobs.cs
@@ -112,4 +112,7 @@ public sealed class ExamBackupSnapshotBlob
     [Key(3)]
     public int NextInstanceId { get; set; }
+
+    [Key(4)]
+    public int[] Drinks { get; set; } = [];
 }
 
@@ -182,5 +185,5 @@ public sealed class PersistentSnapshotBlob
 {
     [Key(0)]
-    public int CardId { get; set; }
+    public int OriginId { get; set; }
 
     [Key(1)]
@@ -201,4 +204,18 @@ public sealed class PersistentSnapshotBlob
     [Key(6)]
     public bool SkipNextDecrement { get; set; }
+
+    [Key(7)]
+    public int OriginKind { get; set; }
+}
+
+/// <summary>LessonItemSnapshot の保存の形。</summary>
+[MessagePackObject]
+public sealed class LessonItemSnapshotBlob
+{
+    [Key(0)]
+    public int ItemId { get; set; }
+
+    [Key(1)]
+    public int RemainingCount { get; set; }
 }
 
@@ -284,4 +301,7 @@ public sealed class LessonSnapshotBlob
     [Key(25)]
     public long NextGrantOrder { get; set; }
+
+    [Key(26)]
+    public LessonItemSnapshotBlob[] Items { get; set; } = [];
 }
 
@@ -358,3 +378,12 @@ public sealed class ProduceSnapshotBlob
     [Key(22)]
     public OperationSnapshotBlob[] Operations { get; set; } = [];
+
+    [Key(23)]
+    public int[] Drinks { get; set; } = [];
+
+    [Key(24)]
+    public int PendingDrinkId { get; set; }
+
+    [Key(25)]
+    public int[] ProduceItems { get; set; } = [];
 }
# server/Uta.Server/Infrastructure/Produce/ProduceStateSerializer.cs
@@ -93,4 +93,5 @@ public static class ProduceStateSerializer
         Deck = x.Deck.Select(v => ToBlob(v)).ToArray(),
         NextInstanceId = x.NextInstanceId,
+        Drinks = x.Drinks,
     };
 
@@ -101,4 +102,5 @@ public static class ProduceStateSerializer
         Deck = x.Deck.Select(v => FromBlob(v)).ToArray(),
         NextInstanceId = x.NextInstanceId,
+        Drinks = x.Drinks,
     };
 
@@ -161,5 +163,5 @@ public static class ProduceStateSerializer
     private static PersistentSnapshotBlob ToBlob(PersistentSnapshot x) => new()
     {
-        CardId = x.CardId,
+        OriginId = x.OriginId,
         Enhanced = x.Enhanced,
         EffectIndex = x.EffectIndex,
@@ -168,9 +170,10 @@ public static class ProduceStateSerializer
         GrantOrder = x.GrantOrder,
         SkipNextDecrement = x.SkipNextDecrement,
+        OriginKind = (int)x.OriginKind,
     };
 
     private static PersistentSnapshot FromBlob(PersistentSnapshotBlob x) => new()
     {
-        CardId = x.CardId,
+        OriginId = x.OriginId,
         Enhanced = x.Enhanced,
         EffectIndex = x.EffectIndex,
@@ -179,4 +182,17 @@ public static class ProduceStateSerializer
         GrantOrder = x.GrantOrder,
         SkipNextDecrement = x.SkipNextDecrement,
+        OriginKind = (PersistentOriginKind)x.OriginKind,
+    };
+
+    private static LessonItemSnapshotBlob ToBlob(LessonItemSnapshot x) => new()
+    {
+        ItemId = x.ItemId,
+        RemainingCount = x.RemainingCount,
+    };
+
+    private static LessonItemSnapshot FromBlob(LessonItemSnapshotBlob x) => new()
+    {
+        ItemId = x.ItemId,
+        RemainingCount = x.RemainingCount,
     };
 
@@ -209,4 +225,5 @@ public static class ProduceStateSerializer
         ParamGained = x.ParamGained,
         NextGrantOrder = x.NextGrantOrder,
+        Items = x.Items.Select(v => ToBlob(v)).ToArray(),
     };
 
@@ -239,4 +256,5 @@ public static class ProduceStateSerializer
         ParamGained = x.ParamGained,
         NextGrantOrder = x.NextGrantOrder,
+        Items = x.Items.Select(v => FromBlob(v)).ToArray(),
     };
 
@@ -266,4 +284,7 @@ public static class ProduceStateSerializer
         Result = x.Result is null ? null : ToBlob(x.Result),
         Operations = x.Operations.Select(v => ToBlob(v)).ToArray(),
+        Drinks = x.Drinks,
+        PendingDrinkId = x.PendingDrinkId,
+        ProduceItems = x.ProduceItems,
     };
 
@@ -293,4 +314,7 @@ public static class ProduceStateSerializer
         Result = x.Result is null ? null : FromBlob(x.Result),
         Operations = x.Operations.Select(v => FromBlob(v)).ToArray(),
+        Drinks = x.Drinks,
+        PendingDrinkId = x.PendingDrinkId,
+        ProduceItems = x.ProduceItems,
     };
 }
```

### 3.3 タスク 1 のテスト

`ProduceStartTests` の 2 行は、決めたこと 12 の期待値の書き換え。

```diff
# server/Uta.Server.Tests/Infrastructure/ProduceStateSerializerTests.cs
@@ -1,4 +1,5 @@
 using Uta.Server.Domain.Produce;
 using Uta.Server.Infrastructure.Produce;
+using Uta.Shared.Domain.Lesson;
 using Uta.Shared.Domain.Produce;
 using Uta.Shared.Domain.Tests.Produce;
@@ -25,5 +26,5 @@ public class ProduceStateSerializerTests
 
     private static ProduceSessionData Pack(ulong seed, SessionRandomStreams streams, ProduceState state, ProduceCatalog catalog) =>
-        new(seed, streams.Export(), ProduceSnapshot.From(state, catalog.Cards));
+        new(seed, streams.Export(), ProduceSnapshot.From(state, catalog));
 
     [Theory]
@@ -117,3 +118,34 @@ public class ProduceStateSerializerTests
         Assert.Null(restored.Snapshot.Result);
     }
+
+    [Fact]
+    public void Serializer_DrinksAndItems_RoundTrip()
+    {
+        var catalog = TestProduceMaster.Create();
+        var engine = new ProduceEngine(catalog);
+        var streams = new SessionRandomStreams(1, []);
+        var state = engine.Start(new ProduceStartInput(ScenarioId, 1, 1, new SupportCardInput[0]), streams);
+        Assert.Equal(ProduceApplyResultKind.Accepted, engine.Apply(state, ProduceCommand.ChooseLesson(0, ParamKind.Singing), streams));
+        var snapshot = ProduceSnapshot.From(state, catalog);
+        snapshot.Drinks = [1, 104, 104];
+        snapshot.PendingDrinkId = 2;
+        snapshot.ProduceItems = [301, 1];
+        snapshot.ExamBackup = new ExamBackupSnapshot { Parameters = [1, 2, 3], Hp = 4, NextInstanceId = 5, Drinks = [3] };
+        snapshot.Lesson.Items =
+        [
+            new LessonItemSnapshot { ItemId = 301, RemainingCount = 0 },
+            new LessonItemSnapshot { ItemId = 1, RemainingCount = -1 },
+        ];
+        snapshot.Lesson.Persistents =
+        [
+            new PersistentSnapshot
+            {
+                OriginKind = PersistentOriginKind.Drink, OriginId = 104, EffectIndex = 0, RemainingTurns = -1, RemainingCount = -1, GrantOrder = 7,
+            },
+        ];
+
+        var restored = ProduceStateSerializer.Deserialize(ProduceStateSerializer.Serialize(new ProduceSessionData(1, streams.Export(), snapshot))).Snapshot;
+
+        Assert.Equivalent(snapshot, restored, strict: true);
+    }
 }
# server/Uta.Server.Tests/Integration/ProduceStartTests.cs
@@ -71,6 +71,6 @@ public class ProduceStartTests(PostgresFixture postgres)
         Assert.Equal(0, await Scalar<int>("SELECT status FROM produce_sessions WHERE player_id = $1", player));
         Assert.Equal(1, await Scalar<int>("SELECT app_version FROM produce_sessions WHERE player_id = $1", player));
-        Assert.Equal(1, await Scalar<int>("SELECT state_version FROM produce_sessions WHERE player_id = $1", player));
-        Assert.Equal(4, await Scalar<int>("SELECT rule_version FROM produce_sessions WHERE player_id = $1", player));
+        Assert.Equal(2, await Scalar<int>("SELECT state_version FROM produce_sessions WHERE player_id = $1", player));
+        Assert.Equal(5, await Scalar<int>("SELECT rule_version FROM produce_sessions WHERE player_id = $1", player));
         Assert.Equal(0, await Scalar<int>("SELECT version FROM produce_sessions WHERE player_id = $1", player));
         Assert.Equal(1, await Scalar<int>("SELECT week FROM produce_sessions WHERE player_id = $1", player));
# shared/Uta.Shared.Domain.Tests/Produce/ProduceSnapshotTests.cs
@@ -23,5 +23,5 @@ namespace Uta.Shared.Domain.Tests.Produce
         private static ProduceState RoundTrip(ProduceState state)
         {
-            return ProduceSnapshot.From(state, Catalog.Cards).ToState(Catalog);
+            return ProduceSnapshot.From(state, Catalog).ToState(Catalog);
         }
 
@@ -155,10 +155,10 @@ namespace Uta.Shared.Domain.Tests.Produce
         }
 
-        private static (TestCardCatalog Catalog, int CardId) FindPersistentCard(bool enhancedFace)
+        private static (ProduceCatalog Catalog, int CardId) FindPersistentCard(bool enhancedFace)
         {
-            var catalog = new TestCardCatalog();
-            foreach (var id in catalog.CardIds)
+            var catalog = TestProduceMaster.Create();
+            foreach (var id in catalog.Cards.CardIds)
             {
-                var def = catalog.Get(id);
+                var def = catalog.Cards.Get(id);
                 var face = enhancedFace ? def.Enhanced : def.Base;
                 if (face != null && face.Effects.Any(e => e.Op == EffectOp.AddPersistent))
@@ -171,8 +171,8 @@ namespace Uta.Shared.Domain.Tests.Produce
         }
 
-        private static LessonState PersistentState(TestCardCatalog catalog, int cardId, bool enhanced)
+        private static LessonState PersistentState(ProduceCatalog catalog, int cardId, bool enhanced)
         {
             var state = TestStates.PlayerState(new[] { cardId }, new[] { 1 }, new int[0], 30, usesLeft: 1, enhanced: enhanced ? new[] { 1 } : null);
-            new LessonEngine(catalog).Apply(state, LessonCommand.UseCard(1), TestStates.NewRandom());
+            new LessonEngine(catalog.Cards).Apply(state, LessonCommand.UseCard(1), TestStates.NewRandom());
             Assert.Single(state.Persistents);
             return state;
@@ -189,5 +189,5 @@ namespace Uta.Shared.Domain.Tests.Produce
 
             Assert.Empty(LessonStateComparer.Diff(state, restored));
-            Assert.Equal(cardId, snapshot.Persistents[0].CardId);
+            Assert.Equal(cardId, snapshot.Persistents[0].OriginId);
             Assert.False(snapshot.Persistents[0].Enhanced);
         }
@@ -209,6 +209,6 @@ namespace Uta.Shared.Domain.Tests.Produce
         public void LessonSnapshot_Scheduled_Throws()
         {
-            var catalog = new TestCardCatalog();
-            var s = TestStates.PlayerState(new[] { catalog.CardIds[0] }, new[] { 1 }, new int[0], 30);
+            var catalog = TestProduceMaster.Create();
+            var s = TestStates.PlayerState(new[] { catalog.Cards.CardIds[0] }, new[] { 1 }, new int[0], 30);
             var withScheduled = new LessonState(
                 s.Setup,
@@ -232,5 +232,5 @@ namespace Uta.Shared.Domain.Tests.Produce
         }
 
-        private static (TestCardCatalog Catalog, int CardId, LessonSnapshot Snapshot) PersistentSnapshotSource()
+        private static (ProduceCatalog Catalog, int CardId, LessonSnapshot Snapshot) PersistentSnapshotSource()
         {
             var (catalog, cardId) = FindPersistentCard(false);
@@ -243,5 +243,5 @@ namespace Uta.Shared.Domain.Tests.Produce
             var engine = new ProduceEngine(Catalog);
             var state = engine.Start(Input(1, 1), new TestRandomStreamSource(1));
-            return ProduceSnapshot.From(state, Catalog.Cards);
+            return ProduceSnapshot.From(state, Catalog);
         }
 
@@ -322,5 +322,5 @@ namespace Uta.Shared.Domain.Tests.Produce
         {
             var (catalog, _, snapshot) = PersistentSnapshotSource();
-            snapshot.Persistents[0].CardId = int.MaxValue;
+            snapshot.Persistents[0].OriginId = int.MaxValue;
             Assert.Throws<ArgumentException>(() => snapshot.ToState(catalog));
         }
@@ -338,5 +338,5 @@ namespace Uta.Shared.Domain.Tests.Produce
         {
             var (catalog, cardId, snapshot) = PersistentSnapshotSource();
-            var effects = catalog.Get(cardId).Base.Effects;
+            var effects = catalog.Cards.Get(cardId).Base.Effects;
             var index = -1;
             for (var i = 0; i < effects.Count; i++)
@@ -363,10 +363,106 @@ namespace Uta.Shared.Domain.Tests.Produce
         {
             var (catalog, _, snapshot) = PersistentSnapshotSource();
-            var noEnhanced = catalog.CardIds.First(id => catalog.Get(id).Enhanced == null);
-            snapshot.Persistents[0].CardId = noEnhanced;
+            var noEnhanced = catalog.Cards.CardIds.First(id => catalog.Cards.Get(id).Enhanced == null);
+            snapshot.Persistents[0].OriginId = noEnhanced;
             snapshot.Persistents[0].Enhanced = true;
             Assert.ThrowsAny<ArgumentException>(() => snapshot.ToState(catalog));
         }
 
+        [Fact]
+        public void LessonSnapshot_PersistentOfDrink_RoundTripsOrigin()
+        {
+            // カフェモカ（以降、ターン終了時、集中+1）
+            var state = TestStates.PlayerState(new[] { 1 }, new[] { 1 }, new int[0], 30);
+            new LessonEngine(Catalog.Cards).UseDrink(state, Catalog.GetDrink(104).Effects, TestStates.NewRandom());
+
+            var snapshot = LessonSnapshot.From(state, Catalog);
+            var restored = snapshot.ToState(Catalog);
+
+            Assert.Empty(LessonStateComparer.Diff(state, restored));
+            var persistent = Assert.Single(snapshot.Persistents);
+            Assert.Equal(PersistentOriginKind.Drink, persistent.OriginKind);
+            Assert.Equal(104, persistent.OriginId);
+            Assert.False(persistent.Enhanced);
+            Assert.Equal(0, persistent.EffectIndex);
+            Assert.Same(Catalog.GetDrink(104).Effects[0].Children, Assert.Single(restored.Persistents).Effects);
+        }
+
+        private static LessonItem Item(int id, int remainingCount)
+        {
+            var item = Catalog.GetProduceItem(id);
+            return new LessonItem(id, item.Trigger, item.Conditions, item.Effects, remainingCount);
+        }
+
+        [Fact]
+        public void LessonSnapshot_Items_RoundTripRemainingCount()
+        {
+            var setup = new LessonSetup(LessonKind.Normal, ParamKind.Singing, 5, 25, 50);
+            var state = new LessonState(
+                setup,
+                new[] { new CardInstance(1, 1, false) },
+                30,
+                30,
+                new[] { Item(301, 0), Item(1, PersistentEffect.Unlimited) });
+
+            var restored = LessonSnapshot.From(state, Catalog).ToState(Catalog);
+
+            Assert.Empty(LessonStateComparer.Diff(state, restored));
+            Assert.Equal(new[] { (301, 0), (1, -1) }, restored.Items.Select(x => (x.ItemId, x.RemainingCount)).ToArray());
+            Assert.Same(Catalog.GetProduceItem(301).Effects, restored.Items[0].Effects);
+        }
+
+        [Fact]
+        public void RoundTrip_DrinksAndItems_Kept()
+        {
+            var snapshot = StartSnapshot();
+            snapshot.Drinks = new[] { 1, 1, 104 };
+            snapshot.PendingDrinkId = 101;
+            snapshot.ProduceItems = new[] { 301, 1 };
+            snapshot.ExamBackup = new ExamBackupSnapshot { Parameters = new int[3], Hp = 1, NextInstanceId = 1, Drinks = new[] { 2 } };
+
+            var state = snapshot.ToState(Catalog);
+
+            Assert.Equal(new[] { 1, 1, 104 }, state.Drinks);
+            Assert.Equal(101, state.PendingDrinkId);
+            Assert.Equal(new[] { 301, 1 }, state.ProduceItems);
+            Assert.Equal(new[] { 2 }, state.ExamBackup.Drinks);
+            AssertSameState(state, RoundTrip(state));
+        }
+
+        [Fact]
+        public void ToState_UnknownDrinkOrItemId_ThrowsArgumentException()
+        {
+            var drinks = StartSnapshot();
+            drinks.Drinks = new[] { 999 };
+            Assert.Throws<ArgumentException>(() => drinks.ToState(Catalog));
+
+            var pending = StartSnapshot();
+            pending.PendingDrinkId = 999;
+            Assert.Throws<ArgumentException>(() => pending.ToState(Catalog));
+
+            var items = StartSnapshot();
+            items.ProduceItems = new[] { 999 };
+            Assert.Throws<ArgumentException>(() => items.ToState(Catalog));
+
+            var (catalog, _, lesson) = PersistentSnapshotSource();
+            lesson.Items = new[] { new LessonItemSnapshot { ItemId = 999, RemainingCount = 1 } };
+            Assert.Throws<ArgumentException>(() => lesson.ToState(catalog));
+
+            var backup = StartSnapshot();
+            backup.ExamBackup = new ExamBackupSnapshot { Parameters = new int[3], Hp = 1, NextInstanceId = 1, Drinks = new[] { 999 } };
+            Assert.Throws<ArgumentException>(() => backup.ToState(Catalog));
+        }
+
+        [Theory]
+        [InlineData(PersistentOriginKind.Nothing, 104)]
+        [InlineData(PersistentOriginKind.Drink, 999)]
+        public void ToState_InvalidPersistentOrigin_ThrowsArgumentException(PersistentOriginKind kind, int id)
+        {
+            var (catalog, _, snapshot) = PersistentSnapshotSource();
+            snapshot.Persistents[0].OriginKind = kind;
+            snapshot.Persistents[0].OriginId = id;
+            Assert.Throws<ArgumentException>(() => snapshot.ToState(catalog));
+        }
+
         [Fact]
         public void LessonSnapshot_From_WithOtherCatalogInstance_Throws()
@@ -375,5 +467,5 @@ namespace Uta.Shared.Domain.Tests.Produce
             var state = PersistentState(catalog, cardId, false);
 
-            Assert.Throws<InvalidOperationException>(() => LessonSnapshot.From(state, new TestCardCatalog()));
+            Assert.Throws<InvalidOperationException>(() => LessonSnapshot.From(state, TestProduceMaster.Create()));
         }
     }
```

### 3.4 育成アイテム（`ProduceEngine`）

- 開始のとき、育成アイドルの固有育成アイテムを持たせる
- 中間試験に合格したら、順位報酬の後に、候補から 1 つ得る。候補は、抽選に入り、プランが同じか `Plan.Free` で、まだ持っていないもの。ID の昇順に並べ、中間試験の週の `Week` ストリームで引く

```diff
# shared/Uta.Shared.Domain/Produce/ProduceEngine.cs
@@ -158,4 +158,5 @@ namespace Uta.Shared.Domain.Produce
 
             var state = new ProduceState(input, maxHp, parameters, bonus, deck, scenario.RetryCount);
+            state.AddProduceItem(idol.UniqueItemId);
             BeginWeek(state, streams);
             return state;
@@ -453,5 +454,5 @@ namespace Uta.Shared.Domain.Produce
 
             var setup = new LessonSetup(kind, param, week.GetTurns(idol.Plan), week.ClearTarget, week.PerfectTarget);
-            var lesson = new LessonState(setup, state.Deck, state.Hp, state.MaxHp);
+            var lesson = new LessonState(setup, state.Deck, state.Hp, state.MaxHp, CreateLessonItems(state));
             var random = streams.Get(new RandomStreamKey(RandomStreamKind.Lesson, state.Week, 0));
             lessonEngine.Start(lesson, random);
@@ -464,4 +465,19 @@ namespace Uta.Shared.Domain.Produce
         }
 
+        /// <summary>持っている育成アイテム（入手順）。残り回数は、レッスン・試験を始めるたびに上限に戻る。</summary>
+        private List<LessonItem> CreateLessonItems(ProduceState state)
+        {
+            var items = new List<LessonItem>();
+            for (var i = 0; i < state.ProduceItems.Count; i++)
+            {
+                var item = catalog.GetProduceItem(state.ProduceItems[i]);
+
+                // マスタの 0 は制限なし。LessonItem の 0 は「使い切った」なので、そのまま渡すと発動しない
+                items.Add(LessonSnapshot.CreateItem(item, item.LimitPerLesson == 0 ? PersistentEffect.Unlimited : item.LimitPerLesson));
+            }
+
+            return items;
+        }
+
         private ProduceApplyResultKind ApplyLesson(ProduceState state, ProduceCommand command, IRandomStreamSource streams)
         {
@@ -647,5 +663,5 @@ namespace Uta.Shared.Domain.Produce
                 0,
                 new ExamSetup(turns, week.ExamEarlyEndScore));
-            var lesson = new LessonState(setup, state.Deck, state.Hp, state.MaxHp);
+            var lesson = new LessonState(setup, state.Deck, state.Hp, state.MaxHp, CreateLessonItems(state));
             lessonEngine.Start(lesson, random);
             state.Lesson = lesson;
@@ -694,4 +710,5 @@ namespace Uta.Shared.Domain.Produce
 
                 AddRankReward(state, scenario, report);
+                GainProduceItem(state, streams);
                 state.ExamBackup = null;
                 EndWeek(state, streams);
@@ -719,4 +736,28 @@ namespace Uta.Shared.Domain.Produce
         }
 
+        /// <summary>中間試験の合格で育成アイテムを 1 つ得る。候補が無ければ、乱数を引かずに得ない（produce.md 3.7）。</summary>
+        private void GainProduceItem(ProduceState state, IRandomStreamSource streams)
+        {
+            var plan = catalog.GetIdol(state.Input.IdolId).Plan;
+            var owned = new HashSet<int>(state.ProduceItems);
+            var candidates = new List<int>();
+            foreach (var id in catalog.ProduceItemIds)
+            {
+                var item = catalog.GetProduceItem(id);
+                if (item.InExamPool && (item.Plan == plan || item.Plan == Plan.Free) && !owned.Contains(id))
+                {
+                    candidates.Add(id);
+                }
+            }
+
+            if (candidates.Count == 0)
+            {
+                return;
+            }
+
+            var random = streams.Get(new RandomStreamKey(RandomStreamKind.Week, state.Week, 0));
+            state.AddProduceItem(candidates[RandomOps.NextInt(random, candidates.Count)]);
+        }
+
         private void FinishProduce(ProduceState state, ExamResultKind resultKind)
         {
```

### 3.5 `ProduceEngineItemTests.cs`（全文）

```csharp
using System.Collections.Generic;
using System.Linq;
using Uta.Shared.Domain.Lesson;
using Uta.Shared.Domain.Produce;
using Uta.Shared.Domain.Rng;
using Xunit;

namespace Uta.Shared.Domain.Tests.Produce
{
    /// <summary>プロデュースのエンジンの育成アイテム（produce.md 3.7）。</summary>
    public class ProduceEngineItemTests
    {
        private static readonly ProduceCatalog Catalog = TestProduceMaster.Create();

        private static ProduceState Start(ProduceEngine engine, TestRandomStreamSource streams, int scenario = 1, int idol = 1)
        {
            return engine.Start(new ProduceStartInput(scenario, idol, 1, new SupportCardInput[0]), streams);
        }

        private static void Accept(ProduceEngine engine, ProduceState state, TestRandomStreamSource streams, ProduceCommand command)
        {
            Assert.Equal(ProduceApplyResultKind.Accepted, engine.Apply(state, command, streams));
        }

        // 育成アイドル 1 の固有育成アイテムを差し替える
        private static ProduceCatalog WithUniqueItem(int limitPerLesson, PersistentTrigger trigger, int effectGroupId)
        {
            var rows = TestProduceMaster.LoadRows();
            rows.ProduceItems = rows.ProduceItems
                .Select(x => x.ProduceItemId == 301 ? new ProduceItemRow(301, x.Plan, trigger, 0, effectGroupId, limitPerLesson, x.InExamPool) : x)
                .ToArray();
            return TestProduceMaster.Create(rows);
        }

        // 初級の中間試験（週 6）を必ず合格にする。poolItemIds 以外は抽選から外す（null は変えない）
        private static ProduceCatalog WithMidExamPass(IReadOnlyCollection<int> poolItemIds = null)
        {
            var rows = TestProduceMaster.LoadRows();
            rows.ScenarioWeeks = rows.ScenarioWeeks
                .Select(w => w.ScenarioId == 2 && w.Week == 6
                    ? new ScenarioWeekRow(w.ScenarioId, w.Week, w.Kind, w.TurnsSense, w.TurnsLogic, w.ClearTarget, w.PerfectTarget, w.ExamEarlyEndScore, 1)
                    : w)
                .ToArray();
            if (poolItemIds != null)
            {
                rows.ProduceItems = rows.ProduceItems
                    .Select(x => new ProduceItemRow(
                        x.ProduceItemId, x.Plan, x.Trigger, x.ConditionGroupId, x.EffectGroupId, x.LimitPerLesson, poolItemIds.Contains(x.ProduceItemId)))
                    .ToArray();
            }

            return TestProduceMaster.Create(rows);
        }

        private static ProduceState ToWeek7(ProduceEngine engine, ProduceCatalog catalog, TestRandomStreamSource streams, int idol)
        {
            var state = Start(engine, streams, 2, idol);
            ProduceBot.RunUntil(engine, catalog, state, streams, s => s.Week == 7, playCards: false);
            Assert.Equal(7, state.Week);
            return state;
        }

        [Theory]
        [InlineData(1, 301)]
        [InlineData(2, 302)]
        [InlineData(3, 303)]
        [InlineData(4, 304)]
        public void Start_HasUniqueItemOnly(int idol, int itemId)
        {
            var state = Start(new ProduceEngine(Catalog), new TestRandomStreamSource(1), 1, idol);

            Assert.Equal(new[] { itemId }, state.ProduceItems);
        }

        [Fact]
        public void Lesson_LimitedItem_CountResetsEachLesson()
        {
            // ターン開始時、元気+5（レッスン内 1 回）
            var catalog = WithUniqueItem(1, PersistentTrigger.TurnStart, 600011);
            var engine = new ProduceEngine(catalog);
            var streams = new TestRandomStreamSource(1);
            var state = Start(engine, streams);

            Accept(engine, state, streams, ProduceCommand.ChooseLesson(0, ParamKind.Singing));
            Assert.Equal(5, state.Lesson.Shield);
            Assert.Equal(0, Assert.Single(state.Lesson.Items).RemainingCount);
            Accept(engine, state, streams, ProduceCommand.Skip());
            Assert.Equal(5, state.Lesson.Shield);

            while (state.Phase == ProducePhase.Lesson)
            {
                Accept(engine, state, streams, ProduceCommand.Skip());
            }

            Accept(engine, state, streams, ProduceCommand.ChooseLesson(0, ParamKind.Singing));
            Assert.Equal(5, state.Lesson.Shield);
        }

        [Fact]
        public void Lesson_UnlimitedItem_FiresEveryTurn()
        {
            // マスタの 0（制限なし）
            var catalog = WithUniqueItem(0, PersistentTrigger.TurnStart, 600011);
            var engine = new ProduceEngine(catalog);
            var streams = new TestRandomStreamSource(1);
            var state = Start(engine, streams);

            Accept(engine, state, streams, ProduceCommand.ChooseLesson(0, ParamKind.Singing));
            Assert.Equal(PersistentEffect.Unlimited, Assert.Single(state.Lesson.Items).RemainingCount);
            Assert.Equal(5, state.Lesson.Shield);
            Accept(engine, state, streams, ProduceCommand.Skip());
            Assert.Equal(10, state.Lesson.Shield);
        }

        [Fact]
        public void Exam_ItemCountResetsOnRetry()
        {
            var catalog = WithUniqueItem(1, PersistentTrigger.TurnStart, 600011);
            var engine = new ProduceEngine(catalog);
            var streams = new TestRandomStreamSource(1);
            var state = Start(engine, streams);
            ProduceBot.RunUntil(engine, catalog, state, streams, s => s.Phase == ProducePhase.ExamResult, playCards: false);

            Accept(engine, state, streams, ProduceCommand.ExamRetry());

            Assert.Equal(5, state.Lesson.Shield);
            Assert.Equal(new[] { 301 }, state.ProduceItems);
        }

        [Theory]
        [InlineData(1, new[] { 1, 2, 101, 102 })]
        [InlineData(2, new[] { 1, 2, 201, 202 })]
        public void MidExam_Pass_GainsItemOfPlanOrFree(int idol, int[] candidates)
        {
            var catalog = WithMidExamPass();
            var engine = new ProduceEngine(catalog);
            var seen = new SortedSet<int>();
            for (ulong seed = 1; seed <= 40; seed++)
            {
                var state = ToWeek7(engine, catalog, new TestRandomStreamSource(seed), idol);

                Assert.Equal(2, state.ProduceItems.Count);
                Assert.Equal(300 + idol, state.ProduceItems[0]);
                seen.Add(state.ProduceItems[1]);
            }

            Assert.Equal(candidates, seen);
        }

        [Fact]
        public void MidExam_Pass_DrawsFromWeekStreamOfExamWeek()
        {
            var catalog = WithMidExamPass();
            var engine = new ProduceEngine(catalog);
            var streams = new TestRandomStreamSource(1);

            ToWeek7(engine, catalog, streams, 1);

            Assert.Contains(new RandomStreamKey(RandomStreamKind.Week, 6, 0), streams.Requests);
        }

        [Fact]
        public void MidExam_Pass_NoCandidate_GainsNothingAndDrawsNothing()
        {
            // 固有育成アイテム（301）だけを抽選に入れる。もう持っているので候補は 0
            var catalog = WithMidExamPass(new[] { 301 });
            var engine = new ProduceEngine(catalog);
            var streams = new TestRandomStreamSource(1);

            var state = ToWeek7(engine, catalog, streams, 1);

            Assert.Equal(new[] { 301 }, state.ProduceItems);
            Assert.DoesNotContain(new RandomStreamKey(RandomStreamKind.Week, 6, 0), streams.Requests);
        }
    }
}
```

### 3.6 DTO と RPC

`shared/Uta.Shared.Contracts/Produce/DiscardDrinkRequest.cs`（全文）:

```csharp
using MessagePack;

namespace Uta.Shared.Contracts.Produce
{
    [MessagePackObject]
    public sealed class DiscardDrinkRequest
    {
        [SerializationConstructor]
        public DiscardDrinkRequest(int operationNumber, int slotIndex)
        {
            OperationNumber = operationNumber;
            SlotIndex = slotIndex;
        }

        [Key(0)]
        public int OperationNumber { get; }

        /// <summary>ドリンクの枠番号（0 から）。ProducePhase.DrinkOrganize の間は、3 が受け取ろうとしたドリンクを指す</summary>
        [Key(1)]
        public int SlotIndex { get; }
    }
}
```

```diff
# server/Uta.Server/Api/ProduceResponseMapper.cs
@@ -16,5 +16,5 @@ public static class ProduceResponseMapper
             return new ProduceStateResponse(
                 0, ProducePhase.Nothing, 0, 0, 0, 0, 0, 0, 0, 0, 0,
-                [], [], [], [], null!, null!, null!);
+                [], [], [], [], null!, null!, null!, [], 0, []);
         }
 
@@ -35,8 +35,12 @@ public static class ProduceResponseMapper
             result.WeekChoices.Select(x => new WeekActionDto(x.SlotIndex, x.Kind, x.Selectable)).ToArray(),
             result.ClassOptions.Select(x => new ClassOptionDto(x.Index, x.HpCost, x.Param, x.ParamGain, x.GivesCard, x.Selectable)).ToArray(),
-            state.OfferCards.ToArray(),
+            // DrinkOrganize の間も選択肢は引いてあるが、まだ提示していない乱数の結果なので返さない
+            state.Phase == ProducePhase.CardOffer ? state.OfferCards.ToArray() : [],
             state.Lesson is null ? null! : ToLessonDto(state.Lesson, result.NpcScores, result.UsableHand),
             exam is null ? null! : new ExamResultDto(exam.Kind, exam.Attempt, exam.Score, exam.Rank, exam.NpcScores.ToArray(), exam.Passed),
-            result.End is null ? null! : ToResultResponse(result.End));
+            result.End is null ? null! : ToResultResponse(result.End),
+            state.Drinks.ToArray(),
+            state.PendingDrinkId,
+            state.ProduceItems.ToArray());
     }
 
@@ -72,5 +76,6 @@ public static class ProduceResponseMapper
             lesson.LessonEnhanced.ToArray(),
             npcScores.ToArray(),
-            usableHand.ToArray());
+            usableHand.ToArray(),
+            lesson.Items.Select(x => x.RemainingCount).ToArray());
     }
 }
# server/Uta.Server/Api/ProduceService.cs
@@ -92,4 +92,11 @@ public sealed class ProduceService(
     }
 
+    public async UnaryResult<ProduceStateResponse> DiscardDrinkAsync(DiscardDrinkRequest request)
+    {
+        var playerId = Context.GetAuthContext().PlayerId;
+        var appVersion = AppVersionHeader.Require(Context);
+        return await RunOperationAsync(playerId, appVersion, request.OperationNumber, ProduceCommand.DiscardDrink(request.SlotIndex));
+    }
+
     private Task<ProduceStateResponse> RunOperationAsync(Ulid playerId, int appVersion, int operationNumber, ProduceCommand command) =>
         transactions.RunAsync(Context, async tx =>
# shared/Uta.Shared.Contracts/Produce/IProduceService.cs
@@ -23,4 +23,6 @@ namespace Uta.Shared.Contracts.Produce
 
         UnaryResult<ProduceStateResponse> ExecuteLessonActionAsync(ExecuteLessonActionRequest request);
+
+        UnaryResult<ProduceStateResponse> DiscardDrinkAsync(DiscardDrinkRequest request);
     }
 }
# shared/Uta.Shared.Contracts/Produce/LessonDto.cs
@@ -8,5 +8,5 @@ namespace Uta.Shared.Contracts.Produce
     {
         [SerializationConstructor]
-        public LessonDto(LessonKind kind, ParamKind targetParam, int maxTurns, int clearTarget, int perfectTarget, ExamTurnDto[] examTurns, int turn, int shield, int usesLeft, int paramGained, int[] hand, int[] drawPile, int[] discard, int[] exiled, int[] statusValues, ParamBonusDto[] paramBonuses, PersistentDto[] persistents, int[] lessonEnhanced, int[] npcScores, bool[] usableHand)
+        public LessonDto(LessonKind kind, ParamKind targetParam, int maxTurns, int clearTarget, int perfectTarget, ExamTurnDto[] examTurns, int turn, int shield, int usesLeft, int paramGained, int[] hand, int[] drawPile, int[] discard, int[] exiled, int[] statusValues, ParamBonusDto[] paramBonuses, PersistentDto[] persistents, int[] lessonEnhanced, int[] npcScores, bool[] usableHand, int[] produceItemRemainingCounts)
         {
             Kind = kind;
@@ -30,4 +30,5 @@ namespace Uta.Shared.Contracts.Produce
             NpcScores = npcScores;
             UsableHand = usableHand;
+            ProduceItemRemainingCounts = produceItemRemainingCounts;
         }
 
@@ -91,4 +92,8 @@ namespace Uta.Shared.Contracts.Produce
         [Key(19)]
         public bool[] UsableHand { get; }
+
+        /// <summary>育成アイテムの残り回数。ProduceStateResponse.ProduceItemMasterIds と同じ順。-1 は制限なし</summary>
+        [Key(20)]
+        public int[] ProduceItemRemainingCounts { get; }
     }
 }
# shared/Uta.Shared.Contracts/Produce/ProduceStateResponse.cs
@@ -10,5 +10,5 @@ namespace Uta.Shared.Contracts.Produce
     {
         [SerializationConstructor]
-        public ProduceStateResponse(int operationNumber, ProducePhase phase, int scenarioMasterId, int idolMasterId, int week, int singing, int rhythm, int expression, int hp, int maxHp, int examRetryLeft, DeckCardDto[] deck, WeekActionDto[] weekActions, ClassOptionDto[] classOptions, int[] cardChoiceMasterIds, LessonDto lesson, ExamResultDto examResult, ProduceResultResponse result)
+        public ProduceStateResponse(int operationNumber, ProducePhase phase, int scenarioMasterId, int idolMasterId, int week, int singing, int rhythm, int expression, int hp, int maxHp, int examRetryLeft, DeckCardDto[] deck, WeekActionDto[] weekActions, ClassOptionDto[] classOptions, int[] cardChoiceMasterIds, LessonDto lesson, ExamResultDto examResult, ProduceResultResponse result, int[] drinkMasterIds, int pendingDrinkMasterId, int[] produceItemMasterIds)
         {
             OperationNumber = operationNumber;
@@ -30,4 +30,7 @@ namespace Uta.Shared.Contracts.Produce
             ExamResult = examResult;
             Result = result;
+            DrinkMasterIds = drinkMasterIds;
+            PendingDrinkMasterId = pendingDrinkMasterId;
+            ProduceItemMasterIds = produceItemMasterIds;
         }
 
@@ -74,4 +77,5 @@ namespace Uta.Shared.Contracts.Produce
         public ClassOptionDto[] ClassOptions { get; }
 
+        /// <summary>Phase が CardOffer のときだけ値あり</summary>
         [Key(14)]
         public int[] CardChoiceMasterIds { get; }
@@ -86,6 +90,18 @@ namespace Uta.Shared.Contracts.Produce
         public ProduceResultResponse Result { get; }
 
-        /// <summary>共通レスポンス項目。基盤が入れる。</summary>
+        /// <summary>持っているドリンク。添字が枠番号</summary>
         [Key(18)]
+        public int[] DrinkMasterIds { get; }
+
+        /// <summary>受け取ろうとした 4 つ目のドリンク。無ければ 0</summary>
+        [Key(19)]
+        public int PendingDrinkMasterId { get; }
+
+        /// <summary>持っている育成アイテム（入手順）</summary>
+        [Key(20)]
+        public int[] ProduceItemMasterIds { get; }
+
+        /// <summary>共通レスポンス項目。基盤が入れる。</summary>
+        [Key(21)]
         public AppCommonDto Common { get; set; }
     }
```

### 3.7 タスク 3 のテスト

`server/Uta.Server.Tests/Api/ProduceResponseMapperTests.cs`（全文。`Api` フォルダも作る）:

```csharp
using Uta.Server.Api;
using Uta.Server.Application.Produce;
using Uta.Shared.Contracts.Produce;
using Uta.Shared.Domain.Lesson;
using Uta.Shared.Domain.Produce;
using Uta.Shared.Domain.Tests.Produce;

namespace Uta.Server.Tests.Api;

public class ProduceResponseMapperTests
{
    private static readonly ProduceCatalog Catalog = TestProduceMaster.Create();

    private static ProduceStateResponse Map(Action<ProduceSnapshot> edit)
    {
        var engine = new ProduceEngine(Catalog);
        var streams = new TestRandomStreamSource(1);
        var state = engine.Start(new ProduceStartInput(1, 1, 1, []), streams);
        Assert.Equal(ProduceApplyResultKind.Accepted, engine.Apply(state, ProduceCommand.ChooseLesson(0, ParamKind.Singing), streams));
        var snapshot = ProduceSnapshot.From(state, Catalog);
        edit(snapshot);
        return ProduceResponseMapper.ToStateResponse(new ProduceStateResultFactory(engine, Catalog).Create(snapshot.ToState(Catalog), null, null));
    }

    [Theory]
    [InlineData(ProducePhase.CardOffer, new[] { 101, 102 })]
    [InlineData(ProducePhase.DrinkOrganize, new int[0])]
    public void ToStateResponse_CardChoices_OnlyInCardOffer(ProducePhase phase, int[] expected)
    {
        var response = Map(x =>
        {
            x.Lesson = null;
            x.Phase = phase;
            x.OfferCards = [101, 102];
        });

        Assert.Equal(expected, response.CardChoiceMasterIds);
    }

    [Fact]
    public void ToStateResponse_DrinksAndItems_Mapped()
    {
        var response = Map(x =>
        {
            x.Drinks = [1, 104, 104];
            x.PendingDrinkId = 2;
            x.ProduceItems = [301, 1];
            x.Lesson.Items = [new LessonItemSnapshot { ItemId = 301, RemainingCount = 1 }, new LessonItemSnapshot { ItemId = 1, RemainingCount = -1 }];
        });

        Assert.Equal([1, 104, 104], response.DrinkMasterIds);
        Assert.Equal(2, response.PendingDrinkMasterId);
        Assert.Equal([301, 1], response.ProduceItemMasterIds);
        Assert.Equal([1, -1], response.Lesson.ProduceItemRemainingCounts);
    }

    [Fact]
    public void ToStateResponse_NoSession_EmptyArrays()
    {
        var response = ProduceResponseMapper.ToStateResponse(new ProduceStateResult(null, [], [], [], null, null, []));

        Assert.Empty(response.DrinkMasterIds);
        Assert.Equal(0, response.PendingDrinkMasterId);
        Assert.Empty(response.ProduceItemMasterIds);
    }
}
```

```diff
# client/uta/Assets/Tests/EditMode/Fakes/FakeProduceService.cs
@@ -24,5 +24,5 @@ namespace Uta.Client.Tests
         }
 
-        /// <summary>StartAsync・GetStateAsync・5 つの操作が、呼ばれた順に共有して取り出す。空なら InvalidOperationException。</summary>
+        /// <summary>StartAsync・GetStateAsync・6 つの操作が、呼ばれた順に共有して取り出す。空なら InvalidOperationException。</summary>
         public Queue<Func<UnaryResult<ProduceStateResponse>>> StateResults { get; } = new Queue<Func<UnaryResult<ProduceStateResponse>>>();
 
@@ -87,4 +87,10 @@ namespace Uta.Client.Tests
         }
 
+        public UnaryResult<ProduceStateResponse> DiscardDrinkAsync(DiscardDrinkRequest request)
+        {
+            Record("DiscardDrink:" + request.OperationNumber + "," + request.SlotIndex);
+            return NextState();
+        }
+
         public IProduceService WithOptions(CallOptions option)
         {
# client/uta/Assets/Tests/EditMode/Fakes/TestProduce.cs
@@ -37,5 +37,5 @@ namespace Uta.Client.Tests
             return new ProduceStateResponse(operationNumber, phase, scenarioId, idolId, week, singing, rhythm, expression, hp, maxHp, examRetryLeft,
                 deck ?? new DeckCardDto[0], weekActions ?? new WeekActionDto[0], classOptions ?? new ClassOptionDto[0], cardOffers ?? new int[0],
-                lesson, examResult, result);
+                lesson, examResult, result, new int[0], 0, new int[0]);
         }
 
# client/uta/Assets/Tests/EditMode/ProduceMapperTests.cs
@@ -15,5 +15,5 @@ namespace Uta.Client.Tests
             var lesson = new LessonDto(LessonKind.MidExam, ParamKind.Singing, 6, 0, 0, new[] { new ExamTurnDto(ParamKind.Rhythm, 150) },
                 2, 3, 1, 0, new[] { 11, 12 }, new int[0], new int[0], new int[0], new int[0], new ParamBonusDto[0], new PersistentDto[0],
-                new int[0], new[] { 900, 800, 700 }, new[] { true, false });
+                new int[0], new[] { 900, 800, 700 }, new[] { true, false }, new int[0]);
             var examResult = new ExamResultDto(ExamKind.Mid, 2, 1234, 1, new[] { 1000, 900, 800 }, true);
             var result = new ProduceResultResponse(ProduceEnding.Completed, ExamResultKind.FinalPassed, 5000, ProduceRank.B, 4321, 2, 300, 1500, 40, 120, 30);
@@ -70,6 +70,6 @@ namespace Uta.Client.Tests
         public void ToStateResult_NullArrays_BecomeEmpty()
         {
-            var lesson = new LessonDto(LessonKind.Normal, ParamKind.Singing, 6, 0, 0, null, 1, 0, 0, 0, null, null, null, null, null, null, null, null, null, null);
-            var response = new ProduceStateResponse(0, ProducePhase.Lesson, 1, 1, 1, 0, 0, 0, 0, 0, 0, null, null, null, null, lesson, null, null);
+            var lesson = new LessonDto(LessonKind.Normal, ParamKind.Singing, 6, 0, 0, null, 1, 0, 0, 0, null, null, null, null, null, null, null, null, null, null, null);
+            var response = new ProduceStateResponse(0, ProducePhase.Lesson, 1, 1, 1, 0, 0, 0, 0, 0, 0, null, null, null, null, lesson, null, null, null, 0, null);
 
             var state = ProduceMapper.ToStateResult(response);
# server/Uta.Server.Tests/Integration/Support/ProduceDriver.cs
@@ -81,4 +81,7 @@ public sealed class ProduceDriver(PlayerClient player, bool skipOnly = false, bo
             }
 
+            case ProducePhase.DrinkOrganize:
+                return Accept(await CallAsync(x => x.DiscardDrinkAsync(new DiscardDrinkRequest(op, 0))));
+
             case ProducePhase.ExamResult:
                 return Accept(await CallAsync(x => x.DecideExamRetryAsync(new DecideExamRetryRequest(op, false))));
```

### 3.8 ドリンク（`ProduceEngine`）

```diff
# shared/Uta.Shared.Domain/Produce/ProduceEngine.cs
@@ -212,4 +212,11 @@ namespace Uta.Shared.Domain.Produce
                     }
 
+                    break;
+                case OperationKind.DiscardDrink:
+                    if (state.Phase == ProducePhase.Finished)
+                    {
+                        return ProduceApplyResultKind.UnexpectedPhase;
+                    }
+
                     break;
                 default:
@@ -225,18 +232,26 @@ namespace Uta.Shared.Domain.Produce
             // 処理の途中で例外が出たときの state は不定（呼び出し側は保存済みの状態から取り直す）
             ProduceApplyResultKind result;
-            switch (state.Phase)
+            if (command.Kind == OperationKind.DiscardDrink)
             {
-                case ProducePhase.WeekSelect:
-                    result = ApplyWeekSelect(state, command, streams);
-                    break;
-                case ProducePhase.CardOffer:
-                    result = ApplyCardOffer(state, command, streams);
-                    break;
-                case ProducePhase.ExamResult:
-                    result = ApplyExamResult(state, command, streams);
-                    break;
-                default:
-                    result = ApplyLesson(state, command, streams);
-                    break;
+                // 捨てる操作は、終了以外のどの局面でも受ける（produce.md 3.6）
+                result = ApplyDiscardDrink(state, command.Arg1, streams);
+            }
+            else
+            {
+                switch (state.Phase)
+                {
+                    case ProducePhase.WeekSelect:
+                        result = ApplyWeekSelect(state, command, streams);
+                        break;
+                    case ProducePhase.CardOffer:
+                        result = ApplyCardOffer(state, command, streams);
+                        break;
+                    case ProducePhase.ExamResult:
+                        result = ApplyExamResult(state, command, streams);
+                        break;
+                    default:
+                        result = ApplyLesson(state, command, streams);
+                        break;
+                }
             }
 
@@ -424,9 +439,6 @@ namespace Uta.Shared.Domain.Produce
                         DrawOffer(state, streams);
                     }
-                    else
-                    {
-                        EndWeek(state, streams);
-                    }
 
+                    ProceedAfterRewards(state, streams);
                     return ProduceApplyResultKind.Accepted;
                 }
@@ -434,5 +446,7 @@ namespace Uta.Shared.Domain.Produce
                 case WeekChoiceKind.Supply:
                     state.ClearClassOptionParams();
+                    GainDrink(state, streams);
                     DrawOffer(state, streams);
+                    ProceedAfterRewards(state, streams);
                     return ProduceApplyResultKind.Accepted;
                 case WeekChoiceKind.Rest:
@@ -482,20 +496,24 @@ namespace Uta.Shared.Domain.Produce
         private ProduceApplyResultKind ApplyLesson(ProduceState state, ProduceCommand command, IRandomStreamSource streams)
         {
-            LessonCommand lessonCommand;
-            switch (command.Kind)
+            var useDrink = command.Kind == OperationKind.UseDrink;
+            if (useDrink && (command.Arg1 < 0 || command.Arg1 >= state.Drinks.Count))
             {
-                case OperationKind.UseCard:
-                    lessonCommand = LessonCommand.UseCard(command.Arg1);
-                    break;
-                case OperationKind.UseDrink:
-                    lessonCommand = LessonCommand.UseDrink(command.Arg1);
-                    break;
-                default:
-                    lessonCommand = LessonCommand.Skip();
-                    break;
+                return ProduceApplyResultKind.InvalidArgument;
             }
 
             var random = streams.Get(new RandomStreamKey(RandomStreamKind.Lesson, state.Week, state.Phase == ProducePhase.Exam ? state.Attempt : 0));
-            var applied = lessonEngine.Apply(state.Lesson, lessonCommand, random);
+            LessonApplyResultKind applied;
+            if (useDrink)
+            {
+                applied = lessonEngine.UseDrink(state.Lesson, catalog.GetDrink(state.Drinks[command.Arg1]).Effects, random);
+            }
+            else
+            {
+                applied = lessonEngine.Apply(
+                    state.Lesson,
+                    command.Kind == OperationKind.UseCard ? LessonCommand.UseCard(command.Arg1) : LessonCommand.Skip(),
+                    random);
+            }
+
             if (applied != LessonApplyResultKind.Accepted)
             {
@@ -503,4 +521,9 @@ namespace Uta.Shared.Domain.Produce
             }
 
+            if (useDrink)
+            {
+                state.RemoveDrinkAt(command.Arg1);
+            }
+
             if (state.Lesson.IsFinished)
             {
@@ -550,6 +573,84 @@ namespace Uta.Shared.Domain.Produce
             if (result.Gained >= setup.ClearTarget)
             {
+                // 率が 0 や 100% でも 1 回引く（率を変えても、後の抽選の引く順番が変わらないようにするため）
+                var random = streams.Get(new RandomStreamKey(RandomStreamKind.Week, state.Week, 0));
+                if (RandomOps.NextInt(random, 10000) < scenario.ClearDrinkRatePerTenThousand)
+                {
+                    GainDrink(state, streams);
+                }
+
                 DrawOffer(state, streams);
             }
+
+            ProceedAfterRewards(state, streams);
+        }
+
+        /// <summary>ドリンクを 1 つ引いて得る。3 つ持っていれば「受け取ろうとした 4 つ目」に置く。候補が無ければ、乱数を引かずに得ない。</summary>
+        private void GainDrink(ProduceState state, IRandomStreamSource streams)
+        {
+            var plan = catalog.GetIdol(state.Input.IdolId).Plan;
+            var candidates = new List<int>();
+            foreach (var id in catalog.DrinkIds)
+            {
+                var drinkPlan = catalog.GetDrink(id).Plan;
+                if (drinkPlan == plan || drinkPlan == Plan.Free)
+                {
+                    candidates.Add(id);
+                }
+            }
+
+            if (candidates.Count == 0)
+            {
+                return;
+            }
+
+            var random = streams.Get(new RandomStreamKey(RandomStreamKind.Week, state.Week, 0));
+            var drinkId = candidates[RandomOps.NextInt(random, candidates.Count)];
+            if (state.Drinks.Count < ProduceRules.DrinkLimit)
+            {
+                state.AddDrink(drinkId);
+            }
+            else
+            {
+                state.PendingDrinkId = drinkId;
+            }
+        }
+
+        private ProduceApplyResultKind ApplyDiscardDrink(ProduceState state, int slotIndex, IRandomStreamSource streams)
+        {
+            var organizing = state.Phase == ProducePhase.DrinkOrganize;
+            if (slotIndex < 0 || slotIndex >= state.Drinks.Count + (organizing ? 1 : 0))
+            {
+                return ProduceApplyResultKind.InvalidArgument;
+            }
+
+            if (!organizing)
+            {
+                state.RemoveDrinkAt(slotIndex);
+                return ProduceApplyResultKind.Accepted;
+            }
+
+            if (slotIndex < state.Drinks.Count)
+            {
+                state.RemoveDrinkAt(slotIndex);
+                state.AddDrink(state.PendingDrinkId);
+            }
+
+            state.PendingDrinkId = 0;
+            ProceedAfterRewards(state, streams);
+            return ProduceApplyResultKind.Accepted;
+        }
+
+        /// <summary>ドリンクとスキルカードの選択肢を引き終えた後の、次の局面を決める。</summary>
+        private void ProceedAfterRewards(ProduceState state, IRandomStreamSource streams)
+        {
+            if (state.PendingDrinkId != 0)
+            {
+                state.Phase = ProducePhase.DrinkOrganize;
+            }
+            else if (state.OfferCards.Count > 0)
+            {
+                state.Phase = ProducePhase.CardOffer;
+            }
             else
             {
@@ -558,4 +659,5 @@ namespace Uta.Shared.Domain.Produce
         }
 
+        /// <summary>選択肢を引いて状態に置く（0 枚のこともある）。局面は変えない。</summary>
         private void DrawOffer(ProduceState state, IRandomStreamSource streams)
         {
@@ -569,13 +671,5 @@ namespace Uta.Shared.Domain.Produce
             var candidates = OfferPool.GetCandidates(catalog, idol, state.Input.PlayerLevel, deckCardIds);
             var random = streams.Get(new RandomStreamKey(RandomStreamKind.Offer, state.Week, 0));
-            var cards = OfferPool.Draw(catalog, candidates, random);
-            if (cards.Count == 0)
-            {
-                EndWeek(state, streams);
-                return;
-            }
-
-            state.SetOfferCards(cards);
-            state.Phase = ProducePhase.CardOffer;
+            state.SetOfferCards(OfferPool.Draw(catalog, candidates, random));
         }
 
@@ -638,4 +732,5 @@ namespace Uta.Shared.Domain.Produce
             state.ReplaceDeck(backup.Deck);
             state.NextInstanceId = backup.NextInstanceId;
+            state.ReplaceDrinks(backup.Drinks);
             state.ExamRetryLeft--;
             state.Attempt++;
```

### 3.9 タスク 4 で直すテスト

```diff
# server/Uta.Server.Tests/Integration/ProduceOperationTests.cs
@@ -231,4 +231,39 @@ public class ProduceOperationTests(PostgresFixture postgres)
     }
 
+    [Fact]
+    public async Task DiscardDrinkAndUseDrink_Accepted_RemovesDrink()
+    {
+        var (factory, channel, player) = await StartAsync(postgres);
+        await using var _ = factory;
+        using var __ = channel;
+        var current = await StartProduceAsync(player, "req-3", scenarioId: 2);
+        Assert.Equal([301], current.ProduceItemMasterIds);
+        Assert.Empty(current.DrinkMasterIds);
+        var driver = new ProduceDriver(player, preferSupply: true);
+        for (var i = 0; !(current.Phase == ProducePhase.Lesson && current.DrinkMasterIds.Length >= 2); i++)
+        {
+            Assert.True(i < 500 && current.Phase != ProducePhase.Finished, "ドリンクを 2 つ持ったレッスンに届かなかった");
+            current = await driver.StepAsync(current);
+        }
+
+        var drinks = current.DrinkMasterIds;
+        Assert.Single(current.Lesson.ProduceItemRemainingCounts);
+        await AssertReasonAsync(
+            () => player.CallAsync<IProduceService, ProduceStateResponse>(
+                x => x.DiscardDrinkAsync(new DiscardDrinkRequest(current.OperationNumber, drinks.Length)), "req-x1"),
+            "PRODUCE_INVALID_ARGUMENT");
+
+        var discarded = await player.CallAsync<IProduceService, ProduceStateResponse>(
+            x => x.DiscardDrinkAsync(new DiscardDrinkRequest(current.OperationNumber, 0)), "req-x2");
+        Assert.Equal(drinks[1..], discarded.DrinkMasterIds);
+        Assert.Equal(ProducePhase.Lesson, discarded.Phase);
+        Assert.Equal(current.OperationNumber + 1, discarded.OperationNumber);
+
+        var used = await player.CallAsync<IProduceService, ProduceStateResponse>(
+            x => x.ExecuteLessonActionAsync(new ExecuteLessonActionRequest(discarded.OperationNumber, LessonActionKind.UseDrink, 0, 0)), "req-x3");
+        Assert.Equal(drinks[2..], used.DrinkMasterIds);
+        Assert.Equal(discarded.OperationNumber + 1, used.OperationNumber);
+    }
+
     [Fact]
     public async Task ExecuteLessonAction_UseCardNotInHand_InvalidArgument()
# server/Uta.Server.Tests/MasterData/ProduceCatalogFactoryTests.cs
@@ -28,4 +28,20 @@ public class ProduceCatalogFactoryTests
     }
 
+    [Fact]
+    public void Create_FromMaster_DrinkAndItemContents()
+    {
+        var drink = Catalog.GetDrink(103).Effects;
+        Assert.Equal([EffectOp.AddStatus, EffectOp.AddShield], drink.Select(x => x.Op));
+        Assert.Equal([1, 9], drink.Select(x => x.Value));
+
+        var item = Catalog.GetProduceItem(303);
+        var condition = Assert.Single(item.Conditions);
+        Assert.Equal(3, condition.Value);
+        var effect = Assert.Single(item.Effects);
+        Assert.Equal(EffectOp.AddStatus, effect.Op);
+        Assert.Equal(StatusKind.Focus, effect.Status);
+        Assert.Equal(2, effect.Value);
+    }
+
     [Theory]
     [InlineData(1, 1)]
# shared/Uta.Shared.Domain.Tests/Produce/ProduceBot.cs
@@ -10,5 +10,5 @@ namespace Uta.Shared.Domain.Tests.Produce
     public static class ProduceBot
     {
-        public static ProduceCommand Next(ProduceEngine engine, ProduceCatalog catalog, ProduceState state, bool playCards = true, bool retryExam = false)
+        public static ProduceCommand Next(ProduceEngine engine, ProduceCatalog catalog, ProduceState state, bool playCards = true, bool retryExam = false, bool useDrinks = false)
         {
             switch (state.Phase)
@@ -45,4 +45,9 @@ namespace Uta.Shared.Domain.Tests.Produce
                 case ProducePhase.Exam:
                 {
+                    if (useDrinks && state.Drinks.Count > 0)
+                    {
+                        return ProduceCommand.UseDrink(0);
+                    }
+
                     if (playCards)
                     {
@@ -59,4 +64,6 @@ namespace Uta.Shared.Domain.Tests.Produce
                 }
 
+                case ProducePhase.DrinkOrganize:
+                    return ProduceCommand.DiscardDrink(0);
                 case ProducePhase.ExamResult:
                     return retryExam ? ProduceCommand.ExamRetry() : ProduceCommand.ExamNoRetry();
# shared/Uta.Shared.Domain.Tests/Produce/ProduceCatalogTests.cs
@@ -243,4 +243,38 @@ namespace Uta.Shared.Domain.Tests.Produce
         }
 
+        [Fact]
+        public void Create_DrinkOrItemPlanNothing_Throws()
+        {
+            var rows = TestProduceMaster.LoadRows();
+            rows.Drinks = rows.Drinks.Select(x => x.DrinkId == 1 ? new DrinkRow(1, Plan.Nothing, x.EffectGroupId) : x).ToList();
+            rows.ProduceItems = rows.ProduceItems
+                .Select(x => x.ProduceItemId == 1 ? new ProduceItemRow(1, Plan.Nothing, x.Trigger, x.ConditionGroupId, x.EffectGroupId, x.LimitPerLesson, x.InExamPool) : x)
+                .ToList();
+
+            AssertThrowsContaining(rows, "Drink 1: Plan が Nothing", "ProduceItem 1: Plan が Nothing");
+        }
+
+        [Fact]
+        public void Create_ItemWithNegativeLimit_Throws()
+        {
+            var rows = TestProduceMaster.LoadRows();
+            rows.ProduceItems = rows.ProduceItems
+                .Select(x => x.ProduceItemId == 1 ? new ProduceItemRow(1, x.Plan, x.Trigger, x.ConditionGroupId, x.EffectGroupId, -1, x.InExamPool) : x)
+                .ToList();
+
+            AssertThrowsContaining(rows, "ProduceItem 1: LimitPerLesson が負");
+        }
+
+        [Fact]
+        public void Create_ItemWithInvalidCondition_Throws()
+        {
+            var rows = TestProduceMaster.LoadRows();
+            AddEffect(rows, 900001, EffectOp.AddShield, PersistentTrigger.Nothing, 0);
+            AddItem(rows, PersistentTrigger.TurnEnd, 900001);
+            rows.Conditions = rows.Conditions.Concat(new[] { new ConditionRow(900001, 1, ConditionSubject.Nothing, Comparator.GreaterOrEqual, 1) }).ToList();
+
+            AssertThrowsContaining(rows, "ProduceItem 900: 条件");
+        }
+
         [Fact]
         public void Create_ItemWithMissingConditionGroup_Throws()
# shared/Uta.Shared.Domain.Tests/Produce/ProduceReplayTests.cs
@@ -1,4 +1,5 @@
 using System.Collections.Generic;
 using System.Linq;
+using Uta.Shared.Domain.Lesson;
 using Uta.Shared.Domain.Produce;
 using Xunit;
@@ -90,4 +91,39 @@ namespace Uta.Shared.Domain.Tests.Produce
         }
 
+        // ドリンクを使う・捨てる操作と、カードを引くドリンク・育成アイテム（シャッフルの乱数を引く）を混ぜる
+        [Theory]
+        [InlineData(1)]
+        [InlineData(2)]
+        [InlineData(3)]
+        public void Replay_DrinksAndDrawingItem_SameStateAsOriginal(int seed)
+        {
+            var rows = TestProduceMaster.LoadRows();
+            rows.Effects = rows.Effects
+                .Concat(new[] { new EffectRow(900001, 1, EffectOp.DrawCards, StatusKind.Nothing, PersistentTrigger.Nothing, 2, 0, 0, 0, 0, 0, 0) })
+                .ToArray();
+            rows.Drinks = rows.Drinks.Select(x => new DrinkRow(x.DrinkId, x.Plan, 900001)).ToArray();
+            rows.ProduceItems = rows.ProduceItems
+                .Select(x => x.ProduceItemId == 301 ? new ProduceItemRow(301, x.Plan, PersistentTrigger.TurnStart, 0, 900001, 0, false) : x)
+                .ToArray();
+            var catalog = TestProduceMaster.Create(rows);
+            var engine = new ProduceEngine(catalog);
+            var streams = new TestRandomStreamSource((ulong)seed);
+            var input = Input(2, 1);
+            var state = engine.Start(input, streams);
+            var commands = new List<ProduceCommand>();
+            while (state.Phase != ProducePhase.Finished)
+            {
+                // 週の選択では 1 つ捨て、レッスン・試験では残りを使う
+                var command = state.Phase == ProducePhase.WeekSelect && state.Drinks.Count > 1
+                    ? ProduceCommand.DiscardDrink(1)
+                    : ProduceBot.Next(engine, catalog, state, useDrinks: true);
+                Assert.Equal(ProduceApplyResultKind.Accepted, engine.Apply(state, command, streams));
+                commands.Add(command);
+            }
+
+            AssertSameState(state, Replay(catalog, input, (ulong)seed, commands));
+            Assert.Contains(commands, x => x.Kind == OperationKind.UseDrink);
+        }
+
         [Fact]
         public void Replay_WithRetries_SameStateAsOriginal()
# shared/Uta.Shared.Domain.Tests/Produce/ProduceSnapshotTests.cs
@@ -86,4 +86,25 @@ namespace Uta.Shared.Domain.Tests.Produce
         }
 
+        [Theory]
+        [InlineData(2, 1)]
+        [InlineData(2, 2)]
+        [InlineData(3, 3)]
+        [InlineData(4, 4)]
+        public void RoundTrip_UseDrinks_SameState(int scenario, int idol)
+        {
+            var engine = new ProduceEngine(Catalog);
+            var streams = new TestRandomStreamSource(1);
+            var state = engine.Start(new ProduceStartInput(scenario, idol, 1, new SupportCardInput[0]), streams);
+
+            while (state.Phase != ProducePhase.Finished)
+            {
+                var command = ProduceBot.Next(engine, Catalog, state, useDrinks: true);
+                Assert.Equal(ProduceApplyResultKind.Accepted, engine.Apply(state, command, streams));
+                AssertSameState(state, RoundTrip(state));
+            }
+
+            Assert.Contains(state.Operations, x => x.Command.Kind == OperationKind.UseDrink);
+        }
+
         [Theory]
         [MemberData(nameof(Cases))]
```

### 3.10 `ProduceEngineDrinkTests.cs`（全文）

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using Uta.Shared.Domain.Lesson;
using Uta.Shared.Domain.Produce;
using Uta.Shared.Domain.Rng;
using Xunit;

namespace Uta.Shared.Domain.Tests.Produce
{
    /// <summary>プロデュースのエンジンのドリンク（produce.md 3.6）。</summary>
    public class ProduceEngineDrinkTests
    {
        private static readonly ProduceCatalog Catalog = TestProduceMaster.Create();

        private static ProduceState Start(ProduceEngine engine, TestRandomStreamSource streams, int scenario = 1, int idol = 1)
        {
            return engine.Start(new ProduceStartInput(scenario, idol, 1, new SupportCardInput[0]), streams);
        }

        private static void Accept(ProduceEngine engine, ProduceState state, TestRandomStreamSource streams, ProduceCommand command)
        {
            Assert.Equal(ProduceApplyResultKind.Accepted, engine.Apply(state, command, streams));
        }

        private static void AssertRejected(ProduceEngine engine, ProduceState state, TestRandomStreamSource streams, ProduceCommand command, ProduceApplyResultKind expected)
        {
            var before = ProduceStateComparer.Describe(state);
            Assert.Equal(expected, engine.Apply(state, command, streams));
            Assert.Equal(before, ProduceStateComparer.Describe(state));
        }

        // 保存用の写しを通して、状態の一部を差し替える
        private static ProduceState Edit(ProduceState state, Action<ProduceSnapshot> edit, ProduceCatalog catalog = null)
        {
            var snapshot = ProduceSnapshot.From(state, catalog ?? Catalog);
            edit(snapshot);
            return snapshot.ToState(catalog ?? Catalog);
        }

        // 初級の週 2（授業・支給・休む）
        private static ProduceState ToSupplyWeek(ProduceEngine engine, TestRandomStreamSource streams, int idol = 1)
        {
            var state = Start(engine, streams, 2, idol);
            Accept(engine, state, streams, ProduceCommand.ChooseLesson(0, ParamKind.Singing));
            while (state.Phase == ProducePhase.Lesson)
            {
                Accept(engine, state, streams, ProduceCommand.Skip());
            }

            Assert.Equal(2, state.Week);
            return state;
        }

        private static ProduceState StartLesson(ProduceEngine engine, TestRandomStreamSource streams, params int[] drinks)
        {
            var state = Edit(Start(engine, streams), x => x.Drinks = drinks);
            Accept(engine, state, streams, ProduceCommand.ChooseLesson(0, ParamKind.Singing));
            return state;
        }

        private static ProduceCatalog WithClearDrinkRate(int rate)
        {
            var rows = TestProduceMaster.LoadRows();
            rows.Scenarios = rows.Scenarios
                .Select(s => new ScenarioRow(s.ScenarioId, s.Name, s.Difficulty, s.WeekCount, s.ParamCap, s.RetryCount, s.RestStartWeek, rate))
                .ToArray();
            return TestProduceMaster.Create(rows);
        }

        // 最初のレッスンを、クリア目標かパーフェクト目標の手前に届いた状態から終える
        private static ProduceState FinishFirstLesson(ProduceEngine engine, ProduceCatalog catalog, TestRandomStreamSource streams, int gained)
        {
            var state = Start(engine, streams);
            Accept(engine, state, streams, ProduceCommand.ChooseLesson(0, ParamKind.Singing));
            state = Edit(state, x => x.Lesson.ParamGained = gained, catalog);
            while (state.Phase == ProducePhase.Lesson)
            {
                Accept(engine, state, streams, ProduceCommand.Skip());
            }

            return state;
        }

        [Theory]
        [InlineData(1, new[] { 1, 2, 3, 4, 101, 102, 103, 104 })]
        [InlineData(2, new[] { 1, 2, 3, 4, 201, 202, 203, 204 })]
        public void Supply_GainsDrinkOfPlanOrFree(int idol, int[] candidates)
        {
            var engine = new ProduceEngine(Catalog);
            var seen = new SortedSet<int>();
            for (ulong seed = 1; seed <= 100; seed++)
            {
                var streams = new TestRandomStreamSource(seed);
                var state = ToSupplyWeek(engine, streams, idol);
                Accept(engine, state, streams, ProduceCommand.ChooseOther(1));

                seen.Add(Assert.Single(state.Drinks));
                Assert.Equal(0, state.PendingDrinkId);
                Assert.Equal(ProducePhase.CardOffer, state.Phase);
            }

            Assert.Equal(candidates, seen);
        }

        [Fact]
        public void Supply_DrawsDrinkBeforeOffer()
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);
            var state = ToSupplyWeek(engine, streams);
            var before = streams.Requests.Count;

            Accept(engine, state, streams, ProduceCommand.ChooseOther(1));

            Assert.Equal(
                new[] { new RandomStreamKey(RandomStreamKind.Week, 2, 0), new RandomStreamKey(RandomStreamKind.Offer, 2, 0) },
                streams.Requests.Skip(before).ToArray());
        }

        [Fact]
        public void Supply_NoCandidate_GainsNothingAndDrawsNothing()
        {
            var rows = TestProduceMaster.LoadRows();
            rows.Drinks = rows.Drinks.Where(x => x.Plan == Plan.Logic).ToArray();
            var engine = new ProduceEngine(TestProduceMaster.Create(rows));
            var streams = new TestRandomStreamSource(1);
            var state = ToSupplyWeek(engine, streams);
            var before = streams.Requests.Count;

            Accept(engine, state, streams, ProduceCommand.ChooseOther(1));

            Assert.Empty(state.Drinks);
            Assert.Equal(new[] { new RandomStreamKey(RandomStreamKind.Offer, 2, 0) }, streams.Requests.Skip(before).ToArray());
            Assert.Equal(ProducePhase.CardOffer, state.Phase);
        }

        [Fact]
        public void Class_DoesNotGainDrink()
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);
            var state = ToSupplyWeek(engine, streams);

            Accept(engine, state, streams, ProduceCommand.ChooseClass(0, 0));

            Assert.Empty(state.Drinks);
        }

        [Theory]
        [InlineData(0, 25, 0)]
        [InlineData(10000, 25, 1)]
        [InlineData(10000, 24, 0)]
        public void LessonClear_GainsDrinkByRate(int rate, int gained, int drinkCount)
        {
            var catalog = WithClearDrinkRate(rate);
            var engine = new ProduceEngine(catalog);
            var streams = new TestRandomStreamSource(1);

            var state = FinishFirstLesson(engine, catalog, streams, gained);

            Assert.Equal(drinkCount, state.Drinks.Count);
            Assert.Equal(gained >= 25 ? ProducePhase.CardOffer : ProducePhase.WeekSelect, state.Phase);

            // 率が 0 でも、クリアしたら率の判定を引く
            Assert.Equal(gained >= 25, streams.Requests.Contains(new RandomStreamKey(RandomStreamKind.Week, 1, 0)));
        }

        [Fact]
        public void Supply_FourthDrink_EntersOrganizeWithOffersKept()
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);
            var state = Edit(ToSupplyWeek(engine, streams), x => x.Drinks = new[] { 1, 2, 3 });

            Accept(engine, state, streams, ProduceCommand.ChooseOther(1));

            Assert.Equal(ProducePhase.DrinkOrganize, state.Phase);
            Assert.Equal(new[] { 1, 2, 3 }, state.Drinks);
            Assert.NotEqual(0, state.PendingDrinkId);
            Assert.Equal(3, state.OfferCards.Count);
            AssertRejected(engine, state, streams, ProduceCommand.OfferPick(0), ProduceApplyResultKind.UnexpectedPhase);
            AssertRejected(engine, state, streams, ProduceCommand.UseDrink(0), ProduceApplyResultKind.UnexpectedPhase);
            AssertRejected(engine, state, streams, ProduceCommand.ChooseOther(1), ProduceApplyResultKind.UnexpectedPhase);
            AssertRejected(engine, state, streams, ProduceCommand.DiscardDrink(-1), ProduceApplyResultKind.InvalidArgument);
            AssertRejected(engine, state, streams, ProduceCommand.DiscardDrink(4), ProduceApplyResultKind.InvalidArgument);
        }

        [Fact]
        public void FinishingClear_FourthDrink_OrganizeAfterRecovery()
        {
            var catalog = WithClearDrinkRate(10000);
            var engine = new ProduceEngine(catalog);
            var streams = new TestRandomStreamSource(1);
            var state = FinishFirstLesson(engine, catalog, streams, 0);
            Accept(engine, state, streams, ProduceCommand.ChooseLesson(0, ParamKind.Singing));
            Assert.Equal(LessonKind.Finishing, state.Lesson.Setup.Kind);

            // 最後のターン、クリア目標（75）に届いた状態から終える
            state = Edit(
                state,
                x =>
                {
                    x.Drinks = new[] { 1, 2, 3 };
                    x.Lesson.Turn = x.Lesson.MaxTurns;
                    x.Lesson.ParamGained = 75;
                    x.Lesson.Hp = 3;
                },
                catalog);
            var lesson = state.Lesson;
            Accept(engine, state, streams, ProduceCommand.Skip());

            Assert.Equal(ProducePhase.DrinkOrganize, state.Phase);
            Assert.Equal(new[] { 1, 2, 3 }, state.Drinks);
            Assert.NotEqual(0, state.PendingDrinkId);
            Assert.NotEmpty(state.OfferCards);
            Assert.Null(state.Lesson);
            Assert.Equal(LessonEngine.GetResult(lesson).Hp + ProduceFormulas.RestAmount(state.MaxHp), state.Hp);
        }

        [Fact]
        public void UseDrink_ReachesPerfect_FinishesLesson()
        {
            var catalog = WithClearDrinkRate(10000);
            var engine = new ProduceEngine(catalog);
            var streams = new TestRandomStreamSource(1);
            var state = Start(engine, streams);
            Accept(engine, state, streams, ProduceCommand.ChooseLesson(0, ParamKind.Singing));
            state = Edit(
                state,
                x =>
                {
                    x.Drinks = new[] { 1, 2, 3 };
                    x.Lesson.ParamGained = 49;
                    x.Lesson.Hp = 10;
                },
                catalog);

            Accept(engine, state, streams, ProduceCommand.UseDrink(0));

            // 使った枠が先に空くので、クリア報酬のドリンクは 3 つ目に入る
            Assert.Equal(new[] { 2, 3 }, state.Drinks.Take(2));
            Assert.Equal(3, state.Drinks.Count);
            Assert.Equal(0, state.PendingDrinkId);
            Assert.Equal(ProducePhase.CardOffer, state.Phase);

            // ターン 1 で終わったので、残り 4 ターン × 2 回復する
            Assert.Equal(18, state.Hp);
        }

        [Theory]
        [InlineData(0, new[] { 2, 3, 104 })]
        [InlineData(1, new[] { 1, 3, 104 })]
        [InlineData(2, new[] { 1, 2, 104 })]
        [InlineData(3, new[] { 1, 2, 3 })]
        public void Organize_Discard_KeepsThreeAndGoesToCardOffer(int slot, int[] expected)
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);
            var state = Edit(
                ToSupplyWeek(engine, streams),
                x =>
                {
                    x.Phase = ProducePhase.DrinkOrganize;
                    x.Drinks = new[] { 1, 2, 3 };
                    x.PendingDrinkId = 104;
                    x.OfferCards = new[] { 101, 102 };
                });

            Accept(engine, state, streams, ProduceCommand.DiscardDrink(slot));

            Assert.Equal(expected, state.Drinks);
            Assert.Equal(0, state.PendingDrinkId);
            Assert.Equal(ProducePhase.CardOffer, state.Phase);
            Assert.Equal(new[] { 101, 102 }, state.OfferCards);
            Assert.Equal(2, state.Week);
        }

        [Fact]
        public void Organize_NoOffers_GoesToNextWeek()
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);
            var state = Edit(
                ToSupplyWeek(engine, streams),
                x =>
                {
                    x.Phase = ProducePhase.DrinkOrganize;
                    x.Drinks = new[] { 1, 2, 3 };
                    x.PendingDrinkId = 104;
                });

            Accept(engine, state, streams, ProduceCommand.DiscardDrink(3));

            Assert.Equal(3, state.Week);
            Assert.Equal(ProducePhase.WeekSelect, state.Phase);
        }

        [Fact]
        public void Discard_InWeekSelect_RemovesSlotAndKeepsPhase()
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);
            var state = Edit(Start(engine, streams), x => x.Drinks = new[] { 1, 2, 3 });

            Accept(engine, state, streams, ProduceCommand.DiscardDrink(1));

            Assert.Equal(new[] { 1, 3 }, state.Drinks);
            Assert.Equal(ProducePhase.WeekSelect, state.Phase);
            Assert.Equal(1, state.Week);
            Assert.Empty(streams.Requests);
            Assert.Equal(OperationKind.DiscardDrink, Assert.Single(state.Operations).Command.Kind);
            AssertRejected(engine, state, streams, ProduceCommand.DiscardDrink(2), ProduceApplyResultKind.InvalidArgument);
            AssertRejected(engine, state, streams, ProduceCommand.DiscardDrink(-1), ProduceApplyResultKind.InvalidArgument);
        }

        [Fact]
        public void Discard_InLesson_DoesNotTouchLesson()
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);
            var state = StartLesson(engine, streams, 1, 2);
            var lesson = LessonStateComparer.Describe(state.Lesson);

            Accept(engine, state, streams, ProduceCommand.DiscardDrink(0));

            Assert.Equal(new[] { 2 }, state.Drinks);
            Assert.Equal(lesson, LessonStateComparer.Describe(state.Lesson));
        }

        [Fact]
        public void Discard_Finished_UnexpectedPhase()
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);
            var state = Edit(Start(engine, streams), x => x.Drinks = new[] { 1 });
            ProduceBot.Run(engine, Catalog, state, streams, playCards: false);

            AssertRejected(engine, state, streams, ProduceCommand.DiscardDrink(0), ProduceApplyResultKind.UnexpectedPhase);
        }

        [Fact]
        public void UseDrink_AppliesEffectAndRemovesSlot()
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);

            // ほうじ茶（元気+7）
            var state = StartLesson(engine, streams, 1, 2, 3);
            var turn = state.Lesson.Turn;
            var usesLeft = state.Lesson.UsesLeft;

            Accept(engine, state, streams, ProduceCommand.UseDrink(1));

            Assert.Equal(7, state.Lesson.Shield);
            Assert.Equal(new[] { 1, 3 }, state.Drinks);
            Assert.Equal(turn, state.Lesson.Turn);
            Assert.Equal(usesLeft, state.Lesson.UsesLeft);
            Assert.Equal(OperationKind.UseDrink, state.Operations.Last().Command.Kind);
            AssertRejected(engine, state, streams, ProduceCommand.UseDrink(2), ProduceApplyResultKind.InvalidArgument);
            AssertRejected(engine, state, streams, ProduceCommand.UseDrink(-1), ProduceApplyResultKind.InvalidArgument);
        }

        [Fact]
        public void UseDrink_OutsideLesson_UnexpectedPhase()
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);
            var state = Edit(Start(engine, streams), x => x.Drinks = new[] { 1 });

            AssertRejected(engine, state, streams, ProduceCommand.UseDrink(0), ProduceApplyResultKind.UnexpectedPhase);
        }

        [Fact]
        public void ExamRetry_RestoresDrinksUsedAndDiscarded()
        {
            var engine = new ProduceEngine(Catalog);
            var streams = new TestRandomStreamSource(1);
            var state = Edit(Start(engine, streams), x => x.Drinks = new[] { 1, 2, 3 });
            ProduceBot.RunUntil(engine, Catalog, state, streams, s => s.Phase == ProducePhase.Exam, playCards: false);
            Assert.Equal(new[] { 1, 2, 3 }, state.ExamBackup.Drinks);

            Accept(engine, state, streams, ProduceCommand.UseDrink(0));
            ProduceBot.RunUntil(engine, Catalog, state, streams, s => s.Phase == ProducePhase.ExamResult, playCards: false);
            Accept(engine, state, streams, ProduceCommand.DiscardDrink(0));
            Assert.Equal(new[] { 3 }, state.Drinks);

            Accept(engine, state, streams, ProduceCommand.ExamRetry());

            Assert.Equal(new[] { 1, 2, 3 }, state.Drinks);
        }
    }
}
```

### 3.11 `EffectGroupFactory` への改名

`git mv` で `.cs` と `.cs.meta` の両方を改名してから、次の差分を当てる。メソッドの名前は変えない。

```diff
# shared/Uta.Shared.Domain/Lesson/CardCatalog.cs
@@ -110,5 +110,5 @@ namespace Uta.Shared.Domain.Lesson
             private readonly Dictionary<int, List<CardFaceRow>> facesByCard = new Dictionary<int, List<CardFaceRow>>();
             private readonly Dictionary<long, List<CardCostRow>> costsByFace = new Dictionary<long, List<CardCostRow>>();
-            private readonly EffectGroupBuilder groups;
+            private readonly EffectGroupFactory groups;
 
             public Builder(
@@ -128,5 +128,5 @@ namespace Uta.Shared.Domain.Lesson
                 }
 
-                groups = new EffectGroupBuilder(effects, conditions, AddError);
+                groups = new EffectGroupFactory(effects, conditions, AddError);
             }
 
# shared/Uta.Shared.Domain/Lesson/EffectGroupFactory.cs
@@ -9,5 +9,5 @@ namespace Uta.Shared.Domain.Lesson
     /// カードとプロデュース（ドリンク・育成アイテム）で同じ組み立て方にするために共用する。
     /// </summary>
-    internal sealed class EffectGroupBuilder
+    internal sealed class EffectGroupFactory
     {
         // 効果のグループをたどる深さの上限（最初のグループを 1 と数え、これに入ろうとしたらエラー）
@@ -18,5 +18,5 @@ namespace Uta.Shared.Domain.Lesson
         private readonly Action<string> addError;
 
-        public EffectGroupBuilder(IReadOnlyList<EffectRow> effects, IReadOnlyList<ConditionRow> conditions, Action<string> addError)
+        public EffectGroupFactory(IReadOnlyList<EffectRow> effects, IReadOnlyList<ConditionRow> conditions, Action<string> addError)
         {
             this.addError = addError;
# shared/Uta.Shared.Domain/Produce/ProduceCatalog.cs
@@ -225,5 +225,5 @@ namespace Uta.Shared.Domain.Produce
                 var bands = BuildBands(bandRows);
                 var ranks = BuildRanks(rankRows);
-                var groups = new EffectGroupBuilder(rows.Effects, rows.Conditions, Problem);
+                var groups = new EffectGroupFactory(rows.Effects, rows.Conditions, Problem);
                 var drinks = BuildDrinks(drinkRows, groups);
                 var produceItems = BuildProduceItems(itemRows, groups);
@@ -615,5 +615,5 @@ namespace Uta.Shared.Domain.Produce
             }
 
-            private Dictionary<int, DrinkDefinition> BuildDrinks(Dictionary<int, DrinkRow> drinkRows, EffectGroupBuilder groups)
+            private Dictionary<int, DrinkDefinition> BuildDrinks(Dictionary<int, DrinkRow> drinkRows, EffectGroupFactory groups)
             {
                 var result = new Dictionary<int, DrinkDefinition>();
@@ -640,5 +640,5 @@ namespace Uta.Shared.Domain.Produce
             }
 
-            private Dictionary<int, ProduceItemDefinition> BuildProduceItems(Dictionary<int, ProduceItemRow> itemRows, EffectGroupBuilder groups)
+            private Dictionary<int, ProduceItemDefinition> BuildProduceItems(Dictionary<int, ProduceItemRow> itemRows, EffectGroupFactory groups)
             {
                 var result = new Dictionary<int, ProduceItemDefinition>();
```

### 3.12 wiki

どのページも、frontmatter の `updated` を実装した日にする。lesson-phases.md 6章の本文をほかのページへ移すのは、3 本の計画が全部終わってからにする。

| ページ | 直すこと |
|---|---|
| `systems/lesson-card.md` | 10章の「ドリンク使用は、P2…」の項目の「。実装はまだ]」を「]」にする。実装メモの末尾に、日付と「ドリンクと育成アイテムを実装した（この計画へのリンク）。クライアントの画面はまだ」の項目を足す |
| `systems/produce.md` | 3.6「使う」の「プロデュースが終わったとき、残ったドリンクは無くなる(次のプロデュースへ持ち越さない)」を「プロデュースが終わったとき、残ったドリンクは次のプロデュースへ持ち越さない。終わったときの状態には、最後の所持として残す(2026-12-24)」にする |
| `architecture/lesson-phases.md` | 6章の冒頭の「[決定。2026-12-19。6.1 と 6.2 は実装済み。…ほかの実装はまだ。」を「[決定。2026-12-19。6.1〜6.4 は実装済み（1 本目とこの計画へのリンク）。6.5 の実装はまだ。」にする。6.4 の「DTO」の「どれもキーの末尾に足す」を「`LessonDto` はキーの末尾に足す。`ProduceStateResponse` は 18〜20 に入れ、`Common` を最後の 21 に動かす（`Common` はコンストラクターの引数に無く、その後ろに引数を足せないため）」にする。6.4 の「バージョン」の「(`RuleVersion`)を「今の値 + 1」(今は 4)に上げる」を「(`RuleVersion`)を 4 → 5 に上げた」にする。6.6 の PlayMode の「通る見込み(推測。…)」を、タスク 6 で回した結果（日付と件数）に替える。6.6 の「実装したら直すページ」の項目に「api-design.md 1.3 の表は、クライアントが `DiscardDrinkAsync` を呼ぶ (3) で直す」を足す |
| `architecture/lesson-domain-types.md` | 5章の表の `EffectGroupBuilder` を `EffectGroupFactory` にする |
| `architecture/produce-domain.md` | 3章の表の `Week` の「クリア報酬のドリンク」を「支給とクリア報酬のドリンク、中間試験の合格の育成アイテム」にする。4章の「ドリンク・育成アイテム」の見出しから「実装はまだ。」を消す。5章の「MVP で受ける操作」の項目の「(2026-12-19。実装はまだ)」を「(2026-12-19。実装済み)」にし、同じ項目の「相談中・ドリンクの整理・ドリンクを使う / 捨てるは MVP の後」を「相談中は MVP の後」にする。次の項目の「(MVP の後)」を消す。6章の「上の表は MVP で持つもの」の項目の「(2026-12-19。実装はまだ)」を「(2026-12-19。実装済み)」にする |
| 同じページの 6.1 | 「次の 10 個」を「次の 11 個」にする。表に `LessonItemSnapshot`（`ItemId`、`RemainingCount`）の行を足す。`ExamBackupSnapshot` に `Drinks`（`int[]`）を足す。`PersistentSnapshot` の `CardId` を `OriginKind`（`PersistentOriginKind`）・`OriginId` に替え、「中身は由来の定義（カードの面、またはドリンク）の `Effects[EffectIndex]` から復元する」にする。`Enhanced` の説明に「ドリンクでは偽」を足し、`EffectIndex` の「その面の」を「由来の定義の」にする。`LessonSnapshot` の `LessonEnhanced` の後に `Items`（`LessonItemSnapshot[]`、入手順）を足す。`ProduceSnapshot` の `OfferCards` の後に `Drinks`（`int[]`）・`PendingDrinkId`・`ProduceItems`（`int[]`）を足す。「作成と復元」の `ICardCatalog` を `ProduceCatalog` にする（引数の名前は `catalog`）。「持続効果の由来の見つけ方」は、「カード定義の」を「カードかドリンクの定義の」に、「カード ID の昇順に、通常版 → 強化版の順で面を見て」を「カード ID の昇順に通常版 → 強化版の順で面を見て、次にドリンク ID の昇順にドリンクを見て」に、`(CardId, Enhanced, EffectIndex)` を `(OriginKind, OriginId, Enhanced, EffectIndex)` にする |
| 同じページの 8章・実装メモ | 状態の表の `Lesson` の中身に「育成アイテムの残り回数」を足す。IF のコードに `DiscardDrinkAsync(DiscardDrinkRequest request)` を足し、「MVP では宣言しない」の並びから `DiscardDrinkAsync` を消す。`DiscardDrinkRequest` の「(MVP の後)」を消す。`Phase` の値の並びに `DrinkOrganize` を足す。`ProduceStateResponse` の表に `DrinkMasterIds`（`int[]`、枠の順）・`PendingDrinkMasterId`（`int`、無ければ 0）・`ProduceItemMasterIds`（`int[]`、入手順）の行を足す。実装メモの「`Apply` は、レッスン・試験の…」の拒否の並びから「・ドリンク」を消し、その文の後に「ドリンクの枠番号が範囲の外のときも、`ProduceEngine` が `InvalidArgument` を返す」を足す |
| `architecture/api-design.md` | 1章の「MVP で作らない RPC」の並びから `DiscardDrinkAsync` を消す。1.2 の後の「`StartAsync`・操作の 4 つ」を「操作の 5 つ」にする。1.3 の表の「操作の 4 つ（…・レッスンの行動）」の行は、クライアントがまだ呼ばないので変えない |
| `architecture/server/produce-server.md` | 3章の「バージョンの定数」を `StateVersion = 2`・`RuleVersion = 5` にし、履歴の並びに「ドリンク・育成アイテムを足したときに 4 → 5（`StateVersion` は 1 → 2）」を足す。「10 個の型」を「11 個の型」にし、「2026-12-24 に足した項目は、Blob では末尾に置く（既存のキーを動かさないため）」を足す。5章の見出し「操作の RPC」の並びに `DiscardDrinkAsync` を足す。6章の Request の表に `DiscardDrinkRequest`（`OperationNumber`、`SlotIndex`）の行を足す。`ProduceStateResponse` の `Result` の後に 3 項目を足し、`CardChoiceMasterIds` に「`Phase` が `CardOffer` のときだけ」を足す。`LessonDto` の末尾に `ProduceItemRemainingCounts`（`int[]`、`ProduceItemMasterIds` と同じ順、-1 は制限なし、キー 20）を足す。`UsableHand` の「Key は末尾の 19」を「Key は 19」にする。実装メモの「スナップショットの置き場」の「`From` に渡すカードのカタログは、エンジンの `ProduceCatalog.Cards` と同じインスタンス」を「`From` に渡すカタログは、エンジンの `ProduceCatalog` と同じインスタンス」にする |

## 4. タスク

### タスク 1: 保存の形を変える

参照: 3.1・3.2・3.3。

1. 3.1 の差分を 8 ファイルに当てる
2. 3.2 の差分を 5 ファイルに当てる
3. 3.3 の差分を 3 ファイルに当てる

境界の扱い: ドリンクと育成アイテムが 0 個なら空の配列を保存する。4 つ目が無ければ 0。残り回数 0 と -1 は、そのまま往復させる。`ProduceSnapshot.From` に渡すカタログは、エンジンに渡したものと同じインスタンスにする。

確かめ方: 5.1 のタスク 1 の行。

### タスク 2: 育成アイテムを持たせて発動させる

参照: 3.4・3.5。

1. 3.4 の差分を当てる
2. 3.5 のファイルを作る

境界の扱い: 候補が 0 なら、乱数を引かずに得ない。残り回数は、レッスン・試験・再挑戦のたびに上限へ戻る。`LimitPerLesson` が 0 なら -1 を渡す。

確かめ方: 5.1 のタスク 2 の行。

### タスク 3: DTO と RPC を足す

参照: 3.6・3.7。DTO の引数を変えると、サーバー・クライアントのテストが同時にビルドで落ちるので、1 タスクにまとめる。

1. 3.6 のファイルを作り、差分を当てる
2. 3.7 のファイルを作り、差分を当てる

境界の扱い: 進行中のセッションが無い応答は、配列を空、4 つ目を 0 にする。`CardChoiceMasterIds` は、局面が `CardOffer` でなければ空にする。この時点の `DiscardDrinkAsync` は、エンジンが受けないので `PRODUCE_INVALID_ARGUMENT` を返す。

確かめ方: 5.1 のタスク 3 の行。

### タスク 4: ドリンクを得る・使う・捨てる

参照: 3.8・3.9・3.10。

1. 3.8 の差分を当てる
2. 3.9 の差分を 6 ファイルに当てる
3. 3.10 のファイルを作る

境界の扱い:

| 場面 | 扱い |
|---|---|
| ドリンクの候補が 0 | 乱数を引かずに得ない |
| 3 つ持っていて 4 つ目を得た | `PendingDrinkId` に置き、`DrinkOrganize` へ進む。スキルカードの選択肢は先に引いて持つ |
| `DrinkOrganize` で枠 0〜2 を捨てた | その枠を消して前に詰め、4 つ目を末尾に入れる |
| `DrinkOrganize` で枠 3 を捨てた | 4 つ目を消す |
| 枠番号が範囲の外 | `InvalidArgument`。状態もストリームも変えない |
| 終了した後に捨てた | `UnexpectedPhase` |
| 再挑戦した | 試験の開始直前のドリンクに戻す |

テストが落ちたら、期待値を変えずに止まって報告する。

確かめ方: 5.1 のタスク 4 の行（「4・5」）。

### タスク 5: `EffectGroupBuilder` を改名する

参照: 3.11。

1. `git mv` で `EffectGroupBuilder.cs` と `EffectGroupBuilder.cs.meta` を `EffectGroupFactory.cs`・`EffectGroupFactory.cs.meta` にする
2. 3.11 の差分を当てる

境界の扱い: 動きは変えない。`.meta` の GUID を変えない。

確かめ方: 5.1 のタスク 5 の行（「4・5」）。

### タスク 6: Unity の確認と wiki

参照: 3.12。進行役が行う。コマンドは [running-unity](../../.claude/skills/running-unity/SKILL.md)。

1. `client/uta` で `unity recompile --format json` を回す。作られた `DiscardDrinkRequest.cs.meta` をコミットに入れる
2. EditMode のテストを全件回す
3. ローカルのサーバーを、この変更のコードで起動する。手順は [unity7-evaluation.md](../wiki/architecture/unity7-evaluation.md) 4章
4. PlayMode のテストを全件回し、サーバーを止める
5. 3.12 のとおり wiki を直す

確かめ方: 5.1 のタスク 6 の行。

## 5. 動作検証

### 5.1 タスクごとの確かめ方

タスク 1〜5 は、`dotnet build Uta.slnx -warnaserror` が警告 0・エラー 0 で終わること。サーバーのテストは Docker が要る。

| タスク | コマンド | 期待する結果 |
|---|---|---|
| 1 | `dotnet test --project shared/Uta.Shared.Domain.Tests` | 失敗 0（573 件） |
| 1 | `dotnet test --project server/Uta.Server.Tests` | 失敗 0（328 件） |
| 2 | `dotnet test --project shared/Uta.Shared.Domain.Tests` | 失敗 0（584 件） |
| 2 | `dotnet test --project server/Uta.Server.Tests` | 失敗 0（328 件） |
| 3 | `dotnet test --project shared/Uta.Shared.Domain.Tests` | 失敗 0（584 件） |
| 3 | `dotnet test --project server/Uta.Server.Tests` | 失敗 0（332 件） |
| 4・5 | `dotnet test --project shared/Uta.Shared.Domain.Tests` | 失敗 0（616 件） |
| 4・5 | `dotnet test --project server/Uta.Server.Tests` | 失敗 0（334 件） |
| 6 | `unity recompile --format json` | エラー 0 |
| 6 | EditMode のテスト（全件） | 失敗 0（629 件） |
| 6 | PlayMode のテスト（全件。ローカルのサーバーが要る） | 失敗 0。`ProduceShortestScenarioTests` が走っていること |
| 6 | `python -I .claude/skills/linting-wiki/lint_wiki.py` | 終了コード 0 |

件数は、ほかの PR が先に入ると変わる。合否は、失敗 0 と、5.2 のテストが走っていることで決める。

### 5.2 足すテストケース

| テスト | 見ること | タスク |
|---|---|---|
| `ProduceSnapshotTests` に足す 6 件 | ドリンク由来の持続効果、育成アイテムの残り回数、ドリンクと 4 つ目が、写して戻しても同じ。知らない ID と不正な由来の種類を弾く | 1 |
| `ProduceStateSerializerTests.Serializer_DrinksAndItems_RoundTrip` | 足した項目が、サーバーの保存の往復で落ちない | 1 |
| `ProduceEngineItemTests`（11 件） | 固有育成アイテムだけを持って始まる。残り回数がレッスンと再挑戦のたびに戻る。制限なしは毎ターン発動する。中間試験の合格で、候補から引く。候補が 0 なら引かない | 2 |
| `ProduceResponseMapperTests`（4 件） | 選択肢は `CardOffer` のときだけ返す。ドリンク・4 つ目・育成アイテム・残り回数を返す。セッションが無ければ空 | 3 |
| `ProduceEngineDrinkTests`（22 件） | 支給とクリア報酬の入手、引く順番、候補 0。4 つ目で整理に入り、捨てた後の局面。どの局面でも捨てられ、終了後は拒否する。使うと効果が出て枠が消える。パーフェクトで終わる。再挑戦で戻る | 4 |
| `ProduceSnapshotTests.RoundTrip_UseDrinks_SameState`（4 件） | ドリンクを使いながら最後まで進め、どの操作の後でも、写して戻した状態が同じ | 4 |
| `ProduceReplayTests.Replay_DrinksAndDrawingItem_SameStateAsOriginal`（3 件） | カードを引くドリンクと育成アイテムを混ぜても、同じシードと操作列で同じ状態になる | 4 |
| `ProduceCatalogTests` に足す 3 件 | `Plan` が `Nothing`、`LimitPerLesson` が負、発動条件が不正な行を弾く | 4 |
| `ProduceCatalogFactoryTests.Create_FromMaster_DrinkAndItemContents` | サーバーのバイナリから、効果と発動条件の中身が読める | 4 |
| `ProduceOperationTests.DiscardDrinkAndUseDrink_Accepted_RemovesDrink` | RPC でドリンクを捨てて使い、枠が減る。範囲の外の枠番号は `PRODUCE_INVALID_ARGUMENT` | 4 |

PlayMode のテストは足さない。クライアントの画面と遷移のコードを変えないため。最短シナリオの既存のテストで、変えた DTO の通信を確かめる。

### 5.3 受け入れ

全部のタスクが終わった後に、進行役が 0.1 を回す。画面は 3 本目で作るので、Editor で遊ぶ確かめはしない。

## 6. 未決事項

なし

## 7. 実装メモ

| タスク | 状態 | コミット | 計画とのズレ・確認できていないこと |
|---|---|---|---|
| 1 | 済 | ffdde24 | ズレなし |
| 2 | 済 | 48ec37e | ズレなし |
| 3 | 済 | a3dcad3 | ズレなし。Unity 側のコンパイルはタスク 6 で確かめる |
| 4 | 済 | f201aab | ズレなし |
| 5 | 済 | d7bb412 | ズレなし |
| 6 | 済 | 02c20fc | `unity recompile` エラー 0、EditMode 629 件・PlayMode 4 件（`ProduceShortestScenarioTests` を含む）失敗 0、Lint エラー 0。`DiscardDrinkRequest.cs.meta` は、Editor を先に開いたのでタスク 5 のコミットに入った。IL2CPP は回していない |
| レビュー | 済 | - | client・server・shared とも Critical 0・Important 0。Minor 5 件のうち、wiki の古い記述 1 件（lesson-phases.md 6.4、produce-domain.md 5章）は直した。残りは下 |

コードレビューの Minor で、残したもの:

- 局面 `DrinkOrganize` を、RPC と DB を通して必ず通る結合テストが無い。再開のテストの比較にも、足した 4 項目（ドリンク・4 つ目・育成アイテム・残り回数）が無い
- 再生のテストと、ドリンクを使う往復のテストが、整理の局面と中間試験での育成アイテムの入手を通らない（`ProduceEngineDrinkTests`・`ProduceEngineItemTests` は通る）
- `Choose_UnsupportedKind_Rejected` の `DiscardDrink` の行と `Lesson_Command_UseDrink_Rejected` は、名前が今の拒否の理由（枠番号が範囲の外）と合わない
- 3 本目の計画に入れる: `ProduceMapperTests.ToStateResult_MapsAllFields` で、足した 4 項目に空でない値を渡して確かめる
