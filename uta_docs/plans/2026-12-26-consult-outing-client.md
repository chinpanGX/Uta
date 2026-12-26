---
title: 実装計画: 相談・おでかけ 2/2 画面
status: draft
updated: 2026-12-26
spec: ../wiki/architecture/screen-design.md, ../wiki/architecture/server/produce-server.md, ../wiki/systems/produce.md
---

# 実装計画: 相談・おでかけ 2/2 画面

育成pt・相談・おでかけを、クライアントの画面で使えるようにする。画面の決まりは [screen-design.md](../wiki/architecture/screen-design.md) 7.6.1、DTO は [produce-server.md](../wiki/architecture/server/produce-server.md) 6.1 の段 A。前提は [1/2](2026-12-26-consult-outing-server.md)。全体は [索引](2026-12-26-ingame-logic-index.md)。

## この計画で決めたこと

1. **Application の型と応答の写し → おでかけ → カードを選ぶ → 相談 → 通しの確認、の順に作る。**
2. **`ProduceStateResult`・`ProduceChange` に足す引数は、最後に置いて省略できるようにする。** 既にあるテストの組み立てを変えないため
3. **カードを選ぶ画面の表示の値は、2 つの Presenter で同じ `CardSelectDtoFactory` が作る。** View は 1 つ（`CardSelectModal`）
4. **`CardSelectModal` の一覧は縦スクロールにする。** デッキは 20 枚を超えるため、`DeckListModal` と同じ高さ（1200）の枠に入れる
5. **相談の品の行は、ボタンの部品（`Parts/Button.prefab`）で出す。** 説明文は確認のダイアログに出すので、行には名前と値段だけを出す
6. **アビリティで上がった値を出すダイアログは、この計画では作らない。** アビリティで値が変わるのは段 B からなので、[サポートカードの発動 2/2](2026-12-26-support-activation-client.md) で作る。1 ターン目に育成アイテムで回復した体力も、それまで差に出さない。例外は「カードを選ぶ・選ばない」で、新しい Presenter なので初めから差も出す

## ユーザーの確認が要ること

**既存のテストの期待値を、3.7 の表のとおりに書き換えてよいか。** 推奨: 書き換える。ステータスの行に育成pt を足すことと、支給のダイアログに育成pt を足すことが、画面の設計で決まっているため。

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
client/uta/Assets/Scripts/Presentation/Common/DisplayText.cs
client/uta/Assets/Scripts/Bootstrap/BootstrapEntry.cs
client/uta/Assets/Scripts/Editor/Prefabs/Screens/Produce/**
client/uta/Assets/Prefabs/Screens/Produce/**
client/uta/Assets/AddressableAssetsData/AssetGroups/Screens.asset
client/uta/Assets/Tests/EditMode/**
client/uta/Assets/Tests/PlayMode/**
```

### 0.3 止まる条件

```gate-stop
- 仕様・ADR と食い違った、仕様に書いていない挙動を決める必要が出た
- テストを消す・緩める・スキップする、許容値を緩めたくなった
- 3.7 の「期待値の書き換え」の表に無い期待値を書き換える必要が出た
- 変更してよい範囲（0.2。この計画のファイルと 0.4 のページは含む）の外を変える必要が出た（server・shared・masterdata は範囲の外）
- 受け入れ条件（0.1）が、直しても通らない
```

### 0.4 wiki・ADR の更新対象

```gate-wiki
uta_docs/wiki/architecture/screen-design.md
uta_docs/wiki/overview/screen-wireframes.md
uta_docs/wiki/overview/game-spec.md
uta_docs/wiki/systems/produce.md
```

## 1. 目的と前提

- 関係する ADR: [0009](../wiki/decisions/0009-client-stack.md)（層と DI）、[0022](../wiki/decisions/0022-client-external-concretes-in-infrastructure.md)（DTO は Infrastructure で詰め替える）
- 1/2 が `main` に入っていること
- C# は 9 の範囲。LINQ を使うなら ZLinq。新しい `.cs` は BOM 付き UTF-8・LF。`.meta` は Unity に作らせる
- Prefab は手で直さない。ビルダーを書いて `BuildAll` で作る
- 範囲外: サポートイベント・再抽選（段 B）、不調カード（段 C）、見た目の作り込み

## 2. 触るファイル

`A/` は `client/uta/Assets/Scripts/Application/Produce/`、`I/` は `…/Scripts/Infrastructure/Produce/`、`P/` は `…/Scripts/Presentation/Produce/`、`E/` は `…/Scripts/Editor/Prefabs/Screens/Produce/`、`T/` は `client/uta/Assets/Tests/EditMode/`、`TP/` は `client/uta/Assets/Tests/PlayMode/` を指す。

| タスク | 操作 | パス | 節 |
|---|---|---|---|
| 1 | 作成 | `A/` の `ProduceOuting.cs`・`ProduceOutingOption.cs`・`ProduceConsult.cs`・`ProduceConsultItem.cs`・`ProduceCardSelect.cs` | 3.1 |
| 1 | 変更 | `A/` の `ProduceStateResult.cs`・`ProduceChange.cs`・`IProduceUseCase.cs`、`I/` の `ProduceMapper.cs`・`ProduceUseCase.cs`、`client/uta/Assets/Scripts/Presentation/Common/DisplayText.cs`、`P/LessonDtoFactory.cs` | 3.1・3.2 |
| 1 | 変更 | `T/Fakes/FakeProduceUseCase.cs`・`T/Fakes/FakeProduceService.cs`・`T/Fakes/TestProduce.cs`、`T/` の `ProduceMapperTests.cs`・`ProduceUseCaseTests.cs`・`ProduceChangeTests.cs`・`DisplayTextCardTests.cs`・`DisplayTextTests.cs`・`LessonDtoFactoryTests.cs`・`Support/LessonTestData.cs` | 5.2 |
| 2 | 作成 | `P/OutingDtoFactory.cs`・`P/OutingPresenter.cs`、`T/OutingDtoFactoryTests.cs`・`T/OutingPresenterTests.cs` | 3.3 |
| 2 | 変更 | `P/` の `WeekDtoFactory.cs`・`WeekPresenter.cs`・`SupplyPresenter.cs`・`ExamResultPresenter.cs`、`E/WeekPageBuilder.cs`、`BootstrapEntry.cs`、対応する `T/` のテスト、`TP/ProduceDrinkTests.cs` | 3.2・3.3・3.7 |
| 3 | 作成 | `P/` の `CardSelectModal.cs`・`ICardSelectView.cs`・`CardSelectViewDto.cs`・`CardSelectRowViewDto.cs`・`CardSelectDtoFactory.cs`・`CardSelectPresenter.cs`、`E/CardSelectModalBuilder.cs`、`T/CardSelectDtoFactoryTests.cs`・`T/CardSelectPresenterTests.cs` | 3.4 |
| 3 | 変更 | `P/ProduceFlow.cs`、`BootstrapEntry.cs`、`T/ProduceFlowTests.cs`・`T/ProducePrefabTests.cs` | 3.4・3.6 |
| 4 | 作成 | `P/` の `ConsultPage.cs`・`IConsultView.cs`・`ConsultViewDto.cs`・`ConsultItemRowViewDto.cs`・`ConsultDtoFactory.cs`・`ConsultPresenter.cs`・`ConsultCardSelectArgs.cs`・`ConsultCardSelectPresenter.cs`、`E/ConsultPageBuilder.cs`、`T/ConsultDtoFactoryTests.cs`・`T/ConsultPresenterTests.cs`・`T/ConsultCardSelectPresenterTests.cs` | 3.5 |
| 4 | 変更 | `P/ProduceFlow.cs`・`P/WeekPresenter.cs`、`BootstrapEntry.cs`、`T/ProduceFlowTests.cs`・`T/WeekPresenterTests.cs`・`T/ProducePrefabTests.cs` | 3.5・3.6 |
| 2〜4 | 生成 | `client/uta/Assets/Prefabs/Screens/Produce/` の `CardSelectModal.prefab`・`ConsultPage.prefab`・`WeekPage.prefab`、`Screens.asset` | `BuildAll` が書く |
| 5 | 作成 | `TP/ConsultScreenTests.cs`・`TP/ProduceConsultTests.cs` | 5.2 |
| 5 | 変更 | 0.4 の wiki | 3.8 |

## 3. 型とシグネチャ

### 3.1 Application と Infrastructure

どれも `sealed class`。コンストラクターの引数は下の順で、同名の読み取り専用のプロパティを持つ。並びが `null` なら `ArgumentNullException`（既にある型と同じ）。

```csharp
ProduceOutingOption(int index, int ptCost, int hpRecoverPercent, OutingEffect effect, bool selectable)
ProduceOuting(int outingEventId, IReadOnlyList<ProduceOutingOption> options)
ProduceConsultItem(int index, bool isDrink, int masterId, int price, bool discounted, bool sold, bool selectable)
ProduceConsult(IReadOnlyList<ProduceConsultItem> items, int enhanceCost, int removeCost, bool enhanceUsed, bool removeUsed,
    IReadOnlyList<int> enhanceableInstanceIds, IReadOnlyList<int> removableInstanceIds)
ProduceCardSelect(OutingEffect effect, IReadOnlyList<int> instanceIds)
```

- `ProduceStateResult`: コンストラクターの最後に `int producePt = 0, ProduceOuting outing = null, ProduceConsult consult = null, ProduceCardSelect cardSelect = null`。プロパティは `ProducePt`・`Outing`・`Consult`・`CardSelect`
- `ProduceChange`: コンストラクターの最後に `int producePt = 0`。プロパティ `ProducePt`。`IsEmpty` は 5 つとも 0。`Create` は `cur.ProducePt - prev.ProducePt` を入れる
- `LessonDtoFactory.LessonEndText` の `new ProduceChange(…)` に `c.ProducePt` を足す
- `ProduceMapper.ToStateResult`: 4 つを写す。DTO が `null` なら `null`
- `TestProduce.StateResult`・`StateResponse`: 同じ 4 つを、省略できる引数で最後に足す
- `LessonTestData.State`: 最後に `int producePt = 0` を足す
- `FakeProduceService` の記録: `ExecuteConsultAction:<Kind>:<ItemIndex>:<CardInstanceId>`・`SelectCard:<CardInstanceId>`

`IProduceUseCase` に足すもの（`ProduceUseCase` は `DiscardDrinkAsync` と同じ形で書く）:

| メソッド | 送るもの |
|---|---|
| `UniTask<ProduceStepResultKind> ConsultExchangeAsync(int itemIndex)` | `ExecuteConsultActionAsync(new ExecuteConsultActionRequest(op, ConsultActionKind.Exchange, itemIndex, 0))` |
| `UniTask<ProduceStepResultKind> ConsultEnhanceAsync(int cardInstanceId)` | 同じ RPC。`Enhance, 0, cardInstanceId` |
| `UniTask<ProduceStepResultKind> ConsultRemoveAsync(int cardInstanceId)` | 同じ RPC。`Remove, 0, cardInstanceId` |
| `UniTask<ProduceStepResultKind> ConsultFinishAsync()` | 同じ RPC。`Finish, 0, 0` |
| `UniTask<ProduceStepResultKind> SelectCardAsync(int cardInstanceId)` | `SelectCardAsync(new SelectCardRequest(op, cardInstanceId))` |
| `UniTask<ProduceStepResultKind> DeclineCardSelectAsync()` | 同じ RPC。`cardInstanceId` は 0 |

`FakeProduceUseCase` の記録は `ConsultExchange:<index>`・`ConsultEnhance:<id>`・`ConsultRemove:<id>`・`ConsultFinish`・`SelectCard:<id>`・`DeclineCardSelect`。

### 3.2 共通の文と、既にある画面

- `DisplayText.Change`: 体力の次に `AppendChange(builder, "育成pt", change.ProducePt)`
- `DisplayText` に `public static string JoinBlocks(string first, string second)` を足す。どちらかが `""` ならもう片方を返し、両方あれば `first + "\n\n" + second`
- `WeekDtoFactory.Create`: 「体力」の行の次に `$"育成pt {state.ProducePt}"`。`WeekChoiceKind.Outing` は「おでかけ」、`Consult` は「相談」
- `WeekPageBuilder`: `StatusText` の高さを 300 から 360 にする（1 行増えるため）
- `SupplyPresenter.ReceiveAsync`: 出す文を、次の式に替える

```csharp
var current = produceSessionState.Current;
var change = before == null || current == null ? "" : DisplayText.Change(ProduceChange.Create(before, current));
var text = DisplayText.JoinBlocks(change, drinkDtoFactory.GainedText(before, current));
```

- `ExamResultPresenter.ShowGainedItemAsync`: 名前を `ShowGainedAsync` に替える。出す文は `DisplayText.JoinBlocks(育成pt の差, produceItemDtoFactory.GainedText(…))`。育成pt の差は `DisplayText.Change(new ProduceChange(0, 0, 0, 0, current.ProducePt - before.ProducePt))` で、`before` か `current` が `null` なら `""`

### 3.3 おでかけ

`OutingDtoFactory(Uta.MasterData.MemoryDatabase memoryDatabase, DrinkDtoFactory drinkDtoFactory)`:

| メソッド | 返すもの |
|---|---|
| `ClassViewDto Create(ProduceStateResult state)` | 見出し `<イベントの Name>　育成pt N　体力 X / Y`。選択肢は `ClassOptionRowViewDto(o.Index, OptionLabel(o), o.Selectable)`。`state.Outing` が `null` なら見出し「おでかけ」と空の並び |
| `string OptionLabel(ProduceOutingOption o)` | `<コスト>: 体力回復 P%` に、追加の効果があれば ` / <効果>`。コストは 0 なら「コストなし」、ほかは `育成pt N` |
| `string ConfirmText(ProduceOutingOption o)` | `OptionLabel(o) + " を選びます。よろしいですか？"` |
| `string ResultText(ProduceStateResult prev, ProduceStateResult cur)` | `DisplayText.JoinBlocks(DisplayText.Change(ProduceChange.Create(prev, cur)), drinkDtoFactory.GainedText(prev, cur))` |

効果の文: `Drink`「ドリンク 1 つ」、`CardOffer`「スキルカードを獲得」、`EnhanceCard`「スキルカードを 1 枚強化」、`RemoveCard`「スキルカードを 1 枚削除」、`ChangeCard`「スキルカードを 1 枚チェンジ」。

`OutingPresenter` は、`ClassPresenter` と同じ形で書く。`[AssetAddress(nameof(ClassPage))]`、View は `ClassPage`・`IClassView`、`IScreenWithArgs<WeekSlotArgs>`。違うのは、`ClassDtoFactory` が `OutingDtoFactory` になること、選択肢を `state.Outing.Options`（`Outing` が `null` なら何もしない）から探すこと、結果の文が `ResultText` になること。

`WeekPresenter.ChooseActionAsync` に `case WeekChoiceKind.Outing:` を足す。`PushPageAsync<OutingPresenter, WeekSlotArgs>(new WeekSlotArgs(slotIndex), playAnimation: false)`。

### 3.4 カードを選ぶ

```csharp
public sealed class CardSelectRowViewDto { public CardSelectRowViewDto(int instanceId, SkillCardRowViewDto card); /* 同名のプロパティ */ }
public sealed class CardSelectViewDto { public CardSelectViewDto(string title, IReadOnlyList<CardSelectRowViewDto> cards, string closeLabel); /* 同名のプロパティ */ }
public interface ICardSelectView
{
    void Set(CardSelectViewDto dto);
    event Action<int> CardClicked;   // インスタンス ID
    event Action CloseClicked;       // 「選ばない」「やめる」
}
```

`CardSelectDtoFactory(SkillCardRowDtoFactory skillCardRowDtoFactory)`:

| メソッド | 返すもの |
|---|---|
| `CardSelectViewDto Create(ProduceStateResult state)` | 見出しは `EnhanceCard`「強化するスキルカードを選ぶ」、`RemoveCard`「削除するスキルカードを選ぶ」、`ChangeCard`「チェンジするスキルカードを選ぶ」。行は `state.CardSelect.InstanceIds` の順。閉じるボタンは「選ばない」。`state.CardSelect` が `null` なら `ArgumentException` |
| `CardSelectViewDto CreateConsult(ProduceStateResult state, bool enhance)` | 見出しは上の強化・削除と同じ。行は `state.Consult` の `EnhanceableInstanceIds` か `RemovableInstanceIds`。閉じるボタンは「やめる」。`state.Consult` が `null` なら `ArgumentException` |
| `string ConfirmText(ProduceStateResult state, CardSelectRowViewDto row)` | `<Title> を強化します。よろしいですか？`。削除は「を削除します。」、チェンジは「をチェンジします。」 |
| `string ConsultConfirmText(ProduceStateResult state, bool enhance, CardSelectRowViewDto row)` | `<Title> を強化します。育成pt N を使います。よろしいですか？`。N は `EnhanceCost` か `RemoveCost` |
| `string ResultText(ProduceStateResult prev, ProduceStateResult cur, int selectedInstanceId)` | `JoinBlocks(チェンジの文, DisplayText.Change(ProduceChange.Create(prev, cur)))` |

- 行の表示は、`state.Deck` から引いたカードを、今の強化の状態のまま `SkillCardRowDtoFactory.Create(CardId, Enhanced)` で作る。デッキに無い ID は並べない
- チェンジの文: `prev.CardSelect.Effect` が `ChangeCard` で、`selectedInstanceId` が 0 でないときだけ `<A の Title> が <B の Title> になりました`。A は `prev.Deck` の `selectedInstanceId`。B は `cur.Deck` のうち `prev.Deck` に無いインスタンス ID の、最も小さいもの。B が無ければ `""`

`CardSelectModal`: フィールドは `titleText`（`TMP_Text`）・`cardList`（`RectTransform`。縦スクロールの Content）・`cardRowPrefab`（`SkillCardRowView`）・`closeButton`（`ButtonView`）。`Set` は `CardOfferModal.Set` と同じ形で、行の名前は `"Card" + InstanceId`。`closeButton.SetLabel(dto.CloseLabel)`。

`CardSelectModalBuilder`（`Order` 2000）: `CardOfferModalBuilder` と同じ形で、パネルの子を次の順に置く。`TitleText`（`ScreenLayout.Title`、高さ 84）、`CardScroll`（`PrefabBuildUtil.AddScrollList` と、`DeckListModalBuilder` と同じ `SetLayout(…, minHeight: 1200f, preferredHeight: 1200f)`）、`CloseButton`（「選ばない」、`ButtonStyle.Secondary`）。

`CardSelectPresenter`（`[AssetAddress(nameof(CardSelectModal))]`、`IPresenter`）は、`CardOfferPresenter` と同じ形で書く。

- `PickAsync(int instanceId)`: 行に無い ID なら何もしない → `ConfirmText` で確認 → `SelectCardAsync(instanceId)` → `Succeeded` で `ResultText` が `""` でなければ `ShowInfoAsync` → `HandleStepAsync`
- `CloseAsync()`: 「選ばずに進みます。払ったコストは戻りません。よろしいですか？」→ `DeclineCardSelectAsync()` → `Succeeded` で `ResultText(…, 0)` が `""` でなければ `ShowInfoAsync` → `HandleStepAsync`
- 操作の前の状態は、送る前に `produceSessionState.Current` を変数に取る

### 3.5 相談

```csharp
public sealed class ConsultItemRowViewDto { public ConsultItemRowViewDto(int index, string label, bool enabled, string confirmText); /* 同名のプロパティ */ }
public sealed class ConsultViewDto
{
    public ConsultViewDto(string header, IReadOnlyList<ConsultItemRowViewDto> items, string enhanceLabel, bool enhanceEnabled, string removeLabel, bool removeEnabled);   // 同名のプロパティ
}
public interface IConsultView
{
    void Set(ConsultViewDto dto);
    event Action<int> ItemClicked;   // ConsultItem の Index
    event Action EnhanceClicked;
    event Action RemoveClicked;
    event Action FinishClicked;
    event Action MenuClicked;
}
public sealed class ConsultCardSelectArgs { public ConsultCardSelectArgs(bool enhance); public bool Enhance { get; } }
```

`ConsultDtoFactory(SkillCardRowDtoFactory skillCardRowDtoFactory, DrinkDtoFactory drinkDtoFactory, Uta.MasterData.MemoryDatabase memoryDatabase)` の `ConsultViewDto Create(ProduceStateResult state)`:

- 見出し: `相談　育成pt N`
- 品の行: `<Title>　Npt`。割引なら ` （30% 引き）`、交換済みなら `（交換済み）` を足す。両方なら `（30% 引き）（交換済み）` の順。カードは未強化の `Title`、ドリンクは `DrinkDtoFactory.Create` の `Title`。割引の % は `Uta.MasterData` の `ConsultSetting` から読む
- 品の行が押せるかは、`ProduceConsultItem.Selectable`
- 品の `confirmText`: `<Title>\n<Costs>\n<Description>\n\n育成pt N と交換します。よろしいですか？`
- 強化のボタン: `スキルカードを強化（Npt）`。押せるのは、`EnhanceUsed` が偽、`ProducePt >= EnhanceCost`、`EnhanceableInstanceIds` が 1 つ以上、のすべてを満たすとき。削除も同じ形
- `state.Consult` が `null` なら `ArgumentException`

`ConsultPage`: フィールドは `header`（`HeaderView`）・`menuButton`・`itemList`（`RectTransform`。縦スクロールの Content）・`itemButtonPrefab`（`ButtonView`）・`enhanceButton`・`removeButton`・`finishButton`。`Set` は `ClassPage.Set` と同じ形で、行の名前は `"Item" + Index`。

`ConsultPageBuilder`（`Order` 2000）: `WeekPageBuilder` と同じく `AddHeaderWithoutBack(body, "相談")` と `AddMenuButton`。`main` の子は `ItemScroll`（`AddScrollList`）、`EnhanceButton`・`RemoveButton`（`ButtonStyle.Secondary`）、`FinishButton`（「相談を終える」、`ButtonStyle.Primary`）の順。

`ConsultCardSelectPresenter` は `CardSelectPresenter`（3.4）と同じ形。`InitializeAsync` で `CreateConsult(Current, args.Enhance)` を `Set` し、行に無い ID が来たら何もしない。

`ConsultPresenter`（`[AssetAddress(nameof(ConsultPage))]`、`IPresenter`）。引数は View、`ProduceSessionState`、`ConsultDtoFactory`、`IProduceUseCase`、`ProduceFlow`、`ProduceMenu`、`DialogOpener`、`IScreenNavigator`。二重押しと例外の扱いは `WeekPresenter` と同じ。

| メソッド | すること |
|---|---|
| `ExchangeAsync(int index)` | 行が無いか押せないなら何もしない → `confirmText` で確認 → `ConsultExchangeAsync(index)` → `HandleStepAsync` |
| `OpenCardSelectAsync(bool enhance)` | そのボタンが押せないなら何もしない → `PushModalAsync<ConsultCardSelectPresenter, ConsultCardSelectArgs>(new ConsultCardSelectArgs(enhance), playAnimation: false)` |
| `FinishAsync()` | 「相談を終えます。よろしいですか？」→ `ConsultFinishAsync()` → `HandleStepAsync` |
| `OpenMenuAsync()` | `ProduceMenu.ShowAsync()` |

交換の後に `HandleStepAsync` を呼ぶと、局面が `Consult` のままなら `ShowCurrentAsync` がページを作り直す。4 つ目のドリンクなら `DrinkOrganize` の画面が出る。

`ConsultCardSelectPresenter`（`[AssetAddress(nameof(CardSelectModal))]`、`IPresenter`・`IScreenWithArgs<ConsultCardSelectArgs>`）。引数は View、`ConsultCardSelectArgs`、`ProduceSessionState`、`CardSelectDtoFactory`、`IProduceUseCase`、`ProduceFlow`、`DialogOpener`、`IScreenNavigator`。

- `PickAsync(int instanceId)`: `ConsultConfirmText` で確認 → `Enhance` なら `ConsultEnhanceAsync`、違えば `ConsultRemoveAsync` → `HandleStepAsync`
- `CloseAsync()`: `PopModalAsync(this, playAnimation: false)` だけ

`WeekPresenter.ChooseActionAsync` に `case WeekChoiceKind.Consult:` を足す。「相談に入ります。この週は、ほかの行動を選べなくなります。よろしいですか？」で確認 → `ChooseWeekActionAsync(slotIndex, -1, ParamKind.Nothing)` → `HandleStepAsync`。`Rest` と同じ形で、結果のダイアログは出さない。

### 3.6 局面の振り分けと DI

- `ProduceFlow.PushForPhaseAsync`: `ProducePhase.Consult` → `PushPageAsync<ConsultPresenter>(playAnimation: false)`、`ProducePhase.CardSelect` → `PushModalAsync<CardSelectPresenter>(playAnimation: false)`
- `BootstrapEntry`: `OutingDtoFactory`・`CardSelectDtoFactory`・`ConsultDtoFactory` を、`ClassDtoFactory` の次に `builder.Register<…>(Lifetime.Singleton)` で登録する
- 足すタスク: `OutingDtoFactory` はタスク 2、`CardSelect` の分岐と `CardSelectDtoFactory` はタスク 3、`Consult` の分岐と `ConsultDtoFactory` はタスク 4

### 3.7 期待値の書き換え

| タスク | テスト | 変更 |
|---|---|---|
| 2 | `WeekDtoFactoryTests` 37 行の `StatusLines` | `体力 30 / 30` の次に `育成pt 0` を足す |
| 2 | `WeekPresenterTests.Initialize_SetsDto`（129 行） | `体力 30 / 30,` の次に `育成pt 0,` を足す |
| 2 | `ProduceDrinkTests` の `FirstButtonMessages` と、得た数の数え方 | 支給の文が `育成pt +N` で始まるようになる。`FirstButtonMessages` に `育成pt +` を足す。数えるのは、`ドリンク「` か `育成pt +` で始まり、`ドリンク「` を含む文 |

### 3.8 wiki

- `screen-design.md`
  - 2章の表と 3章の注記の、相談・おでかけ・カードを選ぶの「未実装」を外す
  - 7.6 の局面と画面の対応に `Consult`・`CardSelect` を足す。支給と中間試験の合格の文を、育成pt の差も出す形に直す
  - 7.6.1 の見出しの「未実装」を「サポートカードの発動（アビリティで上がった値のダイアログを含む）・不調カードは未実装」に替える
  - 実装メモに、形・確かめた範囲・未確認を 1 項ずつ足す
- `game-spec.md`「上級の次」の 2 に「実装済み（日付、計画へのリンク）。次は 3」を足す。書き方は 1 と同じ。1 の「次は 2」は消す
- `produce.md`: 冒頭の「この順に作る」の文に、相談・おでかけが実装済みであることを足す。実装メモに 1 行足す
- `screen-wireframes.md`: 対応表の「PRD-09 は次点」を外す
- `systems/`・`overview/` を変えるので、この PR にはゲートが `needs-human` を付ける。マージはユーザーが行う

## 4. タスク

### タスク 1: Application の型と応答の写し

参照: 3.1、3.2 の最初の 2 項目。型・写し・`IProduceUseCase`・テストの偽物を足す。

### タスク 2: おでかけと、既にある画面の育成pt

参照: 3.2・3.3・3.6・3.7。`OutingDtoFactory` を `BootstrapEntry` に登録するところまで。

境界の扱い: おでかけでドリンクが 4 つ目なら、`GainedText` が 4 つ目の名前を出し、その後に整理の画面が出る。

### タスク 3: カードを選ぶ

参照: 3.4、3.6 のうち `CardSelect` の分。`BuildAll` の後、`client/uta/Assets/Fonts/NotoSansJP/` の差分は `git restore` で戻す（タスク 2・4 も同じ）。

境界の扱い: 再開で `CardSelect` から始まっても、同じ画面が出る。`Recovered` では結果の文を出さない。

### タスク 4: 相談

参照: 3.5、3.6 のうち `Consult` の分。

境界の扱い: 相談の強化・削除の一覧を「やめる」で閉じると、相談のページがそのまま残る。

### タスク 5: 通しの確認と wiki

参照: 3.8・5.2。進行役が行う。

## 5. 動作検証

### 5.1 タスクごとの確かめ方

コマンドは [running-unity](../../.claude/skills/running-unity/SKILL.md)。`client/uta` で、Editor を開いたまま回す。

| タスク | コマンド | 期待する結果 |
|---|---|---|
| 1 | `unity recompile --format json`、EditMode の全件 | エラー 0、失敗 0 |
| 2〜4 | 上の 2 つと、`unity command eval 'return Uta.Client.Editor.Prefabs.PrefabBuildCommands.BuildAll();'`、PlayMode の `Smoke` | `built <件数>` が返る（タスク 3・4 で 1 つずつ増える）。失敗 0 |
| 2 | ローカルのサーバーを上げて、`ProduceDrinkTests` | 失敗 0 |
| 5 | ローカルのサーバーを上げて、PlayMode の全件 | 失敗 0。`ProduceConsultTests` と `ConsultScreenTests` が走っている |
| 5 | `python -I .claude/skills/linting-wiki/lint_wiki.py`（リポジトリのルートで） | 終了コード 0 |

### 5.2 足すテストケース

| タスク | テスト | 見ること |
|---|---|---|
| 1 | `ProduceMapperTests` に 2 件 | 4 つの項目が写る。`null` の DTO は `null` のまま |
| 1 | `ProduceUseCaseTests` に 6 件 | 3.1 の表の 1 行ごとに、送る Request の中身 |
| 1 | `ProduceChangeTests`・`DisplayTextCardTests` に 1 件ずつ | 育成pt だけの差で `IsEmpty` が偽。`育成pt -50` と出る |
| 1 | `LessonDtoFactoryTests` に 1 件 | レッスン終了の文に `育成pt +30` が出る |
| 1 | `DisplayTextTests.JoinBlocks_*` に 3 件 | 片方が空の 2 通りと、両方ある場合 |
| 2 | `OutingDtoFactoryTests` に 4 件 | 見出し、`育成pt 50: 体力回復 30% / ドリンク 1 つ`、`コストなし: 体力回復 20%`、効果 5 種の文 |
| 2 | `OutingPresenterTests` に 5 件 | 選ぶ→確認→送信→結果→`HandleStep` の順。確認で「いいえ」。押せない選択肢。例外。破棄 |
| 2 | `WeekDtoFactoryTests`・`WeekPresenterTests` に 1 件ずつ | 「おでかけ」「相談」の名前。おでかけが `OutingPresenter` を Push する |
| 2 | `SupplyPresenterTests`・`ExamResultPresenterTests` に 1 件ずつ | 育成pt の差が、得たものの前に出る |
| 3 | `CardSelectDtoFactoryTests` に 5 件 | 見出し 3 種、相談の 2 種、確認の文、チェンジの文（増えたカードが 2 枚なら ID の小さい方）、選ばないときはチェンジの文が無い |
| 3 | `CardSelectPresenterTests` に 5 件 | 選ぶ、選ばない、確認で「いいえ」、例外、破棄 |
| 3・4 | `ProduceFlowTests` に 1 件ずつ | `PushModal:CardSelectPresenter`、`PushPage:ConsultPresenter` |
| 3・4 | `ProducePrefabTests` に 1 件ずつと、既にある表への行の追加 | フィールドが 3.4・3.5 の子を指す。`HeaderBackButton_ActiveOnlyWhereBackExists` に `ConsultPage` が偽 |
| 4 | `ConsultDtoFactoryTests` に 6 件 | 割引・交換済みの行、確認の文、強化のボタンが押せない 3 通り |
| 4 | `ConsultPresenterTests` に 6 件、`ConsultCardSelectPresenterTests` に 4 件 | 3.5 の表の 1 行ごと、確認で「いいえ」、例外。強化と削除で送る先が違う。「やめる」は何も送らない |
| 4 | `WeekPresenterTests` に 1 件 | 相談が、確認の後に送信して `HandleStep` を呼ぶ |
| 5 | `ConsultScreenTests`（PlayMode・`Smoke`）に 2 件 | `DrinkOrganizeScreenTests` と同じ形。局面 `Consult`（品 8、うち割引 1・交換済み 1）で 8 行が並び、交換済みの行が押せない。局面 `CardSelect` で、渡したカードの枚数だけ行が並ぶ |
| 5 | `ProduceConsultTests.Intermediate_OutingAndConsult_Finish`（PlayMode・`Server`） | 下の手順 |

`ProduceConsultTests` の手順（`ProduceDrinkTests` と同じ組み立て。300 秒まで）:

1. 中級（`ScenarioId` 3）を始める。初級は、相談の前に中間試験で終わるので使わない
2. 週の画面は「おでかけ」（まだ選んでいないとき）→「相談」（まだ終えていないとき）→「支給」→「レッスン」→「授業」の順に、最初に押せるものを押す。3 週がおでかけ、5 週が相談になる
3. レッスンは `SkipButton` で送る。スキルカード獲得は「受け取らない」。ドリンクの整理は 1 番目を捨てる
4. 授業とおでかけの画面は、押せる選択肢のうち最後のものを押す
5. `CardSelectModal` は `Panel/CardScroll/Viewport/Content` の 1 枚目を押す（行のルートの `UnityEngine.UI.Button`。`ButtonView` ではない）
6. `ConsultPage` は、このテストでまだ 1 回も交換しておらず、押せる品があれば最初の品を押す。無ければ `FinishButton` を押す
7. 0 番のボタンを押すダイアログは、`ProduceDrinkTests.FirstButtonMessages` の文に、次を足したもの。始まりが `歌唱 +`・`律動 +`・`表現 +`・`体力 `・`育成pt `・`相談に入ります。`・`相談を終えます。`。終わりが `よろしいですか？`。文の中に ` になりました` を含むもの
8. おでかけを 1 回選び、相談を 1 回終えたら成功。終えたことは、`相談を終えます。` で 0 番を押した後、局面が `Consult` でなくなったことで見る

育成pt が足りず、品を交換しないまま終わることが多い。交換・強化・削除の通信は、1/2 の `ProduceOperationTests` と、この計画の EditMode のテスト、5.3 の手順で見る。

### 5.3 受け入れ

1. 0.1 を全部回す
2. Editor で遊ぶ確かめは、ユーザーに頼む。頼めなければ、PR に「未検証」と書く
   1. ローカルのサーバーを起動し、Play を押して中級を始める
   2. 1 週と 4 週のレッスンはクリアし、2 週は「支給」を選ぶ。5 週までに育成pt が 100 以上たまる
   3. 3 週で「おでかけ」を押す。選択肢が 3 つ並ぶ。「コストなし」のものを選ぶ
   4. 5 週で「相談」を押す。品が 8 つ並び、文字が切れていない
   5. 「スキルカードを強化」を押す。一覧がスクロールでき、「やめる」で相談に戻る
   6. もう一度押して 1 枚選ぶ。確認の後、見出しの育成pt が 100 減り、強化のボタンが押せなくなる
   7. 相談を終えて進める。次の「おでかけ」で 50pt のものを選ぶと、結果に育成pt の差が出る

## 6. 未決事項

なし（「ユーザーの確認が要ること」を除く）

## 7. 実装メモ

（実装のときに書く）
