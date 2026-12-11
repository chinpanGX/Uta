---
title: 開発の流れと自動マージのゲート
status: draft
updated: 2026-12-12
---

# 開発の流れと自動マージのゲート

計画 → 実装 → 検証 → wiki の更新 → マージを、エージェントが人の承認なしで進めるためのルール。**「完了したか」はエージェントが判断せず、GitHub Actions のゲートが機械で判定する**（[ADR 0025](../decisions/0025-agent-automerge-gate.md)）。

人が関わるのは「何を作るか」だけ: ゲームの仕様（`overview/`・`systems/`）と ADR は人が書くか承認する。計画・実装・検証・wiki の更新・マージはエージェントが行う。

このページは開発ルールの正。変えると、ゲートが needs-human を付ける（人が承認する）。

## 1. 流れ

| 段 | する人 | すること | 終わりの判定 |
|---|---|---|---|
| 仕様・ADR | 人（エージェントが案を書いてもよい） | `systems/`・`overview/`・`decisions/` | 人がマージする（needs-human） |
| 計画 | エージェント | [uta-plan](../../../.claude/skills/uta-plan/SKILL.md)。計画（[plans/0000-template.md](../../plans/0000-template.md)）を `ready` にして PR | ゲートと CI が通り、自動マージ |
| 実装・検証・wiki | エージェント | [uta-implement](../../../.claude/skills/uta-implement/SKILL.md)。計画の 0章の受け入れ条件を回し、wiki の更新対象を直して PR | ゲートと CI が通り、自動マージ |

- **計画書なしで実装しない。** 実装の PR は、`main` に入った計画を本文の `計画:` 行で指す。計画がない小さな変更（1 ファイルの修正など。[plans/README.md](../../plans/README.md)「計画を書くとき」）は、計画の 0章と同じ 4 項目を PR 本文に書く
- **受け入れ条件のコマンドを実行してから完了とする。** 結果は PR 本文の「動作検証」に、`local:` の受け入れ条件（Unity）の結果は「ローカル検証」に書く。実行していないもの（手動の確認を頼んだもの、回せる環境がないもの）は「未検証」に書く
- 実装の PR は、受け入れが通ってから [requesting-code-review](../../../.claude/skills/requesting-code-review/SKILL.md) でコードレビューを回し（[ADR 0024](../decisions/0024-verification-first-reviews.md)。`uta-implement` の 6）、指摘を直してから出す。ゲートはコードレビューの有無を見ない
- 計画と実装は別の PR にする。計画を `main` に入れてから実装する（計画の 4 項目を、実装の PR の中で書き換えさせないため）
- **計画の PR**（計画のファイルだけを足す・直す）は、本文に `計画:` の行を書かず、4 項目を本文に書く: 受け入れ条件は wiki の Lint（`python3 -I .claude/skills/linting-wiki/lint_wiki.py`）、範囲は計画のファイル、更新対象は `none`（索引など wiki を直すなら、そのページ）。ゲートは、この PR で `ready` にした計画が 4 項目を持つかも見る

## 2. 計画の 4 項目（必須）

計画の 0章に、決まった名前のコードブロックで書く。ゲートはこのブロックだけを読む。書き方は [plans/0000-template.md](../../plans/0000-template.md)。

| 項目 | ブロック | ゲートがすること |
|---|---|---|
| 受け入れ条件 | ` ```gate-accept ` | 1 行 1 コマンド。CI で回せるもの（`dotnet build`・`dotnet test`・wiki の Lint）を CI が実行し、1 つでも失敗したら不合格。Unity などローカルでしか回せないものは `local:` を付け、PR 本文の「ローカル検証」に結果を書く（ゲートは書いてあるかだけを見る。機械では確かめていない） |
| 変更してよい範囲 | ` ```gate-scope ` | 1 行 1 つの glob（`**` はフォルダをまたぐ、`*` はまたがない）。PR の変更ファイル（名前を変えたものは元の名前も）が、どれかに合わなければ不合格。計画のファイル自身と、wiki の更新対象は自動で範囲に入る。`**` だけの範囲は書けない |
| 止まる条件 | ` ```gate-stop ` | 空でないことだけを見る。当てはまるかはエージェントが判断し、当てはまったら 4章で人に返す |
| wiki・ADR の更新対象 | ` ```gate-wiki ` | 1 行 1 つの `uta_docs/` のパス。どれかに差分がなければ不合格。更新しないときは `none`（`server/`・`shared/`・`client/`・`masterdata/` を変えるのに `none` なら不合格） |

計画が `main` にあるときは、**`main` の版の 4 項目**で判定する。PR の中で計画の 4 項目を変えたら、needs-human を付ける（範囲を広げたくなったら人に返す）。

## 3. ゲート（GitHub Actions）

| チェック | ワークフロー | 中身 |
|---|---|---|
| `build-test` | [ci.yml](../../../.github/workflows/ci.yml)（`pull_request`） | `dotnet build Uta.slnx -warnaserror`、Shared.Domain の単体テスト、サーバーのテスト（結合テストは Testcontainers）、wiki の Lint、ゲートのスクリプトのテスト、計画の受け入れ条件（`tools/gate/run_acceptance.py`） |
| `gate` | [gate.yml](../../../.github/workflows/gate.yml)（`pull_request_target`） | `tools/gate/gate.py`。4 項目があるか、範囲、wiki の差分、人に返す変更、ラベル |

- 両方がルールセットの必須のチェック。両方が成功したら、エージェントが予約した自動マージ（squash）で `main` に入る（5章）
- `gate` は `pull_request_target` なので、ワークフローとスクリプトは常に `main` の版が動く。PR のコードは checkout も実行もしない。`build-test` は PR のコードを実行するので、シークレットを使わず、権限は読み取りだけ
- Unity（`client/`）は CI で回さない（ライセンス）。`unity recompile`・EditMode のテスト・PlayMode のテスト（[ADR 0024](../decisions/0024-verification-first-reviews.md)）を、`local:` の受け入れ条件として書き、ローカルで回す（[ADR 0008](../decisions/0008-shared-domain-and-onion.md) は CI で毎回回さないという意味のまま。[build-ci.md](build-ci.md)）

### 3.1 人に返す変更（needs-human）

次のどれかがあれば、ゲートが PR にラベル `needs-human` を付け、理由をコメントし、不合格にする。**ラベルが付いている間、ゲートは通らない。外すのは人だけ。**

| 何 | パス・中身 |
|---|---|
| ゲームの仕様 | `uta_docs/wiki/overview/**`・`uta_docs/wiki/systems/**` |
| ADR | `uta_docs/wiki/decisions/**` |
| 開発ルール | このページ、`uta_docs/plans/README.md`・`0000-template.md`、`CLAUDE.md`、`.claude/**` |
| ゲート | `.github/**`、`tools/gate/**` |
| 警告・解析・テストの設定 | `.editorconfig`、`Directory.Build.props`、`global.json` |
| テストを緩めた | テストのファイル（`*.Tests/`・`*.Testing/`・`client/uta/Assets/Tests/`）を消した・テストの外へ動かした、`Skip =`・`[Ignore]`・`[Explicit]`・`Assert.Skip` などを足した、テストの属性（`[Fact]`・`[Test]` など）の数が減った |
| 計画の 4 項目を変えた | 実装の PR の中で、`main` にある計画の 4 項目を書き換えた |
| エージェントが止まった | エージェントが自分で `needs-human` を付けた（4章） |

人に返した PR は、人が確かめてマージする（ルールセットのバイパス）。直してほしいときは、人がコメントし、エージェントが直す。

## 4. 止まる条件と人に返す方法

計画の止まる条件か、次のどれかに当たったら、**マージに進まず人に返す**。

- 仕様・ADR と食い違った、仕様に書いていないゲームの挙動を決める必要が出た
- テストを消す・緩める・スキップする、許容値（警告・タイムアウト・期待値）を緩めたくなった
- 変更してよい範囲の外を変える必要が出た
- 受け入れ条件が、直しても通らない（同じタスクで 2 回止まった）
- ゲート・ワークフロー・ルールセット・`.claude/settings.json` を変える必要が出た

人に返す方法:

1. ここまでの作業をコミットして push し、PR を作る（自動マージは予約しない）
2. PR にラベル `needs-human` を付け、どの条件に当たったか・何を決めてほしいかをコメントに書く（`gh api repos/chinpanGX/Uta/issues/<番号>/labels -f "labels[]=needs-human"`。コメントは `.../issues/<番号>/comments -f body=...`）
3. 自動マージを予約していたら取り消す（`gh pr merge --disable-auto`。クラウドでは `gh api -X DELETE repos/chinpanGX/Uta/pulls/<番号>/ccr/auto_merge`）
4. 返答を待つ間、次の作業に進んでよい。前提になるなら積み PR にする（CLAUDE.md「Git」）

## 5. 自動マージ

リポジトリは公開なので、GitHub の自動マージとルールセットを使う（2026-12-08 に確認。非公開の無料プランでは使えないので、そのときはワークフローの最後のジョブで `gh pr merge` する形に変える）。

- **ルールセット（`main`）**: PR を必須（承認 0 件）、必須のチェック `build-test`・`gate`、force push の禁止、ブランチの削除の禁止。バイパスはリポジトリの管理者（オーナー）だけで、PR のマージのときだけ（直接の push はできない）
- **リポジトリの設定**: 自動マージを許可、マージ後にブランチを消す、squash マージ。squash のコミットメッセージは **Pull request title and description**（Settings → General → Pull Requests の「Default commit message」）
- **Actions のポリシー**: 公開リポジトリでは、GitHub が `pull_request_target` で動くワークフローを既定で止める（2026-12-02 から。止められると `gate` は `startup_failure` になり、ジョブが作られない）。`gate.yml` だけを対象に `pull_request_target` を許可するポリシー `allow-gate-pull-request-target`（Enforcement: active、対象: `.github/workflows/gate.yml`、Restrict events: `pull_request_target`）を置く（2026-12-08）。確かめるコマンド: `gh api -H "X-GitHub-Api-Version: 2026-03-10" repos/chinpanGX/Uta/actions/policies`（クラウドのセッションからは読めない）
- **変更の記録**: squash ではブランチのコミットが `main` に残らないので、[ADR 0018](../decisions/0018-change-log-from-git.md) の記録は PR のタイトルと本文が担う。PR 本文の「概要」に、何を変えたかと、決めたこと・理由を書く
- **エージェント**: PR を作ったら、自動マージを予約する。`gh pr merge <番号> --auto --squash`（クラウドでは `gh api -X PUT repos/chinpanGX/Uta/pulls/<番号>/ccr/auto_merge -f merge_method=squash`）。`--admin` は使わない
- 予約の後に CI が落ちたら、原因を直して push する（予約はそのまま残る）。テストを緩めて通さない

## 5.1 フィードバックループ（PR を出した後）

予約で終わらず、ゲートの結果を受け取って回す。手順の正は [uta-ci-loop](../../../.claude/skills/uta-ci-loop/SKILL.md)。

1. **待つ**: クラウドは PR の購読（CI の結果がイベントで届く。ポーリングしない）、ローカルは `gh run watch`
2. **読む**: 失敗したジョブの、失敗したステップのログだけ。`gate` の不合格は、ジョブのサマリーに理由がある
3. **振り分ける**: コードの不具合は実装担当（`uta-implementer`）に直させて push。`gate` の不合格は 4 項目・wiki の差分を直す。不安定に見える失敗は、失敗したジョブを 1 回だけ再実行する。範囲の外・ゲート自体の不具合・受け入れ条件の誤りは人に返す（4章）
4. **上限**: 同じ原因で 2 回直して通らなければ、人に返す
5. **終える**: マージされたら購読をやめ、次の作業は新しいセッションで始める（依頼文をキューに入れる。5.2）

エージェントは新しく作らない（直すのは既存の `uta-implementer`、振り分けは進行役）。

**Stop hook**: `uta-ci-loop` を使っている間、`.claude/hooks/ci-loop-stop.sh` が、エージェントが止まる前に今のブランチの PR を見る。push していないコミットがある、または `build-test`・`gate` が失敗で終わっていて `needs-human` が付いていないときは、1 回だけ止まらせずに続けさせる。CI が走っている途中・PR がない・判定できないときは止まってよい。hook はスキルの frontmatter に登録する（`.claude/settings.json` には登録しない。スキルを使っている間だけ動く）。

## 5.2 計画を続けて実装する（連続実行）

`python -I tools/agent_loop.py` が、キューの依頼文と計画を 1 本ずつ、**新しいセッション**（`claude -p` を自動モードで起動）で回し続ける。

**キュー**: 区切り（CLAUDE.md「セッションの区切り」）に来たセッションは、次の作業の依頼文を `python -I tools/agent_loop.py enqueue <件名>`（依頼文は標準入力）で `.claude/agent-queue/`（git に入れない）に入れる。ループは、キューに依頼文があれば古い順に先に回し、空なら下の「選ぶ計画」に進む。回した依頼文は起動の前に `done/` へ移す（落ちても同じ依頼を繰り返さない）。どのセッションにも、無人であること（質問しない、人の判断が要れば `needs-human` で返す、区切りではキューに入れて終える）を依頼文の後ろに足して渡す。

**計画の実装**: 1 本の中（実装 → PR → 5.1 → マージ）は、起動したセッションが `uta-implement`・`uta-ci-loop` で進める。1 本ごとに新しいセッションにするのは、文脈を持ち越して読み直しのトークンが膨らむのを避けるため（CLAUDE.md「セッションの区切り」）。

**選ぶ計画**: `origin/main` の計画のうち、次をすべて満たすもの。名前（日付）の順で最初の 1 本。

- frontmatter が `auto: true`（連続実行に任せてよい印。付けるのは人。[plans/README.md](../../plans/README.md)）
- `status` が `ready` か `in-progress`（区切って終えた計画の続き）
- `after:` の計画（前提）がすべて `done`
- その計画を指す開いた PR がない（CI の途中、または `needs-human` で人を待っている）

**ブランチの向き先**: 前提が `main` に入った計画だけを選ぶので、いつも `main` から切って `main` へ向ける。積み PR は作らない。前提の PR が `needs-human` で止まっている間は、後続の計画も選ばない。

**止まる**: キューが空で回せる計画もなくなったとき、`--max-runs`（既定 3）に達したとき、コミットしていない変更が手元にあるとき。同じ計画を `--max-attempts`（既定 2）回回しても PR にならなければ、その計画は選ばない。1 本の上限の金額は `--budget-usd` で渡す。`--dry-run` は次に回す計画を表示するだけ。

**待ち続ける**: `--watch` を付けると、回すものがないとき（PR がマージされるのを待っている、手元にコミットしていない変更がある、など）も止まらず、5 分ごとに見直す。PR を人がマージすると、次の計画を自分で拾う。`--max-runs` に達するか、Ctrl+C で止まる。待っている間に手元のチェックアウトで作業するときは、先にループを止める（変更がない状態なら、いつでも次のセッションが始まり、ブランチを切り替える）。

**無人のセッション**: ユーザーに質問できないので、止まる条件（4章）・計画にない設計判断に当たったら、作業を push して PR を作り、`needs-human` を付けて終える。途中で区切るときは、実装メモを更新してブランチを push して終え、次のセッションが実装メモから再開する。各セッションの出力は `.claude/agent-loop-logs/`（git に入れない）に残る。テストは `tools/test_agent_loop.py`。

## 6. 非公開のサブモジュール

いまサブモジュールはない（共通基盤は [ADR 0019](../decisions/0019-foundation-packages.md) で `packages/` の `.nupkg` と git URL に変えた。共通基盤のリポジトリはすべて公開）。非公開のサブモジュールを足すときは、次のようにする（ADR が要る）。

- 対象のリポジトリだけに Contents の読み取りを持つ fine-grained PAT（または GitHub App のトークン）を作り、リポジトリのシークレット（例: `SUBMODULE_TOKEN`）に置く
- `ci.yml` の checkout に `token: ${{ secrets.SUBMODULE_TOKEN }}` を渡す。`persist-credentials: false` のままにし、後のステップ（PR のコード）からトークンを読めないようにする
- フォークからの PR にはシークレットが渡らないので、フォークの PR は `build-test` が落ちる。フォークの PR は人が扱う

## 7. Claude Code の設定

[.claude/settings.json](../../../.claude/settings.json) の `permissions.deny` で、次をエージェントに禁止する。

- `main` への push、force push（`--force`・`-f`・`--force-with-lease`）
- `gh pr merge --admin`（バイパスでのマージ）、ルールセット・ブランチの保護・リポジトリの設定を変える API
- `needs-human` のラベルを外す操作
- `.github/workflows/**`・`tools/gate/**`・`.claude/settings.json` の編集（変えるときは人が行う）

### 7.1 hook

| hook | いつ | すること |
|---|---|---|
| [guard-bash.py](../../../.claude/hooks/guard-bash.py) | Bash の前（PreToolUse） | deny が拾えない形を止める: `main` の上での `git push`、シェル経由で `.github/workflows`・`tools/gate`・`.claude/settings.json` を書き換える操作、`--no-verify`。書き換えの判定は、コマンドを字句に分け、**書き込み先**が守るパスのときだけ止める（下の「書き換えの判定」）。`git push` のときは、手元の差分を `tools/gate/gatelib.py` で判定し、直せば通る不合格（範囲の外・4 項目の不足・wiki の差分の不足など）があれば止める。PR がまだなければ、テストの緩めだけを見る |
| [pr-status.sh](../../../.claude/hooks/pr-status.sh) | セッションの開始（SessionStart） | 開いている PR のうち、CI が落ちた・`needs-human`・CI の途中・自動マージが未予約のものを一覧で出す（[uta-ci-loop](../../../.claude/skills/uta-ci-loop/SKILL.md) で扱う） |
| [ci-loop-stop.sh](../../../.claude/hooks/ci-loop-stop.sh) | 止まる前（Stop） | `uta-ci-loop` の frontmatter に登録。5.1 |

**書き換えの判定**（`guard-bash.py` の `protected_writes`。テストは [test_guard_bash.py](../../../.claude/hooks/test_guard_bash.py)）: 守るパスの文字がコマンドのどこかにあるだけでは止めない。次の書き込み先が守るパス（`cd`・`git -C` の移動先からの相対を含む。グロブ・`{a,b}` は展開して照らす）のときに止める。

- リダイレクトの先（`>`・`>>`・`>|`・`&>`）、`tee` の引数、`dd of=`、`curl -o`・`wget -O`
- インプレースの編集（`sed -i`・`perl -i`・`awk -i inplace`）の対象のファイル、`sed` の `w`
- `rm`・`rmdir`・`truncate`・`chmod`・`ln`・`touch`・`mkdir` などの引数、`mv` の元と先、`cp`・`install`・`rsync` のコピー先（先のディレクトリ＋元の名前も見る）。`rm`・`mv`・`chmod` は守るパスの親（`.github`・`tools`・`.claude`・リポジトリのルート）も止める
- `git checkout`・`git restore`・`git rm`・`git mv` のパス、`git apply`・`git am`・`patch` のパッチの中のパス（パッチはファイルか標準入力から読む）
- `find` の `-delete`・`-exec`（読むだけのコマンドを除く）で、引数に守るパスがあるもの
- インラインのコード（`python -c`・`node -e`・`ruby -e`・`perl -e`・`awk` のプログラム、`python - <<EOF` などヒアドキュメントで渡したスクリプト）: 守るパスが**パスだけの文字列リテラル**（`'.github/workflows/ci.yml'`）として現れ、書き込みの呼び出し（`open(..., 'w')`・`write_text`・`unlink`・`rmtree` など）があるもの。シェルを呼ぶコード（`subprocess`・`os.system` など）は、守るパスの文字があれば止める
- `bash -c`・`sh -c`・`eval`・`bash <<EOF` の中身、コマンド置換（`$(...)`・`` `...` ``。引用していないヒアドキュメントの中も）は、同じ判定を中に当てる

ヒアドキュメントの本文は書き込む中身として扱い、書き込み先として見ない（守るパスの文字を含む文を別のファイルに書くのは通す）。書き込み先が分からないもの（変数を含む書き込み先、分からない `cd` の先からの相対、パイプから読むスクリプトやパッチ、`xargs` の引数、字句に分けられないもの）は、従来の判定（ヒアドキュメントの本文を除いたコマンドに、守るパスの文字と書き込みの記号がそろえば止める）に倒す。シェルの外で走るスクリプトのファイル（`python tools/x.py`）の中は読まない。

**登録**: `guard-bash.py` と `pr-status.sh` は、`.claude/settings.json` の `hooks` に人が足す（エージェントは `settings.json` を編集できない）。既にある `SessionStart`（`cloud-setup.sh`）の配列に `pr-status.sh` の 1 件を足し、`PreToolUse` を新しく足す。`python` が無い環境（`python3` だけ）では `python3` に読み替える。

**Windows（ローカル）**: Python の標準入出力と `subprocess` の既定は cp932 なので、`guard-bash.py` は標準入出力と `git`・`gh` の出力を UTF-8 で読み書きする（cp932 のままだと、日本語を含む差分の読み取りに失敗して push の前のゲートの判定が飛び、止める理由が文字化けする）。`python3` が Microsoft Store の入口（実体がない）のことがあるので、`ci-loop-stop.sh` は `python3` が動かなければ `python` を使う。

```json
{
  "hooks": {
    "SessionStart": [
      { "matcher": "startup|resume", "hooks": [
        { "type": "command", "command": "bash \"$CLAUDE_PROJECT_DIR/.claude/hooks/pr-status.sh\"", "timeout": 60 }
      ] }
    ],
    "PreToolUse": [
      { "matcher": "Bash", "hooks": [
        { "type": "command", "command": "python -I \"$CLAUDE_PROJECT_DIR/.claude/hooks/guard-bash.py\"", "timeout": 90 }
      ] }
    ]
  }
}
```

判定できないとき（`gh` がない、API の失敗）は、どちらの hook も止めない・何も出さない。

## 未決事項

- `client/` の変更でも自動マージしてよいか（いまは `local:` の受け入れ条件と PR 本文の「ローカル検証」で通る。Unity の結果は機械で確かめていない）。Unity の CI が使えるようになったら見直す
- デプロイ（Cloud Run）を CI に入れるか（[repository-layout.md](repository-layout.md) 11.2）
