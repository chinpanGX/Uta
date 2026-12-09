# クラウドでの作業（Claude Code on the web）

このファイルは、クラウドのセッションの開始時に `.claude/hooks/cloud-setup.sh` が文脈に入れる（ローカルでは読まれない）。

クラウドのセッションは、**実装計画を書き、レビューを通して `status: ready` にし、PR に出すまで**を担う（CLAUDE.md「実装前のルール」の 1〜5）。Unity を開かないレイヤーは、続けて実装してもよい。

| 作業 | クラウド |
|---|---|
| 仕様・実装設計書・ADR・実装計画を書く、wiki の Lint | できる |
| `requesting-design-review`（Goldfish）、`requesting-code-review` | できる（`.claude/agents/`・`.claude/skills/` はリポジトリから読まれる） |
| `server/`・`shared/` の実装、ビルド、単体テスト | できる |
| 結合テスト、`masterdata/gen.ps1` | 環境しだい（セッション開始時の `[cloud-setup]` の報告で docker・pwsh を見る） |
| `client/` の計画とレビュー | コードは読める。`client/uta/Library/` が無いので、Unity のパッケージのソースは読めない |
| `client/` の実装の確認（コンパイル・Play・実機） | できない。ローカルで行う |
| `/egm:*` | 使えない（`~/.claude` のプラグインは読まれない）。設計書のレビューは egm に頼らない |

- 環境は `.claude/hooks/cloud-setup.sh` が整える（SessionStart。`CLAUDE_CODE_REMOTE=true` のときだけ動く）。入れるものは .NET 10 SDK・PowerShell。結果は `[cloud-setup]` の行で報告される。足りないものがあれば、確かめられなかったと明記して進める
- セッションは新しい clone から始まる。ローカルの未コミット・未 push の変更は届かない。前の作業の続きは、そのブランチを選んで始める
- 固定の worktree（`tools/worktree-pool.sh`）は使わない
- **PR は `gh pr create` で作れない**（GraphQL が拒否される）。Web の画面の Create PR を使うか、`gh api repos/chinpanGX/Uta/pulls -f title=... -f body=... -f head=<ブランチ> -f base=<base>` を使う。`gh pr` のほかのコマンドも同じなので、`gh api` の REST に読み替える。積み PR のルールは同じ
- タグの push とブランチの削除はできない。リリース（`release` スキル）はローカルで行う
- 自動マージの予約は `gh api -X PUT repos/chinpanGX/Uta/pulls/<番号>/ccr/auto_merge -f merge_method=squash`（[dev-workflow.md](../../uta_docs/wiki/architecture/dev-workflow.md) 5章）
- 計画を `ready` にしたら、push して PR を出す。計画に、Unity でしか確かめられない手順をその旨書く（`uta_docs/plans/README.md`）
