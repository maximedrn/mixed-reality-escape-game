"""Comparer la bibliothèque de travail aux articulations archivées."""

import hashlib
import json
import sys
from pathlib import Path

import bpy
import numpy as np

from src.config.runtime import settings
from src.utils import animation as motion

root, proof = map(Path, sys.argv[-2:])
scene = bpy.context.scene
rig = next(o for o in scene.objects if o.type == motion.ARMATURE)
for obj in scene.objects:
    if obj.type == motion.MESH:
        obj.hide_viewport = True
report = {}
for action in bpy.data.actions:
    rig.animation_data.action = action
    rig.animation_data.action_slot = action.slots[0]
    saved = proof / action.name / "final.npz"
    with np.load(saved, allow_pickle=False) as data:
        refs = data["world"]
        bones = [rig.pose.bones[name] for name in data["bones"].tolist()]
    start, end = map(round, action.frame_range)
    assert len(refs) == end - start + 1
    distance = []
    for offset, frame in enumerate(range(start, end + 1)):
        scene.frame_set(frame)
        world = rig.matrix_world
        points = np.array([world @ bone.head for bone in bones])
        distance.append(np.linalg.norm(points - refs[offset, :, :, 3], axis=1))
    worst = np.unravel_index(np.argmax(distance), np.shape(distance))
    report[action.name] = {
        "frames": len(refs),
        "peak_joint_mm": float(np.max(distance) * 1000),
        "joint": bones[worst[1]].name,
        "frame": int(worst[0]) + 1,
        "reference_sha256": hashlib.sha256(saved.read_bytes()).hexdigest(),
    }
    print(action.name, report[action.name]["peak_joint_mm"], flush=True)
(root / "neutral.json").write_text(json.dumps(report, indent=2) + "\n")

limit = settings()["rigging"]["tolerance"] * 1000
assert report and max(t["peak_joint_mm"] for t in report.values()) < limit
