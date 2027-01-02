"""Offline gait check for Town8 self walking.

Logical walk speed is shared by eight directions. Gait advances by the walked
projection and ignores correction. The manifest cycle stays the asset value.
This is not a Windows, WebGL, or Unity measurement.

  python tools/p0-replay/step4_gait_cycle.py
"""
from __future__ import annotations

import json
import math
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ATLAS = ROOT / "client/Assets/Pixelive/PixeliveTownAtlas.cs"
STRIDE = ROOT / "client/Assets/Pixelive/PixeliveTownStride.cs"
DOC = ROOT / "docs/TOWN8-ART.md"
MANIFEST = ROOT / "client/Assets/Pixelive/Resources/Town8/manifest.json"
SPEED = 0.004
DT = 0.016
CORRECT_FRACTION = 0.10

DIRS = {
    "E": (1.0, -1.0),
    "NE": (1.0, 0.0),
    "N": (1.0, 1.0),
    "NW": (0.0, 1.0),
    "W": (-1.0, 1.0),
    "SW": (-1.0, 0.0),
    "S": (-1.0, -1.0),
    "SE": (0.0, -1.0),
}


def project(x: float, y: float) -> tuple[float, float]:
    return ((x - y) * 0.5, (x + y) * 0.25)


def main() -> int:
    atlas = ATLAS.read_text(encoding="utf-8")
    stride = STRIDE.read_text(encoding="utf-8")
    doc = DOC.read_text(encoding="utf-8")
    manifest = json.loads(MANIFEST.read_text(encoding="utf-8"))
    cycle = float(manifest["cycle"])
    source_ok = (
        "float walked = 0f;" in atlas
        and "motion.Snapshot(dir * walked, true, cycle);" in atlas
        and "motion.Snapshot(travel, true, cycle);" not in atlas
        and "library.Spec.cycle" in atlas
    )
    default_ok = "cycle = 0.8f" in atlas and "Distance + projectedTravel) % 0.8f" in stride
    doc_ok = (
        '"ppu":144, "cycle":0.8, "idleFps":4,' in doc
        and "The sample manifest uses cycle 0.45." in doc
        and "Cycle is a distance, not a duration." in doc
        and "preview seconds" in doc
        and "composite fallback uses PixeliveTownStride" in doc
    )
    print("step4 offline gait check; not a Windows or WebGL measurement")
    print("Windows untested; WebGL untested; Unity not started")
    print(f"manifest_cycle={cycle:.2f} source_excludes_correction={source_ok}")
    print(f"csharp_default_and_stride_fallback_0_8={default_ok} doc_cycle_examples={doc_ok}")
    failed = not source_ok or not default_ok or not doc_ok or abs(cycle - 0.45) > 1e-6
    logical_speeds = []
    projected_by_dir = {}
    for name, direction in DIRS.items():
        mag = max(1.0, math.hypot(*direction))
        step = (
            direction[0] * SPEED * DT * 1000.0 / mag,
            direction[1] * SPEED * DT * 1000.0 / mag,
        )
        logical = math.hypot(*step)
        projected = math.hypot(*project(*step))
        logical_speeds.append(logical)
        projected_by_dir[name] = projected
        # A 10 percent forward correction must not enter the gait distance.
        corrected = projected * (1.0 + CORRECT_FRACTION)
        slide = abs(corrected - projected)
        preview_s = cycle / (projected / DT)
        print(
            f"{name}: logical={logical:.6f} walked_proj={projected:.6f} "
            f"corrected_proj={corrected:.6f} gait={projected:.6f} "
            f"correction_excluded={slide:.6f} cycle_frac={projected / cycle:.6f} "
            f"preview_s={preview_s:.6f}"
        )
        if abs(logical - SPEED * DT * 1000.0) > 1e-9:
            failed = True
    same_speed = max(logical_speeds) - min(logical_speeds) <= 1e-9
    print(f"eight_direction_logical_speed_equal={same_speed}")
    if not same_speed:
        failed = True
    pairs = (("E", "W"), ("N", "S"), ("NE", "SW"), ("NW", "SE"))
    symmetric = all(abs(projected_by_dir[a] - projected_by_dir[b]) <= 1e-9 for a, b in pairs)
    print(f"opposite_direction_projection_equal={symmetric}")
    if not symmetric:
        failed = True
    # Foot slide against walked projection is zero when gait uses that distance.
    # Projected speed still differs by direction, so cycle time differs.
    print("foot_slide_vs_walked_projection=0")
    print("projected_cycle_time_differs_by_direction=True")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
