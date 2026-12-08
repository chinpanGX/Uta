"""自動マージの判定（ゲート）の共通部分。

判定の正は uta_docs/wiki/architecture/dev-workflow.md。ここは GitHub に触れない純粋な関数だけを置き、
テスト（test_gatelib.py）で確かめる。GitHub から読む部分は gate.py、受け入れ条件を回す部分は run_acceptance.py。
"""
from __future__ import annotations

import re
import shlex
from dataclasses import dataclass, field

NEEDS_HUMAN = "needs-human"

BLOCK_NAMES = ("gate-accept", "gate-scope", "gate-stop", "gate-wiki")
BLOCK_TITLES = {
    "gate-accept": "受け入れ条件",
    "gate-scope": "変更してよい範囲",
    "gate-stop": "止まる条件",
    "gate-wiki": "wiki・ADR の更新対象",
}

# 人が書くか承認するもの。変更があれば needs-human を付け、自動マージしない。
HUMAN_PATHS = (
    ("uta_docs/wiki/overview/**", "ゲームの仕様"),
    ("uta_docs/wiki/systems/**", "ゲームの仕様"),
    ("uta_docs/wiki/decisions/**", "ADR"),
    ("uta_docs/wiki/architecture/dev-workflow.md", "開発ルール"),
    ("uta_docs/plans/README.md", "計画の書式"),
    ("uta_docs/plans/0000-template.md", "計画のテンプレート"),
    ("CLAUDE.md", "エージェントのルール"),
    (".claude/**", "エージェントのルール・設定"),
    (".github/**", "ワークフロー・ゲート"),
    ("tools/gate/**", "ワークフロー・ゲート"),
    ("**/.editorconfig", "警告・解析の設定"),
    (".editorconfig", "警告・解析の設定"),
    ("**/Directory.Build.props", "警告・解析の設定"),
    ("Directory.Build.props", "警告・解析の設定"),
    ("global.json", "テストの実行方式"),
)

# コードの置き場。ここが変わるのに wiki の更新対象が none なら通さない（CLAUDE.md「常に守ること」）。
CODE_PATHS = ("server/**", "shared/**", "client/**", "masterdata/**")

TEST_PATHS = ("**/*.Tests/**", "**/*.Testing/**", "client/uta/Assets/Tests/**")

# テストの追加行にあったら、テストを緩めたとみなす。
WEAKEN_PATTERNS = (
    (re.compile(r"\bSkip\s*="), "Skip ="),
    (re.compile(r"\[\s*(Ignore|Explicit)\b"), "[Ignore] / [Explicit]"),
    (re.compile(r"\bAssert\.(Skip|Inconclusive|Ignore)\w*\s*\("), "Assert.Skip / Inconclusive / Ignore"),
    (re.compile(r"^\s*#if\s+false\b"), "#if false"),
)
TEST_ATTR = re.compile(r"\[\s*(Fact|Theory|Test|TestCase|UnityTest)\b")

# CI で回してよい受け入れ条件。これ以外は `local:` を付け、PR 本文の「ローカル検証」に結果を書く。
CI_ALLOWED_PREFIXES = (
    ("dotnet", "build"),
    ("dotnet", "test"),
    ("python3", "-I", ".claude/skills/linting-wiki/lint_wiki.py"),
    ("python", "-I", ".claude/skills/linting-wiki/lint_wiki.py"),
)
SHELL_META = re.compile(r"[;&|`$<>(){}\\\n]")
BROAD_SCOPES = {"*", "**", "**/*", "/**", "./**"}

PLAN_REF = re.compile(r"^\s*計画\s*[:：]\s*`?(uta_docs/plans/[^\s`]+\.md)`?\s*$", re.MULTILINE)
LOCAL_SECTION = re.compile(r"^##\s*ローカル検証\s*$(.*?)(?=^##\s|\Z)", re.MULTILINE | re.DOTALL)
FENCE = re.compile(r"^```[ \t]*(gate-[a-z]+)[ \t]*\n(.*?)^```[ \t]*$", re.MULTILINE | re.DOTALL)


# ---------------------------------------------------------------- glob


def glob_to_regex(pattern: str) -> re.Pattern:
    """`**` はフォルダをまたぐ、`*`・`?` はまたがない。先頭の `/` と `./` は無視する。"""
    p = pattern.strip()
    if p.startswith("./"):
        p = p[2:]
    p = p.lstrip("/")
    out, i = [], 0
    while i < len(p):
        c = p[i]
        if c == "*":
            if p[i : i + 2] == "**":
                if p[i : i + 3] == "**/":
                    out.append("(?:.*/)?")
                    i += 3
                else:
                    out.append(".*")
                    i += 2
                continue
            out.append("[^/]*")
        elif c == "?":
            out.append("[^/]")
        else:
            out.append(re.escape(c))
        i += 1
    return re.compile("^" + "".join(out) + "$")


def matches(path: str, patterns) -> bool:
    return any(glob_to_regex(p).match(path) for p in patterns)


# ---------------------------------------------------------------- 4 項目


def parse_blocks(text: str) -> dict[str, list[str]]:
    """```gate-xxx のブロックを読む。空行と `#` で始まる行は捨てる。同じ名前が 2 つあれば後ろを足す。"""
    blocks: dict[str, list[str]] = {}
    for name, body in FENCE.findall(text or ""):
        if name not in BLOCK_NAMES:
            continue
        lines = []
        for raw in body.split("\n"):
            line = raw.strip()
            if not line or line.startswith("#"):
                continue
            if name in ("gate-scope", "gate-wiki"):
                line = line.lstrip("-").strip().strip("`")
            lines.append(line)
        blocks.setdefault(name, []).extend(lines)
    return blocks


def missing_blocks(blocks: dict[str, list[str]]) -> list[str]:
    return [n for n in BLOCK_NAMES if not blocks.get(n)]


def plan_ref(body: str) -> list[str]:
    return PLAN_REF.findall(body or "")


def read_status(text: str) -> str:
    m = re.match(r"^---\n(.*?)\n---", text or "", re.DOTALL)
    if not m:
        return ""
    for line in m.group(1).split("\n"):
        if line.startswith("status:"):
            return line.split(":", 1)[1].strip()
    return ""


# ---------------------------------------------------------------- 受け入れ条件


@dataclass
class AcceptCommand:
    raw: str
    local: bool
    argv: list[str] = field(default_factory=list)
    error: str = ""


def parse_accept(lines: list[str]) -> list[AcceptCommand]:
    result = []
    for line in lines:
        text = line.lstrip("-").strip().strip("`")
        if text.lower().startswith("local:"):
            result.append(AcceptCommand(raw=text[6:].strip(), local=True))
            continue
        cmd = AcceptCommand(raw=text, local=False)
        if SHELL_META.search(text):
            cmd.error = "シェルの記号（; | & $ ` < > など）を含む。1 行に 1 コマンドで書く"
        else:
            try:
                cmd.argv = shlex.split(text)
            except ValueError as e:
                cmd.error = f"読めない: {e}"
            else:
                if not any(tuple(cmd.argv[: len(p)]) == p for p in CI_ALLOWED_PREFIXES):
                    cmd.error = "CI で回せるコマンドでない（dotnet build / dotnet test / wiki の Lint）。ローカルで回すものは `local:` を付ける"
        result.append(cmd)
    return result


# ---------------------------------------------------------------- 判定


@dataclass
class ChangedFile:
    filename: str
    status: str  # added / modified / removed / renamed / copied / changed
    patch: str = ""
    previous_filename: str = ""


@dataclass
class Verdict:
    errors: list[str] = field(default_factory=list)  # 直せば通るもの
    human: list[str] = field(default_factory=list)  # 人に返すもの（needs-human を付ける）
    notes: list[str] = field(default_factory=list)
    source: str = ""

    @property
    def ok(self) -> bool:
        return not self.errors and not self.human


def _paths(files: list[ChangedFile]) -> list[str]:
    out = []
    for f in files:
        out.append(f.filename)
        if f.previous_filename:
            out.append(f.previous_filename)
    return out


def check_human_paths(files: list[ChangedFile], v: Verdict) -> None:
    hits: dict[str, list[str]] = {}
    for path in _paths(files):
        for pattern, label in HUMAN_PATHS:
            if glob_to_regex(pattern).match(path):
                hits.setdefault(label, []).append(path)
                break
    for label, paths in hits.items():
        v.human.append(f"{label}を変えている: " + ", ".join(sorted(set(paths))))


def check_tests_weakened(files: list[ChangedFile], v: Verdict) -> None:
    for f in files:
        if not matches(f.filename, TEST_PATHS) and not (f.previous_filename and matches(f.previous_filename, TEST_PATHS)):
            continue
        if f.status == "removed":
            v.human.append(f"テストのファイルを消している: {f.filename}")
            continue
        if f.status == "renamed" and not matches(f.filename, TEST_PATHS):
            v.human.append(f"テストのファイルをテストの外へ動かしている: {f.previous_filename} → {f.filename}")
            continue
        added = [l[1:] for l in (f.patch or "").split("\n") if l.startswith("+") and not l.startswith("+++")]
        removed = [l[1:] for l in (f.patch or "").split("\n") if l.startswith("-") and not l.startswith("---")]
        for regex, label in WEAKEN_PATTERNS:
            if any(regex.search(l) for l in added):
                v.human.append(f"テストを止める書き方（{label}）を足している: {f.filename}")
        a = sum(1 for l in added if TEST_ATTR.search(l))
        r = sum(1 for l in removed if TEST_ATTR.search(l))
        if r > a:
            v.human.append(f"テストの数が減っている（{r - a} 件）: {f.filename}")


def check_scope(files: list[ChangedFile], scope: list[str], extra_allowed: list[str], v: Verdict) -> None:
    broad = [s for s in scope if s.strip() in BROAD_SCOPES]
    if broad:
        v.errors.append("変更してよい範囲に、全部を許す glob（" + ", ".join(broad) + "）は書けない")
    allowed = [s for s in scope if s.strip() not in BROAD_SCOPES] + extra_allowed
    outside = sorted({p for p in _paths(files) if not matches(p, allowed)})
    if outside:
        v.errors.append("変更してよい範囲の外を変えている（止まる条件。人に返す）: " + ", ".join(outside))


def check_wiki_targets(files: list[ChangedFile], wiki: list[str], v: Verdict) -> None:
    changed = {f.filename for f in files if f.status != "removed"}
    targets = [w for w in wiki if w.lower() not in ("none", "なし")]
    if not targets:
        code = sorted(p for p in changed if matches(p, CODE_PATHS))
        if code:
            v.errors.append("コードを変えているのに、wiki・ADR の更新対象が none になっている（CLAUDE.md: コードを変えたら実装設計書を更新する）")
        return
    for t in targets:
        if not t.startswith("uta_docs/"):
            v.errors.append(f"wiki・ADR の更新対象は uta_docs/ のパスで書く: {t}")
        elif t not in changed:
            v.errors.append(f"wiki・ADR の更新対象に差分がない: {t}")


def check_accept(lines: list[str], body: str, v: Verdict) -> None:
    cmds = parse_accept(lines)
    for c in cmds:
        if c.error:
            v.errors.append(f"受け入れ条件 `{c.raw}`: {c.error}")
    local = [c for c in cmds if c.local]
    if local:
        m = LOCAL_SECTION.search(body or "")
        section = m.group(1) if m else ""
        for c in local:
            if not m:
                v.errors.append("受け入れ条件に local: があるのに、PR 本文に「## ローカル検証」の節がない")
                break
            if c.raw not in section:
                v.errors.append(f"PR 本文の「ローカル検証」に、`{c.raw}` の結果が書かれていない")
        v.notes.append("ローカルの受け入れ条件（機械では確かめていない）: " + ", ".join(f"`{c.raw}`" for c in local))


def evaluate(body: str, labels: list[str], files: list[ChangedFile], read_base, read_head) -> Verdict:
    """PR を判定する。read_base / read_head はパスを受け取り、base / head の中身（なければ None）を返す。"""
    v = Verdict()
    if NEEDS_HUMAN in labels:
        v.human.append(f"ラベル {NEEDS_HUMAN} が付いている（外すのは人だけ）")

    check_human_paths(files, v)
    check_tests_weakened(files, v)

    refs = plan_ref(body)
    extra_allowed: list[str] = []
    if len(refs) > 1:
        v.errors.append("PR 本文の「計画:」は 1 つだけ書く")
        return v
    if refs:
        plan = refs[0]
        head_text = read_head(plan)
        base_text = read_base(plan)
        if head_text is None:
            v.errors.append(f"計画が見つからない: {plan}")
            return v
        extra_allowed.append(plan)
        if base_text is None:
            outside = [p for p in _paths(files) if not p.startswith("uta_docs/plans/")]
            if outside:
                v.errors.append(f"計画 {plan} が main にない。計画は先に計画の PR で main へ入れてから実装する")
            blocks = parse_blocks(head_text)
            v.source = f"計画 {plan}（この PR で追加）"
        else:
            blocks = parse_blocks(base_text)
            v.source = f"計画 {plan}（main の版）"
            if parse_blocks(head_text) != blocks:
                v.human.append(f"計画 {plan} の 4 項目（受け入れ条件・範囲・止まる条件・更新対象）を PR の中で変えている")
    else:
        blocks = parse_blocks(body)
        v.source = "PR 本文"

    miss = missing_blocks(blocks)
    if miss:
        v.errors.append(
            f"{v.source}に必須の項目がない: "
            + ", ".join(f"{BLOCK_TITLES[m]}（```{m}）" for m in miss)
            + "。書き方は uta_docs/plans/0000-template.md"
        )

    if blocks.get("gate-scope"):
        wiki_allowed = [w for w in blocks.get("gate-wiki", []) if w.lower() not in ("none", "なし")]
        check_scope(files, blocks["gate-scope"], extra_allowed + wiki_allowed, v)
    if blocks.get("gate-wiki"):
        check_wiki_targets(files, blocks["gate-wiki"], v)
    if blocks.get("gate-accept"):
        check_accept(blocks["gate-accept"], body, v)

    # この PR で ready にした（または ready のまま変えた）計画は、4 項目を持つこと
    for f in files:
        if f.status == "removed" or not f.filename.startswith("uta_docs/plans/") or not f.filename.endswith(".md"):
            continue
        if f.filename.endswith(("README.md", "0000-template.md")):
            continue
        text = read_head(f.filename) or ""
        if read_status(text) == "ready":
            pmiss = missing_blocks(parse_blocks(text))
            if pmiss:
                v.errors.append(f"ready の計画 {f.filename} に必須の項目がない: " + ", ".join(BLOCK_TITLES[m] for m in pmiss))
    return v


def render(v: Verdict) -> str:
    out = ["## ゲートの判定", ""]
    out.append(f"- 4 項目の出どころ: {v.source or '（なし）'}")
    out.append(f"- 結果: {'通過' if v.ok else ('人に返す（' + NEEDS_HUMAN + '）' if v.human else '不合格')}")
    if v.human:
        out += ["", "### 人に返す理由", ""] + [f"- {h}" for h in v.human]
    if v.errors:
        out += ["", "### 直すこと", ""] + [f"- {e}" for e in v.errors]
    if v.notes:
        out += ["", "### メモ", ""] + [f"- {n}" for n in v.notes]
    return "\n".join(out) + "\n"
