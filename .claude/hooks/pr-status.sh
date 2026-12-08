#!/usr/bin/env bash
# SessionStart の hook。開いている PR のうち、対応が要るもの（CI が落ちた・needs-human・CI の途中）を一覧にする。
# 標準出力はセッションの文脈に入る。対応は uta-ci-loop（.claude/skills/uta-ci-loop/SKILL.md）。
# 判定できないとき（gh がない、API の失敗）は何も出さない。登録は .claude/settings.json（dev-workflow.md 7章）。
set -uo pipefail
REPO="chinpanGX/Uta"
command -v gh >/dev/null 2>&1 || exit 0

prs="$(gh api "repos/$REPO/pulls?state=open&per_page=50" \
  --jq '.[] | [.number, .head.sha, .head.ref, ([.labels[].name] | index("needs-human") != null), (.auto_merge != null), .title] | @tsv' 2>/dev/null)" || exit 0
[ -n "$prs" ] || exit 0

lines=()
while IFS=$'\t' read -r number sha ref needs_human auto title; do
  checks="$(gh api "repos/$REPO/commits/$sha/check-runs?per_page=100" \
    --jq '[.check_runs[] | select(.name == "build-test" or .name == "gate")]
          | if any(.status != "completed") then "running"
            elif any(.conclusion != "success" and .conclusion != "skipped" and .conclusion != "neutral") then "failed:" + ([.[] | select(.conclusion != "success") | .name] | unique | join(","))
            elif length == 0 then "none"
            else "ok" end' 2>/dev/null)" || continue
  state=""
  if [ "$needs_human" = "true" ]; then state="needs-human（人の判断待ち）"
  elif [[ "$checks" == failed:* ]]; then state="CI が失敗（${checks#failed:}）"
  elif [ "$checks" = "running" ]; then state="CI の途中"
  elif [ "$checks" = "ok" ] && [ "$auto" = "false" ]; then state="CI は成功、自動マージが未予約"
  fi
  [ -n "$state" ] && lines+=("- #$number $title（$ref）: $state")
done <<<"$prs"

if [ ${#lines[@]} -gt 0 ]; then
  echo "[pr-status] 対応が要る PR（uta-ci-loop で扱う。needs-human は人の返答を待つ）:"
  printf '%s\n' "${lines[@]}"
fi
exit 0
