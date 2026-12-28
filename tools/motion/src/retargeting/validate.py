"""Validate the exported skin, joint motion and ground contacts."""

from __future__ import annotations

import argparse
import importlib
import json
import math
import sys
from pathlib import Path

import bpy
import numpy as np

retarget = importlib.import_module("src.retargeting.retarget")
ANGLE_TOLERANCE = math.radians(0.1)
MAX_FRAME_ROTATION = math.radians(35)
HAND = "Hand"


def anatomy(rig: bpy.types.Object, previous: dict, result: dict) -> None:
    """Measure anatomical axes independently from the generated controls."""
    bones = rig.pose.bones
    legs = [
        [
            bones[retarget.MIXAMO + side + part].head
            for part in ("UpLeg", "Leg", "Foot")
        ]
        for side in retarget.SIDE_NAMES
    ]
    left = retarget.horizontal(legs[0][0] - legs[1][0]).normalized()
    front = left.cross(retarget.UP)
    if (legs[0][2] - legs[1][2]).dot(left) <= 0:
        result["crossed_frames"] += 1
    for hip, knee, foot in legs:
        axis = (foot - hip).normalized()
        bend = knee - hip
        bend -= axis * axis.dot(bend)
        if bend.dot(front) <= 0:
            result["backward_knees"] += 1
    for bone in bones:
        rotation = bone.matrix_basis.to_quaternion()
        if HAND in bone.name and bone.name[-1].isdigit():
            result["finger_peak_deg"] = max(
                result["finger_peak_deg"], math.degrees(rotation.angle)
            )
        if bone.name in previous:
            step = 2 * math.acos(
                min(1.0, abs(rotation.dot(previous[bone.name])))
            )
            if step > result["max_step_rad"]:
                result["max_step_rad"] = step
                result["peak_joint"] = bone.name
                result["peak_frame"] = bpy.context.scene.frame_current
        previous[bone.name] = rotation


def reference(target: Path) -> tuple[dict, dict]:
    """Measure sole markers and the original bone hierarchy in rest pose."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(target), use_image_search=False)
    rig = next(
        o
        for o in bpy.context.scene.objects
        if o.type == retarget.clean.ARMATURE
    )
    mesh = max(
        (o for o in bpy.context.scene.objects if o.type == retarget.MESH_TYPE),
        key=lambda o: len(o.data.vertices),
    )
    rest = {b.name: rig.matrix_world @ b.matrix_local for b in rig.data.bones}
    markers = retarget.foot_markers(rig, rest, mesh)
    world = {
        label: [rest[retarget.MIXAMO + label + "Foot"] @ m for m in points]
        for label, points in markers.items()
    }
    hierarchy = {
        b.name: b.parent.name if b.parent else None for b in rig.data.bones
    }
    return world, hierarchy


def inspect_take(
    rig: bpy.types.Object,
    action: bpy.types.Action,
    expected: dict,
    world: dict,
    hierarchy: dict,
) -> dict:
    """Evaluate every take on the reimported skinned monster skeleton."""
    retarget.activate(rig, action)
    rig.animation_data.use_nla = False
    start, end = map(round, action.frame_range)
    count = end - start + 1
    bones = [retarget.MIXAMO + label + "Foot" for label in retarget.SIDE_NAMES]
    local = []
    for bone, label in zip(bones, retarget.SIDE_NAMES, strict=True):
        inverse = (
            rig.matrix_world @ rig.data.bones[bone].matrix_local
        ).inverted()
        local.append([inverse @ point for point in world[label]])
    points = []
    stats = dict(
        crossed_frames=0,
        backward_knees=0,
        finger_peak_deg=0.0,
        max_step_rad=0.0,
    )
    previous = {}
    for frame in range(start, end + 1):
        bpy.context.scene.frame_set(frame)
        anatomy(rig, previous, stats)
        points.append(
            [
                [
                    rig.matrix_world @ rig.pose.bones[bone].matrix @ point
                    for point in markers
                ]
                for bone, markers in zip(bones, local, strict=True)
            ]
        )
    positions = np.asarray(points)
    heights = positions[..., 2].min(axis=2)
    contacts = np.zeros(heights.shape, dtype=bool)
    for i, side in enumerate(retarget.SIDES):
        for first, last in expected["contact_intervals"][side]:
            contacts[first:last, i] = True
    support = np.abs(heights[contacts])
    actual_hierarchy = {
        b.name: b.parent.name if b.parent else None for b in rig.data.bones
    }
    result = {
        **stats,
        "frames": count,
        "expected_frames": expected["frames"],
        "bones": len(rig.data.bones),
        "same_hierarchy": actual_hierarchy == hierarchy,
        "max_support_error_m": float(support.max()),
        "max_penetration_m": float(max(0, -heights.min())),
        "unsupported_frames": int(
            np.count_nonzero(
                np.min(np.abs(heights), axis=1) > retarget.CONTACT_TOLERANCE
            )
        ),
    }
    result["max_stance_drift_m"] = max(
        float(
            np.linalg.norm(
                positions[first:last, i] - positions[first, i], axis=2
            ).max()
        )
        for i, side in enumerate(retarget.SIDES)
        for first, last in expected["contact_intervals"][side]
    )
    if expected["static"]:
        result["max_static_drift_m"] = float(
            np.linalg.norm(positions - positions[0], axis=3).max()
        )
    result["passed"] = (
        count == expected["frames"]
        and result["same_hierarchy"]
        and not result["crossed_frames"]
        and not result["backward_knees"]
        and result["max_stance_drift_m"] <= retarget.CONTACT_TOLERANCE
        and result["max_step_rad"] <= MAX_FRAME_ROTATION
        and math.radians(result["finger_peak_deg"])
        <= retarget.MAX_CURL + ANGLE_TOLERANCE
        and result["max_support_error_m"] <= retarget.CONTACT_TOLERANCE
        and result["max_penetration_m"] <= retarget.CONTACT_TOLERANCE
        and result["unsupported_frames"] == 0
        and result.get("max_static_drift_m", 0) <= retarget.CONTACT_TOLERANCE
    )
    return result


def main() -> None:
    """Verify every retargeted take from the actual exported FBX bytes."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("retargeted", type=Path)
    parser.add_argument("target", type=Path)
    parser.add_argument("--take", nargs="*")
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1 :])
    world, hierarchy = reference(args.target)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(
        filepath=str(args.retargeted / "MonsterRetargeted.fbx"),
        use_image_search=False,
        anim_offset=0,
    )
    rig = next(
        obj
        for obj in bpy.context.scene.objects
        if obj.type == retarget.clean.ARMATURE
    )
    for obj in bpy.context.scene.objects:
        if obj.type == retarget.MESH_TYPE:
            obj.hide_viewport = True
    actions = {
        action.name.rsplit("|", 1)[-1]: action for action in bpy.data.actions
    }
    data = json.loads((args.retargeted / "retarget-report.json").read_text())
    report = args.retargeted / "library-validation.json"
    results = (
        json.loads(report.read_text()) if args.take and report.exists() else {}
    )
    for name in sorted(data):
        if args.take and name not in args.take:
            continue
        results[name] = inspect_take(
            rig, actions[name], data[name], world, hierarchy
        )
        print("VALIDATED", name, results[name], flush=True)
        report.write_text(json.dumps(results, indent=2) + "\n")
    if not all(row["passed"] for row in results.values()):
        raise RuntimeError("Some target captures failed validation")


if __name__ == "__main__":
    main()
