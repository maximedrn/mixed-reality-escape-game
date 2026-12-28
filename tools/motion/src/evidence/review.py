"""Generate per-take offline playback data from the recorded matrices."""

from __future__ import annotations

import json
import sys
from pathlib import Path

import numpy as np

RAW = "raw"
VIEW_LIMIT = 3.0
SOURCE = ("raw", "trimmed", "filtered", "planted")
STAGES = (*SOURCE, "retarget", "grounded", "smoothed", "guarded", "final")
TRUNK = (
    ("pelvis", "Hips"),
    ("spine", "Spine"),
    ("spine.001", "Spine2"),
    ("neck", "Neck"),
    ("face", "Head"),
)
LIMBS = (
    ("upper_arm", "Arm"),
    ("forearm", "ForeArm"),
    ("hand", "Hand"),
    ("f_middle.01", "HandMiddle1"),
    ("f_middle.03", "HandMiddle3"),
    ("thigh", "UpLeg"),
    ("shin", "Leg"),
    ("foot", "Foot"),
    ("foot_end", "ToeBase"),
)
JOINTS = list(TRUNK)
for key, side in (("L", "Left"), ("R", "Right")):
    for source, target in LIMBS:
        JOINTS.append(
            (
                f"{source}.{key}".replace("foot_end.", "foot.")
                + ("_end" if source.endswith("_end") else ""),
                side + target,
            )
        )


def positions(path: Path, stage: str, info: dict) -> list:
    """Align the viewing axes, retaining the actual pose of each joint."""
    with np.load(path / f"{stage}.npz", allow_pickle=False) as data:
        names = data["bones"].tolist()
        indices = [
            names.index(src if stage in SOURCE else "mixamorig:" + dst)
            for src, dst in JOINTS
        ]
        points = data["world"][..., 3][:, indices, :].astype(float)
    if stage == RAW:
        points = points[info["trimmed"]["dropped"] :]
    if stage in SOURCE[:-1]:
        transform = np.array(info["aligned"]["transform"])
        points = points @ transform[:3, :3].T + transform[:3, 3]
    if stage in SOURCE:
        points = points @ np.array(info["retarget"]["basis"]).T
    # Pan with the hips in the comparison. The NPZs retain all root motion.
    points[:, :, :2] -= points[:, :1, :2].copy()
    # Keep raw dropouts visible as missing joints instead of inventing data.
    valid = np.isfinite(points).all(axis=2) & (
        np.abs(points) < VIEW_LIMIT
    ).all(axis=2)
    mm = np.rint(np.where(valid[:, :, None], points, 0) * 1000).astype(int)
    coords = mm.astype(object)
    coords[~valid] = None
    return coords.reshape(len(points), -1).tolist()


def read(path: Path) -> dict:
    """Read an audit JSON file."""
    return json.loads(path.read_text(encoding="utf-8"))


def main(root: Path) -> None:
    """Emit a review page that also works directly from the file system."""
    previous = read(root / "skin-before.json")
    current = read(root / "skin-after.json")
    actions = read(root / "retargeted/retarget-report.json")
    tests = read(root / "retargeted/library-validation.json")
    for take, action in actions.items():
        path = root / "takes" / take
        events = read(path / "history.json")
        info = {event["stage"]: event for event in events}
        data = {
            "take": take,
            "history": events,
            "before": previous[take]["intersecting_frames"],
            "after": current[take]["intersecting_frames"],
            "test": tests[take],
            "action": action,
            "poses": {stage: positions(path, stage, info) for stage in STAGES},
        }
        if any(len(p) != action["frames"] for p in data["poses"].values()):
            raise ValueError(f"Unmatched frames: {take}")
        payload = json.dumps(data, separators=(",", ":"), allow_nan=False)
        (path / "review.js").write_text(f"show({payload})\n", encoding="utf-8")
    page = Path(__file__).with_suffix(".html").read_text(encoding="utf-8")
    page = page.replace("__TAKES__", json.dumps(sorted(actions)))
    page = page.replace("__COUNT__", str(len(actions)))
    for label, rows in (("BEFORE", previous), ("AFTER", current)):
        total = sum(v["intersecting_frames"] for v in rows.values())
        page = page.replace(
            f"__{label}__", f"{total:,}".replace(",", "\u202f")
        )
    count = sum(x["frames"] for x in actions.values())
    (root / "index.html").write_text(
        page.replace("__FRAMES__", f"{count:,}".replace(",", "\u202f")),
        encoding="utf-8",
    )


if __name__ == "__main__":
    main(Path(sys.argv[1]))
