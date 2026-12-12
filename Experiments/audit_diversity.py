"""Independent stdlib audit: python Experiments/audit_diversity.py RUN_DIRECTORY."""
import csv
import hashlib
import json
import sys
from collections import defaultdict
from pathlib import Path


def audit(root, reference=None):
    config = json.loads((root / "protocol.json").read_text(encoding="utf-8"))
    def read(name):
        with (root / name).open(encoding="utf-8-sig", newline="") as stream:
            return list(csv.DictReader(stream))
    rows, fights, events, pairs = map(read, ["decisions.csv", "fights.csv", "adaptation_events.csv", "paired_effects.csv"])
    expected = len(config["families"]) * len(config["schedules"]) * len(config["windows"]) * len(config["seeds"]) * len(config["scenarios"]) * 4
    assert len(rows) == expected * 3 * config["decisionsPerFight"]
    assert len(fights) == expected * 3
    assert len(pairs) == expected // (4 * len(config["seeds"]))
    assert (root / "COMPLETE.txt").is_file() and not (root / "INCOMPLETE.txt").exists()
    grouped = defaultdict(list)
    for r in rows:
        assert r["allowed"] == "1"
        select, resolve, complete = map(float, [r["select_time"], r["resolve_time"], r["complete_time"]])
        assert resolve - select >= .7999 and complete - resolve >= .1999
        assert abs(float(r["memory_weight"])) <= 3.001
        if r["fight"] == "1" or r["mode"] != "B3_HMM_Memory":
            assert float(r["memory_weight"]) == 0
        if r["observed_direction"] != "0":
            policy=r.get("observation_policy","impact-v1")
            assert policy in ("impact-v1","outcome-close-v1")
            cutoff=complete if policy=="outcome-close-v1" else resolve
            assert select-.0001 <= float(r["dodge_start"]) <= resolve+.0001
            assert 0 <= float(r["dodge_complete"]) <= cutoff + .0001
            if "observation_time" in r:
                assert abs(float(r["observation_time"])-float(r["dodge_complete"]))<.0001
        assert r["truth_kind"] in {"known", "unseen", "mixed"}
        assert bool(r["known_truth"]) == (r["truth_kind"] == "known")
        if r["scenario"] == "ABC" and r["fight"] == "3":
            assert r["truth_kind"] == "unseen"
        if r["schedule"] != "GradualSwitch":
            assert r["truth_kind"] != "mixed"
        key = tuple(r[k] for k in ["family", "schedule", "scenario", "window", "seed", "mode", "fight"])
        grouped[key].append(r)
    for key, trace in grouped.items():
        assert [int(r["decision"]) for r in trace] == list(range(1, config["decisionsPerFight"] + 1))
        last_use, last_complete, posterior = {}, -100.0, .5
        for r in trace:
            assert float(r["select_time"]) >= last_use.get(r["action"], -100) + 2.4 - .001
            assert float(r["select_time"]) >= last_complete + .85 - .001
            assert abs(float(r["prior_right"]) - posterior) < .000002
            posterior = float(r["posterior_right"])
            last_use[r["action"]] = last_complete = float(r["complete_time"])
        if key[5] == "B2_HMM" and key[6] == "1":
            b3 = grouped[key[:5] + ("B3_HMM_Memory", "1")]
            cols = ["action", "hit", "posterior_right", "resolve_x", "resolve_y"]
            assert [[r[c] for c in cols] for r in trace] == [[r[c] for c in cols] for r in b3]
    for f in fights:
        key = tuple(f[k] for k in ["family", "schedule", "scenario", "window", "seed", "mode", "fight"])
        trace = grouped[key]
        assert int(f["hits"]) == sum(int(r["hit"]) for r in trace)
        assert int(f["early_hits"]) == sum(int(r["hit"]) for r in trace[:config["earlyDecisions"]])
        assert int(f["known_count"]) == sum(r["truth_kind"] == "known" for r in trace)
        assert int(f["mixed_recalls"]) == sum(r["truth_kind"] == "mixed" and float(r["memory_weight"]) > 0 for r in trace)
        assert int(f["wrong_recalls"]) + int(f["mixed_recalls"]) <= int(f["recalls"])
    for event in events:
        assert event["schedule"] != "Stationary"
        assert 1 <= int(event["observed_decisions"]) <= 8
        assert bool(event["confirmation_delay"]) == (event["censored"] == "0")
        if event["confirmation_delay"]:
            assert 3 <= int(event["confirmation_delay"]) <= int(event["observed_decisions"])
        key = tuple(event[k] for k in ["family", "schedule", "scenario", "window", "seed", "mode", "fight"])
        trace = grouped[key]
        start = int(event["event_decision"]) - 1
        interval = []
        for r in trace[start:start + 8]:
            if r["known_truth"] != event["new_truth"]:
                break
            interval.append(r)
        assert len(interval) == int(event["observed_decisions"])
        assert abs(sum(int(r["hit"]) for r in interval) / len(interval) - float(event["first8_hit_rate"])) < .000001
        streak, confirmed = 0, None
        for number, r in enumerate(interval, 1):
            p = float(r["posterior_right"])
            streak = streak + 1 if max(p, 1-p) >= .8 and r["predicted_profile"] == event["new_truth"] else 0
            if streak >= 3:
                confirmed = number
                break
        assert bool(event["confirmation_delay"]) == (confirmed is not None)
        if confirmed is not None:
            assert int(event["confirmation_delay"]) == confirmed
    folder = Path(__file__).resolve().parents[1] / "Assets/Thesis/Scripts"
    source = "\n".join(p.name + "\n" + p.read_bytes().decode("utf-8-sig") for p in sorted(folder.glob("*.cs"), key=lambda p: p.name))
    assert hashlib.sha256(source.encode()).hexdigest() == config["sourceSha256"], "Source changed since run"
    result = {"conditions": expected, "fights": len(fights), "decisions": len(rows), "adaptation_events": len(events), "paired_cells": len(pairs), "status": "passed"}
    if reference is not None:
        with (reference / "decisions.csv").open(encoding="utf-8-sig", newline="") as stream:
            old = list(csv.DictReader(stream))
        cols = ["action", "hit", "observed_direction", "prior_right", "posterior_right", "resolve_x", "resolve_y"]
        for r in old:
            key = ("Reference", "Stationary") + tuple(r[c] for c in ["scenario", "window", "seed", "mode", "fight"])
            current = grouped[key][int(r["decision"]) - 1]
            assert all(r[c] == current[c] for c in cols), "Reference trajectory changed"
        result["reference_regression_decisions"] = len(old)
        result["reference_regression_mismatches"] = 0
    (root / "independent_audit.json").write_text(json.dumps(result, indent=2), encoding="utf-8")
    print(json.dumps(result))


if __name__ == "__main__":
    audit(Path(sys.argv[1]), Path(sys.argv[2]) if len(sys.argv) > 2 else None)
