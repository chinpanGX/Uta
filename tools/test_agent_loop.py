"""agent_loop の計画の選び方のテスト。python -I -m unittest discover -s tools -p 'test_agent_loop.py'"""
import sys
import tempfile
import unittest
from pathlib import Path
from unittest import mock

sys.path.insert(0, str(Path(__file__).resolve().parent))
import agent_loop  # noqa: E402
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


class LoopTests(unittest.TestCase):
    IDLE = (None, None, "キューが空")
    PLAN = (None, "2026-12-01-a.md", "")

    def run_main(self, *argv, work):
        with mock.patch.object(sys, "argv", ["agent_loop.py", *argv]), \
                mock.patch.object(agent_loop, "find_work", side_effect=work), \
                mock.patch.object(agent_loop, "run_session") as session, \
                mock.patch.object(agent_loop.time, "sleep") as sleep:
            return agent_loop.main(), session.call_count, sleep.call_count

    def test_watch_waits_until_work_appears(self):
        work = [self.IDLE, RuntimeError("gh pr list: 通信エラー"), self.PLAN, self.PLAN]
        self.assertEqual(self.run_main("--watch", "--max-runs", "2", work=work), (0, 2, 2))

    def test_without_watch_stops_when_idle_or_failing(self):
        self.assertEqual(self.run_main(work=[self.IDLE]), (0, 0, 0))
        with self.assertRaises(RuntimeError):
            self.run_main(work=[RuntimeError("x")])

    def test_dirty_checkout_stops_with_error(self):
        self.assertEqual(self.run_main(work=[(None, None, "コミットしていない変更がある")]), (1, 0, 0))


if __name__ == "__main__":
    unittest.main()
