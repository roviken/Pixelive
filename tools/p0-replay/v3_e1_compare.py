"""Offline comparison of E1 arrivals against Town8 presentation rules.

Reads the Win64 probe CSV and eval JSON. Does not start Unity, Windows, or WebGL.
Replay uses each CSV arrival interval and that arrival's snapLdx/snapLdy.
It does not invent travel as interval times a fixed speed.

  python tools/p0-replay/v3_e1_compare.py
"""
from __future__ import annotations

import csv
import json
import math
import sys
from pathlib import Path

EVAL = Path(r"C:\Users\Dan\orca\qa-evidence\p0-sustained-move\evaluate_acceptance.py")
DATA = Path(r"F:\PixeliveJitter-8e95025\out-v3")
OUT = Path(__file__).resolve().parent / "out"
SPEED = 0.004
REANCHOR_SLACK = 0.72
CAM_SNAP_PPU = 128.0

sys.path.insert(0, str(EVAL.parent))
import evaluate_acceptance as acc  # noqa: E402


def project(x: float, y: float) -> tuple[float, float]:
    return ((x - y) * 0.5, (x + y) * 0.25)


def unproject(u: float, v: float) -> tuple[float, float]:
    return (2.0 * v + u, 2.0 * v - u)


def dist(a, b) -> float:
    return math.hypot(a[0] - b[0], a[1] - b[1])


def pct(vals, p):
    return acc.pct(vals, p)


def load_csv(path: Path):
    with path.open(newline="", encoding="utf-8-sig") as handle:
        reader = csv.DictReader(handle)
        columns = list(reader.fieldnames or [])
        rows = list(reader)
    return columns, rows


def groups(rows):
    out = {}
    for row in rows:
        out.setdefault(row["caseId"], []).append(row)
    return out


def device_metrics(rows, height):
    return acc.evaluate_group(rows, height)


def speed_bins(rows, height, trim_head=10, trim_tail=2):
    ppu = height / 8.4375
    kept = rows[trim_head : len(rows) - trim_tail]
    direction = rows[0]["dir"]
    if direction in ("W", "S"):
        steps = [abs(float(r["bodyDy"])) * ppu for r in kept]
    else:
        steps = [abs(float(r["bodyDx"])) * ppu for r in kept]
    med = pct(steps, 50) or 0.0
    ratios = [s / med for s in steps] if med > 1e-9 else []
    bins = {
        "stall_<0.01px": sum(1 for s in steps if s < 0.01),
        "lt_0.75x": sum(1 for r in ratios if r < 0.75),
        "0.75_to_1.35x": sum(1 for r in ratios if 0.75 <= r <= 1.35),
        "gt_1.35x": sum(1 for r in ratios if r > 1.35),
        "gt_1.5x": sum(1 for r in ratios if r > 1.5),
    }
    return {
        "n": len(steps),
        "median_px": med,
        "p10_ratio": pct(ratios, 10),
        "p50_ratio": pct(ratios, 50),
        "p90_ratio": pct(ratios, 90),
        "max_ratio": max(ratios) if ratios else None,
        "bins": bins,
        "steps": steps,
    }


class IntervalTravel:
    """79db054 / 2099cce self travel. reanchor=False matches 79db054."""

    def __init__(self, logical, reanchor: bool):
        self.reanchor = reanchor
        self.logical = logical
        self.target = project(*logical)
        self.pending = (0.0, 0.0)
        self.remaining = 0.0
        self.presented = self.target
        self.last_time = None
        self.queue = []
        self.placed = False
        self.reanchors = 0

    def snapshot(self, logical, now, interval_override=None):
        previous_end = project(*self.logical)
        next_end = project(*logical)
        delta = (logical[0] - self.logical[0], logical[1] - self.logical[1])
        moving = delta[0] * delta[0] + delta[1] * delta[1] > 0.0001
        gap = 0.05 if self.last_time is None else now - self.last_time
        interval = 0.05
        if self.last_time is not None and gap >= 0.001:
            interval = min(gap, 0.25)
        if interval_override is not None and self.last_time is not None:
            interval = interval_override
        self.last_time = now
        gap_ms = max(gap * 1000.0, 50.0)
        jump = math.hypot(delta[0], delta[1])
        discontinuity = self.reanchor and self.placed and jump > SPEED * gap_ms + REANCHOR_SLACK
        if discontinuity:
            self.queue = []
            self.pending = (0.0, 0.0)
            self.remaining = 0.0
            self.target = next_end
            self.presented = next_end
            self.reanchors += 1
        else:
            unfinished = self.remaining > 0 or len(self.queue) > 0
            if moving:
                travel = (next_end[0] - previous_end[0], next_end[1] - previous_end[1])
                if unfinished:
                    self.queue.append((travel, interval, next_end))
                else:
                    self.target = next_end
                    start = self.presented if self.placed else previous_end
                    self.pending = (self.target[0] - start[0], self.target[1] - start[1])
                    self.remaining = interval
            elif not unfinished:
                self.target = next_end
                self.pending = (0.0, 0.0)
                self.remaining = 0.0
            if not self.placed:
                traveling = self.remaining > 0 or len(self.queue) > 0
                self.presented = previous_end if traveling else next_end
                self.placed = True
        self.logical = logical
        self.placed = True

    def tick(self, dt):
        budget = dt
        while budget > 0 and (self.remaining > 0 or self.queue):
            if self.remaining <= 0:
                travel, duration, end = self.queue.pop(0)
                self.pending = travel
                self.remaining = duration
                self.target = end
            if self.remaining <= 0:
                break
            step = min(self.remaining, budget)
            travel = (
                self.pending[0] * (step / self.remaining),
                self.pending[1] * (step / self.remaining),
            )
            self.remaining -= step
            self.pending = (self.pending[0] - travel[0], self.pending[1] - travel[1])
            budget -= step
        self.presented = (self.target[0] - self.pending[0], self.target[1] - self.pending[1])


class PredictTravel:
    """Self prediction after this change. Held key walks at 0.004 per ms.

    Snapshot writes authority and the presentation target. It does not set speed
    from the arrival interval or from displacement divided by that interval.
    """

    def __init__(self, logical, drive):
        self.logical = logical
        self.target = project(*logical)
        self.presented = self.target
        self.placed = True
        self.reanchors = 0
        self.last_time = None
        self.drive = drive
        self.held = True
        self.authority_held_stop = False
        self.lead_stops = 0
        self.max_lead = 0.0
        self.pending = (0.0, 0.0)
        self.remaining = 0.0
        self.queue = []

    def snapshot(self, logical, now, interval_override=None):
        delta = (logical[0] - self.logical[0], logical[1] - self.logical[1])
        gap = 0.05 if self.last_time is None else now - self.last_time
        self.last_time = now
        gap_ms = max(gap * 1000.0, 50.0)
        jump = math.hypot(delta[0], delta[1])
        if self.placed and jump > SPEED * gap_ms + REANCHOR_SLACK:
            self.target = project(*logical)
            self.presented = self.target
            self.held = False
            self.reanchors += 1
            self.authority_held_stop = False
        else:
            self.target = project(*logical)
            self.authority_held_stop = self.held and jump * jump <= 0.0001
        self.logical = logical

    def tick(self, dt):
        pos = self.presented
        walk = (0.0, 0.0)
        walk_len = 0.0
        direction = (0.0, 0.0)
        if self.held:
            mag = max(1.0, math.hypot(self.drive[0], self.drive[1]))
            logical_step = (
                self.drive[0] * SPEED * dt * 1000.0 / mag,
                self.drive[1] * SPEED * dt * 1000.0 / mag,
            )
            walk = project(*logical_step)
            walk_len = dist(walk, (0.0, 0.0))
            if walk_len > 1e-9:
                direction = (walk[0] / walk_len, walk[1] / walk_len)
                ahead = (pos[0] - self.target[0], pos[1] - self.target[1])
                ahead_along = ahead[0] * direction[0] + ahead[1] * direction[1]
                self.max_lead = max(self.max_lead, ahead_along)
        if not self.held or self.authority_held_stop:
            error = (self.target[0] - pos[0], self.target[1] - pos[1])
            err_len = dist(error, (0.0, 0.0))
            logical = (2.0 * error[1] + error[0], 2.0 * error[1] - error[0])
            mag = math.hypot(logical[0], logical[1])
            if mag <= 1e-9:
                cap = dist(project(SPEED * dt * 1000.0, 0.0), (0.0, 0.0))
            else:
                step = SPEED * dt * 1000.0 / mag
                cap = dist(project(logical[0] * step, logical[1] * step), (0.0, 0.0))
            if err_len <= cap:
                nxt = self.target
            elif err_len > 0.0:
                nxt = (pos[0] + error[0] / err_len * cap, pos[1] + error[1] / err_len * cap)
            else:
                nxt = pos
        elif walk_len <= 1e-9:
            nxt = pos
        else:
            nxt = (pos[0] + walk[0], pos[1] + walk[1])
            error = (self.target[0] - nxt[0], self.target[1] - nxt[1])
            along_err = error[0] * direction[0] + error[1] * direction[1]
            side = (error[0] - direction[0] * along_err, error[1] - direction[1] * along_err)
            mag = max(1.0, math.hypot(self.drive[0], self.drive[1]))
            deadband = dist(
                project(self.drive[0] * 0.34 / mag, self.drive[1] * 0.34 / mag),
                (0.0, 0.0),
            )
            budget = walk_len * 0.10
            along_corr = 0.0
            if along_err > deadband:
                along_corr = min(along_err - deadband, budget)
            elif along_err < -deadband:
                along_corr = max(along_err + deadband, -budget)
            if walk_len + along_corr < 0.0:
                along_corr = -walk_len
            side_len = dist(side, (0.0, 0.0))
            side_corr = side if side_len <= budget else (side[0] / side_len * budget, side[1] / side_len * budget)
            nxt = (
                nxt[0] + direction[0] * along_corr + side_corr[0],
                nxt[1] + direction[1] * along_corr + side_corr[1],
            )
            delta = (nxt[0] - pos[0], nxt[1] - pos[1])
            delta_len = dist(delta, (0.0, 0.0))
            max_step = walk_len * 1.10
            if delta_len > max_step:
                nxt = (pos[0] + delta[0] / delta_len * max_step, pos[1] + delta[1] / delta_len * max_step)
            if (nxt[0] - pos[0]) * direction[0] + (nxt[1] - pos[1]) * direction[1] < 0.0:
                nxt = pos
            lead = dist(
                project(self.drive[0] * 0.36 / mag, self.drive[1] * 0.36 / mag),
                (0.0, 0.0),
            )
            ahead_after = (nxt[0] - self.target[0]) * direction[0] + (nxt[1] - self.target[1]) * direction[1]
            if ahead_after > lead:
                nxt = (nxt[0] - direction[0] * (ahead_after - lead), nxt[1] - direction[1] * (ahead_after - lead))
                self.lead_stops += 1
            if (nxt[0] - pos[0]) * direction[0] + (nxt[1] - pos[1]) * direction[1] < 0.0:
                nxt = pos
        self.presented = nxt


class Fixed50Travel:
    """8e95025: each moving snapshot replaces travel and plays the new delta over 50 ms."""

    def __init__(self, logical):
        self.logical = logical
        self.target = project(*logical)
        self.pending = (0.0, 0.0)
        self.remaining = 0.0
        self.presented = self.target
        self.placed = False
        self.reanchors = 0
        self.last_time = None

    def snapshot(self, logical, now, interval_override=None):
        delta = (logical[0] - self.logical[0], logical[1] - self.logical[1])
        moving = delta[0] * delta[0] + delta[1] * delta[1] > 0.0001
        self.target = project(*logical)
        projected = project(delta[0], delta[1])
        self.pending = projected if moving else (0.0, 0.0)
        self.remaining = 0.05 if moving else 0.0
        self.last_time = now
        self.logical = logical
        if not self.placed:
            self.presented = (self.target[0] - self.pending[0], self.target[1] - self.pending[1])
            self.placed = True

    def tick(self, dt):
        if self.remaining > 0:
            step = min(self.remaining, dt)
            travel = (
                self.pending[0] * (step / self.remaining),
                self.pending[1] * (step / self.remaining),
            )
            self.remaining -= step
            self.pending = (self.pending[0] - travel[0], self.pending[1] - travel[1])
        self.presented = (self.target[0] - self.pending[0], self.target[1] - self.pending[1])


def camera_step(smooth, body, dt):
    alpha = 1.0 - math.exp(-10.0 * dt)
    smooth = (
        smooth[0] + (body[0] - smooth[0]) * alpha,
        smooth[1] + (body[1] - smooth[1]) * alpha,
    )
    snapped = (
        round(smooth[0] * CAM_SNAP_PPU) / CAM_SNAP_PPU,
        round(smooth[1] * CAM_SNAP_PPU) / CAM_SNAP_PPU,
    )
    return smooth, snapped


def screen_of(body, cam, height):
    # Orthographic: screen center plus world delta * pixels per unit.
    # y grows upward in world and on the probe's screen-from-bottom convention
    # is not needed; acceptance uses screenDy sign changes, so the axis scale is enough.
    ppu = height / 8.4375
    return ((body[0] - cam[0]) * ppu, (body[1] - cam[1]) * ppu)


def arrivals_of(rows):
    found = []
    for row in rows:
        if int(float(row["snapDeltaCount"] or 0)) > 0:
            found.append(row)
    return found


def match_report(rows):
    lines = []
    snaps = arrivals_of(rows)
    logical = unproject(float(rows[0]["targetX"]), float(rows[0]["targetY"]))
    max_target_err = 0.0
    max_interval_err = 0.0
    prev_t = None
    multi = 0
    fixed_50 = []
    disp_over_interval = []
    disp_ms = []
    intervals = []
    for row in snaps:
        ldx = float(row["snapLdx"])
        ldy = float(row["snapLdy"])
        logical = (logical[0] + ldx, logical[1] + ldy)
        projected = project(*logical)
        err = dist(projected, (float(row["targetX"]), float(row["targetY"])))
        max_target_err = max(max_target_err, err)
        interval = float(row["snapIntervalMs"])
        t = float(row["tMs"])
        if prev_t is not None:
            max_interval_err = max(max_interval_err, abs((t - prev_t) - interval))
        prev_t = t
        if int(float(row["snapDeltaCount"])) > 1:
            multi += 1
        disp = math.hypot(ldx, ldy)
        intervals.append(interval)
        disp_ms.append(disp / SPEED)
        fixed_50.append(abs(disp - SPEED * 50.0))
        if interval > 0:
            disp_over_interval.append(disp / (SPEED * interval))
    lines.append(
        f"arrivals={len(snaps)} multi_delta_frames={multi} "
        f"max_projected_target_error={max_target_err:.6f} "
        f"max_interval_vs_tMs_error_ms={max_interval_err:.3f}"
    )
    if intervals:
        lines.append(
            "interval_ms min/p50/max="
            f"{min(intervals):.2f}/{pct(intervals, 50):.2f}/{max(intervals):.2f}"
        )
        lines.append(
            "authoritative_disp_as_ms_of_walk min/p50/max="
            f"{min(disp_ms):.2f}/{pct(disp_ms, 50):.2f}/{max(disp_ms):.2f} "
            f"mean_abs_disp_minus_50ms_walk={sum(fixed_50)/len(fixed_50):.6f}"
        )
        lines.append(
            "disp/(0.004*arrival_interval) min/p50/max="
            f"{min(disp_over_interval):.3f}/{pct(disp_over_interval, 50):.3f}/{max(disp_over_interval):.3f}"
        )
        early = [disp_ms[i] for i, iv in enumerate(intervals) if iv < 45]
        late = [disp_ms[i] for i, iv in enumerate(intervals) if iv > 55]
        mid = [disp_ms[i] for i, iv in enumerate(intervals) if 45 <= iv <= 55]
        def span(vals):
            if not vals:
                return "none"
            return f"n={len(vals)} p50_disp_ms={pct(vals, 50):.2f} min={min(vals):.2f} max={max(vals):.2f}"
        lines.append(f"early_<45ms {span(early)}")
        lines.append(f"mid_45_55ms {span(mid)}")
        lines.append(f"late_>55ms {span(late)}")
    return lines, max_target_err


def clone_travel(state):
    copy = state.__class__.__new__(state.__class__)
    copy.__dict__.update(state.__dict__)
    if hasattr(state, "queue"):
        copy.queue = list(state.queue)
    return copy


def apply_arrival(state, row, use_csv_interval):
    ldx = float(row["snapLdx"])
    ldy = float(row["snapLdy"])
    logical = (state.logical[0] + ldx, state.logical[1] + ldy)
    now = float(row["tMs"]) / 1000.0
    interval = None
    if use_csv_interval and getattr(state, "last_time", None) is not None:
        gap = float(row["snapIntervalMs"]) / 1000.0
        interval = 0.05 if gap < 0.001 else min(gap, 0.25)
    state.snapshot(logical, now, interval_override=interval)


def replay_case(rows, height, model, use_csv_interval: bool, order: str):
    logical = unproject(float(rows[0]["targetX"]), float(rows[0]["targetY"]))
    state = model(logical)
    # Spawn placement is already visible on frame 0. Do not start the snapshot
    # clock here: the client keeps lastSnapshotTime unset until the first packet,
    # and that first packet plays over 50 ms even when snapIntervalMs is longer.
    state.placed = True
    state.presented = project(*logical)
    state.target = state.presented
    smooth = (float(rows[0]["camSmoothX"]), float(rows[0]["camSmoothY"]))
    cam = (float(rows[0]["camX"]), float(rows[0]["camY"]))
    prev_body = state.presented
    prev_screen = screen_of(state.presented, cam, height)
    samples = []
    body_err = []
    cam_err = []
    screen_err = []
    orders = {"snap_then_tick": 0, "tick_then_snap": 0}
    for index, row in enumerate(rows):
        dt = float(row["unscaledDtMs"]) / 1000.0
        arrived = int(float(row["snapDeltaCount"] or 0)) > 0
        chosen = order
        if arrived and order == "fit":
            # Packet time relative to the presentation tick is not a CSV column.
            # Pick the order whose body lands closer to this recorded frame.
            left = clone_travel(state)
            apply_arrival(left, row, use_csv_interval)
            left.tick(dt)
            right = clone_travel(state)
            right.tick(dt)
            apply_arrival(right, row, use_csv_interval)
            recorded = (float(row["bodyX"]), float(row["bodyY"]))
            if dist(left.presented, recorded) <= dist(right.presented, recorded):
                state = left
                chosen = "snap_then_tick"
            else:
                state = right
                chosen = "tick_then_snap"
            orders[chosen] += 1
        else:
            if arrived and order == "tick_then_snap":
                state.tick(dt)
                apply_arrival(state, row, use_csv_interval)
                orders["tick_then_snap"] += 1
            else:
                if arrived:
                    apply_arrival(state, row, use_csv_interval)
                    orders["snap_then_tick"] += 1
                if index > 0 or arrived:
                    state.tick(dt)
        cam_dt = float(row["dtMs"]) / 1000.0
        smooth, cam = camera_step(smooth, state.presented, cam_dt)
        body = state.presented
        screen = screen_of(body, cam, height)
        step = dist(prev_body, body)
        samples.append({
            "body": body,
            "step": step,
            "screen": screen,
            "screen_d": (screen[0] - prev_screen[0], screen[1] - prev_screen[1]),
            "dt": dt,
            "dir": row["dir"],
        })
        body_err.append(dist(body, (float(row["bodyX"]), float(row["bodyY"]))))
        cam_err.append(dist(cam, (float(row["camX"]), float(row["camY"]))))
        recorded_screen = float(row["screenDy"] if row["dir"] in ("W", "S") else row["screenDx"])
        modeled_screen = samples[-1]["screen_d"][1] if row["dir"] in ("W", "S") else samples[-1]["screen_d"][0]
        screen_err.append(abs(modeled_screen - recorded_screen))
        prev_body = body
        prev_screen = screen
    return {
        "samples": samples,
        "body_err_max": max(body_err) if body_err else 0.0,
        "body_err_p50": pct(body_err, 50) if body_err else 0.0,
        "cam_err_max": max(cam_err) if cam_err else 0.0,
        "screen_err_max": max(screen_err) if screen_err else 0.0,
        "reanchors": getattr(state, "reanchors", 0),
        "orders": orders,
        "final": state.presented,
        "logical": state.logical,
    }


def offline_metrics(samples, height, direction):
    ppu = height / 8.4375
    kept = samples[10 : len(samples) - 2]
    if direction in ("W", "S"):
        steps = [abs(s["body"][1] - prev["body"][1]) * ppu for prev, s in zip(samples[9:], samples[10:])]
        # trim tail already applied by kept length; rebuild cleanly
        steps = []
        screens = []
        prev = samples[9]
        for sample in samples[10 : len(samples) - 2]:
            steps.append(abs(sample["body"][1] - prev["body"][1]) * ppu)
            screens.append(sample["screen"][1] - prev["screen"][1])
            prev = sample
    else:
        steps = []
        screens = []
        prev = samples[9]
        for sample in samples[10 : len(samples) - 2]:
            steps.append(abs(sample["body"][0] - prev["body"][0]) * ppu)
            screens.append(sample["screen"][0] - prev["screen"][0])
            prev = sample
    med = pct(steps, 50) or 0.0
    jumps = sum(1 for v in steps if med > 0.05 and v > 1.35 * med)
    stalls = sum(1 for v in steps if v < 0.01)
    rev = 0
    for i in range(1, len(screens)):
        if screens[i] * screens[i - 1] < -0.05:
            rev += 1
    ratios = [v / med for v in steps] if med > 1e-9 else []
    return {
        "median_px": med,
        "max_px": max(steps) if steps else 0.0,
        "stalls": stalls,
        "jumps": jumps,
        "scr_rev": rev,
        "p10": pct(ratios, 10),
        "p90": pct(ratios, 90),
        "max_ratio": max(ratios) if ratios else None,
        "lt_075": sum(1 for r in ratios if r < 0.75),
        "band": sum(1 for r in ratios if 0.75 <= r <= 1.35),
        "gt_135": sum(1 for r in ratios if r > 1.35),
    }


def segment_speed_vs_interval(rows, samples):
    """Presentation speed during each arrival interval, using actual displacement."""
    snap_idx = [i for i, row in enumerate(rows) if int(float(row["snapDeltaCount"] or 0)) > 0]
    out = []
    for n, start in enumerate(snap_idx):
        end = snap_idx[n + 1] if n + 1 < len(snap_idx) else len(rows) - 1
        if end <= start:
            continue
        travel = 0.0
        elapsed = 0.0
        for i in range(start + 1, end + 1):
            travel += samples[i]["step"]
            elapsed += samples[i]["dt"]
        interval = float(rows[start]["snapIntervalMs"])
        disp = math.hypot(float(rows[start]["snapLdx"]), float(rows[start]["snapLdy"]))
        proj = dist(project(0, 0), project(float(rows[start]["snapLdx"]), float(rows[start]["snapLdy"])))
        if elapsed <= 1e-6 or disp <= 1e-9:
            continue
        # Projected presentation speed relative to the stable projected walk speed.
        stable = dist(project(0, 0), project(SPEED, SPEED)) * 1000.0  # projected units per second for W-like (1,1)? 
        # Use logical speed: presentation projected travel / elapsed, compared with this arrival's own disp/interval.
        out.append({
            "interval_ms": interval,
            "disp_ms": disp / SPEED,
            "present_proj_per_s": travel / elapsed,
            "auth_proj": proj,
            "play_ms": elapsed * 1000.0,
        })
    return out


def fmt_metric(m):
    return (
        f"stalls={m['body_stalls']} jumps={m['body_jumps_gt_1_35x']} scr_rev={m['scr_rev']} "
        f"p50={m['body_px_p50']} max={m['body_px_max']} clean={m['clean_frames']}"
    )


def input_rows(rows):
    seen = set()
    vals = []
    for row in rows:
        lat = row.get("inputLatencyMs", "").strip()
        key = row.get("inputDownAtMs", "").strip()
        if not lat:
            continue
        dedup = (row["caseId"], round(float(key), 1) if key else row["frameIndex"])
        if dedup in seen:
            continue
        seen.add(dedup)
        vals.append((row["caseId"], float(lat)))
    return vals


def main() -> int:
    OUT.mkdir(parents=True, exist_ok=True)
    lines = []
    lines.append("V3 E1 offline replay comparison")
    lines.append("This file is an offline model. It is not a Windows, WebGL, or Unity measurement.")
    lines.append("HEAD expected 2099ccec743f52f0de7a0aee71f650d9008b9507 parent 79db0543b26f6273888fcac0513d8e4c84e84828")
    lines.append("")

    files = {
        "E1-720": (DATA / "jitter-v3-79db054-E1-1280x720.csv", 720, DATA / "eval-win64-79db054-E1-720p.json"),
        "E1-1080": (DATA / "jitter-v3-79db054-E1-1920x1080.csv", 1080, DATA / "eval-win64-79db054-E1-1080p.json"),
        "E0-720": (DATA / "jitter-v3-8e95025-E0-1280x720.csv", 720, DATA / "eval-win64-8e95025-E0-720p.json"),
        "E0-1080": (DATA / "jitter-v3-8e95025-E0-1920x1080.csv", 1080, DATA / "eval-win64-8e95025-E0-1080p.json"),
    }
    loaded = {}
    for name, (path, height, eval_path) in files.items():
        columns, rows = load_csv(path)
        loaded[name] = (columns, rows, height, eval_path)
        lines.append(f"{name} columns ({len(columns)}): {', '.join(columns)}")
    lines.append("")
    lines.append("Authoritative columns used: snapDeltaCount, snapIntervalMs, snapLdx, snapLdy, tMs, unscaledDtMs, dtMs.")
    lines.append("Absolute authoritative x/y are absent. Displacement is present and is applied as snapLdx/snapLdy.")
    lines.append("Logical start is the inverse projection of the first targetX/targetY. Each arrival adds that row's snapLdx/snapLdy.")
    lines.append("Arrival interval is the CSV snapIntervalMs of that same row. Travel is the projected snap delta, not interval*speed.")
    lines.append("")

    lines.append("== Device recompute from CSV, checked against eval JSON ==")
    for name, (columns, rows, height, eval_path) in loaded.items():
        eval_doc = json.loads(eval_path.read_text(encoding="utf-8"))
        lines.append(f"-- {name} --")
        for case, case_rows in groups(rows).items():
            if case.startswith("input_latency"):
                vals = [v for _, v in input_rows(case_rows)]
                lines.append(
                    f"{case}: n={len(vals)} p50={pct(vals, 50)} p95={pct(vals, 95)} max={max(vals) if vals else None} values={vals}"
                )
                continue
            metric = device_metrics(case_rows, height)
            key = f"{case_rows[0]['variantId']}|{case}"
            published = eval_doc["groups"].get(key, {})
            match = (
                published.get("body_stalls") == metric.get("body_stalls")
                and published.get("body_jumps_gt_1_35x") == metric.get("body_jumps_gt_1_35x")
                and published.get("scr_rev") == metric.get("scr_rev")
            )
            bins = speed_bins(case_rows, height)
            lines.append(
                f"{case}: recomputed {fmt_metric(metric)} eval_match={match} "
                f"lblDx={metric.get('label_center_dx_max_px')} input_p95={metric.get('input_latency_p95_ms')}"
            )
            lines.append(
                f"  speed_vs_median p10={bins['p10_ratio']} p90={bins['p90_ratio']} max={bins['max_ratio']} bins={bins['bins']}"
            )
            if not match:
                lines.append(
                    f"  eval_json stalls={published.get('body_stalls')} jumps={published.get('body_jumps_gt_1_35x')} scr_rev={published.get('scr_rev')}"
                )
        all_lat = input_rows(rows)
        lat_vals = [v for _, v in all_lat]
        lines.append(
            f"all_cases_input n={len(lat_vals)} p95={pct(lat_vals, 95) if lat_vals else None} max={max(lat_vals) if lat_vals else None}"
        )
        lines.append("  " + "; ".join(f"{case}={val:.2f}" for case, val in all_lat))
    lines.append("")

    lines.append("== Arrival and displacement match ==")
    for name in ("E1-720", "E1-1080", "E0-720", "E0-1080"):
        columns, rows, height, _ = loaded[name]
        lines.append(f"-- {name} --")
        for case in ("open_W_3s", "open_D_3s"):
            lines.append(case)
            matched, err = match_report(groups(rows)[case])
            lines.extend("  " + item for item in matched)
            if err > 0.002:
                lines.append(
                    "  target lags the arrival: 79db054 queues a new segment while the previous "
                    "travel is unfinished, so targetX/targetY can update on the next frame. "
                    "snapLdx/snapLdy on the arrival row are still the authoritative displacement."
                )
    lines.append("")

    lines.append("== Offline replay of E1 arrivals ==")
    lines.append("Frame order: apply that frame's snapshot, then tick unscaledDtMs, then camera lerp and 128 PPU snap.")
    lines.append("First arrival uses the client rule: no previous snapshot, so playback interval stays 50 ms.")
    lines.append("Later arrivals use CSV snapIntervalMs, capped at 250 ms. Sub-1 ms stays 50 ms.")
    models = {
        "8e95025": lambda logical: Fixed50Travel(logical),
        "79db054": lambda logical: IntervalTravel(logical, reanchor=False),
        "2099cce": lambda logical: IntervalTravel(logical, reanchor=True),
    }
    for res_name in ("E1-720", "E1-1080"):
        columns, rows, height, _ = loaded[res_name]
        case_rows = groups(rows)["open_W_3s"]
        device = device_metrics(case_rows, height)
        lines.append(f"-- {res_name} open_W_3s device {fmt_metric(device)} --")
        for model_name, factory in models.items():
            result = replay_case(case_rows, height, factory, use_csv_interval=True, order="fit")
            metric = offline_metrics(result["samples"], height, "W")
            lines.append(
                f"{model_name}: stalls={metric['stalls']} jumps={metric['jumps']} scr_rev={metric['scr_rev']} "
                f"p50={metric['median_px']:.3f} max={metric['max_px']:.3f} "
                f"ratio p10={metric['p10']} p90={metric['p90']} max={metric['max_ratio']} "
                f"lt075={metric['lt_075']} band={metric['band']} gt135={metric['gt_135']} "
                f"body_err_p50={result['body_err_p50']:.5f} body_err_max={result['body_err_max']:.5f} "
                f"cam_err_max={result['cam_err_max']:.5f} screen_dy_err_max={result['screen_err_max']:.3f} "
                f"orders={result['orders']} reanchors={result['reanchors']}"
            )
            segs = segment_speed_vs_interval(case_rows, result["samples"])
            early = [s for s in segs if s["interval_ms"] < 45]
            late = [s for s in segs if s["interval_ms"] > 55]
            mid = [s for s in segs if 45 <= s["interval_ms"] <= 55]
            def speed_note(label, items):
                if not items:
                    return f"  {label}: none"
                # speed ratio vs this segment's own authoritative projected distance / 50 ms
                ratios = []
                for item in items:
                    expected = item["auth_proj"] / 0.050
                    if expected > 1e-9:
                        ratios.append(item["present_proj_per_s"] / expected)
                disp = [item["disp_ms"] for item in items]
                return (
                    f"  {label}: n={len(items)} interval_p50={pct([i['interval_ms'] for i in items], 50):.2f} "
                    f"disp_ms_p50={pct(disp, 50):.2f} present_vs_50ms_disp p50={pct(ratios, 50) if ratios else None}"
                )
            lines.append(speed_note("early", early))
            lines.append(speed_note("mid", mid))
            lines.append(speed_note("late", late))
        # Also replay E0 CSV through the fixed 50 ms rule, to see whether 13 and 38 are the baseline rule.
    lines.append("")
    lines.append("== E0 CSV replayed with 8e95025 fixed 50 ms rule, for the 13 and 38 baseline ==")
    for res_name in ("E0-720", "E0-1080"):
        columns, rows, height, _ = loaded[res_name]
        case_rows = groups(rows)["open_W_3s"]
        device = device_metrics(case_rows, height)
        result = replay_case(case_rows, height, lambda logical: Fixed50Travel(logical), use_csv_interval=False, order="fit")
        metric = offline_metrics(result["samples"], height, "W")
        lines.append(
            f"{res_name} device {fmt_metric(device)} | offline stalls={metric['stalls']} jumps={metric['jumps']} "
            f"scr_rev={metric['scr_rev']} body_err_max={result['body_err_max']:.5f} "
            f"cam_err_max={result['cam_err_max']:.5f} orders={result['orders']}"
        )
    lines.append("")
    lines.append("== Correlation: arrival interval versus next-interval presentation speed on the device CSV ==")
    for res_name in ("E1-720", "E1-1080", "E0-720", "E0-1080"):
        columns, rows, height, _ = loaded[res_name]
        case_rows = groups(rows)["open_W_3s"]
        snaps = arrivals_of(case_rows)
        lines.append(f"-- {res_name} open_W_3s --")
        # For each arrival, mean body speed until the next arrival, divided by median frame speed.
        index = {id(row): i for i, row in enumerate(case_rows)}
        # use positions
        pairs = []
        for n, snap in enumerate(snaps):
            start = case_rows.index(snap)
            end = case_rows.index(snaps[n + 1]) if n + 1 < len(snaps) else len(case_rows) - 1
            if end <= start + 0:
                continue
            dist_px = 0.0
            elapsed = 0.0
            ppu = height / 8.4375
            for i in range(start + 1, end + 1):
                dist_px += abs(float(case_rows[i]["bodyDy"])) * ppu
                elapsed += float(case_rows[i]["unscaledDtMs"])
            if elapsed <= 0:
                continue
            pairs.append((float(snap["snapIntervalMs"]), math.hypot(float(snap["snapLdx"]), float(snap["snapLdy"])) / SPEED, dist_px / elapsed))
        if pairs:
            # Compare early/late mean speed
            def mean_speed(pred):
                vals = [p[2] for p in pairs if pred(p[0])]
                return None if not vals else sum(vals) / len(vals)
            early_s = mean_speed(lambda iv: iv < 45)
            late_s = mean_speed(lambda iv: iv > 55)
            mid_s = mean_speed(lambda iv: 45 <= iv <= 55)
            # displacement vs interval correlation
            lines.append(
                f"device present px/ms early={early_s} mid={mid_s} late={late_s} "
                f"disp_ms p50={pct([p[1] for p in pairs], 50):.2f}"
            )
            # Pearson interval vs disp_ms and interval vs speed
            def pearson(xs, ys):
                n = len(xs)
                mx = sum(xs) / n
                my = sum(ys) / n
                num = sum((x - mx) * (y - my) for x, y in zip(xs, ys))
                dx = math.sqrt(sum((x - mx) ** 2 for x in xs))
                dy = math.sqrt(sum((y - my) ** 2 for y in ys))
                if dx < 1e-12 or dy < 1e-12:
                    return None
                return num / (dx * dy)
            lines.append(
                f"corr interval_vs_disp_ms={pearson([p[0] for p in pairs], [p[1] for p in pairs])} "
                f"corr interval_vs_present_speed={pearson([p[0] for p in pairs], [p[2] for p in pairs])}"
            )

    text = "\n".join(lines) + "\n"
    path = OUT / "v3-e1-replay-compare.txt"
    path.write_text(text, encoding="utf-8")
    print(text)
    print(f"wrote {path}")
    return 0


def held_drive(rows):
    for row in rows:
        ldx = float(row["snapLdx"])
        ldy = float(row["snapLdy"])
        if abs(ldx) + abs(ldy) > 0.0001:
            length = math.hypot(ldx, ldy)
            return (ldx / length, ldy / length)
    return (1.0, 1.0)


def replay_predicted(rows, height, order):
    logical = unproject(float(rows[0]["targetX"]), float(rows[0]["targetY"]))
    state = PredictTravel(logical, held_drive(rows))
    smooth = (float(rows[0]["camSmoothX"]), float(rows[0]["camSmoothY"]))
    cam = (float(rows[0]["camX"]), float(rows[0]["camY"]))
    prev_body = state.presented
    prev_screen = screen_of(state.presented, cam, height)
    samples = []
    first_move = None
    for index, row in enumerate(rows):
        dt = float(row["unscaledDtMs"]) / 1000.0
        arrived = int(float(row["snapDeltaCount"] or 0)) > 0
        if arrived and order == "tick_then_snap":
            state.tick(dt)
            apply_arrival(state, row, use_csv_interval=False)
        else:
            if arrived:
                apply_arrival(state, row, use_csv_interval=False)
            state.tick(dt)
        cam_dt = float(row["dtMs"]) / 1000.0
        smooth, cam = camera_step(smooth, state.presented, cam_dt)
        body = state.presented
        screen = screen_of(body, cam, height)
        step = dist(prev_body, body)
        if first_move is None and step > 1e-6:
            first_move = {
                "frame": index,
                "tMs": float(row["tMs"]),
                "step": step,
            }
        samples.append({
            "body": body,
            "step": step,
            "screen": screen,
            "screen_d": (screen[0] - prev_screen[0], screen[1] - prev_screen[1]),
            "dt": dt,
            "dir": row["dir"],
        })
        prev_body = body
        prev_screen = screen
    return {
        "samples": samples,
        "reanchors": state.reanchors,
        "lead_stops": state.lead_stops,
        "max_lead": state.max_lead,
        "first_move": first_move,
        "final": state.presented,
        "logical": state.logical,
    }


def after_main() -> int:
    lines = []
    lines.append("")
    lines.append("十一、修改后的离线回放")
    lines.append("这一段仍是离线模型，不是 Windows、WebGL 或 Unity 实测。")
    lines.append("按键方向取该段第一次非零权威位移的方向。按键从本段第 0 帧起保持。")
    lines.append("表现按 0.004 逻辑单位每毫秒步行。快照只更新权威目标和逻辑坐标，播放速度不使用到达间隔，也不使用位移除以间隔。")
    lines.append("纠偏死区 0.34 逻辑单位，超出后每帧最多改变步长的 10%。超前超过 0.36 逻辑单位时停止前进，按键保持期间不反向。")
    lines.append("CSV 没有包相对本帧 Tick 的先后。下面分别列出先快照后 Tick，以及先 Tick 后快照。")
    files = {
        "E1-720": (DATA / "jitter-v3-79db054-E1-1280x720.csv", 720),
        "E1-1080": (DATA / "jitter-v3-79db054-E1-1920x1080.csv", 1080),
    }
    for res_name, (path, height) in files.items():
        _columns, rows, = load_csv(path)
        for case in ("open_W_3s", "open_D_3s"):
            case_rows = groups(rows)[case]
            device = device_metrics(case_rows, height)
            lines.append(f"-- {res_name} {case} device {fmt_metric(device)} --")
            for order in ("snap_then_tick", "tick_then_snap"):
                result = replay_predicted(case_rows, height, order)
                metric = offline_metrics(result["samples"], height, case_rows[0]["dir"])
                lines.append(
                    f"predict {order}: stalls={metric['stalls']} jumps={metric['jumps']} scr_rev={metric['scr_rev']} "
                    f"p50={metric['median_px']:.3f} max={metric['max_px']:.3f} "
                    f"ratio p10={metric['p10']} p90={metric['p90']} max={metric['max_ratio']} "
                    f"lt075={metric['lt_075']} band={metric['band']} gt135={metric['gt_135']} "
                    f"reanchors={result['reanchors']} lead_stops={result['lead_stops']} "
                    f"max_lead_proj={result['max_lead']:.5f}"
                )
                segs = segment_speed_vs_interval(case_rows, result["samples"])
                early = [s for s in segs if s["interval_ms"] < 45]
                late = [s for s in segs if s["interval_ms"] > 55]
                mid = [s for s in segs if 45 <= s["interval_ms"] <= 55]

                def speed_note(label, items):
                    if not items:
                        return f"  {label}: none"
                    ratios = []
                    speeds = []
                    for item in items:
                        expected = item["auth_proj"] / 0.050
                        if expected > 1e-9:
                            ratios.append(item["present_proj_per_s"] / expected)
                        speeds.append(item["present_proj_per_s"])
                    return (
                        f"  {label}: n={len(items)} interval_p50={pct([i['interval_ms'] for i in items], 50):.2f} "
                        f"disp_ms_p50={pct([i['disp_ms'] for i in items], 50):.2f} "
                        f"present_proj_per_s p50={pct(speeds, 50):.5f} "
                        f"present_vs_50ms_disp p50={pct(ratios, 50) if ratios else None}"
                    )

                lines.append(speed_note("early", early))
                lines.append(speed_note("mid", mid))
                lines.append(speed_note("late", late))
                first = result["first_move"]
                lines.append(
                    f"  model_first_move frame={None if first is None else first['frame']} "
                    f"tMs={None if first is None else first['tMs']} "
                    f"device_input_latency_ms={device.get('input_latency_p95_ms')}"
                )
    lines.append("model_first_move 是按键已保持、身体已放置时，离线表现第一次移动的时刻。")
    lines.append("它不是实机按键 P95。79db054 的实机 P95 仍是约 83.4 到 83.6 毫秒，本任务没有重测，也不能写成已经达到 50 毫秒。")
    lines.append("Windows 未测；WebGL 未测；Unity 未启动；实机复测未做。")
    text = "\n".join(lines) + "\n"
    path = OUT / "v3-e1-replay-compare.txt"
    with path.open("a", encoding="utf-8") as handle:
        handle.write(text)
    print(text)
    print(f"appended {path}")
    return 0


if __name__ == "__main__":
    if len(sys.argv) > 1 and sys.argv[1] == "--after":
        sys.exit(after_main())
    sys.exit(main())
