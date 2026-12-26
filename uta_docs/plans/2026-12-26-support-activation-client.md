---
title: 実装計画: サポートカードの発動 2/2 画面
status: draft
updated: 2026-12-26
spec: ../wiki/architecture/screen-design.md, ../wiki/architecture/server/produce-server.md, ../wiki/systems/idol-support.md
---

# 実装計画: サポートカードの発動 2/2 画面

サポートイベント・スキルカードサポート・再抽選・信頼度を画面に出す。画面の決まりは [screen-design.md](../wiki/architecture/screen-design.md) 7.6.1 の「サポートカードの発動」と「結果の表示」、DTO は [produce-server.md](../wiki/architecture/server/produce-server.md) 6.1 の段 B。前提は [1/2](2026-12-26-support-activation-server.md)。全体は [索引](2026-12-26-ingame-logic-index.md)。

## この計画で決めたこと

1. **応答の写し → サポートイベントとアビリティの差 → レッスンの画面 → 再抽選と信頼度 → サポートカードの詳細、の順に作る。**
2. **サポートイベントの文は、新しい `SupportEventDtoFactory` が作り、`ProduceFlow` が出す。** 局面の画面を出す所が 1 か所だけなので、Presenter ごとに書かずに済む
3. **`ProduceStateResult`・`ProduceLesson`・`ProduceEndResult` に足す引数は、最後に置いて省略できるようにする。**
4. **サポートイベントのダイアログの 1 行目は「サポートイベント」にする。** PlayMode のテストが、文の始まりで見分けられるようにするため

## ユーザーの確認が要ること

**既存のテストの期待値を、3.7 の表のとおりに書き換えてよいか。** 推奨: 書き換える。サポートカードの詳細から番号を外すと、画面の設計で決めたため。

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
client/uta/Assets/Scripts/Presentation/Owned/SupportDetailDtoFactory.cs
client/uta/Assets/Scripts/Presentation/Common/DisplayText.cs
client/uta/Assets/Scripts/Bootstrap/BootstrapEntry.cs
client/uta/Assets/Scripts/Editor/Prefabs/Screens/Produce/CardOfferModalBuilder.cs
client/uta/Assets/Prefabs/Screens/Produce/CardOfferModal.prefab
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
uta_docs/wiki/overview/game-spec.md
uta_docs/wiki/systems/idol-support.md
uta_docs/wiki/systems/produce.md
```

## 1. 目的と前提

- 関係する ADR: [0009](../wiki/decisions/0009-client-stack.md)、[0022](../wiki/decisions/0022-client-external-concretes-in-infrastructure.md)
- 1/2 と、相談・おでかけの [2/2](2026-12-26-consult-outing-client.md) が `main` に入っていること
- 言語とファイルの決まりは [索引](2026-12-26-ingame-logic-index.md)。Prefab は手で直さない
- 範囲外: 所持アイドルの一覧の信頼度、アビリティの名前を出す表示、不調カード

## 2. 触るファイル

`A/` は `client/uta/Assets/Scripts/Application/Produce/`、`I/` は `…/Scripts/Infrastructure/Produce/`、`P/` は `…/Scripts/Presentation/Produce/`、`T/` は `client/uta/Assets/Tests/EditMode/`、`TP/` は `client/uta/Assets/Tests/PlayMode/` を指す。

| タスク | 操作 | パス | 節 |
|---|---|---|---|
| 1 | 作成 | `A/ProduceSupportEvent.cs` | 3.1 |
| 1 | 変更 | `A/` の `ProduceStateResult.cs`・`ProduceLesson.cs`・`ProduceEndResult.cs`・`IProduceUseCase.cs`、`I/` の `ProduceMapper.cs`・`ProduceUseCase.cs`、`T/Fakes/FakeProduceUseCase.cs`・`T/Fakes/TestProduce.cs`、`T/` の `ProduceMapperTests.cs`・`ProduceUseCaseTests.cs` | 3.1 |
| 2 | 作成 | `P/SupportEventDtoFactory.cs`、`T/SupportEventDtoFactoryTests.cs` | 3.2 |
| 2 | 変更 | `P/` の `ProduceFlow.cs`・`WeekPresenter.cs`・`ConsultPresenter.cs`・`ConsultCardSelectPresenter.cs`・`CardOfferPresenter.cs`、`DisplayText.cs`、`BootstrapEntry.cs`、`T/Fakes/FakeProduceFlow.cs`、`T/` の `ProduceFlowTests.cs`・`ProduceEntryTests.cs`・`ProduceMenuTests.cs`・`WeekPresenterTests.cs`・`ConsultPresenterTests.cs`・`ConsultCardSelectPresenterTests.cs`・`CardOfferPresenterTests.cs`・`DisplayTextTests.cs` | 3.2・3.3 |
| 3 | 変更 | `P/LessonDtoFactory.cs`・`P/LessonPresenter.cs`、`T/LessonDtoFactoryTests.cs`・`T/LessonPresenterTests.cs` | 3.4 |
| 4 | 変更 | `P/` の `ICardOfferView.cs`・`CardOfferViewDto.cs`・`CardOfferModal.cs`・`CardOfferDtoFactory.cs`・`CardOfferPresenter.cs`・`ProduceResultDtoFactory.cs`、`CardOfferModalBuilder.cs`、`T/` の `CardOfferDtoFactoryTests.cs`・`CardOfferPresenterTests.cs`・`ProduceResultDtoFactoryTests.cs`・`ProducePrefabTests.cs` | 3.5 |
| 4 | 生成 | `CardOfferModal.prefab` | `BuildAll` が書く |
| 5 | 変更 | `SupportDetailDtoFactory.cs`、`DisplayText.cs`、`T/SupportDetailDtoFactoryTests.cs`・`T/DisplayTextTests.cs` | 3.6・3.7 |
| 6 | 作成 | `TP/CardOfferScreenTests.cs` | 5.2 |
| 6 | 変更 | 0.4 の wiki | 3.8 |

## 3. 型とシグネチャ

### 3.1 Application と Infrastructure

```csharp
public sealed class ProduceSupportEvent { public ProduceSupportEvent(int supportCardId, int order, SupportEventKind kind, int value, int gainedId); /* 同名のプロパティ */ }
```

- `ProduceStateResult`: 最後に `IReadOnlyList<ProduceSupportEvent> supportEvents = null, int rerollLeft = 0`。`null` は空の並びにする
- `ProduceLesson`: 最後に `int supportedCardMasterId = 0, int supportedInstanceId = 0`
- `ProduceEndResult`: 最後に `int trustPoints = 0, int trustLevel = 0`
- `ProduceMapper`: 6 つを写す
- `IProduceUseCase.RerollCardOfferAsync()`（`UniTask<ProduceStepResultKind>`）: `ResolveCardOfferAsync` に `CardOfferActionKind.Reroll`、添字 0 を渡す。書き方は `DeclineCardOfferAsync` と同じ。`FakeProduceUseCase` の記録は `RerollCardOffer`
- `TestProduce.StateResult`・`StateResponse`: `supportEvents`・`rerollLeft` を、省略できる引数で最後に足す

### 3.2 サポートイベントのダイアログ

`SupportEventDtoFactory(Uta.MasterData.MemoryDatabase memoryDatabase)`:

```csharp
/// <summary>前後の差の新しいイベントを、行動の前の分と後の分に分けて返す。無い分は返さない。どちらかの状態が null なら空。</summary>
public IReadOnlyList<string> CreateTexts(ProduceStateResult prev, ProduceStateResult cur);
```

- 新しいイベントは、`cur.SupportEvents` の `prev.SupportEvents.Count` 番目から後ろ。並びは足されるだけなので、数で分かる
- 行動の前の分は `Card`・`Item`、後の分はほかの 3 種
- 文は `サポートイベント\n<行>\n<行>`。行は `<サポートカードの Name>: <得たもの>`

| `Kind` | 得たもの |
|---|---|
| `Card` | `スキルカード「<Card.Name>」` |
| `Item` | `育成アイテム「<ProduceItem.Name>」` |
| `Param` | `<パラメータ名> +N`。サポートカードの `Type` が歌唱・律動・表現ならそのパラメータ、アシストは表現 |
| `RecoverHp` | `体力 +N` |
| `ProducePt` | `育成pt +N` |

`ProduceFlow`: コンストラクターの最後に `SupportEventDtoFactory supportEventDtoFactory` を足す。`HandleStepAsync` の `Succeeded` を `Recovered` と分け、`CreateTexts(produceSessionState.Previous, produceSessionState.Current)` の文を順に `ShowInfoAsync` してから `ShowCurrentAsync` を呼ぶ。`Recovered` は今のまま。

`FakeProduceFlow` の `base(…)` の `null` を 1 つ増やす。`ProduceFlowTests`・`ProduceEntryTests`・`ProduceMenuTests` の `new ProduceFlow(…)` には、テストの `MemoryDatabase` から作ったものを渡す。`BootstrapEntry` には `ClassDtoFactory` の次に登録する。

### 3.3 アビリティで上がった値のダイアログ

`DisplayText` に `public static string ChangeWithoutPt(ProduceChange change)` を足す。`Change(new ProduceChange(change.Singing, change.Rhythm, change.Expression, change.Hp))` を返す。

次の Presenter は、送信の結果が `Succeeded` で、下の文が `""` でなければ、`ShowInfoAsync` してから `HandleStepAsync` を呼ぶ。操作の前の状態は、送る前に `produceSessionState.Current` を変数に取る。前後のどちらかが `null` なら文は `""`。ダイアログの後に `disposed` なら何もしない。

| Presenter の操作 | 文 |
|---|---|
| `WeekPresenter` の「レッスン」・「相談」 | `ChangeWithoutPt` |
| `ConsultPresenter.ExchangeAsync` | `ChangeWithoutPt` |
| `ConsultCardSelectPresenter.PickAsync` | `ChangeWithoutPt` |
| `CardOfferPresenter.PickAsync`・`DeclineAsync` | `Change` |

`CardOfferPresenter` の `RerollAsync`（3.5）と、`ConsultPresenter.FinishAsync` は出さない。

### 3.4 レッスンの画面

- `LessonDtoFactory`: コンストラクターの最後に `Uta.MasterData.MemoryDatabase memoryDatabase` を足す
- `public string SkillSupportText(ProduceStateResult state)`: `state.Lesson` が `null` か `SupportedCardMasterId` が 0 なら `""`。ほかは `<サポートカードの Name>: 「<スキルカードの Name>」を強化`。スキルカードは、`state.Deck` から `SupportedInstanceId` で引き、`CardTable` の `Name` を使う。デッキに無ければ `「カード？」`
- `StepResultText`: `after.Lesson.Turn != before.Lesson.Turn` のとき、`SkillSupportText(after)` が `""` でなければ、並びの最初（`action` より前）に入れる
- `LessonPresenter.InitializeAsync` の `SetLastResult("")` を `SetLastResult(lessonDtoFactory.SkillSupportText(produceSessionState.Current))` に替える。`StepAsync` の、レッスンから試験に入った分岐（`LessonEndText` の後の `stillHere`）の `SetLastResult("")` も同じ。`Recovered` の分岐は変えない。`Current` が `null` のときは `""` を渡す

### 3.5 再抽選と信頼度

- `ICardOfferView` に `event Action RerollClicked`
- `CardOfferViewDto` の最後の引数に `string rerollLabel, bool rerollEnabled`。`CardOfferDtoFactory.Create` は `$"再抽選（残り {state.RerollLeft}）"` と `state.RerollLeft > 0`
- `CardOfferDtoFactory.RerollConfirmText(ProduceStateResult state)`: `選択肢を引き直します（残り N 回）。よろしいですか？`
- `CardOfferModalBuilder`: `DeclineButton` の前に `RerollButton`（「再抽選」、`ButtonStyle.Secondary`）を置き、`rerollButton` に入れる。`CardOfferModal` は `declineButton` と同じ形で扱い、`Set` で名前と押せるかを入れる
- `CardOfferPresenter.RerollAsync()`: `dto` が `null` か `RerollEnabled` が偽なら何もしない → 確認 → `RerollCardOfferAsync()` → `HandleStepAsync`。二重押しと例外の扱いは `DeclineAsync` と同じ。局面が `CardOffer` のままなので、`ShowCurrentAsync` がモーダルを作り直す
- `ProduceResultDtoFactory.Create`: 経験値の行の次に、`TrustLevel` が 1 以上なら `$"信頼度 +{TrustPoints}（Lv {TrustLevel}）"`

### 3.6 サポートカードの詳細

`DisplayText.Ability(SupportAbilityKind kind, ParamKind param, int value, SupportTrigger trigger = SupportTrigger.Nothing, ParamKind triggerParam = ParamKind.Nothing, int limitPerProduce = 0)`。足す 5 種の文と「（とき）」の文は、[screen-design.md](../wiki/architecture/screen-design.md) 7.6.1 の表のとおり。全角のかっこの「（とき）」は、その文言に置き換える（例: `歌唱レッスン終了時、歌唱 +3`）。

`SupportDetailDtoFactory`: 行は `DisplayText.Ability(…)` だけにして、先頭の `Order` を外す。`UnlockLevel` が `card.Level` より大きければ、先頭に `（Lv N で解放）` を付ける。

### 3.7 期待値の書き換え

| タスク | テスト | 変更 |
|---|---|---|
| 5 | `SupportDetailDtoFactoryTests` 38 行 | `"1 初期歌唱 +"` → `"初期歌唱 +"` |

コンストラクターの引数を足すだけの変更（3.2・3.4・3.5）は、期待値の書き換えに数えない。

### 3.8 wiki

`screen-design.md` 7.6.1 の「サポートカードの発動」、`game-spec.md`「上級の次」の 3、`idol-support.md` 2.3.1〜2.5、`produce.md` 6.2 の「未実装」を外す。実装メモに、作ったものと計画へのリンクを足す。

## 4. タスク

### タスク 1: 応答の写し

参照: 3.1。

### タスク 2: サポートイベントとアビリティの差

参照: 3.2・3.3。

境界の扱い: 1 回の操作で行動の前と後の両方のイベントが起きたら、ダイアログを 2 つ出す。結果のダイアログは、その前に出る。

### タスク 3: スキルカードサポート

参照: 3.4。

境界の扱い: 使用数が残っていて同じターンのままなら、文を足さない。再開の直後は、`InitializeAsync` で出る。

### タスク 4: 再抽選と信頼度

参照: 3.5。

### タスク 5: サポートカードの詳細

参照: 3.6・3.7。

### タスク 6: 通しの確認と wiki

参照: 3.8・5.2。進行役が行う。

## 5. 動作検証

### 5.1 タスクごとの確かめ方

コマンドは [running-unity](../../.claude/skills/running-unity/SKILL.md)。`client/uta` で、Editor を開いたまま回す。

| タスク | コマンド | 期待する結果 |
|---|---|---|
| 1〜5 | `unity recompile --format json`、EditMode の全件 | エラー 0、失敗 0 |
| 4 | 上の 2 つと、`unity command eval 'return Uta.Client.Editor.Prefabs.PrefabBuildCommands.BuildAll();'` | `built <件数>` が返る。件数は前と同じ |
| 6 | ローカルのサーバーを上げて、PlayMode の全件 | 失敗 0。`CardOfferScreenTests` が走っている |
| 6 | `python -I .claude/skills/linting-wiki/lint_wiki.py`（リポジトリのルートで） | 終了コード 0 |

### 5.2 足すテストケース

| タスク | テスト | 見ること |
|---|---|---|
| 1 | `ProduceMapperTests` に 3 件、`ProduceUseCaseTests` に 1 件 | 足した 6 項目が写る。再抽選が `Reroll` を送る |
| 2 | `SupportEventDtoFactoryTests` に 7 件 | 5 種の行、アシストの `Param` が表現になる、前と後で 2 つに分かれる、新しいイベントが無ければ空 |
| 2 | `ProduceFlowTests` に 3 件 | `Succeeded` は `Info:` の後に画面を出す。`Recovered` は出さない。`Previous` が `null` でも止まらない |
| 2 | `DisplayTextTests` に 1 件 | `ChangeWithoutPt` が育成pt を出さない |
| 2 | `WeekPresenterTests` に 2 件、`ConsultPresenterTests`・`ConsultCardSelectPresenterTests` に 1 件ずつ、`CardOfferPresenterTests` に 2 件 | 3.3 の表の操作ごとに、差があれば `Info:` の後に `Flow.HandleStep:`。相談の側は、育成pt だけの差では出さない |
| 3 | `LessonDtoFactoryTests` に 4 件 | `SkillSupportText` の文と空、ターンが変わった操作で先頭に付く、同じターンでは付かない |
| 3 | `LessonPresenterTests` に 2 件 | 画面を開いたときと、レッスンから試験に入ったときに出る |
| 4 | `CardOfferDtoFactoryTests` に 2 件、`CardOfferPresenterTests` に 3 件 | 残り 0 で押せない。確認の後に送る。確認で「いいえ」。残り 0 で押しても送らない |
| 4 | `ProduceResultDtoFactoryTests` に 1 件 | `信頼度 +40（Lv 3）` の行が、経験値の次に出る |
| 4 | `ProducePrefabTests` の `CardOfferModal` の表に追加 | `Panel/RerollButton` |
| 5 | `DisplayTextTests` に 5 件と、トリガーの `[TestCase]` 11 行 | 5 種の文、回数の制限、トリガーごとの文 |
| 5 | `SupportDetailDtoFactoryTests` に 1 件 | 未解放の行の先頭に `（Lv 10 で解放）` が付く |
| 6 | `CardOfferScreenTests`（PlayMode・`Smoke`）に 2 件 | `DrinkOrganizeScreenTests` と同じ形。局面 `CardOffer` で、残り 1 なら `RerollButton` が押せて、残り 0 なら押せない |

### 5.3 受け入れ

1. 0.1 を全部回す
2. サポートイベントは確率で起きるので、サーバーにつないだ PlayMode では確かめない。確かめるのは、EditMode と 1/2 のテスト。PR に書く
3. Editor で遊ぶ確かめは、ユーザーに頼むか、PR に「未検証」と書く

## 6. 未決事項

なし（「ユーザーの確認が要ること」を除く）

## 7. 実装メモ

（実装のときに書く）
