"""Rerunnable offline replay of the self Town8 snapshot travel path.

Extracted from PixeliveAtlasActor.Snapshot and Tick. This is not a Unity,
Windows, or WebGL measurement. Frames are 1 ms presentation steps.

  python tools/p0-replay/step1_town8_interval.py
"""
from __future__ import annotations

import csv
import math
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUT = Path(__file__).resolve().parent / "out"
SPEED = 0.004
FRAME = 0.001
COMMIT = "self-town8-queued-travel"


def round4(v: float) -> float:
    return round(v + 0.0, 4)


def project(x: float, y: float) -> tuple[float, float]:
    return ((x - y) * 0.5, (x + y) * 0.25)


def dist(a, b) -> float:
    return math.hypot(a[0] - b[0], a[1] - b[1])


def fmt(p) -> str:
    return f"({p[0]:.4f},{p[1]:.4f})"


class Town8Travel:
    """Self Town8 travel. Unfinished segments stay queued; Tick advances them in order."""

    def __init__(self, logical):
        self.logical = logical
        self.target = project(*logical)
        self.pending = (0.0, 0.0)
        self.remaining = 0.0
        self.presented = self.target
        self.last_time = None
        self.interval = 0.0
        self.queue = []

    def snapshot(self, logical, now: float) -> dict:
        before = self.presented
        leftover = dist(self.pending, (0.0, 0.0))
        previous_end = project(*self.logical)
        next_end = project(*logical)
        delta = (logical[0] - self.logical[0], logical[1] - self.logical[1])
        moving = delta[0] * delta[0] + delta[1] * delta[1] > 0.0001
        interval = 0.05
        if self.last_time is not None:
            gap = now - self.last_time
            if gap >= 0.001:
                interval = min(gap, 0.25)
        self.last_time = now
        unfinished = self.remaining > 0 or len(self.queue) > 0
        if moving:
            if unfinished:
                self.queue.append((
                    (next_end[0] - previous_end[0], next_end[1] - previous_end[1]),
                    interval,
                    next_end,
                ))
            else:
                self.target = next_end
                self.pending = (self.target[0] - before[0], self.target[1] - before[1])
                self.remaining = interval
            self.interval = interval
        elif not unfinished:
            self.target = next_end
            self.pending = (0.0, 0.0)
            self.remaining = 0.0
            self.interval = 0.0
        self.logical = logical
        return {
            "moving": moving,
            "leftover": leftover,
            "interval": self.interval,
            "before": before,
        }

    def tick(self, dt: float) -> None:
        budget = dt
        while budget > 0 and (self.remaining > 0 or self.queue):
            if self.remaining <= 0:
                travel, duration, end = self.queue.pop(0)
                self.pending = travel
                self.remaining = duration
                self.target = end
                self.interval = duration
            if self.remaining <= 0:
                break
            step = min(self.remaining, budget)
            travel = (self.pending[0] * (step / self.remaining), self.pending[1] * (step / self.remaining))
            self.remaining -= step
            self.pending = (self.pending[0] - travel[0], self.pending[1] - travel[1])
            budget -= step
        self.presented = (self.target[0] - self.pending[0], self.target[1] - self.pending[1])


def build_path(intervals_ms, directions):
    logical = (0.0, 0.0)
    snaps = [(0.0, logical, "spawn")]
    t = 0
    for gap, direction in zip(intervals_ms, directions):
        t += gap
        step = SPEED * gap
        logical = (
            round4(logical[0] + direction[0] * step),
            round4(logical[1] + direction[1] * step),
        )
        snaps.append((t / 1000.0, logical, "move" if direction != (0.0, 0.0) else "stall"))
    return snaps


def replay(name: str, snaps, settle_s: float):
    state = Town8Travel(snaps[0][1])
    state.snapshot(snaps[0][1], 0.0)
    rows = []
    cum_logical = 0.0
    cum_present = 0.0
    prev_logical_proj = project(*snaps[0][1])
    prev_present = state.presented
    arrival_jumps = []
    max_frame_step = 0.0
    snap_i = 1
    end = snaps[-1][0] + settle_s
    t = 0.0
    frame = 0
    while t <= end + 1e-12:
        event = ""
        if snap_i < len(snaps) and abs(snaps[snap_i][0] - t) < 1e-9:
            logical = snaps[snap_i][1]
            info = state.snapshot(logical, t)
            proj = project(*logical)
            cum_logical += dist(prev_logical_proj, proj)
            prev_logical_proj = proj
            event = snaps[snap_i][2]
            # Snapshot itself does not move the body. A flush would already have
            # changed presented before this frame's tick; 3ba5eef does not.
            arrival_jumps.append((t, info["leftover"], dist(info["before"], state.presented), info["interval"]))
            snap_i += 1
        state.tick(FRAME)
        step = dist(prev_present, state.presented)
        cum_present += step
        max_frame_step = max(max_frame_step, step)
        rows.append({
            "frame": frame,
            "time_ms": int(round(t * 1000)),
            "event": event,
            "logical_x": f"{state.logical[0]:.4f}",
            "logical_y": f"{state.logical[1]:.4f}",
            "present_x": f"{state.presented[0]:.6f}",
            "present_y": f"{state.presented[1]:.6f}",
            "interval_ms": f"{state.interval * 1000:.1f}",
            "cum_logical": f"{cum_logical:.6f}",
            "cum_present": f"{cum_present:.6f}",
            "frame_step": f"{step:.6f}",
        })
        prev_present = state.presented
        frame += 1
        t = round(t + FRAME, 6)
    gap = abs(cum_present - cum_logical)
    return {
        "name": name,
        "rows": rows,
        "cum_logical": cum_logical,
        "cum_present": cum_present,
        "gap": gap,
        "conserved": gap <= 0.0005,
        "max_frame_step": max_frame_step,
        "arrivals": arrival_jumps,
        "final_logical": state.logical,
        "final_present": state.presented,
        "final_target": state.target,
    }


def write_csv(path: Path, rows) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    with path.open("w", newline="", encoding="utf-8") as handle:
        writer = csv.DictWriter(handle, fieldnames=list(rows[0].keys()))
        writer.writeheader()
        writer.writerows(rows)


def main() -> int:
    OUT.mkdir(parents=True, exist_ok=True)
    alternate = [33, 50, 67, 33, 50, 67, 33, 50, 67]
    cases = [
        ("alternate-straight", build_path(alternate, [(1.0, 0.0)] * 9), 0.25),
        ("alternate-turn", build_path(alternate, [(1.0, 0.0)] * 6 + [(0.0, 1.0)] * 3), 0.25),
        ("late-straight", build_path([50, 50, 120, 50, 150], [(1.0, 0.0)] * 5), 0.25),
        ("stall-stop", build_path([50, 50, 50, 50, 50, 50], [(1.0, 0.0)] * 3 + [(0.0, 0.0)] * 3), 0.25),
        ("stall-mid-travel", build_path([67, 33, 50, 50], [(1.0, 0.0), (0.0, 0.0), (0.0, 0.0), (0.0, 0.0)]), 0.25),
    ]
    summary = []
    failed = False
    summary.append(f"step1 commit {COMMIT}")
    summary.append("source PixeliveAtlasActor.Snapshot/Tick; 1 ms frames; projected units")
    summary.append("Windows untested; WebGL untested; Unity not started")
    for name, snaps, settle in cases:
        result = replay(name, snaps, settle)
        csv_path = OUT / f"step1-{name}.csv"
        write_csv(csv_path, result["rows"])
        landed = dist(result["final_present"], project(*result["final_logical"])) <= 0.0005
        stall_snap = False
        if name == "stall-mid-travel":
            for row in result["rows"]:
                if row["event"] == "stall" and float(row["frame_step"]) > 0.01:
                    stall_snap = True
        line = (
            f"{name}: frames={len(result['rows'])} cum_logical={result['cum_logical']:.6f} "
            f"cum_present={result['cum_present']:.6f} gap={result['gap']:.6f} "
            f"conserved={result['conserved']} landed={landed} stall_snap={stall_snap} "
            f"max_frame_step={result['max_frame_step']:.6f} csv={csv_path}"
        )
        summary.append(line)
        for t, leftover, jump, interval in result["arrivals"]:
            summary.append(
                f"  arrival t_ms={int(round(t*1000))} leftover={leftover:.6f} "
                f"snapshot_jump={jump:.6f} interval_ms={interval*1000:.1f}"
            )
        if not result["conserved"] or not landed or stall_snap:
            failed = True
    summary_path = OUT / "step1-summary.txt"
    summary_path.write_text("\n".join(summary) + "\n", encoding="utf-8")
    print("\n".join(summary))
    print(f"summary={summary_path}")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
