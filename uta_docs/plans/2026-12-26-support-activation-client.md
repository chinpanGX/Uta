---
title: 実装計画: サポートカードの発動 2/2 画面
status: draft
updated: 2026-12-26
spec: ../wiki/architecture/screen-design.md, ../wiki/architecture/server/produce-server.md, ../wiki/systems/idol-support.md, ../wiki/systems/produce.md
---

# 実装計画: サポートカードの発動 2/2 画面

サポートイベント・スキルカードサポート・再抽選・信頼度を画面に出す。画面の決まりは [screen-design.md](../wiki/architecture/screen-design.md) 7.6.1 の「サポートカードの発動」と「結果の表示」、DTO は [produce-server.md](../wiki/architecture/server/produce-server.md) 6.1 の段 B。前提は [1/2](2026-12-26-support-activation-server.md)。全体は [索引](2026-12-26-ingame-logic-index.md)。

## この計画で決めたこと

1. **応答の写し → サポートイベントとアビリティの差 → レッスンの画面 → 再抽選と信頼度、の順に作る。**
2. **サポートイベントの文は、新しい `SupportEventDtoFactory` が作り、`ProduceFlow` が出す。** 局面の画面を出す所が 1 か所だけなので、Presenter ごとに書かずに済む
3. **`ProduceStateResult`・`ProduceLesson`・`ProduceEndResult` に足す引数は、最後に置いて省略できるようにする。**
4. **サポートイベントのダイアログの 1 行目は「サポートイベント」にする。** 行がカード名で始まるので、何のダイアログかが 1 行目で分かるようにするため

## ユーザーの確認が要ること

なし（既存のテストの期待値は変えない）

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
client/uta/Assets/Scripts/Editor/Prefabs/Screens/Produce/CardOfferModalBuilder.cs
client/uta/Assets/Prefabs/Screens/Produce/CardOfferModal.prefab
client/uta/Assets/Tests/EditMode/**
client/uta/Assets/Tests/PlayMode/**
```

### 0.3 止まる条件

```gate-stop
- 仕様・ADR と食い違った、仕様に書いていない挙動を決める必要が出た
- テストを消す・緩める・スキップする、許容値を緩めたくなった
- 既存のテストの期待値を書き換える必要が出た
- 変更してよい範囲（0.2。この計画のファイルと 0.4 のページは含む）の外を変える必要が出た（server・shared・masterdata は範囲の外）
- 受け入れ条件（0.1）が、直しても通らない
```

### 0.4 wiki・ADR の更新対象

```gate-wiki
uta_docs/wiki/architecture/screen-design.md
uta_docs/wiki/overview/game-spec.md
uta_docs/wiki/overview/screen-wireframes.md
uta_docs/wiki/glossary.md
uta_docs/wiki/systems/lesson-card.md
uta_docs/wiki/systems/idol-support.md
uta_docs/wiki/systems/produce.md
```

## 1. 目的と前提

- 関係する ADR: [0009](../wiki/decisions/0009-client-stack.md)、[0022](../wiki/decisions/0022-client-external-concretes-in-infrastructure.md)
- 1/2 と、相談・おでかけの [2/2](2026-12-26-consult-outing-client.md) が `main` に入っていること
- 言語とファイルの決まりは [索引](2026-12-26-ingame-logic-index.md)。Prefab は手で直さない
- 範囲外: サポートカードの詳細（1/2 で済んでいる）、所持アイドルの一覧の信頼度、アビリティの名前を出す表示、不調カード

## 2. 触るファイル

`A/` は `client/uta/Assets/Scripts/Application/Produce/`、`I/` は `…/Scripts/Infrastructure/Produce/`、`P/` は `…/Scripts/Presentation/Produce/`、`T/` は `client/uta/Assets/Tests/EditMode/`、`TP/` は `client/uta/Assets/Tests/PlayMode/` を指す。

| タスク | 操作 | パス | 節 |
|---|---|---|---|
| 1 | 作成 | `A/ProduceSupportEvent.cs` | 3.1 |
| 1 | 変更 | `A/` の `ProduceStateResult.cs`・`ProduceLesson.cs`・`ProduceEndResult.cs`・`IProduceUseCase.cs`、`I/` の `ProduceMapper.cs`・`ProduceUseCase.cs`、`T/Fakes/FakeProduceUseCase.cs`・`T/Fakes/TestProduce.cs`、`T/` の `ProduceMapperTests.cs`・`ProduceUseCaseTests.cs` | 3.1 |
| 2 | 作成 | `P/SupportEventDtoFactory.cs`、`T/SupportEventDtoFactoryTests.cs` | 3.2 |
| 2 | 変更 | `P/` の `ProduceFlow.cs`・`WeekPresenter.cs`・`ConsultPresenter.cs`・`ConsultCardSelectPresenter.cs`・`CardOfferPresenter.cs`、`DisplayText.cs`、`BootstrapEntry.cs`、`T/Fakes/FakeProduceFlow.cs`、`T/` の `ProduceFlowTests.cs`・`ProduceEntryTests.cs`・`ProduceMenuTests.cs`・`WeekPresenterTests.cs`・`ConsultPresenterTests.cs`・`ConsultCardSelectPresenterTests.cs`・`CardOfferPresenterTests.cs`・`DisplayTextTests.cs` | 3.2・3.3 |
| 3 | 変更 | `P/LessonDtoFactory.cs`・`P/LessonPresenter.cs`、`T/LessonDtoFactoryTests.cs`・`T/LessonPresenterTests.cs`・`T/Support/LessonTestData.cs` | 3.4 |
| 4 | 変更 | `P/` の `ICardOfferView.cs`・`CardOfferViewDto.cs`・`CardOfferModal.cs`・`CardOfferDtoFactory.cs`・`CardOfferPresenter.cs`・`ProduceResultDtoFactory.cs`、`CardOfferModalBuilder.cs`、`T/` の `CardOfferDtoFactoryTests.cs`・`CardOfferPresenterTests.cs`・`ProduceResultDtoFactoryTests.cs`・`ProducePrefabTests.cs` | 3.5 |
| 4 | 生成 | `CardOfferModal.prefab` | `BuildAll` が書く |
| 5 | 作成 | `TP/CardOfferScreenTests.cs` | 5.2 |
| 5 | 変更 | 0.4 の wiki | 3.7 |

## 3. 型とシグネチャ

### 3.1 Application と Infrastructure

```csharp
public sealed class ProduceSupportEvent { public ProduceSupportEvent(int supportCardId, int order, SupportEventKind kind, int value, int gainedId); /* 同名のプロパティ */ }
```

- `ProduceStateResult`: 最後に `IReadOnlyList<ProduceSupportEvent> supportEvents = null, int rerollLeft = 0`。`null` は空の並びにする
- `ProduceLesson`: 最後に `int supportedCardMasterId = 0, int supportedInstanceId = 0`
- `ProduceEndResult`: 最後に `int trustPoints = 0, int trustLevel = 0`
- `ProduceMapper`: 6 つを写す。DTO の名前は [produce-server.md](../wiki/architecture/server/produce-server.md) 6.1 の段 B（`SupportCardMasterId` → `supportCardId`、`GainedMasterId` → `gainedId`）
- `LessonTestData`: `Lesson(…)` の最後に、足した 2 つを省略できる引数で足す。`Db()` に `SupportCard` を 1 行足す（タスク 3）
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

差には、レッスンや試験の 1 ターン目に育成アイテムで回復した体力も入る。分けて出さない（応答に発動の記録が無いため）。

`CardOfferPresenter` の `RerollAsync`（3.5）と、`ConsultPresenter.FinishAsync` は出さない。

### 3.4 レッスンの画面

- `LessonDtoFactory`: コンストラクターの最後に `Uta.MasterData.MemoryDatabase memoryDatabase` を足す
- `public string SkillSupportText(ProduceStateResult state)`: `state.Lesson` が `null` か `SupportedCardMasterId` が 0 なら `""`。ほかは `<サポートカードの Name>: 「<スキルカードの Name>」を強化`。スキルカードは、`state.Deck` から `SupportedInstanceId` で引き、`CardTable` の `Name` を使う。デッキに無ければ、名前を `カード？` にする。例: `仮サポート1: 「まっすぐ一声」を強化`
- `StepResultText`: `after.Lesson.Turn != before.Lesson.Turn` のとき、`SkillSupportText(after)` が `""` でなければ、並びの最初（`action` より前）に入れる
- `LessonPresenter.InitializeAsync` の `SetLastResult("")` を `SetLastResult(lessonDtoFactory.SkillSupportText(produceSessionState.Current))` に替える。`StepAsync` の、レッスンから試験に入った分岐（`LessonEndText` の後の `stillHere`）の `SetLastResult("")` も同じ。`Recovered` の分岐は変えない。`Current` が `null` のときは `""` を渡す

### 3.5 再抽選と信頼度

- `ICardOfferView` に `event Action RerollClicked`
- `CardOfferViewDto` の最後の引数に `string rerollLabel, bool rerollEnabled`（プロパティは `RerollLabel`・`RerollEnabled`）。`CardOfferDtoFactory.Create` は `$"再抽選（残り {state.RerollLeft}）"` と `state.RerollLeft > 0`
- `CardOfferDtoFactory.RerollConfirmText(ProduceStateResult state)`: `選択肢を引き直します（残り N 回）。よろしいですか？`
- `CardOfferModalBuilder`: `DeclineButton` の前に `RerollButton`（「再抽選」、`ButtonStyle.Secondary`）を置き、`rerollButton` に入れる。`CardOfferModal` は `declineButton` と同じ形で扱い、`Set` で名前と押せるかを入れる
- `CardOfferPresenter.RerollAsync()`: `dto` が `null` か `RerollEnabled` が偽なら何もしない → 確認 → `RerollCardOfferAsync()` → `HandleStepAsync`。二重押しと例外の扱いは `DeclineAsync` と同じ。局面が `CardOffer` のままなので、`ShowCurrentAsync` がモーダルを作り直す
- `ProduceResultDtoFactory.Create`: 経験値の行の次に、`TrustLevel` が 1 以上なら `$"信頼度 +{TrustPoints}（Lv {TrustLevel}）"`

### 3.6 期待値の書き換え

無い。コンストラクターの引数を足すだけの変更（3.2・3.4・3.5）は、期待値の書き換えに数えない。

### 3.7 wiki

- `screen-design.md`
  - 2章の表の「SUP-05（未実装）」「PRD-11（未実装）」「PRD-11（再抽選。未実装）」から「未実装」を外す
  - 7.6.1 の見出しを「不調カードは未実装」に替える
- `game-spec.md`「上級の次」の 3 に「実装済み（日付、計画へのリンク）。次は 4」を足す。2 の「次は 3」は消す
- `idol-support.md`: 冒頭と 2.3 の「次点」「MVP では作らない」、2.4・2.5 の見出しの「MVP では作らない」に「実装済み（日付）」を足す。要件の表の SUP-04・05 を「次点(実装済み。日付)」にする。SUP-03 は「必須(枠 1 の開始時だけ。ほかは次点。実装済み。日付)」、SUP-01 は「必須(枠 1。枠 2〜6 とイベントは次点。実装済み。日付)」にする。1章の「信頼度は MVP では使わない」にも「実装済み（日付）」を足す
- `produce.md`: 5.1 と 5.2 の「MVP では信頼度を作らない」「信頼度 0 固定」に「実装済み（日付）。6.2」を足す。要件の表の PRD-11 を「次点(実装済み。日付)」にする。3.5 の「再抽選・除去の初期回数は 0」に、再抽選は信頼度で増える（6.2）ことを足す。冒頭の「この順に作る」の文に、サポートカードの発動と信頼度が実装済みであることを足す
- `screen-wireframes.md`: サポートイベントの「MVP では出さない」、信頼度の「MVP で作らない」、サポートカードの詳細の行の番号 1〜6 を消す
- `lesson-card.md` 9章の「MVP は信頼度補正 0 固定」に、信頼度の補正は実装済み（日付）と足す
- `glossary.md`: 信頼度・サポートイベント・スキルカードサポートの「MVP では作らない」を消す
- `systems/`・`overview/` を変えるので、この PR にはゲートが `needs-human` を付ける。マージはユーザーが行う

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

参照: 3.5。`BuildAll` の後、`client/uta/Assets/Fonts/NotoSansJP/` の差分は `git restore` で戻す。

### タスク 5: 通しの確認と wiki

参照: 3.7・5.2。進行役が行う。

## 5. 動作検証

### 5.1 タスクごとの確かめ方

コマンドは [running-unity](../../.claude/skills/running-unity/SKILL.md)。`client/uta` で、Editor を開いたまま回す。

| タスク | コマンド | 期待する結果 |
|---|---|---|
| 1〜4 | `unity recompile --format json`、EditMode の全件 | エラー 0、失敗 0。そのタスクで足したテストが走っている |
| 2・3 | 上の 2 つと、PlayMode の `Smoke` | 失敗 0 |
| 2 | ローカルのサーバーを上げて、`ProduceShortestScenarioTests` | 失敗 0。`ProduceFlow` の登録の漏れは、EditMode の偽物では見つからないため |
| 4 | 1 行目の 2 つと、PlayMode の `Smoke`、`unity command eval 'return Uta.Client.Editor.Prefabs.PrefabBuildCommands.BuildAll();'` | `built <件数>` が返る。件数は前と同じ |
| 5 | ローカルのサーバーを上げて、PlayMode の全件 | 失敗 0。`CardOfferScreenTests` が走っている |
| 5 | `python -I .claude/skills/linting-wiki/lint_wiki.py`（リポジトリのルートで） | 終了コード 0 |

### 5.2 足すテストケース

| タスク | テスト | 見ること |
|---|---|---|
| 1 | `ProduceMapperTests` に 3 件、`ProduceUseCaseTests` に 1 件 | 足した 6 項目が写る。再抽選が `Reroll` を送る |
| 2 | `SupportEventDtoFactoryTests` に 8 件 | 5 種の行、アシストの `Param` が表現になる、前と後で 2 つに分かれる、新しいイベントが無ければ空 |
| 2 | `ProduceFlowTests` に 3 件 | `Succeeded` は `Info:` の後に画面を出す。`Recovered` は出さない。`Previous` が `null` でも止まらない |
| 2 | `DisplayTextTests` に 1 件 | `ChangeWithoutPt` が育成pt を出さない |
| 2 | `WeekPresenterTests` に 2 件、`ConsultPresenterTests`・`ConsultCardSelectPresenterTests` に 1 件ずつ、`CardOfferPresenterTests` に 2 件 | 3.3 の表の操作ごとに、差があれば `Info:` の後に `Flow.HandleStep:`。相談の側は、育成pt だけの差では出さない |
| 3 | `LessonDtoFactoryTests` に 4 件 | `SkillSupportText` の文と空、ターンが変わった操作で先頭に付く、同じターンでは付かない |
| 3 | `LessonPresenterTests` に 2 件 | 画面を開いたときと、レッスンから試験に入ったときに出る |
| 4 | `CardOfferDtoFactoryTests` に 2 件、`CardOfferPresenterTests` に 3 件 | 残り 0 で押せない。確認の後に送る。確認で「いいえ」。残り 0 で押しても送らない |
| 4 | `ProduceResultDtoFactoryTests` に 1 件 | `信頼度 +40（Lv 3）` の行が、経験値の次に出る |
| 4 | `ProducePrefabTests` の `CardOfferModal` の表に追加 | `Panel/RerollButton`。`CardOfferModal_FieldsPointToChildren` に `rerollButton` も足す |
| 5 | `CardOfferScreenTests`（PlayMode・`Smoke`）に 2 件 | `DrinkOrganizeScreenTests` と同じ形。局面 `CardOffer` で、残り 1 なら `RerollButton` が押せて、残り 0 なら押せない。残りの回数は、`ProduceStateResult` に `rerollLeft:` の名前付き引数で渡す |

### 5.3 受け入れ

1. 0.1 を全部回す
2. サポートイベントは確率で起きるので、サーバーにつないだ PlayMode では確かめない。確かめるのは、EditMode と 1/2 のテスト。PR に書く
3. Editor で遊ぶ確かめは、ユーザーに頼む。頼めなければ、PR に「未検証」と書く
   1. ローカルのサーバーを起動し、Play を押す。所持一覧からサポートカードの詳細を開き、7〜8 行のアビリティが枠からあふれないことを見る
   2. サポートカードを 5 枚編成して中級を始める。レッスンを何回か行い、「サポートイベント」のダイアログと、「直前の結果」の行の「…を強化」を見る。行の終わりが「…」で切れることは、今と同じく許す
   3. 詳細のアビリティがあふれたら、`SupportDetailPageBuilder` は範囲の外なので、別の変更で直す

## 6. 未決事項

なし

## 7. 実装メモ

（実装のときに書く）
