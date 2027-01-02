"""Run both P0 offline replay checks.

  python tools/p0-replay/run.py
"""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent


def main() -> int:
    codes = []
    for name in (
        "step1_town8_interval.py",
        "step1_60hz.py",
        "step2_remote_buffer.py",
        "step3_presentation_clock.py",
        "step4_gait_cycle.py",
        "step5_sprint_checks.py",
    ):
        print(f"== {name} ==")
        codes.append(subprocess.call([sys.executable, str(HERE / name)]))
    return 1 if any(codes) else 0


if __name__ == "__main__":
    sys.exit(main())
