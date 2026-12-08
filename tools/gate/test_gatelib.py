"""gatelib の単体テスト。python3 -I -m unittest discover -s tools/gate -p 'test_*.py'"""
import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import gatelib  # noqa: E402
from gatelib import ChangedFile as F  # noqa: E402

PLAN = "uta_docs/plans/2026-12-09-sample.md"


def blocks(accept="dotnet test --project shared/Uta.Shared.Domain.Tests",
           scope="shared/Uta.Shared.Domain/Gacha/**\nshared/Uta.Shared.Domain.Tests/Gacha/**",
           stop="- 仕様と食い違った",
           wiki="uta_docs/wiki/architecture/lesson-phases.md"):
    return (f"```gate-accept\n{accept}\n```\n\n```gate-scope\n{scope}\n```\n\n"
            f"```gate-stop\n{stop}\n```\n\n```gate-wiki\n{wiki}\n```\n")


def plan_text(status="ready", **kw):
    return f"---\ntitle: 実装計画: x\nstatus: {status}\nupdated: 2026-12-09\nspec: a.md\n---\n\n# x\n\n" + blocks(**kw)


def run(body, files, base=None, head=None, labels=()):
    base = base or {}
    head = head or {}
    return gatelib.evaluate(body, list(labels), files, base.get, head.get)


OK_FILES = [
    F("shared/Uta.Shared.Domain/Gacha/A.cs", "added"),
    F("shared/Uta.Shared.Domain.Tests/Gacha/ATests.cs", "added", patch="+    [Fact]\n+    public void A() {}"),
    F("uta_docs/wiki/architecture/lesson-phases.md", "modified"),
    F(PLAN, "modified"),
]


class GlobTests(unittest.TestCase):
    def test_double_star_spans_folders(self):
        self.assertTrue(gatelib.matches("server/a/b/c.cs", ["server/**"]))
        self.assertTrue(gatelib.matches("a/b/.editorconfig", ["**/.editorconfig"]))
        self.assertTrue(gatelib.matches(".editorconfig", ["**/.editorconfig"]))

    def test_single_star_stays_in_folder(self):
        self.assertTrue(gatelib.matches("server/a.cs", ["server/*.cs"]))
        self.assertFalse(gatelib.matches("server/x/a.cs", ["server/*.cs"]))


class EvaluateTests(unittest.TestCase):
    def test_plan_in_main_and_all_in_scope_passes(self):
        v = run(f"計画: {PLAN}\n", OK_FILES, base={PLAN: plan_text()}, head={PLAN: plan_text(status="done")})
        self.assertTrue(v.ok, gatelib.render(v))
        self.assertIn("main の版", v.source)

    def test_inline_blocks_in_body_pass(self):
        files = [f for f in OK_FILES if f.filename != PLAN]
        v = run("small fix\n" + blocks(), files)
        self.assertTrue(v.ok, gatelib.render(v))

    def test_missing_blocks_fail(self):
        v = run("no blocks", OK_FILES[:1])
        self.assertFalse(v.ok)
        self.assertTrue(any("必須の項目" in e for e in v.errors))

    def test_out_of_scope_fails(self):
        files = OK_FILES + [F("server/Uta.Server/X.cs", "modified")]
        v = run(f"計画: {PLAN}", files, base={PLAN: plan_text()}, head={PLAN: plan_text()})
        self.assertTrue(any("範囲の外" in e and "server/Uta.Server/X.cs" in e for e in v.errors))

    def test_renamed_from_outside_scope_fails(self):
        files = [F("shared/Uta.Shared.Domain/Gacha/B.cs", "renamed", previous_filename="server/B.cs"),
                 F("uta_docs/wiki/architecture/lesson-phases.md", "modified")]
        v = run(blocks(), files)
        self.assertTrue(any("server/B.cs" in e for e in v.errors))

    def test_broad_scope_is_rejected(self):
        v = run(blocks(scope="**"), OK_FILES[:3])
        self.assertTrue(any("全部を許す" in e for e in v.errors))

    def test_spec_change_needs_human(self):
        files = OK_FILES + [F("uta_docs/wiki/systems/gacha.md", "modified")]
        v = run(blocks(scope="shared/**\nuta_docs/wiki/systems/gacha.md"), files)
        self.assertTrue(any("ゲームの仕様" in h for h in v.human))

    def test_adr_change_needs_human(self):
        v = run(blocks(), [F("uta_docs/wiki/decisions/0099-x.md", "added")])
        self.assertTrue(any("ADR" in h for h in v.human))

    def test_gate_and_workflow_changes_need_human(self):
        for path in (".github/workflows/ci.yml", "tools/gate/gatelib.py", ".claude/settings.json", "CLAUDE.md",
                     "server/.editorconfig", "Directory.Build.props"):
            v = run(blocks(), [F(path, "modified")])
            self.assertTrue(v.human, path)

    def test_label_blocks_merge(self):
        files = [f for f in OK_FILES if f.filename != PLAN]
        v = run(blocks(), files, labels=["needs-human"])
        self.assertFalse(v.ok)
        self.assertTrue(v.human)

    def test_changing_plan_blocks_in_pr_needs_human(self):
        head = plan_text(scope="shared/**")
        v = run(f"計画: {PLAN}", OK_FILES, base={PLAN: plan_text()}, head={PLAN: head})
        self.assertTrue(any("4 項目" in h for h in v.human))

    def test_new_plan_with_code_fails(self):
        v = run(f"計画: {PLAN}", OK_FILES, head={PLAN: plan_text()})
        self.assertTrue(any("main にない" in e for e in v.errors))

    def test_plan_only_pr_passes(self):
        body = blocks(accept="python3 -I .claude/skills/linting-wiki/lint_wiki.py", scope=PLAN,
                      wiki="none")
        v = run(body, [F(PLAN, "added")], head={PLAN: plan_text()})
        self.assertTrue(v.ok, gatelib.render(v))

    def test_ready_plan_without_blocks_fails(self):
        body = blocks(accept="python3 -I .claude/skills/linting-wiki/lint_wiki.py", scope=PLAN, wiki="none")
        text = "---\ntitle: t\nstatus: ready\nupdated: 2026-12-09\nspec: a\n---\n# t\n"
        v = run(body, [F(PLAN, "added")], head={PLAN: text})
        self.assertTrue(any("ready の計画" in e for e in v.errors))

    def test_wiki_target_without_diff_fails(self):
        files = [f for f in OK_FILES if not f.filename.startswith("uta_docs/")]
        v = run(blocks(), files)
        self.assertTrue(any("差分がない" in e for e in v.errors))

    def test_wiki_none_with_code_fails(self):
        v = run(blocks(wiki="none"), OK_FILES[:2])
        self.assertTrue(any("none" in e for e in v.errors))

    def test_test_skip_needs_human(self):
        files = [F("shared/Uta.Shared.Domain.Tests/Gacha/ATests.cs", "modified",
                   patch='-    [Fact]\n+    [Fact(Skip = "later")]'),
                 F("uta_docs/wiki/architecture/lesson-phases.md", "modified")]
        v = run(blocks(), files)
        self.assertTrue(any("Skip" in h for h in v.human))

    def test_removed_test_needs_human(self):
        files = [F("shared/Uta.Shared.Domain.Tests/Gacha/ATests.cs", "removed"),
                 F("uta_docs/wiki/architecture/lesson-phases.md", "modified")]
        v = run(blocks(), files)
        self.assertTrue(any("消している" in h for h in v.human))

    def test_fewer_test_attributes_needs_human(self):
        files = [F("shared/Uta.Shared.Domain.Tests/Gacha/ATests.cs", "modified",
                   patch="-    [Fact]\n-    public void A() {}\n-    [Theory]\n+    [Theory]"),
                 F("uta_docs/wiki/architecture/lesson-phases.md", "modified")]
        v = run(blocks(), files)
        self.assertTrue(any("減っている" in h for h in v.human))

    def test_accept_rejects_shell_and_unknown_commands(self):
        for cmd in ("dotnet test; curl x", "rm -rf /", "unity recompile"):
            v = run(blocks(accept=cmd), OK_FILES[:3])
            self.assertTrue(any("受け入れ条件" in e for e in v.errors), cmd)

    def test_local_accept_needs_local_section(self):
        body = blocks(accept="local: unity recompile")
        v = run(body, OK_FILES[:3])
        self.assertTrue(any("ローカル検証" in e for e in v.errors))
        v = run(body + "\n## ローカル検証\n\n- `unity recompile`: エラー 0\n", OK_FILES[:3])
        self.assertTrue(v.ok, gatelib.render(v))


class AcceptParseTests(unittest.TestCase):
    def test_allowed(self):
        cmds = gatelib.parse_accept(["dotnet test --project server/Uta.Server.Tests --filter Gacha",
                                     "- `dotnet build Uta.slnx`"])
        self.assertEqual([c.error for c in cmds], ["", ""])
        self.assertEqual(cmds[1].argv, ["dotnet", "build", "Uta.slnx"])


if __name__ == "__main__":
    unittest.main()
