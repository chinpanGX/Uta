"""受け入れ条件（```gate-accept）のうち、CI で回せるものを回す。ci.yml（pull_request）の build-test から呼ぶ。

PR 本文に「計画: uta_docs/plans/<件名>.md」があれば計画から、なければ PR 本文から 4 項目を読む。
`local:` の行は回さない（ゲートが PR 本文の「ローカル検証」を確かめる）。CI の固定の手順と同じコマンドは飛ばす。
コマンドはシェルを通さずに実行する。1 つでも失敗したら終了コード 1。
"""
from __future__ import annotations

import os
import subprocess
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import gatelib  # noqa: E402

# ci.yml の固定の手順で回したもの（同じものを 2 回回さない）
ALREADY_RUN = {
    ("dotnet", "build", "Uta.slnx"),
    ("dotnet", "test", "--project", "shared/Uta.Shared.Domain.Tests"),
    ("dotnet", "test", "--project", "server/Uta.Server.Tests"),
    ("python3", "-I", ".claude/skills/linting-wiki/lint_wiki.py"),
    ("python", "-I", ".claude/skills/linting-wiki/lint_wiki.py"),
}


def main() -> int:
    root = Path(__file__).resolve().parents[2]
    body = os.environ.get("PR_BODY", "")
    refs = gatelib.plan_ref(body)
    if refs:
        plan = root / refs[0]
        if not plan.exists():
            print(f"計画が見つからない: {refs[0]}（判定は gate が出す）")
            return 1
        lines = gatelib.parse_blocks(plan.read_text(encoding="utf-8")).get("gate-accept", [])
    else:
        lines = gatelib.parse_blocks(body).get("gate-accept", [])
    if not lines:
        print("受け入れ条件（```gate-accept）がない（判定は gate が出す）")
        return 1

    failed = []
    for cmd in gatelib.parse_accept(lines):
        if cmd.local:
            print(f"[local] {cmd.raw}（CI では回さない）")
            continue
        if cmd.error:
            print(f"[不正] {cmd.raw}: {cmd.error}")
            failed.append(cmd.raw)
            continue
        argv = ["python3" if cmd.argv[0] == "python" else cmd.argv[0], *cmd.argv[1:]]
        if tuple(argv) in ALREADY_RUN:
            print(f"[済み] {cmd.raw}（固定の手順で回した）")
            continue
        print(f"::group::{cmd.raw}", flush=True)
        code = subprocess.run(argv, cwd=root).returncode
        print("::endgroup::", flush=True)
        print(f"[{'成功' if code == 0 else '失敗'}] {cmd.raw}（終了コード {code}）")
        if code != 0:
            failed.append(cmd.raw)
    if failed:
        print("失敗した受け入れ条件: " + ", ".join(failed))
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
