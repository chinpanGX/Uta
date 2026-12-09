---
title: 実装計画: client/ の画面 6/6 レッスン・試験・試験結果・プロデュース結果
status: in-progress
updated: 2026-12-08
spec: ../wiki/systems/produce.md
---

# 実装計画: client/ の画面 6/6 レッスン・試験・試験結果・プロデュース結果

前提のコードは week（PR chinpanGX/Uta#72、ブランチ `claude/client-screens-week`）までが入ったもの。共通の対応表は [foundation の計画](2026-11-03-client-screens-foundation.md)の R0。本文の名前は、今のコードに実在するものと、この計画が作るものだけを書く。

## この計画で決めたこと

ユーザーは、この節と次の「ユーザーの確認が要ること」だけを読めば判断できるように書く。

0. **どのタスクの実装担当も、3章の冒頭（C# 9 の範囲・型の名前空間の表・フィールド名の規則）を読む**（week では `using` の漏れでコンパイルが通らなかった）
1. **画面は `Produce` シーンに積む**（formation・week と同じ）。底はいつも背景のページ（`ProduceBackdropPage`）。この計画は `ProduceFlow.PushForPhaseAsync` に、局面 `Lesson`・`Exam` → レッスンのページ、`ExamResult` → 試験結果のページ、`Finished` → プロデュース結果のページの `case` と、**試験結果の先出し**（`Current.ExamResult` があり、まだ見せていなければ、局面によらず試験結果のページを先に出す）を足す
2. **レッスン・試験の間は、同じページをその場で描き直す**。操作のあとも局面が `Lesson`・`Exam` のままで、試験結果が無いときだけ。仕上げレッスンから続けて試験に入るときも同じページで描き直す。それ以外（局面が変わった・試験が終わった・セッションが終わった）は `ProduceFlow.HandleStepAsync` に任せる（`ShowCurrentAsync` が背景より上を閉じてから次の画面を積む）。この計画の Presenter は自分のページを閉じない
3. **View は P3 の骨格に `IXxxView` の実装を足す**。`LessonPage`（`ILessonView`）・`DeckListModal`（`IDeckListView`。山札・捨札・除外の一覧のモーダル）・`ExamResultPage`（`IExamResultView`）・`ProduceResultPage`（`IProduceResultView`）と、行の View（`DeckSectionHeaderRowView`・`DeckCardRowView`・`ExamRankingRowView`）。フィールド・子の名前は [P3](2026-11-07-client-prefabs-screens-b.md) の 3.1・4章が正（IF のメンバーは P3 3.2 ではなく、この計画の 3.3 が正）。この計画は UI を組まない。Prefab の作り直しは要らない。手札の行は week が作った `SkillCardRowView.Set(SkillCardRowViewDto)` を使う
4. **表示の文言は画面ごとの DtoFactory が作る**（foundation R0、ADR 0022。week と同じ）: `LessonDtoFactory`・`DeckListDtoFactory`・`ExamResultDtoFactory`・`ProduceResultDtoFactory` と、手札と一覧が共用するカード 1 枚の `LessonCardDtoFactory`（デッキからカード ID と強化の有無を引き、week の `SkillCardRowDtoFactory.Create(cardId, enhanced)` を呼ぶ）。ルートのスコープ（`BootstrapEntry.RegisterUseCases`）にシングルトンで登録する。Presenter は登録しない。値の入らない固定の文言（確認文など）は Presenter に書く
5. **操作は `IProduceUseCase` のメソッドで行う**: カードの使用 `UseCardAsync(instanceId)`、スキップ `SkipLessonTurnAsync()`、再挑戦の判断 `DecideExamRetryAsync(retry)`。Presenter は `ProduceSessionState` に書かない（読むだけ）。試験結果を見せた印は `IProduceUseCase.MarkExamResultShown()`、プロデュース結果の「ホームへ」で状態を捨てるのは `IProduceUseCase.ClearSession()`
6. **試験結果の「次へ」（再挑戦の選択が無いとき）は `MarkExamResultShown()` のあと `ProduceFlow.ShowCurrentAsync()`**。**プロデュース結果の「ホームへ」は `ClearSession()` のあと `ProduceFlow.ExitToHomeAsync()`**（`Home` シーンを読み込み直し、`Produce` のページはシーンごと破棄される）。所持品の取り直しは、局面 `Finished` の応答を受けたときに `ProduceUseCase`（具象）が済ませている
7. **Presenter の形は week と同じ**（実行中フラグ `running` と破棄の印 `disposed`。メソッドごとの `try`/`catch`/`finally` で、`CardOfferPresenter.PickAsync` を手本にする）。`leaving` の印は作らない: `ProduceFlow` を呼んだあとは、`running` が `finally` まで立ったままで、その間にページが閉じられる（`Dispose`）ため。モーダルの「閉じる」だけは、閉じる途中の 2 回目の Pop を防ぐ `closed` の印を持つ
8. **例外の書き方は week と同じ**: Presenter の公開 `UniTask` メソッドが `catch (Exception e)` で受け、`Debug.LogException(e)` のあと `ShowInfoAsync("エラーが発生しました: " + e.Message)` を出す。例外: `DeckListPresenter.CloseAsync` は Pop だけなので `catch` を持たない（3.4.2）
9. **型の名前は R0 の規則で決めた**（2026-12-05）: 手札の行 `LessonHandRowViewDto(int instanceId, bool enabled, SkillCardRowViewDto card)`、一覧の区分 `DeckSectionHeaderRowViewDto`、順位表の行 `ExamRankingRowViewDto`、画面の Dto `LessonViewDto`・`DeckListViewDto`・`ExamResultViewDto`・`ProduceResultViewDto`。`LessonCardText`・`HandCardViewData`・`ExamRanking`・`ExamRankingRow` は作らない（順位表の並べ替えは `ExamResultDtoFactory` が行い、試験中の見込みの順位は Shared.Domain の `ProduceFormulas.ExamRank` を呼ぶ。DtoFactory が Shared.Domain の状態を持たない式を呼ぶのは、`SkillCardRowDtoFactory` が `ICardCatalog` を読むのと同じ扱い。screen-design.md 6章の「UseCase の IF 越し」は効果エンジンの判定・予測のこと）
10. **`DisplayText` に足すメソッドは、型と同じ名前にしない**: `LessonKindName`・`Status`・`Rank`・`ExamResultText`（`ExamResultKind` の文）・`ExamKindName`・`Thousands`・`Signed`
11. **順位表の自分の行だけ、C# が文字の色を `UiTheme.Accent` に変える**（P3 の決めたこと 10 の d。foundation 3.3.3 の「C# は色を変えない」の例外）
12. **プレイヤー Lv は `PlayerLevelCatalog.GetLevel(result.PlayerExp)` で求める**（`ProduceEndResult` に Lv は無い。`PlayerLevelCatalog` はルートのスコープに登録済み）。受けるのは `ProduceResultDtoFactory`
13. **画面・遷移・通信を PlayMode のテストで確かめる**（ADR 0024、plans/README の 5章）: ローカルのサーバーに対し、起動 → ホーム → 編成 → 最短シナリオをスキップだけで最後まで → 試験結果 → プロデュース結果 → ホーム、を画面のボタンを押して通すテストを 1 本足す（`[Category("Server")]`。3.7）。スキップだけなので獲得が 0 になり、スキルカードの選択肢は出ず、最終試験は不合格で、再挑戦の選択（「プロデュース終了」）を通る。前の回の残りのプロデュースは、テストの最初に `IProduceUseCase.AbandonAsync()` で消す（ローカルのサーバーの、テスト用の端末のアカウントだけに効く）。見た目・文字の字形・カードの使用・再挑戦は、このテストでは確かめず、5.3 の手動の確認に残す
14. 画面の表示の決定（1.2）: カードはタップ → 確認 → 使用、スキップは確認なし、操作の前後の差の行、レッスン終了のダイアログ、山札などの一覧のモーダル、残りターンの表示
15. **順位表のライバルの名前を、仮に「ライバル 1・2・3…」（上から順）にする**（`ExamResultDto` は NPC の名前を返さず、名前を決める仕様も無いため。ユーザーが推奨どおり了承した。2026-11-07）
16. **レッスンが終わるたびに「レッスン終了」と上がった値のダイアログで 1 回止まる**（ターン終了時の効果の 1 件ずつの表示を MVP から外した代わり。ユーザーが推奨どおり了承した。2026-11-07）
17. **自分の行の印 `◀`** は P3 の決めたこと 11（Noto Sans JP に字形があるか）に従う。5.3 の手動の確認で豆腐（□）なら、差し替えの文字をそのときユーザーに確認して `ExamResultDtoFactory` の `" ◀"` を直す（P3 の決めたこと 11。ユーザーが推奨どおり了承した。2026-11-07。字形の確認はまだ済んでいない）

## ユーザーの確認が要ること

なし（15〜17 は 2026-11-07 に了承済み。13 の PlayMode のテストは plans/README の決まりに沿うもので、新しい判断を含まない）。

## 0. ゲート（自動マージの判定）

2026-12-08 に足した（[ADR 0025](../wiki/decisions/0025-agent-automerge-gate.md)。判定は [dev-workflow.md](../wiki/architecture/dev-workflow.md)）。本文の 2章・4章・5章の中身は変えていない。

### 0.1 受け入れ条件

5.3 の 1 と同じ。Unity の Editor が要るものは `local:`（CI では回さない）。回し方は 5.1（EditMode・PlayMode は unity7-evaluation.md 4章の `eval`）。結果は PR 本文の「ローカル検証」に、`local:` の後の文字をそのまま写した行で書く（例: `- unity recompile --format json: エラー 0・警告 0`、`- EditMode のテスト（全件）: 629 件・失敗 0`）。5.3 の 2・3（手で遊ぶ・Windows の IL2CPP の通し）はユーザーに頼むもので、ゲートの条件に入れない（PR 本文の「未検証」に書く）。

```gate-accept
local: unity recompile --format json
local: EditMode のテスト（全件）
local: PlayMode のテスト（全件）
python3 -I .claude/skills/linting-wiki/lint_wiki.py
```

### 0.2 変更してよい範囲

2章の表のファイル（`.meta` を含む）を 1 つずつ挙げた。2章の「触らないもの」（`ProduceLifetimeScope.cs`・`ProduceEntry.cs`・`ProduceMenu.cs`・Prefab など）は入らない。タスク 7 の条件つきの記録も入れる。

```gate-scope
# `X.cs*` は X.cs と X.cs.meta
client/uta/Assets/Scripts/Presentation/Common/DisplayText.cs
client/uta/Assets/Scripts/Bootstrap/BootstrapEntry.cs
client/uta/Assets/Scripts/Presentation/Produce/LessonHandRowViewDto.cs*
client/uta/Assets/Scripts/Presentation/Produce/LessonViewDto.cs*
client/uta/Assets/Scripts/Presentation/Produce/DeckSectionHeaderRowViewDto.cs*
client/uta/Assets/Scripts/Presentation/Produce/DeckListViewDto.cs*
client/uta/Assets/Scripts/Presentation/Produce/ExamRankingRowViewDto.cs*
client/uta/Assets/Scripts/Presentation/Produce/ExamResultViewDto.cs*
client/uta/Assets/Scripts/Presentation/Produce/ProduceResultViewDto.cs*
client/uta/Assets/Scripts/Presentation/Produce/LessonCardDtoFactory.cs*
client/uta/Assets/Scripts/Presentation/Produce/ILessonView.cs*
client/uta/Assets/Scripts/Presentation/Produce/IDeckListView.cs*
client/uta/Assets/Scripts/Presentation/Produce/IExamResultView.cs*
client/uta/Assets/Scripts/Presentation/Produce/IProduceResultView.cs*
client/uta/Assets/Scripts/Presentation/Produce/LessonPage.cs*
client/uta/Assets/Scripts/Presentation/Produce/DeckListModal.cs*
client/uta/Assets/Scripts/Presentation/Produce/ExamResultPage.cs*
client/uta/Assets/Scripts/Presentation/Produce/ProduceResultPage.cs*
client/uta/Assets/Scripts/Presentation/Produce/DeckSectionHeaderRowView.cs*
client/uta/Assets/Scripts/Presentation/Produce/DeckCardRowView.cs*
client/uta/Assets/Scripts/Presentation/Produce/ExamRankingRowView.cs*
client/uta/Assets/Scripts/Presentation/Produce/LessonDtoFactory.cs*
client/uta/Assets/Scripts/Presentation/Produce/DeckListDtoFactory.cs*
client/uta/Assets/Scripts/Presentation/Produce/ExamResultDtoFactory.cs*
client/uta/Assets/Scripts/Presentation/Produce/ProduceResultDtoFactory.cs*
client/uta/Assets/Scripts/Presentation/Produce/DeckListPresenter.cs*
client/uta/Assets/Scripts/Presentation/Produce/LessonPresenter.cs*
client/uta/Assets/Scripts/Presentation/Produce/ExamResultPresenter.cs*
client/uta/Assets/Scripts/Presentation/Produce/ProduceResultPresenter.cs*
client/uta/Assets/Scripts/Presentation/Produce/ProduceFlow.cs*
client/uta/Assets/Tests/EditMode/DisplayTextLessonTests.cs*
client/uta/Assets/Tests/EditMode/LessonCardDtoFactoryTests.cs*
client/uta/Assets/Tests/EditMode/LessonDtoFactoryTests.cs*
client/uta/Assets/Tests/EditMode/DeckListDtoFactoryTests.cs*
client/uta/Assets/Tests/EditMode/ExamResultDtoFactoryTests.cs*
client/uta/Assets/Tests/EditMode/ProduceResultDtoFactoryTests.cs*
client/uta/Assets/Tests/EditMode/DeckListPresenterTests.cs*
client/uta/Assets/Tests/EditMode/LessonPresenterTests.cs*
client/uta/Assets/Tests/EditMode/ExamResultPresenterTests.cs*
client/uta/Assets/Tests/EditMode/ProduceResultPresenterTests.cs*
client/uta/Assets/Tests/EditMode/ProduceFlowTests.cs*
client/uta/Assets/Tests/EditMode/Support/LessonTestData.cs*
client/uta/Assets/Tests/PlayMode/ProduceShortestScenarioTests.cs*
client/uta/Assets/Tests/PlayMode/Uta.Client.Tests.PlayMode.asmdef
uta_docs/plans/2026-11-07-client-screens-index.md
uta_docs/wiki/architecture/unity7-evaluation.md
uta_docs/wiki/overview/game-spec.md
```

`game-spec.md`（タスク 7 の 2）は仕様のページなので、これを変えた PR はゲートが needs-human を付けて人に返す。タスク 7 の記録は、実装と同じ PR に入れる（分けると、その PR に 0.4 のページの差分がなくゲートが落とす）。

### 0.3 止まる条件

```gate-stop
- 仕様・ADR・P3 の Prefab の契約と食い違った、仕様に書いていない挙動を決める必要が出た
- テストを消す・緩める・スキップする、5.1 の件数より少ないテストで通したくなった
- 変更してよい範囲（0.2）の外（Prefab・シーン・IProduceUseCase とその具象・FakeProduceUseCase など、2章の「触らないもの」）を変える必要が出た
- 受け入れ条件（0.1）が、直しても通らない
- 5.3 の 2・3 の手動の確認で不具合が報告された
```

### 0.4 wiki・ADR の更新対象

タスク 6 の 1・2。

```gate-wiki
uta_docs/wiki/architecture/screen-design.md
uta_docs/wiki/architecture/server/produce-server.md
```

## 1. 目的と前提

[game-spec.md](../wiki/overview/game-spec.md) の順 7（client/ の画面）の C# の 6 本目（最後）。プロデュースの残りの局面の画面を作る: レッスン・試験（`ProducePhase.Lesson`・`Exam`）、山札・捨札・除外の一覧（モーダル。PRD-08）、試験結果（`ExamResult` と、試験が終わった応答の `ExamResult`）、プロデュース結果（`Finished`）。これで、起動 → ガチャ → 強化 → 編成 → プロデュースを最後まで → 結果 → ホーム、が画面だけで通る（完了条件 6）。

- 仕様: レッスン・カードは [lesson-card.md](../wiki/systems/lesson-card.md)（8章 ステータス、14章 カード）、プロデュースは [produce.md](../wiki/systems/produce.md) 4〜6章・5.1.1（試験の結果と局面）・9章（実行要件。PRD-03〜08）・10.1（局面の遷移）。DTO は [produce-server.md](../wiki/architecture/server/produce-server.md) 6章。画面の叩き台は [screen-wireframes.md](../wiki/overview/screen-wireframes.md) 3・7・8。方針の正は [screen-design.md](../wiki/architecture/screen-design.md) 6章・7章（7.6 プロデュースの画面の流れ）・8章
- **画面を作る共通ルールは [foundation](2026-11-03-client-screens-foundation.md) 3.3 と R0 が正**。実在の手本は `Presentation/Produce/WeekPresenter.cs`・`WeekDtoFactory.cs`・`WeekPage.cs`・`CardOfferPresenter.cs`（week）と、テストの `WeekPresenterTests.cs`・`CardOfferPresenterTests.cs`・`ProduceFlowTests.cs`
- **プロデュースの流れは [formation](2026-11-03-client-screens-formation.md) 3.4 と R4、[week](2026-11-03-client-screens-week.md) 3.8 が正**（`ProduceEntry`・`ProduceFlow`・`ProduceMenu`）
- 共通基盤（USN など）のソースは `client/uta/Library/PackageCache/` にある
- 関係する ADR: [0008](../wiki/decisions/0008-shared-domain-and-onion.md)（クライアントは判定と予測まで。MVP の使用可否はサーバーの `UsableHand`: screen-design.md 6章）、[0009](../wiki/decisions/0009-client-stack.md)、[0020](../wiki/decisions/0020-masterdata-referenced-outside-shared-domain.md)〜[0022](../wiki/decisions/0022-client-external-concretes-in-infrastructure.md)、[0024](../wiki/decisions/0024-verification-first-reviews.md)
- 計画の並び（[索引](2026-11-07-client-screens-index.md)）: … → formation → week → **この計画**
- **前提**（実装に入る前に確かめる。無ければ止まって報告する）:
  - week が入っている: `Presentation/Produce/SkillCardRowDtoFactory.cs`・`SkillCardRowViewDto.cs`・`SkillCardRowView.cs`（`Set(SkillCardRowViewDto)`）、`ProduceFlow.PushForPhaseAsync` の `WeekSelect`・`CardOffer` の `case`、`Application/Produce/ProduceChange.cs`、`DisplayText.CardTitle`・`Costs`・`Change`、テストの `Tests/EditMode/Fakes/FakeProduceFlow.cs`
  - P3 の骨格（フィールドだけ）: `Presentation/Produce/LessonPage.cs`・`DeckListModal.cs`・`ExamResultPage.cs`・`ProduceResultPage.cs`・`DeckSectionHeaderRowView.cs`・`DeckCardRowView.cs`・`ExamRankingRowView.cs` と、Addressables のアドレス `LessonPage`・`DeckListModal`・`ExamResultPage`・`ProduceResultPage` の Prefab
  - PlayMode のテストの基盤（PR chinpanGX/Uta#71）: `Tests/PlayMode/Support/TestScenes.cs`・`TestWait.cs`
  - Unity 7 の Editor が、作業フォルダ（`C:/Work/Uta`）の `client/uta` を開いていること。**Editor を開けない環境では、コンパイル・テスト・Play のどれも確かめられない**。そのときは「確認できていない」と書く
- **決めないこと**: Prefab の階層・見た目・フォントサイズ・色（P3）。`Produce` シーンの組み立てと `ProduceFlow` の共通の処理（formation）。週の行動・授業・支給・スキルカード獲得の画面（week）

### 1.1 作らないもの（理由）

| 作らないもの | 理由 |
|---|---|
| ターン終了時の効果を 1 件ずつ見せる表示 | MVP から外した [決定。2026-11-03。ユーザーの判断。[screen-wireframes.md](../wiki/overview/screen-wireframes.md) 3]。サーバーの応答に効果の記録が無い。代わりに操作の前後の差を出す（1.2） |
| カードの効果の予測値 | MVP は出さない（[screen-design.md](../wiki/architecture/screen-design.md) 6章） |
| ドリンク・育成アイテム | PRD-10（次点）。MVP 外（`IProduceUseCase.UseDrinkAsync` は呼ばない） |
| ステータスの説明（タップで説明） | 叩き台の要素で PRD に要件が無い。ステータスは名前と値だけ出す |
| 試験結果の「合格！ 報酬」の欄（順位報酬・育成pt・育成アイテム） | `ExamResultDto` に報酬の項目が無い。育成pt は MVP で扱わない（game-spec.md の MVP の表）。中間試験の合格時の育成アイテムは MVP では付けない（produce.md 5.1）。合否の文字だけ出す |
| 最終評価の評価値の内訳（パラメータ × 倍率・順位分・スコア分） | `ProduceResultResponse` に内訳の項目が無い。合計だけ出す |
| キャラ表示、特別レッスンの見出し以外の演出 | 見た目は仮（P3） |
| 持続効果（`Persistents`）の表示 | 種類（`PersistentTrigger`）と残りしか応答に無く、何が起きるかを言えない。カードの説明文で読む |
| プロデュースのメニュー（[≡]）の画面 | formation の `ProduceMenu`（`DialogOpener.ChooseAsync`）を使う |
| Android の戻るキーの扱い | 全画面に共通の論点として後で決める（week のコードレビューで未決にした） |

### 1.2 表示の決定

- カードをタップ → 確認ダイアログ（名前・消費・説明文。ボタン「使用」「やめる」）→ 使用。使えないカード（`Enabled == false`）の行は押せない
- スキップは確認なし（叩き台の決定。2026-11-01）
- **操作の前後の差**: カードの使用・スキップのあと、その操作で変わった `獲得`（試験は `スコア`）・`体力`・`元気` を、ページの「直前の結果」の行（`lastResultText`）に出す。**レッスン（試験でない）が終わったら**、情報ダイアログ「レッスン終了」で、**レッスン全体の**パラメータと体力の差（体力はレッスン開始時の値との差）を出してから次の画面に進む。試験の終わりは試験結果の画面が出るので、ダイアログを出さない
- **山札・捨札・除外の一覧（PRD-08）**: レッスンのページのボタン（`pilesButton`。ラベルは `"山札 8　捨札 5　除外 2"`）を押すと、モーダル `DeckListModal` を出す。中身は手札・山札・捨札・除外の 4 つの区分で、カードごとに名前・レア度・種類・消費・説明文。山札は並びを返さない（produce-server.md 6章）ので、手札は手札の並び、ほかの区分はインスタンス ID の昇順。[≡]（`ProduceMenu`）には足さない（`ProduceMenu` は週の画面と共有で、formation の持ち物のため）
- ターンの表示は叩き台どおり残りのターン（`"残り 4 / 6"`）
- 試験結果の順位表のライバルの名前は仮に「ライバル 1・2…」（上から順に振る）。自分の行は `"あなた"` で、末尾に `" ◀"` を付け、文字の色を `UiTheme.Accent` にする

### 1.3 完了条件

- 順 7 は完了条件 **6** を受け持つ（7 は画面を足したあとの別の項目）
- **完了条件 6**（[game-spec.md](../wiki/overview/game-spec.md)「完了条件」の表の 6 の文のまま）: 「Windows のクライアントで、起動（`SignUpAsync` → `SignInAsync`）→ ガチャ → 強化 → 編成 → 最短シナリオを最後まで → 結果、を通す。初級の通しも 1 回」。この計画では次の 2 つが Windows の IL2CPP のプレイヤーでそろったときに 6 を満たしたとする（5.3 の 3。手動。ユーザーに頼む）:
  - **通し A**: 起動 → ガチャ → 強化 → 編成 → 最短シナリオ（`ScenarioId` 1「最短シナリオ（仮）」）を放棄せずに局面 `Finished` まで進め、プロデュース結果の画面 →「ホームへ」で `Home` に戻る
  - **通し B**: 初級（`ScenarioId` 2「初級（仮）」）を 1 回、放棄せずに局面 `Finished` まで進め、プロデュース結果の画面 →「ホームへ」で `Home` に戻る。中間試験で再挑戦と不合格を 1 回ずつ出す（5.3 の落とし方）
- 通し A のうち編成から結果までの流れ（ガチャ・強化・カードの使用を除く）は、Editor の PlayMode のテスト（3.7）でも確かめる

## 2. 触るファイル

パスは `client/uta/Assets/` からの相対（wiki・計画はリポジトリのルートから）。新しい `.cs` には Unity が作った `.meta` をコミットする。

| タスク | 操作 | パス | 中身 |
|---|---|---|---|
| 1 | 変更 | `Scripts/Presentation/Common/DisplayText.cs` | レッスンの種類・ステータス・ランク・試験の結果・試験の種類・3 桁区切り・符号つき（3.1） |
| 1 | 作成 | `Scripts/Presentation/Produce/LessonHandRowViewDto.cs`・`LessonViewDto.cs`・`DeckSectionHeaderRowViewDto.cs`・`DeckListViewDto.cs`・`ExamRankingRowViewDto.cs`・`ExamResultViewDto.cs`・`ProduceResultViewDto.cs` | Dto（3.2.1） |
| 1 | 作成 | `Scripts/Presentation/Produce/LessonCardDtoFactory.cs` | レッスン中のカード 1 枚の表示の値（3.2.2） |
| 1 | 作成 | `Tests/EditMode/Support/LessonTestData.cs`、`Tests/EditMode/DisplayTextLessonTests.cs`・`LessonCardDtoFactoryTests.cs` | テスト用の部品とテスト（5.2） |
| 2 | 作成 | `Scripts/Presentation/Produce/ILessonView.cs`・`IDeckListView.cs`・`IExamResultView.cs`・`IProduceResultView.cs` | View の IF（3.3） |
| 2 | 変更 | `Scripts/Presentation/Produce/LessonPage.cs`・`DeckListModal.cs`・`ExamResultPage.cs`・`ProduceResultPage.cs`・`DeckSectionHeaderRowView.cs`・`DeckCardRowView.cs`・`ExamRankingRowView.cs` | P3 の骨格に実装を足す（3.6） |
| 3 | 作成 | `Scripts/Presentation/Produce/LessonDtoFactory.cs`・`DeckListDtoFactory.cs`・`ExamResultDtoFactory.cs`・`ProduceResultDtoFactory.cs` | 画面ごとの DtoFactory（3.2.3〜3.2.6） |
| 3 | 変更 | `Scripts/Bootstrap/BootstrapEntry.cs` | DtoFactory 5 つの登録（3.2.7） |
| 3 | 作成 | `Tests/EditMode/LessonDtoFactoryTests.cs`・`DeckListDtoFactoryTests.cs`・`ExamResultDtoFactoryTests.cs`・`ProduceResultDtoFactoryTests.cs` | テスト（5.2） |
| 4a | 作成 | `Scripts/Presentation/Produce/DeckListPresenter.cs`・`LessonPresenter.cs`、`Tests/EditMode/DeckListPresenterTests.cs`・`LessonPresenterTests.cs` | 3.3・3.4 |
| 4a | 変更 | `Scripts/Presentation/Produce/ProduceFlow.cs`、`Tests/EditMode/ProduceFlowTests.cs` | `Lesson`・`Exam` の `case`（3.5） |
| 4b | 作成 | `Scripts/Presentation/Produce/ExamResultPresenter.cs`・`ProduceResultPresenter.cs`、`Tests/EditMode/ExamResultPresenterTests.cs`・`ProduceResultPresenterTests.cs` | 3.3・3.4 |
| 4b | 変更 | `Scripts/Presentation/Produce/ProduceFlow.cs`、`Tests/EditMode/ProduceFlowTests.cs` | 試験結果の先出しと `ExamResult`・`Finished` の `case`（3.5） |
| 5 | 作成 | `Tests/PlayMode/ProduceShortestScenarioTests.cs` | 最短シナリオを画面で通す PlayMode のテスト（3.7） |
| 5 | 変更 | `Tests/PlayMode/Uta.Client.Tests.PlayMode.asmdef` | `references` に `Uta.Client.Application`・`Uta.Shared.Domain` を足す（3.7） |
| 6 | 変更 | `uta_docs/wiki/architecture/screen-design.md`・`uta_docs/wiki/architecture/server/produce-server.md`・`uta_docs/plans/2026-11-07-client-screens-index.md` | 結果の記録（タスク 6） |
| 7 | 変更 | `uta_docs/wiki/architecture/unity7-evaluation.md`・`uta_docs/wiki/overview/game-spec.md`・`uta_docs/plans/2026-11-07-client-screens-index.md` | 受け入れの記録（タスク 7。条件つき） |

触らないもの: Prefab・Addressables・シーン・Editor の生成スクリプト（P3）、`ProduceLifetimeScope.cs`・`ProduceEntry.cs`・`ProduceMenu.cs`、`IProduceUseCase` とその具象（必要な操作はそろっている）、`FakeProduceUseCase`・`FakeProduceFlow`・`TestProduce`（そのまま使う）、`Tests/PlayMode/Support/` の 2 ファイル。

## 3. 型とシグネチャ

C# は `client/` の `.editorconfig` の範囲（C# 9。コレクション式 `[...]`・record・ファイルスコープ namespace は使わない。配列は `new[] { ... }`、空の一覧は `new List<T>()` か `Array.Empty<T>()`）。BOM 付き UTF-8、LF、Allman、`var`。名前空間はフォルダどおり（`Scripts/Presentation/Common` → `Uta.Client.Presentation.Common`、`Scripts/Presentation/Produce` → `Uta.Client.Presentation.Produce`、テストは EditMode・PlayMode とも `Uta.Client.Tests`）。**フィールド名は既存のコードと同じく型名の camelCase**（`produceSessionState`・`dialogOpener`・`lessonDtoFactory` など。`WeekPresenter.cs` を手本にする）。この計画のコードは `foreach`・`for` で書き、LINQ は使わない。

**`using` の漏れに注意する**（week ではここでコンパイルが通らなかった）。型の名前空間:

| 型 | 名前空間 |
|---|---|
| `ParamKind`・`LessonKind`・`StatusKind`・`ICardCatalog`・`CardType`・`Rarity`・`CostKind` | `Uta.Shared.Domain.Lesson` |
| `ProducePhase`・`ExamKind`・`ProduceRank`・`ExamResultKind`・`ProduceFormulas` | `Uta.Shared.Domain.Produce` |
| `PlayerLevelCatalog` | `Uta.Shared.Domain.Player` |
| `ProduceSessionState`・`ProduceStateResult`・`ProduceLesson`・`ProduceExamTurn`・`ProduceExamResult`・`ProduceEndResult`・`ProduceEndKind`・`ProduceDeckCard`・`ProduceParamBonus`・`ProduceChange`・`IProduceUseCase`・`ProduceStepResultKind` | `Uta.Client.Application.Produce` |
| `DialogOpener`・`DialogResult`・`DisplayText`・`UiTheme`・`UiObjects`・`PageBase`・`ModalBase` | `Uta.Client.Presentation.Common` |
| `ButtonView`・`HeaderView`・`ListRowBase`・`DialogView` | `Uta.Client.Presentation.Common.Parts` |
| `IPresenter`・`IScreenNavigator`・`AssetAddress` | `UnityScreenNavigator` |
| `Inject` | `VContainer` |

マスタの型（`MemoryDatabase`・`Card`・`CardFace` と、マスタの enum）は、Shared.Domain の型と同じファイルで使うときは `using Uta.MasterData;` を書かず `Uta.MasterData.` を付けて書く（week 3章と同じ。ADR 0020）。

### 3.1 `DisplayText` の追加（`Presentation/Common/DisplayText.cs`）

既存の `using`（`System`・`System.Collections.Generic`・`System.Text`・`Uta.Client.Application.Produce`・`Uta.Shared.Domain.Lesson`・`Uta.Shared.Domain.Produce`）に `System.Globalization` を足す。既存のメソッドは変えない。

```csharp
public static string LessonKindName(LessonKind kind);       // Normal → "レッスン"、Special → "特別レッスン"、Finishing → "仕上げレッスン"、MidExam → "中間試験"、FinalExam → "最終試験"、Nothing → "-"、それ以外 → kind.ToString()
public static string Status(StatusKind kind);               // 下の表。Nothing → "-"、表に無い値 → kind.ToString()（(StatusKind)99 → "99"）
public static string Rank(ProduceRank rank);                // F → "F"、E → "E"、D → "D"、C → "C"、CPlus → "C+"、B → "B"、BPlus → "B+"、A → "A"、APlus → "A+"、S → "S"、SPlus → "S+"、SS → "SS"、SSPlus → "SS+"、Nothing → "-"、それ以外 → rank.ToString()
public static string ExamResultText(ExamResultKind kind);   // MidFailed → "中間試験で不合格"、FinalFailed → "最終試験で不合格"、FinalPassed → "最終試験に合格"、Nothing とそれ以外 → ""
public static string ExamKindName(ExamKind kind);           // Mid → "中間試験"、Final → "最終試験"、Nothing とそれ以外 → "試験"
public static string Thousands(int value);                  // value.ToString("N0", CultureInfo.InvariantCulture)（1234 → "1,234"、0 → "0"、-1234 → "-1,234"）
public static string Signed(int value);                     // value >= 0 なら "+" + value、負なら value.ToString()（3 → "+3"、0 → "+0"、-2 → "-2"）。3 桁区切りはしない
```

`Status` の表示名は [lesson-card.md](../wiki/systems/lesson-card.md) 8章・[glossary.md](../wiki/glossary.md) の仮称（この計画では新しい名前を作らない）:

| `StatusKind` | 表示名 | `StatusKind` | 表示名 |
|---|---|---|---|
| `GoodCondition` | 好調 | `Motivation` | やる気 |
| `Excellent` | 絶好調 | `CostHalf` | 消費体力減少 |
| `Focus` | 集中 | `CostDouble` | 消費体力増加 |
| `FocusBoost` | 集中強化 | `CostReduce` | 消費体力削減 |
| `Impression` | 好印象 | `ShieldGainBlock` | 元気増加無効 |
| `ImpressionBoost` | 好印象強化 | `DebuffGuard` | 低下状態無効 |

### 3.2 Dto と DtoFactory（`Uta.Client.Presentation.Produce`）

#### 3.2.1 Dto

どれも不変の class（コンストラクターで受けて get だけのプロパティ。プロパティ名はコンストラクターの引数を PascalCase にしたもの）。一覧・`card` が null なら `ArgumentNullException`。文字列の null は受けてそのまま持つ（View が空文字にする）。1 ファイル 1 型。

```csharp
public sealed class LessonHandRowViewDto { public LessonHandRowViewDto(int instanceId, bool enabled, SkillCardRowViewDto card); /* InstanceId・Enabled・Card */ }
public sealed class LessonViewDto
{
    public LessonViewDto(string title, string turnText, IReadOnlyList<string> progressLines, IReadOnlyList<string> statusLines,
        string pilesLabel, IReadOnlyList<LessonHandRowViewDto> hand);
    // Title・TurnText・ProgressLines・StatusLines・PilesLabel・Hand
}
/// <summary>一覧の 1 つの区分。Header は見出しの行（DeckSectionHeaderRowView）、Rows はその下のカードの行（DeckCardRowView）の文字。</summary>
public sealed class DeckSectionHeaderRowViewDto { public DeckSectionHeaderRowViewDto(string header, IReadOnlyList<string> rows); /* Header・Rows */ }
public sealed class DeckListViewDto { public DeckListViewDto(IReadOnlyList<DeckSectionHeaderRowViewDto> sections); /* Sections */ }
public sealed class ExamRankingRowViewDto { public ExamRankingRowViewDto(string text, bool isPlayer); /* Text・IsPlayer */ }
public sealed class ExamResultViewDto
{
    /// <summary>retryLabel が null なら再挑戦のボタンを隠す。</summary>
    public ExamResultViewDto(string title, IReadOnlyList<ExamRankingRowViewDto> ranking, string outcome, string retryLabel, string nextLabel,
        bool retryAvailable, bool passed);
    // Title・Ranking・Outcome・RetryLabel・NextLabel・RetryAvailable・Passed
}
public sealed class ProduceResultViewDto { public ProduceResultViewDto(string rank, IReadOnlyList<string> lines); /* Rank・Lines */ }
```

#### 3.2.2 `LessonCardDtoFactory`

```csharp
public sealed class LessonCardDtoFactory
{
    public LessonCardDtoFactory(SkillCardRowDtoFactory skillCardRowDtoFactory);
    /// <summary>
    /// 1. state が null なら ArgumentNullException。deckCard = state.Deck のうち InstanceId == instanceId の最初のもの。
    ///    無ければ new SkillCardRowViewDto("カード？", "", "") を返す（MVP はレッスン中にカードを作る効果を入れないので起きない。起きても止めない）
    /// 2. enhanced = deckCard.Enhanced || (state.Lesson != null && state.Lesson.LessonEnhanced に instanceId が含まれる)
    /// 3. skillCardRowDtoFactory.Create(deckCard.CardId, enhanced) を返す
    /// </summary>
    public SkillCardRowViewDto Create(ProduceStateResult state, int instanceId);
}
```

#### 3.2.3 `LessonDtoFactory`

```csharp
public sealed class LessonDtoFactory
{
    public LessonDtoFactory(LessonCardDtoFactory lessonCardDtoFactory);
    /// <summary>state が null なら ArgumentNullException、state.Lesson が null なら ArgumentException。中身は下の箇条書き。</summary>
    public LessonViewDto Create(ProduceStateResult state);
    /// <summary>直前の 1 操作の差。before・after とも Lesson が null でないこと（null なら ArgumentException）。</summary>
    public string DiffText(ProduceStateResult before, ProduceStateResult after);
    /// <summary>レッスン全体の差のダイアログの文。after が null なら ArgumentNullException。</summary>
    public string LessonEndText(ProduceStateResult before, ProduceStateResult after, int? startHp);
    /// <summary>row.Card.Title + "\n" + row.Card.Costs + "\n" + row.Card.Description + "\n\n使用しますか？"。row が null なら ArgumentNullException。</summary>
    public string UseConfirmText(LessonHandRowViewDto row);
}
```

`Create(state)`（`lesson = state.Lesson`）:
- `Title` = `DisplayText.LessonKindName(lesson.Kind)`。`!lesson.IsExam` のときは末尾に `"（" + DisplayText.ParamName(lesson.TargetParam) + "）"`（例 `"特別レッスン（律動）"`。試験は `"中間試験"`）
- `TurnText`: `remaining` = `lesson.Turn <= 0 ? lesson.MaxTurns : Math.Max(0, lesson.MaxTurns - lesson.Turn + 1)`（今のターンを含む残り。試験の `MaxTurns` は審査ターンの数）。`$"残り {remaining} / {lesson.MaxTurns}"`
- `ProgressLines`（この順に足す）:
  - レッスン（`!lesson.IsExam`）: 1 行 `$"獲得 {lesson.ParamGained}　クリア目標 {lesson.ClearTarget}　パーフェクト {lesson.PerfectTarget}"`（間は全角の空白）
  - 試験（`lesson.IsExam`）。`turns = lesson.ExamTurns`、`t = lesson.Turn`（1 始まり。開始前は 0）、`n = turns.Count`:
    1. `$"スコア {DisplayText.Thousands(lesson.ParamGained)}　順位 {ProduceFormulas.ExamRank(lesson.ParamGained, lesson.NpcScores)} 位"`
    2. `1 <= t && t <= n` のとき: `cur = turns[t - 1]`（**今のターンは添字 `t - 1`**。サーバーの `EffectExecutor` が `turns[Math.Max(0, state.Turn - 1)]` を使うのと同じ）で `$"このターン: {DisplayText.ParamName(cur.Param)}（ボーナス {cur.ScoreBonusPercent}%）"`
    3. `1 <= t && t < n` のとき: 添字 `t` から `n - 1` まで（今のターンの次から最後まで）の `DisplayText.ParamName(turns[k].Param)` を `"→"` でつないで `"次: " + それ`（例 `t = 1`、`turns` が 歌唱・律動・表現 なら `"次: 律動→表現"`）
    4. `t < 1` または `t > n` のときは 2・3 を足さない
- `StatusLines`（この順に足す）:
  1. `$"体力 {state.Hp} / {state.MaxHp}　元気 {lesson.Shield}"`（レッスン・試験の間の `state.Hp` は `LessonState` の体力: produce-server.md 6章）
  2. ステータス: 添字 `i` = 1 から `lesson.StatusValues.Count - 1` まで（添字 0 は `Nothing`。配列が短ければ、ある添字だけ見る）、値 `v = lesson.StatusValues[i]` が 0 でないものを `DisplayText.Status((StatusKind)i) + " " + v`（`(StatusKind)i` が `FocusBoost`・`ImpressionBoost` のときだけ末尾に `"%"`）にし、`"　"` でつないで 1 行。1 つも無ければ行を足さない
  3. `lesson.ParamBonuses` の各要素 `b` を `$"パラメータ上昇量増加 {b.Percent}%（残り {b.RemainingTurns} ターン）"` で 1 行ずつ（0 件なら足さない）
  4. `$"スキルカード使用 残り {lesson.UsesLeft}"`
- `PilesLabel` = `$"山札 {lesson.DrawPile.Count}　捨札 {lesson.Discard.Count}　除外 {lesson.Exiled.Count}"`
- `Hand`: `lesson.Hand` の添字 `i` ごとに `id = lesson.Hand[i]`、`enabled = lesson.UsableHand.Count == 0 || i >= lesson.UsableHand.Count || lesson.UsableHand[i]`（**`UsableHand` が空なら全部有効、`Hand` より短いときは範囲外を有効**。使えないカードを送ってもサーバーが `Rejected` で止める）→ `new LessonHandRowViewDto(id, enabled, lessonCardDtoFactory.Create(state, id))`

`DiffText(before, after)`: 次の 0 でないものを `"　"` でつなぐ。全部 0 なら `"変化なし"`。
- `dGain = after.Lesson.ParamGained - before.Lesson.ParamGained` → `(after.Lesson.IsExam ? "スコア " : "獲得 ") + DisplayText.Signed(dGain)`
- `dHp = after.Hp - before.Hp` → `"体力 " + DisplayText.Signed(dHp)`
- `dShield = after.Lesson.Shield - before.Lesson.Shield` → `"元気 " + DisplayText.Signed(dShield)`

`LessonEndText(before, after, startHp)`（**レッスン全体の差**）:
- `before` は最後の 1 操作の前の状態なので、体力の差 `after.Hp - before.Hp` は最後の操作の分しか無い。そこで体力だけはレッスン開始時の値 `startHp` と比べる。パラメータはレッスンの終わりにまとめて足される（produce.md 4.3）ので、`before` のパラメータはレッスン開始時の値と同じで、`before` との差がレッスン全体の差になる
- `var c = ProduceChange.Create(before, after);` → `var change = new ProduceChange(c.Singing, c.Rhythm, c.Expression, startHp.HasValue ? after.Hp - startHp.Value : 0);`（`startHp` が null（再開でレッスンの途中から入った）なら体力の行を出さない）
- `text = DisplayText.Change(change)`（week。0 でないものを改行でつないだ文字。全部 0 なら `""`）。`text` が `""` なら `"レッスン終了"`、そうでなければ `"レッスン終了\n" + text`

#### 3.2.4 `DeckListDtoFactory`

```csharp
public sealed class DeckListDtoFactory
{
    public DeckListDtoFactory(LessonCardDtoFactory lessonCardDtoFactory);
    public DeckListViewDto Create(ProduceStateResult state);
}
```

- `state` が null か `state.Lesson` が null: 区分 1 つ `new DeckSectionHeaderRowViewDto("レッスン中ではありません", new List<string>())`
- それ以外: 次の 4 つの区分を、この順で並べる

  | 区分の名前 | カード（インスタンス ID）の並び |
  |---|---|
  | 手札 | `lesson.Hand` の並びのまま |
  | 山札 | `lesson.DrawPile` を `List<int>` に写して `Sort()`（昇順。サーバーも昇順で返すが、並べ直しても同じ） |
  | 捨札 | `lesson.Discard` を同じく昇順 |
  | 除外 | `lesson.Exiled` を同じく昇順 |

  `header` = `$"{区分の名前} {枚数} 枚"`。`rows` = 各 ID の `card = lessonCardDtoFactory.Create(state, id)` を `$"{card.Title}　{card.Costs}\n{card.Description}"`。0 枚の区分の `rows` は `"（なし）"` の 1 行

#### 3.2.5 `ExamResultDtoFactory`（依存なし）

```csharp
public sealed class ExamResultDtoFactory
{
    public ExamResultViewDto Create(ProduceStateResult state);
}
```

- `state` が null か `state.ExamResult` が null: `new ExamResultViewDto("試験結果", new List<ExamRankingRowViewDto>(), "結果がありません。", null, "次へ", false, false)`
- それ以外（`r = state.ExamResult`）:
  - `title` = `$"{DisplayText.ExamKindName(r.Kind)} 結果（{r.Attempt + 1} 回目）"`（**`Attempt` は 0 始まり**: produce.md 5.1.1、glossary「挑戦回数」。初回は「1 回目」）
  - `ranking`: 行の元を `List` に、自分（スコア `r.Score`）→ NPC（`r.NpcScores` の添字の順）の順に足し、**挿入ソートでスコアの降順に並べる**（前の行のスコアが小さいときだけ入れ替える。同点は足した順のまま: 自分が NPC より上、NPC どうしは添字の小さいほうが上。自分の順位は `ProduceFormulas.ExamRank(r.Score, r.NpcScores)` と同じになる）。上から順位 `k` = 1, 2, … を振り（`r.Rank` は自分の順位しか無く、NPC の行の順位が要るので並べ直す。式はサーバーの `ExamRank` と同じなので、自分の行の `k` は `r.Rank` と一致する）、NPC の行に上から 1, 2, … と番号 `m` を振る。文字は、自分の行 `$"{k}位　あなた　{DisplayText.Thousands(score)} ◀"`（`IsPlayer` = true）、NPC の行 `$"{k}位　ライバル {m}　{DisplayText.Thousands(score)}"`（`IsPlayer` = false）
  - `outcome` = `r.Passed ? "合格！" : "不合格"`
  - `retryAvailable` = `state.Phase == ProducePhase.ExamResult`（再挑戦が残り、入力を待つ局面。produce.md 5.1.1）
  - `retryAvailable` なら `retryLabel` = `$"再挑戦（残り {state.ExamRetryLeft}）"`、`nextLabel` = `r.Passed ? "次へ" : "プロデュース終了"`。そうでなければ `retryLabel` = null、`nextLabel` = `"次へ"`
  - `passed` = `r.Passed`

#### 3.2.6 `ProduceResultDtoFactory`

```csharp
public sealed class ProduceResultDtoFactory
{
    public ProduceResultDtoFactory(PlayerLevelCatalog playerLevelCatalog);
    public ProduceResultViewDto Create(ProduceStateResult state);
}
```

- `state` が null か `state.Result` が null: `new ProduceResultViewDto("-", new[] { "結果はありません。" })`
- それ以外（`result = state.Result`）: `rank` = `$"ランク {DisplayText.Rank(result.Rank)}"`。`lines` は次の順（括弧の条件に合うものだけ）:
  1. `result.Ending == ProduceEndKind.Completed` なら `"プロデュース完了"`、それ以外は `"プロデュース終了"`（放棄は `ProduceMenu` から直接ホームへ戻るので、この画面には来ない。来ても止めない）
  2. `$"評価値 {DisplayText.Thousands(result.EvaluationValue)}"`
  3. （`result.FinalRank > 0` のとき。0 は最終試験を受けていない: `ProduceFormulas.Evaluate`）`$"最終試験 {result.FinalRank}位　スコア {DisplayText.Thousands(result.FinalScore)}"`
  4. （`DisplayText.ExamResultText(result.ExamResultKind)` が `""` でないとき）その文字
  5. `$"歌唱 {DisplayText.Thousands(state.Singing)} / 律動 {DisplayText.Thousands(state.Rhythm)} / 表現 {DisplayText.Thousands(state.Expression)}"`
  6. `"報酬"`
  7. `$"ガチャ通貨 +{DisplayText.Thousands(result.GachaCurrency)}"`
  8. `$"ゴールド +{DisplayText.Thousands(result.Gold)}"`
  9. `$"サポート強化pt +{DisplayText.Thousands(result.SupportPoints)}"`
  10. `$"経験値 +{DisplayText.Thousands(result.Exp)}　（プレイヤーLv {playerLevelCatalog.GetLevel(result.PlayerExp)}）"`（`PlayerExp` は付与したあとの累計）

#### 3.2.7 DI

`Bootstrap/BootstrapEntry.cs` の `RegisterUseCases` の最後、`builder.Register<CardOfferDtoFactory>(Lifetime.Singleton);` の次に足す（`PlayerLevelCatalog`・`SkillCardRowDtoFactory` は同じスコープに登録済み。`using Uta.Client.Presentation.Produce;` はある）:

```csharp
builder.Register<LessonCardDtoFactory>(Lifetime.Singleton);
builder.Register<LessonDtoFactory>(Lifetime.Singleton);
builder.Register<DeckListDtoFactory>(Lifetime.Singleton);
builder.Register<ExamResultDtoFactory>(Lifetime.Singleton);
builder.Register<ProduceResultDtoFactory>(Lifetime.Singleton);
```

### 3.3 View の IF と Presenter（`Uta.Client.Presentation.Produce`）

```csharp
public interface ILessonView
{
    void Set(LessonViewDto dto);
    void SetLastResult(string text);                     // 直前の操作の差。"" なら空の行
    event Action<int> CardClicked;                       // instanceId
    event Action SkipClicked;
    event Action MenuClicked;
    event Action PilesClicked;
}
public interface IDeckListView
{
    void Set(DeckListViewDto dto);
    event Action CloseClicked;
}
public interface IExamResultView
{
    void Set(ExamResultViewDto dto);
    event Action RetryClicked;
    event Action NextClicked;
}
public interface IProduceResultView
{
    void Set(ProduceResultViewDto dto);
    event Action HomeClicked;
}

[AssetAddress(nameof(LessonPage))]
public sealed class LessonPresenter : IPresenter
{
    [Inject] public LessonPresenter(LessonPage lessonPage, ProduceSessionState produceSessionState, LessonDtoFactory lessonDtoFactory, IProduceUseCase produceUseCase,
        ProduceFlow produceFlow, ProduceMenu produceMenu, DialogOpener dialogOpener, IScreenNavigator screenNavigator);   // : this((ILessonView)lessonPage, ...)
    public LessonPresenter(ILessonView lessonView, ProduceSessionState produceSessionState, LessonDtoFactory lessonDtoFactory, IProduceUseCase produceUseCase,
        ProduceFlow produceFlow, ProduceMenu produceMenu, DialogOpener dialogOpener, IScreenNavigator screenNavigator);
    public UniTask InitializeAsync();                    // 4 つを購読 → Refresh() → lessonView.SetLastResult("")。UniTask.CompletedTask
    public void Dispose();                               // disposed = true、4 つの購読を解く
    public UniTask UseCardAsync(int instanceId);
    public UniTask SkipAsync();
    public UniTask OpenMenuAsync();
    public UniTask OpenPilesAsync();
}

[AssetAddress(nameof(DeckListModal))]
public sealed class DeckListPresenter : IPresenter
{
    [Inject] public DeckListPresenter(DeckListModal deckListModal, ProduceSessionState produceSessionState, DeckListDtoFactory deckListDtoFactory, IScreenNavigator screenNavigator);
    public DeckListPresenter(IDeckListView deckListView, ProduceSessionState produceSessionState, DeckListDtoFactory deckListDtoFactory, IScreenNavigator screenNavigator);
    public UniTask InitializeAsync();                    // 購読 → deckListView.Set(deckListDtoFactory.Create(produceSessionState.Current))
    public void Dispose();
    public UniTask CloseAsync();
}

[AssetAddress(nameof(ExamResultPage))]
public sealed class ExamResultPresenter : IPresenter
{
    [Inject] public ExamResultPresenter(ExamResultPage examResultPage, ProduceSessionState produceSessionState, ExamResultDtoFactory examResultDtoFactory,
        IProduceUseCase produceUseCase, ProduceFlow produceFlow, DialogOpener dialogOpener);
    public ExamResultPresenter(IExamResultView examResultView, ProduceSessionState produceSessionState, ExamResultDtoFactory examResultDtoFactory,
        IProduceUseCase produceUseCase, ProduceFlow produceFlow, DialogOpener dialogOpener);
    public UniTask InitializeAsync();                    // 2 つを購読 → dto = examResultDtoFactory.Create(produceSessionState.Current) を持って examResultView.Set(dto)
    public void Dispose();
    public UniTask RetryAsync();
    public UniTask NextAsync();
}

[AssetAddress(nameof(ProduceResultPage))]
public sealed class ProduceResultPresenter : IPresenter
{
    [Inject] public ProduceResultPresenter(ProduceResultPage produceResultPage, ProduceSessionState produceSessionState, ProduceResultDtoFactory produceResultDtoFactory,
        IProduceUseCase produceUseCase, ProduceFlow produceFlow, DialogOpener dialogOpener);
    public ProduceResultPresenter(IProduceResultView produceResultView, ProduceSessionState produceSessionState, ProduceResultDtoFactory produceResultDtoFactory,
        IProduceUseCase produceUseCase, ProduceFlow produceFlow, DialogOpener dialogOpener);
    public UniTask InitializeAsync();                    // 購読 → produceResultView.Set(produceResultDtoFactory.Create(produceSessionState.Current))
    public void Dispose();
    public UniTask GoHomeAsync();
}
```

- `[Inject]` の付いたコンストラクターは `: this((IXxxView)view, ...)` で他方に渡す。Presenter はどこにも登録しない（`ProduceFlow`・`ProduceMenu` は `Produce` シーンのスコープ、ほかはルートのスコープにあり、基盤が子スコープで解決する）
- イベントの受け口は同期で `XxxAsync().Forget()` を呼ぶだけ（`CardClicked` → `UseCardAsync(id).Forget()`、`SkipClicked` → `SkipAsync()`、`MenuClicked` → `OpenMenuAsync()`、`PilesClicked` → `OpenPilesAsync()`、`CloseClicked` → `CloseAsync()`、`RetryClicked` → `RetryAsync()`、`NextClicked` → `NextAsync()`、`HomeClicked` → `GoHomeAsync()`）

**どの Presenter も week の形**（`CardOfferPresenter.PickAsync` を手本にする）: `XxxAsync` は先頭で `if (running) return;`、`running = true;`。本体を `try`、`catch (Exception e)`、`finally` で書く:
- `try`: 3.4 の本体。**フラグは確認ダイアログ・操作・`ProduceFlow` の呼び出しの終わりまで立てたまま**にする。`await` のあと、View・`screenNavigator`・`produceFlow`・`produceUseCase` に触る前に `if (disposed) return;`
- `catch (Exception e)`: `Debug.LogException(e); await dialogOpener.ShowInfoAsync("エラーが発生しました: " + e.Message);`（通信の失敗は `IProduceUseCase` が `ProduceStepResultKind.Failed` で返すので、ここに来るのはプログラムの誤りだけ）
- `finally`: `running = false;`
- **`produceFlow.HandleStepAsync`・`ShowCurrentAsync`・`ExitToHomeAsync` を呼んだあとは、View・`screenNavigator` に触らない**（その中で自分のページが閉じられ、`Dispose` が呼ばれる）
- 例外: `DeckListPresenter.CloseAsync` は 3.4.2 のとおり（`running`・`catch` を持たない）

### 3.4 Presenter の動き

`state` は `produceSessionState.Current`。

#### 3.4.1 `LessonPresenter`

フィールド（`running`・`disposed` のほかに）: `private LessonViewDto dto;`（最後に `Set` した Dto。初期値 null）、`private int? lessonStartHp;`（**レッスン開始時の体力**。初期値 null）。

`Refresh()`（private。`InitializeAsync` と、同じページのまま描き直すときに呼ぶ）:
- `state` が null か `state.Lesson` が null なら何もしない
- `lessonStartHp == null && state.Lesson.Turn <= 1` なら `lessonStartHp = state.Hp`（**そのレッスンで最初に `Turn` が 1 以下の状態を見た `Refresh` でだけ**保持する。1 ターンに複数枚使えるカードで `Turn` が 1 のまま体力が減っても上書きしない。再開で `Turn` が 2 以上から始まったら null のまま）
- `dto = lessonDtoFactory.Create(state); lessonView.Set(dto);`

`UseCardAsync(int instanceId)`（実行中フラグの中）:
- `row` = `dto` が null でなければ `dto.Hand` のうち `InstanceId == instanceId` の最初のもの。null か `Enabled == false` なら何もしない
- `await dialogOpener.ConfirmAsync(lessonDtoFactory.UseConfirmText(row), "使用", "やめる")` が `DialogResult.Positive` でなければ終わる → `if (disposed) return;` → `await StepAsync(true, instanceId);`

`SkipAsync()`（実行中フラグの中）: 確認なしで `await StepAsync(false, 0);`

`StepAsync(bool useCard, int instanceId)`（private。呼び出し元の実行中フラグの中で動く）:
1. `before = produceSessionState.Current`。`before` が null か `before.Lesson` が null なら何もしない。`wasExam = before.Lesson.IsExam`
2. `kind = useCard ? await produceUseCase.UseCardAsync(instanceId) : await produceUseCase.SkipLessonTurnAsync();` → `if (disposed) return;`
3. `after = produceSessionState.Current`。`stillHere` = `after != null && (after.Phase == ProducePhase.Lesson || after.Phase == ProducePhase.Exam) && after.ExamResult == null && after.Lesson != null`（**`ShowCurrentAsync` に任せても同じレッスンのページが積み直されるだけの状態**。この場合はページを作り直さず、その場で描き直す）
4. 分岐（上から最初に当たったもの）:
   - `Rejected`: `await dialogOpener.ShowInfoAsync(useCard ? "そのカードは使えません。" : "その操作はできません。");` → `if (disposed) return;` → `Refresh()`（`SetLastResult` は変えない）。`produceFlow` を呼ばない（`HandleStepAsync(Rejected)` の「その操作はできません。」を重ねて出さないため）
   - `Failed`: 何もしない（共通のダイアログは `ApiCore` が出している）
   - `Succeeded` で `after != null && !wasExam && (after.Lesson == null || after.Lesson.IsExam)`（**レッスンが終わった**）: `var text = lessonDtoFactory.LessonEndText(before, after, lessonStartHp); lessonStartHp = null;`（次のレッスン・試験の開始時の体力を取り直すため）→ `await dialogOpener.ShowInfoAsync(text);` → `if (disposed) return;` → `stillHere` なら（仕上げレッスンから続けて試験に入った）`Refresh(); lessonView.SetLastResult("");`、そうでなければ `await produceFlow.HandleStepAsync(kind);`
   - `Succeeded` で `stillHere`: `Refresh(); lessonView.SetLastResult(lessonDtoFactory.DiffText(before, after));`
   - `Recovered` で `stillHere`: `Refresh(); lessonView.SetLastResult("");`（取り直した状態は、直前の操作の結果とは限らないため差を出さない）
   - それ以外（局面が変わった・試験が終わった・`SessionEnded`）: `await produceFlow.HandleStepAsync(kind);`

`OpenMenuAsync()`（実行中フラグの中）: `await produceMenu.ShowAsync();`（ホームへ戻る・放棄は `ProduceMenu` が `ExitToHomeAsync` を呼ぶ。「閉じる」なら何も起きず、操作を続けられる）

`OpenPilesAsync()`（実行中フラグの中）: `await screenNavigator.PushModalAsync<DeckListPresenter>(playAnimation: false);`（閉じるのを待たない。モーダルが自分で閉じる）

#### 3.4.2 `DeckListPresenter`

フィールド: `private bool closed;`、`private bool disposed;`。

- `InitializeAsync()`: `deckListView.CloseClicked += OnCloseClicked;` → `deckListView.Set(deckListDtoFactory.Create(produceSessionState.Current));` → `UniTask.CompletedTask`
- `CloseAsync()`: `closed` か `disposed` なら何もしない。`closed = true;` → `await screenNavigator.PopModalAsync(this, playAnimation: false);`
- `Dispose()`: `disposed = true;`、`deckListView.CloseClicked -= OnCloseClicked;`

#### 3.4.3 `ExamResultPresenter`

フィールド（`running`・`disposed` のほかに）: `private ExamResultViewDto dto;`。

`RetryAsync()`（実行中フラグの中）: `dto` が null か `dto.RetryAvailable == false` なら何もしない。`await dialogOpener.ConfirmAsync("試験を最初からやり直します。体力・デッキは試験の開始前に戻ります。よろしいですか？")` が `Positive` でなければ終わる → `if (disposed) return;` → `var kind = await produceUseCase.DecideExamRetryAsync(true);` → `if (disposed) return;` → `await produceFlow.HandleStepAsync(kind);`（`Succeeded` の応答は局面 `Exam`・`ExamResult == null` で、`ShowCurrentAsync` がこのページを閉じてレッスンのページを積む。`Rejected`・`Failed` はこのページに残る）

`NextAsync()`（実行中フラグの中）: `dto` が null なら何もしない。
- `dto.RetryAvailable` のとき: `dto.Passed == false` なら `await dialogOpener.ConfirmAsync("プロデュースを終了します。評価と報酬を受け取ります。よろしいですか？")` が `Positive` でなければ終わる（`dto.Passed` なら確認なし）→ `if (disposed) return;` → `var kind = await produceUseCase.DecideExamRetryAsync(false);` → `if (disposed) return;` → `await produceFlow.HandleStepAsync(kind);`
- そうでないとき（結果を見せるだけ。`ExamResult` が null の場合も）: `produceUseCase.MarkExamResultShown();` → `await produceFlow.ShowCurrentAsync();`（`ShowCurrentAsync` がこのページを閉じ、今の局面の画面を積む。印が立っているので試験結果は先出しされない: 3.5）

#### 3.4.4 `ProduceResultPresenter`

`GoHomeAsync()`（実行中フラグの中）: `produceUseCase.ClearSession();` → `await produceFlow.ExitToHomeAsync();`（`Home` シーンを読み込み直す。この Presenter はシーンごと破棄される）
- **この画面には戻れない**: 戻るボタンは無い（P3）。報酬はサーバーで付与済み（局面 `Finished` の応答を受けたときに `ProduceUseCase` が所持品を取り直している）ので、もう一度押せなくても失うものは無い。サーバーのセッションは `Finished` で終わっていて、状態も空なので、ホームの「再開」は出ない

### 3.5 `ProduceFlow` に足すもの

`ProduceFlow.PushForPhaseAsync(ProducePhase phase)`（`ShowCurrentAsync` が背景より上を全部閉じてから呼ぶ）を次の形にする。`ShowCurrentAsync`・`HandleStepAsync`・`ExitToHomeAsync`・`WeekSelect`・`CardOffer`・`default` は変えない。フィールドは今の `produceSessionState`・`screenNavigator`・`dialogOpener` を使う。

```csharp
protected virtual async UniTask PushForPhaseAsync(ProducePhase phase)
{
    // タスク 4b で足す: 局面が何であっても、見せていない試験結果を先に出す（再挑戦が残らず ExamResult の局面を飛ばした応答を含む。screen-design.md 7.6）
    var state = produceSessionState.Current;
    if (state != null && state.ExamResult != null && !produceSessionState.ExamResultShown)
    {
        await screenNavigator.PushPageAsync<ExamResultPresenter>(playAnimation: false);
        return;
    }

    switch (phase)
    {
        case ProducePhase.WeekSelect: …（今のまま）
        case ProducePhase.CardOffer: …（今のまま）
        case ProducePhase.Lesson:       // タスク 4a で足す
        case ProducePhase.Exam:
            await screenNavigator.PushPageAsync<LessonPresenter>(playAnimation: false);
            return;
        case ProducePhase.ExamResult:   // タスク 4b で足す
            if (state != null && state.ExamResult != null)
            {
                await screenNavigator.PushPageAsync<ExamResultPresenter>(playAnimation: false);
                return;
            }
            // 結果が無い（通常は起きない）。セッションはサーバーに残り、ホームの「再開」の GetState は局面 ExamResult の結果を返すので、再開すれば試験結果が出る
            await dialogOpener.ShowInfoAsync("試験の結果を取得できませんでした。ホームから再開してください。");
            await ExitToHomeAsync();
            return;
        case ProducePhase.Finished:     // タスク 4b で足す
            await screenNavigator.PushPageAsync<ProduceResultPresenter>(playAnimation: false);
            return;
        default: …（今のまま。「この局面の画面は準備中です」）
    }
}
```

- 試験結果の印は `ProduceSessionState.Set` で false に戻るので、新しい応答の `ExamResult` は必ず 1 回見せる。サーバーは、試験が終わった操作の応答と、局面 `ExamResult` の応答にだけ `ExamResult` を入れる（`ProduceStateResultFactory`）ので、再挑戦の判断のあとの応答で同じ結果が二度出ることは無い
- これで「準備中」の分岐は `Nothing` と未知の値だけに残る。`ProduceEntry` は `HasActive`（`Finished` を含まない）が false ならホームへ戻すので、`Finished` の結果のページは操作のあと（`HandleStepAsync` → `ShowCurrentAsync`）からだけ出る

### 3.6 View の実装（P3 の骨格に足す）

フィールドの宣言は P3 3.1 のまま変えない（クラスの宣言に `IXxxView` を足し、`using System;` と、要るなら `System.Collections.Generic`・`Uta.Client.Presentation.Common` を足す）。形は foundation 3.3.3（ボタンの `onClick` は `Awake` で購読してイベントを起こす。解除は書かない。行は `UiObjects.ClearChildren` → `UiObjects.AddRow`。`WeekPage.cs`・`CardOfferModal.cs` を手本にする）。`Set` の引数が null なら `ArgumentNullException`。C# は文字・表示/非表示・押せるかだけを変える（例外は `ExamRankingRowView.Set` の色: 決めたこと 11）。

```csharp
// LessonPage（header・turnText・menuButton・progressText・statusText・lastResultText・pilesButton・handContent・handRowPrefab・skipButton）
public sealed class LessonPage : PageBase, ILessonView
{
    public event Action<int> CardClicked; public event Action SkipClicked; public event Action MenuClicked; public event Action PilesClicked;
    /// <summary>skipButton・menuButton・pilesButton の Button.onClick で、それぞれ SkipClicked・MenuClicked・PilesClicked を起こす。header の BackButton は Prefab で非アクティブ。購読しない</summary>
    private void Awake();
    /// <summary>
    /// header.SetTitle(dto.Title); turnText.text = dto.TurnText; progressText.text = string.Join("\n", dto.ProgressLines); statusText.text = string.Join("\n", dto.StatusLines);
    /// pilesButton.SetLabel(dto.PilesLabel); UiObjects.ClearChildren(handContent);
    /// 添字 i ごとに: var h = dto.Hand[i]; var row = UiObjects.AddRow(handRowPrefab, handContent, "Card" + i); row.Set(h.Card); row.SetInteractable(h.Enabled);
    /// var id = h.InstanceId; row.Button.onClick.AddListener(() => CardClicked?.Invoke(id));（ラムダはループの中のローカル変数 id を使う）
    /// </summary>
    public void Set(LessonViewDto dto);
    /// <summary>lastResultText.text = text ?? ""</summary>
    public void SetLastResult(string text);
}

// DeckListModal（listContent・sectionHeaderPrefab・cardRowPrefab・closeButton）
public sealed class DeckListModal : ModalBase, IDeckListView
{
    public event Action CloseClicked;
    private void Awake();   // closeButton.Button.onClick.AddListener(() => CloseClicked?.Invoke());
    /// <summary>
    /// UiObjects.ClearChildren(listContent); 区分の添字 s ごとに UiObjects.AddRow(sectionHeaderPrefab, listContent, "Section" + s).SetText(dto.Sections[s].Header);
    /// 続けて行の添字 r ごとに UiObjects.AddRow(cardRowPrefab, listContent, "Row" + s + "_" + r).SetText(dto.Sections[s].Rows[r]);
    /// </summary>
    public void Set(DeckListViewDto dto);
}

// ExamResultPage（titleText・rankingContent・rankingRowPrefab・outcomeText・retryButton・nextButton）
public sealed class ExamResultPage : PageBase, IExamResultView
{
    public event Action RetryClicked; public event Action NextClicked;
    private void Awake();   // retryButton → RetryClicked、nextButton → NextClicked
    /// <summary>
    /// titleText.text = dto.Title; UiObjects.ClearChildren(rankingContent); 添字 i ごとに UiObjects.AddRow(rankingRowPrefab, rankingContent, "Rank" + i).Set(dto.Ranking[i]);
    /// outcomeText.text = dto.Outcome; retryButton.gameObject.SetActive(dto.RetryLabel != null); RetryLabel が null でなければ retryButton.SetLabel(dto.RetryLabel);
    /// nextButton.SetLabel(dto.NextLabel);
    /// </summary>
    public void Set(ExamResultViewDto dto);
}

// ProduceResultPage（rankText・linesText・homeButton）
public sealed class ProduceResultPage : PageBase, IProduceResultView
{
    public event Action HomeClicked;
    private void Awake();   // homeButton → HomeClicked
    /// <summary>rankText.text = dto.Rank; linesText.text = string.Join("\n", dto.Lines);</summary>
    public void Set(ProduceResultViewDto dto);
}
```

行の View（P3 3.1 の骨格に足す）:

| 型 | 足すメンバー |
|---|---|
| `DeckSectionHeaderRowView` | `public void SetText(string text)`（`headerText.text = text ?? "";`） |
| `DeckCardRowView` | `public void SetText(string text)`（`this.text.text = text ?? "";`。フィールド名が `text` なので `this.` を付ける） |
| `ExamRankingRowView` | `public void Set(ExamRankingRowViewDto dto)`（dto が null なら `ArgumentNullException`。`text.text = dto.Text ?? ""; text.color = dto.IsPlayer ? UiTheme.Accent : UiTheme.Text;`。`background` は触らない。`using System;`・`using Uta.Client.Presentation.Common;` を足す） |

View の EditMode のテストは書かない（foundation 3.3.7。参照の欠けは P1 の `PrefabContractTests`、子の名前は P3 の `ProducePrefabTests`。表示は PlayMode のテストと 5.3 の手動で見る）。

### 3.7 PlayMode のテスト（`Tests/PlayMode/ProduceShortestScenarioTests.cs`）

ローカルのサーバーに対し、画面のボタンを押して最短シナリオ（`ScenarioId` 1: 週 1 `Action` → 週 2 `Finishing` → 週 3 `FinalExam`。編成のシナリオの既定は 0 番目 = ID の昇順の先頭 = 1）を最後まで通す。カードは使わず、スキップだけで進める（獲得 0 → スキルカードの選択肢は出ない。最終試験はスコア 0 で 6 位 → 不合格 → 局面 `ExamResult`（再挑戦の残り 3）→「プロデュース終了」→ 確認 → `Finished`）。

asmdef（`Tests/PlayMode/Uta.Client.Tests.PlayMode.asmdef`）: `references` の末尾に `"Uta.Client.Application"`・`"Uta.Shared.Domain"` を足す（`IProduceUseCase`・`ProduceSessionState` を使い、その IF のメンバーが Shared.Domain の型を含むため）。ほかは変えない。

```csharp
using System.Collections;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Uta.Client.Application.Produce;
using Uta.Client.Presentation.Common.Parts;
using Uta.Client.Presentation.Formation;
using Uta.Client.Presentation.Home;
using Uta.Client.Presentation.Produce;
using Uta.Client.Presentation.Title;
using VContainer;
using VContainer.Unity;

namespace Uta.Client.Tests
{
    /// <summary>最短シナリオをスキップだけで最後まで通す。ローカルのサーバー（http://localhost:5000）が要る。</summary>
    public sealed class ProduceShortestScenarioTests
    {
        private const float HomeTimeoutSeconds = 30f;
        private const float RunTimeoutSeconds = 300f;

        /// <summary>テストの進み具合（1 つの状態で 1 回だけ押すための鍵と、通った画面の印）。</summary>
        private sealed class Progress
        {
            public string LastKey;
            public string Failure;
            public bool SawLesson;
            public bool SawExamResult;
            public bool SawResult;
            public int MismatchFrames;   // 結果のページの文字が期待と違ったまま続いたフレーム数
        }

        [UnityTearDown]
        public IEnumerator TearDown() { yield return TestScenes.DestroyPersistentScopes(); }

        [UnityTest]
        [Category("Server")]
        public IEnumerator ShortestScenario_SkipOnly_ReachesResultThenHome() { … 下の手順 … }
    }
}
```

テストの手順:
1. `yield return TestScenes.BootToTitle();` → `TestScenes.StartButton(Object.FindAnyObjectByType<TitlePage>()).onClick.Invoke();` → `yield return TestWait.Until(IsHomeReady, HomeTimeoutSeconds, "Home のページ。ローカルのサーバー（http://localhost:5000）が起動しているか確かめる");`（`IsHomeReady` は `TitleToHomeTests` と同じ中身を private static で書く）
2. `var resolver = RootResolver(); var session = resolver.Resolve<ProduceSessionState>();` → `yield return resolver.Resolve<IProduceUseCase>().AbandonAsync().ToCoroutine();`（前の回の残りのプロデュースを消す。無ければサーバーが「進行中でない」を返し、そのまま true になる）
3. `var progress = new Progress();` → `yield return TestWait.Until(() => Step(session, progress), RunTimeoutSeconds, "最短シナリオ → プロデュース結果 → ホーム（どこで止まったかは [ProduceTest] のログを見る）", () => progress.Failure);`
4. 終わったら: `Assert.IsNull(session.Current)`、`Assert.IsTrue(progress.SawLesson)`、`Assert.IsTrue(progress.SawExamResult)`、`Assert.IsTrue(progress.SawResult)`

`Step(ProduceSessionState session, Progress p)`（private static、`bool`。毎フレーム呼ばれ、true で終わる）。`op` = `session.Current == null ? -1 : session.Current.OperationNumber`。上から最初に当たったものを 1 つ行い、`false` を返す（1 だけ `true`）:
1. `p.SawResult && IsHomeReady()` → `true` を返す
2. `dialog = Active<DialogView>()` が null でない: `buttons = dialog.GetComponentsInChildren<ButtonView>()` が 0 件なら（`DialogPresenter.InitializeAsync` がまだメッセージとボタンを入れていない）何もせずに `false` を返す。1 件以上なら `message` = `Text(dialog, "MessageText")`（下の補助。`MessageText` はダイアログの子のどこかにあるので、名前で探す: `dialog.GetComponentsInChildren<TMP_Text>()` のうち名前が `"MessageText"` のもの）。`index` = `message` が `"どのレッスンにしますか？"`・`"レッスン終了"`・`"プロデュースを終了します。"`・`"バージョンが変わったため"` のどれかで始まれば 0、そうでなければ `p.Failure = "想定外のダイアログ: " + message` で終わる。`button` = `buttons` のうち名前が `"Button" + index` のもの（無ければ `p.Failure = "ダイアログのボタンが無い: " + message`）→ `TryClick(p, "dialog:" + op + ":" + message, button)`
3. `Active<CardOfferModal>()` が null でない → `p.Failure = "スキルカードの選択肢が出た（スキップだけなら出ない想定）"`
4. `result = Active<ProduceResultPage>()` が null でない: `rank` = `Text(result, "Body/Main/RankText")`、`lines` = `Text(result, "Body/Main/LinesText")`。`rank` が `"ランク "` で始まり、`lines` が `"評価値"` を含むなら `p.MismatchFrames = 0; p.SawResult = true;` → `TryClick(p, "result", Child(result, "Body/Main/HomeButton"))`。そうでなければ（`InitializeAsync` の前の Prefab の初期文字のことがある）`p.MismatchFrames++` し、120 を超えたら `p.Failure = "プロデュース結果の文字: " + rank + " / " + lines`、超えていなければ何もしない
5. `exam = Active<ExamResultPage>()` が null でない: `title` = `Text(exam, "Body/Main/TitleText")`、`outcome` = `Text(exam, "Body/Main/OutcomeText")`。`title == "最終試験 結果（1 回目）" && outcome == "不合格"` なら `p.MismatchFrames = 0; p.SawExamResult = true;` → `TryClick(p, "exam:" + op, Child(exam, "Body/Main/NextButton"))`。そうでなければ 4 と同じく `p.MismatchFrames++` し、120 を超えたら `p.Failure = "試験結果の文字: " + title + " / " + outcome`
6. `lesson = Active<LessonPage>()` が null でない: `p.SawLesson = true;` → `TryClick(p, "lesson:" + op, 子 "Body/Main/SkipButton")`
7. `week = Active<WeekPage>()` が null でない: 子 `"Body/Main/ActionList"` の直下の `ButtonView` のうち、子の `TMP_Text` の文字が `"レッスン"` か `"仕上げレッスン"` のもの。無ければ `p.Failure = "週の行動にレッスンが無い"`。あれば `TryClick(p, "week:" + op, それ)`
8. `formation = Active<FormationPage>()` が null でない → `TryClick(p, "formation", 子 "Body/Main/StartButton")`
9. `!p.SawResult` で `home = Active<HomePage>()` が null でない → `TryClick(p, "home", 子 "Body/Main/PrimaryButton")`

補助（どれも private static）:
- `T Active<T>() where T : Component`: `var o = Object.FindAnyObjectByType<T>(); return o != null && o.gameObject.activeInHierarchy ? o : null;`
- `ButtonView Child(Component root, string path)`: `root.transform.Find(path)` の `ButtonView`。無ければ null（`TryClick` が失敗にする）
- `string Text(Component root, string pathOrName)`: `root.transform.Find(pathOrName)` があればその `TMP_Text.text`。無ければ `root.GetComponentsInChildren<TMP_Text>()` のうち `gameObject.name == pathOrName` の最初のものの `text`。どちらも無ければ `""`
- `void TryClick(Progress p, string key, ButtonView view)`: `view` が null なら `p.Failure = key + " のボタンが無い"`。`key == p.LastKey` なら何もしない（**1 つの状態で 1 回だけ押す**。操作の応答で `op` が進むか、画面・ダイアログが変わると鍵が変わる）。`view.Button.interactable` が false か `view.gameObject.activeInHierarchy` が false、またはいずれかの `PageContainer`・`ModalContainer`（`PageContainer.Instances`・`ModalContainer.Instances`）が `IsInTransition` なら何もしない（鍵も変えない。Push の途中のページは表示されて文字も入っているので、そこで「ホームへ」を押すとシーンの読み込みで破棄された `PageContainer` に Push の続きが触り、`MissingReferenceException` になる）。押すときは `p.LastKey = key; Debug.Log("[ProduceTest] " + key); view.Button.onClick.Invoke();`
- `IObjectResolver RootResolver()`: `TestScenes.DestroyPersistentScopes` と同じく、`DontDestroyOnLoad` に置いた仮の `GameObject` から `scene.GetRootGameObjects()` を取り（仮のものはすぐ `Destroy`）、`LifetimeScope` を持つ最初の root の `Container` を返す。無ければ `Assert.Fail("ルートの LifetimeScope が DontDestroyOnLoad に無い")`（`DontDestroyOnLoad` に `LifetimeScope` を置くのは `BootstrapEntry` のルートのスコープだけ: `BootstrapEntry.cs` の `LifetimeScope.Create` → `DontDestroyOnLoad(scope.gameObject)`。シーンのスコープは各シーンにある）

- 押し方は `TitleToHomeTests` と同じく `Button.onClick.Invoke()`（入力の仕組みを通さない）。Prefab の子のパスは `ProducePrefabTests`・`HomePrefabTests` と同じ
- 確かめないもの: カードの使用・確認ダイアログの「使用」、山札などの一覧、再挑戦、メニュー、見た目と字形。5.3 の手動に残す

## 4. タスク

各タスクの終わりに `unity recompile --format json`（`client/uta` で実行）でコンパイルエラー 0、EditMode のテストが全部通る状態にする。EditMode のテストは Editor を開いたまま `TestRunnerApi` を eval で回す（CLAUDE.md「ビルド・テスト・実行」・[unity7-evaluation.md](../wiki/architecture/unity7-evaluation.md) 4章）。**Editor を開けない・eval で回せない環境では、通ったとは書かず、確かめていないと報告する**。新しい `.cs` の `.meta` は `unity recompile` のあとにできる。

### タスク 1: 文字・Dto・カード 1 枚の表示の値

触る: 2章の表のタスク 1 の行。参照: 3章の冒頭、3.1、3.2.1、3.2.2、5.1 の表のタスク 1 の行、5.2 の「テスト用の部品」と `DisplayTextLessonTests`・`LessonCardDtoFactoryTests`。

手順: 3.1 の `DisplayText` の 7 つのメソッド、3.2.1 の Dto 7 つ、3.2.2 の `LessonCardDtoFactory` を作る。5.2 の「テスト用の部品」の `LessonTestData` を作り、5.2 の 2 つのテストを書く。

境界: `Status` の表に無い値（`(StatusKind)99`）、`Deck` に無いインスタンス ID、`state.Lesson` が null（`LessonEnhanced` を見ない）。

確かめ方: 5.1 の表のタスク 1 の行。

### タスク 2: View の IF と実装

触る: 2章の表のタスク 2 の行。参照: 3章の冒頭、3.2.1、3.3 の 4 つの IF、3.6。

手順:
1. P3 の骨格のフィールドが 3.6 のコメントの名前と同じであることを確かめる。違えば止まって報告する
2. 3.3 の IF 4 つと、3.6 の View の実装を書く

確かめ方: 5.1 の表のタスク 2 の行。

### タスク 3: DtoFactory・DI

触る: 2章の表のタスク 3 の行。参照: 3章の冒頭、3.2.3〜3.2.7、5.1 の表のタスク 3 の行、5.2 の「テスト用の部品」と 4 つの DtoFactory のテスト。

手順: 3.2.3〜3.2.6 の DtoFactory 4 つと 3.2.7 の DI の 5 行を書き、5.2 のテストを書く。

境界: `UsableHand` が空・`Hand` より短い。`StatusValues` が 13 より短い。`ExamTurns` の最後のターン（「次:」を出さない）・`Turn` が 0。NPC と同点。`ExamResult`・`Result` が null。`startHp` が null。

確かめ方: 5.1 の表のタスク 3 の行。

### タスク 4 の分け方（依存の向き）

`LessonPresenter` は `DeckListPresenter` を型で参照し、`ProduceFlow` は `LessonPresenter`・`ExamResultPresenter`・`ProduceResultPresenter` を参照するので、参照される側を先に作る: 4a → 4b。`ProduceFlow` の `case` は、Push する Presenter ができたタスクで足す。

### タスク 4a: レッスン・試験の画面と、山札などの一覧

触る: 2章の表のタスク 4a の行。参照: 3章の冒頭、3.3、3.4.1、3.4.2、3.5（`Lesson`・`Exam` の `case` だけ）、5.1 の表のタスク 4a の行、5.2 の「テスト用の部品」と `LessonPresenterTests`・`DeckListPresenterTests`・`ProduceFlowTests` の 4a の行。

手順:
1. 3.3・3.4.2 のとおり `DeckListPresenter` を作る
2. 3.3・3.4.1 のとおり `LessonPresenter` を作る
3. 3.5 の `case ProducePhase.Lesson:`・`case ProducePhase.Exam:` だけを足す（試験結果の先出しと `ExamResult`・`Finished` は 4b）
4. 5.2 の `DeckListPresenterTests`・`LessonPresenterTests` と、`ProduceFlowTests` の追記のうち 4a の 2 本を書く
5. `"準備中です: Lesson"`・`"準備中です: Exam"` を期待している既存のテストがあれば、week のタスク 4b の 3 と同じ考えで直し、報告に書く（2026-12-05 の時点では無い）

境界: 手札に無いインスタンス ID、`Enabled == false` のカード、確認で「やめる」、`Rejected`・`Failed`・`Recovered`・`SessionEnded`、例外。

確かめ方: 5.1 の表のタスク 4a の行。

### タスク 4b: 試験結果・プロデュース結果の画面

触る: 2章の表のタスク 4b の行。参照: 3章の冒頭、3.3、3.4.3、3.4.4、3.5（先出しと `ExamResult`・`Finished`）、5.1 の表のタスク 4b の行、5.2 の「テスト用の部品」と `ExamResultPresenterTests`・`ProduceResultPresenterTests`・`ProduceFlowTests` の 4b の行。

手順:
1. 3.3・3.4.3・3.4.4 のとおり 2 つの Presenter を作る
2. 3.5 の先出し（`switch` の前）と `case ProducePhase.ExamResult:`・`case ProducePhase.Finished:` を足す
3. 5.2 の 2 つのテストと、`ProduceFlowTests` の追記のうち 4b の 5 本を書く
4. `"準備中です: ExamResult"`・`"準備中です: Finished"` を期待している既存のテストがあれば、4a の 5 と同じく直す

境界: `ExamResult == null` でページが出た、再挑戦の残りが無い局面、`Result == null`。

確かめ方: 5.1 の表のタスク 4b の行。

### タスク 5: PlayMode のテスト

触る: 2章の表のタスク 5 の行。参照: 3章の冒頭、3.7、5.1 の表のタスク 5 の行。

手順: 3.7 のとおり asmdef に 2 つの参照を足し、テストを 1 本書く。ローカルのサーバーを上げて（unity7-evaluation.md 4章の「ローカルのサーバーの上げ下げ」）、PlayMode のテストを全部回す。

確かめ方: 5.1 の表のタスク 5 の行。サーバーを上げられない環境では、`Server` の分は確かめていないと報告する（`Smoke` は回す）。

### タスク 6: wiki の記録

1. [screen-design.md](../wiki/architecture/screen-design.md)（frontmatter の `updated` を実施日に）:
   - 2章の表の下の「山札・捨札の確認（PRD-08）は、レッスン中に開くモーダルとして持つ案」を「山札・捨札・除外の確認（PRD-08）は、レッスンのページのボタンから開くモーダル（`DeckListModal`）」に直す
   - 6章の 1 つ目の項目（「…**使用可否の判定と予測値の表示**をする」）の末尾に「（MVP は下の項目のとおり、使用可否はサーバーの `UsableHand`、予測値は出さない）」を足す
   - 7.6 に次を足す: 「レッスン・試験の間は、操作のあとも局面が `Lesson`・`Exam` のままで試験結果が無ければ、同じページをその場で描き直す（仕上げレッスンから試験に入るときも同じ）。レッスンが終わるたびに『レッスン終了』とレッスン全体の差のダイアログを出す」「試験結果の画面は、まだ見せていない `ExamResult` があれば局面によらず先に出す（印は `IProduceUseCase.MarkExamResultShown()`。新しい応答で消える）」「プロデュース結果の『ホームへ』は `IProduceUseCase.ClearSession()` のあと `Home` シーンへ」
   - 7.6 の「叩き台との差」の見出しを「叩き台との差（週・授業・支給・カードの選択肢・レッスン・試験・結果）」にし、次の行を足す: 試験結果に報酬の欄を出さない（`ExamResultDto` に報酬が無い）、最終評価の内訳を出さない（合計だけ）、ターン終了時の効果の 1 件ずつの表示の代わりに操作の前後の差を出す、順位表のライバルの名前は仮の「ライバル 1・2…」、山札などの一覧は [≡] ではなくページのボタンから開く、ステータスの説明は出さない
   - 「実装メモ」の先頭に「画面 6/6（レッスン・試験・試験結果・プロデュース結果。<実施日>。この計画へのリンク `../../plans/2026-11-03-client-screens-lesson.md`）」の節を、画面 5/6 の節の書き方に合わせて足す: DtoFactory（`LessonDtoFactory`・`LessonCardDtoFactory`・`DeckListDtoFactory`・`ExamResultDtoFactory`・`ProduceResultDtoFactory`）、PlayMode のテスト（`ProduceShortestScenarioTests`。`Server`）、View の IF は P3 3.2 の表と違い `Set(<画面>ViewDto)` にまとめたこと、計画と違ったところ（無ければ「なし」）
2. [produce-server.md](../wiki/architecture/server/produce-server.md)（frontmatter の `updated` を実施日に）6章: `ExamResultDto` の行の `Attempt` を `Attempt`（挑戦回数。0 始まり）に、`LessonDto` の行の `ExamTurns`(`ExamTurnDto[]`。試験のときだけ) を `ExamTurns`(`ExamTurnDto[]`。試験のときだけ。今のターンは添字 `Turn - 1`) に直す
3. [索引](2026-11-07-client-screens-index.md): 1章の表の lesson の状態を `in-progress` にする（`done` はタスク 7）
4. `python -I .claude/skills/linting-wiki/lint_wiki.py` のエラーが 0

### タスク 7: 受け入れ（進行役）

5.3 を回す。結果を実装メモと PR に書く。5.3 の 2・3（手動）はユーザーに頼み、返事を待つ間は 1 までで止めてよい。

順 7 の完了の記録（**5.3 の 3 で通し A・通し B の両方が通り、かつ [索引](2026-11-07-client-screens-index.md) の 1章の表で、この計画以外の全部の計画が `done` のときだけ**。どれかが欠ければ飛ばし、何が残っているかを報告する）:
1. [unity7-evaluation.md](../wiki/architecture/unity7-evaluation.md) 2章の表に 1 行足す（項目: 「プロデュースの画面（レッスン・試験・試験結果・結果）を Windows の IL2CPP で最後まで通した。`LessonDto`（`bool[]` の `UsableHand` を含む入れ子）・`ExamResultDto`・`ProduceResultResponse` の MessagePack の送受信を含む」、方法: 「手動」、日付）。通らなかった所は、その表の結果の列に事実を書く（通し B が中間試験の不合格で終わったときは「初級は中間試験の不合格で終了（最終試験は未到達）」）
2. [game-spec.md](../wiki/overview/game-spec.md)（frontmatter の `updated` を実施日に）の「実装計画の単位と順」の表の順 7 の行の 2 列目の先頭に `**done**（<日付>。完了条件 6（最短シナリオと初級の通し）を Windows の IL2CPP で確かめた）` を足す（ほかの文とリンクはそのまま）
3. 索引の 1章の表の lesson の状態を `done` にする
4. この計画の frontmatter の `status` を `done`、`updated` を実施日にする（**計画の `done` も、5.3 の 3 の通し A・通し B が済んでから**。済んでいなければ `in-progress` のままにし、残りを報告する。索引の状態と game-spec の順 7 をそろえるため）
5. `python -I .claude/skills/linting-wiki/lint_wiki.py` のエラーが 0

## 5. 動作検証

### 5.1 タスクごとの確かめ方

EditMode・PlayMode のテストの回し方は CLAUDE.md「ビルド・テスト・実行」と [unity7-evaluation.md](../wiki/architecture/unity7-evaluation.md) 4章（どちらも `client/uta` で、Editor を開いたまま）。件数の「合わせて」は、week の受け入れ（2026-12-05）の EditMode 542 件を元にした目安で、違えば数の差を報告に書く（失敗 0 が条件）。

| タスク | コマンド | 期待する結果 |
|---|---|---|
| 1 | `unity recompile --format json` → EditMode の全件 | エラー 0・警告 0。失敗 0。`DisplayTextLessonTests` 8 件・`LessonCardDtoFactoryTests` 4 件が通る（合わせて 554 件） |
| 2 | `unity recompile --format json` → EditMode の全件 | エラー 0・警告 0。失敗 0（件数は変わらない）。`PrefabContractTests`・`ProducePrefabTests` が通る |
| 3 | 同上 | 失敗 0。`LessonDtoFactoryTests` 19 件・`DeckListDtoFactoryTests` 2 件・`ExamResultDtoFactoryTests` 7 件・`ProduceResultDtoFactoryTests` 3 件が通る（合わせて 585 件） |
| 4a | 同上 | 失敗 0。`DeckListPresenterTests` 3 件・`LessonPresenterTests` 20 件・`ProduceFlowTests` の追記 2 件が通る（合わせて 610 件） |
| 4b | 同上 | 失敗 0。`ExamResultPresenterTests` 11 件・`ProduceResultPresenterTests` 3 件・`ProduceFlowTests` の追記 5 件が通る（合わせて 629 件） |
| 5 | ローカルのサーバーを上げる → `unity recompile --format json` → PlayMode の全件（unity7-evaluation.md 4章の手順 1〜5。手順 3 の `categoryNames` を消す）→ サーバーを止める | エラー 0。結果の `<test-run>` が `failed="0"`。`ProduceShortestScenarioTests.ShortestScenario_SkipOnly_ReachesResultThenHome` が通る（PlayMode は合わせて 4 件） |
| 6 | `python -I .claude/skills/linting-wiki/lint_wiki.py` | 終了コード 0（エラー 0） |

### 5.2 足すテストケース

置き場: `Tests/EditMode/`（名前空間 `Uta.Client.Tests`）。書き方は week の `WeekPresenterTests.cs`・`CardOfferPresenterTests.cs`・`WeekDtoFactoryTests.cs` を手本にする（偽の View はテストのファイルの中に `private sealed class`。`CallLog` を偽の View・`FakeScreenNavigator`・`FakeDialogOpener`・`FakeProduceUseCase`・`FakeProduceFlow` で共有し、`log.Entries` の並びで確かめる。非同期は `[UnityTest]` + `UniTask.ToCoroutine`）。

#### テスト用の部品（`Tests/EditMode/Support/LessonTestData.cs`）

`internal static class LessonTestData`（ファイルは `using System;`・`using System.Collections.Generic;`・`using Uta.Shared.Domain.Lesson;`・`using Uta.Shared.Domain.Produce;`・`using Uta.Client.Application.Produce;`・`using Uta.Client.Presentation.Produce;` を書き、`using Uta.MasterData;` は書かない。マスタの型は `Uta.MasterData.` を付ける）:

- `Uta.MasterData.MemoryDatabase Db()`: `TestMasterData.Build(b => { b.Append(new[] { カード 2 行 }); b.Append(new[] { 面 3 行 }); })`。カード 1: `new Uta.MasterData.Card { CardId = 1, Name = "テストカード", Plan = Uta.MasterData.Plan.Free, Type = Uta.MasterData.CardType.Active, Rarity = Uta.MasterData.Rarity.SR, UnlockLv = 1 }`、カード 2: `{ CardId = 2, Name = "不調カード", Plan = Free, Type = Trouble, Rarity = N, UnlockLv = 1 }`。面: `new Uta.MasterData.CardFace { CardId = 1, Face = Uta.MasterData.CardFaceKind.Normal, EffectGroupId = 10, Description = "通常の説明" }`・`{ CardId = 1, Face = Enhanced, EffectGroupId = 11, Description = "強化の説明" }`・`{ CardId = 2, Face = Normal, EffectGroupId = 12, Description = "不調の説明" }`（week の 5.1 と同じ値）
- `ICardCatalog Catalog()`: 次のとおり（`Tests/EditMode/SkillCardRowDtoFactoryTests.cs` の `CreateCatalog()` と同じ。`CardRow` などは `Uta.Shared.Domain.Lesson` の型）:

  ```csharp
  var cards = new[]
  {
      new CardRow(1, Plan.Free, CardType.Active, Rarity.SR, 1, false, false, false),
      new CardRow(2, Plan.Free, CardType.Trouble, Rarity.N, 1, false, false, false),
  };
  var faces = new[]
  {
      new CardFaceRow(1, CardFaceKind.Normal, 10, 0),
      new CardFaceRow(1, CardFaceKind.Enhanced, 11, 0),
      new CardFaceRow(2, CardFaceKind.Normal, 12, 0),
  };
  var costs = new[]
  {
      new CardCostRow(1, CardFaceKind.Normal, 1, CostKind.Consume, 4),
      new CardCostRow(1, CardFaceKind.Enhanced, 1, CostKind.Consume, 3),
  };
  var effects = new[]
  {
      new EffectRow(10, 1, EffectOp.GainParam, StatusKind.Nothing, PersistentTrigger.Nothing, 9, 0, 0, 0, 0, 0, 0),
      new EffectRow(11, 1, EffectOp.GainParam, StatusKind.Nothing, PersistentTrigger.Nothing, 14, 0, 0, 0, 0, 0, 0),
      new EffectRow(12, 1, EffectOp.GainParam, StatusKind.Nothing, PersistentTrigger.Nothing, 0, 0, 0, 0, 0, 0, 0),
  };
  return CardCatalog.Create(cards, faces, costs, effects, new ConditionRow[0]);
  ```
- `LessonCardDtoFactory Cards()`: `new LessonCardDtoFactory(new SkillCardRowDtoFactory(Catalog(), Db()))`
- `ProduceLesson Lesson(LessonKind kind = LessonKind.Normal, ParamKind target = ParamKind.Rhythm, int maxTurns = 6, int turn = 1, int paramGained = 0, int shield = 0, int usesLeft = 1, int[] hand = null, bool[] usableHand = null, int[] drawPile = null, int[] discard = null, int[] exiled = null, int[] statusValues = null, ProduceParamBonus[] paramBonuses = null, int[] lessonEnhanced = null, ProduceExamTurn[] examTurns = null, int[] npcScores = null)`: 渡さなかった配列は `Array.Empty<T>()`（`persistents` は `Array.Empty<ProducePersistent>()`）。`clearTarget = 85`、`perfectTarget = 170`。`ProduceLesson` のコンストラクターの引数の順（`kind, targetParam, maxTurns, clearTarget, perfectTarget, examTurns, turn, shield, usesLeft, paramGained, hand, usableHand, drawPile, discard, exiled, statusValues, paramBonuses, persistents, lessonEnhanced, npcScores`）で渡す
- `ProduceStateResult State(ProducePhase phase = ProducePhase.Lesson, ProduceLesson lesson = null, ProduceExamResult examResult = null, ProduceEndResult result = null, int operationNumber = 1, int hp = 18, int maxHp = 30, int examRetryLeft = 1, int singing = 100, int rhythm = 200, int expression = 300, ProduceDeckCard[] deck = null)`: `new ProduceStateResult(operationNumber, phase, 1, 1, 1, singing, rhythm, expression, hp, maxHp, examRetryLeft, deck ?? 既定, new List<ProduceWeekAction>(), new List<ProduceClassOption>(), new List<int>(), lesson, examResult, result)`（`TestProduce.StateResult` は `examRetryLeft` を変えられないので使わない）。既定の `deck` は `new[] { new ProduceDeckCard(1, 1, false), new ProduceDeckCard(2, 2, false), new ProduceDeckCard(3, 1, true) }`（インスタンス 1 = カード 1、2 = カード 2、3 = カード 1 の強化済み）

カードの表示の値（期待値に使う）: インスタンス 1 → `"テストカード [SR] アクティブ"`・`"消費 4"`・`"通常の説明"`。インスタンス 2 → `"不調カード [N] 不調"`・`"コストなし"`・`"不調の説明"`。インスタンス 3 → `"テストカード+ [SR] アクティブ"`・`"消費 3"`・`"強化の説明"`。

Presenter のテストの組み立て（各テストのファイルに `private static` の作り方として書く）:
- `var log = new CallLog();`、`var session = new ProduceSessionState();` に最初の状態を `session.Set(LessonTestData.State(...))`、`var produce = new FakeProduceUseCase(log, session);`、`new FakeDialogOpener(log)`、`new FakeScreenNavigator(log)`、`new FakeProduceFlow(log)`
- **操作の結果は、本物の `ProduceUseCase` が行う状態の更新を、積む `Func` の中で再現する**（week 5.1 と同じ）: 成功は `produce.StepResults.Enqueue(() => { session.Set(LessonTestData.State(...)); return UniTask.FromResult(ProduceStepResultKind.Succeeded); });`、`Rejected`・`Failed` は状態を変えずにその値、`Recovered`・`SessionEnded` は必要なら `session.Set(...)` してからその値。例外は `() => throw new InvalidOperationException("FakeProduceUseCase: no state result")`。`StepResults` が空なら `FakeProduceUseCase` は `Succeeded` を返す（状態は変えない）
- `FakeProduceUseCase` の記録: `"UseCard:" + id`、`"SkipLessonTurn"`、`"DecideExamRetry:" + retry`（`True`・`False`）、`"MarkExamResultShown"`、`"ClearSession"`。`FakeDialogOpener`: `"Info:" + message`、`"Confirm:" + message`（`ConfirmResults` に積む。空なら `Positive`）。`FakeScreenNavigator`: `"PushModal:" + 型名`、`"PopModal:" + 型名`。`FakeProduceFlow`: `"Flow.HandleStep:" + kind`、`"Flow.ShowCurrent"`、`"Flow.ExitToHome"`
- `ProduceMenu` の偽は `LessonPresenterTests` の中の `private sealed class FakeProduceMenu : ProduceMenu`（`WeekPresenterTests` と同じ: `base(null, null, null)`、`ShowAsync` で記録 `"Menu.Show"`）
- 偽の View: `ILessonView` は `Set` で `"Set:" + dto.Title + "," + dto.TurnText` を記録し、最後の dto を `LastDto` に持つ。`SetLastResult` は `"SetLastResult:" + text`。`IDeckListView.Set` は `"Set:" + 各区分の Header を "|" で`。`IExamResultView.Set` は `"Set:" + Title + "," + Outcome + "," + (RetryLabel ?? "") + "," + NextLabel`。`IProduceResultView.Set` は `"Set:" + Rank + "|" + Lines を "|" で`。どの偽も `RaiseXxx()` でイベントを起こせる
- **記録の並びの比べ方**（week と同じ）: 「並びが …」は、`InitializeAsync` のあとに足された記録だけを比べる（`InitializeAsync` のあとの件数を覚えておき、それより後の行）。「記録は `InitializeAsync` の分だけ」は、その件数から増えていないこと
- **例外のテストの書き方**（week と同じ）: 操作を `await` する前に `LogAssert.Expect(LogType.Exception, new Regex("FakeProduceUseCase: no state result"));`。期待は「最後の記録が `"Info:エラーが発生しました: FakeProduceUseCase: no state result"`」と「`"Flow."` で始まる行が無い」

#### テストケース

| ファイル（タスク） | テスト | 内容 |
|---|---|---|
| `DisplayTextLessonTests.cs`（1） | `LessonKindName_AllValues` | 3.1 の 6 つの値と `(LessonKind)99 → "99"` |
| | `Status_AllValues` | 3.1 の表の 12 個と `Nothing → "-"` |
| | `Status_Unknown_ToString` | `(StatusKind)99 → "99"` |
| | `Rank_AllValues` | 13 個と `Nothing → "-"`（`CPlus → "C+"`、`SSPlus → "SS+"` を含む） |
| | `ExamResultText_AllValues` | 3 つの値と `Nothing → ""` |
| | `ExamKindName_AllValues` | `Mid`・`Final`・`Nothing → "試験"` |
| | `Thousands_Groups` | `1234 → "1,234"`、`0 → "0"`、`-1234 → "-1,234"` |
| | `Signed_Values` | `3 → "+3"`、`0 → "+0"`、`-2 → "-2"` |
| `LessonCardDtoFactoryTests.cs`（1） | `Create_Normal_UsesNormalFace` | 既定の状態でインスタンス 1 → `"テストカード [SR] アクティブ"`・`"消費 4"`・`"通常の説明"` |
| | `Create_DeckEnhanced_UsesEnhancedFace` | インスタンス 3 → `"テストカード+ [SR] アクティブ"`・`"消費 3"`・`"強化の説明"` |
| | `Create_LessonEnhanced_UsesEnhancedFace` | `Lesson(lessonEnhanced: {1})` の状態でインスタンス 1 → `"テストカード+ [SR] アクティブ"` |
| | `Create_NotInDeck_Placeholder` | インスタンス 99 → `"カード？"`・`""`・`""` |
| `LessonDtoFactoryTests.cs`（3） | `Create_Lesson_HeaderProgressStatus` | `Lesson(Special, Rhythm, maxTurns 6, turn 3, paramGained 62, shield 7, statusValues 長さ 13 で [1] = 3・[4] = 50)`、`hp 18 / 30` → `Title == "特別レッスン（律動）"`、`TurnText == "残り 4 / 6"`、`ProgressLines` が `"獲得 62　クリア目標 85　パーフェクト 170"` の 1 行、`StatusLines` が `"体力 18 / 30　元気 7"`・`"好調 3　集中強化 50%"`・`"スキルカード使用 残り 1"` |
| | `Create_Exam_ScoreRankAndTurns` | `Lesson(MidExam, turn 2, maxTurns 4, paramGained 1240, examTurns {歌唱 100, 律動 285, 表現 150, 歌唱 200}, npcScores {1500, 1000, 900})` → `Title == "中間試験"`、`TurnText == "残り 3 / 4"`、`ProgressLines` が `"スコア 1,240　順位 2 位"`・`"このターン: 律動（ボーナス 285%）"`・`"次: 表現→歌唱"` |
| | `Create_ExamLastTurn_NoNextLine` | 同じで `turn 4` → `"このターン: 歌唱（ボーナス 200%）"` はあり、`"次:"` で始まる行が無い |
| | `Create_ExamTurnZero_ScoreOnly` | 同じで `turn 0` → `ProgressLines` がスコアの 1 行だけ、`TurnText == "残り 4 / 4"` |
| | `Create_ParamBonuses_OneLineEach` | `paramBonuses {(30, 2), (50, 1)}` → `StatusLines` に `"パラメータ上昇量増加 30%（残り 2 ターン）"`・`"パラメータ上昇量増加 50%（残り 1 ターン）"` が、体力の行の後・使用回数の行の前にこの順である |
| | `Create_StatusValuesShort_ReadsExisting` | `statusValues {0, 2}`（長さ 2）→ `"好調 2"` の行がある（例外にならない） |
| | `Create_NoStatus_NoStatusLine` | `statusValues` 空 → `StatusLines` が体力の行と使用回数の行の 2 行 |
| | `Create_PilesLabel` | `drawPile {4, 5, 6}`、`discard {7}`、`exiled` 空 → `PilesLabel == "山札 3　捨札 1　除外 0"` |
| | `Create_Hand_EnabledFollowsUsableHand` | `hand {1, 2}`、`usableHand {true, false}` → `Hand` が (1, true, Title `"テストカード [SR] アクティブ"`)・(2, false, Title `"不調カード [N] 不調"`) |
| | `Create_UsableHandEmpty_AllEnabled` | `usableHand` 空 → 全部 `Enabled` |
| | `Create_UsableHandShorter_OutOfRangeEnabled` | `hand {1, 2, 3}`、`usableHand {false}` → `false, true, true` |
| | `Create_NoLesson_Throws` | `State(WeekSelect)`（`Lesson` が null）→ `ArgumentException` |
| | `DiffText_Lesson_JoinsNonZero` | before（`paramGained 10`・`hp 18`・`shield 0`）→ after（`33`・`14`・`2`）→ `"獲得 +23　体力 -4　元気 +2"` |
| | `DiffText_NoChange_ReturnsNoChange` | 同じ値どうし → `"変化なし"` |
| | `DiffText_Exam_UsesScore` | 両方 `MidExam`、`paramGained` 100 → 160、ほかは同じ → `"スコア +60"` |
| | `LessonEndText_WithStartHp_UsesWholeLessonHp` | before（`hp 14`・`rhythm 200`、Lesson あり）、after（`State(WeekSelect, hp 20, rhythm 262)`）、`startHp 18` → `"レッスン終了\n律動 +62\n体力 +2"` |
| | `LessonEndText_NoStartHp_OmitsHp` | 同じで `startHp null` → `"レッスン終了\n律動 +62"` |
| | `LessonEndText_NoChange_OnlyTitle` | before・after とも `hp 18`・`rhythm 200`、`startHp 18` → `"レッスン終了"` |
| | `UseConfirmText_JoinsCardTexts` | インスタンス 1 の行 → `"テストカード [SR] アクティブ\n消費 4\n通常の説明\n\n使用しますか？"` |
| `DeckListDtoFactoryTests.cs`（3） | `Create_FourSectionsInOrder` | `hand {2, 1}`、`drawPile {3, 1}`（わざと逆順）、`discard` 空、`exiled {2}` → 見出しが `"手札 2 枚"`・`"山札 2 枚"`・`"捨札 0 枚"`・`"除外 1 枚"`。手札の行は `2, 1` の順（1 行目 `"不調カード [N] 不調　コストなし\n不調の説明"`）、山札は `1, 3` の順（1 行目 `"テストカード [SR] アクティブ　消費 4\n通常の説明"`、2 行目 `"テストカード+ [SR] アクティブ　消費 3\n強化の説明"`）、捨札の行は `"（なし）"` の 1 行 |
| | `Create_NoLesson_ShowsMessage` | `State(WeekSelect)` → 区分が 1 つで、見出しが `"レッスン中ではありません"`、行が 0 |
| `ExamResultDtoFactoryTests.cs`（3） | `Create_FirstAttempt_TitleIsOne` | `ProduceExamResult(Mid, 0, 1388, 2, {1440, 1170, 900}, true)`・局面 `ExamResult` → `Title == "中間試験 結果（1 回目）"`、`Outcome == "合格！"` |
| | `Create_RankingMarksPlayer` | 同じ → `Ranking` が `"1位　ライバル 1　1,440"`/false・`"2位　あなた　1,388 ◀"`/true・`"3位　ライバル 2　1,170"`/false・`"4位　ライバル 3　900"`/false |
| | `Create_Ties_PlayerFirst` | `Score 100`、`NpcScores {150, 100, 50}` → `"1位　ライバル 1　150"`・`"2位　あなた　100 ◀"`・`"3位　ライバル 2　100"`・`"4位　ライバル 3　50"` |
| | `Create_RetryAvailablePassed` | 局面 `ExamResult`、合格、`examRetryLeft 2` → `RetryLabel == "再挑戦（残り 2）"`、`NextLabel == "次へ"`、`RetryAvailable`、`Passed` |
| | `Create_RetryAvailableFailed` | 不合格 → `NextLabel == "プロデュース終了"`、`Outcome == "不合格"`、`Passed == false` |
| | `Create_NoRetry_NextOnly` | 局面 `WeekSelect` → `RetryLabel == null`、`NextLabel == "次へ"`、`RetryAvailable == false` |
| | `Create_NoResult_Placeholder` | `ExamResult` が null → `Title == "試験結果"`、`Ranking` が 0 件、`Outcome == "結果がありません。"`、`RetryLabel == null`、`NextLabel == "次へ"` |
| `ProduceResultDtoFactoryTests.cs`（3） | `Create_Completed_RankAndLines` | `new ProduceEndResult(ProduceEndKind.Completed, ExamResultKind.FinalPassed, 12345, ProduceRank.APlus, 3456, 1, 300, 1500, 40, 120, 2640)`、`State(Finished, result: それ, singing: 1000, rhythm: 862, expression: 745)`、`TestPlayerLevels.Catalog()` → `Rank == "ランク A+"`、`Lines` が `"プロデュース完了"`・`"評価値 12,345"`・`"最終試験 1位　スコア 3,456"`・`"最終試験に合格"`・`"歌唱 1,000 / 律動 862 / 表現 745"`・`"報酬"`・`"ガチャ通貨 +300"`・`"ゴールド +1,500"`・`"サポート強化pt +40"`・`"経験値 +120　（プレイヤーLv 12）"`（2640 → Lv 12） |
| | `Create_MidFailed_NoFinalLine` | `new ProduceEndResult(Completed, MidFailed, 2100, C, 0, 0, 100, 500, 10, 60, 120)`、`State(Finished, result: それ)` → `Rank == "ランク C"`、`Lines` が `"プロデュース完了"`・`"評価値 2,100"`・`"中間試験で不合格"`・`"歌唱 100 / 律動 200 / 表現 300"`・`"報酬"`・`"ガチャ通貨 +100"`・`"ゴールド +500"`・`"サポート強化pt +10"`・`"経験値 +60　（プレイヤーLv 3）"`（120 → Lv 3。「最終試験」の行が無い） |
| | `Create_NoResult_Placeholder` | `Result` が null → `Rank == "-"`、`Lines` が `"結果はありません。"` の 1 行 |
| `DeckListPresenterTests.cs`（4a） | `Initialize_SetsSections` | `hand {1}` → `"Set:手札 1 枚|山札 0 枚|捨札 0 枚|除外 0 枚"` |
| | `Close_PopsModalOnce` | `CloseAsync` を 2 回 → `"PopModal:DeckListPresenter"` が 1 回 |
| | `Dispose_Unsubscribes` | `Dispose()` のあと `RaiseCloseClicked()` で記録が増えない |
| `LessonPresenterTests.cs`（4a） | `Initialize_SetsDtoAndClearsLastResult` | `State(Lesson, Lesson(Special, Rhythm, maxTurns 6, turn 3, hand {1}))` → 記録が `"Set:特別レッスン（律動）,残り 4 / 6"`, `"SetLastResult:"` |
| | `UseCard_Confirmed_UsesCardAndShowsDiff` | 最初 `State(Lesson, Lesson(turn 1, hand {1}), hp 18)`。積む: `State(Lesson, Lesson(turn 1, paramGained 23, shield 2, hand {1}), hp 14, operationNumber 2)`・`Succeeded` → `UseCardAsync(1)` の並びが `"Confirm:テストカード [SR] アクティブ\n消費 4\n通常の説明\n\n使用しますか？"`, `"UseCard:1"`, `"Set:レッスン（律動）,残り 6 / 6"`, `"SetLastResult:獲得 +23　体力 -4　元気 +2"`（`"Flow."` の行が無い） |
| | `UseCard_NoChange_ShowsNoChange` | 同じ値の状態を積む → 最後が `"SetLastResult:変化なし"` |
| | `UseCard_Disabled_DoesNothing` | `usableHand {false}` → `UseCardAsync(1)` で記録は `InitializeAsync` の分だけ |
| | `UseCard_NotInHand_DoesNothing` | `UseCardAsync(99)` → 記録は `InitializeAsync` の分だけ |
| | `UseCard_Declined_DoesNothing` | `ConfirmResults` に `Negative` → `"UseCard:"` の行が無い |
| | `Skip_NoConfirm_Skips` | `SkipAsync()` → `"Confirm:"` の行が無く、並びの先頭が `"SkipLessonTurn"` |
| | `UseCard_Rejected_ShowsInfoAndRefreshes` | `Rejected` を積む → 並びが `"Confirm:…"`, `"UseCard:1"`, `"Info:そのカードは使えません。"`, `"Set:レッスン（律動）,残り 6 / 6"`（`"SetLastResult:"`・`"Flow."` の行が無い） |
| | `Skip_Rejected_ShowsOperationInfo` | `Rejected` を積む → 並びが `"SkipLessonTurn"`, `"Info:その操作はできません。"`, `"Set:…"` |
| | `Step_Failed_DoesNothing` | `Failed` を積む → 並びが `"SkipLessonTurn"` だけ |
| | `Step_Recovered_RefreshesWithoutDiff` | `State(Lesson, Lesson(turn 2, hand {1}), operationNumber 2)` を Set して `Recovered` → 並びが `"SkipLessonTurn"`, `"Set:レッスン（律動）,残り 5 / 6"`, `"SetLastResult:"` |
| | `Step_LessonEnded_ShowsChangeThenHandlesStep` | **体力はレッスン開始時との差**。最初 `State(Lesson, Lesson(turn 1, hand {1}), hp 18, rhythm 200)`。積む 1: `State(Lesson, Lesson(turn 2, hand {1}), hp 14, rhythm 200, operationNumber 2)`・`Succeeded`。積む 2: `State(WeekSelect, hp 20, rhythm 262, operationNumber 3)`・`Succeeded`。`SkipAsync()` を 2 回 → 記録の最後の 3 行が `"SkipLessonTurn"`, `"Info:レッスン終了\n律動 +62\n体力 +2"`（20 − 18。最後の操作の前の 14 との差 +6 ではない）, `"Flow.HandleStep:Succeeded"` |
| | `Step_LessonEnded_ResumedMidLesson_OmitsHp` | 最初 `State(Lesson, Lesson(turn 3, hand {1}), hp 14, rhythm 200)`（再開で途中から）。積む: `State(WeekSelect, hp 20, rhythm 262, operationNumber 2)`・`Succeeded` → 並びが `"SkipLessonTurn"`, `"Info:レッスン終了\n律動 +62"`, `"Flow.HandleStep:Succeeded"` |
| | `Step_LessonToExam_RefreshesInPlace` | 最初 `State(Lesson, Lesson(Finishing, turn 1, hand {1}), hp 18)`。積む: `State(Exam, Lesson(FinalExam, maxTurns 3, turn 1, hand {1}, examTurns {歌唱 100, 律動 100, 表現 100}, npcScores {900}), hp 18, operationNumber 2)`・`Succeeded` → 並びが `"SkipLessonTurn"`, `"Info:レッスン終了"`, `"Set:最終試験,残り 3 / 3"`, `"SetLastResult:"`（`"Flow."` の行が無い） |
| | `Step_ExamEnded_HandlesStepWithoutInfo` | 最初 `State(Exam, Lesson(MidExam, turn 1, hand {1}))`。積む: `State(Exam, Lesson(MidExam, turn 1, hand {1}), examResult: new ProduceExamResult(ExamKind.Mid, 0, 100, 6, new[] { 900, 800, 700, 600, 500 }, false), operationNumber 2)`・`Succeeded` → 並びが `"SkipLessonTurn"`, `"Flow.HandleStep:Succeeded"`（`"Info:"` の行が無い） |
| | `Step_SessionEnded_HandlesStep` | `SessionEnded` を積む → 並びが `"SkipLessonTurn"`, `"Flow.HandleStep:SessionEnded"` |
| | `Step_Exception_ShowsErrorAndAllowsRetry` | 例外を積む → 例外のテストの期待。続けて `SkipAsync()` をもう一度呼ぶ（積んだものは空 → `Succeeded`・状態は同じ）と `"SkipLessonTurn"` が 2 回目として記録される（実行中フラグが戻っている） |
| | `OpenMenu_ShowsMenu` | `OpenMenuAsync()` → `"Menu.Show"` |
| | `OpenPiles_PushesDeckList` | `OpenPilesAsync()` → `"PushModal:DeckListPresenter"` |
| | `Dispose_Unsubscribes` | `Dispose()` のあと `RaiseSkipClicked()` で記録が増えない |
| `ExamResultPresenterTests.cs`（4b） | `Initialize_SetsDto` | 最初 `State(ExamResult, examResult: new ProduceExamResult(ExamKind.Mid, 0, 1388, 2, new[] { 1440, 1170, 900 }, true), examRetryLeft 2)`（このファイルの既定。テストごとに局面・合否を変える）→ `"Set:中間試験 結果（1 回目）,合格！,再挑戦（残り 2）,次へ"` |
| | `Retry_Confirmed_DecidesTrueThenHandlesStep` | 並びが `"Confirm:試験を最初からやり直します。体力・デッキは試験の開始前に戻ります。よろしいですか？"`, `"DecideExamRetry:True"`, `"Flow.HandleStep:Succeeded"` |
| | `Retry_Declined_DoesNothing` | `Negative` → `"DecideExamRetry:"` の行が無い |
| | `Retry_NotAvailable_DoesNothing` | 局面 `WeekSelect` → `RetryAsync()` で記録は `InitializeAsync` の分だけ |
| | `Next_RetryAvailablePassed_DecidesFalseWithoutConfirm` | 並びが `"DecideExamRetry:False"`, `"Flow.HandleStep:Succeeded"`（`"Confirm:"` の行が無い） |
| | `Next_RetryAvailableFailed_ConfirmsThenDecidesFalse` | 不合格 → 並びが `"Confirm:プロデュースを終了します。評価と報酬を受け取ります。よろしいですか？"`, `"DecideExamRetry:False"`, `"Flow.HandleStep:Succeeded"` |
| | `Next_RetryAvailableFailedDeclined_DoesNothing` | 不合格・`Negative` → `"DecideExamRetry:"` の行が無い |
| | `Next_NoRetry_MarksShownAndShowsCurrent` | 局面 `WeekSelect` → 並びが `"MarkExamResultShown"`, `"Flow.ShowCurrent"`、`session.ExamResultShown == true`（`"DecideExamRetry:"` の行が無い） |
| | `Next_NoResult_MarksShownAndShowsCurrent` | `ExamResult` が null → 初期化の記録が `"Set:試験結果,結果がありません。,,次へ"`。`NextAsync()` の並びが `"MarkExamResultShown"`, `"Flow.ShowCurrent"` |
| | `Retry_Exception_ShowsError` | 例外を積む → 並びが `"Confirm:…"`, `"DecideExamRetry:True"`, `"Info:エラーが発生しました: FakeProduceUseCase: no state result"` |
| | `Dispose_Unsubscribes` | `Dispose()` のあと `RaiseNextClicked()` で記録が増えない |
| `ProduceResultPresenterTests.cs`（4b） | `Initialize_SetsDto` | `ProduceResultDtoFactoryTests` の「完了」の状態、`new ProduceResultDtoFactory(TestPlayerLevels.Catalog())` → 記録が `"Set:ランク A+|プロデュース完了|評価値 12,345|"` で始まる |
| | `Home_ClearsSessionThenExits` | `GoHomeAsync()` → 並びが `"ClearSession"`, `"Flow.ExitToHome"`、`session.Current == null` |
| | `Dispose_Unsubscribes` | `Dispose()` のあと `RaiseHomeClicked()` で記録が増えない |
| `ProduceFlowTests.cs`（4a。追記。既存の `CreateFlow(pages, modals)` と `TestProduce.StateResult`） | `ShowCurrent_Lesson_PushesLessonPage` | 局面 `Lesson`、`CreateFlow(2, 0)` → `"PopPage:1"`, `"PushPage:LessonPresenter"` |
| | `ShowCurrent_Exam_PushesLessonPage` | 局面 `Exam` → 同上 |
| `ProduceFlowTests.cs`（4b。追記） | `ShowCurrent_Finished_PushesProduceResultPage` | 局面 `Finished` → `"PopPage:1"`, `"PushPage:ProduceResultPresenter"` |
| | `ShowCurrent_ExamResultNotShown_PushesExamResultFirst` | 局面 `Finished`、`examResult: new ProduceExamResult(ExamKind.Final, 0, 100, 6, new[] { 900 }, false)` → `"PopPage:1"`, `"PushPage:ExamResultPresenter"` |
| | `ShowCurrent_ExamResultShown_PushesPhaseScreen` | 同じ状態を Set したあと `session.ExamResultShown = true` → `"PopPage:1"`, `"PushPage:ProduceResultPresenter"` |
| | `ShowCurrent_PhaseExamResultShown_PushesExamResult` | 局面 `ExamResult`・結果あり・`ExamResultShown = true` → `"PopPage:1"`, `"PushPage:ExamResultPresenter"` |
| | `ShowCurrent_PhaseExamResultWithoutResult_ShowsInfoAndGoesHome` | 局面 `ExamResult`・結果なし → `"PopPage:1"`, `"Info:試験の結果を取得できませんでした。ホームから再開してください。"`, `"GoToHome"`（`"PushPage:"` の行が無い） |

（`ExamResultPresenterTests`・`ProduceResultPresenterTests` の Dto は本物の `ExamResultDtoFactory`・`ProduceResultDtoFactory` で作る。`LessonPresenterTests`・`DeckListPresenterTests` は `new LessonDtoFactory(LessonTestData.Cards())`・`new DeckListDtoFactory(LessonTestData.Cards())`）

作らないテスト: 実行中フラグの確認（偽が同期で終わるので効果が見えない。formation の `Start_WhileRunning_Ignored` で済んでいる）。View の EditMode のテスト（3.6）。

PlayMode（タスク 5）: `ProduceShortestScenarioTests.ShortestScenario_SkipOnly_ReachesResultThenHome`（3.7）。

### 5.3 受け入れ

1. **進行役が回す**（Editor を開いたまま、ローカルのサーバーを上げて）: `unity recompile --format json` がエラー 0・警告 0。EditMode の全件が失敗 0（629 件が目安）。PlayMode の全件（`Smoke` と `Server`）が失敗 0。この計画は `server/`・`shared/` を触らないので `dotnet build Uta.slnx`・サーバーのテストは回さない。`unity command console get --tail 50 --level error --format json` に、テストがわざと投げる例外のログと Editor のパッケージ（`com.unity.ai.assistant` など）のもの以外のエラーが無い
2. **Editor の Play モードで、手で遊ぶ**（ユーザーに頼む。PlayMode のテストで見ないもの）:
   - ホーム →「プロデュース」→ 編成で「最短シナリオ（仮）」を開始 → 週 1 のレッスン → 手札が名前・レア度・種類・消費・説明文つきの行で出る。使えないカードの行が灰色で押せない。カードをタップ → 確認（説明文つき）→「使用」→ 獲得・体力・手札が変わり、「直前の結果」の行に差が出る（ページは作り直されない）。スキップできる。「山札 …」のボタン → 一覧のモーダル（4 つの区分。見出しの行とカードの行）→ 閉じる
   - レッスンが終わると「レッスン終了」と、上がった値・体力の差のダイアログ → 獲得がクリア目標（週 1 は 25）以上ならスキルカードの獲得のモーダル（week）、未満なら週 2 の行動選択へ
   - 週 2（仕上げ）→ 終わると「レッスン終了」のダイアログのあと最終試験（クリア目標 75 未満なら同じページのまま見出しが「最終試験」になる）→ スコア・順位・このターン・次 が出る → 試験結果（「最終試験 結果（1 回目）」、自分の行が `Accent` の色で `◀` つき、ライバル 1〜5）→ プロデュース結果（ランク・評価値・報酬）→「ホームへ」→ `Home`（ガチャ通貨・プレイヤーLv が増え、「再開」が無い）
   - レッスンの途中でアプリを終了 → 再起動 → ホームの「再開」でレッスンに戻る（同じ手札・ターン。「直前の結果」は空）。試験結果の画面で終了 → 再開で試験結果に戻る
   - 「≡」→ 閉じる → そのままカードを使える。「≡」→ ホームへ戻る → `Home`（「再開」がある）
   - 試験結果で「再挑戦」→ 確認 → 同じ試験の 1 ターン目（体力・デッキは試験の開始前に戻る）→ 次の試験結果の題が「（2 回目）」
   - 日本語と記号（`≡`・`◀`）が豆腐でない（決めたこと 17。`◀` が豆腐なら、差し替えの文字をユーザーに確認してから `ExamResultDtoFactory` の `" ◀"` を直す）
3. **Windows の IL2CPP のプレイヤーで通す**（ユーザーに頼む。完了条件 6。1.3）: ビルドは CLAUDE.md「ビルド・テスト・実行」の Windows の IL2CPP のプレイヤー（Editor を開いている worktree とは別のワークスペースで行う）。`Uta.exe` を `-batchmode` なしで起動し、ローカルのサーバーに対して:
   - **通し A**: 起動 → ガチャ（単発 1 回）→ 所持一覧からサポートカードを 1 枚強化 → ホーム →「プロデュース」→ 編成で「最短シナリオ（仮）」を開始 → 放棄せずに最後まで → プロデュース結果 →「ホームへ」
   - **通し B**: 初級（13 週。週 6 が中間試験（NPC 720・585・450・315・180）、週 13 が最終試験、再挑戦 3 回）を開始し、週 1〜5 は選べる行動で進める。**週 6 の中間試験の 1 回目は、カードを使わずに「スキップ」だけを続ける**（スキップはスコアを足さないので 6 位 → 不合格）。試験結果が「中間試験 結果（1 回目）」「不合格」、ボタンが「再挑戦（残り 3）」と「プロデュース終了」→「再挑戦」→ 2 回目はカードを使って進める（合格なら「次へ」で週 7 へ。不合格ならもう一度再挑戦。残りが 0 で不合格なら「次へ」だけになり、プロデュース結果に「中間試験で不合格」が出る。このときも通し B は満たすが、最終試験まで届かなかったことを記録に書く）→ 週 13 の最終試験 → 試験結果 → プロデュース結果 →「ホームへ」

## 6. 未決事項

なし。

## 7. 実装メモ

| タスク | コミット | ズレ・確認できていないこと |
|---|---|---|
| 計画 | d4a9f40・9393bf2 ほか | 本文を week のブランチのコードに合わせて書き直した（2026-12-05）。レビュー: 実装可能性 2 回目で「はい」、整合性 2 回目の Important 2 件（計画を `done` にする時期、索引の読み替えの節の記述）を直した（3 回目は出していない）。Minor のうち未対応: 3.7 の「バージョンが変わったため」のダイアログの分岐は実際には出ない見込み（残しても害が無い）、タスク 4a・4b の確かめ方は EditMode だけで、画面の流れはタスク 5 の PlayMode でまとめて確かめる、タスク 3・4a の大きさ |
| 1 | 118f77b | なし。Unity 7000.0.0a12 で EditMode 554 件すべて通過（DisplayTextLessonTests 8・LessonCardDtoFactoryTests 4）。コンパイルのエラー 0、警告はタスク 1 のファイルに無い（既存の警告は残る） |
| 2 | 6f8cd6e | なし。EditMode 554 件すべて通過（PrefabContractTests・ProducePrefabTests を含む）。recompile のエラー 0・警告 0 |
| 3 | e204ef4 | なし。EditMode 585 件すべて通過（LessonDtoFactoryTests 19・DeckListDtoFactoryTests 2・ExamResultDtoFactoryTests 7・ProduceResultDtoFactoryTests 3） |
| 4a | 4217393 | なし。EditMode 610 件すべて通過（DeckListPresenterTests 3・LessonPresenterTests 20・ProduceFlowTests +2）。recompile の警告は既存のテストのものだけ（GachaPresenterTests の CS0067 3 件、CardCatalogFactoryTests・ProducePrefabTests の UAL0013 5 件）で、計画の「警告 0」はタスク 1 の前から満たしていない |
| 4b | 1e596c7 | `ProduceResultPresenter` は `disposed` を持たない（1 章の 7 は全 Presenter に持たせるが、`GoHomeAsync` は `await` のあとに何にも触らず、使わないフィールドは警告になるため）。EditMode 629 件すべて通過（ExamResultPresenterTests 11・ProduceResultPresenterTests 3・ProduceFlowTests +5） |
| 5 | ff93e27・61074f0 | `TryClick` に「いずれかのコンテナーが `IsInTransition` なら押さない」を足した（3.7 に追記。テストがプロデュース結果のページの Push の途中で「ホームへ」を押し、破棄済みの `PageContainer` で落ちたため。プロダクトのコードは変えていない。実際の操作は遷移中に入力を受けない）。ローカルのサーバーを上げ、PlayMode 4 件すべて通過。recompile のエラー 0・警告 0 |
| 6 | 61074f0 | なし。lint のエラー 0・警告 0 |
| 7（5.3 の 1） | e4b88d1 | 2026-12-08。ローカルのサーバーを上げて回した。recompile のエラー 0・警告 0、EditMode 629 件すべて通過、PlayMode 4 件すべて通過。console の error はテストがわざと出すもの（`FakeProduceUseCase` の no start/state result 7 件、`boom` 1 件）だけ。**5.3 の 2（Editor の手動）・3（Windows の IL2CPP の通し A・B）は未確認**（ユーザーに依頼中）。コードレビュー・順 7 の完了の記録・`done` はその後 |
| 7（5.3 の 1。回し直し） | 6fa411d | 2026-12-10。main（`SignInResponse.cs` の変更を含む 12 コミット）を取り込んだので回し直した。ローカルのサーバーを上げて、recompile のエラー 0・警告 0、EditMode 629 件すべて通過、PlayMode 4 件すべて通過。console の error は、テストがわざと出すもの（no state result 6 件・no start result 1 件・`boom` 1 件）と `com.unity.ai.assistant` の NRE（33 件）のほかに、USN の `PageContainer.OnDestroy` → `AddressableAssetLoader.Release` の `Attempting to use an invalid operation handle` が 1 件（Play を抜けるときの破棄。テストは通っている。12-08 の記録には無い）。5.3 の 2・3 は未確認のまま |
| コードレビュー（client 1 回目） | (この行のコミット) | 2026-12-10。マージしてよい。Critical 0・Important 0・Minor 4。直した: M1（`ProduceFlow.cs` の先頭の BOM が 2 つ → 1 つ）、M4（screen-design.md の画面 6/6 の DtoFactory が `MemoryDatabase` を直接読むという記述を実際に合わせた）。**残した Minor**: M2（PlayMode のテストの `TryClick` は、Presenter が処理中で捨てたクリックでも鍵を消費するので、同じ `op` のままだと押し直さずにタイムアウトする余地がある。コードを読んだ推測で、再現していない）、M3（Presenter の破棄後の早期 return の経路に EditMode のテストが無い） |
