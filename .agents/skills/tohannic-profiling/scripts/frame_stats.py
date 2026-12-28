"""Summarize measured frame intervals and optional paired CPU, GPU and GC samples."""
import argparse
import csv
import json
import math
from pathlib import Path


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("csv", type=Path)
    parser.add_argument("--hz", required=True, type=float, help="Actual headset refresh rate")
    args = parser.parse_args()
    if not math.isfinite(args.hz) or args.hz <= 0:
        parser.error("Provide a positive finite rate")
    budget = 1000 / args.hz
    with args.csv.open(newline="", encoding="utf-8-sig") as file:
        reader = csv.DictReader(file)
        names = reader.fieldnames or []
        if "frame_ms" not in names or len(set(names)) != len(names):
            parser.error("Expected unique headers including frame_ms")
        columns = {n: [] for n in ("frame_ms", "cpu_ms", "gpu_ms", "gc_bytes") if n in names}
        for row in reader:
            if None in row:
                parser.error(f"Extra values at line {reader.line_num}")
            for name, values in columns.items():
                try:
                    value = float(row[name])
                except (TypeError, ValueError):
                    parser.error(f"Missing or invalid {name} at line {reader.line_num}")
                if not math.isfinite(value) or value < 0 or (name == "frame_ms" and value == 0):
                    parser.error(f"Invalid {name} at line {reader.line_num}")
                values.append(value)
    n = len(columns["frame_ms"])
    if not n:
        parser.error("Empty capture")
    report = {"frames": n, "hz": args.hz, "budget_ms": round(budget, 5)}
    for name, values in columns.items():
        values.sort()
        summary = {f"p{q}": values[math.ceil(q * n / 100) - 1] for q in (50, 95, 99)}
        summary["max"] = values[-1]
        if name != "gc_bytes":
            summary["over_budget_count"] = sum(value > budget for value in values)
            summary["over_budget_pct"] = round(100 * summary["over_budget_count"] / n, 3)
        else:
            summary["allocating_frames"] = sum(value > 0 for value in values)
        report[name] = summary
    print(json.dumps(report, indent=2))


if __name__ == "__main__":
    main()
