"""Regression coverage for workflow token accounting."""

import json
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

from run_workflow import execute, prompt_for, update_report
from token_usage import codex_usage, summarize_attempts, token_usage_table


class TokenUsageTests(unittest.TestCase):
    def test_extracts_actual_usage_from_completed_turns(self):
        counts = {"input_tokens": 100, "cached_input_tokens": 80, "output_tokens": 11}
        sample = json.dumps({"type": "turn.completed", "usage": counts})
        self.assertEqual(codex_usage(["startup notice", '{"type":"turn.started"}', sample, sample]), {
            "input_tokens": 200, "cached_input_tokens": 160, "output_tokens": 22,
        })
        self.assertIsNone(codex_usage(['{"type":"turn.failed"}']))
        self.assertIsNone(codex_usage(['{"type":"turn.completed","usage":{"input_tokens":true}}']))

    def test_sums_attempts_without_double_counting_cache_or_missing_usage(self):
        attempts = [
            {"step": "review", "usage": {"input_tokens": 100, "cached_input_tokens": 75, "output_tokens": 20}},
            {"step": "review", "usage": None, "elapsed_ms": 1250},
            {"step": "review", "usage": {"input_tokens": 200, "cached_input_tokens": 30, "output_tokens": 10}},
            {"step": "retrospective", "elapsed_ms": 250,
             "usage": {"input_tokens": 10, "cached_input_tokens": 4, "output_tokens": 3}},
        ]
        summary = summarize_attempts(attempts)
        self.assertEqual(summary["by_step"]["review"]["total_tokens"], 330)
        self.assertEqual(summary["total"], {
            "attempts": 4, "unmeasured_attempts": 1, "input_tokens": 310,
            "cached_input_tokens": 109, "output_tokens": 33, "total_tokens": 343,
            "timed_attempts": 2, "elapsed_ms": 1500,
        })
        table = token_usage_table(attempts)
        self.assertIn("小計", table)
        self.assertIn("1.250", table)
        self.assertIn("1.500", table)
        self.assertIn("未計測の 2 試行", table)
        self.assertIn("| — | — | — | — | — |", token_usage_table([{"step": "old", "usage": None}]))

    def test_prompt_preserves_pbi_and_history_without_repeating_generated_report(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory).resolve()
            index = root / "README.md"
            index.write_text("冒頭", encoding="utf-8")
            update_report(index, "old report")
            index.write_text(index.read_text(encoding="utf-8") + "末尾の合意", encoding="utf-8")
            update_report(index, "要修正 [A](A.md)")
            step = {"skills": [], "task": "Review", "output": "Decision"}
            workflow = {"backlog": {"index": "README.md", "status": {"started": "進行中"}}, "max_revisions": 2}
            events = [
                {"step": "review", "outcome": "changes_requested", "summary": "要修正", "artifacts": ["A.md"]},
                {"step": "design", "outcome": "ready", "summary": "修正済み", "artifacts": ["A.md"]},
            ]
            state = {"current": "review", "terminal": None, "revisions": {"design": 1}, "events": events}
            args = (root, step, "review", {"target": "sample-game", "feature": "test"}, root, state, {}, workflow)
            self.assertIn("tasks.md", prompt_for(*args))
            pbi = root / "pbi.json"
            record = {"tasks": [{"id": "001", "name": "修正する"}], "acceptance": ["条件\n詳細"]}
            pbi.write_text(json.dumps(record, indent=2), encoding="utf-8-sig")
            prompt = prompt_for(*args)
            self.assertIn("冒頭", prompt)
            self.assertIn("末尾の合意", prompt)
            self.assertIn("1 / 2", prompt)
            self.assertEqual(prompt.count("要修正"), 1)
            self.assertEqual(json.loads(prompt.split("\npbi.json\n")[1].splitlines()[0]), record)
            self.assertEqual(json.loads(prompt.splitlines()[-1]), events)
            self.assertIn("要修正 [A](A.md)", index.read_text(encoding="utf-8"))
            pbi.write_text('{"tasks":["再開時の追加"]}', encoding="utf-8")
            self.assertIn("再開時の追加", prompt_for(*args))

    def test_failed_attempt_survives_resume_and_accumulates(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            state_path = root / ".workflow-state.json"
            workflow = {
                "steps": {"review": {"agent": "primary", "skills": [], "task": "Review", "output": "Decision",
                                     "next": {"passed": "complete"}}},
                "end": {"complete": "Complete"},
                "revision_outcomes": [],
                "max_revisions": 2,
                "backlog": {"status": {"started": "Started", "complete": "Complete"}, "index": "README.md"},
            }
            state = {"current": "review", "terminal": None, "retrospective_done": True,
                     "events": [], "revisions": {}}
            fields = {"target": "sample-game", "feature": "test"}
            counts = {"input_tokens": 100, "cached_input_tokens": 50, "output_tokens": 25}

            def failed(*args):
                args[-1](counts)
                raise ValueError("invalid response")

            def passed(*args):
                args[-1](counts)
                return {"outcome": "passed", "summary": "reviewed", "artifacts": []}

            with patch("run_workflow.time.monotonic", side_effect=[10, 11.5]), self.assertRaisesRegex(
                ValueError, "invalid response"
            ):
                execute(root, workflow, {}, root, fields, state_path, state, failed)
            saved = json.loads(state_path.read_text(encoding="utf-8"))
            self.assertEqual(saved["token_usage"]["attempts"][0]["status"], "failed")
            self.assertEqual(saved["token_usage"]["attempts"][0]["elapsed_ms"], 1500)
            self.assertEqual(execute(root, workflow, {}, root, fields, state_path, saved, passed), 0)
            stored = json.loads(state_path.read_text(encoding="utf-8"))["token_usage"]
            self.assertEqual(stored["total"]["total_tokens"], 250)
            self.assertEqual(stored["total"]["attempts"], 2)
            self.assertEqual(stored["total"]["timed_attempts"], 2)
