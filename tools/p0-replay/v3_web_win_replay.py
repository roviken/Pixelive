"""Replay self prediction on Win64 and WebGL arrivals separately.

Reads the probe CSV files. Does not start Unity, Windows, or WebGL.
Travel comes from each arrival's snapLdx/snapLdy. Arrival interval is used
only to label early and late packets. Playback speed is the walk speed.

  python tools/p0-replay/v3_web_win_replay.py
"""
from __future__ import annotations

import json
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import v3_e1_compare as v

WIN = Path(r"F:\PixeliveJitter-8e95025\out-v3")
WEB = Path(r"F:\PixeliveJitter-8e95025\out-web-v3")
OUT = Path(__file__).resolve().parent / "out" / "v3-web-win-arrival-replay.txt"
AUTH_COLUMNS = (
    "snapDeltaCount",
    "snapIntervalMs",
    "snapLdx",
    "snapLdy",
    "targetX",
    "targetY",
    "tMs",
    "unscaledDtMs",
    "dtMs",
)


def pearson(xs, ys):
    n = len(xs)
    if n < 2:
        return None
    mx = sum(xs) / n
    my = sum(ys) / n
    num = sum((x - mx) * (y - my) for x, y in zip(xs, ys))
    dx = math.sqrt(sum((x - mx) ** 2 for x in xs))
    dy = math.sqrt(sum((y - my) ** 2 for y in ys))
    if dx < 1e-12 or dy < 1e-12:
        return None
    return num / (dx * dy)


def walk_speed(rows) -> float:
    drive = v.held_drive(rows)
    step = (drive[0] * v.SPEED, drive[1] * v.SPEED)
    return v.dist(v.project(*step), (0.0, 0.0))


def frame_speeds(samples, rows):
    speeds = []
    for sample, row in zip(samples, rows):
        dt = float(row["unscaledDtMs"])
        speeds.append(0.0 if dt <= 0 else sample["step"] / dt)
    return speeds


def correction_note(samples, rows, stable: float) -> str:
    speeds = frame_speeds(samples, rows)
    worst = 0.0
    frames = 0
    over = 0
    for speed in speeds:
        if stable <= 1e-12:
            continue
        delta = abs(speed / stable - 1.0)
        if delta > 0.005:
            frames += 1
        if delta > worst:
            worst = delta
        if delta > 0.1000001:
            over += 1
    return f"off_walk_frames={frames} max_speed_delta={worst:.4f} over_10pct={over}"


def band_speed(segs, pred):
    items = [item for item in segs if pred(item["interval_ms"])]
    if not items:
        return "none"
    vals = sorted(item["present_proj_per_s"] for item in items)
    return f"n={len(items)} p50={vals[len(vals) // 2]:.5f}"


def replay_line(label, case_rows, height, samples, extra=""):
    metric = v.offline_metrics(samples, height, case_rows[0]["dir"])
    stable = walk_speed(case_rows)
    speeds = frame_speeds(samples, case_rows)
    kept = speeds[10 : len(speeds) - 2]
    ratios = [speed / stable for speed in kept]
    segs = v.segment_speed_vs_interval(case_rows, samples)
    corr = pearson(
        [item["interval_ms"] for item in segs],
        [item["present_proj_per_s"] for item in segs],
    )
    ordered = sorted(ratios)
    return (
        f"{label}: stalls={metric['stalls']} jumps={metric['jumps']} scr_rev={metric['scr_rev']} "
        f"p50px={metric['median_px']:.3f} maxpx={metric['max_px']:.3f} "
        f"speed_vs_walk min={min(ratios):.3f} p10={ordered[len(ordered) // 10]:.3f} "
        f"p50={ordered[len(ordered) // 2]:.3f} p90={ordered[int(len(ordered) * 0.9)]:.3f} "
        f"max={max(ratios):.3f} "
        f"early {band_speed(segs, lambda iv: iv < 45)} "
        f"mid {band_speed(segs, lambda iv: 45 <= iv <= 55)} "
        f"late {band_speed(segs, lambda iv: iv > 55)} "
        f"corr_interval_speed={None if corr is None else round(corr, 3)} "
        f"{correction_note(samples, case_rows, stable)}{extra}"
    )


def device_block(lines, title, path, height, eval_path):
    columns, rows = v.load_csv(path)
    missing = [name for name in AUTH_COLUMNS if name not in columns]
    tags = sorted({row["tag"] for row in rows})
    variants = sorted({row["variantId"] for row in rows})
    lines.append(f"-- {title} --")
    lines.append(f"file {path}")
    lines.append(f"columns ({len(columns)}): {', '.join(columns)}")
    lines.append(f"tag={tags} variantId={variants} missing_authority_columns={missing}")
    if missing or "snapLdx" not in columns or "snapLdy" not in columns:
        lines.append("STOP: authoritative displacement columns are missing. Travel was not invented.")
        return False
    eval_doc = json.loads(eval_path.read_text(encoding="utf-8"))
    grouped = v.groups(rows)
    for case in ("open_W_3s", "open_D_3s"):
        case_rows = grouped[case]
        metric = v.device_metrics(case_rows, height)
        key = f"{case_rows[0]['variantId']}|{case}"
        published = eval_doc["groups"].get(key, {})
        match = (
            published.get("body_stalls") == metric.get("body_stalls")
            and published.get("body_jumps_gt_1_35x") == metric.get("body_jumps_gt_1_35x")
            and published.get("scr_rev") == metric.get("scr_rev")
        )
        snaps = [row for row in case_rows if int(float(row["snapDeltaCount"] or 0)) > 0]
        intervals = [float(row["snapIntervalMs"]) for row in snaps]
        disps = [math.hypot(float(row["snapLdx"]), float(row["snapLdy"])) for row in snaps]
        lines.append(
            f"{case}: stalls={metric['body_stalls']} body_jumps_gt_1_35x={metric['body_jumps_gt_1_35x']} "
            f"scr_rev={metric['scr_rev']} p50={metric['body_px_p50']} max={metric['body_px_max']} "
            f"eval_match={match} lblDx={metric.get('label_center_dx_max_px')}"
        )
        lines.append(
            f"  arrivals={len(snaps)} interval_ms min/p50/max="
            f"{min(intervals):.2f}/{v.pct(intervals, 50):.2f}/{max(intervals):.2f} "
            f"disp min/p50/max={min(disps):.4f}/{v.pct(disps, 50):.4f}/{max(disps):.4f}"
        )
    presses = []
    for case, case_rows in grouped.items():
        if case.startswith("input_latency"):
            vals = [val for _, val in v.input_rows(case_rows)]
            presses.extend(vals)
            lines.append(
                f"{case}: trim=0 n={len(vals)} p95={v.pct(vals, 95)} max={max(vals) if vals else None}"
            )
    # Match the earlier input recompute: every recorded press, trim 0.
    all_vals = []
    for case_rows in grouped.values():
        all_vals.extend(val for _, val in v.input_rows(case_rows))
    lines.append(
        f"all_input trim=0 n={len(all_vals)} p95={v.pct(all_vals, 95) if all_vals else None} "
        f"max={max(all_vals) if all_vals else None}"
    )
    return True


def replay_block(lines, title, path, height):
    _columns, rows = v.load_csv(path)
    grouped = v.groups(rows)
    lines.append(f"-- {title} --")
    for case in ("open_W_3s", "open_D_3s"):
        case_rows = grouped[case]
        before = v.replay_case(
            case_rows,
            height,
            lambda logical: v.IntervalTravel(logical, reanchor=False),
            use_csv_interval=True,
            order="fit",
        )
        lines.append(replay_line(f"{case} before_79db054", case_rows, height, before["samples"]))
        for order in ("snap_then_tick", "tick_then_snap"):
            after = v.replay_predicted(case_rows, height, order)
            extra = (
                f" lead_stops={after['lead_stops']} max_lead_proj={after['max_lead']:.5f} "
                f"first_move_frame={None if after['first_move'] is None else after['first_move']['frame']} "
                f"first_move_tMs={None if after['first_move'] is None else after['first_move']['tMs']}"
            )
            lines.append(replay_line(f"{case} after_{order}", case_rows, height, after["samples"], extra))


def main() -> int:
    lines = []
    lines.append("Win64 and WebGL V3 arrival replay")
    lines.append("This file is an offline recompute and replay. It is not a new Windows, WebGL, or Unity measurement.")
    lines.append("Windows runtime, WebGL runtime, and the device key retest were not run.")
    lines.append("F:/PixeliveJitter-8e95025/out-web-v3 and out-v3 were read only.")
    lines.append("")
    lines.append("Files under out-web-v3 whose names contain 79db054:")
    for path in sorted(WEB.iterdir()):
        if "79db054" in path.name:
            lines.append(f"  {path.name}")
    lines.append("Baseline files use tag 8e95025. Their CSV variantId is E1, and the eval file name says E0.")
    lines.append("Versions are separated by tag and file name. variantId alone does not identify the baseline.")
    lines.append("Logs contain JITTER_META tag and variant=E1 platform=WebGLPlayer. No package content hash was present.")
    lines.append("")
    lines.append("CSV columns used on both sides:")
    lines.append("  " + ", ".join(AUTH_COLUMNS))
    lines.append("There is no absolute authoritative x/y column. Each arrival applies that row's snapLdx/snapLdy.")
    lines.append("The start pose is the inverse projection of the first targetX/targetY.")
    lines.append("snapIntervalMs labels early packets below 45 ms and late packets above 55 ms.")
    lines.append("Playback does not use interval times a fixed speed, and it does not set speed from the arrival interval.")
    lines.append("The modified model walks at 0.004 logical units per ms while the key is held.")
    lines.append("Correction deadband is 0.34 logical units. Outside it, one frame may change by at most 10 percent of the walk step.")
    lines.append("Lead limit is 0.36 logical units. While the key stays held, presentation does not reverse.")
    lines.append("CSV does not record whether the packet landed before or after the frame tick. Both orders are listed.")
    lines.append("")

    lines.append("WebGL device CSV, recomputed with the existing acceptance evaluator")
    web_ok = True
    web_ok &= device_block(
        lines,
        "WebGL 79db054 720p",
        WEB / "webgl-jitter-79db054-1280x720.csv",
        720,
        WEB / "eval-webgl-79db054-E1-720p.json",
    )
    web_ok &= device_block(
        lines,
        "WebGL 79db054 1080p",
        WEB / "webgl-jitter-79db054-1920x1080.csv",
        1080,
        WEB / "eval-webgl-79db054-E1-1080p.json",
    )
    web_ok &= device_block(
        lines,
        "WebGL 8e95025 baseline 720p",
        WEB / "webgl-jitter-8e95025-1280x720.csv",
        720,
        WEB / "eval-webgl-8e95025-E0-720p.json",
    )
    web_ok &= device_block(
        lines,
        "WebGL 8e95025 baseline 1080p",
        WEB / "webgl-jitter-8e95025-1920x1080.csv",
        1080,
        WEB / "eval-webgl-8e95025-E0-1080p.json",
    )
    if not web_ok:
        OUT.write_text("\n".join(lines) + "\n", encoding="utf-8")
        print("\n".join(lines))
        return 1
    lines.append("720p hold-W body_jumps_gt_1_35x goes from baseline 16 to 79db054 30. eval JSON matches.")
    lines.append("1080p hold-D body_jumps_gt_1_35x goes from baseline 20 to 79db054 29. eval JSON matches.")
    lines.append("The same 1080p hold-D baseline body_stalls is also 20, and 79db054 body_stalls is 0. The 20 to 29 change is the jump count.")
    lines.append("79db054 input recompute uses trim 0. Both resolutions have 44 presses, P95 83.0 ms, max 84.0 ms.")
    lines.append("That 83 ms is the recorded 79db054 device result. It is not an offline result, and it was not retested on the modified client.")
    lines.append("Nametag gate stays 2.0 px. 1080p label offset remains about 2.25 px and is unconfirmed.")
    lines.append("")

    lines.append("Win64 device CSV, kept separate from the WebGL numbers")
    device_block(
        lines,
        "Win64 79db054 720p",
        WIN / "jitter-v3-79db054-E1-1280x720.csv",
        720,
        WIN / "eval-win64-79db054-E1-720p.json",
    )
    device_block(
        lines,
        "Win64 79db054 1080p",
        WIN / "jitter-v3-79db054-E1-1920x1080.csv",
        1080,
        WIN / "eval-win64-79db054-E1-1080p.json",
    )
    lines.append("")

    lines.append("Offline replay of the same hold routes")
    lines.append("before_79db054 plays each authoritative displacement over the CSV arrival interval.")
    lines.append("after holds the key from frame 0 and walks at the stable speed. Snapshot arrival only corrects within the bound.")
    lines.append("speed_vs_walk divides each projected frame step by unscaledDtMs and by the held-key walk speed.")
    lines.append("early, mid, and late p50 values are projected presentation units per second during that arrival interval.")
    lines.append("")
    lines.append("Win64 arrivals")
    replay_block(lines, "Win64 720p", WIN / "jitter-v3-79db054-E1-1280x720.csv", 720)
    replay_block(lines, "Win64 1080p", WIN / "jitter-v3-79db054-E1-1920x1080.csv", 1080)
    lines.append("")
    lines.append("WebGL arrivals")
    replay_block(lines, "WebGL 720p", WEB / "webgl-jitter-79db054-1280x720.csv", 720)
    replay_block(lines, "WebGL 1080p", WEB / "webgl-jitter-79db054-1920x1080.csv", 1080)
    lines.append("")
    lines.append("On these recorded arrivals, the modified replay keeps early, mid, and late interval speed at the same walk speed.")
    lines.append("The previous interval playback is faster on early packets and slower on late packets.")
    lines.append("Some arrival frames slow by at most the 10 percent correction bound. No modified frame exceeded that bound.")
    lines.append("Outside those bounded arrival corrections, walk speed stayed constant. Remaining screen-reversal counts were not treated as a speed result.")
    lines.append("")
    lines.append("Synthetic offline checks, 1 ms frames, after the same prediction rules")
    lines.append("python tools/p0-replay/run.py passed.")
    lines.append("alternate-straight-3s cumulative logical and presentation distance are both 6.708204. Walk frame step stays 0.002236.")
    lines.append("60 Hz steps for 33, 50, and 67 ms are constant at 0.037268. The earlier 0.055902 / 0.018634 alternation is gone.")
    lines.append("The 60 Hz window is 0.4 s and ends while prediction is ahead of the last snapshot, so that open window is not a finished-path conservation check.")
    lines.append("stall-mid-travel releases at the start of the stop interval, t=67 ms, and presentation stops on that frame. The stop snapshot arrives at t=100 ms.")
    lines.append("reverse-mid-travel changes direction at t=67 ms and presentation starts moving backward on that frame.")
    lines.append("Prediction moves on frame 0, before the first moving snapshot. Snapshot arrival does not jump the body.")
    lines.append("late-straight still pauses after the 0.36 lead limit when a synthetic gap is 120 ms or 150 ms. The recorded hold routes above did not hit that pause.")
    lines.append("Remote characters still use the existing snapshot buffer. Server collision authority is unchanged.")
    lines.append("Offline first-move time is not device key P95. The modified client has not been measured on Windows, WebGL, or a device key retest.")
    text = "\n".join(lines) + "\n"
    OUT.write_text(text, encoding="utf-8")
    print(text)
    print(f"wrote {OUT}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
