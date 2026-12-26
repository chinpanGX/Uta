---
title: 実装計画: 後回しのカード効果 2/2 画面
status: draft
updated: 2026-12-26
spec: ../wiki/architecture/screen-design.md, ../wiki/architecture/server/produce-server.md, ../wiki/systems/lesson-card.md, ../wiki/systems/produce.md
---

# 実装計画: 後回しのカード効果 2/2 画面

不調カードの選択肢と、後回しにした効果の状態を画面に出す。画面の決まりは [screen-design.md](../wiki/architecture/screen-design.md) 7.6.1 の「後回しにした効果・不調カード」、DTO は [produce-server.md](../wiki/architecture/server/produce-server.md) 6.1 の段 C。前提は [1/2](2026-12-26-deferred-effects-server.md)。全体は [索引](2026-12-26-ingame-logic-index.md)。

## この計画で決めたこと

1. **応答の写し → 不調カードの文 → レッスンの画面、の順に作る。**
2. **「不調カードを 1 枚得ました」は、新しい `TroubleCardDtoFactory` が作る。** 授業・おでかけ・カードを選ぶ、の 3 か所で使うため
3. **Prefab は変えない。** どれも、今ある文字の欄に出る

## ユーザーの確認が要ること

なし（既存のテストの期待値は変えない。変わるのは、コンストラクターの引数だけ）

## 0. ゲート（自動マージの判定）

### 0.1 受け入れ条件

```gate-accept
python3 -I .claude/skills/linting-wiki/lint_wiki.py
local: unity recompile --format json
local: EditMode のテスト（全件）
local: PlayMode のテスト（全件）
```

### 0.2 変更してよい範囲

```gate-scope
client/uta/Assets/Scripts/Application/Produce/**
client/uta/Assets/Scripts/Infrastructure/Produce/**
client/uta/Assets/Scripts/Presentation/Produce/**
client/uta/Assets/Scripts/Bootstrap/BootstrapEntry.cs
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
uta_docs/wiki/systems/lesson-card.md
uta_docs/wiki/systems/produce.md
```

## 1. 目的と前提

- 関係する ADR: [0009](../wiki/decisions/0009-client-stack.md)、[0022](../wiki/decisions/0022-client-external-concretes-in-infrastructure.md)
- 1/2 が `main` に入っていること
- 言語とファイルの決まりは [索引](2026-12-26-ingame-logic-index.md)
- 範囲外: 発動予約の一覧、% の組ごとの残りターン（画面に出さないと決めたもの）

## 2. 触るファイル

`A/` は `client/uta/Assets/Scripts/Application/Produce/`、`I/` は `…/Scripts/Infrastructure/Produce/`、`P/` は `…/Scripts/Presentation/Produce/`、`T/` は `client/uta/Assets/Tests/EditMode/`、`TP/` は `client/uta/Assets/Tests/PlayMode/` を指す。

| タスク | 操作 | パス | 節 |
|---|---|---|---|
| 1 | 変更 | `A/` の `ProduceClassOption.cs`・`ProduceOutingOption.cs`・`ProduceLesson.cs`、`I/ProduceMapper.cs`、`T/ProduceMapperTests.cs` | 3.1 |
| 2 | 作成 | `P/TroubleCardDtoFactory.cs`、`T/TroubleCardDtoFactoryTests.cs` | 3.2 |
| 2 | 変更 | `P/` の `ClassDtoFactory.cs`・`OutingDtoFactory.cs`・`CardSelectDtoFactory.cs`、`BootstrapEntry.cs`、`T/` の `ClassDtoFactoryTests.cs`・`ClassPresenterTests.cs`・`OutingDtoFactoryTests.cs`・`OutingPresenterTests.cs`・`CardSelectDtoFactoryTests.cs`・`CardSelectPresenterTests.cs`・`ConsultCardSelectPresenterTests.cs` | 3.2 |
| 3 | 変更 | `P/LessonCardDtoFactory.cs`・`P/LessonDtoFactory.cs`、`T/LessonDtoFactoryTests.cs`・`T/DeckListDtoFactoryTests.cs` | 3.3 |
| 4 | 作成 | `TP/LessonScreenTests.cs` | 5.2 |
| 4 | 変更 | 0.4 の wiki | 3.4 |

## 3. 型とシグネチャ

### 3.1 Application と Infrastructure

- `ProduceClassOption`・`ProduceOutingOption`: 最後の引数に `bool givesTroubleCard = false`
- `ProduceLesson`: 最後の引数に `int repeatNext = 0, IReadOnlyList<ProduceDeckCard> generatedCards = null`。`null` は空の並びにする
- `ProduceMapper`: 4 つを写す

### 3.2 不調カードの文

```csharp
/// <summary>状態を持たず、通信・遷移・View に触れない。</summary>
public sealed class TroubleCardDtoFactory
{
    public TroubleCardDtoFactory(Uta.MasterData.MemoryDatabase memoryDatabase);
    /// <summary>cur のデッキに、prev に無い不調カードがあれば「不調カードを 1 枚得ました」、無ければ ""。どちらかが null なら ""。</summary>
    public string GainedText(ProduceStateResult prev, ProduceStateResult cur);
}
```

- 見分け方: インスタンス ID が `prev.Deck` に無く、`CardTable` の `Type` が `Trouble`
- `ClassDtoFactory`: コンストラクターに `TroubleCardDtoFactory` を足す。`ChangeText` は `DisplayText.JoinBlocks(今の文, GainedText(prev, cur))`
- `OutingDtoFactory`・`CardSelectDtoFactory`: コンストラクターの最後に足す。`ResultText` の最後に、同じく `JoinBlocks` でつなぐ
- 選択肢のコストの文: `GivesTroubleCard` が真なら「不調カード 1 枚」。授業の `OptionLabel` とおでかけの `OptionLabel` の両方で、ほかのコストの判定より先に見る
- `BootstrapEntry`: `ClassDtoFactory` の前に登録する

### 3.3 レッスンの画面

- `LessonCardDtoFactory.Create`: `state.Deck` に無ければ、`state.Lesson.GeneratedCards` から探す。どちらにも無ければ、今と同じ `カード？`
- `LessonDtoFactory.Create`: `RepeatNext` が 1 以上なら、`statusParts` の最後に `もう1回 N` を足す
- `LessonDtoFactory.SkillSupportText`: `state.Deck` に無ければ、`GeneratedCards` から探す
- 残りターン・試験の「次」の並び・集中強化と好印象強化の % は、サーバーの値がそのまま出るので変えない

### 3.4 wiki

`screen-design.md` 7.6.1 の「後回しにした効果・不調カード」、`game-spec.md`「上級の次」の 4、`lesson-card.md` 7.7・12.1・14.5、`produce.md` 3.11 の「未実装」を外す。実装メモに、作ったものと計画へのリンクを足す。

## 4. タスク

### タスク 1: 応答の写し

参照: 3.1。

### タスク 2: 不調カードの文

参照: 3.2。

境界の扱い: おでかけの「カードを選ぶ」に進む選択肢では、選ぶ・選ばないの後に不調カードが増える。`OutingDtoFactory` は出さず、`CardSelectDtoFactory` が出す。どちらも前後の差から作るので、分岐は要らない。

### タスク 3: レッスンの画面

参照: 3.3。

### タスク 4: 通しの確認と wiki

参照: 3.4・5.2。進行役が行う。

## 5. 動作検証

### 5.1 タスクごとの確かめ方

コマンドは [running-unity](../../.claude/skills/running-unity/SKILL.md)。`client/uta` で、Editor を開いたまま回す。

| タスク | コマンド | 期待する結果 |
|---|---|---|
| 1〜3 | `unity recompile --format json`、EditMode の全件 | エラー 0、失敗 0 |
| 4 | ローカルのサーバーを上げて、PlayMode の全件 | 失敗 0。`LessonScreenTests` が走っている |
| 4 | `python -I .claude/skills/linting-wiki/lint_wiki.py`（リポジトリのルートで） | 終了コード 0 |

### 5.2 足すテストケース

| タスク | テスト | 見ること |
|---|---|---|
| 1 | `ProduceMapperTests` に 2 件 | 選択肢の印と、レッスンの 2 項目が写る |
| 2 | `TroubleCardDtoFactoryTests` に 3 件 | 増えた不調カードで文が出る。ほかのカードが増えても出ない。`null` で `""` |
| 2 | `ClassDtoFactoryTests`・`OutingDtoFactoryTests` に 2 件ずつ | `不調カード 1 枚: 歌唱 +40 / スキルカード 1 枚`、`不調カード 1 枚: 体力回復 30% / ドリンク 1 つ`。結果の文の最後に「不調カードを 1 枚得ました」 |
| 2 | `CardSelectDtoFactoryTests` に 1 件 | チェンジと不調カードが同時のとき、チェンジの文 → 差 → 不調カードの文の順 |
| 3 | `LessonDtoFactoryTests` に 3 件 | `もう1回 1` が出る。0 なら出ない。生成したカードの名前が手札とスキルカードサポートの文に出る |
| 3 | `DeckListDtoFactoryTests` に 1 件 | 山札の生成したカードが `カード？` にならない |
| 4 | `LessonScreenTests`（PlayMode・`Smoke`）に 1 件 | `DrinkOrganizeScreenTests` と同じ形。局面 `Lesson` で、手札に生成した不調カードがある状態を出し、行の名前が「寝不足」で始まり、ステータスの欄に `もう1回 1` がある |

### 5.3 受け入れ

1. 0.1 を全部回す
2. Editor で遊ぶ確かめは、ユーザーに頼むか、PR に「未検証」と書く。見るもの: 上級の授業で選択肢が 4 つ並んだときの収まり

## 6. 未決事項

なし

## 7. 実装メモ

（実装のときに書く）
