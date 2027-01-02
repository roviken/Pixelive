"""Offline 60 Hz measurement of self Town8 travel.

Not a Unity, Windows, or WebGL measurement. Frame dt is 1/60 s.
Self presentation no longer plays a snapshot over the arrival interval.
The old 0.25 s cap and the sub-1 ms fallback stay in the remote snapshot path.

  python tools/p0-replay/step1_60hz.py
"""
from __future__ import annotations

import csv
import sys
from pathlib import Path

from step1_town8_interval import OUT, SPEED, Town8Travel, dist, project, round4

HZ_FRAME = 1.0 / 60.0


def run_interval(interval_ms: int, frames_s: float = 0.40):
    state = Town8Travel((2.0, -12.0))
    state.snapshot((2.0, -12.0), 0.0)
    state.set_drive((1.0, 0.0))
    rows = []
    logical = (2.0, -12.0)
    interval = interval_ms / 1000.0
    next_snap = interval
    cum_logical = 0.0
    cum_present = 0.0
    prev = state.presented
    prev_proj = project(2.0, -12.0)
    stalls = 0
    catchups = 0
    t = 0.0
    frame = 0
    while t <= frames_s + 1e-12:
        event = ""
        # Snapshots keep their arrival time. A 60 Hz frame presents whatever
        # has already arrived, including a packet that landed between frames.
        while next_snap <= t + 1e-12:
            step_logical = SPEED * interval_ms
            logical = (round4(logical[0] + step_logical), logical[1])
            state.snapshot(logical, next_snap)
            proj = project(*logical)
            cum_logical += dist(prev_proj, proj)
            prev_proj = proj
            event = "snap"
            next_snap += interval
        state.tick(HZ_FRAME)
        step = dist(prev, state.presented)
        cum_present += step
        if step <= 1e-6:
            stalls += 1
        elif step > 0.01:
            catchups += 1
        rows.append({
            "frame": frame,
            "time_ms": f"{t * 1000:.3f}",
            "event": event,
            "present_x": f"{state.presented[0]:.6f}",
            "present_y": f"{state.presented[1]:.6f}",
            "interval_ms": f"{state.interval * 1000:.1f}",
            "frame_step": f"{step:.6f}",
            "cum_logical": f"{cum_logical:.6f}",
            "cum_present": f"{cum_present:.6f}",
        })
        prev = state.presented
        frame += 1
        t += HZ_FRAME
    return rows, cum_logical, cum_present, stalls, catchups


def same_frame_packets():
    state = Town8Travel((2.0, -12.0))
    state.snapshot((2.0, -12.0), 0.0)
    state.snapshot((2.2, -12.0), 0.050)
    state.set_drive((1.0, 0.0))
    state.tick(HZ_FRAME)
    before = state.presented
    # Two packets in one presentation frame, second gap under 1 ms.
    state.snapshot((2.4, -12.0), 0.100)
    state.snapshot((2.6, -12.0), 0.1004)
    start = state.presented
    state.tick(HZ_FRAME)
    return {
        "before": before,
        "after_packets": start,
        "after_tick": state.presented,
        "interval_ms": state.interval * 1000.0,
        "jump": dist(before, start),
    }


def long_gap():
    state = Town8Travel((2.0, -12.0))
    state.snapshot((2.0, -12.0), 0.0)
    state.snapshot((2.2, -12.0), 0.050)
    state.set_drive((1.0, 0.0))
    t = 0.050
    while t < 0.050 + HZ_FRAME:
        state.tick(HZ_FRAME)
        t += HZ_FRAME
    state.snapshot((2.4, -12.0), 0.350)  # 300 ms gap, above the 250 ms cap
    return state.interval, state.remaining, state.presented


def teleport():
    state = Town8Travel((2.0, -12.0))
    state.snapshot((2.0, -12.0), 0.0)
    state.tick(HZ_FRAME)
    before = state.presented
    state.snapshot((6.0, -12.0), 0.050)
    after_snap = state.presented
    state.tick(HZ_FRAME)
    return before, after_snap, state.presented, dist(before, project(6.0, -12.0)), dist(after_snap, state.presented)


def write_rows(path: Path, rows) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    with path.open("w", newline="", encoding="utf-8") as handle:
        writer = csv.DictWriter(handle, fieldnames=list(rows[0].keys()))
        writer.writeheader()
        writer.writerows(rows)


def main() -> int:
    OUT.mkdir(parents=True, exist_ok=True)
    lines = [
        "60 Hz offline replay; not Windows, WebGL, or Unity",
        "self playback speed is the walk speed, not the arrival interval",
    ]
    for interval in (33, 50, 67):
        rows, cum_l, cum_p, stalls, catchups = run_interval(interval)
        path = OUT / f"step1-60hz-{interval}ms.csv"
        write_rows(path, rows)
        steps = [float(row["frame_step"]) for row in rows]
        moving = [step for step in steps if step > 1e-6]
        typical = sorted(moving)[len(moving) // 2] if moving else 0.0
        catchups = sum(1 for step in moving if step > typical * 1.5)
        first_move = next((i for i, step in enumerate(steps) if step > 1e-6), len(steps))
        moving_stalls = sum(1 for step in steps[first_move:] if step <= 1e-6)
        lines.append(
            f"interval_{interval}: frames={len(rows)} cum_logical={cum_l:.6f} cum_present={cum_p:.6f} "
            f"gap={abs(cum_p-cum_l):.6f} stalls={stalls} moving_stalls={moving_stalls} catchups={catchups} "
            f"typical_step={typical:.6f} min_step={min(steps):.6f} max_step={max(steps):.6f} "
            f"min_moving_step={min(moving) if moving else 0.0:.6f} csv={path}"
        )
    multi = same_frame_packets()
    lines.append(
        f"same_frame_packets: jump_on_arrival={multi['jump']:.6f} interval_ms={multi['interval_ms']:.1f} "
        f"after_packets={multi['after_packets']} after_tick={multi['after_tick']}"
    )
    interval, remaining, present = long_gap()
    lines.append(
        f"long_gap_300ms: interval_s={interval:.3f} remaining_s={remaining:.3f} present={present}"
    )
    lines.append("long gap no longer sets self playback speed from the arrival interval")
    before, after_snap, after_tick, span, tick_step = teleport()
    snapped = dist(after_snap, project(6.0, -12.0)) <= 0.0005
    lines.append(
        f"teleport: before={before} after_snap={after_snap} after_tick={after_tick} "
        f"span={span:.6f} first_tick_step={tick_step:.6f} snapped_on_arrival={snapped}"
    )
    summary = OUT / "step1-60hz-summary.txt"
    summary.write_text("\n".join(lines) + "\n", encoding="utf-8")
    print("\n".join(lines))
    print(f"summary={summary}")
    return 0 if snapped else 1


if __name__ == "__main__":
    sys.exit(main())
