"""Prepare a synchronized before/after screening reel, one take per family."""

from __future__ import annotations

import base64
import json
import sys
import tomllib
from pathlib import Path

from src.utils import animation as motion

review = Path(sys.argv[1]).resolve()
params = tomllib.loads(Path(sys.argv[2]).read_text(encoding="utf-8"))
src = review / "galerie"
old, cache, out = [Path(s).resolve() for s in sys.argv[-3:]]
out.mkdir(exist_ok=True, parents=True)
before = json.loads((old / "view.json").read_text(encoding="utf-8"))
after = json.loads((cache / "view.json").read_text(encoding="utf-8"))


def b64(path: Path) -> str:
    """Embed the mesh or pose bytes in the comparison film."""
    return base64.b64encode(path.read_bytes()).decode("ascii")


previous = []
current = []
for b in after["clips"]:
    if b["name"] not in ("look_under_table", "barrel_drop"):
        continue
    a = next(c for c in before["clips"] if c["id"] == b["id"])
    assert a["fps"] == b["fps"]
    for key in ("height", "span"):
        a[key] = b[key] = max(a[key], b[key])
    if b["name"] == motion.LOOK_UNDER_TABLE:
        a["table"] = b["table"] = {
            "top": params["table_top"],
            "edge": params["table_edge"],
        }
    previous.append(a)
    current.append(b)

    for items, source in ((current, b), (previous, a)):
        items.append(dict(source, detail=True, fps=source["fps"] // 2))
after["clips"] = current + previous
data = "window.CATALOG=" + json.dumps(after, ensure_ascii=False) + ";\n"
data += (
    "window.FRAMES="
    + json.dumps(
        [b64(cache / c["file"]) for c in current]
        + [b64(old / c["file"]) for c in previous]
    )
    + ";\n"
)
data += "window.SKIN='" + b64(cache / "skin.bin") + "';\n"
data += (
    "window.MAP='data:image/png;base64,"
    + b64(Path("Assets/_Game/Art/Textures/Monster/Monster_BaseColor.png"))
    + "';\n"
)
data += "window.comparison=true;\n"
(out / "data.js").write_text(data, encoding="utf-8")
for filename in ("studio.js", "film.js", "record.cjs", "film.html"):
    target = "entry.js" if filename == motion.FILM_SCRIPT else filename
    (out / target).write_bytes((src / filename).read_bytes())
print("pairs", len(current))
