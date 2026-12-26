---
title: 実装計画: 後回しのカード効果 1/2 ドメインとサーバー
status: draft
updated: 2026-12-26
spec: ../wiki/systems/lesson-card.md, ../wiki/systems/produce.md, ../wiki/architecture/lesson-domain-types.md, ../wiki/architecture/lesson-enums.md, ../wiki/architecture/produce-domain.md, ../wiki/architecture/server/produce-server.md, ../wiki/architecture/master/lesson-tables.md, ../wiki/architecture/master/produce-tables.md
---

# 実装計画: 後回しのカード効果 1/2 ドメインとサーバー

後回しにした効果 10 種、「Nターンごと」、カード 13 枚、不調カードを動かす。ルールは [lesson-card.md](../wiki/systems/lesson-card.md) 7.7・12.1・14.5 と [produce.md](../wiki/systems/produce.md) 3.11、作り方は [lesson-domain-types.md](../wiki/architecture/lesson-domain-types.md) 5.3 と [produce-domain.md](../wiki/architecture/produce-domain.md) 5.4。画面は [2/2](2026-12-26-deferred-effects-client.md)。全体は [索引](2026-12-26-ingame-logic-index.md)。

## この計画で決めたこと

1. **レッスンの状態 → 効果の処理 → 検証 → 保存 → マスタとカード → 不調カードの選択肢 → サーバー、の順に作る。** エンジンが動かせない効果を、マスタに先に入れない
2. **`LessonState` に足す引数は、最後に置いて省略できるようにする。** 既にあるテストの組み立てを変えないため
3. **発動予約と持続効果の由来は、同じ関数で探す。**
4. **テストのカードは `Phase7Cards.cs` に置く。** `LessonReplayScenario` には入れない。IL2CPP の期待値を変えないため
5. **カードの名前は仮のもの。** 3.5 の表のとおり

## ユーザーの確認が要ること

**既存のテストの期待値を、3.8 の表のとおりに書き換えてよいか。** 推奨: 書き換える。「未対応の効果」が対応済みになることと、マスタの行が増えることによる変更だけ。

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
masterdata/Definitions/Lesson/**
masterdata/Definitions/Produce/**
masterdata/csv/**
shared/Uta.Shared.Domain/Lesson/**
shared/Uta.Shared.Domain/Produce/**
shared/Uta.Shared.Domain.Testing/Lesson/**
shared/Uta.Shared.Domain.Tests/**
shared/Uta.Shared.Contracts/Produce/**
server/Uta.Server/Api/**
server/Uta.Server/Application/Produce/**
server/Uta.Server/Infrastructure/**
server/Uta.Server.Tests/**
client/uta/Assets/Scripts/MasterData/Generated/**
client/uta/Assets/StreamingAssets/MasterData/masterdata.bytes
client/uta/Assets/Tests/EditMode/ProduceMapperTests.cs
client/uta/Assets/Tests/EditMode/MasterDataLoaderTests.cs
client/uta/Assets/Tests/EditMode/CardCatalogFactoryTests.cs
client/uta/Assets/Tests/EditMode/Fakes/**
client/uta/Assets/Tests/EditMode/Support/**
```

### 0.3 止まる条件

```gate-stop
- 仕様・ADR と食い違った、仕様に書いていない挙動を決める必要が出た
- テストを消す・緩める・スキップする、許容値を緩めたくなった
- 3.8 の「期待値の書き換え」の表に無い期待値を書き換える必要が出た
- 変更してよい範囲（0.2。この計画のファイルと 0.4 のページは含む）の外を変える必要が出た
- 受け入れ条件（0.1）が、直しても通らない
```

### 0.4 wiki・ADR の更新対象

```gate-wiki
uta_docs/wiki/architecture/lesson-domain-types.md
uta_docs/wiki/architecture/lesson-enums.md
uta_docs/wiki/architecture/lesson-phases.md
uta_docs/wiki/architecture/produce-domain.md
uta_docs/wiki/architecture/server/produce-server.md
uta_docs/wiki/architecture/master/lesson-tables.md
uta_docs/wiki/architecture/master/produce-tables.md
```

## 1. 目的と前提

- 関係する ADR: [0007](../wiki/decisions/0007-masterdata-with-addons.md)、[0008](../wiki/decisions/0008-shared-domain-and-onion.md)
- サポートカードの発動の [1/2](2026-12-26-support-activation-server.md)・[2/2](2026-12-26-support-activation-client.md) が `main` に入っていること
- 言語とファイルの決まりは [索引](2026-12-26-ingame-logic-index.md)
- 範囲外: 画面、使い切りでない不調カード、`MoveMentalToDeckTop` を使うカード（合成カードで確かめる）

## 2. 触るファイル

`D/` は `shared/Uta.Shared.Domain/Produce/`、`L/` は `shared/Uta.Shared.Domain/Lesson/`、`DT/` は `shared/Uta.Shared.Domain.Tests/`、`S/` は `server/Uta.Server/`、`ST/` は `server/Uta.Server.Tests/`、`C/` は `shared/Uta.Shared.Contracts/Produce/`、`CT/` は `client/uta/Assets/Tests/EditMode/` を指す。

| タスク | 操作 | パス | 節 |
|---|---|---|---|
| 1 | 変更 | `L/` の `LessonEnums.cs`・`LessonState.cs`・`LessonStateComparer.cs`・`Zones.cs`、`masterdata/Definitions/Lesson/EffectOp.cs` と生成物、`DT/Lesson/TestStates.cs`・`DT/Lesson/LessonStateComparerTests.cs` | 3.1 |
| 2 | 変更 | `L/EffectExecutor.cs`・`L/LessonEngine.cs` | 3.2 |
| 2 | 作成 | `DT/Lesson/DeferredEffectTests.cs` | 5.2 |
| 3 | 変更 | `L/CardDefinitionValidator.cs`・`L/CardCatalog.cs`、`DT/Lesson/CardDefinitionValidatorTests.cs`・`DT/Lesson/CardCatalogTests.cs`、`DT/Produce/ProduceCatalogTests.cs` | 3.3・3.8 |
| 4 | 変更 | `D/LessonSnapshot.cs`、`S/Infrastructure/Produce/` の `ProduceStateBlobs.cs`・`ProduceStateSerializer.cs`、`S/Application/Produce/ProduceVersions.cs`、`DT/Produce/ProduceSnapshotTests.cs`、`ST/Infrastructure/ProduceStateSerializerTests.cs`、`ST/Integration/ProduceStartTests.cs` | 3.4・3.8 |
| 5 | 変更 | `masterdata/Definitions/Lesson/` の `Effect.cs`・`Card.cs`・`CardFace.cs`、`masterdata/csv/` の `card.csv`・`cardFace.csv`・`cardCost.csv`・`effect.csv` と生成物、`D/OfferPool.cs`・`D/ProduceCatalog.cs` | 3.5 |
| 5 | 作成 | `shared/Uta.Shared.Domain.Testing/Lesson/Phase7Cards.cs` | 3.5 |
| 5 | 変更 | `shared/Uta.Shared.Domain.Testing/Lesson/TestCards.cs`・`TestCardCatalog.cs`、`ST/MasterData/` の `TestCardsMatchMasterTests.cs`・`MasterDataTests.cs`・`MasterDataInvariantTests.cs`、`DT/Produce/OfferPoolTests.cs`、`CT/MasterDataLoaderTests.cs`・`CT/CardCatalogFactoryTests.cs` | 3.5・3.8 |
| 6 | 変更 | `masterdata/Definitions/Produce/` の `ClassOption.cs`・`OutingOption.cs`、`masterdata/csv/` の `classOption.csv`・`outingOption.csv` と生成物、`D/` の `ProduceRows.cs`・`ProduceDefinitions.cs`・`ProduceCatalog.cs`・`ProduceEngine.cs`・`ProduceViews.cs`、`S/Infrastructure/MasterData/ProduceCatalogFactory.cs`、`DT/Produce/TestProduceMaster.cs` と 3.8 のテスト | 3.6・3.8 |
| 6 | 作成 | `DT/Produce/ProduceEngineTroubleCardTests.cs` | 5.2 |
| 7 | 変更 | `C/` の `ClassOptionDto.cs`・`OutingOptionDto.cs`・`LessonDto.cs`、`S/Api/ProduceResponseMapper.cs`、`ST/Api/ProduceResponseMapperTests.cs`、`CT/ProduceMapperTests.cs`・`CT/Fakes/**`・`CT/Support/**` | 3.7 |
| 8 | 生成・変更 | 足した `.cs` の `.meta`（Unity が作る）、0.4 の wiki | 3.9 |

## 3. 型とシグネチャ

### 3.1 レッスンの状態

- `EffectOp`（`LessonEnums.cs` とマスタの `EffectOp.cs`）: `RepeatNext` 20・`AddLessonTurn` 21・`MoveActiveToDeckTop` 22・`MoveMentalToDeckTop` 23
- `LessonState.cs` に足す型と、`PersistentEffect` に足す引数:

```csharp
public sealed class StatusPercentEntry   // 引数は (StatusKind status, int percent, int remainingTurns, bool skipNextDecrement)
{
    public StatusKind Status { get; }
    public int Percent { get; }
    public int RemainingTurns { get; internal set; }        // PersistentEffect.Unlimited はずっと
    public bool SkipNextDecrement { get; internal set; }
}
public PersistentEffect(…, bool skipNextDecrement, int interval = 0, int grantTurn = 0);   // Interval・GrantTurn は読み取り専用
```

- `LessonState`: 復元のコンストラクターの最後に `int repeatNext = 0, int extraTurns = 0, IEnumerable<StatusPercentEntry> statusPercents = null`
- `LessonState` に足すメンバー:

| メンバー | 中身 |
|---|---|
| `int RepeatNext { get; internal set; }`・`int ExtraTurns { get; internal set; }` | — |
| `int TotalTurns` | `Setup.MaxTurns + ExtraTurns` |
| `IReadOnlyList<StatusPercentEntry> StatusPercents` | 足した順 |
| `int GetStatusPercent(StatusKind kind)` | その `Status` の組の `Percent` の合計 |
| `ExamTurn GetExamTurn(int turn)` | `Setup.Exam.Turns` の `min(max(0, turn - 1), 長さ - 1)` 番目 |
| `internal void AddParamBonus(int percent, int turns)` | `RemainingTurns` と `Percent` が同じ組があれば、`Percent` を足した組に置き換える（`SkipNextDecrement` は元の組のまま）。無ければ、`SkipNextDecrement` を `Phase == LessonPhase.Player` にして足す。今の `AddParamBonus(ParamBonusEntry)` は、使う所が無くなるので消す |
| `internal void AddStatusPercent(StatusKind status, int percent, int turns)` | 上と同じ。`Status` も同じ組だけに足す。`turns` が 0 なら `Unlimited` で、印は偽 |
| `internal int AddCard(int cardId)` | 未強化のカードを `Deck` の最後に足し、インスタンス ID を返す。ID は今の `Deck` の最大の ID + 1 |

- `LessonState.RemoveExpired`: `RemainingTurns` が 0 の `StatusPercents` も消す
- `Zones.cs`: `internal void MoveToTop(int instanceId)` を足す。山札からその ID を抜き、先頭（次に引かれる位置）へ入れる。先頭の側は、今の `Draw` が引く側と同じにする
- `LessonStateComparer.Describe`: 足す行と条件は [lesson-domain-types.md](../wiki/architecture/lesson-domain-types.md) 5.3 の「比べる項目」。行の形は `repeatNext=N`・`extraTurns=N`・`statusPercent.<i>=<Status>,<Percent>,<RemainingTurns>,<SkipNextDecrement>`。持続効果の行の最後に足すのは `,<Interval>,<GrantTurn>`
- `TestStates.cs` の写しを作る補助に、足した 3 つと `Interval`・`GrantTurn` を写す

### 3.2 効果の処理

- `EffectExecutor.ExecuteAll`・`Execute`・`ExecuteOne` と、`TriggerDispatcher.Fire`（2 つ）・`FireItems` の最後の引数に `ICardCatalog catalog` を足す。`LessonEngine` の `catalog` を渡す
- `ExecuteOne` に足す分岐:

| `Op` | 処理 |
|---|---|
| `AddParamBonus` | `state.AddParamBonus(Value, Arg1)` |
| `AddStatusPercent` | `state.AddStatusPercent(Status, Value, Arg1)` |
| `ReplaceHand` | `n = Hand.Count` → `Zones.DiscardHand()` → `Zones.Draw(n, random)` |
| `EnhanceHand` | 手札のうち、`catalog.Get(CardId).Enhanced` があり、`IsTreatedAsEnhanced` でないカードに `state.EnhanceInLesson` |
| `CreateCard` | `Value` 回: `id = state.AddCard(RefCardId)` → `Zones.InsertIntoDrawPile(id, RandomOps.NextInt(random, DrawPile.Count + 1))` |
| `ScheduleEffect` | `state.AddScheduled(new ScheduledEffect(Value, Children, state.TakeGrantOrder()))` |
| `RepeatNext` | `state.RepeatNext += Value` |
| `AddLessonTurn` | `state.ExtraTurns += Value` |
| `MoveActiveToDeckTop`・`MoveMentalToDeckTop` | 山札を、次に引かれる側から見て、その種別の最初のカードを `Zones.MoveToTop`。無ければ何もしない |

- `AddPersistent` の分岐: `interval` に `Trigger` が `EveryNTurns` なら `Value`、ほかは 0。`grantTurn` に `state.Turn`
- `ComputeParamGain`: `StatusKind.FocusBoost` を読む所を `state.GetStatusPercent(StatusKind.FocusBoost)` に替える
- `GainParam` の試験の倍率: `state.GetExamTurn(state.Turn).ScoreBonusPercent` に替える
- `LessonEngine`:

| 場所 | 変更 |
|---|---|
| `UseCard` の P1 の直後 | `var repeat = state.RepeatNext > 0;`。真なら `RepeatNext` を 1 減らす |
| `UseCard` の P6 の直後（ゾーンへ移す前） | `repeat` が真で、終わっていなければ `EffectExecutor.ExecuteAll(state, face.Effects, random, catalog)` |
| `BeginTurn` の T6 のループ | 1 つ処理するごとに、終わっていたら抜ける |
| `BeginTurn` の T7 | `EveryNTurns` で、`Turn - GrantTurn` が 1 以上、`Interval` で割り切れる持続効果を、付与順に発動する。先に対象を並びに取り、回数を 1 減らしてから効果を処理する（`TriggerDispatcher.Fire` の持続効果と同じ）。最後に `RemoveExpired` |
| E3 | `StatusKind.ImpressionBoost` を読む所を `GetStatusPercent` に替える |
| E5 | `StatusPercents` の残りターンも減らす。`Unlimited` は減らさない |
| E6 | `state.Setup.MaxTurns` を `state.TotalTurns` に替える |

- スキルカードサポートの判定で試験のターンを読む所も、`GetExamTurn` に替える
- T7 の処理は `TriggerDispatcher` に `public static void FireEveryNTurns(LessonState state, IRandom random, ICardCatalog catalog)` として置く

### 3.3 検証とカタログ

`CardDefinitionValidator` の変更は [lesson-domain-types.md](../wiki/architecture/lesson-domain-types.md) 5.3 の「検証」のとおり。`ValidateEffect` の最後の引数に `bool directFromCard` を足す。真を渡すのは `ValidateFace` だけで、子には偽を渡す。足す文:

| 検査 | 文（`prefix` の後ろ） |
|---|---|
| 値の下限（`EveryNTurns` の `AddPersistent` を含む） | `<Op> の値が 1 未満` |
| `AddParamBonus` の `Arg1` が 0 | `AddParamBonus のターン数が 1 未満` |
| `AddStatusPercent` の `Status` が違う | `AddStatusPercent のステータスが不正` |
| `CreateCard` の `RefCardId` が 0 | `生成するカードが無い` |
| `ScheduleEffect` の子が 0 個 | `発動予約に発動する効果が無い` |
| `AddPersistent`・`ScheduleEffect` の子に、そのどちらかがある | 今の「持続効果の中に持続効果がある」のまま。`ScheduleEffect` の親なら「発動予約の中に <子の Op> がある」、`AddPersistent` の親で子が `ScheduleEffect` なら「持続効果の中に発動予約がある」 |
| `AddLessonTurn` がカードの直接の効果でない | `AddLessonTurn はスキルカードの直接の効果だけに置ける` |
| `EveryNTurns` でない `AddPersistent` の `Value` が 0 でない、値を使わない `Op`（`ReplaceHand`・`EnhanceHand`・`Move…`）の `Value` が 0 でない | `<Op> に使わない列がある` |

- 参照するカードの番号は `EffectDef.RefCardId`
- `Validate` の区分の検査: `Rarity.Nothing` は `Type` が `Trouble` のときだけ許す。`Trouble` で `Nothing` 以外ならエラー（文は今のまま）
- `IsPersistentTrigger` は変えない（育成アイテムが使うため）。`AddPersistent` の検査だけ、`EveryNTurns` も許す
- `CardCatalog.BuildFace`: `EffectGroupId` が 0 なら、`BuildEffects` を呼ばずに空の並びにする

### 3.4 保存の形

- `LessonSnapshot`: [produce-domain.md](../wiki/architecture/produce-domain.md) 6.2 の表の最後の 2 行を足す。写しの型は `StatusPercentSnapshot`・`ScheduledSnapshot`。Blob も同じ形で、最後のキーに足す
- `FindOrigin` を `private static Origin FindOrigin(ProduceCatalog catalog, EffectOp op, IReadOnlyList<EffectDef> children)` に変える。`Origin` は `OriginKind`・`OriginId`・`Enhanced`・`EffectIndex` を持つ `private readonly struct`。`op` が同じで、`Children` が同じ参照の最初の効果を探す。見つからなければ `InvalidOperationException("効果の由来が見つかりません。")`
- `OriginEffects` も、`PersistentSnapshot` ではなく `OriginKind`・`OriginId`・`Enhanced` を受け取る形にして、両方で使う
- `From` の `NotSupportedException` を消す。`ToState` は `Scheduled` を復元して渡す。`Op` が `ScheduleEffect` でなければ `ArgumentException`
- 持続効果の `Interval` は、由来の効果の `Trigger` が `EveryNTurns` なら `Value`、ほかは 0
- 復元の検査: 足した並びとその要素が `null` でない。`RepeatNext`・`ExtraTurns` が 0 以上。違えば `ArgumentException`
- `ProduceVersions`: `StateVersion` 4 → 5、`RuleVersion` 7 → 8

### 3.5 マスタとカード

定義の変更:

- `Effect.cs`: `RepeatNext`・`AddLessonTurn` は `Value` 1 以上で、ほかの列は空欄。`Move…` の 2 つは全部の列が空欄。`AddPersistent` は `EveryNTurns` を許し、そのときだけ `Value` を 1 以上、ほかのトリガーでは空欄にする
- `Card.cs`: `Rarity` の検査を、`Type` が `Trouble` なら `Nothing`、ほかは `Nothing` 以外にする
- `CardFace.cs`: `EffectGroupId` の `[Exists]` を `AllowEmpty = true` にし、「0 でない」の検査を消す

`card.csv`（`UnlockLv` の後ろは `OnceInLesson,Unique,StartInHand`。ID の昇順の位置に入れる）:

```
8,寝不足,Free,Trouble,Nothing,1,TRUE,FALSE,FALSE
9,あと一曲だけ,Free,Mental,SSR,10,TRUE,TRUE,FALSE
10,総仕上げの合図,Free,Mental,SR,5,TRUE,TRUE,FALSE
11,気分を変えて,Free,Mental,R,1,TRUE,FALSE,FALSE
12,無茶なアドリブ,Free,Active,SR,5,TRUE,FALSE,FALSE
13,出番の準備,Free,Mental,R,1,TRUE,FALSE,FALSE
115,アンコールの予感,Sense,Mental,SSR,10,TRUE,TRUE,FALSE
116,張りつめた静けさ,Sense,Mental,SR,5,TRUE,TRUE,FALSE
117,余韻を残して,Sense,Active,R,1,TRUE,FALSE,FALSE
118,追い風のリズム,Sense,Mental,SR,5,TRUE,FALSE,FALSE
216,深まる好感,Logic,Mental,SR,5,TRUE,TRUE,FALSE
217,積み重ねの習慣,Logic,Mental,SR,5,TRUE,TRUE,FALSE
218,明日への仕込み,Logic,Mental,R,1,TRUE,FALSE,FALSE
219,くり返しの練習,Logic,Mental,SSR,10,TRUE,TRUE,FALSE
```

`Rarity` の `Nothing` は、CSV では空欄にする。

`effect.csv` の行（通常 / 強化。`→` の後ろは子のグループ。グループの ID は `CardId × 100 + 面 × 10 + 1`、子は + 1。面は通常 1・強化 2）と、`cardCost.csv` の `Consume`:

| ID | 行（`Order` の順） | 値（通常 / 強化） | コスト | 説明文（通常。強化は値を替える） |
|---|---|---|---|---|
| 8 | なし（`EffectGroupId` は空欄。`Normal` の面だけ） | — | 0 | 効果なし |
| 9 | `AddShield`、`AddLessonTurn` | 3・1 / 5・1 | 6 / 4 | 元気+3、ターンを1追加 |
| 10 | `AddShield`、`EnhanceHand` | 2 / 5 | 2 / 0 | 元気+2、手札をすべてレッスン中強化 |
| 11 | 通常は `ReplaceHand`、`AddCardUses`。強化は `AddShield`、`ReplaceHand`、`AddCardUses` | 1 / 3・1 | 0 / 0 | 手札をすべて入れ替える、スキルカード使用数追加+1（強化は先頭に「元気+3、」） |
| 12 | `GainParam`、`CreateCard`（`RefCardId` 8） | 25・1 / 35・1 | 3 / 3 | パラメータ+25、「寝不足」を山札のランダムな位置に1枚生成 |
| 13 | `AddShield`、`MoveActiveToDeckTop` | 4 / 7 | 0 / 0 | 元気+4、山札の一番近いアクティブスキルカードを一番上へ |
| 115 | `AddStatus`（`GoodCondition`）、`RepeatNext` | 2・1 / 3・1 | 4 / 3 | 好調2ターン、次に使うスキルカードの効果をもう1回発動 |
| 116 | `AddStatus`（`Focus`）、`AddStatusPercent`（`FocusBoost`、`Arg1` 3） | 3・30 / 4・50 | 4 / 4 | 集中+3、集中強化30%（3ターン） |
| 117 | `GainParam`、`ScheduleEffect` → `GainParam` | 8・1 → 10 / 12・1 → 15 | 4 / 4 | パラメータ+8、次のターン、パラメータ+10 |
| 118 | `AddStatus`（`GoodCondition`）、`AddParamBonus`（`Arg1` 3） | 2・20 / 3・30 | 5 / 5 | 好調2ターン、パラメータ上昇量増加20%（3ターン） |
| 216 | `AddStatus`（`Impression`）、`AddStatusPercent`（`ImpressionBoost`、`Arg1` 4） | 3・30 / 4・50 | 4 / 4 | 好印象+3、好印象強化30%（4ターン） |
| 217 | `AddShield`、`AddPersistent`（`EveryNTurns`、`Value` 2）→ `AddStatus`（`Impression`） | 3 → 3 / 5 → 4 | 4 / 4 | 元気+3、以降、2ターンごとに好印象+3 |
| 218 | `AddStatus`（`Motivation`）、`ScheduleEffect` → `AddShield` | 2・2 → 8 / 3・2 → 12 | 3 / 3 | やる気+2、2ターン後、元気+8 |
| 219 | `AddStatus`（`Motivation`）、`RepeatNext` | 3・1 / 4・1 | 4 / 3 | やる気+3、次に使うスキルカードの効果をもう1回発動 |

ドメインとテスト:

- `OfferPool.GetCandidates`: `Type` が `Trouble` のカードを候補に入れない
- `ProduceCatalog` に `public int TroubleCardId { get; }`。`Trouble` のカードがちょうど 1 枚でなければ `Problem("不調カードがちょうど 1 枚でなければならない")`
- `TestCards` に補助を足す: `ParamBonus(int percent, int turns)`、`StatusPercent(StatusKind kind, int percent, int turns)`、`Create(int cardId, int count)`、`Schedule(int turns, EffectDef child)`、`Every(int interval, EffectDef child)`、`Simple(EffectOp op, int value = 0)`（`ReplaceHand`・`EnhanceHand`・`RepeatNext`・`AddLessonTurn`・`Move…` に使う）
- `Phase7Cards`: `Phase4Cards` と同じ形で、上の 14 枚。`TestCardCatalog` と `TestCardsMatchMasterTests` に入れる

### 3.6 不調カードの選択肢

- `ClassOption`・`OutingOption` の最後に `GivesTroubleCard`（`bool`）。検証は [produce-tables.md](../wiki/architecture/master/produce-tables.md) 2.3。既にある行は `FALSE`
- `ProduceRows.cs`・`ProduceDefinitions.cs`・`ProduceEngine.cs` の `ClassOption`・`ProduceViews.cs` のおでかけの選択肢にも、最後の引数とプロパティで足す
- `ProduceCatalog` の検査: `GivesTroubleCard` が真で、コストが 0 でなければ `Problem("<name>: 不調カードの選択肢はコストが 0 でなければならない")`。「必ず選べる選択肢」には数えない

```
classOption に足す行:
2,2,4,0,40,TRUE,TRUE / 2,3,4,0,40,TRUE,TRUE / 2,8,4,0,40,TRUE,TRUE / 2,10,4,0,80,TRUE,TRUE
3,2,4,0,40,TRUE,TRUE / 3,4,4,0,40,TRUE,TRUE / 3,9,4,0,80,TRUE,TRUE / 3,13,4,0,80,TRUE,TRUE
4,10,4,0,80,TRUE,TRUE / 4,15,3,0,110,TRUE,TRUE
outingOption に足す行:
1,4,0,30,Drink,TRUE / 2,4,0,20,CardOffer,TRUE / 3,4,0,20,RemoveCard,TRUE
4,4,0,40,Drink,TRUE / 5,4,0,40,CardOffer,TRUE / 6,4,0,30,RemoveCard,TRUE
```

`FinishAction` を `(ProduceState state, SupportTrigger trigger, bool givesOffer, bool givesTroubleCard, IRandomStreamSource streams)` に変える。真なら、アビリティより先に `state.AddCard(catalog.TroubleCardId, false)`。`GainCard` は使わない。渡す値は、授業が選んだ選択肢の値、おでかけが選んだ選択肢の値（`CardSelect` を挟むときは `OutingOptionIndex` から引いた選択肢の値。`OutingOptionIndex` を -1 に戻す前に読む）、ほかは偽。

### 3.7 サーバー

- `ClassOptionDto` の `[Key(6)]`・`OutingOptionDto` の `[Key(5)]` に `GivesTroubleCard`、`LessonDto` の `[Key(23)]` に `RepeatNext`、`[Key(24)]` に `GeneratedCards`（`DeckCardDto[]`）
- `ProduceResponseMapper.ToLessonDto`: `MaxTurns` は `lesson.TotalTurns`。`ExamTurns` は 1 から `TotalTurns` までの `lesson.GetExamTurn(i)`。`StatusValues` の `FocusBoost`・`ImpressionBoost` は `lesson.GetStatusPercent(…)`
- `GeneratedCards`: `lesson.Deck` のうち、`ProduceState.Deck` に無いインスタンス ID。`ToLessonDto` にプロデュースのデッキを渡す
- `Common` のキーは 27 のまま

### 3.8 期待値の書き換え

| タスク | テスト | 変更 |
|---|---|---|
| 3 | `CardDefinitionValidatorTests.Validate_AddPersistentWithEveryNTurns_ReturnsError` | 期待する文を「のトリガーが不正」から「の値が 1 未満」に替える（`Value` が 0 のため） |
| 3 | `ProduceCatalogTests.Create_DrinkWithUnsupportedOp_Throws` の 2 行 | 期待する語を、`ScheduleEffect` は「発動する効果が無い」、`CreateCard` は「生成するカードが無い」に替える |
| 4 | `ProduceSnapshotTests.LessonSnapshot_Scheduled_Throws` | 例外の型を `InvalidOperationException` に替える（由来がカタログに無い発動予約なので、保存できないことは変わらない） |
| 4 | `ProduceStartTests.Start_InitialHoldings_ReturnsWeekSelect` | `state_version` 4 → 5、`rule_version` 7 → 8 |
| 5 | `MasterDataTests.Cards_HaveExpectedCounts`・`Cards_NamesAreDistinct`・`CardFaces_DescriptionIsNotBlank` | カード 39 → 53、面 78 → 105、コスト 78 → 105、効果 173 → 232 |
| 5 | `MasterDataTests.Effects_CountAndValueSumByOp` | `GainParam` 31・368 → 37・473、`AddShield` 34・152 → 45・209、`AddStatus` 73・191 → 87・234、`AddCardUses` 3・3 → 5・5、`AddPersistent` 6・0 → 8・4 |
| 5 | `MasterDataTests.CardCosts_SumByKind` | `Consume` 190 → 270 |
| 5 | `MasterDataInvariantTests.Cards_EveryCardHasNormalAndEnhancedFace` | `Trouble` のカードは `Normal` の面だけを持つ、に分ける |
| 5 | `MasterDataInvariantTests.ProduceItems_EffectsHaveNoPersistentNorScheduleNorZoneOpAtLessonStart` | 禁止の並びに `Move…` の 2 つを足す |
| 5 | `TestCardsMatchMasterTests.CardIds_MatchBetweenTestCardsAndMaster`、client の `CardCatalogFactoryTests`・`MasterDataLoaderTests` | 上と同じ件数 |
| 6 | `MasterDataTests`（192 行）と client の `MasterDataLoaderTests`（35 行） | `ClassOptionTable.Count` 35 → 45。`OutingOption` の件数 18 → 24 |
| 6 | `ProduceAdvancedScenarioTests.ClassOptions_MatchSpec`・`ProduceIntermediateScenarioTests.ClassOptions_MatchSpec`・`ProduceEngineWeekTests.Class_Scenario2Week2_Options` | 3.6 で足した週に、最後の選択肢を 1 つ足す |
| 5〜7 | 行・DTO・選択肢の型を直に作っているテスト | 引数を足すだけ |

### 3.9 wiki

0.4 のページの「未実装」を外し、実装済みの日付を書く。`lesson-enums.md` の「フェーズ 7 を作るまでは」の文、`produce-domain.md` 6.1 の「発動予約は持たない」、`produce-server.md` 3章のバージョンを直す。

## 4. タスク

各タスクの終わりで、5.1 の 3 つのコマンドが通ること。

### タスク 1: レッスンの状態

参照: 3.1。`EffectOp` の値を足したら `code-gen` を回す。`IsSupported` はまだ変えない。

### タスク 2: 効果の処理

参照: 3.2。タスク 1 の後。検証がまだ弾くので、テストは `CardDefinition` を直に作って `LessonEngine` に渡す。

境界の扱い:

| 場面 | 扱い |
|---|---|
| `RepeatNext` を付けるカードを、`RepeatNext` が 1 のときに使う | 1 減らしてから、効果を 2 回処理する。終わりは 2 |
| 2 回目の途中でパーフェクトに届く | そこで止まる。カードは捨札か除外へ移す |
| 最後のターンに `AddLessonTurn` | 次のターンへ進む |
| 発動予約の子が、T6 の途中で新しい予約を足す | 起きない（子に予約は置けない） |
| `ReplaceHand` の後の手札 | 使ったカードは、まだどのゾーンにも無いので引かれない |

### タスク 3: 検証とカタログ

参照: 3.3・3.8。

### タスク 4: 保存の形

参照: 3.4・3.8。

### タスク 5: マスタとカード

参照: 3.5・3.8。`master-gen` を回す。

### タスク 6: 不調カードの選択肢

参照: 3.6・3.8。`master-gen` を回す。

### タスク 7: サーバー

参照: 3.7。

### タスク 8: Unity の確認と wiki

参照: 3.9。進行役が行う。[1 本目](2026-12-26-consult-outing-server.md)のタスク 6 と同じ手順で行う。

## 5. 動作検証

### 5.1 タスクごとの確かめ方

タスク 1〜7 は、どれも次の 3 つを回す。サーバーのテストは Docker が要る。

| コマンド | 期待する結果 |
|---|---|
| `dotnet build Uta.slnx -warnaserror` | 警告 0・エラー 0 |
| `dotnet test --project shared/Uta.Shared.Domain.Tests` | 失敗 0。そのタスクで足したテストが走っている |
| `dotnet test --project server/Uta.Server.Tests` | 失敗 0。そのタスクで足したテストが走っている |

タスク 5・6 は、`powershell -NoProfile -File masterdata/gen.ps1 check` が終了コード 0 で終わることも見る。タスク 8 は、`unity recompile` がエラー 0、EditMode・PlayMode が失敗 0、Lint が終了コード 0。

### 5.2 足すテストケース

| タスク | テスト | 見ること |
|---|---|---|
| 1 | `LessonStateComparerTests` に 2 件 | 足した項目が既定値なら行が増えない。違えば行が出る |
| 2 | `DeferredEffectTests` に 24 件 | `RepeatNext`（次の 1 枚だけ 2 回、自分には効かない、使用時のトリガーは 1 回、ドリンクは減らさない、条件を判定し直す、パーフェクトで止まる）6 件、`AddLessonTurn`（1 ターン増える、試験の最後の倍率）2 件、`Move…`（動く・無い）2 件、`CreateCard`（位置・山札 0 枚・ID）2 件、`ReplaceHand`（枚数・山札が足りない）2 件、`EnhanceHand` 1 件、`ScheduleEffect`（1 ターン後・2 つの順・条件は発動時）3 件、`EveryNTurns`（2 ターン目に付与して 4・6・8）1 件、`AddParamBonus`（[lesson-card.md](../wiki/systems/lesson-card.md) 7.7 の S18 の例・別の組）2 件、`AddStatusPercent`（集中・好印象の式、ずっと残る組）3 件 |
| 3 | `CardDefinitionValidatorTests` に 10 件 | 3.3 の表の 1 行ごとと、`Trouble` の区分、正しい `EveryNTurns` が通る |
| 3 | `CardCatalogTests` に 1 件 | `EffectGroupId` が 0 の面は、効果が 0 個 |
| 4 | `ProduceSnapshotTests` に 3 件、`ProduceStateSerializerTests` に 1 件 | 足した項目の往復。S17 の予約と L17 の持続効果が、復元の後も同じターンに発動する。不正な値で `ArgumentException` |
| 5 | `TestCardsMatchMasterTests`（既にある `Theory`） | 14 枚がマスタと一致する |
| 5 | `MasterDataTests.Effects_CountAndValueSumByOp` に 9 行 | `AddParamBonus` 2・50、`AddStatusPercent` 4・160、`ReplaceHand` 2・0、`EnhanceHand` 2・0、`CreateCard` 2・2、`ScheduleEffect` 4・6、`RepeatNext` 4・4、`AddLessonTurn` 2・2、`MoveActiveToDeckTop` 2・0 |
| 5 | `MasterDataInvariantTests` に 2 件 | `EffectGroupId` が空欄の面は `Trouble` だけ。`AddLessonTurn` のグループを、ドリンク・育成アイテム・子が指していない |
| 5 | `OfferPoolTests` に 1 件 | 不調カードが候補に無い |
| 6 | `ProduceEngineTroubleCardTests` に 7 件 | 授業で 1 枚入る、体力が減らない、獲得のアビリティが発動しない、おでかけの「カード削除」の対象に出ない、選んだ後と「選ばない」の後に入る、相談で削除できる、強化の対象に出ない |
| 6 | `ProduceReplayTests.Replay_WithTroubleCard_SameState` | 不調カードの選択肢を選ぶ自動操作を再生して、同じ状態になる |
| 7 | `ProduceResponseMapperTests` に 4 件 | 不調カードの印、追加のターンを含む `MaxTurns` と `ExamTurns`、% の合計、生成したカード |

### 5.3 受け入れ

全部のタスクが終わった後に、進行役が 0.1 を回す。画面は 2/2 で作るので、Editor で遊ぶ確かめはしない。

## 6. 未決事項

なし（「ユーザーの確認が要ること」を除く）

## 7. 実装メモ

（実装のときに書く）
