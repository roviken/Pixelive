"""Offline behavioral regression checks for Sprint items #62, #58, #59, #60.

Uses the offline replay models in step1_town8_interval.py and
step2_remote_buffer.py to assert behavior, not just source substrings.
This is not a Windows, WebGL, or Unity measurement.

  python tools/p0-replay/step5_sprint_checks.py
"""
from __future__ import annotations

import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
if str(HERE) not in sys.path:
    sys.path.insert(0, str(HERE))

import step1_town8_interval as s1
import step2_remote_buffer as s2

ROOT = HERE.parents[1]
WORLD = ROOT / "client/Assets/Pixelive/PixeliveWorld.cs"
UI = ROOT / "client/Assets/Pixelive/PixeliveUiController.cs"


def check_direction_switch_clears_stop_58() -> bool:
    actor = s1.Town8Travel((0.0, 0.0))
    actor.placed = True
    actor.presented = s1.project(0.0, 0.0)
    actor.set_drive((1.0, 0.0))
    # Authority moves once east, then stops (simulating hitting an obstacle).
    actor.snapshot((0.2, 0.0), 0.05)
    assert actor.authority_moved is True
    assert actor.authority_held_stop is False
    actor.snapshot((0.2, 0.0), 0.10)
    assert actor.authority_held_stop is True
    # Switch direction north while held: must clear stop flags immediately.
    actor.set_drive((0.0, 1.0))
    if actor.authority_held_stop or actor.authority_moved:
        return False
    before = actor.presented
    actor.tick(0.016)
    after = actor.presented
    return after != before and actor.gait > 0.0


def check_click_to_move_drive_62() -> bool:
    # Simulate PixeliveWorld.Update() passing FollowRoute direction to SetSelfDrive.
    actor = s1.Town8Travel((0.0, 0.0))
    actor.placed = True
    actor.presented = s1.project(0.0, 0.0)
    actor.set_drive((1.0, 1.0))
    for _ in range(5):
        actor.tick(0.016)
    gait_ok = actor.gait > 0.0 and actor.presented != s1.project(0.0, 0.0)

    world = WORLD.read_text(encoding="utf-8")
    idx_esc = world.find("kb.escapeKey.wasPressedThisFrame")
    idx_route = world.find("move = FollowRoute(routeSelf.LastLogicalPos);")
    idx_drive = world.find("predictSelf.Atlas.SetSelfDrive(new Vector2(move.x, move.y), move != Vector2Int.zero);")
    idx_tick = world.find("TickTownPresentation(Time.unscaledDeltaTime);")
    wiring_ok = 0 <= idx_esc < idx_drive and 0 <= idx_route < idx_drive < idx_tick

    ui = UI.read_text(encoding="utf-8")
    self_ignore_ok = (
        "lbl.pickingMode = placed.Input.IsSelf ? PickingMode.Ignore : PickingMode.Position;" in ui
        and "bool interactiveExpand = !placed.Input.IsSelf &&" in ui
        and "worldLeaderLayer = CreateFullLayer(PickingMode.Ignore);" in ui
        and "worldLabelLayer = CreateFullLayer(PickingMode.Ignore);" in ui
        and "worldBadgeLayer = CreateFullLayer(PickingMode.Ignore);" in ui
        and "worldPopoverLayer = CreateFullLayer(PickingMode.Ignore);" in ui
        and "safeFrame.pickingMode = PickingMode.Ignore;" in ui
    )
    return gait_ok and wiring_ok and self_ignore_ok


def check_same_time_burst_59() -> bool:
    buf = s2.RemoteSnapshotBuffer()
    for i in range(1, 501):
        buf.push((i * 0.2, 0.0), 1.0)
    if len(buf.samples) > s2.CAP:
        return False
    if len(buf.dropped_at) > buf.MAX_DROPPED_AT:
        return False
    pos = buf.try_present(1.101)
    if pos is None:
        return False
    return abs(pos[0] - 100.0) <= 0.005 and abs(pos[1]) <= 0.005


def check_rtt98_continuous_start() -> bool:
    actor = s1.Town8Travel((4.0, 4.0))
    actor.placed = True
    actor.presented = s1.project(4.0, 4.0)
    actor.set_drive((1.0, 0.0))
    dt = 1.0 / 60.0
    wait_frames = 0
    pullbacks = 0
    # Simulate 60Hz continuous hold with RTT=98ms: first moving snapshot arrives at f=10 (~167ms).
    for f in range(1, 15):
        if f >= 10:
            actor.snapshot((4.0 + 0.004 * (f - 9) * dt * 1000.0, 4.0), f * dt)
        before = actor.presented
        actor.tick(dt)
        after = actor.presented
        dx = after[0] - before[0]
        if dx < -1e-6:
            pullbacks += 1
        elif dx <= 1e-6:
            wait_frames += 1
    return pullbacks == 0 and wait_frames == 0 and actor.gait > 0.0


def main() -> int:
    c58 = check_direction_switch_clears_stop_58()
    c62 = check_click_to_move_drive_62()
    c59 = check_same_time_burst_59()
    crtt = check_rtt98_continuous_start()

    print("step5 offline behavioral sprint check; not a Windows or WebGL measurement")
    print("Windows untested; WebGL untested; Unity not started")
    print(f"direction_switch_clears_stop_58={c58}")
    print(f"click_to_move_drive_and_self_ignore_62={c62}")
    print(f"same_time_500pkt_burst_capped_and_converges_59={c59}")
    print(f"rtt98_continuous_start_no_freeze={crtt}")
    return 0 if (c58 and c62 and c59 and crtt) else 1


if __name__ == "__main__":
    sys.exit(main())
