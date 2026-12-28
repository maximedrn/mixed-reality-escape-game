"""Layer editable, non-stretching limb IK over the monster's FK actions.

The skinned joints are disconnected FBX bones. Their tails are not the
next joint pivots. Solve on connected, non-deforming chains and copy their
rotations via bind-space offsets so the original skeleton stays intact.
"""

from __future__ import annotations

import argparse
import importlib
import json
import sys
from pathlib import Path
from typing import NamedTuple

import bpy
import numpy as np
from bpy_extras.anim_utils import action_ensure_channelbag_for_slot
from mathutils import Matrix, Vector

retarget = importlib.import_module("src.retargeting.retarget")
clean = retarget.clean
CONTROL_PREFIX = "IK."
OFFSET = "Bind."
TRACK = "Track."
SOLVE = "Solve."
CONTROL_SIZE = 0.045
TEST_OFFSET = 0.02
MAX_ERROR = 0.002
SETTINGS = "Monster IK"
LOCATION = "location"
VIEW = "VIEW_3D"
SHEET = "DOPESHEET_EDITOR"


class Limb(NamedTuple):
    """Names of the three skinned joints in one chain."""

    upper: str
    lower: str
    tip: str

    @property
    def handle(self) -> str:
        """Return the editable control's short name."""
        return CONTROL_PREFIX + self.tip.removeprefix(retarget.MIXAMO)


LIMBS = [
    Limb(*(retarget.MIXAMO + side + part for part in chain))
    for side in retarget.SIDE_NAMES
    for chain in (("UpLeg", "Leg", "Foot"), ("Arm", "ForeArm", "Hand"))
]


def create_controls(rig: bpy.types.Object) -> None:
    """Add limb proxies at the real joint centers and four free handles."""
    bpy.context.view_layer.objects.active = rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    bones = rig.data.edit_bones
    for limb in LIMBS:
        parent = bones[limb.upper].parent
        for name, child in ((limb.upper, limb.lower), (limb.lower, limb.tip)):
            original = bones[name]
            solver = bones.new(SOLVE + name)
            solver.use_deform = False
            solver.head = original.head
            solver.tail = bones[child].head
            solver.align_roll(original.z_axis)
            solver.parent = parent
            solver.use_connect = name == limb.lower
            parent = solver
            # This offset rotates the original bone in its native axes.
            offset = bones.new(OFFSET + name)
            offset.use_deform = False
            offset.head = original.head
            offset.tail = original.tail
            offset.roll = original.roll
            offset.parent = solver
        tracked = bones.new(TRACK + limb.tip)
        tracked.use_deform = False
        tracked.head = bones[limb.tip].head
        tracked.tail = tracked.head + Vector((0, CONTROL_SIZE, 0))
        handle = bones.new(limb.handle)
        handle.use_deform = False
        handle.head = tracked.head
        handle.tail = tracked.tail
        handle.parent = tracked
        tip = bones[limb.tip]
        offset = bones.new(OFFSET + limb.tip)
        offset.use_deform = False
        offset.head = tip.head
        offset.tail = tip.tail
        offset.roll = tip.roll
        offset.parent = handle
    bpy.ops.object.mode_set(mode="OBJECT")
    for bone in rig.data.bones:
        bone.hide = not bone.name.startswith(CONTROL_PREFIX)
        if not bone.hide:
            bone.color.palette = (
                "THEME03" if retarget.SIDE_NAMES[0] in bone.name else "THEME04"
            )


def key_controls(rig: bpy.types.Object, action: bpy.types.Action) -> None:
    """Use the original FK bend as the per-frame IK plane and elbow hint."""
    retarget.activate(rig, action)
    bag = action_ensure_channelbag_for_slot(action, action.slots[0])
    bones = rig.pose.bones
    data = rig.data.bones
    channels = {}
    offsets = {
        name: data[name].matrix_local.inverted()
        @ data[SOLVE + name].matrix_local
        for limb in LIMBS
        for name in limb[:2]
    }
    start, end = map(round, action.frame_range)
    for frame in range(start, end + 1):
        bpy.context.scene.frame_set(frame)
        for limb in LIMBS:
            parent = bones[limb.upper].parent.matrix
            for name in limb[:2]:
                proxy = bones[name].matrix @ offsets[name]
                values = clean.local_transform(
                    rig, SOLVE + name, proxy, parent
                )
                channels.setdefault(SOLVE + name, []).append(values)
                parent = proxy
            # Track the exact wrist/ankle orientation using the original
            # rest offset. The handle itself remains unkeyed for editing.
            name = TRACK + limb.tip
            goal = (
                bones[limb.tip].matrix
                @ data[limb.tip].matrix_local.inverted()
                @ data[name].matrix_local
            )
            values = clean.local_transform(rig, name, goal)
            channels.setdefault(name, []).append(values)
    for name, samples in channels.items():
        values = np.asarray(samples)
        values[:, 3:7] = clean.continuous_quaternions(values[:, 3:7])
        for prop, first, last in (
            ("location", 0, 3),
            ("rotation_quaternion", 3, 7),
        ):
            if prop == LOCATION and name.startswith(SOLVE):
                continue
            for index in range(last - first):
                curve = bag.fcurves.new(
                    data_path=f'pose.bones["{name}"].{prop}', index=index
                )
                clean.write_curve(curve, values[:, first + index])


def connect(rig: bpy.types.Object) -> None:
    """Connect only after sampling every action to avoid feedback."""
    bones = rig.pose.bones
    for limb in LIMBS:
        constraint = bones[SOLVE + limb.lower].constraints.new("IK")
        constraint.name = SETTINGS
        constraint.target = rig
        constraint.subtarget = limb.handle
        constraint.chain_count = 2
        constraint.use_stretch = False
        constraint.iterations = 128
        for name in limb:
            rotation = bones[name].constraints.new("COPY_ROTATION")
            rotation.name = SETTINGS
            rotation.target = rig
            rotation.subtarget = OFFSET + name
            rotation.owner_space = "POSE"
            rotation.target_space = "POSE"


def verify(rig: bpy.types.Object) -> dict:
    """Probe an inward displacement on all four limbs of every action."""
    bones = rig.pose.bones
    report = {}
    for action in bpy.data.actions:
        retarget.activate(rig, action)
        bpy.context.scene.frame_set(round(sum(action.frame_range) / 2))
        for limb in LIMBS:
            handle = bones[limb.handle]
            offset = (bones[limb.upper].head - handle.head).normalized()
            matrix = handle.matrix.copy()
            matrix.translation += offset * TEST_OFFSET
            handle.matrix = matrix
        bpy.context.view_layer.update()
        errors = {
            limb.handle: (
                bones[limb.tip].head - bones[limb.handle].head
            ).length
            for limb in LIMBS
        }
        report[action.name] = errors
        for limb in LIMBS:
            bones[limb.handle].matrix_basis = Matrix.Identity(4)
        bpy.context.view_layer.update()
    return report


def frame_review() -> None:
    """Open directly on the animated mesh and the action selector."""
    for area in bpy.context.screen.areas:
        if area.type == VIEW:
            space = area.spaces.active
            space.region_3d.view_location = (0, 0, 0.48)
            space.region_3d.view_distance = 1.65
            space.region_3d.view_rotation = Vector(
                (-0.4, 2.5, -0.5)
            ).to_track_quat("-Z", "Y")
            space.overlay.show_relationship_lines = False
            space.shading.color_type = "OBJECT"
            space.shading.show_cavity = True
        if area.type == SHEET:
            area.spaces.active.mode = "ACTION"


def add_controls(output: Path) -> None:
    """Create editable controls in the review file after the game export."""
    scene = bpy.context.scene
    rig = next(obj for obj in scene.objects if obj.type == clean.ARMATURE)
    if any(b.name.startswith(CONTROL_PREFIX) for b in rig.data.bones):
        raise ValueError("This library already has IK controls")
    meshes = [
        obj
        for obj in scene.objects
        if obj.type == retarget.MESH_TYPE and not obj.hide_viewport
    ]
    for obj in meshes:
        obj.hide_viewport = True
    initial = rig.animation_data.action
    create_controls(rig)
    for action in bpy.data.actions:
        key_controls(rig, action)
        print("KEYED", action.name, flush=True)
    connect(rig)
    report = verify(rig)
    (output / "ik-validation.json").write_text(
        json.dumps(report, indent=2) + "\n"
    )
    retarget.activate(rig, initial)
    scene.frame_set(1)
    for obj in meshes:
        obj.hide_viewport = False
    bpy.ops.object.mode_set(mode="POSE")
    frame_review()
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(
        filepath=str(output / "MonsterRetargeted.blend")
    )
    if any(max(errors.values()) > MAX_ERROR for errors in report.values()):
        raise RuntimeError("The displaced IK targets exceed tolerance")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1 :])
    add_controls(args.output.resolve())
