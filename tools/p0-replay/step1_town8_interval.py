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
REANCHOR_SLACK = 0.72
COMMIT = "self-town8-reanchor"


def round4(v: float) -> float:
    return round(v + 0.0, 4)


def project(x: float, y: float) -> tuple[float, float]:
    return ((x - y) * 0.5, (x + y) * 0.25)


def unproject(u: float, v: float) -> tuple[float, float]:
    return (2.0 * v + u, 2.0 * v - u)


def settle_toward(pos, goal, dt: float):
    error = (goal[0] - pos[0], goal[1] - pos[1])
    err_len = dist(error, (0.0, 0.0))
    if err_len <= 1e-9:
        return goal
    logical = (2.0 * error[1] + error[0], 2.0 * error[1] - error[0])
    mag = math.hypot(logical[0], logical[1])
    if mag <= 1e-9:
        cap = dist(project(SPEED * dt * 1000.0, 0.0), (0.0, 0.0))
    else:
        step = SPEED * dt * 1000.0 / mag
        cap = dist(project(logical[0] * step, logical[1] * step), (0.0, 0.0))
    if err_len <= cap:
        return goal
    return (pos[0] + error[0] / err_len * cap, pos[1] + error[1] / err_len * cap)


def dist(a, b) -> float:
    return math.hypot(a[0] - b[0], a[1] - b[1])


def fmt(p) -> str:
    return f"({p[0]:.4f},{p[1]:.4f})"


LEAD_LIMIT = 0.56
CORRECT_DEADBAND = 0.34
CORRECT_FRACTION = 0.10


class Town8Travel:
    """Self Town8 presentation. Held drive walks at a stable speed; snapshots only correct."""

    def __init__(self, logical):
        self.logical = logical
        self.target = project(*logical)
        self.pending = (0.0, 0.0)
        self.remaining = 0.0
        self.presented = (0.0, 0.0)
        self.last_time = None
        self.interval = 0.0
        self.queue = []
        self.placed = False
        self.reenter = False
        self.walk_distance = 0.0
        self.drive = (0.0, 0.0)
        self.held = False
        self.authority_held_stop = False
        self.authority_moved = False
        self.gait = 0.0

    def begin_room_reentry(self) -> None:
        self.reenter = True

    def release(self) -> None:
        self.held = False
        self.drive = (0.0, 0.0)
        self.authority_held_stop = False
        self.authority_moved = False

    def set_drive(self, direction) -> None:
        if direction == (0.0, 0.0):
            self.release()
            return
        length = math.hypot(direction[0], direction[1]) or 1.0
        next_drive = (direction[0] / length, direction[1] / length)
        if self.held and (
            (next_drive[0] - self.drive[0]) ** 2 + (next_drive[1] - self.drive[1]) ** 2 > 0.0001
        ):
            self.authority_held_stop = False
            self.authority_moved = False
        self.drive = next_drive
        self.held = True

    def snapshot(self, logical, now: float) -> dict:
        before = self.presented
        leftover = dist(self.pending, (0.0, 0.0))
        previous_end = project(*self.logical)
        next_end = project(*logical)
        delta = (logical[0] - self.logical[0], logical[1] - self.logical[1])
        moving = delta[0] * delta[0] + delta[1] * delta[1] > 0.0001
        gap = 0.05 if self.last_time is None else now - self.last_time
        interval = 0.05
        if self.last_time is not None and gap >= 0.001:
            interval = min(gap, 0.25)
        self.last_time = now
        gap_ms = max(gap * 1000.0, 50.0)
        jump = math.hypot(delta[0], delta[1])
        discontinuity = self.reenter or (self.placed and jump > SPEED * gap_ms + REANCHOR_SLACK)
        self.reenter = False
        reanchored = False
        self.queue = []
        self.pending = (0.0, 0.0)
        self.remaining = 0.0
        self.target = next_end
        self.interval = 0.0
        if discontinuity:
            moving = False
            reanchored = True
            self.held = False
            self.drive = (0.0, 0.0)
            self.authority_held_stop = False
            self.authority_moved = False
        elif moving:
            if self.held:
                self.authority_moved = True
            self.authority_held_stop = False
        else:
            # A start idle packet is not a stop until authority has moved.
            self.authority_held_stop = self.held and self.authority_moved
        # A snapshot does not press or release the key. Replay sets the drive
        # from the commanded key, including before the first moving snapshot.
        if reanchored or not self.placed:
            self.presented = next_end
            self.placed = True
        self.logical = logical
        # The snapshot updates authority only. The body stays where it was drawn.
        return {
            "moving": moving,
            "leftover": leftover,
            "interval": self.interval,
            "before": before,
            "reanchored": reanchored,
        }

    def tick(self, dt: float) -> None:
        pos = self.presented
        walk = (0.0, 0.0)
        walk_len = 0.0
        direction = (0.0, 0.0)
        if self.held:
            mag = max(1.0, math.hypot(self.drive[0], self.drive[1]))
            logical_step = (self.drive[0] * SPEED * dt * 1000.0 / mag, self.drive[1] * SPEED * dt * 1000.0 / mag)
            walk = project(*logical_step)
            walk_len = dist(walk, (0.0, 0.0))
            if walk_len > 1e-9:
                direction = (walk[0] / walk_len, walk[1] / walk_len)
        if not self.held or self.authority_held_stop:
            nxt = settle_toward(pos, self.target, dt)
        elif walk_len <= 1e-9:
            nxt = pos
        else:
            nxt = (pos[0] + walk[0], pos[1] + walk[1])
            error = (self.target[0] - nxt[0], self.target[1] - nxt[1])
            along_err = error[0] * direction[0] + error[1] * direction[1]
            side = (error[0] - direction[0] * along_err, error[1] - direction[1] * along_err)
            mag = max(1.0, math.hypot(self.drive[0], self.drive[1]))
            deadband = dist(
                project(self.drive[0] * CORRECT_DEADBAND / mag, self.drive[1] * CORRECT_DEADBAND / mag),
                (0.0, 0.0),
            )
            budget = walk_len * CORRECT_FRACTION
            along_corr = 0.0
            if along_err > deadband:
                along_corr = min(along_err - deadband, budget)
            elif along_err < -deadband:
                along_corr = max(along_err + deadband, -budget)
            if walk_len + along_corr < 0.0:
                along_corr = -walk_len
            side_len = dist(side, (0.0, 0.0))
            if side_len <= budget:
                side_corr = side
            else:
                side_corr = (side[0] / side_len * budget, side[1] / side_len * budget)
            nxt = (
                nxt[0] + direction[0] * along_corr + side_corr[0],
                nxt[1] + direction[1] * along_corr + side_corr[1],
            )
            delta = (nxt[0] - pos[0], nxt[1] - pos[1])
            delta_len = dist(delta, (0.0, 0.0))
            max_step = walk_len * (1.0 + CORRECT_FRACTION)
            if delta_len > max_step:
                nxt = (pos[0] + delta[0] / delta_len * max_step, pos[1] + delta[1] / delta_len * max_step)
            if (nxt[0] - pos[0]) * direction[0] + (nxt[1] - pos[1]) * direction[1] < 0.0:
                nxt = pos
            lead = dist(project(self.drive[0] * LEAD_LIMIT / mag, self.drive[1] * LEAD_LIMIT / mag), (0.0, 0.0))
            ahead_before = (pos[0] - self.target[0]) * direction[0] + (pos[1] - self.target[1]) * direction[1]
            soft_start = lead * 0.65
            if ahead_before > soft_start and lead > soft_start:
                t = max(0.0, min(1.0, (ahead_before - soft_start) / (lead - soft_start)))
                taper = 1.0 + (0.25 - 1.0) * t
                step_dx, step_dy = nxt[0] - pos[0], nxt[1] - pos[1]
                along_step = step_dx * direction[0] + step_dy * direction[1]
                if along_step > 0.0:
                    nxt = (
                        pos[0] + (step_dx - direction[0] * along_step) + direction[0] * (along_step * taper),
                        pos[1] + (step_dy - direction[1] * along_step) + direction[1] * (along_step * taper),
                    )
            ahead_after = (nxt[0] - self.target[0]) * direction[0] + (nxt[1] - self.target[1]) * direction[1]
            if ahead_after > lead:
                nxt = (nxt[0] - direction[0] * (ahead_after - lead), nxt[1] - direction[1] * (ahead_after - lead))
            if (nxt[0] - pos[0]) * direction[0] + (nxt[1] - pos[1]) * direction[1] < 0.0:
                nxt = pos
        # Presentation resolve only. Logical authority is unchanged.
        nxt = project(*keep_standable(unproject(*nxt)))
        if self.held and not self.authority_held_stop and walk_len > 1e-9:
            lead = dist(project(self.drive[0] * LEAD_LIMIT / mag, self.drive[1] * LEAD_LIMIT / mag), (0.0, 0.0))
            ahead_before = (pos[0] - self.target[0]) * direction[0] + (pos[1] - self.target[1]) * direction[1]
            soft_start = lead * 0.65
            if ahead_before > soft_start and lead > soft_start:
                t = max(0.0, min(1.0, (ahead_before - soft_start) / (lead - soft_start)))
                taper = 1.0 + (0.25 - 1.0) * t
                step_dx, step_dy = nxt[0] - pos[0], nxt[1] - pos[1]
                along_step = step_dx * direction[0] + step_dy * direction[1]
                if along_step > 0.0:
                    nxt = (
                        pos[0] + (step_dx - direction[0] * along_step) + direction[0] * (along_step * taper),
                        pos[1] + (step_dy - direction[1] * along_step) + direction[1] * (along_step * taper),
                    )
            ahead_after = (nxt[0] - self.target[0]) * direction[0] + (nxt[1] - self.target[1]) * direction[1]
            if ahead_after > lead:
                nxt = (nxt[0] - direction[0] * (ahead_after - lead), nxt[1] - direction[1] * (ahead_after - lead))
            if (nxt[0] - pos[0]) * direction[0] + (nxt[1] - pos[1]) * direction[1] < 0.0:
                nxt = pos
            nxt = project(*keep_standable(unproject(*nxt)))
        travel = (nxt[0] - pos[0], nxt[1] - pos[1])
        self.walk_distance += dist(travel, (0.0, 0.0))
        if self.held and not self.authority_held_stop and walk_len > 1e-9:
            walked = (nxt[0] - pos[0]) * direction[0] + (nxt[1] - pos[1]) * direction[1]
            self.gait += max(0.0, min(walk_len, walked))
        self.presented = nxt
        self.limit_lead_gap()

    def limit_lead_gap(self) -> None:
        if not self.held:
            return
        auth = self.logical
        for _ in range(8):
            here = unproject(*self.presented)
            dx, dy = here[0] - auth[0], here[1] - auth[1]
            gap = math.hypot(dx, dy)
            if gap <= LEAD_LIMIT:
                return
            mag = max(1.0, math.hypot(self.drive[0], self.drive[1]))
            along = (dx * self.drive[0] + dy * self.drive[1]) / mag
            if along < 0.0:
                return
            keep = min(LEAD_LIMIT, gap - 0.0001)
            if keep < 0.0:
                keep = 0.0
            scale = keep / gap
            capped = (auth[0] + dx * scale, auth[1] + dy * scale)
            self.presented = project(*keep_standable(capped))


def build_path(intervals_ms, directions):
    logical = (2.0, -12.0)
    snaps = [(0.0, logical, "spawn", (0.0, 0.0))]
    t = 0
    for gap, direction in zip(intervals_ms, directions):
        t += gap
        step = SPEED * gap
        logical = (
            round4(logical[0] + direction[0] * step),
            round4(logical[1] + direction[1] * step),
        )
        snaps.append((t / 1000.0, logical, "move" if direction != (0.0, 0.0) else "stall", direction))
    return snaps


def replay(name: str, snaps, settle_s: float):
    state = Town8Travel(snaps[0][1])
    state.snapshot(snaps[0][1], 0.0)
    # The key goes down at the start of the path, before the first moving snapshot.
    first_move = next((snap[3] for snap in snaps if snap[3] != (0.0, 0.0)), (0.0, 0.0))
    state.set_drive(first_move)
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
            # The snapshot reports the interval that just ended. The next key
            # direction starts now, including a release before the stop snapshot.
            if snap_i + 1 < len(snaps):
                state.set_drive(snaps[snap_i + 1][3])
            else:
                state.release()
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
        "walk_distance": state.walk_distance,
        "queue": len(state.queue),
        "remaining": state.remaining,
    }


def write_csv(path: Path, rows) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    with path.open("w", newline="", encoding="utf-8") as handle:
        writer = csv.DictWriter(handle, fieldnames=list(rows[0].keys()))
        writer.writeheader()
        writer.writerows(rows)


def check_spawn_before_tick(summary) -> bool:
    ok = True
    for name, spawn, moved in (
        ("two-packets-before-tick-origin", (2.0, -12.0), (2.2, -12.0)),
        ("two-packets-before-tick-nonzero", (2.0, 3.0), (2.2, 3.0)),
    ):
        state = Town8Travel(spawn)
        state.snapshot(spawn, 0.0)
        before_tick = state.presented
        logical_after_spawn = state.logical
        state.snapshot(moved, 0.0)
        state.set_drive((1.0, 0.0))
        start = state.presented
        logical_after_move = state.logical
        state.tick(0.001)
        spawn_proj = project(*spawn)
        started_at_spawn = dist(start, spawn_proj) <= 0.0005
        started_at_origin = dist(start, (0.0, 0.0)) <= 0.0005 and dist(spawn_proj, (0.0, 0.0)) > 0.0005
        logical_immediate = logical_after_spawn == spawn and logical_after_move == moved
        summary.append(
            f"{name}: placed_before_tick={fmt(before_tick)} start_after_move={fmt(start)} "
            f"spawn_projection={fmt(spawn_proj)} started_at_spawn={started_at_spawn} "
            f"started_at_origin={started_at_origin} logical_updates_immediately={logical_immediate} "
            f"first_tick={fmt(state.presented)}"
        )
        if not started_at_spawn or started_at_origin or not logical_immediate:
            ok = False
        if name.endswith("nonzero") and dist(before_tick, spawn_proj) > 0.0005:
            ok = False
    # Appearance changes do not move logical position. While the atlas stays
    # placed, a switch and a switch-back must not rewrite the walking body.
    state = Town8Travel((2.0, 3.0))
    state.snapshot((2.0, 3.0), 0.0)
    state.snapshot((2.2, 3.0), 0.05)
    state.set_drive((1.0, 0.0))
    state.tick(0.016)
    walking = state.presented
    state.snapshot((2.2, 3.0), 0.10)
    after_switch = state.presented
    state.tick(0.016)
    continued = state.presented
    state.snapshot((2.2, 3.0), 0.15)
    after_back = state.presented
    spawn_proj = project(2.0, 3.0)
    pulled_back = (
        dist(walking, after_switch) > 0.0005
        or dist(continued, after_back) > 0.0005
        or dist(after_back, spawn_proj) <= 0.0005
        or dist(continued, walking) <= 0.0005
    )
    summary.append(
        f"outfit-switch-back: walking={fmt(walking)} after_switch={fmt(after_switch)} "
        f"continued={fmt(continued)} after_switch_back={fmt(after_back)} "
        f"pulled_back={pulled_back}"
    )
    if pulled_back:
        ok = False
    return ok


def check_emergency_stop(result, summary) -> bool:
    stop_jump = False
    for t, leftover, jump, _interval in result["arrivals"]:
        if abs(t - 0.100) < 1e-9:
            stop_jump = jump > 0.01
    landed = dist(result["final_present"], project(*result["final_logical"])) <= 0.0005
    summary.append(
        f"emergency-stop: stop_jump={stop_jump} "
        f"conserved={result['conserved']} landed={landed} max_frame_step={result['max_frame_step']:.6f}"
    )
    return not stop_jump and landed


def metrics(rows) -> dict:
    steps = [float(row["frame_step"]) for row in rows]
    moving = [step for step in steps if step > 1e-6]
    typical = sorted(moving)[len(moving) // 2] if moving else 0.0
    first_move = next((i for i, step in enumerate(steps) if step > 1e-6), len(steps))
    return {
        "stalls": sum(1 for step in steps if step <= 1e-6),
        "moving_stalls": sum(1 for step in steps[first_move:] if step <= 1e-6),
        "catchups": sum(1 for step in moving if typical > 0 and step > typical * 1.5),
        "typical": typical,
        "max_step": max(steps) if steps else 0.0,
    }


def check_reanchor(summary) -> bool:
    ok = True
    state = Town8Travel((2.0, -12.0))
    state.snapshot((2.0, -12.0), 0.0)
    state.tick(0.016)
    walked = state.walk_distance
    info = state.snapshot((6.0, -12.0), 0.050)
    snapped = dist(state.presented, project(6.0, -12.0)) <= 0.0005
    queue_clear = state.remaining <= 0 and len(state.queue) == 0
    jump_not_walked = abs(state.walk_distance - walked) <= 1e-9
    state.tick(0.016)
    stayed = dist(state.presented, project(6.0, -12.0)) <= 0.0005
    summary.append(
        f"teleport: reanchored={info['reanchored']} snapped={snapped} queue_clear={queue_clear} "
        f"jump_not_walked={jump_not_walked} stayed={stayed} present={fmt(state.presented)} "
        f"walk_distance={state.walk_distance:.6f}"
    )
    if not (info["reanchored"] and snapped and queue_clear and jump_not_walked and stayed):
        ok = False

    state = Town8Travel((2.0, -12.0))
    state.snapshot((2.0, -12.0), 0.0)
    state.snapshot((2.2, -12.0), 0.050)
    state.tick(0.010)
    walked = state.walk_distance
    info = state.snapshot((6.0, -12.0), 0.100)
    summary.append(
        f"teleport-while-queued: reanchored={info['reanchored']} present={fmt(state.presented)} "
        f"queue={len(state.queue)} remaining={state.remaining:.3f} "
        f"jump_not_walked={abs(state.walk_distance - walked) <= 1e-9}"
    )
    if not info["reanchored"] or dist(state.presented, project(6.0, -12.0)) > 0.0005 or state.queue or state.remaining > 0:
        ok = False
    if abs(state.walk_distance - walked) > 1e-9:
        ok = False

    state = Town8Travel((2.0, -12.0))
    state.snapshot((2.0, -12.0), 0.0)
    state.snapshot((2.2, -12.0), 0.050)
    state.tick(0.010)
    state.begin_room_reentry()
    walked = state.walk_distance
    info = state.snapshot((-12.5, -9.5), 0.080)
    spawn = project(-12.5, -9.5)
    summary.append(
        f"room-reentry: reanchored={info['reanchored']} present={fmt(state.presented)} spawn={fmt(spawn)} "
        f"queue={len(state.queue)} remaining={state.remaining:.3f} "
        f"jump_not_walked={abs(state.walk_distance - walked) <= 1e-9}"
    )
    if not info["reanchored"] or dist(state.presented, spawn) > 0.0005 or state.queue or state.remaining > 0:
        ok = False
    if abs(state.walk_distance - walked) > 1e-9:
        ok = False

    state = Town8Travel((2.0, -12.0))
    state.snapshot((2.0, -12.0), 0.0)
    state.snapshot((2.2, -12.0), 0.050)
    state.set_drive((1.0, 0.0))
    state.tick(0.016)
    before = state.presented
    info = state.snapshot((2.4, -12.0), 0.350)
    summary.append(
        f"long-gap-300ms: reanchored={info['reanchored']} snapped={dist(before, state.presented) > 0.01} "
        f"present={fmt(state.presented)}"
    )
    if info["reanchored"] or dist(before, state.presented) > 0.01:
        ok = False
    return ok


def logical_lead(state) -> float:
    here = unproject(*state.presented)
    mag = max(1.0, math.hypot(state.drive[0], state.drive[1]))
    return ((here[0] - state.logical[0]) * state.drive[0] + (here[1] - state.logical[1]) * state.drive[1]) / mag


CIRCLES = ((0.0, 0.0, 1.25), (10.0, 14.0, 0.4), (14.0, 10.0, 0.4))
RECTS = (
    (-12.0, -8.0, -4.0, 0.0),
    (-8.0, -5.0, 4.0, 6.0),
    (-5.0, 0.0, 8.0, 12.0),
    (8.0, 12.0, -4.0, 0.0),
    (-4.0, 0.0, -12.0, -8.0),
)
PLAYER_RADIUS = 0.35
CENTER_BOUND = 15.65


def resolve_position(logical):
    px = max(-CENTER_BOUND, min(CENTER_BOUND, logical[0]))
    py = max(-CENTER_BOUND, min(CENTER_BOUND, logical[1]))
    for _ in range(3):
        px = max(-CENTER_BOUND, min(CENTER_BOUND, px))
        py = max(-CENTER_BOUND, min(CENTER_BOUND, py))
        for cx, cy, radius in CIRCLES:
            dx, dy = px - cx, py - cy
            dist_now = math.hypot(dx, dy)
            min_dist = radius + PLAYER_RADIUS
            if dist_now < min_dist:
                if dist_now == 0.0:
                    px, py = cx + min_dist, cy
                else:
                    px = cx + dx * min_dist / dist_now
                    py = cy + dy * min_dist / dist_now
        for min_x, max_x, min_y, max_y in RECTS:
            nearest_x = min(max(px, min_x), max_x)
            nearest_y = min(max(py, min_y), max_y)
            dx, dy = px - nearest_x, py - nearest_y
            dist_sq = dx * dx + dy * dy
            if dist_sq == 0.0:
                pens = (px - min_x, max_x - px, py - min_y, max_y - py)
                min_pen = min(pens)
                if min_pen == pens[0]:
                    px = min_x - PLAYER_RADIUS
                elif min_pen == pens[1]:
                    px = max_x + PLAYER_RADIUS
                elif min_pen == pens[2]:
                    py = min_y - PLAYER_RADIUS
                else:
                    py = max_y + PLAYER_RADIUS
            elif dist_sq < PLAYER_RADIUS * PLAYER_RADIUS:
                dist_now = math.sqrt(dist_sq)
                px = nearest_x + dx * PLAYER_RADIUS / dist_now
                py = nearest_y + dy * PLAYER_RADIUS / dist_now
    return (
        max(-CENTER_BOUND, min(CENTER_BOUND, px)),
        max(-CENTER_BOUND, min(CENTER_BOUND, py)),
    )


def can_stand(pos) -> bool:
    x, y = pos
    if abs(x) > CENTER_BOUND or abs(y) > CENTER_BOUND:
        return False
    for cx, cy, radius in CIRCLES:
        if math.hypot(x - cx, y - cy) < radius + PLAYER_RADIUS:
            return False
    for min_x, max_x, min_y, max_y in RECTS:
        dx = x - min(max(x, min_x), max_x)
        dy = y - min(max(y, min_y), max_y)
        if dx * dx + dy * dy < PLAYER_RADIUS * PLAYER_RADIUS - 0.000001:
            return False
    return True


def ensure_standable(logical):
    resolved = logical
    for _ in range(4):
        if can_stand(resolved):
            return resolved
        resolved = resolve_position(resolved)
        if can_stand(resolved):
            return resolved
        for cx, cy, radius in CIRCLES:
            dx, dy = resolved[0] - cx, resolved[1] - cy
            dist_now = math.hypot(dx, dy)
            min_dist = radius + PLAYER_RADIUS
            if dist_now < min_dist:
                if dist_now <= 1e-9:
                    resolved = (cx + min_dist + 0.0001, cy)
                else:
                    scale = (min_dist + 0.0001) / dist_now
                    resolved = (cx + dx * scale, cy + dy * scale)
        for min_x, max_x, min_y, max_y in RECTS:
            nearest_x = min(max(resolved[0], min_x), max_x)
            nearest_y = min(max(resolved[1], min_y), max_y)
            dx, dy = resolved[0] - nearest_x, resolved[1] - nearest_y
            dist_now = math.hypot(dx, dy)
            if dist_now < PLAYER_RADIUS:
                if dist_now <= 1e-9:
                    resolved = (nearest_x, nearest_y - PLAYER_RADIUS - 0.0001)
                else:
                    scale = (PLAYER_RADIUS + 0.0001) / dist_now
                    resolved = (nearest_x + dx * scale, nearest_y + dy * scale)
    return resolved


def keep_standable(logical):
    if can_stand(logical):
        return logical
    return ensure_standable(resolve_position(logical))


def step_authority(pos, drive, dt_ms):
    if drive == (0.0, 0.0) or dt_ms <= 0.0:
        return pos
    mag = max(1.0, math.hypot(drive[0], drive[1]))
    dist_step = dt_ms * SPEED / mag
    return keep_standable((pos[0] + drive[0] * dist_step, pos[1] + drive[1] * dist_step))


def blocked(logical) -> str:
    x, y = logical
    nearest_x = min(max(x, -12.0), -8.0)
    nearest_y = min(max(y, -4.0), 0.0)
    if (x - nearest_x) ** 2 + (y - nearest_y) ** 2 < 0.35 ** 2 - 1e-9:
        return "cabin"
    if math.hypot(x, y) < 1.60 - 1e-9:
        return "tree"
    return ""


def check_prediction_bounds(summary) -> bool:
    ok = True
    for dt in (1.0 / 60.0, 0.033, 0.050, 0.067):
        state = Town8Travel((2.0, -12.0))
        state.snapshot((2.0, -12.0), 0.0)
        state.set_drive((1.0, 0.0))
        max_lead = 0.0
        for _ in range(30):
            state.tick(dt)
            max_lead = max(max_lead, logical_lead(state))
        summary.append(f"lead-clamp dt={dt:.5f} max_logical_lead={max_lead:.4f} within={max_lead <= LEAD_LIMIT + 1e-4}")
        if max_lead > LEAD_LIMIT + 1e-4:
            ok = False

    for name, drive in (("W", (1.0, 1.0)), ("D", (1.0, -1.0)), ("east", (1.0, 0.0))):
        state = Town8Travel((2.0, -12.0))
        state.snapshot((2.0, -12.0), 0.0)
        state.set_drive(drive)
        for _ in range(8):
            state.tick(0.016)
        state.release()
        before = state.presented
        state.tick(0.016)
        step = dist(before, state.presented)
        mag = max(1.0, math.hypot(drive[0], drive[1]))
        walk = dist(project(drive[0] * SPEED * 16.0 / mag, drive[1] * SPEED * 16.0 / mag), (0.0, 0.0))
        east = dist(project(SPEED * 16.0, 0.0), (0.0, 0.0))
        follows = abs(step - walk) <= 1e-6 or dist(state.presented, state.target) <= 1e-6
        summary.append(
            f"settle-{name}: step={step:.6f} walk_proj={walk:.6f} east_cap={east:.6f} follows_direction={follows}"
        )
        if not follows:
            ok = False

    # Authority stops at the cabin south face and the tree.
    # Every presentation frame must stay standable, including before the stop snapshot.
    wall_cases = (
        ("cabin-hold", (-10.0, -5.2), (0.0, 1.0), None, None),
        ("cabin-graze", (-7.72, -5.05), (0.0, 1.0), None, None),
        ("cabin-release", (-10.0, -5.2), (0.0, 1.0), 0.55, None),
        ("cabin-reverse", (-10.0, -5.2), (0.0, 1.0), None, (0.55, (0.0, -1.0))),
        ("tree-hold", (-2.2, 0.0), (1.0, 0.0), None, None),
        ("tree-graze", (-2.05, -0.85), (1.0, 0.0), None, None),
        ("tree-release", (-2.2, 0.0), (1.0, 0.0), 0.55, None),
        ("tree-reverse", (-2.2, 0.0), (1.0, 0.0), None, (0.55, (-1.0, 0.0))),
    )
    for dt in (1.0 / 60.0, 0.033, 0.050, 0.067):
        for name, start, drive, release_at, reverse in wall_cases:
            state = Town8Travel(start)
            state.snapshot(start, 0.0)
            state.set_drive(drive)
            logical = start
            unstandable = 0
            max_lead = 0.0
            gait_inside = 0.0
            gait_blocked = 0.0
            crossed = 0
            t = 0.0
            next_snap = 0.05
            while t < 1.20 - 1e-12:
                if release_at is not None and t + 1e-12 >= release_at:
                    state.release()
                    drive_now = (0.0, 0.0)
                elif reverse is not None and t + 1e-12 >= reverse[0]:
                    state.set_drive(reverse[1])
                    drive_now = reverse[1]
                else:
                    drive_now = drive if state.held else (0.0, 0.0)
                while next_snap <= t + 1e-12:
                    logical = step_authority(logical, drive_now, 50.0)
                    state.snapshot(logical, next_snap)
                    next_snap = round(next_snap + 0.05, 6)
                before_gait = state.gait
                before_body = unproject(*state.presented)
                state.tick(dt)
                body = unproject(*state.presented)
                gait_step = state.gait - before_gait
                if blocked(body):
                    unstandable += 1
                    gait_inside += gait_step
                # Straight holds: gait after the body is already on the stop is
                # blocked walking, not travel up to the stop.
                if name.endswith("-hold") and state.held:
                    if name.startswith("cabin") and before_body[1] >= -4.35 - 1e-4 and gait_step > 1e-6:
                        gait_blocked += gait_step
                    if name.startswith("tree") and before_body[0] >= -1.6 - 1e-4 and gait_step > 1e-6:
                        gait_blocked += gait_step
                    if name.startswith("cabin") and body[1] > -4.35 + 1e-4:
                        crossed += 1
                    if name.startswith("tree") and body[0] > -1.6 + 1e-4:
                        crossed += 1
                if state.held:
                    mag = max(1.0, math.hypot(state.drive[0], state.drive[1]))
                    lead = ((body[0] - state.logical[0]) * state.drive[0] + (body[1] - state.logical[1]) * state.drive[1]) / mag
                    max_lead = max(max_lead, lead)
                t = round(t + dt, 6)
            body = unproject(*state.presented)
            stayed_out = blocked(body) == "" and unstandable == 0 and crossed == 0
            summary.append(
                f"wall-{name} dt={dt:.5f}: unstandable_frames={unstandable} crossed={crossed} "
                f"final_body=({body[0]:.4f},{body[1]:.4f}) authority=({logical[0]:.4f},{logical[1]:.4f}) "
                f"max_lead={max_lead:.4f} gait_inside={gait_inside:.6f} gait_blocked={gait_blocked:.6f} stayed_out={stayed_out}"
            )
            if not stayed_out or max_lead > LEAD_LIMIT + 1e-4 or gait_inside > 1e-9 or gait_blocked > 1e-6:
                ok = False

    # Ten move snapshots before the first tick. The body must not jump on arrival.
    # Later ticks close the lag without a snap.
    state = Town8Travel((2.0, -12.0))
    state.snapshot((2.0, -12.0), 0.0)
    state.set_drive((1.0, 0.0))
    state.tick(0.016)
    held = state.presented
    logical = (2.0, -12.0)
    snap_jump = 0.0
    for i in range(1, 11):
        logical = (round4(logical[0] + 0.2), -12.0)
        before = state.presented
        state.snapshot(logical, i * 0.05)
        snap_jump = max(snap_jump, dist(before, state.presented))
    residual = dist(unproject(*state.presented), state.logical)
    stayed = dist(state.presented, held) <= 0.000001 and snap_jump <= 0.000001
    max_catch = 0.0
    for _ in range(80):
        before = state.presented
        state.tick(0.016)
        max_catch = max(max_catch, dist(before, state.presented))
    closed = dist(unproject(*state.presented), state.logical)
    # 16 ms east walk projection is about 0.037, and correction stays within 10 percent.
    bounded = max_catch <= 0.045
    summary.append(
        f"backlog-before-tick: snap_jump={snap_jump:.6f} stayed={stayed} residual_after_snaps={residual:.6f} "
        f"closed={closed:.6f} max_catch_step={max_catch:.6f} bounded={bounded} "
        f"body=({unproject(*state.presented)[0]:.4f},{unproject(*state.presented)[1]:.4f})"
    )
    if not stayed or not bounded or closed > LEAD_LIMIT + 1e-4:
        ok = False

    # Start idle snapshot after the key is held must not pull the body back.
    state = Town8Travel((4.0, 2.0))
    state.snapshot((4.0, 2.0), 0.0)
    state.set_drive((1.0, -1.0))
    t = 0.0
    dt = 1.0 / 60.0
    while t + dt < 0.050 - 1e-12:
        state.tick(dt)
        t += dt
    before_idle = unproject(*state.presented)
    state.snapshot((4.0, 2.0), 0.050)
    stop = state.authority_held_stop
    pulled = False
    prev = before_idle
    for _ in range(3):
        state.tick(dt)
        now = unproject(*state.presented)
        if now[0] < prev[0] - 1e-6 or now[1] > prev[1] + 1e-6:
            pulled = True
        prev = now
    summary.append(
        f"start-idle: before={fmt(before_idle)} stop={stop} pulled_back={pulled} after={fmt(prev)}"
    )
    if stop or pulled or dist(before_idle, (4.0, 2.0)) <= 0.0005:
        ok = False

    # A later idle snapshot, after authority has moved, still holds the stop.
    state = Town8Travel((4.0, 2.0))
    state.snapshot((4.0, 2.0), 0.0)
    state.set_drive((1.0, -1.0))
    state.snapshot((4.2, 1.8), 0.050)
    state.tick(0.016)
    state.snapshot((4.2, 1.8), 0.100)
    held_stop = state.authority_held_stop
    summary.append(f"moved-then-idle: authority_held_stop={held_stop}")
    if not held_stop:
        ok = False

    # 67 ms approach to the cabin south-east corner must keep logical gap within 0.36.
    state = Town8Travel((-10.0, -6.0))
    state.snapshot((-10.0, -6.0), 0.0)
    state.set_drive((1.0, 1.0))
    logical = (-10.0, -6.0)
    t = 0.0
    next_snap = 0.05
    max_gap = 0.0
    corner_unstandable = 0
    while t < 1.20 - 1e-12:
        while next_snap <= t + 1e-12:
            logical = step_authority(logical, (1.0, 1.0), 50.0)
            state.snapshot(logical, next_snap)
            next_snap = round(next_snap + 0.05, 6)
        state.tick(0.067)
        body = unproject(*state.presented)
        max_gap = max(max_gap, dist(body, state.logical))
        if not can_stand(body):
            corner_unstandable += 1
        t = round(t + 0.067, 6)
    summary.append(
        f"cabin-corner-67ms: max_logical_gap={max_gap:.6f} unstandable={corner_unstandable} "
        f"within={max_gap <= LEAD_LIMIT + 1e-6}"
    )
    if max_gap > LEAD_LIMIT + 1e-6 or corner_unstandable:
        ok = False

    # Approach frames must stay standable, including the small tree and cabin penetrations.
    approach_cases = (
        ("cabin-diagonal", (-10.8, -6.0), (1.0, 1.0)),
        ("tree-north", (0.0, -3.0), (0.0, 1.0)),
    )
    for dt in (1.0 / 60.0, 0.050):
        for name, start, drive in approach_cases:
            state = Town8Travel(start)
            state.snapshot(start, 0.0)
            state.set_drive(drive)
            logical = start
            t = 0.0
            next_snap = 0.05
            bad = 0
            while t < 0.90 - 1e-12:
                while next_snap <= t + 1e-12:
                    logical = step_authority(logical, drive, 50.0)
                    state.snapshot(logical, next_snap)
                    next_snap = round(next_snap + 0.05, 6)
                state.tick(dt)
                if not can_stand(unproject(*state.presented)):
                    bad += 1
                t += dt
            summary.append(f"stand-{name} dt={dt:.5f}: unstandable_frames={bad}")
            if bad:
                ok = False

    # Holding into a wall from the stand point must not cross it, even before authority moves.
    for name, start, drive, axis, limit in (
        ("cabin-rest", (-10.0, -4.35), (0.0, 1.0), 1, -4.35),
        ("tree-rest", (-1.6, 0.0), (1.0, 0.0), 0, -1.6),
    ):
        state = Town8Travel(start)
        state.snapshot(start, 0.0)
        state.set_drive(drive)
        crossed = 0
        bad = 0
        t = 0.0
        next_snap = 0.05
        while t < 0.40 - 1e-12:
            while next_snap <= t + 1e-12:
                state.snapshot(start, next_snap)
                next_snap = round(next_snap + 0.05, 6)
            state.tick(1.0 / 60.0)
            body = unproject(*state.presented)
            if not can_stand(body):
                bad += 1
            if body[axis] > limit + 1e-4:
                crossed += 1
            t += 1.0 / 60.0
        summary.append(f"wall-{name}: unstandable={bad} crossed={crossed}")
        if bad or crossed:
            ok = False
    return ok


def main() -> int:
    OUT.mkdir(parents=True, exist_ok=True)
    alternate = [33, 50, 67, 33, 50, 67, 33, 50, 67]
    long_alternate = [33, 50, 67] * 20
    cases = [
        ("alternate-straight", build_path(alternate + [50, 50], [(1.0, 0.0)] * 9 + [(0.0, 0.0)] * 2), 0.25),
        ("alternate-turn", build_path(alternate + [50, 50], [(1.0, 0.0)] * 6 + [(0.0, 1.0)] * 3 + [(0.0, 0.0)] * 2), 0.25),
        ("alternate-straight-3s", build_path(long_alternate + [50, 50, 50], [(1.0, 0.0)] * 60 + [(0.0, 0.0)] * 3), 0.40),
        ("alternate-turn-3s", build_path(long_alternate + [50, 50, 50], [(1.0, 0.0)] * 40 + [(0.0, 1.0)] * 20 + [(0.0, 0.0)] * 3), 0.40),
        ("late-straight", build_path([50, 50, 120, 50, 150, 50, 50], [(1.0, 0.0)] * 5 + [(0.0, 0.0)] * 2), 0.25),
        ("stall-stop", build_path([50, 50, 50, 50, 50, 50], [(1.0, 0.0)] * 3 + [(0.0, 0.0)] * 3), 0.25),
        ("stall-mid-travel", build_path([67, 33, 50, 50], [(1.0, 0.0), (0.0, 0.0), (0.0, 0.0), (0.0, 0.0)]), 0.25),
        ("reverse-mid-travel", build_path([67, 33, 50, 50, 50, 50], [(1.0, 0.0), (-1.0, 0.0), (-1.0, 0.0), (-1.0, 0.0), (0.0, 0.0), (0.0, 0.0)]), 0.25),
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
        landed = dist(result["final_present"], project(*result["final_logical"])) <= 0.002
        # Prediction may lead and then correct. Cumulative presentation distance
        # is no longer required to equal the logical path. Landing and a bounded
        # frame step are the continuity checks.
        stall_snap = False
        if name == "stall-mid-travel":
            for row in result["rows"]:
                if row["event"] == "stall" and float(row["frame_step"]) > 0.01:
                    stall_snap = True
            # A release may still ease toward authority. That ease is not a snap.
        line = (
            f"{name}: frames={len(result['rows'])} cum_logical={result['cum_logical']:.6f} "
            f"cum_present={result['cum_present']:.6f} gap={result['gap']:.6f} "
            f"conserved={result['conserved']} landed={landed} stall_snap={stall_snap} "
            f"max_frame_step={result['max_frame_step']:.6f} csv={csv_path}"
        )
        summary.append(line)
        if name.endswith("-3s"):
            stats = metrics(result["rows"])
            stop_rows = [row for row in result["rows"] if row["event"] == "stall"]
            walk_rows = [row for row in result["rows"] if 33 <= int(row["time_ms"]) <= 2999]
            walk_stalls = sum(1 for row in walk_rows if float(row["frame_step"]) <= 1e-6)
            gap_after_stop = dist(result["final_present"], project(*result["final_logical"]))
            summary.append(
                f"  duration_ms={result['rows'][-1]['time_ms']} stalls={stats['stalls']} "
                f"walk_stalls={walk_stalls} moving_stalls={stats['moving_stalls']} catchups={stats['catchups']} "
                f"typical_step={stats['typical']:.6f} max_step={stats['max_step']:.6f} "
                f"walk_distance={result['walk_distance']:.6f} gap_after_stop={gap_after_stop:.6f} "
                f"gap_cleared={gap_after_stop <= 0.0005} stop_events={len(stop_rows)}"
            )
            if gap_after_stop > 0.002 or int(result["rows"][-1]["time_ms"]) < 3000:
                failed = True
            if result["max_frame_step"] > 0.004:
                failed = True
        else:
            for t, leftover, jump, interval in result["arrivals"]:
                summary.append(
                    f"  arrival t_ms={int(round(t*1000))} leftover={leftover:.6f} "
                    f"snapshot_jump={jump:.6f} interval_ms={interval*1000:.1f}"
                )
        if not landed or stall_snap or result["max_frame_step"] > 0.004:
            failed = True
        if name == "stall-mid-travel" and not check_emergency_stop(result, summary):
            failed = True
        if name == "reverse-mid-travel":
            reverse_jump = any(row["event"] == "move" and float(row["frame_step"]) > 0.01 for row in result["rows"])
            summary.append(f"  reverse_jump={reverse_jump}")
            if reverse_jump or not landed:
                failed = True
    spawn_ok = check_spawn_before_tick(summary)
    if not spawn_ok:
        failed = True
    if not check_reanchor(summary):
        failed = True
    if not check_prediction_bounds(summary):
        failed = True
    summary_path = OUT / "step1-summary.txt"
    summary_path.write_text("\n".join(summary) + "\n", encoding="utf-8")
    print("\n".join(summary))
    print(f"summary={summary_path}")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
