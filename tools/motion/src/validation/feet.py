"""Measure both feet relative to the first frame in the model's world space."""

from __future__ import annotations

import json
import sys
from pathlib import Path

import bpy
import numpy as np

from src.utils import animation as motion


def measure(frames: dict[str, np.ndarray]) -> dict:
    """Report the worst translation and orientation change for each foot."""
    out = {}
    for side in ("Left", "Right"):
        ankle = frames[side + "Foot"]
        toe = frames[side + "ToeBase"]
        points = np.stack((ankle[:, :, 3], toe[:, :, 3]), axis=1)
        offsets = points - points[0]
        horizontal = np.linalg.norm(offsets[:, :, :2], axis=-1)
        total = np.linalg.norm(offsets, axis=-1)
        rotations = ankle[:, :, :3]
        rotations = rotations / np.linalg.norm(
            rotations, axis=1, keepdims=True
        )
        relative = rotations @ rotations[0].T
        cosine = (np.trace(relative, axis1=1, axis2=2) - 1) / 2
        angles = np.rad2deg(np.arccos(np.clip(cosine, -1, 1)))
        out[side] = {
            "xy_mm": float(horizontal.max() * 1000),
            "height_mm": float(abs(offsets[:, :, 2]).max() * 1000),
            "distance_mm": float(total.max() * 1000),
            "peak_frame": int(np.argmax(total.max(axis=1))) + 1,
            "angle_deg": float(angles.max()),
        }
    return out


names = [
    side + part for side in ("Left", "Right") for part in ("Foot", "ToeBase")
]
root = Path(sys.argv[sys.argv.index("--") + 1])
model = Path("Assets/_Game/Art/Models/Monster/Monster.fbx")
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(
    filepath=str(model.resolve()), anim_offset=0, use_image_search=False
)
rig = next(o for o in bpy.context.scene.objects if o.type == motion.ARMATURE)
scene = bpy.context.scene
catalog = {}
for action in bpy.data.actions:
    name = action.name.split("|")[-1]
    rig.animation_data.action = action
    rig.animation_data.action_slot = action.slots[0]
    start, end = map(round, action.frame_range)
    samples = {n: [] for n in names}
    for t in range(start, end + 1):
        scene.frame_set(t)
        for n in names:
            bone = rig.pose.bones["mixamorig:" + n]
            samples[n].append(np.array(rig.matrix_world @ bone.matrix)[:3])
    catalog[name] = measure({n: np.asarray(p) for n, p in samples.items()})
    catalog[name]["frames"] = end - start + 1
    catalog[name]["fps"] = scene.render.fps / scene.render.fps_base
report = {"game_fbx": catalog}
for batch, folder in (("current", root.parent / "evidence/monster-contact"),):
    report[batch] = {}
    for file in sorted(folder.glob("takes/*/final.npz")):
        with np.load(file, allow_pickle=False) as data:
            order = data["bones"].tolist()
            world = data["world"].astype(float)
            positions = {
                n: world[:, order.index("mixamorig:" + n)] for n in names
            }
            report[batch][file.parent.name] = measure(positions)
    print(batch, len(report[batch]))
(root / "foot-measurements.json").write_text(
    json.dumps(report, indent=2) + "\n"
)
print("FBX", len(catalog))
