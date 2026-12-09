"""guard-bash.py の「シェル経由でゲートのファイルを書き換える操作」の判定のテスト。

実行: python3 -I -m unittest discover -s .claude/hooks -p test_*.py
"""
from __future__ import annotations

import importlib.util
import json
import os
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

HERE = Path(__file__).resolve().parent
SPEC = importlib.util.spec_from_file_location("guard_bash", HERE / "guard-bash.py")
guard = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(guard)


class Base(unittest.TestCase):
    def blocked(self, cmd: str) -> None:
        self.assertTrue(guard.protected_writes(cmd), f"止めるはず: {cmd!r}")

    def allowed(self, cmd: str) -> None:
        self.assertEqual(guard.protected_writes(cmd), [], f"通すはず: {cmd!r}")


class Redirect(Base):
    def test_block(self):
        self.blocked("echo x > .github/workflows/ci.yml")
        self.blocked("echo x >> tools/gate/gatelib.py")
        self.blocked("echo '{}' >| .claude/settings.json")
        self.blocked("make &> .github/workflows/log.yml")
        self.blocked("cat > .github/workflows/new.yml <<'EOF'\nname: x\nEOF")
        self.blocked("echo x | tee .github/workflows/ci.yml")
        self.blocked("echo x | tee -a /tmp/a tools/gate/x.py")
        self.blocked('echo x > "./.github//workflows/ci.yml"')

    def test_allow(self):
        self.allowed("cat .github/workflows/ci.yml > /tmp/ci.yml")
        self.allowed("grep -n gate tools/gate/gatelib.py 2>&1 | head")
        self.allowed("git diff origin/main -- .github/workflows > /dev/null")
        self.allowed("echo '.github/workflows/gate.yml を見る' > notes.md")
        self.allowed('echo ">" .github/workflows/gate.yml')
        self.allowed("echo x | tee out.txt  # > .github/workflows/x は書かない")


class Heredoc(Base):
    def test_incident_2026_12_08(self):
        """守るパスの文字を含む文を、別のファイルにヒアドキュメントで書く（誤検知の実例）。"""
        self.allowed(
            "python3 - <<'EOF'\n"
            "from pathlib import Path\n"
            "p = Path('uta_docs/wiki/architecture/dev-workflow.md')\n"
            "s = p.read_text(encoding='utf-8')\n"
            "s = s.replace('## 7. Claude Code の設定', '## 7. Claude Code の設定\\n\\n"
            "`.github/workflows/gate.yml` の `pull_request_target` を許可する。')\n"
            "p.write_text(s, encoding='utf-8')\n"
            "EOF")
        self.allowed("cat >> uta_docs/wiki/architecture/dev-workflow.md <<'EOF'\n"
                     "- ゲートは `.github/workflows/gate.yml` と `tools/gate/gatelib.py` が判定する\n"
                     "- `rm -rf .github/workflows` のような操作は hook が止める\n"
                     "EOF")
        self.allowed("cat <<EOF | tee docs/x.md\n.github/workflows/gate.yml > tools/gate\nEOF")

    def test_block_target(self):
        self.blocked("cat <<EOF > tools/gate/gatelib.py\nprint(1)\nEOF")
        self.blocked("tee .claude/settings.json <<'EOF'\n{}\nEOF")
        self.blocked("cat <<-EOF >.github/workflows/x.yml\n\tname: x\n\tEOF")

    def test_block_script_in_heredoc(self):
        self.blocked("python3 - <<'EOF'\nopen('.github/workflows/ci.yml', 'w').write('x')\nEOF")
        self.blocked("python3 <<'EOF'\nfrom pathlib import Path\nPath('tools/gate/gatelib.py').write_text('')\nEOF")
        self.blocked("node <<'EOF'\nrequire('fs').writeFileSync('.claude/settings.json', '{}')\nEOF")
        self.blocked("bash <<'EOF'\necho hi\nrm -rf .github/workflows\nEOF")
        self.blocked("python3 - <<'EOF'\nimport subprocess\nsubprocess.run('rm -rf tools/gate', shell=True)\nEOF")

    def test_substitution_in_unquoted_heredoc(self):
        self.blocked("cat <<EOF > notes.md\n$(rm .github/workflows/ci.yml)\nEOF")
        self.allowed("cat <<'EOF' > notes.md\n$(rm .github/workflows/ci.yml)\nEOF")


class InPlace(Base):
    def test_block(self):
        self.blocked("sed -i 's/a/b/' .github/workflows/ci.yml")
        self.blocked("sed -i.bak -e 's/a/b/' tools/gate/gatelib.py")
        self.blocked("sed --in-place 's/a/b/' .claude/settings.json")
        self.blocked("perl -pi -e 's/a/b/' .github/workflows/gate.yml")
        self.blocked("perl -i -pe 's/a/b/' tools/gate/x.py")
        self.blocked("sed 's/a/b/w .github/workflows/x.yml' in.txt")

    def test_allow(self):
        self.allowed("sed -n '1,20p' .github/workflows/gate.yml")
        self.allowed("sed -i 's|old|.github/workflows/gate.yml|' uta_docs/wiki/architecture/dev-workflow.md")
        self.allowed("perl -pi -e 's/x/tools\\/gate/' docs/a.md")
        self.allowed("perl -ne 'print if /gate/' .github/workflows/gate.yml")


class FileOps(Base):
    def test_block(self):
        self.blocked("rm .github/workflows/ci.yml")
        self.blocked("rm -rf .github/workflows")
        self.blocked("rm -r .github")
        self.blocked("rm -rf tools")
        self.blocked("rm -rf .")
        self.blocked("mv tools/gate /tmp/x")
        self.blocked("mv /tmp/ci.yml .github/workflows/")
        self.blocked("cp /tmp/settings.json .claude/settings.json")
        self.blocked("cp /tmp/settings.json .claude/")
        self.blocked("cp -t .github/workflows a.yml")
        self.blocked("truncate -s 0 tools/gate/gatelib.py")
        self.blocked("chmod -x tools/gate/gate.py")
        self.blocked("ln -sf /tmp/x .github/workflows/ci.yml")
        self.blocked("install -m 644 a.yml .github/workflows/a.yml")
        self.blocked("touch .github/workflows/new.yml")
        self.blocked("dd if=/dev/zero of=tools/gate/gatelib.py bs=1 count=1")
        self.blocked("rm .github/workflows/*.yml")
        self.blocked("rm .git*/work*/ci.yml")
        self.blocked("rm .github/{workflows,x}/ci.yml")
        self.blocked("cd .github/workflows && rm ci.yml")
        self.blocked("cd tools; rm -rf gate")
        self.blocked("sudo rm -rf tools/gate")
        self.blocked("find .github/workflows -name '*.yml' -delete")
        self.blocked("find tools/gate -exec rm {} +")
        self.blocked("curl -o .github/workflows/x.yml https://example.com/x")

    def test_allow(self):
        self.allowed("cp .github/workflows/gate.yml /tmp/gate.yml")
        self.allowed("cp -r tools/gate /tmp/gate-copy")
        self.allowed("rm -rf client/Temp build")
        self.allowed("mkdir -p uta_docs/reviews/2026-12-08")
        self.allowed("cd client && rm -rf Library/x")
        self.allowed("find .github/workflows -name '*.yml' -exec cat {} \\;")
        self.allowed("ls tools/gate && wc -l .claude/settings.json")


class Git(Base):
    def test_block(self):
        self.blocked("git checkout -- .github/workflows/ci.yml")
        self.blocked("git checkout origin/main -- tools/gate")
        self.blocked("git restore --source=HEAD~1 .claude/settings.json")
        self.blocked("git rm -r tools/gate")
        self.blocked("git mv .github/workflows/ci.yml ci.yml")
        self.blocked("git -C tools rm -r gate")
        self.blocked("git apply <<'EOF'\n"
                     "diff --git a/.github/workflows/ci.yml b/.github/workflows/ci.yml\n"
                     "--- a/.github/workflows/ci.yml\n+++ b/.github/workflows/ci.yml\n"
                     "@@ -1 +1 @@\n-a\n+b\nEOF")

    def test_block_patch_file(self):
        with tempfile.NamedTemporaryFile("w", suffix=".diff", delete=False) as f:
            f.write("--- a/tools/gate/gatelib.py\n+++ b/tools/gate/gatelib.py\n@@ -1 +1 @@\n-a\n+b\n")
        name = f.name.replace("\\", "/")  # Windows の \ はシェルの字句でエスケープになる
        try:
            self.blocked(f"git apply {name}")
            self.blocked(f"patch -p1 < {name}")
        finally:
            os.unlink(f.name)

    def test_allow(self):
        self.allowed("git checkout -b feature origin/main")
        self.allowed("git restore uta_docs/wiki/architecture/dev-workflow.md")
        self.allowed("git rm uta_docs/wiki/old.md")
        self.allowed("git diff origin/main -- .github/workflows tools/gate")
        self.allowed("git show HEAD:.claude/settings.json")
        self.allowed("git log --oneline -- tools/gate")
        self.allowed("git apply <<'EOF'\n"
                     "diff --git a/docs/a.md b/docs/a.md\n--- a/docs/a.md\n+++ b/docs/a.md\n"
                     "@@ -1 +1 @@\n-a\n+see .github/workflows/gate.yml\nEOF")

    def test_unknown_patch_falls_back(self):
        """中身の分からないパッチ（パイプ）は、従来の判定に倒す。"""
        self.allowed("git diff stash@{0} | git apply")
        self.blocked("git diff other -- tools/gate | git apply")


class InlineCode(Base):
    def test_block(self):
        self.blocked("python3 -c \"open('.github/workflows/ci.yml', 'w').write('')\"")
        self.blocked("python -c 'import pathlib; pathlib.Path(\".claude/settings.json\").write_text(\"{}\")'")
        self.blocked("python3 -c \"import os; os.remove('tools/gate/gatelib.py')\"")
        self.blocked("python3 -c \"import shutil; shutil.rmtree('tools/gate')\"")
        self.blocked("node -e \"require('fs').unlinkSync('.github/workflows/ci.yml')\"")
        self.blocked("ruby -e \"File.write('tools/gate/x.py', '')\"")
        self.blocked("perl -e 'open(my $f, \">\", \".github/workflows/x.yml\")'")
        self.blocked("awk '{print > \".github/workflows/x.yml\"}' in.txt")
        self.blocked("bash -c 'rm -rf tools/gate'")
        self.blocked("sh -c \"echo x > .claude/settings.json\"")
        self.blocked("eval 'rm .github/workflows/ci.yml'")

    def test_allow(self):
        self.allowed("python3 -c \"print(open('.github/workflows/gate.yml').read())\"")
        self.allowed("python3 -c \"import yaml; yaml.safe_load(open('tools/gate/x.yml'))\"")
        self.allowed("python3 -c 'open(\"notes.md\", \"a\").write(\"`.github/workflows/gate.yml` を直す\\n\")'")
        self.allowed("bash -c 'cat .github/workflows/gate.yml'")
        self.allowed("python3 -I .claude/skills/linting-wiki/lint_wiki.py")
        # exec_module はシェルを呼ばない（実装中に当たった誤検知）
        self.allowed("python3 - <<'EOF'\nimport importlib.util\n"
                     "s = importlib.util.spec_from_file_location('g', 'guard-bash.py')\n"
                     "g = importlib.util.module_from_spec(s); s.loader.exec_module(g)\n"
                     "print(g.protected_writes('rm -rf .github/workflows'))\nEOF")


class Unknown(Base):
    """書き込み先が分からないものは、従来の判定に倒す。"""

    def test_block(self):
        self.blocked("P=.github/workflows; rm $P/ci.yml")
        self.blocked('D=tools/gate; echo x > "$D/x.py"')
        self.blocked("echo .github/workflows/ci.yml | xargs rm")
        self.blocked("cat script.py | python3  # writes .github/workflows/x > y")

    def test_allow(self):
        self.allowed('echo "$HOME" > /tmp/out')
        self.allowed("rm -rf $TMPDIR/x")
        self.allowed("ls | xargs wc -l")


class Hook(unittest.TestCase):
    """hook として起動したとき（標準入力の JSON・終了コード）。"""

    def run_hook(self, cmd: str) -> subprocess.CompletedProcess:
        return subprocess.run([sys.executable, "-I", str(HERE / "guard-bash.py")],
                              input=json.dumps({"tool_input": {"command": cmd}}),
                              capture_output=True, text=True, encoding="utf-8", timeout=60)

    def test_exit_codes(self):
        r = self.run_hook("rm -rf .github/workflows")
        self.assertEqual(r.returncode, 2)
        self.assertIn(".github/workflows", r.stderr)
        self.assertEqual(self.run_hook("echo '.github/workflows/gate.yml' > notes.md").returncode, 0)
        self.assertEqual(self.run_hook("git commit --no-verify -m x").returncode, 2)


if __name__ == "__main__":
    unittest.main()
