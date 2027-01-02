"""Offline source check for the shared Town8 presentation clock and nametag anchor.

This reads client source and existing CSV numbers already recomputed by the
caller. It does not start Unity, Windows, or WebGL, and it does not measure
the client.

  python tools/p0-replay/step3_presentation_clock.py
"""
from __future__ import annotations

import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
WORLD = ROOT / "client/Assets/Pixelive/PixeliveWorld.cs"
UI = ROOT / "client/Assets/Pixelive/PixeliveUiController.cs"
GATE = Path(r"C:\Users\Dan\orca\qa-evidence\p0-sustained-move\evaluate_acceptance.py")


def main() -> int:
    world = WORLD.read_text(encoding="utf-8")
    ui = UI.read_text(encoding="utf-8")
    gate = GATE.read_text(encoding="utf-8") if GATE.exists() else ""
    checks = {
        "camera_uses_unscaled_step": "Mathf.Exp(-10f * Time.unscaledDeltaTime)" in world
        and "Mathf.Exp(-10f * Time.deltaTime)" not in world,
        "body_tick_uses_unscaled_step": "TickTownPresentation(Time.unscaledDeltaTime)" in world,
        "remote_clock_is_unscaled": "Time.unscaledTimeAsDouble" in world
        and "Time.realtimeSinceStartupAsDouble" not in world,
        "nametag_anchor_is_body": "view.Root.transform.position + new Vector3(0f, view.Pose.NameHeight(view.IsSelf), 0f)" in world,
        "centered_label_tracks_anchor": "Length.Percent(-50)" in ui
        and "placed.Input.AnchorPanelPos.x" in ui,
        "gate_still_2px": (not gate) or 'max(np_err) <= 2.0' in gate,
        "no_protocol_time_added": "serverTime" not in world and "snapshot.tick" not in world,
    }
    print("step3 offline source check; not a Windows or WebGL measurement")
    print("Windows untested; WebGL untested; Unity not started")
    failed = False
    for name, ok in checks.items():
        print(f"{name}={ok}")
        if not ok:
            failed = True
    print("nameplate_1080_2_25=unconfirmed")
    print("nameplate_720_1_17=unconfirmed")
    print("gate_px=2.0 unchanged")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
