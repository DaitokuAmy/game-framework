"""Regression tests for the workflow's verification dispatch and diagnostics."""

from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

from integration_verification import verify_integration
from run_workflow import execute, prompt_for


class IntegrationVerificationTests(unittest.TestCase):
    def test_runner_step_invokes_ai_only_for_next_review(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            workflow = {
                "steps": {
                    "verify_integration": {
                        "runner": "integration_verification", "next": {"passed": "review"},
                    },
                    "review": {
                        "agent": "primary", "skills": [], "task": "Review", "output": "Decision",
                        "next": {"passed": "complete"},
                    },
                },
                "end": {"complete": "Complete"},
                "revision_outcomes": [],
                "max_revisions": 2,
                "backlog": {"index": "README.md", "status": {"started": "Started", "complete": "Complete"}},
            }
            state = {"current": "verify_integration", "terminal": None, "retrospective_done": True,
                     "events": [], "revisions": {}}
            calls = []

            def invoke(_agent, _outcomes, prompt, _reports_tests, record_usage):
                calls.append(prompt)
                record_usage({"input_tokens": 90, "cached_input_tokens": 50, "output_tokens": 10})
                return {"outcome": "passed", "summary": "reviewed", "artifacts": []}

            verified = {"outcome": "passed", "summary": "compact result", "artifacts": []}
            with patch("run_workflow.verify_integration", return_value=verified) as runner:
                code = execute(root, workflow, {}, root, {"target": "sample-game", "feature": "test"},
                               root / "state.json", state, invoke)
            runner.assert_called_once()
            self.assertEqual(code, 0)
            self.assertEqual(len(calls), 1)
            self.assertEqual(calls[0].count("compact result"), 1)
            self.assertEqual(state["token_usage"]["attempts"][0]["usage"]["input_tokens"], 0)
            self.assertEqual(state["token_usage"]["by_step"]["verify_integration"]["timed_attempts"], 1)
            self.assertEqual(state["token_usage"]["attempts"][1]["usage"]["input_tokens"], 90)

    def test_orders_commands_and_reports_only_scoped_warning(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            source = root / "Changed.cs"
            source.touch()
            calls = []

            def execute(_root, arguments, log, _timeout):
                calls.append(arguments)
                if arguments[:2] == ["unity", "run"]:
                    compiler_log = Path(arguments[arguments.index("--log-file") + 1])
                    compiler_log.write_text(
                        "Changed.cs(4,2): warning GFSG001: actionable\n"
                        "Changed.cs(4,2): warning GFSG001: actionable\n"
                        "Unrelated.cs(2,1): warning GFSG002: unrelated\n"
                        "Changed.cs(7,1): warning CS0168: unrelated warning\n", encoding="utf-8",
                    )
                if "test" in arguments:
                    report = Path(arguments[arguments.index("--output") + 1])
                    report.write_text('<test-run result="Passed" passed="1" failed="0" />', encoding="utf-8")
                return 0

            events = [{"step": "integrate", "outcome": "passed", "artifacts": ["Changed.cs"],
                       "tests": [{"mode": "EditMode", "filter": "Fixture"}]}]
            with patch("integration_verification.execute_command", side_effect=execute):
                result = verify_integration(root, events, 30)
            self.assertEqual([call[0] for call in calls], ["pwsh", "dotnet", "unity", "unity"])
            self.assertEqual(calls[0][-1], str(source))
            self.assertEqual(calls[1][-2:], ["--fix", str(source)])
            self.assertEqual(calls[3][-2:], ["--filter", "Fixture"])
            self.assertEqual(result["outcome"], "passed")
            self.assertEqual(result["summary"].count("GFSG001"), 1)
            self.assertNotIn("unrelated", result["summary"])

    def test_coding_violation_routes_to_repair_before_unity_compiles(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            (root / "Changed.cs").touch()
            events = [{"step": "integrate", "outcome": "passed", "artifacts": ["Changed.cs"], "tests": []}]
            calls = []

            def execute(_root, arguments, log, _timeout):
                calls.append(arguments[0])
                if arguments[0] == "dotnet":
                    log.write_text("GFC001 automatically fixed: 1\n"
                                   "Changed.cs(3,1): warning GFC002: Add a parameter description.\n", encoding="utf-8")
                    return 1
                return 0

            with patch("integration_verification.execute_command", side_effect=execute):
                result = verify_integration(root, events, 30)
            self.assertEqual(calls, ["pwsh", "dotnet"])
            self.assertEqual(result["outcome"], "coding_issue")
            self.assertIn("Changed.cs:3,1 GFC002", result["summary"])
            self.assertNotIn("GFC001", result["summary"])

    def test_coding_repair_prompt_uses_only_latest_diagnostics(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            events = [
                {"step": "integrate", "outcome": "passed", "summary": "unrelated integration history", "artifacts": []},
                {"step": "verify_integration", "outcome": "coding_issue", "summary": "Old.cs GFC001", "artifacts": []},
                {"step": "verify_integration", "outcome": "coding_issue", "summary": "Changed.cs GFC002", "artifacts": []},
            ]
            step = {"skills": [], "task": "修正", "output": "修正差分"}
            prompt = prompt_for(root, step, "repair_coding", {}, root, {"events": events}, {}, {})
            self.assertIn("Changed.cs GFC002", prompt)
            self.assertNotIn("Old.cs GFC001", prompt)
            self.assertNotIn("unrelated integration history", prompt)

    def test_compiler_failure_does_not_run_tests(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)

            def execute(_root, arguments, log, _timeout):
                report = Path(arguments[arguments.index("--log-file") + 1])
                report.write_text("A.cs(1,1): error CS1002: expected token\n", encoding="utf-8")
                return 1

            events = [{"step": "integrate", "outcome": "passed", "artifacts": [], "tests": []}]
            with patch("integration_verification.execute_command", side_effect=execute) as command:
                result = verify_integration(root, events, 30)
            command.assert_called_once()
            self.assertEqual(result["outcome"], "failed")
            self.assertIn("A.cs:1,1 CS1002", result["summary"])

    def test_zero_executed_tests_fails(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)

            def execute(_root, arguments, log, _timeout):
                if "run" in arguments:
                    Path(arguments[arguments.index("--log-file") + 1]).touch()
                else:
                    report = Path(arguments[arguments.index("--output") + 1])
                    report.write_text('<test-run result="Passed" passed="0" failed="0" />', encoding="utf-8")
                    self.assertIn("--affected", arguments)
                return 0

            events = [{"step": "integrate", "outcome": "passed", "artifacts": [], "tests": []}]
            with patch("integration_verification.execute_command", side_effect=execute):
                result = verify_integration(root, events, 30)
            self.assertEqual(result["outcome"], "failed")
            self.assertIn("0件", result["summary"])
