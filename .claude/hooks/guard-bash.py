"""PreToolUse（Bash）の hook。止めるものがあれば終了コード 2 で止め、理由を標準エラーに書く（Claude に返る）。

1. 禁止の操作（dev-workflow.md 7章。settings.json の deny が拾えない形）
   - `main` の上での `git push`（素の `git push` でも `main` に送る）
   - シェル経由でゲートを書き換える（`.github/workflows/`・`tools/gate/`・`.claude/settings.json` への書き込み・消去）
   - `--no-verify`
2. push の前のゲート（`git push` のとき）: 手元の差分を tools/gate/gatelib.py で判定し、直せば通る不合格があれば止める
   （PR がまだなければ、人に返す変更とテストの緩めだけを見る）。判定できないとき（gh がない、API の失敗）は止めない。

登録は .claude/settings.json の hooks.PreToolUse（matcher: Bash）。dev-workflow.md 7章。
"""
from __future__ import annotations

import json
import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
REPO = "chinpanGX/Uta"
PROTECTED = re.compile(r"(\.github/workflows|tools/gate|\.claude/settings\.json)")
WRITE_HINTS = re.compile(
    r"(>|\btee\b|\bsed\s+(-[a-zA-Z]*i|--in-place)|\bperl\s+-[a-zA-Z]*i|\brm\b|\bmv\b|\bcp\b|\btruncate\b|\bdd\b|"
    r"\bgit\s+(checkout|restore|rm|mv|apply|am)\b|\bpatch\b|\binstall\b|\bln\b|\bchmod\b|write_text|open\([^)]*['\"][wa])"
)


def run(*args: str) -> str:
    return subprocess.run(args, cwd=ROOT, capture_output=True, text=True, timeout=60).stdout.strip()


def deny(message: str) -> None:
    print(message, file=sys.stderr)
    sys.exit(2)


def check_forbidden(cmd: str) -> None:
    if re.search(r"--no-verify\b", cmd):
        deny("--no-verify は使わない（確認を飛ばさない。dev-workflow.md 7章）。")
    if re.search(r"\bgit\s+push\b", cmd) and run("git", "rev-parse", "--abbrev-ref", "HEAD") == "main":
        deny("main の上で git push しない（main への直接の push は禁止。dev-workflow.md 5・7章）。ブランチを切ってから push する。")
    scrubbed = re.sub(r"\d?>&\d|\d?>\s*/dev/null", "", cmd)  # 2>/dev/null・2>&1 は書き込みではない
    if PROTECTED.search(scrubbed) and WRITE_HINTS.search(scrubbed):
        deny("シェル経由で .github/workflows・tools/gate・.claude/settings.json を書き換えない（ゲートの変更は人が行う。dev-workflow.md 7章）。"
             "読むだけなら cat・grep・sed -n・git diff・git show を使う。")


def changed_files(gatelib):
    base = "origin/main"
    out = run("git", "diff", "--name-status", "-M", f"{base}...HEAD")
    files = []
    for line in out.splitlines():
        parts = line.split("\t")
        code = parts[0][:1]
        if code == "R":
            files.append(gatelib.ChangedFile(parts[2], "renamed", previous_filename=parts[1]))
        else:
            status = {"A": "added", "D": "removed"}.get(code, "modified")
            files.append(gatelib.ChangedFile(parts[1], status))
    for f in files:
        f.patch = run("git", "diff", "-U0", f"{base}...HEAD", "--", f.filename)
    return files


def show(ref: str, path: str):
    r = subprocess.run(["git", "show", f"{ref}:{path}"], cwd=ROOT, capture_output=True, text=True)
    return r.stdout if r.returncode == 0 else None


def check_gate(cmd: str) -> None:
    if not re.search(r"\bgit\s+push\b", cmd):
        return
    sys.path.insert(0, str(ROOT / "tools" / "gate"))
    import gatelib  # noqa: E402

    branch = run("git", "rev-parse", "--abbrev-ref", "HEAD")
    files = changed_files(gatelib)
    if not files:
        return
    try:
        raw = subprocess.run(
            ["gh", "api", f"repos/{REPO}/pulls?state=open&head={REPO.split('/')[0]}:{branch}"],
            cwd=ROOT, capture_output=True, text=True, timeout=30)
        prs = json.loads(raw.stdout) if raw.returncode == 0 else None
    except (OSError, ValueError, subprocess.TimeoutExpired):
        prs = None
    if prs is None:
        return  # 判定できない
    if not prs:
        v = gatelib.Verdict()
        gatelib.check_tests_weakened(files, v)
        if v.human:
            deny("push の前のゲート: テストを緩める変更がある（止まる条件。人に返す）:\n- " + "\n- ".join(v.human))
        return
    pr = prs[0]
    v = gatelib.evaluate(pr.get("body") or "", [l["name"] for l in pr.get("labels", [])], files,
                         read_base=lambda p: show("origin/main", p), read_head=lambda p: show("HEAD", p))
    if v.errors:
        deny("push の前のゲート: このまま push するとゲート（gate）が落ちる。直してから push する"
             "（範囲の外なら止まる条件。人に返す）:\n- " + "\n- ".join(v.errors))


def main() -> None:
    try:
        data = json.load(sys.stdin)
    except ValueError:
        return
    cmd = (data.get("tool_input") or {}).get("command") or ""
    if not cmd:
        return
    check_forbidden(cmd)
    try:
        check_gate(cmd)
    except SystemExit:
        raise
    except Exception as e:  # 判定できないときは止めない
        print(f"push の前のゲートを回せなかった: {e}", file=sys.stderr)


if __name__ == "__main__":
    main()
