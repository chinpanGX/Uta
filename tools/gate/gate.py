"""自動マージの判定（ゲート）。GitHub Actions の gate.yml（pull_request_target）から呼ぶ。

PR のコードは実行しない。PR の本文・ラベル・変更ファイル・計画の中身を GitHub の REST API で読み、
gatelib.evaluate で判定する。人に返す理由があれば needs-human を付ける。通らなければ終了コード 1。

ローカルで試す: GITHUB_TOKEN=... python3 -I tools/gate/gate.py --repo chinpanGX/Uta --pr 123 --dry-run
"""
from __future__ import annotations

import argparse
import json
import os
import sys
import urllib.error
import urllib.parse
import urllib.request
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import gatelib  # noqa: E402

API = os.environ.get("GITHUB_API_URL", "https://api.github.com")


def request(method: str, path: str, token: str, body=None, accept="application/vnd.github+json"):
    data = json.dumps(body).encode() if body is not None else None
    req = urllib.request.Request(API + path, data=data, method=method)
    req.add_header("Accept", accept)
    req.add_header("X-GitHub-Api-Version", "2022-11-28")
    req.add_header("User-Agent", "uta-gate")
    if token:
        req.add_header("Authorization", f"Bearer {token}")
    if data is not None:
        req.add_header("Content-Type", "application/json")
    with urllib.request.urlopen(req, timeout=60) as res:
        return res.read()


def read_file(repo: str, path: str, ref: str, token: str):
    url = f"/repos/{repo}/contents/{urllib.parse.quote(path)}?ref={urllib.parse.quote(ref)}"
    try:
        return request("GET", url, token, accept="application/vnd.github.raw").decode("utf-8")
    except urllib.error.HTTPError as e:
        if e.code == 404:
            return None
        raise


def list_files(repo: str, number: int, token: str) -> list[gatelib.ChangedFile]:
    files, page = [], 1
    while True:
        raw = json.loads(request("GET", f"/repos/{repo}/pulls/{number}/files?per_page=100&page={page}", token))
        for f in raw:
            files.append(gatelib.ChangedFile(
                filename=f["filename"], status=f["status"],
                patch=f.get("patch", ""), previous_filename=f.get("previous_filename", "")))
        if len(raw) < 100:
            return files
        page += 1
        if page > 30:  # API の上限（3000 ファイル）
            raise SystemExit("変更ファイルが多すぎて読み切れない")


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--repo")
    ap.add_argument("--pr", type=int)
    ap.add_argument("--dry-run", action="store_true", help="ラベルを付けない")
    args = ap.parse_args()
    token = os.environ.get("GH_TOKEN") or os.environ.get("GITHUB_TOKEN", "")

    if args.pr:
        repo = args.repo or os.environ["GITHUB_REPOSITORY"]
        pr = json.loads(request("GET", f"/repos/{repo}/pulls/{args.pr}", token))
    else:
        event = json.loads(Path(os.environ["GITHUB_EVENT_PATH"]).read_text(encoding="utf-8"))
        pr = event["pull_request"]
        repo = os.environ["GITHUB_REPOSITORY"]
        # 本文とラベルは、イベントの後に変わっていることがあるので取り直す
        pr = json.loads(request("GET", f"/repos/{repo}/pulls/{pr['number']}", token))

    number = pr["number"]
    body = pr.get("body") or ""
    labels = [l["name"] for l in pr.get("labels", [])]
    base_sha, head_sha = pr["base"]["sha"], pr["head"]["sha"]
    files = list_files(repo, number, token)

    verdict = gatelib.evaluate(
        body, labels, files,
        read_base=lambda p: read_file(repo, p, base_sha, token),
        read_head=lambda p: read_file(repo, p, head_sha, token),
    )
    report = gatelib.render(verdict)
    print(report)
    summary = os.environ.get("GITHUB_STEP_SUMMARY")
    if summary:
        with open(summary, "a", encoding="utf-8") as fh:
            fh.write(report)

    if verdict.human and gatelib.NEEDS_HUMAN not in labels and not args.dry_run:
        request("POST", f"/repos/{repo}/issues/{number}/labels", token, {"labels": [gatelib.NEEDS_HUMAN]})
        request("POST", f"/repos/{repo}/issues/{number}/comments", token, {"body": report + "\n人の判断が要るので自動マージしません。確かめたら、人がマージしてください（ルールセットのバイパス）。"})
        print(f"ラベル {gatelib.NEEDS_HUMAN} を付けた")

    return 0 if verdict.ok else 1


if __name__ == "__main__":
    sys.exit(main())
