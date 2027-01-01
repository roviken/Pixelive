"""Validate supplied Town8 PNGs offline. Example: python tools/town-check/art.py <Town8>."""
import json
import sys
from pathlib import Path
from PIL import Image

DEFAULTS = {
    "boy": "m_body_0 m_face_0 m_hair_0 m_coat_0 m_shoe_0 u_scarf_0",
    "girl": "f_body_0 f_face_0 f_hair_3 f_hat_0 f_coat_0 f_shoe_0",
}


def check(root):
    config = json.loads((root / "manifest.json").read_text(encoding="utf-8-sig"))
    w, h = config["cellWidth"], config["cellHeight"]
    px, py = config["footX"], config["footY"]
    if not (0 < px < w and 0 < py <= h and w * 12 <= 4096 and h * 8 <= 4096):
        raise ValueError("invalid pivot or importer limit")
    entries = config["layers"]
    paths = set()
    for entry in entries:
        path = entry["path"]
        if not path.startswith("Town8/") or ".." in path or path.lower() in paths:
            raise ValueError(path)
        paths.add(path.lower())
        with Image.open(root / (path[6:] + ".png")) as image:
            if image.size != (12 * w, 8 * h) or "A" not in image.getbands():
                raise ValueError(f"{path} requires RGBA grid 12 x 8")
            if len(entries) == 82:
                for east in (1, 2, 3):
                    for col in range(12):
                        def cell(row):
                            return image.crop((col*w, row*h, (col+1)*w, (row+1)*h))
                        a, b = cell(east), cell(8-east)
                        if a.getbbox() and a.transpose(Image.Transpose.FLIP_LEFT_RIGHT).tobytes() == b.tobytes():
                            raise ValueError(f"reflected pose {path} row {east} column {col}")
            if not image.getchannel("A").getbbox():
                raise ValueError(f"{path} is fully transparent")
    # IDs and per-row Z order must allow any V3 combination, not only default cards.
    from collections import Counter
    counts = Counter(e["item"][0] for e in entries)
    if len(entries) == 82:
        if counts != {"m": 32, "f": 32, "u": 18}:
            raise ValueError(counts)
        for sex in ("m", "f"):
            for row in range(8):
                orders = {}
                for e in entries:
                    if e["item"][0] not in (sex, "u"):
                        continue
                    slot = e["item"].split("_")[1]
                    order = (e.get("orderByDirection") or [e["order"]] * 8)[row]
                    if orders.setdefault(order, slot) != slot:
                        raise ValueError(f"Conflicting mixed layers {sex}/{row}/{slot}")
        print("All mixed slot orders unique by direction", counts)
    complete = 0
    for role, default in DEFAULTS.items():
        need = set(default.split())
        layers = [e for e in entries if e["item"] in need]
        missing = need - {e["item"] for e in layers}
        if missing:
            print(role, "missing", sorted(missing))
            continue
        complete += 1
        images = {}
        for entry in layers:
            with Image.open(root / (entry["path"][6:] + ".png")) as image:
                images[entry["path"]] = image.convert("RGBA")
        heights = []
        for row in range(8):
            def order(layer):
                return (layer.get("orderByDirection") or [layer["order"]] * 8)[row]
            if len(set(map(order, layers))) != len(layers):
                raise ValueError(f"{role} row {row} duplicate orders")
            walk = set()
            for col in range(12):
                frame = Image.new("RGBA", (w, h))
                rect = (col * w, row * h, (col + 1) * w, (row + 1) * h)
                for layer in sorted(layers, key=order):
                    frame.alpha_composite(images[layer["path"]].crop(rect))
                bounds = frame.getchannel("A").point(lambda a: 255 if a > 64 else 0).getbbox()
                # Contact depth is authored around the pivot. Idle must meet it exactly.
                if not bounds or abs(bounds[3] - py) > (6 if col < 8 else 0):
                    raise ValueError(f"{role} row {row} column {col} invalid sole {bounds}")
                if bounds[1] < min(layer["top"] for layer in layers):
                    raise ValueError(f"{role} top violates nameplate clearance")
                heights.append((py - bounds[1]) / config["ppu"])
                if col < 8:
                    walk.add(frame.tobytes())
            if len(walk) < 2:
                raise ValueError(f"{role} row {row} has static walk")
        print(role, "96 cells, visible height", min(heights), max(heights))
    if not complete:
        raise ValueError("no complete default outfit")


if __name__ == "__main__":
    check(Path(sys.argv[1]))
