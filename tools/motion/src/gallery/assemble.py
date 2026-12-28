"""Assemble the local catalogue from mesh data and captions."""

from __future__ import annotations

import base64
import hashlib
import json
import sys
from pathlib import Path

import numpy as np

from src.config.runtime import settings
from src.gallery.rules import load_labels
from src.utils import animation as motion

PAN_THRESHOLD_M: float = 0.18
QUATERNION_EPSILON: float = 0.0001

params = settings()["direction"]

CACHE, DIRECTED, CAPTIONS, TEMPLATE, BUNDLE, LICENCE = map(Path, sys.argv[1:])
LABELS = load_labels(CAPTIONS, params)
TEXTURE = Path("Assets/_Game/Art/Textures/Monster/Monster_BaseColor.png")


def read(path: Path) -> dict:
    """Read a JSON input from the current build."""
    return json.loads(path.read_text(encoding="utf-8"))


def encoded(path: Path) -> str:
    """Encode a local file for the self-contained HTML player."""
    return base64.b64encode(path.read_bytes()).decode("ascii")


def write(path: Path, text: str) -> None:
    """Write a UTF-8 viewer asset."""
    path.write_text(text, encoding="utf-8")


def details(clip: dict) -> dict:
    """Compute the camera bounds and add the gesture instructions."""
    name, group = clip["name"], clip["set"]
    key = name
    family = "walk" if key == motion.LIMP_WALK else key
    label = LABELS[family]
    title, target = label["title"], label["target"]
    feet, hands, move = label["feet"], label["hands"], label["movement"]
    hint = hands.rstrip(".") + ". " + move
    if group in ("ouvertures", "attaques"):
        hint = "Prise exportée depuis " + mapping[name]["source"] + ". " + hint
    keyid = group + "-" + name
    data = np.fromfile(CACHE / clip["file"], dtype="<f4").reshape(-1, 52, 7)
    assert len(data) == clip["frames"] and np.isfinite(data).all()
    assert (
        abs(np.linalg.norm(data[:, :, 3:], axis=-1) - 1).max()
        < QUATERNION_EPSILON
    )
    # Pan with locomotion, leaving the feet visible against a fixed world grid.
    hips = data[:, 0, :2].astype(float)
    smooth = np.vstack(
        [hips[max(i - 15, 0) : i + 16].mean(axis=0) for i in range(len(hips))]
    )
    if np.ptp(smooth, axis=0).max() < PAN_THRESHOLD_M:
        smooth[:] = smooth.mean(axis=0)
    radial = np.sqrt(
        ((data[:, :, :2] - smooth[:, None, :]) ** 2).sum(axis=2)
    ).max()
    top = float(data[:, :, 2].max()) + 0.089
    return dict(
        **clip,
        id=keyid,
        family=family,
        title=title,
        feet=feet,
        hands=hands,
        target=target,
        hint=hint,
        series=group,
        span=round(float(radial) * 2 + 0.18, 3),
        height=round(max(1.02, top), 3),
        track=smooth.round(6).tolist(),
        sha256=hashlib.sha256((CACHE / clip["file"]).read_bytes()).hexdigest(),
    )


layout = read(CACHE / "layout.json")
mapping = read(DIRECTED / "openings.json")["actions"]
mapping.update(read(DIRECTED / "attacks.json")["actions"])
order = list(LABELS)
assert len(order) == motion.ACTION_COUNT
clips = sorted(
    [details(c) for c in layout["clips"]],
    key=lambda c: order.index(c["family"]),
)
layout["clips"] = clips
assert len({c["id"] for c in clips}) == motion.ACTION_COUNT
write(
    CACHE / "view.json",
    json.dumps(layout, ensure_ascii=False, separators=(",", ":")),
)
data = (
    "window.CATALOG="
    + (CACHE / "view.json").read_text(encoding="utf-8")
    + ";\n"
)
data += 'window.SKIN="' + encoded(CACHE / "skin.bin") + '";\n'
data += 'window.MAP="data:image/png;base64,' + encoded(TEXTURE) + '";\n'
data += (
    "window.FRAMES=["
    + ",".join('"' + encoded(CACHE / c["file"]) + '"' for c in clips)
    + "];\n"
)
write(CACHE / "data.js", data)
html = TEMPLATE.read_text(encoding="utf-8")
bundle = BUNDLE.read_text(encoding="utf-8")
content = html.replace("/*VIEWER*/", bundle).replace(
    "/*PAYLOAD*/", (CACHE / "data.js").read_text(encoding="utf-8")
)
licence = LICENCE.read_text(encoding="utf-8")
write(
    CACHE / "Animations-Monstre.html",
    content + "\n<!--\n" + licence + "\n-->",
)
print(len(clips), "clips", sum(c["frames"] for c in clips), "frames")
