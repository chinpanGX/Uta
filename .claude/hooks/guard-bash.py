"""PreToolUse（Bash）の hook。止めるものがあれば終了コード 2 で止め、理由を標準エラーに書く（Claude に返る）。

1. 禁止の操作（dev-workflow.md 7章。settings.json の deny が拾えない形）
   - `main` の上での `git push`（素の `git push` でも `main` に送る）
   - シェル経由でゲートを書き換える（`.github/workflows/`・`tools/gate/`・`.claude/settings.json` への書き込み・消去）。
     コマンドを字句に分け、**書き込み先**が守るパスのときだけ止める（守るパスの文字を含む文を別のファイルに書くのは通す）。
     書き込み先が分からない形（変数・不明な cd の先・パイプから読むスクリプトなど）は、従来の判定
     （守るパスの文字と書き込みの記号がそろえば止める）に倒す。判定は protected_writes()。
   - `--no-verify`
2. push の前のゲート（`git push` のとき）: 手元の差分を tools/gate/gatelib.py で判定し、直せば通る不合格があれば止める
   （PR がまだなければ、人に返す変更とテストの緩めだけを見る）。判定できないとき（gh がない、API の失敗）は止めない。

登録は .claude/settings.json の hooks.PreToolUse（matcher: Bash）。dev-workflow.md 7章。テストは test_guard_bash.py。
"""
from __future__ import annotations

import fnmatch
import json
import os
import posixpath
import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
REPO = "chinpanGX/Uta"
PROTECTED = re.compile(r"(\.github/workflows|tools/gate|\.claude/settings\.json)")
# 従来の判定。書き込み先が分からないときだけ使う
WRITE_HINTS = re.compile(
    r"(>|\btee\b|\bsed\s+(-[a-zA-Z]*i|--in-place)|\bperl\s+-[a-zA-Z]*i|\brm\b|\bmv\b|\bcp\b|\btruncate\b|\bdd\b|"
    r"\bgit\s+(checkout|restore|rm|mv|apply|am)\b|\bpatch\b|\binstall\b|\bln\b|\bchmod\b|write_text|open\([^)]*['\"][wa])"
)
# グロブの照合に使う、守るパスの例（ディレクトリと中のファイル）
PROTECTED_SAMPLES = (".github/workflows", ".github/workflows/ci.yml", "tools/gate", "tools/gate/gatelib.py",
                     ".claude/settings.json")
ANCESTORS = (".github", "tools", ".claude")  # 消す・動かすと守るパスごと消える親

# ---- インラインのコード（python -c・ヒアドキュメントのスクリプトなど） ----
CODE_WRITE = re.compile(
    r"open\s*\([^)]*?,\s*(?:mode\s*=\s*)?['\"][^'\"]*[wax+]|\.open\s*\(\s*(?:mode\s*=\s*)?['\"][^'\"]*[wax+]|"
    r"\bopen\b[^;\n]*['\"]\s*\+?[>|]|"
    r"\.write\w*\s*\(|write_text|write_bytes|writeFile|appendFile|createWriteStream|\bunlink|\bremove\s*\(|rmtree|"
    r"\brmdir|\brename|\.replace\s*\(\s*[^)'\"\s]|shutil\.|copyfile|\bcopy\w*\s*\(|\bmove\s*\(|truncate|chmod|chown|"
    r"symlink|hardlink_to|\bmkdir|\btouch\s*\(|FileUtils|File::Copy|\bprint\s*>|>\s*['\"]"
)
CODE_EXEC = re.compile(r"os\.system|os\.popen|os\.exec|subprocess|Popen|child_process|execSync|execFile|\bspawn|"
                       r"\bsystem\s*\(|\bexec\s*\(|\bqx\b|%x")

# ---- シェルの字句 ----
OPS = sorted(["&&", "||", ";;", "|&", ">>", ">|", "&>>", "&>", "<<<", "<<-", "<<", "<>", "<&", ">&", "<(", ">(",
              "|", "&", ";", "(", ")", "<", ">", "\n"], key=len, reverse=True)
SEPARATORS = {"&&", "||", ";;", "|&", "|", "&", ";", "(", ")", "<(", ">(", "\n"}
WRITE_REDIRECTS = {">", ">>", ">|", "&>", "&>>", "<>"}
HEREDOC_RE = re.compile(r"[ \t]*(?:'([^']*)'|\"([^\"]*)\"|(\\?)([^\s;&|<>()'\"]+))")


class Word:
    """シェルの 1 語。text は引用を外した文字列。dynamic は変数・コマンド置換を含む（値が分からない）。"""

    def __init__(self, text: str = "", dynamic: bool = False, glob: bool = False):
        self.text, self.dynamic, self.glob, self.subs = text, dynamic, glob, []


class Heredoc:
    def __init__(self, delim: str, dash: bool, quoted: bool):
        self.delim, self.dash, self.quoted, self.body = delim, dash, quoted, ""


def match_paren(src: str, k: int) -> int:
    """src[k] の '(' に対応する ')' の位置（なければ len(src)）。"""
    depth, i, n = 0, k, len(src)
    while i < n:
        c = src[i]
        if c == "\\":
            i += 2
            continue
        if c == "'":
            j = src.find("'", i + 1)
            i = n if j < 0 else j + 1
            continue
        if c == '"':
            i += 1
            while i < n and src[i] != '"':
                i += 2 if src[i] == "\\" else 1
            i += 1
            continue
        if c == "(":
            depth += 1
        elif c == ")":
            depth -= 1
            if depth == 0:
                return i
        i += 1
    return n


def backtick_end(src: str, i: int) -> int:
    n = len(src)
    while i < n and src[i] != "`":
        i += 2 if src[i] == "\\" else 1
    return min(i, n)


def lex_dollar(src: str, i: int, w: Word) -> int:
    """src[i] == '$'。読んだ後の位置を返す。"""
    n = len(src)
    nxt = src[i + 1:i + 2]
    if nxt == "(":
        j = match_paren(src, i + 1)
        if not src.startswith("$((", i):
            w.subs.append(src[i + 2:j])
        w.dynamic = True
        return j + 1
    if nxt == "{":
        j = src.find("}", i)
        w.dynamic = True
        return n if j < 0 else j + 1
    if nxt == "'":  # $'...'（ANSI-C）
        j = i + 2
        while j < n and src[j] != "'":
            j += 2 if src[j] == "\\" else 1
        w.text += src[i + 2:j]
        w.dynamic = True
        return j + 1
    m = re.match(r"[A-Za-z_]\w*|[0-9@*#?$!-]", src[i + 1:])
    if m:
        w.dynamic = True
        return i + 1 + m.end()
    w.text += "$"
    return i + 1


def lex_dquote(src: str, i: int, w: Word) -> int:
    """src[i] は '"' の次。閉じた '"' の次の位置を返す。"""
    n = len(src)
    while i < n:
        c = src[i]
        if c == '"':
            return i + 1
        if c == "\\" and src[i + 1:i + 2] in ("$", "`", '"', "\\", "\n"):
            if src[i + 1] != "\n":
                w.text += src[i + 1]
            i += 2
        elif c == "$":
            i = lex_dollar(src, i, w)
        elif c == "`":
            j = backtick_end(src, i + 1)
            w.subs.append(src[i + 1:j])
            w.dynamic = True
            i = j + 1
        else:
            w.text += c
            i += 1
    return n


def lex(src: str):
    """シェルの文字列を字句に分ける。→ (字句の列, ヒアドキュメントの本文の範囲)。
    字句は Word・Heredoc・演算子（str）。ヒアドキュメントの本文は、その行の改行の後で読む。"""
    toks: list = []
    cuts: list[tuple[int, int]] = []
    pending: list[Heredoc] = []
    cur: Word | None = None
    i, n = 0, len(src)

    def word() -> Word:
        nonlocal cur
        if cur is None:
            cur = Word()
        return cur

    def end() -> None:
        nonlocal cur
        if cur is not None:
            toks.append(cur)
            cur = None

    while i < n:
        c = src[i]
        if c == "\\":
            if src[i + 1:i + 2] != "\n":
                word().text += src[i + 1:i + 2]
            i += 2
        elif c == "'":
            j = src.find("'", i + 1)
            j = n if j < 0 else j
            word().text += src[i + 1:j]
            i = j + 1
        elif c == '"':
            i = lex_dquote(src, i + 1, word())
        elif c == "$":
            i = lex_dollar(src, i, word())
        elif c == "`":
            j = backtick_end(src, i + 1)
            w = word()
            w.subs.append(src[i + 1:j])
            w.dynamic = True
            i = j + 1
        elif c in " \t\r":
            end()
            i += 1
        elif c == "#" and cur is None:
            j = src.find("\n", i)
            i = n if j < 0 else j
        else:
            op = next((o for o in OPS if src.startswith(o, i)), None)
            if op is None:
                w = word()
                if c in "*?[{":
                    w.glob = True
                w.text += c
                i += 1
                continue
            end()
            i += len(op)
            if op in ("<<", "<<-"):
                m = HEREDOC_RE.match(src, i)
                if not m:
                    toks.append(op)
                    continue
                delim = next(g for g in (m.group(1), m.group(2), m.group(4)) if g is not None)
                h = Heredoc(delim, op == "<<-", m.group(4) is None or m.group(3) == "\\")
                toks.append(h)
                pending.append(h)
                i = m.end()
                continue
            toks.append(op)
            if op == "\n" and pending:
                start = pos = i
                for h in pending:
                    lines = []
                    while pos < n:
                        e = src.find("\n", pos)
                        e = n if e < 0 else e
                        line, pos = src[pos:e], e + 1
                        if (line.lstrip("\t") if h.dash else line) == h.delim:
                            break
                        lines.append(line)
                    h.body = "\n".join(lines)
                pending.clear()
                cuts.append((start, min(pos, n)))
                i = pos
    end()
    return toks, cuts


def substitutions(body: str) -> list[str]:
    """引用されていないヒアドキュメントの本文の中のコマンド置換（$(...)・`...`）。"""
    out, i, n = [], 0, len(body)
    while i < n:
        if body.startswith("$(", i) and not body.startswith("$((", i):
            j = match_paren(body, i + 1)
            out.append(body[i + 2:j])
            i = j + 1
        elif body[i] == "`":
            j = backtick_end(body, i + 1)
            out.append(body[i + 1:j])
            i = j + 1
        elif body[i] == "\\":
            i += 2
        else:
            i += 1
    return out


class Command:
    def __init__(self, piped: bool):
        self.words: list[Word] = []
        self.redirects: list[tuple[str, object]] = []
        self.piped = piped


def split_commands(toks: list) -> list[Command]:
    cmds, cmd, redirect = [], Command(False), None
    for t in toks:
        if isinstance(t, str) and t in SEPARATORS:
            if cmd.words or cmd.redirects:
                cmds.append(cmd)
            cmd, redirect = Command(t in ("|", "|&")), None
        elif isinstance(t, str):
            redirect = t
        elif isinstance(t, Heredoc):
            cmd.redirects.append(("<<", t))
        elif redirect:
            cmd.redirects.append((redirect, t))
            redirect = None
        else:
            cmd.words.append(t)
    if cmd.words or cmd.redirects:
        cmds.append(cmd)
    return cmds


def legacy_match(text: str) -> bool:
    """従来の判定: 守るパスの文字と書き込みの記号がそろう。"""
    scrubbed = re.sub(r"\d?>&\d|\d?>\s*/dev/null", "", text)  # 2>/dev/null・2>&1 は書き込みではない
    return bool(PROTECTED.search(scrubbed) and WRITE_HINTS.search(scrubbed))


def resolve(path: str, prefix: str | None) -> str | None:
    """cwd（prefix は cwd から見た移動先。None は不明）からのパス。分からなければ None。"""
    if path.startswith("/"):
        return path
    if path.startswith("~"):
        return "/" + path  # ホームはリポジトリの外として扱う
    if prefix is None:
        return None
    return posixpath.join(prefix, path) if prefix else path


def expand_braces(text: str) -> list[str]:
    m = re.search(r"\{([^{}]*)\}", text)
    if not m or "," not in m.group(1):
        return [text]
    out = []
    for part in m.group(1).split(","):
        out.extend(expand_braces(text[:m.start()] + part + text[m.end():]))
    return out


def is_protected(path: str, ancestors: bool, glob: bool) -> bool:
    root = str(ROOT)
    for p in expand_braces(path) if glob else [path]:
        norm = posixpath.normpath(p)
        if PROTECTED.search(norm):
            return True
        samples = PROTECTED_SAMPLES + (ANCESTORS if ancestors else ())
        if glob and any(fnmatch.fnmatchcase(s, norm) or fnmatch.fnmatchcase(f"{root}/{s}", norm) for s in samples):
            return True
        if ancestors:
            if norm in (".", "..", "/") or norm in ANCESTORS or all(part == ".." for part in norm.split("/")):
                return True
            if norm.startswith("/") and (root == norm or root.startswith(norm.rstrip("/") + "/")
                                         or norm in {f"{root}/{a}" for a in ANCESTORS}):
                return True
    return False


def code_writes_protected(code: str, lang: str) -> bool:
    """インラインのコードが守るパスに書き込むか。守るパスが「パスだけの文字列リテラル」として現れ、
    書き込みの呼び出しがあれば書き込みとみなす（文章の一部として現れるだけなら通す）。
    シェルを呼ぶコードは、守るパスの文字があれば止める。"""
    if not PROTECTED.search(code):
        return False
    if CODE_EXEC.search(code) or (lang in ("perl", "ruby") and "`" in code):
        return True
    if not CODE_WRITE.search(code):
        return False
    quotes = "'\"`" if lang == "node" else "'\""
    stop = set(" \t\r\n'\"`()[],;<>|")
    for m in PROTECTED.finditer(code):
        left, right = m.start(), m.end()
        while left > 0 and code[left - 1] not in stop:
            left -= 1
        while right < len(code) and code[right] not in stop:
            right += 1
        if left > 0 and right < len(code) and code[left - 1] in quotes and code[right] == code[left - 1]:
            return True
    return False


def patch_touches_protected(content: str, prefix: str | None) -> bool:
    for line in content.splitlines():
        if not re.match(r"(diff --git|\+\+\+|---|rename (from|to)|copy (from|to)|Index:) ", line):
            continue
        if PROTECTED.search(line):
            return True
        for tok in line.split()[1:]:
            tok = re.sub(r"^[ab]/", "", tok)
            full = resolve(tok, prefix)
            if full and PROTECTED.search(posixpath.normpath(full)):
                return True
    return False


def options_and_operands(args: list[Word], with_arg: set[str]) -> tuple[list[tuple[str, Word | None]], list[Word]]:
    """args を、オプション（値を取るものは値と組）とオペランドに分ける。`--` の後はすべてオペランド。"""
    opts, operands, j = [], [], 0
    while j < len(args):
        a = args[j].text
        if a == "--" and not args[j].dynamic:
            operands.extend(args[j + 1:])
            break
        if a.startswith("-") and len(a) > 1 and not args[j].dynamic:
            if a in with_arg and j + 1 < len(args):
                opts.append((a, args[j + 1]))
                j += 2
                continue
            opts.append((a, None))
        else:
            operands.append(args[j])
        j += 1
    return opts, operands


WRAPPERS = {"sudo": {"-u", "-g", "-C", "-h", "-p"}, "doas": {"-u"}, "command": set(), "builtin": set(),
            "exec": {"-a"}, "nohup": set(), "time": {"-f", "-o"}, "nice": {"-n"}, "stdbuf": {"-i", "-o", "-e"},
            "ionice": {"-c", "-n"}, "env": {"-u", "-C", "-S"}, "timeout": {"-s", "-k"},
            "xargs": {"-I", "-n", "-P", "-d", "-L", "-a", "-E", "-s", "-i"}}
ALL_OPERANDS = {"rm", "rmdir", "unlink", "shred", "truncate", "touch", "mkdir", "chmod", "chown", "chgrp", "chattr",
                "ln", "tee", "setfacl"}
RECURSIVE_DELETE = {"rm", "rmdir", "chmod", "chown", "chgrp", "shred"}
COPIERS = {"cp": {"-t", "-S"}, "mv": {"-t", "-S"}, "install": {"-t", "-S", "-m", "-o", "-g"}, "rsync": {"-e"}}
SHELLS = {"bash", "sh", "zsh", "dash", "ksh"}
READ_ONLY = {"cat", "grep", "egrep", "fgrep", "rg", "head", "tail", "wc", "ls", "stat", "file", "echo", "printf",
             "diff", "cmp", "sha256sum", "sha1sum", "md5sum", "realpath", "readlink", "basename", "dirname"}
PYTHON = re.compile(r"python[0-9.]*|pypy[0-9]*")


class Scan:
    """コマンドの中の、守るパスへの書き込みを探す。hits に止める理由をためる。"""

    def __init__(self):
        self.hits: list[str] = []
        self.unknown = False

    def hit(self, what: str) -> None:
        self.hits.append(what)

    # -- シェル --
    def shell(self, src: str, prefix: str | None = "", depth: int = 0) -> None:
        if depth > 8:
            if legacy_match(src):
                self.hit("（入れ子が深い）")
            return
        outer, self.unknown = self.unknown, False
        try:
            toks, cuts = lex(src)
            for cmd in split_commands(toks):
                for w in cmd.words + [t for _, t in cmd.redirects if isinstance(t, Word)]:
                    for s in w.subs:
                        self.shell(s, prefix, depth + 1)
                for _, t in cmd.redirects:
                    if isinstance(t, Heredoc) and not t.quoted:
                        for s in substitutions(t.body):
                            self.shell(s, prefix, depth + 1)
                prefix = self.simple(cmd, prefix, depth)
        except Exception:  # 字句に分けられない
            self.unknown, cuts = True, []
        if self.unknown:
            text = src
            for start, stop in reversed(cuts):  # ヒアドキュメントの本文（書き込む中身）は見ない
                text = text[:start] + text[stop:]
            if legacy_match(text):
                self.hit("（書き込み先が分からない形）")
        self.unknown = outer

    def target(self, w: Word, prefix: str | None, ancestors: bool = False) -> None:
        if w.dynamic:
            self.unknown = True
            return
        full = resolve(w.text, prefix)
        if full is None:
            self.unknown = True
        elif is_protected(full, ancestors, w.glob):
            self.hit(w.text)

    def simple(self, cmd: Command, prefix: str | None, depth: int) -> str | None:
        stdin: tuple | None = ("pipe",) if cmd.piped else None
        for op, t in cmd.redirects:
            if op in WRITE_REDIRECTS or (op == ">&" and not re.fullmatch(r"\d+-?|-", t.text)):
                self.target(t, prefix)
            elif op == "<<":
                stdin = ("text", t.body if isinstance(t, Heredoc) else t.text)
            elif op == "<<<":
                stdin = ("text", t.text)
                if t.dynamic:
                    self.unknown = True
            elif op == "<":
                stdin = ("file", t)
        words = cmd.words
        j = 0
        while j < len(words) and re.fullmatch(r"[A-Za-z_]\w*=.*", words[j].text):
            j += 1
        xargs = False
        while j < len(words):
            name = posixpath.basename(words[j].text)
            if name not in WRAPPERS:
                break
            xargs = xargs or name == "xargs"
            j += 1
            while j < len(words) and (words[j].text.startswith("-") or (name == "env" and "=" in words[j].text)):
                if name == "env" and words[j].text == "-C":
                    prefix = None
                j += 2 if words[j].text in WRAPPERS[name] else 1
            if name == "timeout" and j < len(words):
                j += 1  # DURATION
        if j >= len(words):
            return prefix
        head, args = words[j], words[j + 1:]
        if head.dynamic:
            self.unknown = True
            return prefix
        name = posixpath.basename(head.text)
        if xargs:  # 引数は標準入力から来る（分からない）
            self.unknown = True
        if name in ("cd", "pushd"):
            _, operands = options_and_operands(args, set())
            if not operands or operands[0].dynamic or operands[0].text == "-":
                return None
            return resolve(operands[0].text, prefix) if not operands[0].text.startswith("~") else None
        handler = getattr(self, "cmd_" + name.replace("-", "_"), None)
        if name in ALL_OPERANDS:
            _, operands = options_and_operands(args, set())  # オプションの値も書き込み先として見る（安全側）
            for w in operands:
                self.target(w, prefix, ancestors=name in RECURSIVE_DELETE)
        elif name in COPIERS:
            self.copier(name, args, prefix)
        elif PYTHON.fullmatch(name):
            self.interpreter("python", args, stdin, prefix, code_flags="c", stop_flags="m", arg_flags="WXQ")
        elif name in ("node", "nodejs", "bun"):
            self.interpreter("node", args, stdin, prefix, long_code={"-e", "--eval", "-p", "--print"},
                             arg_flags="r")
        elif name == "ruby":
            self.interpreter("ruby", args, stdin, prefix, code_flags="e", arg_flags="rIC")
        elif name == "php":
            self.interpreter("php", args, stdin, prefix, code_flags="r", arg_flags="dcf")
        elif name in SHELLS:
            self.cmd_shell(args, stdin, prefix, depth)
        elif handler:
            handler(args, stdin, prefix, depth)
        return prefix

    # -- 書き込み先がオペランドの最後（コピー先）のもの --
    def copier(self, name: str, args: list[Word], prefix: str | None) -> None:
        opts, operands = options_and_operands(args, COPIERS[name])
        dest = next((v for o, v in opts if o == "-t"), None)
        for o, _ in opts:
            if o.startswith("--target-directory="):
                dest = Word(o.split("=", 1)[1])
        if name == "install" and any(o == "-d" for o, _ in opts):
            for w in operands:
                self.target(w, prefix)
            return
        if dest is None:
            if not operands:
                return
            dest, srcs = operands[-1], operands[:-1]
        else:
            srcs = operands
        self.target(dest, prefix)
        for s in srcs:
            if name == "mv":
                self.target(s, prefix, ancestors=True)
            if not s.dynamic and not dest.dynamic:
                self.target(Word(posixpath.join(dest.text, posixpath.basename(s.text.rstrip("/"))),
                                 glob=s.glob or dest.glob), prefix)

    # -- インタープリタ（コードは -c などの引数か、標準入力） --
    def interpreter(self, lang: str, args: list[Word], stdin, prefix, code_flags: str = "", stop_flags: str = "",
                    arg_flags: str = "", long_code: set[str] = frozenset()) -> None:
        j = 0
        while j < len(args):
            a = args[j].text
            nxt = args[j + 1] if j + 1 < len(args) else None
            if a in long_code:
                self.code(nxt, lang)
                return
            if a == "-":
                break
            if a.startswith("--"):
                j += 1
                continue
            if a.startswith("-") and len(a) > 1:
                flags = a[1:]
                for k, ch in enumerate(flags):
                    if ch in code_flags + stop_flags + arg_flags:
                        rest = flags[k + 1:]
                        if ch in code_flags:
                            self.code(Word(rest) if rest else nxt, lang)
                            return
                        if ch in stop_flags:
                            return
                        j += 0 if rest else 1
                        break
                j += 1
                continue
            return  # スクリプトのファイル（読まない）
        self.stdin_code(stdin, lambda text: self.code(Word(text), lang))

    def code(self, w: Word | None, lang: str) -> None:
        if w is None:
            return
        if w.dynamic:
            self.unknown = True
        if code_writes_protected(w.text, lang):
            self.hit(f"{lang} のコード")

    def stdin_code(self, stdin, check) -> None:
        if stdin is None:
            return
        if stdin[0] == "text":
            check(stdin[1])
        else:
            self.unknown = True

    def cmd_shell(self, args, stdin, prefix, depth) -> None:
        j = 0
        while j < len(args):
            a = args[j].text
            if a in ("-o", "+o"):
                j += 2
                continue
            if a.startswith("-") and a != "-" and not a.startswith("--"):
                if "c" in a[1:]:
                    if j + 1 < len(args):
                        if args[j + 1].dynamic:
                            self.unknown = True
                        self.shell(args[j + 1].text, prefix, depth + 1)
                    return
                j += 1
                continue
            if a.startswith("--"):
                j += 1
                continue
            if a != "-":
                return  # スクリプトのファイル（読まない）
            break
        self.stdin_code(stdin, lambda text: self.shell(text, prefix, depth + 1))

    def cmd_eval(self, args, stdin, prefix, depth) -> None:
        if any(w.dynamic for w in args):
            self.unknown = True
        self.shell(" ".join(w.text for w in args), prefix, depth + 1)

    def cmd_sed(self, args, stdin, prefix, depth) -> None:
        inplace, scripts, operands, j = False, [], [], 0
        while j < len(args):
            a = args[j].text
            nxt = args[j + 1] if j + 1 < len(args) else None
            if a.startswith("--in-place"):
                inplace = True
            elif a.startswith("--expression="):
                scripts.append(a.split("=", 1)[1])
            elif a in ("--expression", "--file"):
                scripts.append(nxt.text if nxt and a == "--expression" else "")
                j += 1
            elif a.startswith("--"):
                pass
            elif a.startswith("-") and len(a) > 1:
                for k, ch in enumerate(a[1:]):
                    rest = a[k + 2:]
                    if ch == "i":
                        inplace = True
                        break
                    if ch in "efl":
                        if ch == "e":
                            scripts.append(rest or (nxt.text if nxt else ""))
                        elif ch == "f":
                            scripts.append("")
                        j += 0 if rest else 1
                        break
            else:
                operands.append(args[j])
            j += 1
        if not scripts and operands:
            scripts.append(operands.pop(0).text)
        for s in scripts:  # w ファイル（sed の書き込みのコマンド・s の w フラグ）
            for m in re.finditer(r"(?:^|[;\n{}]|[/|#,!@:][gpiIme0-9]*)\s*[wW]\s+(\S+)", s):
                if PROTECTED.search(m.group(1)):
                    self.hit("sed の w")
        if inplace:
            for w in operands:
                self.target(w, prefix)

    def cmd_perl(self, args, stdin, prefix, depth) -> None:
        inplace, code, operands, j = False, None, [], 0
        while j < len(args):
            a = args[j].text
            if a.startswith("-") and len(a) > 1 and not a.startswith("--") and not operands:
                flags = a[1:]
                head = flags.split("i", 1)[0]  # -i の後ろは、バックアップの拡張子
                inplace = inplace or "i" in flags
                if "e" in head or "E" in head:
                    j += 1
                    if j < len(args):
                        code = args[j] if code is None else Word(code.text + "\n" + args[j].text, code.dynamic)
            else:
                operands.append(args[j])
            j += 1
        if code is not None:
            self.code(code, "perl")
        elif operands:
            operands = operands[1:]  # スクリプトのファイル
        else:
            self.stdin_code(stdin, lambda text: self.code(Word(text), "perl"))
        if inplace:
            for w in operands:
                self.target(w, prefix)

    def cmd_awk(self, args, stdin, prefix, depth) -> None:
        opts, operands = options_and_operands(args, {"-F", "-v", "-f", "-i", "-l", "-E"})
        inplace = any(o == "-i" and v is not None and v.text == "inplace" for o, v in opts)
        if not any(o in ("-f", "-E") for o, _ in opts) and operands:
            self.code(operands.pop(0), "awk")
        if inplace:
            for w in operands:
                self.target(w, prefix)

    cmd_gawk = cmd_mawk = cmd_nawk = cmd_awk

    def cmd_dd(self, args, stdin, prefix, depth) -> None:
        for w in args:
            if w.text.startswith("of="):
                self.target(Word(w.text[3:], w.dynamic, w.glob), prefix)

    def cmd_curl(self, args, stdin, prefix, depth) -> None:
        opts, _ = options_and_operands(args, {"-o", "--output", "-K", "--config", "-H", "-d", "-X", "-u", "-A", "-e",
                                              "--data", "--header", "-c", "--cookie-jar", "-D", "--dump-header"})
        for o, v in opts:
            if o in ("-o", "--output", "-c", "--cookie-jar", "-D", "--dump-header") and v is not None:
                self.target(v, prefix)
            elif o.startswith("--output="):
                self.target(Word(o.split("=", 1)[1]), prefix)

    def cmd_wget(self, args, stdin, prefix, depth) -> None:
        opts, _ = options_and_operands(args, {"-O", "-P", "-o", "-a"})
        for o, v in opts:
            if o in ("-O", "-P", "-o", "-a") and v is not None:
                self.target(v, prefix)
            elif o.startswith(("--output-document=", "--directory-prefix=")):
                self.target(Word(o.split("=", 1)[1]), prefix)

    def cmd_find(self, args, stdin, prefix, depth) -> None:
        actions = {"-delete", "-fprint", "-fprint0", "-fprintf", "-fls"}
        execs = {"-exec", "-execdir", "-ok", "-okdir"}
        writes = any(w.text in actions for w in args) or any(
            w.text in execs and (k + 1 >= len(args) or posixpath.basename(args[k + 1].text) not in READ_ONLY)
            for k, w in enumerate(args))
        if writes and any(PROTECTED.search(w.text) for w in args):
            self.hit("find の書き込み")
        if any(w.dynamic for w in args):
            self.unknown = True

    def cmd_git(self, args, stdin, prefix, depth) -> None:
        j = 0
        while j < len(args) and args[j].text.startswith("-"):
            a = args[j].text
            if a == "-C" and j + 1 < len(args):
                d = args[j + 1]
                prefix = None if d.dynamic else resolve(d.text, prefix)
                j += 2
                continue
            j += 2 if a in ("-c", "--git-dir", "--work-tree", "--namespace") else 1
        if j >= len(args):
            return
        sub, rest = args[j].text, args[j + 1:]
        if sub in ("checkout", "restore", "rm", "mv"):
            _, operands = options_and_operands(rest, {"-s", "--source", "-b", "-B", "--orphan", "--conflict"})
            for w in operands:
                self.target(w, prefix, ancestors=sub in ("rm", "mv"))
            if sub == "mv" and len(operands) >= 2 and not operands[-1].dynamic:
                for s in operands[:-1]:
                    if not s.dynamic:
                        self.target(Word(posixpath.join(operands[-1].text, posixpath.basename(s.text))), prefix)
        elif sub in ("apply", "am"):
            opts, operands = options_and_operands(rest, {"-p", "-C", "--directory", "--include", "--exclude"})
            self.patch_input([v for _, v in opts if v is not None] + [Word(o) for o, _ in opts], operands, stdin,
                             prefix)

    def cmd_patch(self, args, stdin, prefix, depth) -> None:
        opts, operands = options_and_operands(args, {"-i", "-o", "-d", "-p", "-F", "-B", "-r", "-D", "-V", "-Y", "-z"})
        source = None
        for o, v in opts:
            if o in ("-o", "-r") and v is not None:
                self.target(v, prefix)
            elif o == "-d" and v is not None:
                prefix = None if v.dynamic else resolve(v.text, prefix)
            elif o == "-i":
                source = v
            elif o.startswith(("--output=", "--reject-file=")):
                self.target(Word(o.split("=", 1)[1]), prefix)
            elif o.startswith("--input="):
                source = Word(o.split("=", 1)[1])
            elif o.startswith("--directory="):
                prefix = resolve(o.split("=", 1)[1], prefix)
        if operands:
            self.target(operands[0], prefix)  # 当てる先のファイル
            if len(operands) > 1:
                source = operands[1]
        self.patch_input([], [source] if source else [], stdin, prefix)

    def patch_input(self, option_words: list[Word], files: list[Word], stdin, prefix) -> None:
        """パッチの中身（ファイルか標準入力）が守るパスに触れるか。中身が読めなければ分からないとする。"""
        if any(PROTECTED.search(w.text) for w in option_words):
            self.hit("パッチの適用先")
        contents = []
        if files:
            for f in files:
                path = None if f.dynamic else resolve(f.text, prefix)
                contents.append(read_text(path))
        elif stdin is not None:
            if stdin[0] == "text":
                contents.append(stdin[1])
            elif stdin[0] == "file":
                f = stdin[1]
                contents.append(read_text(None if f.dynamic else resolve(f.text, "")))
            else:
                contents.append(None)
        for c in contents:
            if c is None:
                self.unknown = True
            elif patch_touches_protected(c, prefix):
                self.hit("パッチの中身")


def read_text(path: str | None) -> str | None:
    if path is None:
        return None
    try:
        return Path(path).read_text(encoding="utf-8", errors="replace")
    except OSError:
        return None


def protected_writes(cmd: str) -> list[str]:
    """コマンドが守るパス（.github/workflows・tools/gate・.claude/settings.json）に書き込むなら、その書き込み先を返す。"""
    scan = Scan()
    scan.shell(cmd)
    return scan.hits


# Windows の既定（cp932）で読むと、日本語を含む差分の読み取りに失敗してゲートの判定が飛ぶ。
UTF8 = {"encoding": "utf-8", "errors": "replace"}


def run(*args: str) -> str:
    return subprocess.run(args, cwd=ROOT, capture_output=True, text=True, timeout=60, **UTF8).stdout.strip()


def deny(message: str) -> None:
    print(message, file=sys.stderr)
    sys.exit(2)


def check_forbidden(cmd: str) -> None:
    if re.search(r"--no-verify\b", cmd):
        deny("--no-verify は使わない（確認を飛ばさない。dev-workflow.md 7章）。")
    if re.search(r"\bgit\s+push\b", cmd) and run("git", "rev-parse", "--abbrev-ref", "HEAD") == "main":
        deny("main の上で git push しない（main への直接の push は禁止。dev-workflow.md 5・7章）。ブランチを切ってから push する。")
    hits = protected_writes(cmd)
    if hits:
        deny("シェル経由で .github/workflows・tools/gate・.claude/settings.json を書き換えない（ゲートの変更は人が行う。dev-workflow.md 7章）。"
             f"書き込み先: {', '.join(dict.fromkeys(hits))}。"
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
    r = subprocess.run(["git", "show", f"{ref}:{path}"], cwd=ROOT, capture_output=True, text=True, **UTF8)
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
            cwd=ROOT, capture_output=True, text=True, timeout=30, **UTF8)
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
    for stream in (sys.stdin, sys.stdout, sys.stderr):  # Claude Code は UTF-8 で読み書きする
        stream.reconfigure(encoding="utf-8", errors="replace")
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
