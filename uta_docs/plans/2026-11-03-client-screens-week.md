---
title: 実装計画: client/ の画面 5/6 週の行動選択・授業・支給・スキルカードの選択肢
status: done
updated: 2026-12-05
spec: ../wiki/systems/produce.md
---

# 実装計画: client/ の画面 5/6 週の行動選択・授業・支給・スキルカードの選択肢

2026-11-18 に、formation（PR #69）までが `main` に入った今のコードに合わせて本文を書き直した（ADR 0020〜0022・naming.md の名前。旧版の「基盤 11d9b06 への読み替え」の節は本文に取り込んで消した）。共通の対応表は [foundation の計画](2026-11-03-client-screens-foundation.md)の R0、formation 固有の名前は [formation の計画](2026-11-03-client-screens-formation.md)の R1〜R6。本文の名前は今のコードに実在するものだけを書く。

## この計画で決めたこと

ユーザーは、この節と次の「ユーザーの確認が要ること」だけを読めば判断できるように書く。

1. **画面は `Produce` シーンに積む**（formation 決めたこと 1〜3 のとおり）。底はいつも背景のページ（`ProduceBackdropPage`）。局面の切り替えは `ProduceFlow.ShowCurrentAsync`（背景より上のページ・モーダルを全部 Pop してから、局面の画面を Push）。この計画は `ProduceFlow.PushForPhaseAsync` に `WeekSelect` → `WeekPage`、`CardOffer` → `CardOfferModal` の 2 つの `case` を足す
2. **授業・支給はページ**（[screen-wireframes.md](../wiki/overview/screen-wireframes.md)「共通の方針」の決定 2026-11-01、[screen-design.md](../wiki/architecture/screen-design.md) 7.6）。`WeekPage` の上に `ClassPage`・`SupplyPage` を積む。押された枠の番号（`SlotIndex`）は Args（`WeekSlotArgs`）で渡す
3. **スキルカード獲得のモーダルは、背景のページの上に出る**（`ShowCurrentAsync` に合わせる）。授業・支給のページは、操作のあとの `flow.HandleStepAsync` → `ShowCurrentAsync` が `WeekPage` ごと閉じる。授業・支給・カードの選択肢の Presenter は自分では閉じない（二重に Pop しない）。再開で局面が `CardOffer` でも、同じく背景の上にモーダルが出る
4. **View は P3 の骨格に `IXxxView` の実装を足す**。`WeekPage`（`IWeekView`）・`ClassPage`（`IClassView`）・`SupplyPage`（`ISupplyView`）・`CardOfferModal`（`ICardOfferView`）と、行の View `SkillCardRowView` に `Set(SkillCardRowViewDto)` を足す。フィールド・子の名前は [P3](2026-11-07-client-prefabs-screens-b.md) の 3.1・4章が正（IF のメンバーは P3 3.2 ではなく、この計画の 3.4 が正）で、この計画は UI を組まない。Prefab の作り直しは要らない
5. **支給のページは「受け取る」だけ** [Uta案]: MVP の支給は育成pt もドリンクも付かず（[produce.md](../wiki/systems/produce.md) 3.3「MVP の支給」）、出す結果が無い。「受け取る」ボタンが確認を兼ねる（確認ダイアログを重ねない）
6. **レッスンは「レッスン」のボタン 1 つ → パラメータの選択ダイアログ**（`ProduceWeekAction` はレッスンを 1 枠で返し、ターン数を持たないため）。選択ダイアログが確認を兼ねる
7. **獲得は「タップ → 確認ダイアログ → 獲得」**。選択の状態を View に持たせない
8. **授業・休むの結果は、操作の前後の状態の差を情報ダイアログで出す**（screen-design 7.6）。ダイアログは `HandleStepAsync` の前に出すので、授業のページ・週のページの上に出る。確認文には予測の量を出さない。差を出すのは `Succeeded` のときだけ（`Recovered` では `Previous` が操作の前の状態とは限らない）
9. **モーダルの背景のタップでは閉じない**（USN の `DefaultModalBackdrop` の既定）。カードの選択肢を抜ける道は「獲得」「受け取らない」とアプリの終了だけ
10. **表示の文言は画面ごとの DtoFactory が作る**（foundation R0「`<画面>DtoFactory`」、ADR 0022）。この計画の DtoFactory は `WeekDtoFactory`・`ClassDtoFactory`・`CardOfferDtoFactory` と、手札（lesson）と共用の行の `SkillCardRowDtoFactory`。ルートのスコープ（`BootstrapEntry.RegisterUseCases`）にシングルトンで登録する（formation の `ProduceBackdropDtoFactory` と同じ置き場）。Presenter はどこにも登録しない
11. **例外の書き方は formation 決めたこと 12 に合わせる**: Presenter の公開 `UniTask` メソッドが `catch (Exception e)` で受け、`Debug.LogException(e)` のあと `ShowInfoAsync("エラーが発生しました: " + e.Message)` を出す
12. **テスト用の部品は formation のものを使う**: `FakeProduceUseCase`・`TestProduce`・`FakeDialogOpener`・`FakeScreenNavigator`・`CallLog`、マスタは `TestMasterData`。`FakeProduceFlow` だけをこの計画が作る（lesson も使う）
13. **型の名前は R0 の規則で決めた**（2026-11-18）: 行の Dto は `WeekActionRowViewDto`・`ClassOptionRowViewDto`・`CardOfferRowViewDto(int index, SkillCardRowViewDto card)`・`SkillCardRowViewDto`、画面の Dto は `WeekViewDto`・`ClassViewDto`・`CardOfferViewDto`。旧版の `CardSummary`・`CardSummaryBuilder` は作らない（R0）。`ProduceChange`・`WeekProgress` は Application に置く（`WeekProgress` はマスタの `ScenarioWeek` の行を受ける）
14. **カードの選択肢は常に未強化として出す**（`enhanced: false`）。根拠: 応答の `CardOffers` はカード ID だけ、選んだカードはサーバーが未強化でデッキに足す（`ProduceEngine` の `OfferPick`）、[produce.md](../wiki/systems/produce.md) 3.5 に強化済みの提示は無い
15. **スキルカード獲得のモーダルを、授業・支給のページの上ではなく、背景のページの上に出す**（決めたこと 3。ユーザーが推奨どおり了承した。2026-11-07）。タスク 6 で screen-wireframes の決定の文を直す
16. **再サインインのあとに古いプロデュースのセッションが残る件（formation のコードレビュー M1 (b)）をこの計画で直す**（2026-11-17。ユーザーの判断）。直し方は、サインインに成功したら `TitlePresenter` が `IProduceUseCase.ClearSession()` を呼ぶ（2026-11-19。ユーザーの判断。3.7）

## ユーザーの確認が要ること

なし（決めたこと 16 の直し方は 2026-11-19 にユーザーが決めた）。

## 1. 目的と前提

[game-spec.md](../wiki/overview/game-spec.md) の順 7 の C# の 5 本目。プロデュースの「週の選択」の局面（`ProducePhase.WeekSelect`）と「カードの選択肢」の局面（`CardOffer`）の画面を作る: 週の行動選択（レッスン・授業・支給・休む）のページ、授業のページ、支給のページ、スキルカードの獲得（モーダル）。局面の遷移は [produce.md](../wiki/systems/produce.md) 10.1、行動は 3.3〜3.5、画面の叩き台は [screen-wireframes.md](../wiki/overview/screen-wireframes.md) 「共通の方針」・2・4・5。方針の正は [screen-design.md](../wiki/architecture/screen-design.md) 7章と 8章。

- **画面を作る共通ルールは [foundation](2026-11-03-client-screens-foundation.md) 3.3 と R0 が正**（遷移・Presenter の形・コンストラクター 2 本・`[AssetAddress]`・View の形・実行中フラグ・購読と `Dispose`・破棄の印・テストの書き方・DtoFactory）。実在の手本は `Presentation/Formation/FormationPresenter.cs`・`FormationDtoFactory.cs` と `Presentation/Produce/ProduceBackdropPresenter.cs`
- **プロデュースの流れは [formation](2026-11-03-client-screens-formation.md) 3.4 と R4 が正**（`ProduceEntry`・`ProduceFlow`・`ProduceMenu`）
- 共通基盤（USN など）のソースは `client/uta/Library/PackageCache/` にある
- 計画の並び: … → formation → **この計画** → lesson
- **前提**（実装に入る前に確かめる。無ければ止まって報告する）: formation が `main` に入っている（`Application/Produce/IProduceUseCase.cs`・`ProduceSessionState.cs`・`ProduceStateResult.cs`、`Presentation/Produce/ProduceFlow.cs`・`ProduceMenu.cs`、`Tests/EditMode/Fakes/FakeProduceUseCase.cs`・`TestProduce.cs`）。P3 の骨格 `Presentation/Produce/WeekPage.cs`・`ClassPage.cs`・`SupplyPage.cs`・`CardOfferModal.cs`・`SkillCardRowView.cs` と Prefab（Addressables のアドレス `WeekPage`・`ClassPage`・`SupplyPage`・`CardOfferModal`）
- Unity 7 の Editor が、この worktree の `client/uta` を開いていること。**Editor を開けない環境では、コンパイル・テスト・Play のどれも確かめられない**。そのときは「確認できていない」と書く
- **作らないもの**: レッスン・試験・結果（lesson）、相談・おでかけ・ドリンク・育成アイテム・デッキの確認（MVP 外）、スキルカードの再抽選・除去（MVP では回数 0）、特別レッスンの印、カードの効果の予測値、カードの選択肢の強化済みの表示（決めたこと 14）、Prefab と見た目（P3。固定の文言「今週の行動」「授業」「支給」「スキルカードの選択肢から 1 枚を受け取れます。」「受け取る」「スキルカードを1枚獲得」「受け取らない」は Prefab のまま）

## 2. 触るファイル

パスは `client/uta/Assets/` からの相対（wiki はリポジトリのルートから）。新しい `.cs` には Unity が作った `.meta` をコミットする。

| タスク | 操作 | パス | 中身 |
|---|---|---|---|
| 1 | 作成 | `Scripts/Application/Produce/ProduceChange.cs`・`WeekProgress.cs` | 操作の前後の差、次の試験までの週数（3.1） |
| 1 | 変更 | `Scripts/Presentation/Common/DisplayText.cs` | カードの種類・コスト・差の文字（3.2） |
| 1 | 作成 | `Scripts/Presentation/Produce/SkillCardRowViewDto.cs`・`SkillCardRowDtoFactory.cs` | スキルカードの行の表示の値（3.3） |
| 1 | 作成 | `Tests/EditMode/ProduceChangeTests.cs`・`WeekProgressTests.cs`・`DisplayTextCardTests.cs`・`SkillCardRowDtoFactoryTests.cs` | テスト（5.2） |
| 2 | 作成 | `Scripts/Presentation/Produce/WeekSlotArgs.cs`・`IWeekView.cs`・`WeekActionRowViewDto.cs`・`WeekViewDto.cs`・`IClassView.cs`・`ClassOptionRowViewDto.cs`・`ClassViewDto.cs`・`ISupplyView.cs`・`ICardOfferView.cs`・`CardOfferRowViewDto.cs`・`CardOfferViewDto.cs` | View の IF・Dto・Args（3.4） |
| 2 | 変更 | `Scripts/Presentation/Produce/WeekPage.cs`・`ClassPage.cs`・`SupplyPage.cs`・`CardOfferModal.cs`・`SkillCardRowView.cs` | P3 の骨格に実装を足す（3.6） |
| 3 | 作成 | `Scripts/Presentation/Produce/WeekDtoFactory.cs`・`ClassDtoFactory.cs`・`CardOfferDtoFactory.cs` | 画面ごとの DtoFactory（3.3） |
| 3 | 変更 | `Scripts/Bootstrap/BootstrapEntry.cs` | DtoFactory 4 つの登録（3.3） |
| 3 | 作成 | `Tests/EditMode/WeekDtoFactoryTests.cs`・`ClassDtoFactoryTests.cs`・`CardOfferDtoFactoryTests.cs`、`Tests/EditMode/Fakes/FakeProduceFlow.cs` | テストと偽（5.1・5.2） |
| 4a | 作成 | `Scripts/Presentation/Produce/ClassPresenter.cs`・`SupplyPresenter.cs`、`Tests/EditMode/ClassPresenterTests.cs`・`SupplyPresenterTests.cs` | 3.4・3.5 |
| 4b | 作成・変更 | `Scripts/Presentation/Produce/WeekPresenter.cs`（作成）・`ProduceFlow.cs`（変更）、`Tests/EditMode/WeekPresenterTests.cs`（作成）・`ProduceFlowTests.cs`・`ProduceEntryTests.cs`（変更） | 3.4・3.5・3.8 |
| 4c | 作成・変更 | `Scripts/Presentation/Produce/CardOfferPresenter.cs`（作成）・`ProduceFlow.cs`（変更）、`Tests/EditMode/CardOfferPresenterTests.cs`（作成）・`ProduceFlowTests.cs`（変更） | 3.4・3.5・3.8 |
| 5 | 変更 | `Scripts/Presentation/Title/TitlePresenter.cs`・`Tests/EditMode/TitlePresenterTests.cs` | 再サインインでセッションを消す（M1 (b)） |
| 6 | 変更 | `uta_docs/wiki/architecture/screen-design.md`・`uta_docs/wiki/overview/screen-wireframes.md`・`uta_docs/wiki/architecture/naming.md`・`uta_docs/plans/2026-11-07-client-screens-index.md` | 結果の記録・後続への申し送り |

触らないもの: Prefab・Addressables・シーン・Editor の生成スクリプト（P3）、`ProduceLifetimeScope.cs`・`ProduceEntry.cs`・`ProduceMenu.cs`、`IProduceUseCase` とその具象（必要な操作はそろっている）。

## 3. 型とシグネチャ

C# は `client/` の `.editorconfig` の範囲（C# 9。コレクション式 `[...]` は使わず `new[] { ... }`、ファイルスコープ namespace は使わない）。名前空間: `Scripts/Application/Produce` が `Uta.Client.Application.Produce`、`Scripts/Presentation/Produce` が `Uta.Client.Presentation.Produce`、テストが `Uta.Client.Tests`。`ParamKind` は `Uta.Shared.Domain.Lesson` にあるので、`ParamKind` を書くファイルは `using Uta.Shared.Domain.Lesson;` を足す（`Uta.Shared.Domain.Produce` だけでは足りない）。**フィールド名は既存のコードと同じく型名の camelCase**（`produceSessionState`・`dialogOpener` など。`ProduceFlow.cs` を手本にする）。LINQ を書くなら `using System.Linq;` と `using ZLinq;`（CLAUDE.md）。この計画のコードは `foreach` で書けるので、LINQ は使わなくてよい。

マスタの enum（`Uta.MasterData.WeekKind`・`CardFaceKind`・`Rarity` など）と Shared.Domain の enum は同じ名前がある。**マスタと Shared.Domain の両方の型を使うファイル（テストを含む）は、Shared.Domain の名前空間を `using` し、`using Uta.MasterData;` を書かず、マスタの型（`MemoryDatabase`・`ScenarioWeek`・`Card`・enum など）は `Uta.MasterData.` を付けて書く。別名は使わない**（[ADR 0020](../wiki/decisions/0020-masterdata-referenced-outside-shared-domain.md)「enum が 2 系統ある」、foundation R0。formation の `FormationNormalizer.cs` などの別名の書き方はこれと違うが、この計画では直さない）。変換は `(Shared の型)(int)値`。

### 3.1 Application（`Uta.Client.Application.Produce`）

```csharp
public readonly struct ProduceChange
{
    public ProduceChange(int singing, int rhythm, int expression, int hp);
    public int Singing { get; } public int Rhythm { get; } public int Expression { get; } public int Hp { get; }
    public bool IsEmpty { get; }                       // 4 つとも 0
    /// <summary>cur - prev（Singing・Rhythm・Expression・Hp）。prev が null なら全部 0。cur が null なら ArgumentNullException。</summary>
    public static ProduceChange Create(ProduceStateResult prev, ProduceStateResult cur);
}

public static class WeekProgress
{
    /// <summary>
    /// scenarioWeeks（1 つのシナリオの ScenarioWeek の行。並びは問わない）のうち、Week >= week で Kind が MidExam か FinalExam のものの中で Week が最小の行を探し、
    /// ((WeekKind)(int)その行の Kind, その行の Week - week) を返す。無ければ (WeekKind.Nothing, 0)。scenarioWeeks が null なら ArgumentNullException。
    /// </summary>
    public static (WeekKind kind, int weeksLeft) NextExam(IReadOnlyList<Uta.MasterData.ScenarioWeek> scenarioWeeks, int week);
}
```

- `WeekProgress.cs` の `using`: `System`・`System.Collections.Generic`・`Uta.Shared.Domain.Produce`（戻り値の `WeekKind`）。行の `Kind` の比較はマスタの `Uta.MasterData.WeekKind.MidExam`・`FinalExam` で書く
- 状態を持たない static class（CLAUDE.md の static の規則で使ってよい形）

### 3.2 `DisplayText` の追加（`Presentation/Common/DisplayText.cs`）

既存の `using Uta.Shared.Domain.Lesson;`（`CardType`・`CostKind`・`CostDef`・`Rarity`）・`Uta.Shared.Domain.Produce` に、`System`（`ArgumentNullException`）・`System.Collections.Generic` と `Uta.Client.Application.Produce`（`ProduceChange`）を足す。

```csharp
public static string CardTypeName(CardType type);  // Active → "アクティブ"、Mental → "メンタル"、Trouble → "不調"、それ以外 → "-"
public static string CostKindName(CostKind kind);  // Consume → "消費"、HpDirect → "体力消費"、GoodConditionTurns → "好調"、ExcellentTurns → "絶好調"、Focus → "集中"、Impression → "好印象"、Motivation → "やる気"、それ以外 → "-"
/// <summary>name + (enhanced ? "+" : "") + " [" + RarityName(rarity) + "] " + CardTypeName(type)。例 "テストカード+ [SR] アクティブ"</summary>
public static string CardTitle(string name, bool enhanced, Rarity rarity, CardType type);
/// <summary>costs を順に CostKindName(kind) + " " + value にして "、" でつなぐ。0 件なら "コストなし"。例 "消費 4、体力消費 2"。costs が null なら ArgumentNullException</summary>
public static string Costs(IReadOnlyList<CostDef> costs);
/// <summary>0 でないものだけを 歌唱・律動・表現・体力 の順に、"<名前> +<値>"（正）／"<名前> -<絶対値>"（負）にして "\n" でつなぐ。全部 0 なら ""。例 "歌唱 +40\n体力 -8"</summary>
public static string Change(ProduceChange change);
```

- メソッド名を型と同じ名前にしない（`CardType` など）
- 歌唱・律動・表現 は `ParamName(ParamKind.Singing)` などを使う。体力は `"体力"`
- 用語は [glossary.md](../wiki/glossary.md) のコストの種類に合わせる
- 値の入る文言（確認文・差の文）は DtoFactory が作り、Presenter は呼ぶだけ（foundation R0「DisplayText は DtoFactory から呼ぶ」。`GachaDtoFactory.CreateDrawConfirmText` と同じ）。値の入らない固定の文言（「休みます。よろしいですか？」「どのレッスンにしますか？」「スキルカードを受け取りません。よろしいですか？」）は Presenter に書く

### 3.3 DtoFactory と Dto（`Uta.Client.Presentation.Produce`）

Dto はどれも不変の class（コンストラクターで受けて get だけのプロパティ。一覧は `IReadOnlyList<T>`。null の一覧は `ArgumentNullException`）。1 ファイル 1 型。

```csharp
public sealed class SkillCardRowViewDto { public SkillCardRowViewDto(string title, string costs, string description); /* Title・Costs・Description */ }

public sealed class SkillCardRowDtoFactory   // lesson の手札も使う
{
    public SkillCardRowDtoFactory(ICardCatalog cardCatalog, Uta.MasterData.MemoryDatabase memoryDatabase);
    /// <summary>
    /// definition = cardCatalog.Get(cardId)（無い ID は KeyNotFoundException のまま）。card = memoryDatabase.CardTable.FindByCardId(cardId)。
    /// 説明文の行 face: enhanced で memoryDatabase.CardFaceTable.TryFindByCardIdAndFace((cardId, Uta.MasterData.CardFaceKind.Enhanced), out var f) が true なら f、
    /// そうでなければ memoryDatabase.CardFaceTable.FindByCardIdAndFace((cardId, Uta.MasterData.CardFaceKind.Normal))。
    /// Title = DisplayText.CardTitle(card.Name, enhanced, definition.Rarity, definition.Type)、Costs = DisplayText.Costs(definition.GetFace(enhanced).Costs)、Description = face.Description。
    /// </summary>
    public SkillCardRowViewDto Create(int cardId, bool enhanced);
}
```

- `FindBy…`・`TryFindBy…` は MasterMemory が生成するメソッド（サーバーの `GachaCeilingItemTable.TryFindByGachaIdAndOrder((a, b), out var x)` と同じ形）。名前がコンパイルで違うと分かったら、生成された `CardFaceTable` の同じキーのメソッドに合わせ、報告に書く（引くキーと動きは変えない）
- 強化済みの表示で `+` が付くのに説明文が通常版になる（強化版の行が無いカード）のは、`GetFace(true)` が通常版を返すのと同じ扱い

```csharp
public sealed class WeekActionRowViewDto { public WeekActionRowViewDto(int slotIndex, string label, bool enabled); /* SlotIndex・Label・Enabled */ }
public sealed class WeekViewDto
{
    public WeekViewDto(string weekText, string nextExamText, IReadOnlyList<string> statusLines, IReadOnlyList<WeekActionRowViewDto> actions);
    // WeekText・NextExamText・StatusLines・Actions
}

public sealed class WeekDtoFactory
{
    public WeekDtoFactory(Uta.MasterData.MemoryDatabase memoryDatabase);
    /// <summary>state が null なら ArgumentNullException。中身は下の箇条書き。</summary>
    public WeekViewDto Create(ProduceStateResult state);
    /// <summary>DisplayText.Change(ProduceChange.Create(prev, cur))。差が無ければ ""。cur が null なら ArgumentNullException</summary>
    public string ChangeText(ProduceStateResult prev, ProduceStateResult cur);
}
```

`WeekDtoFactory.Create(state)`:
- `scenario = memoryDatabase.ScenarioTable.FindByScenarioId(state.ScenarioId)`。`weeks` = `memoryDatabase.ScenarioWeekTable.All` のうち `ScenarioId == state.ScenarioId` の行（`foreach` で `List<Uta.MasterData.ScenarioWeek>` に集める）。`thisWeek` = `weeks` のうち `Week == state.Week` の行（無ければ null）
- `WeekText` = `$"週 {state.Week} / {scenario.WeekCount}"`
- `NextExamText`: `(kind, weeksLeft) = WeekProgress.NextExam(weeks, state.Week)`。`kind == Nothing` なら `""`、`weeksLeft == 0` なら `"今週は試験"`、それ以外は `(kind == MidExam ? "中間試験" : "最終試験") + $"まで {weeksLeft} 週"`
- `StatusLines` = `{ $"歌唱 {state.Singing} / {scenario.ParamCap}", $"律動 {state.Rhythm} / {scenario.ParamCap}", $"表現 {state.Expression} / {scenario.ParamCap}", $"体力 {state.Hp} / {state.MaxHp}", $"再挑戦 残り {state.ExamRetryLeft}" }`（「歌唱」などは `DisplayText.ParamName` で出す）
- `Actions`: `state.WeekActions` の順に `new WeekActionRowViewDto(a.SlotIndex, label, a.Selectable)`。`label`: `WeekChoiceKind.Lesson` → `thisWeek != null && thisWeek.Kind == Uta.MasterData.WeekKind.Finishing` なら `"仕上げレッスン"`、そうでなければ `"レッスン"`。`Class` → `"授業"`、`Supply` → `"支給"`、`Rest` → `"休む"`、それ以外 → `"-"`（`WeekChoiceKind` の値は `shared/Uta.Shared.Domain/Produce/` の定義のとおり。名前が違えば止まって報告する）

```csharp
public sealed class ClassOptionRowViewDto { public ClassOptionRowViewDto(int index, string label, bool enabled); /* Index・Label・Enabled */ }
public sealed class ClassViewDto { public ClassViewDto(string header, IReadOnlyList<ClassOptionRowViewDto> options); /* Header・Options */ }

public sealed class ClassDtoFactory   // 依存なし
{
    /// <summary>Header = $"授業　体力 {state.Hp} / {state.MaxHp}"（間は全角の空白 1 つ）。Options = state.ClassOptions の順に new ClassOptionRowViewDto(o.Index, OptionLabel(o), o.Selectable)。state が null なら ArgumentNullException</summary>
    public ClassViewDto Create(ProduceStateResult state);
    /// <summary>(o.HpCost == 0 ? "コストなし" : $"体力 {o.HpCost}") + ": " + DisplayText.ParamName(o.Param) + $" +{o.ParamGain}" + (o.GivesCard ? " / スキルカード 1 枚" : "")。o が null なら ArgumentNullException</summary>
    public string OptionLabel(ProduceClassOption o);
    /// <summary>OptionLabel(o) + " を選びます。よろしいですか？"</summary>
    public string ConfirmText(ProduceClassOption o);
    /// <summary>WeekDtoFactory.ChangeText と同じ</summary>
    public string ChangeText(ProduceStateResult prev, ProduceStateResult cur);
}

public sealed class CardOfferRowViewDto { public CardOfferRowViewDto(int index, SkillCardRowViewDto card); /* Index・Card */ }
public sealed class CardOfferViewDto { public CardOfferViewDto(IReadOnlyList<CardOfferRowViewDto> cards, string deckCount); /* Cards・DeckCount */ }

public sealed class CardOfferDtoFactory
{
    public CardOfferDtoFactory(SkillCardRowDtoFactory skillCardRowDtoFactory);
    /// <summary>Cards = state.CardOffers の添字 i ごとに new CardOfferRowViewDto(i, skillCardRowDtoFactory.Create(state.CardOffers[i], false))（決めたこと 14）。DeckCount = $"デッキ {state.Deck.Count} 枚"。state が null なら ArgumentNullException</summary>
    public CardOfferViewDto Create(ProduceStateResult state);
    /// <summary>row.Card.Title + " を獲得します。よろしいですか？"。row が null なら ArgumentNullException</summary>
    public string PickConfirmText(CardOfferRowViewDto row);
}
```

DI（`Bootstrap/BootstrapEntry.cs` の `RegisterUseCases` の最後、`builder.Register<ProduceBackdropDtoFactory>(Lifetime.Singleton);` の次）:

```csharp
builder.Register<SkillCardRowDtoFactory>(Lifetime.Singleton);
builder.Register<WeekDtoFactory>(Lifetime.Singleton);
builder.Register<ClassDtoFactory>(Lifetime.Singleton);
builder.Register<CardOfferDtoFactory>(Lifetime.Singleton);
```

（`MemoryDatabase`・`ICardCatalog` は同じスコープに `RegisterInstance` 済み。`using Uta.Client.Presentation.Produce;` は formation が足している）

### 3.4 View の IF・Args・Presenter（`Uta.Client.Presentation.Produce`）

```csharp
public sealed class WeekSlotArgs { public WeekSlotArgs(int slotIndex); public int SlotIndex { get; } }   // ProduceWeekAction.SlotIndex

public interface IWeekView
{
    void Set(WeekViewDto dto);
    event Action<int> ActionClicked;                   // slotIndex
    event Action MenuClicked;
}
public interface IClassView
{
    void Set(ClassViewDto dto);
    event Action<int> OptionClicked;                   // ProduceClassOption.Index
    event Action BackClicked;
}
public interface ISupplyView
{
    event Action ReceiveClicked;
    event Action BackClicked;
}
public interface ICardOfferView
{
    void Set(CardOfferViewDto dto);
    event Action<int> CardClicked;                     // CardOffers の添字
    event Action DeclineClicked;
}

[AssetAddress(nameof(WeekPage))]
public sealed class WeekPresenter : IPresenter
{
    [Inject] public WeekPresenter(WeekPage weekPage, ProduceSessionState produceSessionState, WeekDtoFactory weekDtoFactory, IProduceUseCase produceUseCase,
        ProduceFlow produceFlow, ProduceMenu produceMenu, DialogOpener dialogOpener, IScreenNavigator screenNavigator);   // : this((IWeekView)weekPage, ...)
    public WeekPresenter(IWeekView weekView, ProduceSessionState produceSessionState, WeekDtoFactory weekDtoFactory, IProduceUseCase produceUseCase,
        ProduceFlow produceFlow, ProduceMenu produceMenu, DialogOpener dialogOpener, IScreenNavigator screenNavigator);
    public UniTask InitializeAsync();                  // 2 つを購読し Refresh()。UniTask.CompletedTask
    public void DidPopEnter();                         // Refresh()（授業・支給のページから「＜」で戻ったとき）
    public void Dispose();                             // disposed = true、購読を解く
    public UniTask ChooseActionAsync(int slotIndex);
    public UniTask OpenMenuAsync();
}

[AssetAddress(nameof(ClassPage))]
public sealed class ClassPresenter : IPresenter, IScreenWithArgs<WeekSlotArgs>
{
    [Inject] public ClassPresenter(ClassPage classPage, WeekSlotArgs weekSlotArgs, ProduceSessionState produceSessionState, ClassDtoFactory classDtoFactory,
        IProduceUseCase produceUseCase, ProduceFlow produceFlow, DialogOpener dialogOpener, IScreenNavigator screenNavigator);
    public ClassPresenter(IClassView classView, WeekSlotArgs weekSlotArgs, ProduceSessionState produceSessionState, ClassDtoFactory classDtoFactory,
        IProduceUseCase produceUseCase, ProduceFlow produceFlow, DialogOpener dialogOpener, IScreenNavigator screenNavigator);
    public UniTask InitializeAsync();                  // 2 つを購読し、classView.Set(classDtoFactory.Create(produceSessionState.Current))
    public void Dispose();
    public UniTask ChooseOptionAsync(int index);
    public UniTask BackAsync();
}

[AssetAddress(nameof(SupplyPage))]
public sealed class SupplyPresenter : IPresenter, IScreenWithArgs<WeekSlotArgs>
{
    [Inject] public SupplyPresenter(SupplyPage supplyPage, WeekSlotArgs weekSlotArgs, IProduceUseCase produceUseCase, ProduceFlow produceFlow, DialogOpener dialogOpener, IScreenNavigator screenNavigator);
    public SupplyPresenter(ISupplyView supplyView, WeekSlotArgs weekSlotArgs, IProduceUseCase produceUseCase, ProduceFlow produceFlow, DialogOpener dialogOpener, IScreenNavigator screenNavigator);
    public UniTask InitializeAsync();                  // 2 つを購読
    public void Dispose();
    public UniTask ReceiveAsync();
    public UniTask BackAsync();
}

[AssetAddress(nameof(CardOfferModal))]
public sealed class CardOfferPresenter : IPresenter
{
    [Inject] public CardOfferPresenter(CardOfferModal cardOfferModal, ProduceSessionState produceSessionState, CardOfferDtoFactory cardOfferDtoFactory,
        IProduceUseCase produceUseCase, ProduceFlow produceFlow, DialogOpener dialogOpener);
    public CardOfferPresenter(ICardOfferView cardOfferView, ProduceSessionState produceSessionState, CardOfferDtoFactory cardOfferDtoFactory,
        IProduceUseCase produceUseCase, ProduceFlow produceFlow, DialogOpener dialogOpener);
    public UniTask InitializeAsync();                  // 2 つを購読し、dto = cardOfferDtoFactory.Create(produceSessionState.Current) を持って cardOfferView.Set(dto)
    public void Dispose();
    public UniTask PickAsync(int index);
    public UniTask DeclineAsync();
}
```

- `IScreenWithArgs<T>`・`[AssetAddress]`・`PushPageAsync<TPresenter, TArgs>` の使い方は基盤（USN）のとおり。Args 付きの既存の Presenter（`Presentation/Gacha/GachaResultPresenter.cs`・`GachaRatesPresenter.cs`）を手本にする
- `[Inject]` の付いたコンストラクターは `: this((IXxxView)view, ...)` で他方に渡す

**どの Presenter も foundation 3.3.2 の決まりどおり**（`FormationPresenter` を手本にする）: イベントの受け口は同期で `XxxAsync().Forget()` を呼ぶだけ。`XxxAsync` は先頭で実行中フラグ（`private bool running;`）を見て、立っていれば何もしない。本体を `try`、`catch (Exception e)`、`finally` で書く:
- `try`: 3.5 の本体。**フラグは確認ダイアログの表示・操作・`HandleStepAsync` の終わりまで立てたまま**にする。`await` のあと、View・`screenNavigator`・`produceFlow`・`produceUseCase` に触る前に `if (disposed) return;`
- `catch (Exception e)`: `Debug.LogException(e); await dialogOpener.ShowInfoAsync("エラーが発生しました: " + e.Message);`（決めたこと 11。通信の失敗は `IProduceUseCase` が `ProduceStepResultKind.Failed` で返すので、ここに来るのはプログラムの誤りだけ）
- `finally`: `running = false;`
- **`produceFlow.HandleStepAsync`・`ShowCurrentAsync`・`ExitToHomeAsync` を呼んだ後は、View・`screenNavigator` に触らない**（その中で自分のページ・モーダルが閉じられ、`Dispose` が呼ばれる）

### 3.5 Presenter の動き

`state` は `produceSessionState.Current`。

**`WeekPresenter`**
- `Refresh()`（private）: `state` が null なら何もしない。そうでなければ `weekView.Set(weekDtoFactory.Create(state))`
- `ChooseActionAsync(slotIndex)`（実行中フラグの中）: `action` = `state.WeekActions` のうち `SlotIndex == slotIndex` の最初のもの。null か `Selectable == false` なら何もしない
  - `Lesson`: `var i = await dialogOpener.ChooseAsync("どのレッスンにしますか？", new[] { "歌唱", "律動", "表現", "やめる" });` `i` が 0〜2 でなければ終わる。`param` = 0 → `ParamKind.Singing`、1 → `Rhythm`、2 → `Expression`。`var kind = await produceUseCase.ChooseWeekActionAsync(slotIndex, -1, param); await produceFlow.HandleStepAsync(kind);`
  - `Class`: `await screenNavigator.PushPageAsync<ClassPresenter, WeekSlotArgs>(new WeekSlotArgs(slotIndex), playAnimation: false);`
  - `Supply`: `await screenNavigator.PushPageAsync<SupplyPresenter, WeekSlotArgs>(new WeekSlotArgs(slotIndex), playAnimation: false);`
  - `Rest`: `await dialogOpener.ConfirmAsync("休みます。よろしいですか？")` が `DialogResult.Positive` でなければ終わる。`var kind = await produceUseCase.ChooseWeekActionAsync(slotIndex, -1, ParamKind.Nothing);` `kind == ProduceStepResultKind.Succeeded` のとき `var text = weekDtoFactory.ChangeText(produceSessionState.Previous, produceSessionState.Current);` が `""` でなければ `await dialogOpener.ShowInfoAsync(text);`。そのあと（どの `kind` でも）`await produceFlow.HandleStepAsync(kind);`
- `OpenMenuAsync()`（実行中フラグの中）: `await produceMenu.ShowAsync();`

`Rejected`・`Failed`・`Recovered`・`SessionEnded` の扱いは全部 `produceFlow.HandleStepAsync` に任せる。

**`ClassPresenter`**
- `ChooseOptionAsync(index)`（実行中フラグの中）: `option` = `state.ClassOptions` のうち `Index == index` の最初のもの。null か `Selectable == false` なら何もしない。`await dialogOpener.ConfirmAsync(classDtoFactory.ConfirmText(option))` が `Positive` でなければ終わる。`var kind = await produceUseCase.ChooseWeekActionAsync(weekSlotArgs.SlotIndex, option.Index, ParamKind.Nothing);` `Succeeded` のとき `classDtoFactory.ChangeText(Previous, Current)` が `""` でなければ `ShowInfoAsync` で出す（`Rest` と同じ）。そのあと `await produceFlow.HandleStepAsync(kind);`。**このページは自分では閉じない**
- `BackAsync()`（実行中フラグの中）: `await screenNavigator.PopPageAsync(this, playAnimation: false);`（局面は `WeekSelect` のまま。`WeekPresenter.DidPopEnter` が表示をやり直す）

**`SupplyPresenter`**
- `ReceiveAsync()`（実行中フラグの中）: `var kind = await produceUseCase.ChooseWeekActionAsync(weekSlotArgs.SlotIndex, -1, ParamKind.Nothing); await produceFlow.HandleStepAsync(kind);`（差は出さない。自分では閉じない）
- `BackAsync()`: `ClassPresenter` と同じ

**`CardOfferPresenter`**
- `PickAsync(index)`（実行中フラグの中）: `index` が `dto.Cards` の範囲外なら何もしない。`await dialogOpener.ConfirmAsync(cardOfferDtoFactory.PickConfirmText(dto.Cards[index]))` が `Positive` なら `var kind = await produceUseCase.PickCardOfferAsync(index);` → `if (disposed) return;` → `await produceFlow.HandleStepAsync(kind);`
- `DeclineAsync()`（実行中フラグの中）: `await dialogOpener.ConfirmAsync("スキルカードを受け取りません。よろしいですか？")` が `Positive` なら `var kind = await produceUseCase.DeclineCardOfferAsync();` → 同じく `HandleStepAsync(kind)`
- **モーダルは自分で閉じない**（`Succeeded`・`Recovered` では `ShowCurrentAsync` がモーダルを閉じる。`Rejected`・`Failed` ではモーダルに残る）

### 3.6 View の実装（P3 の骨格に足す）

フィールドの宣言は P3 3.1 のまま変えない（クラスの宣言には `IXxxView` を足し、`using System;` と、要るなら `System.Collections.Generic` を足す）。形は foundation 3.3.3（ボタンの `onClick` は `Awake` で購読してイベントを起こす。解除は書かない。行は `UiObjects.ClearChildren` → `UiObjects.AddRow`。既存の `FormationPage.cs` を手本にする）。`Set` の引数が null なら `ArgumentNullException`。

```csharp
// WeekPage（header・menuButton・nextExamText・statusText・actionList・actionButtonPrefab）
public sealed class WeekPage : PageBase, IWeekView
{
    public event Action<int> ActionClicked;
    public event Action MenuClicked;
    private void Awake() { menuButton.Button.onClick.AddListener(() => MenuClicked?.Invoke()); }   // header の BackButton は Prefab で非アクティブ。購読しない
    /// <summary>
    /// header.SetTitle(dto.WeekText); nextExamText.text = dto.NextExamText; statusText.text = string.Join("\n", dto.StatusLines);
    /// UiObjects.ClearChildren(actionList); 各 a について: var button = UiObjects.AddRow(actionButtonPrefab, actionList, "Action" + a.SlotIndex);
    /// button.SetLabel(a.Label); button.SetInteractable(a.Enabled); var slot = a.SlotIndex; button.Button.onClick.AddListener(() => ActionClicked?.Invoke(slot));
    /// </summary>
    public void Set(WeekViewDto dto);
}

// ClassPage（header・optionList・optionButtonPrefab）
public sealed class ClassPage : PageBase, IClassView
{
    public event Action<int> OptionClicked;
    public event Action BackClicked;
    private void Awake() { header.BackButton.Button.onClick.AddListener(() => BackClicked?.Invoke()); }
    /// <summary>header.SetTitle(dto.Header); optionList に各 o の行（名前 "Option" + o.Index。SetLabel・SetInteractable・OptionClicked(o.Index)）。WeekPage と同じ形</summary>
    public void Set(ClassViewDto dto);
}

// SupplyPage（header・receiveButton）
public sealed class SupplyPage : PageBase, ISupplyView
{
    public event Action ReceiveClicked;
    public event Action BackClicked;
    private void Awake()
    {
        receiveButton.Button.onClick.AddListener(() => ReceiveClicked?.Invoke());
        header.BackButton.Button.onClick.AddListener(() => BackClicked?.Invoke());
    }
}

// CardOfferModal（cardList・cardRowPrefab・deckCountText・declineButton）
public sealed class CardOfferModal : ModalBase, ICardOfferView
{
    public event Action<int> CardClicked;
    public event Action DeclineClicked;
    private void Awake() { declineButton.Button.onClick.AddListener(() => DeclineClicked?.Invoke()); }
    /// <summary>
    /// UiObjects.ClearChildren(cardList); 各 c について: var row = UiObjects.AddRow(cardRowPrefab, cardList, "Card" + c.Index);
    /// row.Set(c.Card); row.SetInteractable(true); var index = c.Index; row.Button.onClick.AddListener(() => CardClicked?.Invoke(index));
    /// deckCountText.text = dto.DeckCount;
    /// </summary>
    public void Set(CardOfferViewDto dto);
}

// SkillCardRowView（titleText・costsText・descriptionText。Button・SetInteractable は ListRowBase）
public sealed class SkillCardRowView : ListRowBase
{
    /// <summary>3 つの TMP_Text.text に dto.Title・Costs・Description を入れる（null は空文字）。dto が null なら ArgumentNullException。lesson（手札）も使う</summary>
    public void Set(SkillCardRowViewDto dto);
}
```

- `WeekPage.Set` の中では、フィールド `nextExamText` と Dto のプロパティを取り違えないこと
- `ClassPage` の見出しの初期値「授業」は `Set` が上書きする。`SupplyPage` の見出し「支給」は Prefab のまま

### 3.7 再サインインでセッションを消す（決めたこと 16。M1 (b)）

問題: `ProduceSessionState` はルートのスコープのシングルトンなので、エラーで `Title` シーンに戻ってサインインし直しても、前のプロデュースの状態が残る。ホームの「再開」は `session.Current != null` ならセッションを見る（`HomeDtoFactory`）ので、サインインの値（`HasActiveProduce`・`DiscardedProduce`）より古い状態が優先され、「破棄されました」と「再開」が同時に出うる。

直し方（2026-11-19。ユーザーの判断。案 A）: `TitlePresenter` のコンストラクター（2 本）の末尾に `IProduceUseCase produceUseCase` を足す（`[Inject]` の方は `: this((ITitleView)titlePage, deviceAuthUseCase, playerUseCase, sceneNavigator, produceUseCase)`）。`StartAsync` で `playerUseCase.EnterAsync` が返り `disposed` を確かめた後、ログの 2 行（`StartupLogs.SignUp`・`SignIn`）のあと、`sceneNavigator.GoToHomeAsync()` の前に `produceUseCase.ClearSession();` を呼ぶ。サインインが例外で失敗したときは呼ばない。

- `TitlePresenterTests`: `SetUp` の組み立てに `new FakeProduceUseCase(log)`（同じ `CallLog`）を足し、テスト用のコンストラクターの末尾に渡す。`StartAsync_Success_GoesHome` の期待を `new[] { "SetStartInteractable:False", "SetStatus:接続中…", "ClearSession", "GoToHome" }` に直す。`StartAsync_SignInFails_ShowsRetry` に `CollectionAssert.DoesNotContain(log.Entries, "ClearSession")` を足す。新しく `StartAsync_Success_ClearsProduceSession` を 1 本足す: `FakeProduceUseCase` に本物の `ProduceSessionState` を渡し（`new FakeProduceUseCase(log, session)`）、`session.Set(TestProduce.StateResult())` のあと `StartAsync()` → `session.Current == null`
- `TitlePresenter` は DI で作られるので（`IProduceUseCase` はルートに登録済み）、登録は変えない
- 案 B（`PlayerUseCase` が `ProduceSessionState` を消す）は、Player の具象がプロデュースの状態に依存するので採らない

### 3.8 `ProduceFlow` に足す局面

`ProduceFlow.PushForPhaseAsync` の `switch (phase)` の `default` の前に、次の 2 つの `case` を足す。`ShowCurrentAsync`・`HandleStepAsync`・`ExitToHomeAsync`・`default` は変えない。

```csharp
case ProducePhase.WeekSelect:
    await screenNavigator.PushPageAsync<WeekPresenter>(playAnimation: false);
    return;
case ProducePhase.CardOffer:
    await screenNavigator.PushModalAsync<CardOfferPresenter>(playAnimation: false);
    return;
```

- 流れの例（授業でカードが出る週）: `[背景, 週]` →「授業」→ `[背景, 週, 授業]` → 選ぶ → 差のダイアログ → `HandleStepAsync(Succeeded)` → `ShowCurrentAsync`: `PopPage(popCount: 2)` で `[背景]` → `PushModal<CardOfferPresenter>` → 獲得 → `HandleStepAsync(Succeeded)` → `ShowCurrentAsync`: `PopModal(popCount: 1)` → `PushPage<WeekPresenter>` で `[背景, 次の週]`

## 4. タスク

各タスクの終わりに `unity recompile --format json`（`client/uta` で実行）でコンパイルエラー 0、EditMode のテストが全部通る状態にする。EditMode のテストは Editor を開いたまま `TestRunnerApi` を eval で回す（CLAUDE.md「ビルド・テスト・実行」・[unity7-evaluation.md](../wiki/architecture/unity7-evaluation.md) 4章）。**Editor を開けない・eval で回せない環境では、通ったとは書かず、確かめていないと報告する**。新しい `.cs` の `.meta` は `unity recompile` のあとにできる。

### タスク 1: Application の値・文字・スキルカードの行

触る: 2章の表のタスク 1 の行。

手順: 3.1・3.2・3.3 の `SkillCardRowViewDto`・`SkillCardRowDtoFactory` を作り、5.2 の `ProduceChangeTests`・`WeekProgressTests`・`DisplayTextCardTests`・`SkillCardRowDtoFactoryTests` を書く。

確かめ方: 4 つのテストと既存のテストが通る。

### タスク 2: View の IF・Dto・実装

触る: 2章の表のタスク 2 の行。

手順:
1. P3 の骨格のフィールドが 3.6 のコメントの名前と同じであることを確かめる。違えば止まって報告する
2. 3.4 の IF・Args と 3.3 の Dto（`WeekActionRowViewDto`・`WeekViewDto`・`ClassOptionRowViewDto`・`ClassViewDto`・`CardOfferRowViewDto`・`CardOfferViewDto`）、3.6 の View の実装を書く

確かめ方: コンパイルエラー 0。既存の `PrefabContractTests`・`ProducePrefabTests` が通る。View の EditMode のテストは書かない（表示はタスク 7 の Play で見る）。

### タスク 3: DtoFactory・DI・テスト用の部品

触る: 2章の表のタスク 3 の行。

手順: 3.3 の `WeekDtoFactory`・`ClassDtoFactory`・`CardOfferDtoFactory` と DI の 4 行、5.1 の `FakeProduceFlow`、5.2 の `WeekDtoFactoryTests`・`ClassDtoFactoryTests`・`CardOfferDtoFactoryTests` を書く。`FakeProduceFlow` のコンストラクターは `ProduceFlow` に引数を全部 null で渡す（`ProduceFlow` のコンストラクターは null を検査しない）。

確かめ方: 3 つのテストと既存のテストが通る。

### タスク 4 の分け方（依存の向き）

`WeekPresenter` は `ClassPresenter`・`SupplyPresenter` を型で参照し、`ProduceFlow` は `WeekPresenter`・`CardOfferPresenter` を参照するので、参照される側を先に作る: 4a → 4b → 4c。`ProduceFlow` の `case` は、Push する Presenter ができたタスクで足す（`WeekSelect` は 4b、`CardOffer` は 4c）。

### タスク 4a: `ClassPresenter`・`SupplyPresenter`

手順: 3.4・3.5 のとおり作り、5.2 の `ClassPresenterTests`・`SupplyPresenterTests` を書く。`ProduceFlow` は変えない。

境界: `ClassOptions` に無い添字、`Selectable == false` の選択肢は何もしない。

確かめ方: 2 つのテストと既存のテストが通る。

### タスク 4b: `WeekPresenter` と `ProduceFlow` の `WeekSelect`

手順:
1. 3.4・3.5 のとおり `WeekPresenter` を作る
2. 3.8 の `case ProducePhase.WeekSelect:` だけを足す
3. 既存のテストのうち、`WeekSelect` を「画面の無い局面」として使っているものを直す:
   - `ProduceFlowTests.cs` の定数 `NotReady` の値を `"Info:この局面の画面は準備中です: Nothing"` にする
   - `ProduceFlowTests.ShowCurrent_UnsupportedPhase_PopsToBackdropThenShowsInfoAndGoesHome`・`ShowCurrent_ModalOpen_PopsModalFirst`: `session.Set(TestProduce.StateResult(ProducePhase.Nothing))` にする（期待の並びは `NotReady` のまま。`Nothing` は lesson のあとも画面が無い）
   - `ProduceFlowTests.HandleStep_Succeeded_ShowCurrent`・`HandleStep_Recovered_ShowCurrent`: 局面 `WeekSelect` のまま、期待を `new[] { "PopPage:1", "PushPage:WeekPresenter" }` にする
   - `ProduceEntryTests.Start_Active_PushesBackdropThenShowsCurrent`: 期待の `"Info:この局面の画面は準備中です: WeekSelect", "GoToHome"` を `"PushPage:WeekPresenter"` に置き換える
   - ほかに `"準備中です: WeekSelect"` を期待しているテストがあれば、同じ考えで直し、報告に書く
4. 5.2 の `WeekPresenterTests` と、`ProduceFlowTests` の追記のうち `WeekSelect` の 2 本を書く

境界: `WeekActions` に無い添字、`Selectable == false` の枠は何もしない。

確かめ方: `WeekPresenterTests`・`ProduceFlowTests`・`ProduceEntryTests` と既存のテストが通る。

### タスク 4c: `CardOfferPresenter` と `ProduceFlow` の `CardOffer`

手順:
1. 3.4・3.5 のとおり `CardOfferPresenter` を作る
2. 3.8 の `case ProducePhase.CardOffer:` を足す
3. `"準備中です: CardOffer"` を期待しているテストがあれば、4b の 3 と同じ考えで直し、報告に書く
4. 5.2 の `CardOfferPresenterTests` と、`ProduceFlowTests` の追記のうち `CardOffer` の 2 本を書く

境界: `CardOffers` の範囲外の添字は何もしない。

確かめ方: `CardOfferPresenterTests`・`ProduceFlowTests` と既存のテストが通る。

### タスク 5: 再サインインでセッションを消す

3.7 のとおり直し、テストを足す。確かめ方: 触ったテストと既存のテストが通る。

### タスク 6: wiki の記録

1. [screen-design.md](../wiki/architecture/screen-design.md)（frontmatter の `updated` を実施日に）:
   - 7.6 の授業・休むの結果の項を「授業・休むの結果（上がった値）は、操作の前後の `ProduceStateResult` の差でクライアントが出し、次の局面へ移る前にダイアログで見せる（サーバーは差を返さない）。MVP の支給は値が変わらないので結果を出さない。ターン終了時の効果の 1 件ずつの表示は MVP から外す（応答に効果の記録が無い）」の趣旨に直す（今の文と食い違うところだけ）
   - 7.6 の `CardOffer` の項を「スキルカード獲得（モーダル。背景のページの上に出す。授業・支給のページは局面が移るときに閉じる）」に直す
   - 週・授業・支給・カードの選択肢の画面の DtoFactory（`WeekDtoFactory`・`ClassDtoFactory`・`CardOfferDtoFactory`・`SkillCardRowDtoFactory`）と、再サインインでセッションを消すこと（3.7）を、formation が書いた節の書き方に合わせて足す
2. [screen-wireframes.md](../wiki/overview/screen-wireframes.md): 「共通の方針」の「4. スキルカード獲得はモーダル(レッスン・授業・支給の画面の上に重ねる)」を「4. スキルカード獲得はモーダル(プロデュースの背景のページの上に重ねる。レッスン・授業・支給のページは局面が移るときに閉じる。2026-11-07 にユーザーの判断で改めた)」に直す。0章の再開の文が「2 または 3 に戻る」のままなら「2・3・4 のどれかに戻る（4 のときは、プロデュースの背景のページの上に 4 を出す）」に直す
3. screen-wireframes.md の叩き台と、この計画の決めたことの差を、screen-design.md 7.6 に「叩き台との差（週・授業・支給・カードの選択肢）」の項として 1 行ずつ足す: レッスンは 1 つのボタンとパラメータの選択（決めたこと 6）、確認ダイアログに効果の要約・予測を出さない（決めたこと 8）、獲得は「タップ → 確認」で「獲得する」ボタンは無い（決めたこと 7）、支給は「受け取る」だけで結果を出さない（決めたこと 5）、カードの選択肢は未強化で出す（決めたこと 14）
4. [naming.md](../wiki/architecture/naming.md) の「今のコードとの差」の `CardSummaryBuilder` の行の「`DisplayText.Card`・`DisplayText.Costs`・`LessonCardText` は Dto を受ける形にする」を、実装した形に直す: `DisplayText.CardTitle(name, enhanced, rarity, type)`・`DisplayText.Costs(IReadOnlyList<CostDef>)` は値を受け、`SkillCardRowDtoFactory.Create(cardId, enhanced)` が `SkillCardRowViewDto` を作る（`LessonCardText` は lesson が決める）
5. [索引](2026-11-07-client-screens-index.md): 「week・lesson」の申し送りに、lesson の計画が前提にしている旧い名前の読み替えを 1 行足す（`CardSummaryBuilder`・`CardSummary` → `SkillCardRowDtoFactory.Create(cardId, enhanced)`・`SkillCardRowViewDto`、`DisplayText.Card` → `DisplayText.CardTitle`、`SkillCardRowView.SetTexts` → `SkillCardRowView.Set(SkillCardRowViewDto)`、`DisplayText.Change` は一覧ではなく改行でつないだ string を返す、`FakeProduceFlow` の記録は `"Flow.HandleStep:"` + `ProduceStepResultKind`）。2章の week の要約（`SetTexts`・`DisplayText.Card` の行）と、「week のタスク 5」と書いた箇所（wiki を直す仕事）を「week のタスク 6」に直す。1章の表の week の状態を `done` にする。lesson の計画の本文は直さない（lesson を実装する前に、この計画と同じく今のコードに合わせて書き直す）
6. [foundation の計画](2026-11-03-client-screens-foundation.md) R0 の `CardSummaryBuilder` の行（「`DisplayText.Card`・`Costs`・`LessonCardText` は Dto を受ける形」）を、4 と同じ実装した形に直す（索引の「決めた名前は R0 に書き戻す」）
7. `python -I .claude/skills/linting-wiki/lint_wiki.py` のエラーが 0

### タスク 7: Play の確認（進行役）

Editor の Play モード（サーバーを起動した状態。CLAUDE.md「ローカルのサーバー」）で 5.3 を確かめる。`unity command console get --tail 50 --level error --format json` のエラーが 0。確かめられなかったものは実装メモと PR に書く。

## 5. テスト

置き場: `Tests/EditMode/`（名前空間 `Uta.Client.Tests`）。書き方は既存の `FormationPresenterTests.cs`・`FormationDtoFactoryTests.cs` を手本にする（偽の View はテストのファイルの中に `private sealed class`。`CallLog` を偽の View・`FakeScreenNavigator`・`FakeDialogOpener`・`FakeProduceUseCase`・`FakeProduceFlow` で共有し、`log.Entries` の並びで確かめる。非同期は `[UnityTest]` + `UniTask.ToCoroutine`）。

### 5.1 テスト用の部品

```csharp
public class FakeProduceFlow : ProduceFlow      // lesson も使う
{
    public FakeProduceFlow(CallLog log);         // base(null, null, null, null, null)
    // ShowCurrentAsync: 記録 "Flow.ShowCurrent"。ExitToHomeAsync: 記録 "Flow.ExitToHome"。HandleStepAsync(kind): 記録 "Flow.HandleStep:" + kind。
    // どれも UniTask.CompletedTask を返す（base を呼ばない）。PushForPhaseAsync は override しない
}
```

Presenter のテストの組み立て（各テストのファイルに `private static` の作り方として書く）:
- `var log = new CallLog();`、`var session = new ProduceSessionState();` に最初に `session.Set(TestProduce.StateResult(...))`（`TestProduce.StateResult` は `scenarioId = 1`・`idolId = 1`・`examRetryLeft = 1` 固定）、`var produce = new FakeProduceUseCase(log, session);`、`new FakeDialogOpener(log)`、`new FakeScreenNavigator(log)`、`new FakeProduceFlow(log)`
- **操作の結果は、本物の `ProduceUseCase` が行う状態の更新を、積む `Func` の中で再現する**: 成功は `produce.StepResults.Enqueue(() => { session.Set(TestProduce.StateResult(...)); return UniTask.FromResult(ProduceStepResultKind.Succeeded); });`、`Rejected` は `() => UniTask.FromResult(ProduceStepResultKind.Rejected)`（状態を変えない）、`Recovered` は `session.Set(...)` してから `Recovered`。例外は `() => throw new InvalidOperationException("FakeProduceUseCase: no state result")`。`StepResults` が空なら `FakeProduceUseCase` は `Succeeded` を返す（状態は変えない）
- `FakeProduceUseCase` の記録: `"ChooseWeekAction:" + slot + "," + option + "," + param`、`"PickCardOffer:" + index`、`"DeclineCardOffer"`（操作番号は入らない）。「操作の行が無い」は、これらで始まる行が無いこと
- `FakeDialogOpener` の記録: `"Info:" + message`、`"Confirm:" + message`、`"Choose:" + message + ":" + labels を / で`。`ConfirmResults`・`ChooseResults` に積む（空なら `Positive`・既定の値。既存の定義のとおり）
- デッキ `n` 枚: `deck: Enumerable.Range(1, n).Select(i => new ProduceDeckCard(i, 1, false)).ToList()`（`using System.Linq; using ZLinq;`）
- `ProduceMenu` は `WeekPresenterTests` の中の `private sealed class FakeProduceMenu : ProduceMenu`（`base(null, null, null)`。`ShowAsync` で記録 `"Menu.Show"`、`UniTask.CompletedTask`）
- **テストのファイルも 3章の冒頭の規則で書く**: `using Uta.Shared.Domain.Lesson;`・`using Uta.Shared.Domain.Produce;`・`using Uta.Client.Application.Produce;` を書き、`using Uta.MasterData;` は書かない。マスタの行と enum は `new Uta.MasterData.Card { …, Plan = Uta.MasterData.Plan.Free, … }`・`Uta.MasterData.WeekKind.Action` のように名前空間付きで書く（下の例は読みやすさのために `Uta.MasterData.` を省いて書いているが、コードでは付ける）。Shared.Domain の行（`CardRow` など）は名前空間なしで書く
- マスタ（`TestMasterData.Build(b => { b.Append(new[] { … }); … })`。呼び方の手本は `FormationDtoFactoryTests.cs`）: シナリオ 1 `new Scenario { ScenarioId = 1, Name = "テスト", Difficulty = Difficulty.Beginner, WeekCount = 3, ParamCap = 1000, RetryCount = 1 }`（`Difficulty` の値の名前は生成された enum のとおり）、週 `new ScenarioWeek { ScenarioId = 1, Week = 1, Kind = WeekKind.Action }`・`{ Week = 2, Kind = WeekKind.Finishing, TurnsSense = 1, TurnsLogic = 1, ClearTarget = 1, PerfectTarget = 1 }`・`{ Week = 3, Kind = WeekKind.FinalExam, RivalBaseScore = 1 }`（マスタの enum）。カード 1: `new Card { CardId = 1, Name = "テストカード", Plan = Plan.Free, Type = CardType.Active, Rarity = Rarity.SR, UnlockLv = 1 }`、`new CardFace { CardId = 1, Face = CardFaceKind.Normal, EffectGroupId = 10, Description = "通常の説明" }`・`{ Face = CardFaceKind.Enhanced, EffectGroupId = 11, Description = "強化の説明" }`。カード 2（強化版の無いカード）: `new Card { CardId = 2, Name = "不調カード", Plan = Plan.Free, Type = CardType.Trouble, Rarity = Rarity.N, UnlockLv = 1 }`、`new CardFace { CardId = 2, Face = CardFaceKind.Normal, EffectGroupId = 12, Description = "不調の説明" }`（マスタの検証は走らないので、ほかの表は要らない）
- カードの `ICardCatalog`（Shared.Domain の行から作る。テストのファイルに `private static ICardCatalog CreateCatalog()`）:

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

（行の型とコンストラクターの並びは `shared/Uta.Shared.Domain/Lesson/` と `shared/Uta.Shared.Domain.Tests/Lesson/CardCatalogTests.cs` のとおり。違えばそちらに合わせ、報告に書く。`CardOfferDtoFactoryTests`・`CardOfferPresenterTests` も同じ関数を自分のファイルに private で書く）

### 5.2 テストケース

**例外のテストの書き方**（`FormationPresenterTests.Start_Exception_ShowsError` と同じ）: 操作を `await` する前に `LogAssert.Expect(LogType.Exception, new Regex("FakeProduceUseCase: no state result"));`。期待は「最後の記録が `"Info:エラーが発生しました: FakeProduceUseCase: no state result"`」と「`"Flow.HandleStep:"` の行が無い」。

**記録の並びの比べ方**: 「並びが …」は、`InitializeAsync` のあとに足された記録だけを比べる（`InitializeAsync` のあとの件数を覚えておき、それより後の行）。「記録は `InitializeAsync` の分だけ」は、その件数から増えていないこと。

偽の View の記録: `IWeekView.Set` は `"Set:" + WeekText + "," + NextExamText + "|" + StatusLines を , で + "|" + 要素ごとの "SlotIndex/Label/Enabled" を , で`、`IClassView.Set` は `"Set:" + Header + "|" + "Index/Label/Enabled" を , で`、`ICardOfferView.Set` は `"Set:" + 要素ごとの "Index/Card.Title" を , で + "|" + DeckCount`。偽の View は `RaiseXxx()` でイベントを起こせるようにする。

| ファイル | テスト | 内容 |
|---|---|---|
| `ProduceChangeTests.cs` | `Create_ComputesDifferences` | prev（歌唱 100・体力 30）→ cur（歌唱 140・体力 22）で `Singing == 40`、`Hp == -8`、ほかは 0 |
| | `Create_PrevNull_AllZero` | `IsEmpty == true` |
| | `Create_CurNull_Throws` | `ArgumentNullException` |
| | `IsEmpty_OneNonZero_False` | |
| `WeekProgressTests.cs` | `NextExam_BeforeExam_ReturnsKindAndWeeks` | 5.1 の週の行（`TestMasterData` の db の `ScenarioWeekTable.All` か、同じ値の `ScenarioWeek` を直接並べた配列）で `NextExam(weeks, 1) == (FinalExam, 2)` |
| | `NextExam_OnExamWeek_ReturnsZero` | `NextExam(weeks, 3) == (FinalExam, 0)` |
| | `NextExam_AfterAll_ReturnsNothing` | `NextExam(weeks, 4) == (Nothing, 0)` |
| | `NextExam_PicksEarliestExam` | 週 2 を `MidExam`、週 3 を `FinalExam` にして逆順に並べた配列 → `NextExam(weeks, 1) == (MidExam, 1)` |
| `DisplayTextCardTests.cs` | `CardTitle_Enhanced_HasPlus` | `CardTitle("テストカード", true, Rarity.SR, CardType.Active) == "テストカード+ [SR] アクティブ"` |
| | `CardTitle_NotEnhanced_NoPlus` | `"テストカード [SR] アクティブ"` |
| | `Costs_TwoCosts_JoinedInOrder` | `CostDef(Consume, 4)`・`CostDef(HpDirect, 2)` → `"消費 4、体力消費 2"` |
| | `Costs_Empty_IsNoCost` | `"コストなし"` |
| | `Change_OnlyNonZeroInOrder` | (40, 0, 15, -8) → `"歌唱 +40\n表現 +15\n体力 -8"` |
| | `Change_AllZero_Empty` | `""` |
| `SkillCardRowDtoFactoryTests.cs` | `Create_NotEnhanced_UsesNormalFace` | カード 1、`false` → `Title == "テストカード [SR] アクティブ"`、`Costs == "消費 4"`、`Description == "通常の説明"` |
| | `Create_Enhanced_UsesEnhancedFace` | `true` → `"テストカード+ [SR] アクティブ"`、`"消費 3"`、`"強化の説明"` |
| | `Create_EnhancedWithoutFace_FallsBackToNormal` | カード 2、`true` → `Description == "不調の説明"`、`Costs == "コストなし"` |
| | `Create_UnknownCard_Throws` | カード 99 → `KeyNotFoundException` |
| `WeekDtoFactoryTests.cs` | `Create_ShowsHeaderStatusAndActions` | 週 1、`WeekActions` = (0, Lesson, true) → `WeekText == "週 1 / 3"`、`NextExamText == "最終試験まで 2 週"`、`StatusLines` が `"歌唱 100 / 1000"`, `"律動 100 / 1000"`, `"表現 100 / 1000"`, `"体力 30 / 30"`, `"再挑戦 残り 1"`、`Actions[0]` が (0, "レッスン", true) |
| | `Create_FinishingWeek_LabelsFinishingLesson` | 週 2 → `"仕上げレッスン"`、`"最終試験まで 1 週"` |
| | `ChangeText_ReturnsJoinedOrEmpty` | prev（歌唱 100・体力 30）→ cur（歌唱 140・体力 22）で `"歌唱 +40
体力 -8"`、同じ状態どうしで `""` |
| | `Create_LabelsAllKinds` | (0, Class, true)・(1, Supply, true)・(2, Rest, false) → `"授業"`・`"支給"`・`"休む"`、`Enabled` が true・true・false |
| `ClassDtoFactoryTests.cs` | `Create_BuildsHeaderAndLabels` | `ClassOptions` = (0, 8, Singing, 40, true, true)・(1, 0, Expression, 15, false, false) → `Header == "授業　体力 30 / 30"`、`Options` が (0, "体力 8: 歌唱 +40 / スキルカード 1 枚", true)・(1, "コストなし: 表現 +15", false) |
| | `ConfirmText_AppendsQuestion` | (0, 8, Singing, 40, true, true) → `"体力 8: 歌唱 +40 / スキルカード 1 枚 を選びます。よろしいですか？"` |
| `CardOfferDtoFactoryTests.cs` | `Create_BuildsRowsAndDeckCount` | `CardOffers` = { 1, 2 }、デッキ 14 枚 → `Cards[0]` が (0, Title "テストカード [SR] アクティブ")、`Cards[1].Index == 1`、`DeckCount == "デッキ 14 枚"` |
| | `PickConfirmText_AppendsQuestion` | `Cards[0]` → `"テストカード [SR] アクティブ を獲得します。よろしいですか？"` |
| `WeekPresenterTests.cs` | `Initialize_SetsDto` | 週 1・(0, Lesson, true) → `"Set:週 1 / 3,最終試験まで 2 週|歌唱 100 / 1000,…|0/レッスン/True"`（期待は `WeekDtoFactory.Create` の結果から作ってよい） |
| | `ChooseAction_Lesson_ChoosesParamAndHandlesStep` | (1, Lesson, true)、`ChooseResults` に 1、成功を積む → 並びが `"Choose:どのレッスンにしますか？:歌唱/律動/表現/やめる"`, `"ChooseWeekAction:1,-1,Rhythm"`, `"Flow.HandleStep:Succeeded"` |
| | `ChooseAction_LessonCancel_DoesNothing` | `ChooseResults` に 3 → 操作の行・`"Flow.HandleStep:"` の行が無い |
| | `ChooseAction_Class_PushesClassWithSlot` | (2, Class, true) → `"PushPage:ClassPresenter"`、`navigator.Args[0]` が `WeekSlotArgs` で `SlotIndex == 2` |
| | `ChooseAction_Supply_PushesSupplyWithSlot` | (3, Supply, true) → `"PushPage:SupplyPresenter"`、`SlotIndex == 3` |
| | `ChooseAction_RestConfirmed_ShowsChangeThenHandlesStep` | (1, Rest, true)、体力 10 の状態 → 体力 25 を `session.Set` して `Succeeded` を積む → 並びが `"Confirm:休みます。よろしいですか？"`, `"ChooseWeekAction:1,-1,Nothing"`, `"Info:体力 +15"`, `"Flow.HandleStep:Succeeded"` |
| | `ChooseAction_RestRejected_NoChangeDialog` | `Rejected` を積む → 並びが `"Confirm:…"`, `"ChooseWeekAction:1,-1,Nothing"`, `"Flow.HandleStep:Rejected"` |
| | `ChooseAction_RestDeclined_DoesNothing` | `ConfirmResults` に `Negative` → 操作の行が無い |
| | `ChooseAction_NotSelectable_DoesNothing` | `Selectable == false` の枠 → 記録は `InitializeAsync` の分だけ |
| | `ChooseAction_Exception_ShowsError` | (0, Lesson, true)、`ChooseResults` に 0、例外を積む、`LogAssert.Expect` → 例外のテストの期待 |
| | `OpenMenu_CallsMenu` | `"Menu.Show"` |
| | `DidPopEnter_RefreshesFromLatest` | `InitializeAsync` のあと `session.Set(週 2 の状態)` → `DidPopEnter()` → 最後の `"Set:"` が `"週 2 / 3,最終試験まで 1 週"` で始まる |
| | `Dispose_Unsubscribes` | `Dispose()` のあと `RaiseActionClicked(0)` で記録が増えない |
| `ClassPresenterTests.cs` | `Initialize_SetsDto` | `WeekSlotArgs(2)`、`ClassOptions` = (0, 8, Singing, 40, true, true) の 1 件（このファイルのテストは全部この 1 件）→ `"Set:授業　体力 30 / 30|0/体力 8: 歌唱 +40 / スキルカード 1 枚/True"` |
| | `ChooseOption_Confirmed_ShowsChangeThenHandlesStepWithoutPop` | `WeekSlotArgs(2)`、選択肢 (0, 8, Singing, 40, true, true)、歌唱 140・体力 22・局面 `CardOffer` を `session.Set` して `Succeeded` → 並びが `"Confirm:体力 8: 歌唱 +40 / スキルカード 1 枚 を選びます。よろしいですか？"`, `"ChooseWeekAction:2,0,Nothing"`, `"Info:歌唱 +40\n体力 -8"`, `"Flow.HandleStep:Succeeded"`。`"PopPage:"` の行が無い |
| | `ChooseOption_Rejected_HandlesStepAndStays` | `Rejected` → `"Flow.HandleStep:Rejected"`、`"Info:"`・`"PopPage:"` の行が無い |
| | `ChooseOption_Recovered_NoChangeDialog` | `session.Set(歌唱 140)` して `Recovered` → 並びが `"Confirm:…"`, `"ChooseWeekAction:2,0,Nothing"`, `"Flow.HandleStep:Recovered"`。`"Info:"` の行が無い |
| | `ChooseOption_Disabled_DoesNothing` | このテストだけ `ClassOptions` を (0, 8, Singing, 40, true, false) にする → `ChooseOptionAsync(0)` で記録は `InitializeAsync` の分だけ |
| | `ChooseOption_Exception_ShowsError` | 例外を積む → 並びが `"Confirm:…"`, `"ChooseWeekAction:2,0,Nothing"`, `"Info:エラーが発生しました: FakeProduceUseCase: no state result"`。`"Flow.HandleStep:"`・`"PopPage:"` の行が無い |
| | `Back_PopsSelf` | `"PopPage:ClassPresenter"` |
| `SupplyPresenterTests.cs` | `Receive_CallsActionAndHandlesStep` | `WeekSlotArgs(3)` → `"ChooseWeekAction:3,-1,Nothing"`, `"Flow.HandleStep:Succeeded"`、`"PopPage:"` の行が無い |
| | `Receive_Exception_ShowsError` | 例外を積む → `"ChooseWeekAction:3,-1,Nothing"`, `"Info:エラーが発生しました: FakeProduceUseCase: no state result"`。`"Flow.HandleStep:"` の行が無い |
| | `Back_PopsSelf` | `"PopPage:SupplyPresenter"` |
| `CardOfferPresenterTests.cs` | `Initialize_SetsDto` | `CardOffers` = { 1 }、デッキ 14 枚 → `"Set:0/テストカード [SR] アクティブ|デッキ 14 枚"` |
| | `Pick_Confirmed_PicksThenHandlesStepWithoutPop` | 並びが `"Confirm:テストカード [SR] アクティブ を獲得します。よろしいですか？"`, `"PickCardOffer:0"`, `"Flow.HandleStep:Succeeded"`。`"PopModal:"` の行が無い |
| | `Pick_OutOfRange_DoesNothing` | `PickAsync(5)` → 記録は `InitializeAsync` の分だけ |
| | `Decline_Confirmed_Declines` | `"Confirm:スキルカードを受け取りません。よろしいですか？"`, `"DeclineCardOffer"`, `"Flow.HandleStep:Succeeded"`。`"PopModal:"` の行が無い |
| | `Decline_NotConfirmed_DoesNothing` | `Negative` → 操作の行が無い |
| | `Pick_Exception_ShowsError` | 例外を積む → `"Confirm:…"`, `"PickCardOffer:0"`, `"Info:エラーが発生しました: FakeProduceUseCase: no state result"`。`"Flow.HandleStep:"` の行が無い |
| | `Pick_Rejected_HandlesStepAndStays` | `Rejected` → `"Flow.HandleStep:Rejected"`、`"PopModal:"` の行が無い |
| `ProduceFlowTests.cs`（追記。本物の `ProduceFlow`、既存の作り） | `ShowCurrent_WeekSelect_PopsAboveBackdropThenPushesWeekPage` | 局面 `WeekSelect`、`PageStack(() => 3, () => 0)` → `"PopPage:2"`, `"PushPage:WeekPresenter"`。`"Info:"`・`"GoToHome"` の行が無い |
| | `ShowCurrent_WeekSelectAfterModal_PopsModalThenPushesWeekPage` | 局面 `WeekSelect`、`PageStack(() => 1, () => 1)` → `"PopModal:1"`, `"PushPage:WeekPresenter"` |
| | `ShowCurrent_CardOffer_PopsPagesThenPushesModal` | 局面 `CardOffer`、`PageStack(() => 3, () => 0)` → `"PopPage:2"`, `"PushModal:CardOfferPresenter"` |
| | `ShowCurrent_CardOfferOnBackdrop_PushesModalOnly` | 局面 `CardOffer`、`PageStack(() => 1, () => 0)` → `"PushModal:CardOfferPresenter"` だけ |

（`PageStack` の Pop の記録の書式は既存の `ProduceFlowTests` のとおり。違えば既存に合わせる）

作らないテスト: 実行中フラグの確認（偽が同期で終わるので効果が見えない。formation の `Start_WhileRunning_Ignored` で済んでいる）。

### 5.3 Play モード（Editor、サーバー起動済み）

- ホーム →「プロデュース」→ 編成で開始 → `Produce` シーンの週の行動選択（見出し「週 1 / n」、次の試験までの週、行動のボタン）。ステータスが育成アイドルの初期値
- 行動を選んで週を進める（レッスンは lesson の画面が無いので「この局面の画面は準備中です: Lesson」→ ホーム。授業・支給・休むのどれかで週が進むこと）
- 授業 → 授業のページ（選択肢、体力が足りない選択肢は無効）→ 選ぶ → 確認 → 上がった値のダイアログ → カードが出る選択肢なら背景のページの上にスキルカードの獲得のモーダル（名前・レア度・種類・コスト・説明文）→ 獲得 → 次の週
- 支給 → 「受け取る」→ モーダル → 「受け取らない」→ 確認 → 次の週
- 授業・支給のページの「＜」で週の行動選択に戻る（週は進まない）
- 「≡」→「ホームへ戻る」で `Home`（「再開」が出ている）→「再開」で同じ局面に戻る
- 文字が豆腐（□）になっていない

## 6. 未決事項

なし。

## 7. 実装メモ

| タスク | コミット | ズレ・確認できていないこと |
|---|---|---|
| 計画 | 77fcf5e・ed65ab3 ほか | 本文を今のコードに合わせて書き直した（2026-11-18〜19）。レビュー: 実装可能性 2 回目で「はい」、整合性 2 回目の Important 3 件を直した（3 回目は出していない）。Minor のうち未対応: 各タスクの確かめ方に新規テストの本数が無い、テストのファイルごとのマスタの表の割り当て、PlayMode のテストは基盤が無いので書かない（Uta-wt/2 で基盤を実装中） |
| 1 | 7f9c782 | なし（2026-11-19 は Editor を開くメモリが無く未確認だった。2026-12-05 に下の直しのあと確かめた） |
| 2 | 54d752b | なし |
| 3 | 13267ab | なし |
| 4a | 4c7d8b6 | `ClassPresenter`・`SupplyPresenter`・`ClassPresenterTests` に `using Uta.Shared.Domain.Lesson;` が無く、コンパイルが通らなかった（計画 3章に `ParamKind` の名前空間が無かった。3章の冒頭に書き足した）。直しは「コンパイルの直し」の行 |
| 4b | 5a5123d | `"準備中です: WeekSelect"` を期待していたのは ProduceFlowTests・ProduceEntryTests だけ。`WeekPresenter` に `ParamKind`、`WeekPresenterTests` に `DialogResult`（`Uta.Client.Presentation.Common`）の using が無かった。直しは次の行 |
| コンパイルの直し | 11d2226 | 2026-12-05。`main`（PR #71 の PlayMode の基盤）を取り込んだ（2c4f5a8）。上の using の漏れを直し、タスク 1〜4b の新しい `.cs` の `.meta` を足した。起動したときのコンパイルエラーで Editor がセーフモードに入り、`unity` CLI がつながらなかった（Pipeline のパッケージが読まれないため）。直したあとに Editor を開き直した |
| 4c | 8095cae | 3.5 に無い防御を 2 つ入れた: `PickAsync` は表示の Dto が null なら何もしない、`Initialize` は `produceSessionState.Current` が null なら `CardOfferDtoFactory.Create` が `ArgumentNullException` を投げる。`"準備中です: CardOffer"` を期待するテストは無かった。確認: `unity recompile` はエラー 0・警告 0、EditMode のテストは 541 件すべて合格（この計画のテスト: CardOfferPresenterTests 7・WeekPresenterTests 13・ClassPresenterTests 7・SupplyPresenterTests 3・ProduceFlowTests 13 ほか） |
| 5 | （このコミット） | なし。サインインに成功したら、ログ 2 行のあと・`GoToHomeAsync` の前に `ClearSession()` を呼ぶ（失敗したときは呼ばない）。`TitlePresenterTests` に 1 本足し、2 本の期待値を直した。確認: `unity recompile` はエラー 0・警告 0、EditMode のテストは 542 件すべて合格（実装担当の 1 回目の実行では 9 件落ちたが、コンパイルの途中で走ったためとみられる。推測。進行役が回し直して全件合格） |
| 6 | 778b456 | なし。lint はエラー 0・警告 0。計画のタスク 6 の手順 6 と 7 の間に残っていた書き損じの行（手順 5 の断片）を消した |
| 7（受け入れ） | — | 2026-12-05。ローカルのサーバーを起動して回した: `unity recompile` はエラー 0・警告 0、EditMode 542 件すべて合格、PlayMode（`Uta.Client.Tests.PlayMode` の全件。起動からタイトル・ホームまで）3 件すべて合格。コンソールのエラーは、テストがわざと投げる例外のログと、Editor の Unity AI のパッケージ（`com.unity.ai.assistant`）の `NullReferenceException` だけ。**5.3 の、Editor の Play モードで手で遊ぶ確認（週の行動選択 → 授業・支給 → カードの獲得 → 再開）は未確認**（週の画面の PlayMode のテストが無いため。ユーザーに依頼した） |
| コードレビュー | 1db7f2f | 1 回目（client）: Critical 0・Important 0・Minor 5。直した: M1（`CardOfferPresenter` の確認のあとの `disposed` の確認）、M3（`ClearSession` の説明）。残した Minor: M2（実行中フラグと例外の書き方を `FormationPresenter.RunAsync` と同じ形にまとめる。動きは変わらない）、M4（レッスンの選択肢の名前を `DisplayText.ParamName` から作る）、M5（確認・通信の `await` の間に `Dispose` された道のテスト）。判断しなかったこと: Android の戻るキーで `CardOfferModal`・`ClassPage`・`SupplyPage` がどう動くか → 全画面に共通の論点として後で決める（未決）。Prefab・サーバーの授業の `ParamKind.Nothing`・IL2CPP の VContainer・週の PlayMode のテスト・`ScenarioWeekTable.All` の性能 → 範囲外か計画で決めてあるので扱わない |
