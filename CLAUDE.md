# Uta — プロジェクト運用ルール（スキーマ層）

このファイルは、LLM（Claude）がこのリポジトリで作業するときの最上位ルールです。
作業前に必ず `uta_docs/wiki/index.md` を読んでください。詳しいルールは、作業に応じて下のページを読みます。

ルールの置き場所: どの作業でも要るものはこのファイル。フォルダに固有の規約は `.claude/rules/`（`paths:` に合うファイルを読んだときに自動で読まれる）。手順は `.claude/skills/`。クラウドだけのルールは `.claude/hooks/cloud-rules.md`（クラウドのセッション開始時に hook が読ませる）。

## プロジェクト概要

- 名称: Uta（うた）
- 目的: 育成（プロデュース）・ガチャのゲームシステム基礎部分を実装する、技術先行の個人開発プロジェクト（3Dライブは保留: [ADR 0003](uta_docs/wiki/decisions/0003-defer-3d-live.md)）
- 目的（追加）: Unity 7 を早期段階で触る。Unity のバージョンは Unity 7 で確定（2026-10-27。現在 `7000.0.0a12`）。クライアント基盤・サーバー基盤も Unity 7 で試す（[ADR 0006](uta_docs/wiki/decisions/0006-adopt-unity-7-early.md)、accepted）。Unity 7 Preview は 12 月予定
- 対象プラットフォーム: Android / iOS / Windows
- 技術構成: Unity クライアント + ASP.NET Core サーバー（C#、.NET 10）、通信は MagicOnion（gRPC）。サーバーの土台は [architecture/server/server-foundation.md](uta_docs/wiki/architecture/server/server-foundation.md)
- 開発体制: 個人開発

## 作業に応じて読むファイル

| 作業 | 読むファイル |
|---|---|
| 設計・仕様を確認する、未決事項に触れる | `uta_docs/wiki/index.md` → フォルダの `README.md` → 関連ページ（全体は `overview/game-spec.md`、ゲームの仕様は `systems/`、実装設計書は `architecture/`。何の正がどのページかは `architecture/README.md`）。決定は ADR（`decisions/`）が正 |
| 技術選定・方針変更をする | `uta_docs/wiki/decisions/`（既存 ADR を確認。新規は `0000-template.md` を使う） |
| C# のコードを書く | `.claude/rules/csharp.md`・`unity-side-csharp.md`・`client.md`（触るファイルに合うものが自動で読まれる）と `.editorconfig`。型の名前は `uta_docs/wiki/architecture/naming.md` |
| wiki を変更する、コードを変更した後 | 下の「wiki の運用」「実装前のルール」。ページの書式は `.claude/rules/wiki.md` |
| 用語を使う・追加する | `uta_docs/wiki/glossary.md` |
| Unity のコマンド（コンパイル・EditMode / PlayMode のテスト・Prefab の生成・IL2CPP のビルド） | `.claude/skills/running-unity/SKILL.md` |
| コードの変更をレビューに出す（マージ前など） | `.claude/skills/requesting-code-review/SKILL.md`（レイヤーごとのチェックリストは `layers/`、レビュー担当は `.claude/agents/uta-code-reviewer.md`） |
| 計画→実装→検証→マージの流れ、自動マージのゲート、人に返す方法 | `uta_docs/wiki/architecture/dev-workflow.md`（[ADR 0025](uta_docs/wiki/decisions/0025-agent-automerge-gate.md)） |
| PR を出した後、CI（ゲート）の結果を受け取って直す・人に返す | `.claude/skills/uta-ci-loop/SKILL.md`（Stop hook `.claude/hooks/ci-loop-stop.sh` が、CI の失敗が残ったまま止まるのを防ぐ）。Bash の前の `guard-bash.py`（禁止の操作と push の前のゲート）・開始時の `pr-status.sh` は dev-workflow.md 7.1 |
| 実装計画を書く | `.claude/skills/uta-plan/SKILL.md`（ready・PR まで）と `uta_docs/plans/README.md`（計画の書式。[ADR 0024](uta_docs/wiki/decisions/0024-verification-first-reviews.md)） |
| 次の作業・ready の計画を続けて自動で回す（1 本ずつ新しいセッション） | `python -I tools/agent_loop.py`（キューの依頼文 → `auto: true` の計画の順。区切りでは `enqueue` で依頼文を入れる。選び方・向き先・止まる条件は dev-workflow.md 5.2） |
| 計画を実装する、実装を Sonnet に任せる | `.claude/skills/uta-implement/SKILL.md`（タスクの受け渡し・確かめ・ズレの反映・done まで。実装担当は `.claude/agents/uta-implementer.md`） |
| 設計書（wiki の仕様ページ・実装計画・raw の設計・ADR の案）をレビューに出す | `.claude/skills/requesting-design-review/SKILL.md`（観点ごとのチェックリストは `lenses/`、レビュー担当の Goldfish は `.claude/agents/uta-goldfish-*.md`） |
| wiki を点検する（Lint）、ページや ADR を足した・消した、マージした後 | `.claude/skills/linting-wiki/SKILL.md`（リンク切れ・目次（README）への登録・frontmatter・ADR の番号をスクリプトで点検） |
| クラウド（Claude Code on the web）で作業する | `.claude/hooks/cloud-rules.md`（クラウドではセッション開始時に読まれる） |
| PR をマージした後、ブランチを片付ける | `.claude/skills/cleaning-up-worktrees/SKILL.md`（`tools/worktree-pool.sh cleanup`。`main` に戻り、マージ済みのブランチを消す） |
| egm（`/egm:egm-*`）を使う | `.claude/skills/uta-elephant/SKILL.md`（置き場所・書式・レビューに渡す文脈の Uta 独自ルール） |

## 常に守ること

- 返答・ドキュメント・コミットメッセージは日本語で書く。
- 勝手に決めない。未決事項や、決定済みの方針（ADR）に反する変更・大きな設計変更は、ユーザーに確認する。
- コードを変更したら、関連する実装設計書（`architecture/`）を同じ変更で更新する。ゲームの挙動が変わったときは仕様（`systems/`）も更新する（手順は「実装前のルール」）。
- 存在しないビルドコマンドやファイルを、あるものとして書かない。
- **.NET SDK / Unity がない環境では、ビルド・テストの結果を推測で「通った」と書かない。** 確認できていないと明記し、ユーザーに実行を依頼する。
- シークレット（接続文字列・鍵・パスワード）をリポジトリに入れない。
- 日本語のファイルを Bash で読むときは、`cut -c` などで行を文字数で切らない（UTF-8 の途中で切れて文字化けし、読み直しになる）。必要な行だけを `sed -n 'N,Mp'` や Read の範囲指定で読む。

## セッションの区切り（コンテキストの節約）

1 回の呼び出しごとに、それまでの会話をすべて読み直す。会話が長いほど、1 回の呼び出しが高くつく（2026-10-31〜11-01 のセッションでは、文脈が 50〜59 万トークンのまま enum の計画を実装し、90 回の呼び出しで約 4,900 万トークンを読み直した）。

- **作業の区切りでは、次の作業を新しいセッションで始める。** 区切りは、PR を作った・マージした、実装計画を `status: done` にした、レビューの判断を反映し終えた、のどれか。Claude は区切りに来たら、続けずに、次の作業の依頼文（ブリーフ）をキューに入れる: `python -I tools/agent_loop.py enqueue <件名>` に標準入力で渡す（ヒアドキュメント）。キューは `python -I tools/agent_loop.py` が古い順に新しいセッションで回す（dev-workflow.md 5.2）。ユーザーには、入れたことと、ループが止まっていれば起動のコマンドを伝える。次の作業がユーザーの判断を待つ（何を作るかが決まっていない）ときは入れない。クラウドでは `start_session` を提案する。引き継ぐことは、wiki・計画・PR に書いてあるものとし、ブリーフには読むファイルのパスを書く
- **実装のセッションは、計画の途中でも区切る**: タスクを 4〜5 個終えたとき、または文脈が 20 万トークンを超えたら、実装メモを更新して、続きを新しいセッションで始める（`uta-implement`。2026-11-02〜11-16 では、トークンの 6 割が進行役の読み直しで、実装のセッションのピークは 45〜58 万トークンだった）
- 同じセッションで続けるときは、ユーザーに `/compact` を頼む
- 会話が長くなってからは、小さい Bash・Read を何回も回さない。読むものはまとめて 1 回で読み、直すものはまとめて 1 回で直す

## IP方針（最重要）

模倣してよいのは**ゲームシステムの構造のみ**（育成ループ、ガチャ、ライブ演出の仕組み）。
キャラクター、名称、楽曲、UI素材、ロゴ、世界観、シナリオは**すべてオリジナル**にする。
既存作品の素材・名称・固有の表現を、コード・ドキュメント・アセットに入れない。
詳細は `uta_docs/wiki/decisions/0001-ip-policy.md`。例外: ゲームシステムの数値（カード・週構成・排出率・強化量など）は参考作品の値を使う（`uta_docs/wiki/decisions/0016-reference-game-values.md`）。作品名は書かない。

## リポジトリ構成

```
uta/
├─ CLAUDE.md
├─ .claude/       # rules/（フォルダごとの規約）・skills/（手順）・agents/（サブエージェント）・hooks/
├─ .editorconfig / .gitattributes / .gitignore  # .editorconfig は client/・server/・shared/ にも置く
├─ packages/      # 共通基盤の .nupkg（ADR 0019。tools/pack-foundation.sh が作る）
├─ masterdata/    # マスタの正本（定義・CSV・設定）。Unity にも shared/ にも入れない（ADR 0007）
├─ uta_docs/      # ドキュメント（Obsidian の vault。.obsidian/ は .gitignore で除外）
│  ├─ raw/        # 変更しない一次資料（調査ログ、観察メモ）
│  ├─ plans/      # 実装計画（どのファイルに何を書くか。書式は plans/README.md）
│  ├─ reviews/    # 設計書レビューの結果（実施日ごとのフォルダ。目次は各フォルダの README.md）
│  └─ wiki/       # LLMが維持する整理済み知識
│     ├─ index.md     # 入口。ページの一覧は各フォルダの README.md
│     ├─ glossary.md
│     ├─ overview/      # ゲーム全体の仕様
│     ├─ systems/       # ゲームの仕様（produce / lesson-card / idol-support / gacha。live は保留）
│     ├─ architecture/  # 実装設計書（共通の編、Shared.Domain の機能ごとの設計）
│     │  ├─ master/     # マスタ設計（定義・生成・配信、システムごとのテーブルと列）
│     │  └─ server/     # サーバーの実装設計（サーバー基盤、ガチャ・強化の処理）
│     └─ decisions/     # ADR
├─ server/        # ASP.NET Core + MagicOnion（Uta.Server・Uta.Server.Tests・compose.yaml）
├─ client/        # Unity 関連（Unity プロジェクトのルートは client/uta/）
└─ shared/        # Uta.Shared.Domain（Shared.Domain）・Uta.Shared.Contracts（サービスIF・DTO）・Uta.Shared.Domain.Testing（テストのカード・IL2CPP の一致の期待値）。マスタ型は置かない（ADR 0007）
```

## wiki の運用（3操作）

1. **Ingest**: 調べたこと・決めたことは、まず `uta_docs/raw/` に置き、`uta_docs/wiki/` に反映する。反映したら、そのフォルダの `README.md`（ページを足した・消したとき）を更新する。変更の記録はコミットメッセージに書く（`log.md` は使わない。[ADR 0018](uta_docs/wiki/decisions/0018-change-log-from-git.md)）。
2. **Query**: 設計・実装の根拠は wiki から引く。wiki に無いことは推測で実装せず、先に wiki へ起こす。
3. **Lint**: 定期的に、矛盾・古い記述・孤立ページ・目次に未登録のページを点検して修正する。機械的に調べられるもの（リンク切れ・目次（README）への登録・frontmatter・ADR の番号）は `linting-wiki` のスクリプトで、矛盾・古い記述は `requesting-design-review` の整合性の観点で見る。

## 自動マージのゲート（エージェントが従う手順）

計画・実装・検証・wiki の更新・マージはエージェントが行い、**完了したかは GitHub Actions のゲート（`build-test`・`gate`）が判定する**。人が関わるのは「何を作るか」（仕様・ADR）だけ。詳しくは [dev-workflow.md](uta_docs/wiki/architecture/dev-workflow.md)（[ADR 0025](uta_docs/wiki/decisions/0025-agent-automerge-gate.md)）。

- **計画書なしで実装しない。** 実装の PR は、`main` に入った計画を本文の `計画: uta_docs/plans/<件名>.md` で指す。計画の 0章の 4 項目（受け入れ条件・変更してよい範囲・止まる条件・wiki・ADR の更新対象）は必須（[0000-template.md](uta_docs/plans/0000-template.md)）。計画が要らない小さな変更は、4 項目を PR 本文に書く
- **受け入れ条件のコマンドを実行し、通ってから完了とする。** 結果（コマンドと件数）を PR 本文の「動作検証」に書く。`local:` の受け入れ条件（Unity）は、ローカルで回して「ローカル検証」に結果を書く（ゲートは書いてあるかだけを見る）。実行していないもの（手動の確認を頼んだもの、回せる環境がないもの）は「未検証」と書き、確かめたとは書かない
- PR を作ったら、自動マージを予約する（`gh pr merge <番号> --auto --squash`。クラウドでは `gh api -X PUT repos/chinpanGX/Uta/pulls/<番号>/ccr/auto_merge -f merge_method=squash`）。**予約で終わらず、`.claude/skills/uta-ci-loop/SKILL.md` でゲートの結果を受け取り、落ちたら直して push し、マージされるか人に返すまで回す**（同じ原因で 2 回直して通らなければ人に返す）
- **止まる条件に当たったら、マージせず人に返す**: PR にラベル `needs-human` を付けて理由をコメントし、自動マージを予約しない（dev-workflow.md 4章）。仕様・ADR・開発ルール・ゲートを変える PR は、ゲートが `needs-human` を付ける
- 判定を通すために、テストを消す・緩める・スキップする、許容値を緩める、ゲート・ワークフロー・ルールセットを弱めることはしない。`needs-human` を外さない。`main` に直接 push しない、force push しない、`--admin` でマージしない

## 実装前のルール（ドキュメント駆動）

**設計は厚く書き、実装は Sonnet のサブエージェントに任せる。設計書は 3 段に分け、詳細は実装設計書の段階で決める。品質は、実装計画で決めた動作検証で担保する**（[ADR 0024](uta_docs/wiki/decisions/0024-verification-first-reviews.md)。ADR 0017 を置き換え）。判断は設計書と実装計画に寄せ、実装担当に設計判断を残さない。設計の批評のレビューはしない。

| 段 | 置き場 | 書くこと | レビュー |
|---|---|---|---|
| ゲームの仕様 | `wiki/systems/`・`wiki/overview/` | 何が起きるか（ルール・値・局面の遷移・実行要件）。実装設計書の一次情報。ゲームの仕様が変わるときだけ変える | 整合性の観点だけ |
| 実装設計書 | `wiki/architecture/` | どう作るか（層・型・RPC・DTO・テーブル・処理の手順・乱数・状態）。仕様の節にリンクする | 整合性・実装可能性。詳細はここで決める。ページ全体は 2 回まで |
| 実装計画 | `uta_docs/plans/` | どのファイルに何を書くか（シグネチャ・DDL・手順）と、**動作検証**（タスクごとのコマンドと期待する結果、受け入れ） | 整合性・実装可能性。実装可能性（Sonnet）が「質問せずに書ける」と判定するまで |

1. ゲームの仕様（`systems/`・`overview/`）を書く、または更新する
2. 実装設計書（`architecture/`）を書く、または更新する。何の正がどのページかは `architecture/README.md`
3. 技術選定や方針変更は ADR を追加する（既存 ADR は書き換えず、Superseded にして新規ADRを作る）
4. 実装計画を `uta_docs/plans/` に書く（書式と、計画が要る変更は `uta_docs/plans/README.md`）。動作検証（5章）もここで決める: タスクごとに実行するコマンドと期待する結果、全部終えた後の受け入れ。client の画面・遷移・通信は PlayMode のテストで確かめる（基盤ができるまでは「未確認」と書く）。レビューへの対応は本文を直接直し、「読み替え」の節を足さない。**計画は計画用のブランチ（`claude/plan-<件名>`）に `draft` で書き、`ready` にしたら `main` 向けの PR にする。マージ後に、各計画を 1 本ずつ実装する**（流れは plans/README.md の「計画のブランチと PR」）
5. 実装設計書と実装計画を `requesting-design-review` でレビューに出す（上の表の回し方）。実装計画は、実装可能性の観点が「質問せずに書ける」と判定するまで直し、`status: ready` にする
6. 計画のタスクごとに、実装担当 `uta-implementer`（Sonnet）に実装させる（`uta-implement` スキル）。実装担当は、計画の全文ではなく担当のタスクと参照する節だけを読み、タスクの動作検証を回して結果を報告する。進行役も回し直してからコミットする。計画にない設計判断に出会ったら止まって報告する。計画を直してから続ける
7. 計画の受け入れ（動作検証）を回し、**通ってから** `requesting-code-review` でコードレビューに出す（レビュー担当は Opus・medium。動作検証で見つからないものを見る）
8. 実装結果と設計書のズレを wiki に反映し（実装設計書を直す。ゲームの挙動が変わったときだけ仕様も直す）、計画を `status: done` にする
9. コミットメッセージに、何を変えたかと決めたこと・理由を書く（変更の記録は `git log` から引く。[ADR 0018](uta_docs/wiki/decisions/0018-change-log-from-git.md)）

仕様・実装設計書・実装計画を書くのはメインのセッション（Opus または Fable）。計画が要らない小さな変更（1 ファイルの修正など）は 4〜6 を飛ばしてよい。

## 実装方針

- サーバー権威: 育成の計算結果、ガチャ抽選、所持品の更新はすべてサーバーで行う。結果の確定は常にサーバー。
- クライアントは表示と入力に加え、Shared.Domain（`shared/Uta.Shared.Domain`）で**使用可否の判定と予測の表示**まで行う。**シードは持たない**（[ADR 0008](uta_docs/wiki/decisions/0008-shared-domain-and-onion.md)）。
- Shared の型は `shared/` に置く。Unity / サーバー双方から参照する。マスタ型は `masterdata/` の定義から各側へ生成する（[ADR 0007](uta_docs/wiki/decisions/0007-masterdata-with-addons.md)）。
- 層の構成と依存ルールは [architecture/repository-layout.md](uta_docs/wiki/architecture/repository-layout.md)。クライアントはオニオンアーキテクチャ（uGUI + UnityScreenNavigator・VContainer・UniTask。[ADR 0009](uta_docs/wiki/decisions/0009-client-stack.md)）。DB は PostgreSQL（[ADR 0010](uta_docs/wiki/decisions/0010-database.md)）、マイグレーションは DbUp（[ADR 0012](uta_docs/wiki/decisions/0012-migration-dbup.md)）。デプロイ先は Google Cloud の Cloud Run + Cloud SQL（[ADR 0011](uta_docs/wiki/decisions/0011-deploy-google-cloud.md)）。
- マスタの列の型は `int` / `long` / `string` / `bool` / enum のみ。Shared.Domain では `float` / `double` を使わない。
- ID はマスタが `int`、サーバーが発行するものは ULID。時刻はサーバーが正で JST 固定、日付の更新は 12 時。乱数は `xoshiro256**`。強制アップデートは実装しない（[repository-layout.md](uta_docs/wiki/architecture/repository-layout.md) 10章）。
- iOS（IL2CPP / AOT）制約を常に考慮する。リフレクション依存を避け、Source Generator / 事前生成を優先する。
- モバイル実機ビルドを早期・継続的に通す。

## C# コーディング規約

`.claude/rules/` に置く（`csharp.md` は全 `.cs`、`unity-side-csharp.md` は `client/`・`shared/`・`masterdata/` の `.cs`（値が変わる static を持たない）、`client.md` は `client/`（ZLinq））。正は `.editorconfig`。

## Git

- 改行は LF 固定（`.gitattributes`）。`.bat` / `.cmd` のみ CRLF。Unity の `.meta` などは `.claude/rules/client.md`
- **GitHub の操作（PR・Issue・API）は `gh` コマンドを使う**（2026-11-01 に確定）。GitHub の MCP は使わない
- **作業を始める前に main を最新にする**: `main` のチェックアウトなら `git switch main` → `git pull --ff-only origin main` のあとにブランチを切る。未コミットの変更があって切り替えられないときは、変更を消さず、ユーザーに確認する
- **作業が完了したら、必ず PR を作り、自動マージを予約するところまで行う**: コミット → push → PR の作成 → 自動マージの予約まで、ユーザーに確認を取らずに行う。PR の本文に、確認できていないことを書く。マージはゲートが通ったときに GitHub が行う（上の「自動マージのゲート」）。`needs-human` の PR はユーザーがマージする
- **前提のタスク（未マージの PR）がある作業は、積み PR にする**: 前提のブランチから新しいブランチを切り（`git switch -c <新ブランチ> <前提ブランチ>`）、PR の base も前提のブランチにする（`gh pr create --base <前提ブランチ>`）。PR の本文に前提の PR を書く。前提の PR を先に main へマージしていき、後続の PR は base を main にリターゲットする（`gh pr edit --base main`）。前提の PR がマージされてブランチが消えると、GitHub が後続の PR の base を main に付け替える（付け替わらなければ `gh api -X PATCH repos/chinpanGX/Uta/pulls/<番号> -f base=main`）。ゲートは main 向けの PR だけで動くので、自動マージは付け替えの後に予約する。前提がない作業は main（または指定の base）に向ける
- コミットメッセージは日本語。変更の記録を兼ねるので、1 行目に何を変えたか、本文に決めたこと・理由を書く（[ADR 0018](uta_docs/wiki/decisions/0018-change-log-from-git.md)）。
- 履歴は `git log -- uta_docs/wiki` などで引く
- 共通基盤（`VolTech-MagicOnion`・`MasterMemoryAddons`・`Supplement`・`UnityScreenNavigator`）は別リポジトリのまま、サーバーは `packages/` の NuGet パッケージ、Unity は git URL で参照する（[ADR 0019](uta_docs/wiki/decisions/0019-foundation-packages.md)）。サブモジュールは使わない。開発は別の clone で行う
  - 共通基盤は Uta の開発を通して整え、別のアプリでも使える形でリリースする。Uta 固有のものを共通基盤に入れない。固定はコミット（タグを待たない）。ルールは [repository-layout.md](uta_docs/wiki/architecture/repository-layout.md) 3.1
  - 固定の更新: 共通基盤を push → `tools/pack-foundation.sh <VolTech-MagicOnion|MasterMemoryAddons> <コミット>` → Unity で `unity command package resolve` → commit。`Supplement`・`UnityScreenNavigator` は `client/uta/Packages/manifest.json` のコミットだけを上げる
- **作業は worktree を使わず、メインのチェックアウト（`C:/Work/Uta`）で 1 本ずつ直列に進める**（2026-12-08 に決定。並行しないので、Unity の Library もメインのチェックアウトの 1 つで足りる）。ブランチは上の「main を最新にする」のあとに `git switch -c <新ブランチ>`（前提があれば `<前提ブランチ>` から）で切る。新しい worktree（`../Uta-wt/<番号>`・`.claude/worktrees/`）は作らない
  - 次の作業は、今のブランチの PR を作ってから始める。PR のマージを待たずに次へ進むときは、前提に当たるなら積み PR にする
  - 例外: Windows・Android の IL2CPP のバッチモードのビルドは、Editor と競合するのでビルド用の worktree で回す（[build-ci.md](uta_docs/wiki/architecture/build-ci.md) 1章）

## ビルド・テスト・実行

Unity（`client/`）のコマンドは `.claude/skills/running-unity/SKILL.md`。

- `shared/Uta.Shared.Domain` のビルド: `dotnet build shared/Uta.Shared.Domain`
- `shared/Uta.Shared.Domain` の単体テスト: `dotnet test --project shared/Uta.Shared.Domain.Tests`（.NET 10 SDK。実行方式はルートの `global.json` で Microsoft.Testing.Platform を指定）
- サーバー・shared 全体のビルド: `dotnet build Uta.slnx`（警告 0・エラー 0）
- サーバーのテスト: `dotnet test --project server/Uta.Server.Tests`（アーキテクチャテストと結合テスト。結合テストは Docker が要る: Testcontainers が PostgreSQL を起動する）
- ローカルのサーバー: `docker compose --env-file server/.env -f server/compose.yaml up -d --wait`（`server/.env` は `.env.example` を写して `POSTGRES_PASSWORD` を書く）→ `dotnet user-secrets set "ConnectionStrings:Default" "<接続文字列>" --project server/Uta.Server` → `dotnet run --project server/Uta.Server -- migrate`（マイグレーション）→ `dotnet run --project server/Uta.Server`（`http://localhost:5000`）
- 共通基盤の固定を上げる: `tools/pack-foundation.sh <VolTech-MagicOnion|MasterMemoryAddons> <コミット>`（`.nupkg` を作り、版と `manifest.json` を揃える）
- マスタの生成（`masterdata/`。生成物は手で直さない。CSV か定義を変えたときだけ実行する）: `powershell -NoProfile -File masterdata/gen.ps1 code-gen`（定義から生成ソース）、`... master-gen`（CSV の検証とバイナリの生成。省略時）、`... check`（検証だけ。何も書かない）。実行ポリシーで読めないときは `-ExecutionPolicy Bypass` を足す
- wiki の点検（Lint）: `python -I .claude/skills/linting-wiki/lint_wiki.py`（Python 3。エラーがあれば終了コード 1）

## 用語集

用語は `uta_docs/wiki/glossary.md` に集約する。
