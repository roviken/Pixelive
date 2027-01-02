"""Offline regression checks for Sprint items #62, #58, #59, #60.

This is a static/simulation check, not a Windows, WebGL, or Unity measurement.

  python tools/p0-replay/step5_sprint_checks.py
"""
from __future__ import annotations

import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
WORLD = ROOT / "client/Assets/Pixelive/PixeliveWorld.cs"
ATLAS = ROOT / "client/Assets/Pixelive/PixeliveTownAtlas.cs"
UI = ROOT / "client/Assets/Pixelive/PixeliveUiController.cs"


def main() -> int:
    world = WORLD.read_text(encoding="utf-8")
    atlas = ATLAS.read_text(encoding="utf-8")
    ui = UI.read_text(encoding="utf-8")

    # #62: Click-to-move merged move vector passed to SetSelfDrive before TickTownPresentation
    idx_route = world.find("move = FollowRoute(routeSelf.LastLogicalPos);")
    idx_drive = world.find("predictSelf.Atlas.SetSelfDrive(new Vector2(move.x, move.y), move != Vector2Int.zero);")
    idx_tick = world.find("TickTownPresentation(Time.unscaledDeltaTime);")
    idx_esc = world.find("kb.escapeKey.wasPressedThisFrame")
    click_to_move_ok = (
        0 <= idx_esc < idx_drive
        and 0 <= idx_route < idx_drive < idx_tick
        and "bool battleActive = PixeliveBattleClient.IsBattleActive;" in world
    )

    # #58: Direction switch resets authorityHeldStop and authorityMovedWhileHeld
    dir_switch_ok = (
        "(logical - driveLogical).sqrMagnitude > 0.0001f" in atlas
        and "authorityHeldStop = false;" in atlas
        and "authorityMovedWhileHeld = false;" in atlas
    )

    # #59: Same-time burst drops earlier index, keeping latest authority
    burst_ok = "bool sameTimeEarlier = tied" in world and "&& i < drop;" in world

    # #60: Overlay layers keep PickingMode.Ignore so #62 ground clicks are never blocked
    ignore_ok = (
        "worldLeaderLayer = CreateFullLayer(PickingMode.Ignore);" in ui
        and "worldLabelLayer = CreateFullLayer(PickingMode.Ignore);" in ui
        and "worldBadgeLayer = CreateFullLayer(PickingMode.Ignore);" in ui
        and "worldPopoverLayer = CreateFullLayer(PickingMode.Ignore);" in ui
        and "safeFrame.pickingMode = PickingMode.Ignore;" in ui
    )

    print("step5 offline sprint check; not a Windows or WebGL measurement")
    print("Windows untested; WebGL untested; Unity not started")
    print(f"click_to_move_merged_drive_62={click_to_move_ok}")
    print(f"direction_switch_clears_stop_58={dir_switch_ok}")
    print(f"burst_keeps_latest_59={burst_ok}")
    print(f"overlay_layers_ignore_picking_60={ignore_ok}")

    ok = click_to_move_ok and dir_switch_ok and burst_ok and ignore_ok
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
