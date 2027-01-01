"""Summarize Codex CLI token counts and workflow execution time."""

import json


COUNTERS = ("input_tokens", "cached_input_tokens", "output_tokens")
ZERO_USAGE = dict.fromkeys(COUNTERS, 0)


def codex_usage(lines):
    usage = ZERO_USAGE.copy()
    found = False
    for line in lines:
        try:
            event = json.loads(line)
        except json.JSONDecodeError:
            continue
        if not isinstance(event, dict) or event.get("type") != "turn.completed":
            continue
        counts = event.get("usage")
        if not isinstance(counts, dict) or any(
            type(counts.get(key)) is not int or counts[key] < 0 for key in COUNTERS
        ) or counts["cached_input_tokens"] > counts["input_tokens"]:
            return None
        for key in COUNTERS:
            usage[key] += counts[key]
        found = True
    return usage if found else None


def summarize_attempts(attempts):
    by_step = {}
    empty = {"attempts": 0, "unmeasured_attempts": 0, "timed_attempts": 0, "elapsed_ms": 0, **ZERO_USAGE}
    total = empty.copy()
    for attempt in attempts:
        step = by_step.setdefault(attempt["step"], empty.copy())
        for row in (step, total):
            row["attempts"] += 1
            if "elapsed_ms" in attempt:
                row["timed_attempts"] += 1
                row["elapsed_ms"] += attempt["elapsed_ms"]
            usage = attempt["usage"]
            if usage is None:
                row["unmeasured_attempts"] += 1
            else:
                for key in COUNTERS:
                    row[key] += usage[key]
    for row in (*by_step.values(), total):
        row["total_tokens"] = row["input_tokens"] + row["output_tokens"]
    return {"by_step": by_step, "total": total}


def token_usage_table(attempts):
    summary = summarize_attempts(attempts)
    rows = [
        "| 工程 | 試行 | トークン未計測 | 入力 | うちキャッシュ | 出力 | 合計 | 実行秒 |",
        "| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |",
    ]
    fields = ("attempts", "unmeasured_attempts", *COUNTERS, "total_tokens")
    for name, row in (*summary["by_step"].items(), ("全工程", summary["total"])):
        numbers = [f"{row[key]:,}" for key in fields]
        if row["attempts"] and row["attempts"] == row["unmeasured_attempts"]:
            numbers[2:] = ["—"] * 4
        numbers.append(f"{row['elapsed_ms'] / 1000:,.3f}" if row["timed_attempts"] else "—")
        rows.append(f"| {name} | " + " | ".join(numbers) + " |")
    if summary["total"]["unmeasured_attempts"]:
        rows.append("トークン数は計測できた試行の小計です。")
    missing = summary["total"]["attempts"] - summary["total"]["timed_attempts"]
    if missing:
        rows.append(f"実行秒は未計測の {missing} 試行を除きます。")
    return "\n".join(rows)
