#!/usr/bin/env bash
# uta-ci-loop の Stop hook。エージェントが止まろうとしたとき、今のブランチの PR を見て、
# 直すべきものが残っていれば止まらせない（{"decision":"block"} を返す）。
#
# 止まらせないのは次の 2 つだけ:
#   - push していないコミットがある（PR の head とローカルの HEAD が違う）
#   - PR の CI（build-test・gate）が失敗で終わっていて、needs-human が付いていない
# CI が走っている途中は止まってよい（クラウドでは PR の購読がイベントで起こす。uta-ci-loop の 2）。
# 判定できないとき（gh がない、PR がない、API の失敗）は何もしない。無限に止めないよう、
# stop_hook_active が true のとき（この hook で 1 回止めた後）は止める。
set -uo pipefail

REPO="chinpanGX/Uta"
input="$(cat)"
case "$input" in *'"stop_hook_active":true'*|*'"stop_hook_active": true'*) exit 0 ;; esac

command -v gh >/dev/null 2>&1 || exit 0
cd "${CLAUDE_PROJECT_DIR:-.}" 2>/dev/null || exit 0
branch="$(git rev-parse --abbrev-ref HEAD 2>/dev/null)" || exit 0
[ -n "$branch" ] && [ "$branch" != "HEAD" ] && [ "$branch" != "main" ] || exit 0

pr="$(gh api "repos/$REPO/pulls?state=open&head=${REPO%%/*}:$branch" \
  --jq '.[0] | select(.) | [.number, .head.sha, ([.labels[].name] | index("needs-human") != null)] | @tsv' 2>/dev/null)" || exit 0
[ -n "$pr" ] || exit 0
IFS=$'\t' read -r number head_sha needs_human <<<"$pr"
[ "$needs_human" = "true" ] && exit 0

# Windows の python3 は Microsoft Store の入口（実体がなく、終了コード 49）のことがあるので、動くものを選ぶ
py=python3; "$py" -c '' 2>/dev/null || py=python
block() {
  printf '{"decision":"block","reason":%s}\n' "$(printf '%s' "$1" | "$py" -I -c 'import json,sys; sys.stdin.reconfigure(encoding="utf-8"); print(json.dumps(sys.stdin.read()))')"
  exit 0
}

local_sha="$(git rev-parse HEAD 2>/dev/null)"
if [ -n "$local_sha" ] && [ "$local_sha" != "$head_sha" ] && ! git merge-base --is-ancestor "$local_sha" "$head_sha" 2>/dev/null; then
  block "PR #$number に push していないコミットがある。push してから CI を待つ（uta-ci-loop の 1）。人に返すなら needs-human を付ける。"
fi

failed="$(gh api "repos/$REPO/commits/$head_sha/check-runs?per_page=100" \
  --jq '[.check_runs[] | select(.name == "build-test" or .name == "gate")
         | select(.status == "completed" and (.conclusion | IN("failure", "timed_out", "cancelled", "action_required")))
         | .name] | unique | join(", ")' 2>/dev/null)" || exit 0
if [ -n "$failed" ]; then
  block "PR #$number の CI が失敗している（$failed）。uta-ci-loop の 3〜4 で原因を読んで直すか、止まる条件に当たるなら needs-human を付けて人に返す。"
fi
exit 0
