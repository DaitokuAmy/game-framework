"""Run integration checks and return bounded, actionable workflow diagnostics."""

from pathlib import Path
import re
import subprocess
import tempfile
import xml.etree.ElementTree as ET


DIAGNOSTIC = re.compile(
    r"^(?:(?P<path>.+?)\((?P<location>[\d, ]+)\):\s*)?"
    r"(?P<severity>error|warning) (?P<id>[A-Z]+\d+):\s*(?P<message>.+)$"
)
IMPLEMENTATION_STEPS = ("implement_logic", "implement_view", "integrate")


def integration_inputs(root, events):
    latest = {event["step"]: event for event in events if event["outcome"] in ("ready", "passed")}
    paths = set()
    for step in IMPLEMENTATION_STEPS:
        for artifact in latest.get(step, {}).get("artifacts", []):
            path = (root / artifact).resolve()
            if path.is_relative_to(root) and path.suffix.lower() == ".cs" and path.is_file():
                paths.add(path.relative_to(root).as_posix())
    return sorted(paths), latest["integrate"].get("tests", [])


def execute_command(root, arguments, log, timeout):
    try:
        with log.open("wb") as stream:
            return subprocess.run(
                arguments, cwd=root, stdout=stream, stderr=subprocess.STDOUT,
                timeout=timeout, check=False,
            ).returncode
    except (OSError, subprocess.TimeoutExpired) as error:
        raise ValueError(f"{arguments[0]} could not complete. See {log}. {error}") from error


def cli_error(log, fallback):
    with log.open(encoding="utf-8-sig", errors="replace") as stream:
        return next((line.strip()[:500] for line in stream if line.startswith("Error: ")), fallback)


def diagnostics_from_log(root, log, paths):
    diagnostics = {}
    if not log.is_file():
        return diagnostics
    path_keys = {str((root / path).resolve()).casefold() for path in paths}
    with log.open(encoding="utf-8-sig", errors="replace") as stream:
        for line in stream:
            match = DIAGNOSTIC.match(line.strip())
            if not match:
                continue
            diagnostic = match.groupdict()
            source = diagnostic["path"]
            source_path = (root / source.replace("\\", "/")).resolve() if source else None
            if diagnostic["severity"] != "error" and diagnostic["id"] not in {"AD0001", "CS8032", "CS9057"}:
                if not (diagnostic["id"].startswith(("GFSG", "GFC")) and source_path
                        and str(source_path).casefold() in path_keys):
                    continue
            if source_path and source_path.is_relative_to(root):
                source = source_path.relative_to(root).as_posix()
            location = f"{source}:{diagnostic['location']} " if source else ""
            message = " ".join(diagnostic["message"].split())
            diagnostics[f"{location}{diagnostic['id']} {message}"] = (
                diagnostic["severity"] == "error" or diagnostic["id"] in {"AD0001", "CS8032", "CS9057"}
            )
    return diagnostics


def test_result(report):
    try:
        run = ET.parse(report).getroot()
        passed, failed = (int(run.attrib[key]) for key in ("passed", "failed"))
    except (OSError, ET.ParseError, KeyError, ValueError):
        return False, ["Unity Test Runner の有効な NUnit XML 結果がありません。"]
    failures = []
    for case in run.iter("test-case"):
        if case.get("result") != "Failed":
            continue
        name = case.get("fullname") or case.get("name") or "unknown test"
        message = " ".join((case.findtext("failure/message") or "").split())
        failures.append(f"{name}: {message}")
    if passed == 0 and failed == 0:
        failures.append("成功・失敗として実行されたテストが0件です。対象フィルターを確認してください。")
    if failed and not failures:
        failures.append(f"失敗テスト {failed} 件。")
    outcome = run.get("result")
    if outcome != "Passed" and not failures:
        failures.append(f"Unity Test Runner の結果: {outcome or '不明'}。")
    return outcome == "Passed" and passed > 0 and failed == 0, failures


def verify_integration(root, events, timeout):
    paths, tests = integration_inputs(root, events)
    log_root = root / "Library" / "WorkflowVerification"
    log_root.mkdir(parents=True, exist_ok=True)
    logs = Path(tempfile.mkdtemp(prefix="integration-", dir=log_root))
    print(f"Integration verification logs: {logs}", flush=True)

    def result(outcome, stage, diagnostics=()):
        items = list(dict.fromkeys(diagnostics))
        lines = [f"{stage}: {'成功' if outcome == 'passed' else '失敗'}"]
        lines.extend(f"- {item[:500]}" for item in items[:10])
        if len(items) > 10:
            lines.append(f"- ほか {len(items) - 10} 件")
        return {"outcome": outcome, "summary": "\n".join(lines), "artifacts": []}

    if paths:
        # -File forwards the remainder as positional arguments to the formatter.
        formatter = root / "tools/develop/format-csharp.ps1"
        command = ["pwsh", "-NoProfile", "-File", str(formatter), *(str(root / path) for path in paths)]
        log = logs / "format.log"
        if execute_command(root, command, log, timeout):
            message = log.read_text(encoding="utf-8", errors="replace").strip()
            return result("failed", "C# 整形", [message[-500:] or "CleanupCode が異常終了しました。"])

        checker = root / "tools/develop/roslyn/GameFramework.CodingCheck/GameFramework.CodingCheck.csproj"
        command = ["dotnet", "run", "--project", str(checker), "-c", "Release", "--",
                   "--fix", *(str(root / path) for path in paths)]
        log = logs / "coding.log"
        code = execute_command(root, command, log, timeout)
        coding = diagnostics_from_log(root, log, paths)
        if code == 1 and coding and not any(coding.values()):
            return result("coding_issue", "C# コーディング規約", coding)
        if code or coding:
            raise ValueError(f"C# coding checker failed to run (exit {code}). See {log}.")

    compile_log = logs / "compiler.log"
    command = ["unity", "run", ".", "--timeout", str(timeout), "--log-file", str(compile_log),
               "--no-tail", "--", "-nographics"]
    cli_log = logs / "unity-run.log"
    code = execute_command(root, command, cli_log, timeout + 30)
    if not compile_log.is_file():
        reason = cli_error(cli_log, f"Unity CLI exited with {code} without an Editor log.")
        raise ValueError(f"{reason} See {cli_log}.")
    diagnostics = diagnostics_from_log(root, compile_log, paths)
    if code or any(diagnostics.values()):
        return result("failed", "Unity コンパイル・Roslyn", diagnostics or [cli_error(
            cli_log, f"Unity CLI 終了コード {code}。コンパイル診断を取得できませんでした。"
        )])

    for index, selection in enumerate(tests or [{"mode": "EditMode", "filter": ""}], start=1):
        report = logs / f"tests-{index}.xml"
        log = logs / f"tests-{index}.log"
        command = ["unity", "test", ".", "--mode", selection["mode"], "--output", str(report),
                   "--timeout", str(timeout)]
        command.extend(["--filter", selection["filter"]] if selection["filter"] else ["--affected"])
        code = execute_command(root, command, log, timeout + 30)
        passed, failures = test_result(report)
        if code or not passed:
            if code and not report.is_file():
                failures.append(cli_error(log, f"Unity Test Runner 終了コード {code}。"))
            failures.extend(diagnostics_from_log(root, log, paths))
            items = failures or [
                f"Unity Test Runner 終了コード {code}。"
            ]
            return result("failed", f"関連テスト {selection['mode']}", [*items, *diagnostics])

    return result("passed", "C# 整形・Unity コンパイル・Roslyn・関連テスト", diagnostics)
