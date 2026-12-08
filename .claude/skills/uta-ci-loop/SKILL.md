---
name: uta-ci-loop
description: Uta で PR を出した後、GitHub Actions のゲート（build-test・gate）の結果を受け取り、失敗の原因を読んで直す・1 回だけ再実行する・人に返す（needs-human）を振り分け、マージされるまで回す。uta-implement・uta-plan の PR の作成と自動マージの予約の後、「CI を見て」「CI が落ちた」「PR を通して」と言われたとき、CI の結果のイベント（PR の購読）が届いたときに使う。
hooks:
  Stop:
    - hooks:
        - type: command
          command: "bash \"$CLAUDE_PROJECT_DIR/.claude/hooks/ci-loop-stop.sh\""
          timeout: 60
---

# CI のフィードバックループ（Uta 版）

PR を出して自動マージを予約した後、**マージされるか、人に返すまで**を受け持つ。完了の判定はゲート（[dev-workflow.md](../../../uta_docs/wiki/architecture/dev-workflow.md) 3章）がする。このスキルは、ゲートが落としたものを直して、もう一度判定に出す。

**役割**: このセッションは進行役。コードは直さない（直すのは `uta-implementer`）。ログは失敗の行だけを読み、全文を会話に入れない。

**Stop hook**: このスキルを使っている間、[ci-loop-stop.sh](../../hooks/ci-loop-stop.sh) が止まる前に PR を見る。push していないコミットがある、または CI が失敗で終わっていて `needs-human` が付いていないときは、止まらせない（1 回だけ。2 回目は止まれる）。CI が走っている途中は止まってよい。

## 手順

### 1. 出す

- **実装の PR は、出す前にコードレビューを回す**: 受け入れが通ってから [requesting-code-review](../requesting-code-review/SKILL.md) を回す（`uta-implement` の 6 で回していれば足りる）。依頼文の `[PLAN_OR_REQUIREMENTS]` に、計画の `spec` のページと関係する ADR を必ず入れる。レビューが「仕様・ADR と食い違う」と挙げ、実装ではなく仕様の側を直す必要があるなら、止まる条件なので 5 へ（仕様は人が直す）
- コミットを全部 push してから、PR を作り、自動マージを予約する（CLAUDE.md「自動マージのゲート」）。予約はローカルなら `gh pr merge <番号> --auto --squash`、クラウドなら `gh api -X PUT repos/chinpanGX/Uta/pulls/<番号>/ccr/auto_merge -f merge_method=squash`
- PR 本文に、計画の行（または 4 項目）・動作検証・ローカル検証・未検証を書く（[.github/pull_request_template.md](../../../.github/pull_request_template.md)）
- 止まる条件に当たっているなら、予約せずに 5 へ

### 2. 結果を待つ

| 環境 | 待ち方 |
|---|---|
| クラウド | PR を購読する（`subscribe_pr_activity`）。CI の結果はイベントで届くので、**ポーリングも `sleep` もしない**。ターンを終えて待つ |
| ローカル | `gh run list --branch <ブランチ> --limit 3` で走っている run を見つけ、`gh run watch <run-id> --exit-status` で終わるまで待つ |

結果を見る（どちらでも）: `gh api repos/chinpanGX/Uta/commits/<head の SHA>/check-runs --jq '.check_runs[] | {name, status, conclusion}'`。見るのは `build-test` と `gate` の 2 つ。

- 両方成功 → 6 へ（GitHub が自動でマージする）
- どちらかが失敗 → 3 へ
- `needs-human` が付いた（ゲートが付けた） → 5 の 3〜4 だけ行い、人の返答を待つ

### 3. 失敗の原因を読む

ログは失敗したジョブの、失敗したステップだけを読む。

- ローカル: `gh run view <run-id> --log-failed | tail -n 80`
- クラウド（`gh run` が使えないとき）: `gh api repos/chinpanGX/Uta/actions/runs/<run-id>/jobs --jq '.jobs[] | select(.conclusion=="failure") | {id, name, steps: [.steps[] | select(.conclusion=="failure") | .name]}'` でジョブを見つけ、`gh api repos/chinpanGX/Uta/actions/jobs/<job-id>/logs | tail -n 80`
- `gate` の不合格は、ジョブのサマリー（ログの「## ゲートの判定」）に理由が全部書いてある

### 4. 振り分けて直す

| 原因 | すること |
|---|---|
| ビルド・テストの失敗（コードの不具合） | 失敗したテスト名とメッセージを添えて、そのタスクの `uta-implementer` に直させる（`SendMessage`。文脈が要らなければ新しく出す）。進行役が同じテストをローカルで回し直し、通ったらコミットして push する |
| 受け入れ条件の失敗（`計画の受け入れ条件` のステップ） | 上と同じ。受け入れ条件そのものが間違っていると思ったら、直さずに 5 へ（計画の 4 項目は実装の PR で変えない） |
| `gate`: 範囲の外を変えている | 範囲の外の変更が要らないなら戻す。要るなら止まる条件なので 5 へ |
| `gate`: 4 項目がない・書式の誤り・wiki の差分がない | PR 本文の 4 項目を直す、または計画の更新対象の wiki を更新してコミットする |
| `gate`: ローカル検証が書かれていない | `local:` のコマンドをローカルで回し、結果を PR 本文の「ローカル検証」に書く。回せない環境（クラウドで Unity）なら 5 へ |
| 不安定に見える（同じコミットで前は通った、タイムアウト、Docker・ネットワークの失敗） | 失敗したジョブを **1 回だけ**再実行する: `gh api -X POST repos/chinpanGX/Uta/actions/runs/<run-id>/rerun-failed-jobs`。2 回目も落ちたら、コードの不具合として扱う |
| ワークフロー・ゲート自体の不具合に見える | 直さずに 5 へ（ゲートの変更は人が行う） |

- push したら 2 へ戻る。自動マージの予約は残っているので、取り直さない
- **同じ原因で 2 回直して通らなければ、5 へ**（[dev-workflow.md](../../../uta_docs/wiki/architecture/dev-workflow.md) 4章）
- 計画の実装メモに、直したこと・コミットを 1 行足す（実装の PR のとき）

### 5. 人に返す

1. 直しかけの作業があればコミットして push する
2. ラベル `needs-human` を付ける: `gh api repos/chinpanGX/Uta/issues/<番号>/labels -f "labels[]=needs-human"`
3. コメントで、当たった条件・試したこと・決めてほしいことを書く: `gh api repos/chinpanGX/Uta/issues/<番号>/comments -f body=...`（末尾に Claude Code のフッター）
4. 自動マージの予約を取り消す: ローカルは `gh pr merge <番号> --disable-auto`、クラウドは `gh api -X DELETE repos/chinpanGX/Uta/pulls/<番号>/ccr/auto_merge`
5. ユーザーに、PR の番号と決めてほしいことを伝える。返答を待つ間、前提にならない次の作業に進んでよい

### 6. 終える

マージされたら（`gh api repos/chinpanGX/Uta/pulls/<番号> --jq .merged` が `true`）:

1. クラウドなら購読をやめる（`unsubscribe_pr_activity`）
2. 実装の PR なら、計画が `status: done` で `main` に入ったことを確かめる
3. ここが区切り。次の作業は新しいセッションで始めるよう提案する（CLAUDE.md「セッションの区切り」）

## してはいけないこと

- テストを消す・緩める・スキップする、許容値やタイムアウトを延ばして通す
- 計画の 4 項目を実装の PR で書き換えて通す（ゲートが人に返す）
- `needs-human` を外す、`--admin` でマージする、`main` に直接 push する、force push する
- 再実行を 2 回以上して、不安定さで通す
- CI のログの全文を会話に入れる
- クラウドで、CI の結果を `sleep` やループで待つ（購読のイベントを待つ）
