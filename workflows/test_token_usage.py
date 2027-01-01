"""Regression coverage for workflow token accounting."""

import json
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

from run_workflow import execute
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
            {"step": "review", "usage": None},
            {"step": "review", "usage": {"input_tokens": 200, "cached_input_tokens": 30, "output_tokens": 10}},
            {"step": "retrospective", "usage": {"input_tokens": 10, "cached_input_tokens": 4, "output_tokens": 3}},
        ]
        summary = summarize_attempts(attempts)
        self.assertEqual(summary["by_step"]["review"]["total_tokens"], 330)
        self.assertEqual(summary["total"], {
            "attempts": 4, "unmeasured_attempts": 1, "input_tokens": 310,
            "cached_input_tokens": 109, "output_tokens": 33, "total_tokens": 343,
        })
        self.assertIn("小計", token_usage_table(attempts))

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

            with self.assertRaisesRegex(ValueError, "invalid response"):
                execute(root, workflow, {}, root, fields, state_path, state, failed)
            saved = json.loads(state_path.read_text(encoding="utf-8"))
            self.assertEqual(saved["token_usage"]["attempts"][0]["status"], "failed")
            self.assertEqual(execute(root, workflow, {}, root, fields, state_path, saved, passed), 0)
            stored = json.loads(state_path.read_text(encoding="utf-8"))["token_usage"]
            self.assertEqual(stored["total"]["total_tokens"], 250)
            self.assertEqual(stored["total"]["attempts"], 2)
