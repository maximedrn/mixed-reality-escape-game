"""Clean FreeMoCap FBX takes in Blender without changing their source rigs.

The motion cleaning stage runs in a fresh Blender process.
Optional --take accepts a take name for a small review batch. A JSON report
records the detected coordinate system, supported frames, and contact errors.
"""

from __future__ import annotations

import argparse
import importlib
import json
import sys
from collections.abc import Iterator
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector
from numpy.typing import NDArray

from src.config.runtime import settings

history = importlib.import_module("src.evidence.history")

FloatArray = NDArray[np.float64]
BoolArray = NDArray[np.bool_]
Pose = dict[str, Matrix]
CurveGroups = dict[str, dict[int, bpy.types.FCurve]]
Anchors = list[tuple[int, int, int, int, FloatArray]]
Report = dict[str, object]

params = settings()["cleaning"]
SIDES = ("L", "R")
STATIC = {
    "idle",
    "idle_exhausted",
    "alert",
    "look_around",
    "look_down",
    "look_under_table",
    "stunned",
    "target_lost",
}
LOCOMOTION = {
    "walk",
    "walk_start",
    "walk_stop",
    "door_walk",
    "turn_left",
    "turn_right",
    "hit_reaction",
    "stun_recovery",
}
ROOT = "pelvis"
UP = Vector((0, 0, 1))
SMOOTH_SIGMA_SECONDS = params["smooth_sigma_seconds"]
CONTACT_ENTER = params["contact_enter"]
CONTACT_EXIT = params["contact_exit"]
CONTACT_SPEED_ENTER = params["contact_speed_enter"]
CONTACT_SPEED_EXIT = params["contact_speed_exit"]
CONTACT_SCORE_HYSTERESIS = 0.25
MIN_SWING_CLEARANCE = params["min_swing_clearance"]
LOCAL_FLOOR_SECONDS = params["local_floor_seconds"]
CONTACT_BLEND_SECONDS = params["contact_blend_seconds"]
REST_FRAME_DOT = 0.5
STATIC_TRAVEL = params["static_travel"]
STATIC_ROOT_RADIUS = params["static_root_radius"]
REACH_MARGIN = 0.001
CONTACT_TOLERANCE = params["contact_tolerance"]
EPSILON = 1e-6
MIN_SMOOTH_SAMPLES = 3
QUATERNION_SIZE = 4
REST_ROOT_JUMP = 0.2
MIN_BONE_SCALE = 0.5
MAX_BONE_SCALE = 1.5
DIGIT_PREFIXES = ('pose.bones["f_', 'pose.bones["palm.', 'pose.bones["thumb.')
ARMATURE = "ARMATURE"
ERROR = "error"


def clean_name(source: Path) -> str:
    """Return the gesture family, excluding the take number."""
    return source.stem.rsplit("_", 1)[0]


def bone_names(side: str) -> list[str]:
    """List the leg segments, toe and heel bones."""
    return [
        f"{name}.{side}"
        for name in ("pelvis", "thigh", "shin", "foot", "heel.02")
    ]


def smooth(values: FloatArray, sigma: float) -> FloatArray:
    """Filter with a centered Gaussian and extend the edges."""
    if len(values) < MIN_SMOOTH_SAMPLES:
        return values.copy()
    radius = max(1, round(3 * sigma))
    offsets = np.arange(-radius, radius + 1)
    kernel = np.exp(-(offsets**2) / (2 * sigma**2))
    kernel /= kernel.sum()
    padded = np.pad(values, ((radius, radius), (0, 0)), mode="edge")
    return np.column_stack(
        [np.convolve(col, kernel, mode="valid") for col in padded.T]
    )


def continuous_quaternions(values: FloatArray) -> FloatArray:
    """Make equivalent quaternion signs consistent across frames."""
    result = values.copy()
    for index in range(1, len(result)):
        if np.dot(result[index - 1], result[index]) < 0:
            result[index] *= -1
    norms = np.linalg.norm(result, axis=1, keepdims=True)
    return result / np.maximum(norms, EPSILON)


def write_curve(curve: bpy.types.FCurve, values: FloatArray) -> None:
    """Write densely sampled, linear animation keys from frame 1."""
    keys = curve.keyframe_points
    count = len(values)
    if len(keys) != count:
        keys.clear()
        keys.add(count)
    coordinates = np.column_stack((np.arange(1, count + 1), values))
    keys.foreach_set("co", coordinates.astype(np.float32).ravel())
    for key in keys:
        key.interpolation = "LINEAR"
    curve.update()


def invalid_digits(groups: CurveGroups, frames: range) -> dict[str, list[int]]:
    """Locate collapsed hand tracking before it contaminates the filter."""
    missing = {side: set() for side in SIDES}
    for path, curves in groups.items():
        if not path.startswith(DIGIT_PREFIXES) or not path.endswith(".scale"):
            continue
        side = path.split('"')[1].split(".")[-1].removesuffix("_end")
        for curve in curves.values():
            values = np.array([curve.evaluate(f) for f in frames])
            valid = (values >= MIN_BONE_SCALE) & (values <= MAX_BONE_SCALE)
            missing[side].update(np.flatnonzero(~valid).tolist())
    return {side: sorted(indices) for side, indices in missing.items()}


def fill_digit_gaps(
    values: FloatArray, gaps: list[int], rotation: bool
) -> None:
    """Interpolate valid neighbours with consistent quaternion signs."""
    if not gaps:
        return
    keep = np.delete(np.arange(len(values)), gaps)
    if not len(keep):
        raise ValueError("No hand tracking for this entire take")
    samples = values[keep]
    if rotation:
        samples = continuous_quaternions(samples)
    for column, valid in enumerate(samples.T):
        values[gaps, column] = np.interp(gaps, keep, valid)


def smooth_action(
    action: bpy.types.Action,
    slot: bpy.types.ActionSlot,
    start: int,
    end: int,
    fps: float,
) -> tuple[CurveGroups, dict[str, list[int]]]:
    """Remove the calibration frame and filter locations and quaternions."""
    bag = action.layers[0].strips[0].channelbag(slot)
    groups = {}
    for curve in bag.fcurves:
        groups.setdefault(curve.data_path, {})[curve.array_index] = curve
    frames = range(start, end + 1)
    gaps = invalid_digits(groups, frames)
    sigma = max(0.5, fps * SMOOTH_SIGMA_SECONDS)
    for path, curves in groups.items():
        indices = sorted(curves)
        values = np.column_stack(
            [[curves[i].evaluate(f) for f in frames] for i in indices]
        )
        if path.startswith(DIGIT_PREFIXES):
            side = path.split('"')[1].split(".")[-1].removesuffix("_end")
            fill_digit_gaps(
                values, gaps[side], path.endswith("rotation_quaternion")
            )
        if not np.isfinite(values).all():
            raise ValueError(f"Nonfinite animation samples: {path}")
        if (
            path.endswith("rotation_quaternion")
            and len(indices) == QUATERNION_SIZE
        ):
            values = continuous_quaternions(values)
            values = continuous_quaternions(smooth(values, sigma))
        elif path.endswith("location"):
            values = smooth(values, sigma)
        for column, index in enumerate(indices):
            write_curve(curves[index], values[:, column])
    return groups, gaps


def detect_axes(
    rig: bpy.types.Object, start: int, end: int
) -> tuple[Matrix, Vector, bool]:
    """Use both legs to infer vertical even during a prolonged deep bow."""
    directions = []
    for frame in np.linspace(start + 1, end, min(30, end - start), dtype=int):
        bpy.context.scene.frame_set(int(frame))
        bones = rig.pose.bones
        feet = (bones["foot.L"].head + bones["foot.R"].head) / 2
        vertical = bones[ROOT].head - feet
        if vertical.length > EPSILON:
            directions.append(np.array(vertical.normalized()))
    median = np.median(directions, axis=0)
    axis = int(np.argmax(np.abs(median)))
    up = Vector((0, 0, 0))
    up[axis] = float(np.sign(median[axis]))
    bpy.context.scene.frame_set(start)
    initial = rig.pose.bones["neck"].head - rig.pose.bones[ROOT].head
    root_initial = rig.pose.bones[ROOT].head.copy()
    bpy.context.scene.frame_set(start + 1)
    root_jump = (rig.pose.bones[ROOT].head - root_initial).length
    drop = (
        initial.normalized().dot(up) < REST_FRAME_DOT
        or root_jump > REST_ROOT_JUMP
    )
    return up.rotation_difference(UP).to_matrix().to_4x4(), up, drop


def sample_pose(
    rig: bpy.types.Object, count: int, correction: Matrix
) -> list[Pose]:
    """Read pose-space matrices after applying the capture-axis transform."""
    names = [ROOT] + [n for s in SIDES for n in bone_names(s)]
    poses = []
    for frame in range(1, count + 1):
        bpy.context.scene.frame_set(frame)
        poses.append({n: correction @ rig.pose.bones[n].matrix for n in names})
    return poses


def markers(rig: bpy.types.Object, poses: list[Pose]) -> FloatArray:
    """Extract toe and heel contact landmark positions."""
    points = []
    for pose in poses:
        sides = []
        for side in SIDES:
            names = (f"foot.{side}", f"heel.02.{side}")
            side_points = [
                pose[n] @ Vector((0, rig.data.bones[n].length, 0))
                for n in names
            ]
            sides.append(side_points)
        points.append(sides)
    return np.asarray(points, dtype=float)


def relative_lifts(heights: FloatArray, fps: float) -> FloatArray:
    """Estimate lift relative to a local low envelope for each foot."""
    radius = max(1, round(fps * LOCAL_FLOOR_SECONDS / 2))
    envelope = np.asarray(
        [
            np.percentile(
                heights[max(0, i - radius) : i + radius + 1], 10, axis=0
            )
            for i in range(len(heights))
        ]
    )
    return np.maximum(0, heights - envelope)


def contact_mask(
    lifts: FloatArray, speed: FloatArray, static: bool
) -> BoolArray:
    """Use height and world velocity with hysteresis to identify support."""
    if static:
        return np.ones(lifts.shape, dtype=bool)
    values = np.zeros(lifts.shape, dtype=bool)
    state = (lifts[0] <= CONTACT_ENTER) & (speed[0] <= CONTACT_SPEED_ENTER)
    previous = int(np.argmin(lifts[0]))
    for i, current in enumerate(lifts):
        state = np.where(
            state,
            (current <= CONTACT_EXIT) & (speed[i] <= CONTACT_SPEED_EXIT),
            (current <= CONTACT_ENTER) & (speed[i] <= CONTACT_SPEED_ENTER),
        )
        values[i] = state
        # When both estimates are ambiguous, retain the slower foot. The
        # available captures contain no jumps. Relative height alone is
        # unreliable on the asymmetric FreeMoCap source skeletons.
        score = speed[i] / CONTACT_SPEED_EXIT + current / CONTACT_EXIT
        if not values[i].any():
            candidate = int(np.argmin(score))
            if score[previous] <= score[candidate] + CONTACT_SCORE_HYSTERESIS:
                candidate = previous
            values[i, candidate] = True
            previous = candidate
        elif values[i].sum() == 1:
            previous = int(np.argmax(values[i]))
    return values


def ensure_swing_clearance(
    lifts: FloatArray, contacts: BoolArray, fps: float
) -> FloatArray:
    """Prevent a moving foot from dragging through the ground."""
    result = lifts.copy()
    ramp = max(1, round(fps * CONTACT_BLEND_SECONDS))
    for side in range(2):
        for start, end in runs(~contacts[:, side]):
            for i in range(start, end):
                phase = min(1.0, (i - start + 1) / ramp, (end - i) / ramp)
                result[i, side] = max(
                    result[i, side], MIN_SWING_CLEARANCE * phase
                )
    return result


def runs(mask: BoolArray) -> Iterator[tuple[int, int]]:
    """Yield the half-open frame ranges of contiguous contact."""
    boundaries = np.diff(np.r_[False, mask, False].astype(int))
    return zip(
        np.flatnonzero(boundaries == 1),
        np.flatnonzero(boundaries == -1),
        strict=True,
    )


def mean_rotation(matrices: list[Matrix]) -> Quaternion:
    """Quaternion average for a foot that stays planted for the whole clip."""
    rotations = continuous_quaternions(
        np.asarray([m.to_quaternion() for m in matrices])
    )
    return Quaternion(np.mean(rotations, axis=0)).normalized()


def foot_targets(
    rig: bpy.types.Object,
    poses: list[Pose],
    points: FloatArray,
    lifts: FloatArray,
    contacts: BoolArray,
    static: bool,
    fps: float,
) -> tuple[FloatArray, list[list[list[Matrix]]], Anchors]:
    """Build contact-constrained ankle trajectories and foot orientations."""
    count = len(poses)
    ankles = np.empty((count, 2, 3))
    orientations = []
    anchors = []
    blend_frames = max(1, round(fps * CONTACT_BLEND_SECONDS))
    for index, side in enumerate(SIDES):
        foot = f"foot.{side}"
        heel = f"heel.02.{side}"
        names = (foot, heel)
        source = np.asarray([pose[foot].translation for pose in poses])
        matrices = [[pose[n].copy() for n in names] for pose in poses]
        if static:
            average = [
                mean_rotation([pose[n] for pose in poses]) for n in names
            ]
            # A planted static foot keeps both the toe and heel on the floor.
            toe, back = [
                rotation @ Vector((0, rig.data.bones[name].length, 0))
                for name, rotation in zip(names, average, strict=True)
            ]
            sole = toe - back
            flat = Vector((sole.x, sole.y, 0))
            if flat.length > EPSILON:
                align = sole.rotation_difference(flat)
                average = [align @ rotation for rotation in average]
            matrices = [
                [
                    Matrix.LocRotScale(
                        Vector((0, 0, 0)), rot, pose[n].to_scale()
                    )
                    for n, rot in zip(names, average, strict=True)
                ]
                for pose in poses
            ]
        offsets = np.empty((count, 2, 3))
        for i, frame in enumerate(matrices):
            for k, (name, matrix) in enumerate(zip(names, frame, strict=True)):
                offsets[i, k] = matrix.to_3x3() @ Vector(
                    (0, rig.data.bones[name].length, 0)
                )
        target = source.copy()
        target[:, 2] = np.where(
            contacts[:, index], 0, lifts[:, index]
        ) - offsets[:, :, 2].min(axis=1)
        if static:
            target[:, :2] = np.median(source[:, :2], axis=0)
        else:
            adjustment = np.zeros((count, 2))
            for start, end in runs(contacts[:, index]):
                # Choose a consistent support landmark for this stance. Foot
                # rotation remains animated, allowing heel/toe rocking.
                pivot = int(
                    np.argmin(
                        np.median(points[start:end, index, :, 2], axis=0)
                    )
                )
                anchor = np.median(points[start:end, index, pivot, :2], axis=0)
                desired = anchor - offsets[start:end, pivot, :2]
                delta = desired - source[start:end, :2]
                adjustment[start:end] = delta
                anchors.append((index, start, end, pivot, anchor))
                for distance in range(1, blend_frames + 1):
                    factor = 1 - distance / (blend_frames + 1)
                    factor = factor * factor * (3 - 2 * factor)
                    for frame, edge in (
                        (start - distance, delta[0]),
                        (end - 1 + distance, delta[-1]),
                    ):
                        if 0 <= frame < count and not contacts[frame, index]:
                            adjustment[frame] += edge * factor
            target[:, :2] += adjustment
        ankles[:, index] = target
        orientations.append(matrices)
    return ankles, orientations, anchors


def repair_static_root(poses: list[Pose], static: bool, fps: float) -> int:
    """Repair extreme horizontal tracking excursions in stationary takes."""
    if not static:
        return 0
    roots = np.asarray([pose[ROOT].translation for pose in poses])
    origin = np.median(roots[:, :2], axis=0)
    deviation = roots[:, :2] - origin
    distance = np.linalg.norm(deviation, axis=1)
    limit = np.minimum(1, STATIC_ROOT_RADIUS / np.maximum(distance, EPSILON))
    offset = deviation * (limit[:, None] - 1)
    offset = smooth(offset, max(0.5, fps * SMOOTH_SIGMA_SECONDS))
    for i, pose in enumerate(poses):
        translation = Matrix.Translation(Vector((*offset[i], 0)))
        for name, matrix in pose.items():
            pose[name] = translation @ matrix
    return int(np.count_nonzero(distance > STATIC_ROOT_RADIUS))


def get_lengths(rig: bpy.types.Object, side: str) -> tuple[float, float]:
    """Keep the source bind lengths, including any anatomical asymmetry."""
    _, thigh, shin, _, _ = bone_names(side)
    return rig.data.bones[thigh].length, rig.data.bones[shin].length


def fit_pelvis(
    pose: Pose, ankles: FloatArray, lengths: list[tuple[float, float]]
) -> Vector:
    """Project pelvis displacement into both legs' reachable regions."""
    delta = Vector((0, 0, 0))
    for _ in range(40):
        max_error = 0.0
        for index, side in enumerate(SIDES):
            hip = pose[f"thigh.{side}"].translation + delta
            direction = Vector(ankles[index]) - hip
            reach = sum(lengths[index]) - REACH_MARGIN
            error = direction.length - reach
            if error > EPSILON:
                delta += direction.normalized() * error
                max_error = max(max_error, error)
        if max_error < EPSILON:
            break
    return delta


def align_matrix(
    matrix: Matrix,
    position: Vector,
    old_direction: Vector,
    new_direction: Vector,
) -> Matrix:
    """Rotate a source bone toward its solved joint without changing scale."""
    rotation = (
        old_direction.rotation_difference(new_direction)
        @ matrix.to_quaternion()
    )
    return Matrix.LocRotScale(position, rotation, matrix.to_scale())


def solve_leg(
    pose: Pose,
    side: str,
    ankle: FloatArray,
    lengths: tuple[float, float],
    pelvis_delta: Vector,
) -> tuple[Matrix, Matrix, Vector]:
    """Analytic two-bone IK using the captured knee's bend plane."""
    _, thigh, shin, foot, _ = bone_names(side)
    old_hip = pose[thigh].translation
    old_knee = pose[shin].translation
    old_ankle = pose[foot].translation
    hip = old_hip + pelvis_delta
    goal = Vector(ankle)
    direction = goal - hip
    distance = direction.length
    axis = direction.normalized() if distance > EPSILON else Vector((0, 0, -1))
    upper, lower = lengths
    length = max(
        abs(upper - lower) + REACH_MARGIN,
        min(distance, upper + lower - REACH_MARGIN),
    )
    corrected = hip + axis * length
    original_axis = (old_ankle - old_hip).normalized()
    bend = old_knee - old_hip
    bend -= original_axis * bend.dot(original_axis)
    bend -= axis * bend.dot(axis)
    if bend.length < EPSILON:
        bend = pose[thigh].to_quaternion() @ Vector((0, 0, 1))
        bend -= axis * bend.dot(axis)
    if bend.length < EPSILON:
        bend = axis.cross(Vector((1, 0, 0)))
    if bend.length < EPSILON:
        bend = axis.cross(Vector((0, 1, 0)))
    along = (upper * upper + length * length - lower * lower) / (2 * length)
    height = np.sqrt(max(0, upper * upper - along * along))
    knee = hip + axis * along + bend.normalized() * height
    return (
        align_matrix(pose[thigh], hip, old_knee - old_hip, knee - hip),
        align_matrix(pose[shin], knee, old_ankle - old_knee, corrected - knee),
        corrected,
    )


def local_transform(
    rig: bpy.types.Object,
    name: str,
    matrix: Matrix,
    parent_matrix: Matrix | None = None,
) -> FloatArray:
    """Return local channels compatible with unchanged original rest bones."""
    bone = rig.data.bones[name]
    if bone.parent is None:
        local = bone.convert_local_to_pose(
            matrix, bone.matrix_local, invert=True
        )
    else:
        local = bone.convert_local_to_pose(
            matrix,
            bone.matrix_local,
            parent_matrix=parent_matrix,
            parent_matrix_local=bone.parent.matrix_local,
            invert=True,
        )
    position, rotation, scale = local.decompose()
    return np.asarray((*position, *rotation, *scale), dtype=float)


def baked_channels(
    rig: bpy.types.Object,
    poses: list[Pose],
    ankles: FloatArray,
    orientations: list[list[list[Matrix]]],
    fps: float,
) -> tuple[dict[str, list[FloatArray]], FloatArray]:
    """Generate corrected local root/leg channels in the original rig."""
    lengths = [get_lengths(rig, side) for side in SIDES]
    pelvis_offsets = np.asarray(
        [fit_pelvis(p, a, lengths) for p, a in zip(poses, ankles, strict=True)]
    )
    pelvis_offsets = smooth(
        pelvis_offsets, max(0.5, fps * SMOOTH_SIGMA_SECONDS)
    )
    channels = {ROOT: []}
    for side in SIDES:
        for name in bone_names(side)[1:]:
            channels[name] = []
    for frame, pose in enumerate(poses):
        offset = Vector(pelvis_offsets[frame])
        translated = {
            name: Matrix.Translation(offset) @ matrix
            for name, matrix in pose.items()
        }
        offset += fit_pelvis(translated, ankles[frame], lengths)
        root_matrix = Matrix.Translation(offset) @ pose[ROOT]
        channels[ROOT].append(local_transform(rig, ROOT, root_matrix))
        for index, side in enumerate(SIDES):
            parent, thigh, shin, foot, heel = bone_names(side)
            thigh_matrix, shin_matrix, ankle = solve_leg(
                pose, side, ankles[frame, index], lengths[index], offset
            )
            parent_matrix = Matrix.Translation(offset) @ pose[parent]
            channels[thigh].append(
                local_transform(rig, thigh, thigh_matrix, parent_matrix)
            )
            channels[shin].append(
                local_transform(rig, shin, shin_matrix, thigh_matrix)
            )
            for k, name in enumerate((foot, heel)):
                matrix = orientations[index][frame][k].copy()
                matrix.translation = ankle
                channels[name].append(
                    local_transform(rig, name, matrix, shin_matrix)
                )
    return channels, pelvis_offsets


def write_pose(
    groups: CurveGroups, channels: dict[str, list[FloatArray]]
) -> None:
    """Bake the IK result as ordinary FBX-compatible transform curves."""
    for name, samples in channels.items():
        values = np.asarray(samples)
        values[:, 3:7] = continuous_quaternions(values[:, 3:7])
        for prop, start, _ in (
            ("location", 0, 3),
            ("rotation_quaternion", 3, 7),
            ("scale", 7, 10),
        ):
            path = f'pose.bones["{name}"].{prop}'
            for column, curve in groups[path].items():
                write_curve(curve, values[:, start + column])


def audit(
    rig: bpy.types.Object,
    count: int,
    contacts: BoolArray,
    anchors: Anchors,
    static: bool,
) -> Report:
    """Evaluate the baked action at every frame to check actual landmarks."""
    poses = sample_pose(rig, count, Matrix.Identity(4))
    points = markers(rig, poses)
    lowest = points[:, :, :, 2].min(axis=2)
    support_error = np.abs(lowest[contacts])
    metrics = {
        "max_support_height_m": float(support_error.max()),
        "max_penetration_m": float(max(0, -lowest.min())),
        "unsupported_frames": int(
            np.sum(np.min(np.abs(lowest), axis=1) > CONTACT_TOLERANCE)
        ),
        "left_contact_frames": int(contacts[:, 0].sum()),
        "right_contact_frames": int(contacts[:, 1].sum()),
        "contact_intervals": {
            side: [
                [int(start), int(end)]
                for start, end in runs(contacts[:, index])
            ]
            for index, side in enumerate(SIDES)
        },
    }
    if static:
        metrics["max_static_drift_m"] = float(
            np.max(np.linalg.norm(points - points[0], axis=3))
        )
    else:
        metrics["max_anchored_xy_error_m"] = float(
            max(
                (
                    np.linalg.norm(
                        points[start:end, side, pivot, :2] - anchor, axis=1
                    ).max()
                    for side, start, end, pivot, anchor in anchors
                ),
                default=0,
            )
        )
    return metrics


def clean(
    source: Path,
    destination: Path,
    preview: Path | None = None,
    trace: Path | None = None,
) -> Report:
    """Import, smooth and ground one captured FBX, then export its copy."""
    journal = history.History(trace, source.stem) if trace else None
    if journal:
        journal.entries.clear()
        journal.record("source", source, tool=history.digest(Path(__file__)))
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(source), use_image_search=False)
    rig = next(
        obj for obj in bpy.context.scene.objects if obj.type == ARMATURE
    )
    action = rig.animation_data.action
    slot = rig.animation_data.action_slot
    rig.animation_data.use_nla = False
    fps = bpy.context.scene.render.fps / bpy.context.scene.render.fps_base
    start, end = map(round, action.frame_range)
    if journal:
        journal.sample("raw", rig, range(start, end + 1), fps=fps, first=start)
    correction, source_up, drop = detect_axes(rig, start, end)
    start += int(drop)
    count = end - start + 1
    if journal:
        journal.sample(
            "trimmed",
            rig,
            range(start, end + 1),
            first=start,
            dropped=int(drop),
        )
    groups, gaps = smooth_action(action, slot, start, end, fps)
    if journal:
        journal.sample(
            "filtered",
            rig,
            range(1, count + 1),
            sigma_seconds=SMOOTH_SIGMA_SECONDS,
            digit_repairs_zero_based=gaps,
        )
    poses = sample_pose(rig, count, correction)
    before = markers(rig, poses)
    minimum = before[:, :, :, 2].min(axis=2)
    baseline = np.percentile(minimum, 12, axis=0)
    floor = float(max(baseline))
    origin = poses[0][ROOT].translation
    correction = (
        Matrix.Translation(Vector((-origin.x, -origin.y, -floor))) @ correction
    )
    poses = sample_pose(rig, count, correction)
    points = markers(rig, poses)
    if journal:
        journal.poses(
            "aligned", poses, transform=[list(row) for row in correction]
        )
    lifts = relative_lifts(minimum, fps)
    horizontal = points.mean(axis=2)[:, :, :2]
    speed = smooth(
        np.linalg.norm(np.gradient(horizontal, axis=0) * fps, axis=2),
        max(0.5, fps * 0.05),
    )
    family = clean_name(source)
    travel = np.max(
        np.linalg.norm(points[:, :, :, :2] - points[0, :, :, :2], axis=3)
    )
    static = family in STATIC or (
        family not in LOCOMOTION and travel < STATIC_TRAVEL
    )
    repaired_root_frames = repair_static_root(poses, static, fps)
    points = markers(rig, poses)
    contacts = contact_mask(lifts, speed, static)
    lifts = ensure_swing_clearance(lifts, contacts, fps)
    ankles, orientations, anchors = foot_targets(
        rig, poses, points, lifts, contacts, static, fps
    )
    channels, offsets = baked_channels(rig, poses, ankles, orientations, fps)
    write_pose(groups, channels)
    bpy.context.scene.frame_start = 1
    bpy.context.scene.frame_end = count
    bpy.context.scene.frame_set(1)
    result = audit(rig, count, contacts, anchors, static)
    if journal:
        journal.sample(
            "planted",
            rig,
            range(1, count + 1),
            contacts=result["contact_intervals"],
            repaired=repaired_root_frames,
        )
    result.update(
        {
            "take": source.stem,
            "family": family,
            "frames": count,
            "fps": fps,
            "static": bool(static),
            "source_up": list(source_up),
            "removed_calibration_frame": bool(drop),
            "repaired_root_frames": repaired_root_frames,
            "digit_repairs_zero_based": gaps,
            "source_foot_level_difference_m": float(
                abs(baseline[0] - baseline[1])
            ),
            "max_pelvis_adjustment_m": float(
                np.linalg.norm(offsets, axis=1).max()
            ),
        }
    )
    destination.parent.mkdir(parents=True, exist_ok=True)
    bpy.context.scene.frame_set(1)
    action.name = source.stem
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(
        filepath=str(destination),
        use_selection=True,
        object_types={"ARMATURE", "MESH", "EMPTY"},
        add_leaf_bones=False,
        bake_anim=True,
        bake_anim_use_all_actions=False,
        bake_anim_use_nla_strips=False,
        bake_anim_step=1.0,
        bake_anim_simplify_factor=0,
        apply_scale_options="FBX_SCALE_UNITS",
        path_mode="STRIP",
    )
    if journal:
        journal.record("clean_fbx", destination, family=family)
    if preview:
        bpy.ops.wm.save_as_mainfile(filepath=str(preview))
    return result


def main() -> None:
    """Run the cleaning procedure and persist progress per exported take."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("raw", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--take", nargs="*")
    parser.add_argument("--preview", action="store_true")
    parser.add_argument("--trace", type=Path)
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1 :])
    args.output.mkdir(parents=True, exist_ok=True)
    report = args.output / "contact-report.json"
    results = {}
    sources = sorted(args.raw.glob("*/3d_models/*.fbx"))
    for source in sources:
        if args.take and source.stem not in args.take:
            continue
        destination = args.output / clean_name(source) / f"{source.stem}.fbx"
        try:
            preview = (
                destination.with_suffix(".blend") if args.preview else None
            )
            result = clean(source, destination, preview, args.trace)
            results[source.stem] = result
            print("CLEAN", json.dumps(result), flush=True)
        except Exception as error:
            results[source.stem] = {ERROR: repr(error)}
            print("ERROR", source.stem, repr(error), flush=True)
        report.write_text(json.dumps(results, indent=2) + "\n")
    if not results or (args.take and set(args.take) != set(results)):
        raise ValueError("Missing or empty raw take selection")
    if any(ERROR in result for result in results.values()):
        raise RuntimeError("Some captures failed, see contact-report.json")


if __name__ == "__main__":
    main()
