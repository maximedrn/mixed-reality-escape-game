"""Write deformation matrices to the rig and IK channels."""

from __future__ import annotations

import json
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix

from src.utils import animation as contract

BODY_FPS: int = 24
BASIS_LIMIT: float = 0.025
POSITION_LIMIT_M: float = 0.001

INPUT, OUT = [Path(p).resolve() for p in sys.argv[-2:]]
meta = json.loads((INPUT / "view.json").read_text(encoding="utf-8"))
names = meta["bones"]
rest = np.linalg.inv(meta["inverse"])
bpy.ops.wm.open_mainfile(
    filepath=str(INPUT / "ik/MonsterContacts.blend"), load_ui=False
)
scene = bpy.context.scene
rig = next(o for o in scene.objects if o.type == contract.ARMATURE)
bones = rig.data.bones
world = rig.matrix_world
paths = {}
for b in bones:
    if contract.RIG_PREFIX not in b.name:
        continue
    j = names.index(b.name.split(":")[-1])
    p = (
        names.index(b.parent.name.split(":")[-1])
        if b.parent and contract.RIG_PREFIX in b.parent.name
        else -1
    )
    base = np.array(world @ b.matrix_local)
    paths[b.name] = (j, p, base, np.linalg.inv(base))


def basis(motion: np.ndarray, bone: str) -> dict[str, np.ndarray]:
    """Recover local keyframes from world-space deformation."""
    # For child rest matrix R and deformation field D, the pose basis is
    # inv(R) inv(D_parent) D_child R. This includes the solver's rest roll.
    j, p, r, ri = paths[bone]
    delta = motion[:, j]
    if p >= 0:
        delta = np.linalg.inv(motion[:, p]) @ delta
    b = ri @ delta @ r
    quats = np.array([Matrix(a[:3, :3]).to_quaternion() for a in b])
    flips = np.sum(quats[1:] * quats[:-1], axis=1) < 0
    quats[1:] *= np.cumprod(np.where(flips, -1.0, 1.0))[:, None]
    return {"location": b[:, :3, 3], "rotation_quaternion": quats}


def write(action: bpy.types.Action, motion: np.ndarray, step: int = 1) -> None:
    """Write the location and quaternion keys at the given stride."""
    channels = {}
    bag = action.layers[0].strips[0].channelbags[0]
    for curve in bag.fcurves:
        bone = curve.data_path.split('"')[1]
        prop = curve.data_path.split(".")[-1]
        if prop == contract.SCALE_CHANNEL:
            continue
        if bone not in channels:
            channels[bone] = basis(motion, bone)
        v = channels[bone][prop][:, curve.array_index]
        points = curve.keyframe_points
        if len(points) != len(v):
            points.clear()
            points.add(len(v))
        xy = np.column_stack([1 + step * np.arange(len(v)), v]).astype("f")
        points.foreach_set("co", xy.ravel())
        curve.update()
    action.use_fake_user = True


def audit(
    action: bpy.types.Action, motion: np.ndarray, step: int = 1
) -> tuple[float, float]:
    """Check both ends and the midpoint against the planned pose."""
    rig.animation_data.action = action
    rig.animation_data.action_slot = action.slots[0]
    worst = 0
    angle = 0
    for ix in (0, len(motion) // 2, len(motion) - 1):
        scene.frame_set(ix * step + 1)
        got = np.array(
            [world @ rig.pose.bones["mixamorig:" + b].matrix for b in names]
        )
        expected = motion[ix] @ rest
        worst = max(
            worst,
            float(np.max(np.linalg.norm((got - expected)[:, :3, 3], axis=-1))),
        )
        angle = max(
            angle, float(abs(got[:, :3, :3] - expected[:, :3, :3]).max())
        )
    return worst, angle


hidden = []
for obj in scene.objects:
    if obj.type == contract.MESH and not obj.hide_viewport:
        obj.hide_viewport = True
        hidden.append(obj)
rig.animation_data.action = None
catalogue = json.loads((OUT / "selection.json").read_text())
template = bpy.data.actions["idle_1"]
report = {}
for entry in catalogue:
    source = entry["id"]
    name = entry["name"]
    data = np.load(OUT / (source + ".npy"))
    action = template.copy()
    action.name = "live." + name
    for curve in action.layers[0].strips[0].channelbags[0].fcurves:
        if curve.data_path.endswith(".scale"):
            curve.keyframe_points.clear()
            curve.keyframe_points.insert(1, 1.0)
    step = 48 // entry["fps"]
    write(action, data, step)
    assert round(action.frame_range[1]) == 1 + (len(data) - 1) * step
    report[source] = audit(action, data, step)
    rig.animation_data.action = None
for action in list(bpy.data.actions):
    if not action.name.startswith("live."):
        bpy.data.actions.remove(action)
for action in bpy.data.actions:
    action.name = action.name.removeprefix("live.")
assert len(bpy.data.actions) == len(catalogue)
for obj in hidden:
    obj.hide_viewport = False
initial = bpy.data.actions["idle"]
rig.animation_data.action = initial
rig.animation_data.action_slot = initial.slots[0]
scene.frame_start = 1
scene.frame_end = int(initial.frame_range[1])
scene.frame_set(1)
bpy.context.preferences.filepaths.save_version = 0
(OUT / "rig.json").write_text(json.dumps(report, indent=2))
print("Checked", len(report), "actions", max(report.values()), flush=True)
assert max(v[0] for v in report.values()) < POSITION_LIMIT_M
assert max(v[1] for v in report.values()) < BASIS_LIMIT
bpy.ops.wm.save_as_mainfile(filepath=str(OUT / "MonsterContacts.blend"))
# The 24 Hz locomotion keys occupy odd frames of the shared 48 Hz file.
# Pack them at their native rate in the game to avoid redundant keys.
rig.animation_data.action = None
for obj in hidden:
    obj.hide_viewport = True
names = {entry["name"] for entry in catalogue if entry["fps"] == BODY_FPS}
for action in list(bpy.data.actions):
    if action.name not in names:
        bpy.data.actions.remove(action)
        continue
    if action.name in ("turn_left", "turn_right"):
        # Remove only the navigation yaw from the gameplay export.
        write(action, np.load(OUT / f"unity-{action.name}-local.npy"), 2)
    for curve in action.layers[0].strips[0].channelbags[0].fcurves:
        for key in curve.keyframe_points:
            key.co.x = 1 + (key.co.x - 1) * 0.5
        curve.update()
scene.render.fps = 24
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode="OBJECT")
bpy.ops.object.select_all(action="DESELECT")
rig.select_set(True)
bpy.ops.export_scene.fbx(
    filepath=str(OUT / "MonsterPerformance.fbx"),
    use_selection=True,
    object_types={"ARMATURE"},
    add_leaf_bones=False,
    use_armature_deform_only=True,
    bake_anim=True,
    bake_anim_use_all_actions=True,
    bake_anim_use_nla_strips=False,
    bake_anim_step=1.0,
    bake_anim_simplify_factor=0.0,
    apply_scale_options="FBX_SCALE_UNITS",
    path_mode="STRIP",
)
