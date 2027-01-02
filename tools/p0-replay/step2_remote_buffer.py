"""Rerunnable offline replay of the remote snapshot buffer at edcc14e.

Extracted from RemoteSnapshotBuffer. This is not a Unity, Windows, or WebGL
measurement. Frames are 1 ms presentation steps. Buffer cap is 8 samples,
delay is 100 ms, and max age is 500 ms.

  python tools/p0-replay/step2_remote_buffer.py
"""
from __future__ import annotations

import csv
import math
import sys
from pathlib import Path

OUT = Path(__file__).resolve().parent / "out"
SPEED = 0.004
FRAME = 0.001
CAP = 8
DELAY = 0.100
MAX_AGE = 0.500
COMMIT = "edcc14e0f86741f0aff8da24c5d11e913716b2c6"


def round4(v: float) -> float:
    return round(v + 0.0, 4)


def project(x: float, y: float) -> tuple[float, float]:
    return ((x - y) * 0.5, (x + y) * 0.25)


def dist(a, b) -> float:
    return math.hypot(a[0] - b[0], a[1] - b[1])


def lerp(a, b, u: float):
    return (a[0] + (b[0] - a[0]) * u, a[1] + (b[1] - a[1]) * u)


class RemoteSnapshotBuffer:
    def __init__(self):
        self.samples = []

    @property
    def count(self) -> int:
        return len(self.samples)

    def push(self, pos, arrived_at: float) -> None:
        self.samples.append((arrived_at, pos))
        self.trim(arrived_at)

    def trim(self, now: float) -> None:
        play_at = now - DELAY
        while len(self.samples) > CAP:
            self.samples.pop(0)
        while len(self.samples) >= 2 and self.samples[1][0] <= play_at:
            self.samples.pop(0)
        while len(self.samples) > 1 and now - self.samples[0][0] > MAX_AGE:
            self.samples.pop(0)

    def try_present(self, now: float):
        self.trim(now)
        if not self.samples:
            return None
        play_at = now - DELAY
        if play_at <= self.samples[0][0]:
            return self.samples[0][1]
        if play_at >= self.samples[-1][0]:
            return self.samples[-1][1]
        for i in range(1, len(self.samples)):
            if self.samples[i][0] < play_at:
                continue
            t0, p0 = self.samples[i - 1]
            t1, p1 = self.samples[i]
            span = t1 - t0
            u = 1.0 if span <= 0.000001 else (play_at - t0) / span
            return lerp(p0, p1, u)
        return self.samples[-1][1]


def build_path(intervals_ms, directions):
    logical = (0.0, 0.0)
    snaps = [(0.0, logical, 0.0, "spawn")]
    t = 0
    for gap, direction in zip(intervals_ms, directions):
        t += gap
        step = SPEED * gap
        logical = (
            round4(logical[0] + direction[0] * step),
            round4(logical[1] + direction[1] * step),
        )
        snaps.append((t / 1000.0, logical, gap / 1000.0, "stall" if direction == (0.0, 0.0) else "move"))
    return snaps


def replay(name, snaps, settle_s):
    buf = RemoteSnapshotBuffer()
    rows = []
    cum_logical = 0.0
    cum_present = 0.0
    prev_logical = snaps[0][1]
    present = snaps[0][1]
    prev_present = present
    snap_i = 0
    max_count = 0
    arrival_pulls = 0
    end = snaps[-1][0] + settle_s
    t = 0.0
    frame = 0
    interval = 0.0
    newest = snaps[0][1]
    previous_newest = newest
    while t <= end + 1e-12:
        event = ""
        arrived_now = False
        if snap_i < len(snaps) and abs(snaps[snap_i][0] - t) < 1e-9:
            previous_newest = newest
            newest = snaps[snap_i][1]
            interval = snaps[snap_i][2]
            if snap_i:
                cum_logical += dist(prev_logical, newest)
                prev_logical = newest
            buf.push(newest, t)
            event = snaps[snap_i][3]
            arrived_now = snap_i > 0
            snap_i += 1
        shown = buf.try_present(t)
        if shown is None:
            shown = present
        present = shown
        max_count = max(max_count, buf.count)
        # A pull is presenting a newly moved snapshot on its arrival frame,
        # before the 100 ms delay can have made that sample eligible.
        if arrived_now and dist(newest, previous_newest) > 0.000001 and dist(present, newest) <= 0.000001:
            arrival_pulls += 1
        step = dist(prev_present, present)
        if frame:
            cum_present += step
        rows.append({
            "frame": frame,
            "time_ms": int(round(t * 1000)),
            "event": event,
            "newest_x": f"{newest[0]:.4f}",
            "newest_y": f"{newest[1]:.4f}",
            "present_x": f"{present[0]:.6f}",
            "present_y": f"{present[1]:.6f}",
            "present_u": f"{project(*present)[0]:.6f}",
            "present_v": f"{project(*present)[1]:.6f}",
            "interval_ms": f"{interval * 1000:.1f}",
            "cum_logical": f"{cum_logical:.6f}",
            "cum_present": f"{cum_present:.6f}",
            "buffer_count": buf.count,
            "frame_step": f"{step:.6f}",
        })
        prev_present = present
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
        "max_count": max_count,
        "arrival_pulls": arrival_pulls,
        "final_present": present,
        "final_newest": newest,
    }


def write_csv(path: Path, rows) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    with path.open("w", newline="", encoding="utf-8") as handle:
        writer = csv.DictWriter(handle, fieldnames=list(rows[0].keys()))
        writer.writeheader()
        writer.writerows(rows)


def cap_stress():
    buf = RemoteSnapshotBuffer()
    counts = []
    for i in range(12):
        buf.push((round4(i * 0.04), 0.0), i * 0.01)
        counts.append(buf.count)
    return counts, buf.samples[0][1], buf.samples[-1][1]


def main() -> int:
    OUT.mkdir(parents=True, exist_ok=True)
    alternate = [33, 50, 67, 33, 50, 67, 33, 50, 67]
    cases = [
        ("alternate-straight", build_path(alternate, [(1.0, 0.0)] * 9), 0.12),
        ("alternate-turn", build_path(alternate, [(1.0, 0.0)] * 6 + [(0.0, 1.0)] * 3), 0.12),
        ("late-straight", build_path([50, 50, 120, 50, 150], [(1.0, 0.0)] * 5), 0.16),
        ("stall-stop", build_path([50, 50, 50, 50, 50, 50], [(1.0, 0.0)] * 3 + [(0.0, 0.0)] * 3), 0.12),
    ]
    summary = [
        f"step2 commit {COMMIT}",
        "source RemoteSnapshotBuffer; 1 ms frames; logical units; cap 8; delay 100 ms; max age 500 ms",
        "Windows untested; WebGL untested; Unity not started",
    ]
    failed = False
    for name, snaps, settle in cases:
        result = replay(name, snaps, settle)
        csv_path = OUT / f"step2-{name}.csv"
        write_csv(csv_path, result["rows"])
        landed = dist(result["final_present"], result["final_newest"]) <= 0.0005
        line = (
            f"{name}: frames={len(result['rows'])} cum_logical={result['cum_logical']:.6f} "
            f"cum_present={result['cum_present']:.6f} gap={result['gap']:.6f} "
            f"conserved={result['conserved']} landed={landed} max_count={result['max_count']} "
            f"arrival_pulls={result['arrival_pulls']} csv={csv_path}"
        )
        summary.append(line)
        if not result["conserved"] or not landed or result["max_count"] > CAP or result["arrival_pulls"]:
            failed = True
    counts, oldest, newest = cap_stress()
    summary.append(
        f"cap-stress counts={counts} oldest={oldest} newest={newest} "
        f"never_over_cap={all(c <= CAP for c in counts)} cap_reached={max(counts) == CAP}"
    )
    if not all(c <= CAP for c in counts) or max(counts) != CAP:
        failed = True
    summary_path = OUT / "step2-summary.txt"
    summary_path.write_text("\n".join(summary) + "\n", encoding="utf-8")
    print("\n".join(summary))
    print(f"summary={summary_path}")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
