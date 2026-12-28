"""Reimport corrected takes to verify contacts in the exported FBX files."""

from __future__ import annotations

import argparse
import importlib
import json
import sys
from pathlib import Path

import bpy
import numpy as np

clean = importlib.import_module("src.cleaning.clean")


def inspect_take(path: Path, expected: dict) -> dict:
    """Check every exported frame against the original contact intervals."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(
        filepath=str(path), use_image_search=False, anim_offset=0
    )
    rig = next(
        obj for obj in bpy.context.scene.objects if obj.type == clean.ARMATURE
    )
    action = rig.animation_data.action
    start, end = map(round, action.frame_range)
    count = end - start + 1
    names = [clean.ROOT] + [
        n for side in clean.SIDES for n in clean.bone_names(side)
    ]
    poses = []
    bag = (
        rig.animation_data.action.layers[0]
        .strips[0]
        .channelbag(rig.animation_data.action_slot)
    )
    for curve in bag.fcurves:
        coordinates = np.empty(
            2 * len(curve.keyframe_points), dtype=np.float32
        )
        curve.keyframe_points.foreach_get("co", coordinates)
        if not np.isfinite(coordinates).all():
            raise ValueError(f"Invalid exported channel: {curve.data_path}")
    for frame in range(start, end + 1):
        bpy.context.scene.frame_set(frame)
        poses.append(
            {n: rig.matrix_world @ rig.pose.bones[n].matrix for n in names}
        )
    points = clean.markers(rig, poses)
    heights = points[..., 2].min(axis=2)
    contact = np.zeros(heights.shape, dtype=bool)
    for side, name in enumerate(clean.SIDES):
        for first, last in expected["contact_intervals"][name]:
            contact[first:last, side] = True
    support = np.abs(heights[contact])
    result = {
        "frames": count,
        "expected_frames": expected["frames"],
        "bones": len(rig.data.bones),
        "finite_curves": len(bag.fcurves),
        "max_support_error_m": float(support.max()),
        "max_penetration_m": float(max(0, -heights.min())),
        "unsupported_frames": int(
            np.sum(np.min(np.abs(heights), axis=1) > clean.CONTACT_TOLERANCE)
        ),
    }
    if expected["static"]:
        result["max_static_drift_m"] = float(
            np.linalg.norm(points - points[0], axis=3).max()
        )
    result["passed"] = (
        count == expected["frames"]
        and result["max_support_error_m"] <= clean.CONTACT_TOLERANCE
        and result["max_penetration_m"] <= clean.CONTACT_TOLERANCE
        and result["unsupported_frames"] == 0
        and result.get("max_static_drift_m", 0) <= clean.CONTACT_TOLERANCE
    )
    return result


def main() -> None:
    """Run verification for every take in the cleaned directory."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("corrected", type=Path)
    parser.add_argument("--take", nargs="*")
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1 :])
    expected = json.loads((args.corrected / "contact-report.json").read_text())
    report = args.corrected / "fbx-validation.json"
    results = {}
    for take in sorted(expected):
        if args.take and take not in args.take:
            continue
        record = expected[take]
        path = args.corrected / record["family"] / f"{take}.fbx"
        results[take] = inspect_take(path, record)
        print("VALIDATED", take, results[take], flush=True)
        report.write_text(json.dumps(results, indent=2) + "\n")
    if not all(row["passed"] for row in results.values()):
        raise RuntimeError("Contact validation failed")


if __name__ == "__main__":
    main()
