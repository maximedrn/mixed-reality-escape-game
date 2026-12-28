"""Measure lateral skin excess beyond joint centres for passage probes."""

import json
import sys
from pathlib import Path

import bpy
import numpy as np

from src.utils import animation as motion

MODEL = Path("Assets/_Game/Art/Models/Monster/Monster.fbx")
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(
    filepath=str(MODEL.resolve()), anim_offset=0, use_image_search=False
)
rig = next(o for o in bpy.context.scene.objects if o.type == motion.ARMATURE)
s = bpy.context.scene
a = next(a for a in bpy.data.actions if a.name.endswith("|door_walk"))
rig.animation_data.action = a
rig.animation_data.action_slot = a.slots[0]
values = {}
for obj in s.objects:
    if obj.type != motion.MESH or not obj.vertex_groups:
        continue
    obj.hide_viewport = False
    obj.hide_set(False)
    names = np.array(
        [
            obj.vertex_groups[max(v.groups, key=lambda g: g.weight).group].name
            if v.groups
            else ""
            for v in obj.data.vertices
        ]
    )
    points = np.empty((len(names), 3), dtype=np.float32)
    parts = {}
    for side in ("Left", "Right"):
        for stem in (
            "ToeBase",
            "Foot",
            "Leg",
            "UpLeg",
            "Hand",
            "Arm",
            "ForeArm",
        ):
            key = "mixamorig:" + side + stem
            parts[key] = (stem, np.where(names == key)[0])
    for frame in range(round(a.frame_range[1] * 2) + 1):
        s.frame_set(frame // 2, subframe=0.5 * (frame % 2))
        graph = bpy.context.evaluated_depsgraph_get()
        skin = obj.evaluated_get(graph)
        skin.data.vertices.foreach_get("co", points.ravel())
        matrix = np.array(skin.matrix_world, dtype=np.float32)
        x = points @ matrix[0, :3] + matrix[0, 3]
        for name, (stem, ids) in parts.items():
            joint = (rig.matrix_world @ rig.pose.bones[name].head).x
            if len(ids):
                excess = float((np.abs(x[ids]).max() - abs(joint)) * 1000)
                values[stem] = max(excess, values.get(stem, 0))
print(values)
(Path(sys.argv[-1]) / "passage-envelope.json").write_text(
    json.dumps(values, indent=2) + "\n"
)
