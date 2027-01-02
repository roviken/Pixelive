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
        self.dropped_at = []

    @property
    def count(self) -> int:
        return len(self.samples)

    def push(self, pos, arrived_at: float) -> None:
        self.samples.append((arrived_at, pos))
        self.trim(arrived_at)

    MAX_DROPPED_AT = 32

    def drop_at(self, index: int) -> None:
        at = self.samples[index][0]
        self.samples.pop(index)
        if any(abs(existing - at) <= 0.0000001 for existing in self.dropped_at):
            return
        if len(self.dropped_at) >= self.MAX_DROPPED_AT and self.samples:
            oldest = self.samples[0][0]
            newest = self.samples[-1][0]
            for i, existing in enumerate(self.dropped_at):
                if existing + 0.0000001 < oldest or existing - 0.0000001 > newest:
                    self.dropped_at.pop(i)
                    break
        self.dropped_at.append(at)

    def farthest_from(self, play_at: float) -> int:
        drop = 0
        worst = abs(self.samples[0][0] - play_at)
        for i in range(1, len(self.samples)):
            distance = abs(self.samples[i][0] - play_at)
            farther = distance > worst + 0.0000001
            tied = abs(distance - worst) <= 0.0000001
            older = tied and self.samples[i][0] < self.samples[drop][0] - 0.0000001
            same_time_earlier = (
                tied
                and abs(self.samples[i][0] - self.samples[drop][0]) <= 0.0000001
                and i < drop
            )
            if farther or older or same_time_earlier:
                worst = distance
                drop = i
        return drop

    def dropped_between(self, from_at: float, to_at: float) -> bool:
        return any(from_at + 0.0000001 < at < to_at - 0.0000001 for at in self.dropped_at)

    def nearest_sample(self, play_at: float):
        best = 0
        best_distance = abs(self.samples[0][0] - play_at)
        for i in range(1, len(self.samples)):
            distance = abs(self.samples[i][0] - play_at)
            if distance + 0.0000001 < best_distance:
                best_distance = distance
                best = i
        return self.samples[best][1]

    def forget_passed_drops(self, play_at: float) -> None:
        if not self.samples:
            return
        oldest = self.samples[0][0]
        self.dropped_at = [
            at for at in self.dropped_at
            if not (at + 0.0000001 < oldest and at + 0.0000001 < play_at)
        ]

    def trim(self, now: float) -> None:
        play_at = now - DELAY
        while len(self.samples) > CAP:
            self.drop_at(self.farthest_from(play_at))
        while len(self.samples) >= 2 and self.samples[1][0] <= play_at:
            self.samples.pop(0)
        while len(self.samples) > 1 and now - self.samples[0][0] > MAX_AGE:
            self.drop_at(0)
        self.forget_passed_drops(play_at)

    def try_present(self, now: float):
        self.trim(now)
        if not self.samples:
            return None
        play_at = now - DELAY
        last = len(self.samples) - 1
        if last >= 1 and self.samples[0][0] < play_at < self.samples[last][0]:
            for i in range(1, len(self.samples)):
                if self.samples[i][0] < play_at:
                    continue
                if self.dropped_between(self.samples[i - 1][0], self.samples[i][0]):
                    return self.nearest_sample(play_at)
                break
        elif play_at >= self.samples[last][0] and self.dropped_between(self.samples[last][0], play_at + 0.0000001):
            return self.nearest_sample(play_at)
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
    now = 0.11
    play_at = now - DELAY
    shown = buf.try_present(now)
    kept_times = [at for at, _ in buf.samples]
    near_playback = min(kept_times, key=lambda at: abs(at - play_at))
    retained = any(dist(shown, pos) <= 0.000001 for _, pos in buf.samples)
    return counts, buf.samples[0][1], buf.samples[-1][1], kept_times, near_playback, shown, retained


def broken_window():
    """Drop future samples, then ask playback to cross the hole they left."""
    buf = RemoteSnapshotBuffer()
    for i in range(12):
        buf.push((round4(i * 0.04), 0.0), i * 0.01)
    kept_before = list(buf.samples)
    # A later sample arrives on the far side of the dropped times.
    buf.push((0.48, 0.0), 0.20)
    hole_now = 0.20
    play_at = hole_now - DELAY
    shown = buf.try_present(hole_now)
    retained = shown is not None and any(dist(shown, pos) <= 0.000001 for _, pos in buf.samples)
    hole = False
    if len(buf.samples) >= 2 and buf.samples[0][0] < play_at < buf.samples[-1][0]:
        hole = buf.dropped_between(buf.samples[0][0], buf.samples[-1][0])
    # Interpolating the hole would land between the retained positions.
    lerped = shown is not None and not retained
    return kept_before, list(buf.samples), hole_now, shown, retained, lerped, hole


def outfit_not_ready():
    """Self outfit reload. World must keep the body, then continue from it."""
    from step1_town8_interval import Town8Travel, unproject

    state = Town8Travel((2.0, 3.0))
    state.snapshot((2.0, 3.0), 0.0)
    state.set_drive((1.0, 0.0))
    logical = (2.0, 3.0)
    t = 0.0
    for _ in range(4):
        t += 0.05
        logical = (round4(logical[0] + SPEED * 50.0), logical[1])
        state.snapshot(logical, t)
        state.tick(0.05)
    mid = state.presented
    t += 0.05
    logical = (round4(logical[0] + SPEED * 50.0), logical[1])
    state.snapshot(logical, t)
    logical_proj = project(*logical)
    keeps_body = source_keeps_step2_rules()[0]
    # Current world rule. Without the keep, an unready atlas lands on the logical projection.
    after_fail = mid if keeps_body else logical_proj
    # Layers not ready: authority keeps moving, and the placed body keeps ticking
    # instead of freezing and then snapping when the atlas returns.
    if keeps_body:
        state.presented = after_fail
        for _ in range(4):
            t += 0.05
            logical = (round4(logical[0] + SPEED * 50.0), logical[1])
            state.logical = logical
            state.target = project(*logical)
            state.tick(0.05)
        hidden = state.presented
        before_ready = state.presented
        state.snapshot(logical, t + 0.05)
        ready_jump = dist(before_ready, state.presented)
        state.tick(0.016)
        after_ready_tick = state.presented
        continued = hidden
    else:
        hidden = logical_proj
        ready_jump = dist(mid, logical_proj)
        after_ready_tick = logical_proj
        continued = logical_proj
    return mid, after_fail, continued, after_ready_tick, logical_proj, ready_jump, unproject(*after_ready_tick)


def same_time_burst():
    buf = RemoteSnapshotBuffer()
    logical = (2.0, -12.0)
    latest = logical
    for _ in range(12):
        logical = (round4(logical[0] + 0.2), round4(logical[1] - 0.2))
        latest = logical
        buf.push(logical, 1.0)
    kept = [pos for _, pos in buf.samples]
    arrival = buf.try_present(1.0)
    later = buf.try_present(1.100)
    return kept, latest, arrival, later


def source_keeps_step2_rules() -> tuple[bool, str]:
    root = Path(__file__).resolve().parents[2]
    world = (root / "client/Assets/Pixelive/PixeliveWorld.cs").read_text(encoding="utf-8")
    atlas = (root / "client/Assets/Pixelive/PixeliveTownAtlas.cs").read_text(encoding="utf-8")
    old_cap = "while (samples.Count > Cap) samples.RemoveAt(0);"
    keep = "bool keepPresented = view.Atlas != null && view.Atlas.Placed && !view.Atlas.Active;"
    keeps_latest = "i < drop" in world and "sameTimeEarlier" in world
    start_idle = "authorityMovedWhileHeld" in atlas and "driveHeld && !moving" not in atlas
    no_snap_cap = "CapPresentationResidual" not in atlas
    ok = (
        old_cap not in world
        and keep in world
        and "public bool Placed => placed;" in atlas
        and keeps_latest
        and start_idle
        and no_snap_cap
    )
    return ok, (
        f"source_cap_keeps_playback={old_cap not in world} source_outfit_keeps_body={keep in world} "
        f"source_burst_keeps_latest={keeps_latest} source_start_idle={start_idle} source_no_snap_cap={no_snap_cap}"
    )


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
        "offline replay, not a Windows or WebGL measurement",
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
    counts, oldest, newest, kept_times, near_playback, shown, retained = cap_stress()
    play_at = 0.11 - DELAY
    kept_near = abs(near_playback - play_at) <= 0.011 and oldest == (0.0, 0.0)
    summary.append(
        f"cap-stress counts={counts} oldest={oldest} newest={newest} kept_times={kept_times} "
        f"play_at={play_at:.3f} near_playback={near_playback:.3f} present={shown} "
        f"on_retained_sample={retained} kept_near_playback={kept_near} "
        f"never_over_cap={all(c <= CAP for c in counts)} cap_reached={max(counts) == CAP}"
    )
    if not all(c <= CAP for c in counts) or max(counts) != CAP or not kept_near or not retained:
        failed = True
    kept_before, kept_after, hole_now, hole_shown, hole_retained, hole_lerped, hole = broken_window()
    summary.append(
        f"broken-window kept_before={[(round(t, 3), p) for t, p in kept_before]} "
        f"kept_after={[(round(t, 3), p) for t, p in kept_after]} "
        f"hole_now={hole_now:.3f} present={hole_shown} hole={hole} "
        f"on_retained_sample={hole_retained} interpolated_hole={hole_lerped}"
    )
    if not hole or not hole_retained or hole_lerped:
        failed = True
    mid, after_fail, continued, after_tick, logical_proj, ready_jump, after_logical = outfit_not_ready()
    stayed = dist(mid, after_fail) <= 0.000001 and dist(after_fail, logical_proj) > 0.0005
    # Hidden ticks may move the body, but recovery must not snap it onto the logical point
    # or across a residual-cap jump.
    continued_from_body = (
        dist(after_tick, logical_proj) > 0.0005
        and ready_jump <= 0.000001
        and dist(continued, mid) > 0.0005
    )
    summary.append(
        f"outfit-not-ready mid={mid} after_fail={after_fail} logical_proj={logical_proj} "
        f"stayed={stayed} continued={continued} after_ready_tick={after_tick} "
        f"ready_jump={ready_jump:.6f} after_logical={after_logical} "
        f"continued_from_body={continued_from_body}"
    )
    if not stayed or not continued_from_body:
        failed = True
    kept, latest, arrival, later = same_time_burst()
    kept_latest = bool(kept) and dist(kept[-1], latest) <= 0.000001
    converged = later is not None and dist(later, latest) <= 0.000001
    summary.append(
        f"same-time-burst kept={len(kept)} latest={latest} arrival={arrival} after_100ms={later} "
        f"kept_latest={kept_latest} converged={converged}"
    )
    if len(kept) > CAP or not kept_latest or not converged:
        failed = True
    source_ok, source_line = source_keeps_step2_rules()
    summary.append(source_line)
    if not source_ok:
        failed = True
    summary_path = OUT / "step2-summary.txt"
    summary_path.write_text("\n".join(summary) + "\n", encoding="utf-8")
    print("\n".join(summary))
    print(f"summary={summary_path}")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
