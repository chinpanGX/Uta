---
title: 実装計画: <件名>
status: draft
updated: YYYY-MM-DD
spec: <仕様ページへの相対パス（複数なら並べる）>
---

<!--
実装計画のテンプレート。写して `YYYY-MM-DD-<件名>.md` にする。書式の正は README.md、ゲートの正は
../wiki/architecture/dev-workflow.md。0章の 4 つのブロック（gate-accept・gate-scope・gate-stop・gate-wiki）は必須で、
ゲート（tools/gate/gate.py）が読む。ブロックの名前を変えない。1 行に 1 つ書く。# で始まる行は読まない。
計画がない小さな変更は、0章の 4 つのブロックを PR 本文に書く。
-->

# 実装計画: <件名>

## この計画で決めたこと

- 

## ユーザーの確認が要ること

- なし

## 0. ゲート（自動マージの判定）

### 0.1 受け入れ条件

実行すれば合否が出るコマンド。CI で回せるのは `dotnet build`・`dotnet test`・wiki の Lint。Unity などローカルでしか回せないものは `local:` を付け、PR 本文の「## ローカル検証」の節に、**`local:` の後の文字を一字違わず写した行**で結果を書く（ゲートは写しがあるかだけを見る）。`local:` の後は短く書く（例: `local: EditMode のテスト（全件）`）。シェルの記号（`;`・`|`・`&&` など）は使えない。

```gate-accept
dotnet test --project shared/Uta.Shared.Domain.Tests
dotnet test --project server/Uta.Server.Tests
python3 -I .claude/skills/linting-wiki/lint_wiki.py
# local: unity recompile
```

### 0.2 変更してよい範囲

フォルダやファイルの glob（`**` はフォルダをまたぐ、`*` はまたがない）。この計画のファイルと、0.4 のページは自動で入る。`**` だけは書けない。範囲の外を変える必要が出たら止まる（0.3）。

```gate-scope
shared/Uta.Shared.Domain/<機能>/**
shared/Uta.Shared.Domain.Tests/<機能>/**
```

### 0.3 止まる条件

当てはまったら、マージに進まず人に返す（needs-human。[dev-workflow.md](../wiki/architecture/dev-workflow.md) 4章）。共通の条件に、この計画に固有のものを足す。

```gate-stop
- 仕様・ADR と食い違った、仕様に書いていない挙動を決める必要が出た
- テストを消す・緩める・スキップする、許容値を緩めたくなった
- 変更してよい範囲（0.2）の外を変える必要が出た
- 受け入れ条件（0.1）が、直しても通らない
```

### 0.4 wiki・ADR の更新対象

マージ前に差分があることをゲートが確かめる。更新しないときは `none`（コードを変える計画では使えない）。仕様・ADR を挙げると、その PR は人に返る。

```gate-wiki
uta_docs/wiki/architecture/<ページ>.md
```

## 1. 目的と前提

## 2. 触るファイル

| 操作 | パス | 中身 |
|---|---|---|

## 3. 型とシグネチャ

## 4. タスク

## 5. 動作検証

### 5.1 タスクごとの確かめ方

| タスク | コマンド | 期待する結果 |
|---|---|---|

### 5.2 足すテストケース

### 5.3 受け入れ

0.1 の受け入れ条件と同じものを、全部のタスクが終わった後に回す。

## 6. 未決事項

## 7. 実装メモ
