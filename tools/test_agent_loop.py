"""agent_loop の計画の選び方のテスト。python -I -m unittest discover -s tools -p 'test_agent_loop.py'"""
import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from agent_loop import enqueue, next_brief, pick, read_meta  # noqa: E402


def plan(status, auto="true", after=""):
    return {"status": status, "auto": auto, "after": after}


class PickTests(unittest.TestCase):
    def test_takes_first_ready_auto_plan_by_name(self):
        plans = {"2026-12-02-b.md": plan("ready"), "2026-12-01-a.md": plan("ready"), "2026-11-01-x.md": plan("ready", auto="")}
        self.assertEqual(pick(plans, set(), {}, 2)[0], "2026-12-01-a.md")

    def test_waits_for_after_and_open_pr(self):
        plans = {"2026-12-01-a.md": plan("ready"), "2026-12-02-b.md": plan("ready", after="2026-12-01-a.md")}
        name, skipped = pick(plans, {"2026-12-01-a.md"}, {}, 2)
        self.assertIsNone(name)
        self.assertIn("PR", skipped["2026-12-01-a.md"])
        self.assertIn("前提", skipped["2026-12-02-b.md"])
        plans["2026-12-01-a.md"] = plan("done")
        self.assertEqual(pick(plans, set(), {}, 2)[0], "2026-12-02-b.md")

    def test_resumes_in_progress_and_caps_attempts(self):
        plans = {"2026-12-01-a.md": plan("in-progress"), "2026-12-02-d.md": plan("draft")}
        self.assertEqual(pick(plans, set(), {}, 2)[0], "2026-12-01-a.md")
        name, skipped = pick(plans, set(), {"2026-12-01-a.md": 2}, 2)
        self.assertIsNone(name)
        self.assertIn("draft", skipped["2026-12-02-d.md"])

    def test_read_meta(self):
        meta = read_meta("---\ntitle: 実装計画: x\nstatus: ready\nauto: true\nafter: a.md, b.md\n---\n# 本文\nauto: false\n")
        self.assertEqual((meta["status"], meta["auto"], meta["after"]), ("ready", "true", "a.md, b.md"))
        self.assertEqual(read_meta("# frontmatter なし"), {})


class QueueTests(unittest.TestCase):
    def test_enqueue_then_oldest_first(self):
        with tempfile.TemporaryDirectory() as d:
            q = Path(d) / "queue"
            self.assertIsNone(next_brief(q))
            first = enqueue(q, "plan-mid-scenario", "/uta-plan 中級シナリオ")
            (q / "20000101-000000-older.md").write_text("x", encoding="utf-8")
            self.assertEqual(next_brief(q).name, "20000101-000000-older.md")
            self.assertEqual(first.read_text(encoding="utf-8"), "/uta-plan 中級シナリオ")
            with self.assertRaises(ValueError):
                enqueue(q, "日本語", "x")
            with self.assertRaises(ValueError):
                enqueue(q, "ok", "  ")


if __name__ == "__main__":
    unittest.main()
