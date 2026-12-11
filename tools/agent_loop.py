"""計画を 1 本ずつ、新しい Claude Code のセッション（claude -p）で実装し続ける（dev-workflow.md 5.2）。

使い方: python -I tools/agent_loop.py [--watch] [--max-runs N] [--budget-usd X] [--dry-run]
       python -I tools/agent_loop.py enqueue <件名> < 依頼文   （区切りで、次のセッションの依頼文をキューに入れる）

- 先にキュー（.claude/agent-queue/。git に入れない）の依頼文を、古い順に 1 つずつ新しいセッションで回す
- 選ぶ計画: origin/main の uta_docs/plans/ のうち、frontmatter が `auto: true` で、`status` が ready か
  in-progress、`after:` の計画がすべて done、その計画を指す開いた PR がないもの。名前（日付）の順で最初の 1 本
- 1 本ごとに `claude -p "/uta-implement <計画>"` を自動モードで起動し、終わるのを待つ。PR の作成・CI・マージまで
  （uta-implement・uta-ci-loop）はそのセッションが行う
- 選べる計画がなくなる、--max-runs に達する、同じ計画を --max-attempts 回回しても PR にならないときに止まる
- --watch では、回すものがなくても止まらずに待つ（止めるのは Ctrl+C。--max-runs に達したら止まる）
"""
from __future__ import annotations

import argparse
import datetime
import json
import re
import shutil
import subprocess
import sys
import time
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
PLANS = "uta_docs/plans"
REPO = "chinpanGX/Uta"
UTF8 = {"encoding": "utf-8", "errors": "replace"}  # Windows の既定（cp932）で日本語の出力を読み損ねない
QUEUE = ROOT / ".claude" / "agent-queue"
LOGS = ROOT / ".claude" / "agent-loop-logs"
WATCH_SECONDS = 300

UNATTENDED = """このセッションは tools/agent_loop.py が起動した無人のもの（dev-workflow.md 5.2）。
- ユーザーには質問できない（AskUserQuestion は使わない）。止まる条件・計画にない設計判断・ユーザーの確認が要ることに当たったら、作業をコミットして push し、PR を作って needs-human を付け、理由をコメントして終える（uta-ci-loop の 5）
- 区切り（CLAUDE.md「セッションの区切り」）に来たら、続きの依頼文を `python -I tools/agent_loop.py enqueue <件名>` でキューに入れて終える。次のセッションはこのスクリプトが起動する
"""

PLAN_PROMPT = """/uta-implement {plan}

この計画を実装し、PR の作成・自動マージの予約・uta-ci-loop まで進める。途中で区切るときは、実装メモを更新し、コミットしてブランチを push して終える（キューには入れない。続きはこのスクリプトが計画から拾い、実装メモにあるブランチから再開する）。
"""


def git(*args: str) -> str:
    r = subprocess.run(["git", *args], cwd=ROOT, capture_output=True, text=True, **UTF8)
    if r.returncode != 0:
        raise RuntimeError(f"git {' '.join(args)}: {r.stderr.strip()}")
    return r.stdout


def read_meta(text: str) -> dict[str, str]:
    """frontmatter の `key: value` を読む（入れ子は読まない）。"""
    lines = text.split("\n")
    if not lines or lines[0].strip() != "---":
        return {}
    meta = {}
    for line in lines[1:]:
        if line.strip() == "---":
            break
        if ":" in line:
            k, v = line.split(":", 1)
            meta[k.strip()] = v.strip()
    return meta


def after_list(meta: dict[str, str]) -> list[str]:
    return [a.strip() for a in meta.get("after", "").split(",") if a.strip()]


def pick(plans: dict[str, dict[str, str]], open_refs: set[str], tried: dict[str, int], max_attempts: int):
    """次に回す計画の名前と、選ばなかった auto の計画の理由（名前 → 理由）を返す。"""
    skipped = {}
    for name in sorted(plans):
        meta = plans[name]
        if meta.get("auto", "").lower() != "true":
            continue
        status = meta.get("status", "")
        if status not in ("ready", "in-progress"):
            if status != "done":
                skipped[name] = f"status が {status}"
            continue
        # shortcut: 前提が main に入るまで待つ（積み PR は作らない）。前提が needs-human で止まる間は後続も止まる
        waiting = [a for a in after_list(meta) if plans.get(a, {}).get("status") != "done"]
        if waiting:
            skipped[name] = f"前提が done でない: {', '.join(waiting)}"
        elif name in open_refs:
            skipped[name] = "開いた PR がある（CI の途中か needs-human）"
        elif tried.get(name, 0) >= max_attempts:
            skipped[name] = f"{max_attempts} 回回して PR にならなかった"
        else:
            return name, skipped
    return None, skipped


def main_plans() -> dict[str, dict[str, str]]:
    git("fetch", "-q", "origin", "main")
    names = [Path(p).name for p in git("ls-tree", "--name-only", "origin/main", f"{PLANS}/").split()]
    return {n: read_meta(git("show", f"origin/main:{PLANS}/{n}")) for n in names
            if n.endswith(".md") and n[:4].isdigit()}


def open_pr_refs() -> set[str]:
    r = subprocess.run(["gh", "pr", "list", "--repo", REPO, "--state", "open", "--limit", "100", "--json", "body"],
                       cwd=ROOT, capture_output=True, text=True, **UTF8)
    if r.returncode != 0:
        raise RuntimeError(f"gh pr list: {r.stderr.strip()}")
    bodies = " ".join(pr["body"] or "" for pr in json.loads(r.stdout))
    return set(re.findall(rf"{PLANS}/(\d{{4}}-\d{{2}}-\d{{2}}-[a-z0-9-]+\.md)", bodies))


def enqueue(queue: Path, name: str, brief: str) -> Path:
    if not re.fullmatch(r"[a-z0-9-]+", name) or not brief.strip():
        raise ValueError("件名は英小文字・数字・ハイフン、依頼文は空でないこと")
    queue.mkdir(parents=True, exist_ok=True)
    path = queue / f"{datetime.datetime.now():%Y%m%d-%H%M%S}-{name}.md"
    path.write_text(brief, encoding="utf-8")
    return path


def next_brief(queue: Path) -> Path | None:
    briefs = sorted(queue.glob("*.md")) if queue.exists() else []
    return briefs[0] if briefs else None


def find_work(tried: dict[str, int], max_attempts: int) -> tuple[Path | None, str | None, str]:
    """次に回すもの（キューの依頼文か計画の名前）と、回せない理由を返す。"""
    if git("status", "--porcelain", "--untracked-files=no").strip():
        return None, None, "コミットしていない変更がある（消さずに人が確かめる）"
    brief = next_brief(QUEUE)
    if brief is not None:
        return brief, None, ""
    plan, skipped = pick(main_plans(), open_pr_refs(), tried, max_attempts)
    why = [f"選ばない: {name}（{reason}）" for name, reason in skipped.items()]
    why.append("キューが空で、回せる計画がない（auto: true の ready の計画がない、または前提・PR 待ち）")
    return None, plan, "" if plan else "\n".join(why)


def run_session(label: str, prompt: str, budget: float | None, log_dir: Path) -> None:
    claude = shutil.which("claude")
    if not claude:
        raise RuntimeError("claude コマンドが見つからない")
    cmd = [claude, "-p", prompt + "\n" + UNATTENDED, "--permission-mode", "auto", "--output-format", "json"]
    if budget is not None:
        cmd += ["--max-budget-usd", str(budget)]
    log_dir.mkdir(parents=True, exist_ok=True)
    log = log_dir / f"{datetime.datetime.now():%Y%m%d-%H%M%S}-{label}.json"
    print(f"[agent-loop] 開始: {label}（ログ: {log}）", flush=True)
    r = subprocess.run(cmd, cwd=ROOT, capture_output=True, text=True, **UTF8)
    log.write_text(r.stdout + ("\n--- stderr ---\n" + r.stderr if r.stderr else ""), encoding="utf-8")
    try:
        out = json.loads(r.stdout)
        print(f"[agent-loop] 終了: {label} cost=${out.get('total_cost_usd', '?')}\n{out.get('result', '')}", flush=True)
    except ValueError:
        print(f"[agent-loop] 終了: {label}（終了コード {r.returncode}。結果を読めなかった。ログを見る）", flush=True)


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    ap.add_argument("command", nargs="?", choices=["run", "enqueue"], default="run")
    ap.add_argument("name", nargs="?", help="enqueue の件名（英小文字・数字・ハイフン）。依頼文は標準入力から")
    ap.add_argument("--max-runs", type=int, default=3, help="起動するセッションの上限（既定 3）")
    ap.add_argument("--max-attempts", type=int, default=2, help="同じ計画を回す上限（既定 2）")
    ap.add_argument("--budget-usd", type=float, help="1 セッションの上限（claude -p --max-budget-usd）")
    ap.add_argument("--watch", action="store_true", help=f"回すものがないとき、止まらずに {WATCH_SECONDS} 秒ごとに見直す")
    ap.add_argument("--dry-run", action="store_true", help="選ぶ計画を表示するだけ")
    args = ap.parse_args()
    for stream in (sys.stdin, sys.stdout, sys.stderr):
        stream.reconfigure(encoding="utf-8", errors="replace")
    if args.command == "enqueue":
        print(f"[agent-loop] キューに入れた: {enqueue(QUEUE, args.name or '', sys.stdin.read())}")
        return 0

    tried: dict[str, int] = {}
    runs, waiting = 0, ""
    while runs < args.max_runs:
        try:
            brief, plan, why = find_work(tried, args.max_attempts)
        except RuntimeError as e:  # git・gh の一時的な失敗（通信など）。待っている間は落とさない
            if not args.watch:
                raise
            brief, plan, why = None, None, str(e)
        if why:
            if args.dry_run or not args.watch:
                print(f"[agent-loop] 止まる: {why}")
                return 1 if why.startswith("コミットしていない") else 0
            if why != waiting:
                print(f"[agent-loop] 待つ: {why}", flush=True)
            waiting = why
            time.sleep(WATCH_SECONDS)
            continue
        if args.dry_run:
            print(f"[agent-loop] 次に回す: {f'キューの {brief.name}' if brief else plan}")
            return 0
        runs, waiting = runs + 1, ""
        if brief is not None:
            text = brief.read_text(encoding="utf-8")
            (QUEUE / "done").mkdir(exist_ok=True)
            brief.replace(QUEUE / "done" / brief.name)  # 起動の前に移す（落ちても同じ依頼を繰り返さない）
            run_session(brief.stem, text, args.budget_usd, LOGS)
        else:
            tried[plan] = tried.get(plan, 0) + 1
            run_session(plan, PLAN_PROMPT.format(plan=f"{PLANS}/{plan}"), args.budget_usd, LOGS)
    print(f"[agent-loop] 止まる: --max-runs（{args.max_runs}）に達した")
    return 0


if __name__ == "__main__":
    sys.exit(main())
