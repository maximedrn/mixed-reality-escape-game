"""Retarget cleaned FreeMoCap takes to the game's Mixamo monster rig.

All actions share the exact rig used in Unity. Export a skinned FBX
with all takes plus a Blender review scene.
"""

from __future__ import annotations

import argparse
import importlib
import json
import math
import sys
from pathlib import Path

import bpy
import numpy as np
from bpy_extras.anim_utils import action_ensure_channelbag_for_slot
from mathutils import Matrix, Quaternion, Vector
from numpy.typing import NDArray

from src.config.runtime import settings
from src.utils import animation as motion

clean = importlib.import_module("src.cleaning.clean")
guard = importlib.import_module("src.retargeting.body_guard")
FloatArray = NDArray[np.float64]
Pose = dict[str, Matrix]
params = settings()["retargeting"]
MIXAMO = "mixamorig:"
HIP = MIXAMO + "Hips"
SIDES = ("L", "R")
SIDE_NAMES = ("Left", "Right")
UP = Vector((0, 0, 1))
EPSILON = 1e-6
CONTACT_TOLERANCE = clean.CONTACT_TOLERANCE
MAX_FOOT_PITCH = math.radians(params["max_foot_pitch"])
INTERACTION_FAMILIES = (
    "barrel_open",
    "chest_open",
    "locker_open",
    "curtain_open",
    "bend_down",
    "look_under_table",
)
REACH_THRESHOLD = 0.45
BIMANUAL_RATIO = 0.7
MESH_TYPE = "MESH"
FOOT_WEIGHT = 0.35


# The capture's finger axes are too noisy for direct joint transfer.
# Use the median flexion and retain the monster's authored claw shape.
FINGERS = ("Index", "Middle", "Ring", "Pinky")
MAX_CURL = math.radians(params["max_curl"])
MAX_WRIST_SWING = math.radians(params["max_wrist_swing"])
MAX_HEAD_SWING = math.radians(params["max_head_swing"])
MAX_FOOT_YAW = math.radians(params["max_foot_yaw"])
MAX_LOCAL_STEP = math.radians(params["max_local_step"])
SWING_RAMP_SECONDS = params["swing_ramp_seconds"]
SWING_SMOOTH_SECONDS = params["swing_smooth_seconds"]
MIN_STANCE = params["min_stance"]
MAX_STANCE = params["max_stance"]
FORWARD = Vector((0, -1, 0))
LEFT = Vector((1, 0, 0))
ARM = "Arm"
KNEE_MARGIN = params["knee_margin"]
PLAYBACK_FPS = 48
HUNCH = math.radians(params["hunch"])


def tracked_segments() -> set[str]:
    """Collect tracked bones in the source skeleton only."""
    names = {"pelvis", "face", "spine", "neck"}
    for side in SIDES:
        names.update(
            f"{joint}.{side}"
            for joint in (
                "thigh",
                "foot",
                "heel.02",
                "upper_arm",
                "forearm",
                "palm.02",
                "shoulder",
            )
        )
        for finger in FINGERS:
            for index in ("01", "02"):
                names.add(f"f_{finger.lower()}.{index}.{side}")
    return names


def direction(bone: bpy.types.PoseBone) -> Vector:
    """Read the anatomical segment's direction, independent of bone roll."""
    return (bone.tail - bone.head).normalized()


def horizontal(value: Vector) -> Vector:
    """Project a vector onto the floor."""
    return Vector((value.x, value.y, 0))


def basis(left: Vector, forward: Vector, up: Vector) -> Matrix:
    """Make an orthogonal coordinate basis preserving measured handedness."""
    left = (left - up * left.dot(up)).normalized()
    forward = (
        forward - up * forward.dot(up) - left * forward.dot(left)
    ).normalized()
    return Matrix((left, forward, up)).transposed()


def reference_basis(rig: bpy.types.Object, rest: Pose) -> Matrix:
    """Read the monster's anatomical left and forward directions."""
    left = (
        rest[MIXAMO + "LeftUpLeg"].translation
        - rest[MIXAMO + "RightUpLeg"].translation
    )
    forward = (
        rest[MIXAMO + "LeftToeBase"].translation
        - rest[MIXAMO + "LeftFoot"].translation
    )
    return basis(horizontal(left), horizontal(forward), UP)


def source_basis(source: bpy.types.Object) -> Matrix:
    """Normalize the reference pose from the capture's hips and gaze."""
    bones = source.pose.bones
    left = bones["thigh.L"].head - bones["thigh.R"].head
    forward = direction(bones["face"])
    return basis(horizontal(left), horizontal(forward), UP)


def length_ratio(source: bpy.types.Object, rest: Pose) -> float:
    """Scale translations by the target/source median leg proportion."""
    target_lengths = []
    source_lengths = []
    for side, label in zip(SIDES, SIDE_NAMES, strict=True):
        hip, knee, ankle = [
            rest[MIXAMO + label + suffix].translation
            for suffix in ("UpLeg", "Leg", "Foot")
        ]
        target_lengths.append((hip - knee).length + (knee - ankle).length)
        source_lengths.append(sum(clean.get_lengths(source, side)))
    return float(np.mean(target_lengths) / np.mean(source_lengths))


def read_source(
    source: bpy.types.Object, reference: Matrix
) -> tuple[list[dict[str, Vector]], list[Pose], Matrix]:
    """Sample all relevant joint directions and poses at the capture rate."""
    action = source.animation_data.action
    start, end = map(round, action.frame_range)
    bpy.context.scene.frame_set(start)
    transform = reference @ source_basis(source).transposed()
    names = tracked_segments()
    directions = []
    poses = []
    for frame in range(start, end + 1):
        bpy.context.scene.frame_set(frame)
        directions.append(
            {
                name: transform @ direction(source.pose.bones[name])
                for name in names
            }
        )
        poses.append(
            {
                name: source.matrix_world @ source.pose.bones[name].matrix
                for name in names
            }
        )
    return directions, poses, transform


def limited_swing(start: Vector, end: Vector, limit: float) -> Quaternion:
    """Bound swing before the noisy source can fold a joint over itself."""
    rotation = start.rotation_difference(end)
    return Quaternion().slerp(
        rotation, min(1.0, limit / max(rotation.angle, EPSILON))
    )


def heading(pose: Pose) -> tuple[Vector, Vector]:
    """Find the horizontal body axes without using the animated head."""
    left = horizontal(
        pose[MIXAMO + "LeftUpLeg"].translation
        - pose[MIXAMO + "RightUpLeg"].translation
    ).normalized()
    return left, left.cross(UP)


def finger_rotations(
    rest: Pose, directions: dict[str, Vector], label: str, side: str
) -> dict[str, Quaternion]:
    """Rotate finger joints around the knuckle line in the hand frame."""
    prefix = MIXAMO + label + "Hand"
    bends = [
        directions[f"f_{finger.lower()}.01.{side}"].angle(
            directions[f"f_{finger.lower()}.02.{side}"], 0.0
        )
        for finger in FINGERS
    ]
    curl = min(MAX_CURL, float(np.median(bends)) * 0.35)
    across = (
        rest[prefix + "Index1"].translation
        - rest[prefix + "Pinky1"].translation
    ).normalized()
    # With the fingers pointing down, curl the left hand towards -X.
    if side == SIDES[0]:
        across.negate()
    return {
        f"{prefix}{finger}{joint}": Quaternion(across, curl * weight)
        for finger in FINGERS
        for joint, weight in (("1", 1.0), ("2", 0.65), ("3", 0.35))
    }


def forward_kinematics(
    rig: bpy.types.Object,
    rest: Pose,
    source_pose: Pose,
    directions: dict[str, Vector],
    transform: Matrix,
    ref: Matrix,
    ratio: float,
) -> Pose:
    """Transfer motion using the actual joint pivots in the bind pose.

    FBX bone tails are display axes. On this rig a thigh's local Y misses
    the knee by over 50 degrees, so all swings use child joint positions.
    """
    left = horizontal(
        transform
        @ (
            source_pose["thigh.L"].translation
            - source_pose["thigh.R"].translation
        )
    ).normalized()
    yaw = (basis(left, left.cross(UP), UP) @ ref.transposed()).to_quaternion()
    up = directions["spine"]
    tilt = limited_swing(UP, up, math.radians(88))
    shoulders = directions["shoulder.L"] - directions["shoulder.R"]
    chest_left = (shoulders - up * shoulders.dot(up)).normalized()
    twist = limited_swing(tilt @ left, chest_left, math.radians(50))
    # Keep a heavy stoop at rest and taper the added bend near a deep bow.
    hunch = HUNCH * max(0.0, 1.0 - tilt.angle / math.radians(90))
    chest = twist @ tilt @ yaw @ Quaternion(LEFT, hunch)
    pelvis = Quaternion().slerp(tilt, 0.24) @ yaw
    neck = (
        limited_swing(chest @ UP, directions["neck"], math.radians(25)) @ chest
    )
    head = (
        limited_swing(neck @ FORWARD, directions["face"], MAX_HEAD_SWING)
        @ neck
    )
    rotations = {
        HIP: pelvis,
        MIXAMO + "Spine": pelvis.slerp(chest, 0.55),
        MIXAMO + "Spine1": pelvis.slerp(chest, 0.85),
        MIXAMO + "Spine2": chest,
        MIXAMO + "Neck": neck,
        MIXAMO + "Head": head,
    }
    fingers = {}
    for side, label in zip(SIDES, SIDE_NAMES, strict=True):
        prefix = MIXAMO + label
        fingers.update(finger_rotations(rest, directions, label, side))
        previous = chest
        for joint, child, segment, limit in (
            ("Arm", "ForeArm", "upper_arm", math.radians(142)),
            ("ForeArm", "Hand", "forearm", math.radians(125)),
            ("Hand", "HandMiddle1", "palm.02", MAX_WRIST_SWING),
        ):
            vector = (
                rest[prefix + child].translation
                - rest[prefix + joint].translation
            )
            wanted = directions[f"{segment}.{side}"].copy()
            if joint == ARM:
                outward = chest @ LEFT if side == SIDES[0] else chest @ -LEFT
                wanted += outward * max(0, 0.22 - wanted.dot(outward))
            swing = limited_swing(previous @ vector, wanted, limit)
            previous = swing @ previous
            rotations[prefix + joint] = previous

    root = transform @ source_pose["pelvis"].translation * ratio
    root += horizontal(rest[HIP].translation)
    pose = {}
    for bone in rig.data.bones:
        name = bone.name
        if bone.parent is None:
            location = root
            rotation = pelvis
        else:
            parent = bone.parent.name
            location = pose[parent] @ (
                rest[parent].inverted() @ rest[name].translation
            )
            rotation = rotations.get(name, rotations[parent])
            if name in fingers:
                rotation = rotation @ fingers[name]
        rotations[name] = rotation
        pose[name] = Matrix.LocRotScale(
            location,
            rotation @ rest[name].to_quaternion(),
            rest[name].to_scale(),
        )
    return pose


def foot_markers(
    rig: bpy.types.Object, rest: Pose, mesh: bpy.types.Object
) -> dict[str, list[Vector]]:
    """Derive sole contact points from the actual skinned monster geometry."""
    markers = {}
    for label in SIDE_NAMES:
        foot = MIXAMO + label + "Foot"
        toe = MIXAMO + label + "ToeBase"
        groups = {g.index for g in mesh.vertex_groups if g.name in (foot, toe)}
        vertices = np.asarray(
            [
                tuple(mesh.matrix_world @ vertex.co)
                for vertex in mesh.data.vertices
                if sum(g.weight for g in vertex.groups if g.group in groups)
                > FOOT_WEIGHT
            ]
        )
        if not len(vertices):
            raise RuntimeError(f"Missing skinned foot vertices: {label}")
        forward = np.asarray(
            horizontal(
                rest[toe].translation - rest[foot].translation
            ).normalized()
        )
        # Partition by longitudinal position first. The lowest vertices of
        # the clawed foot can all belong to a single toe.
        projection = vertices @ forward
        heel = vertices[projection <= np.percentile(projection, 25)]
        tip = vertices[projection >= np.percentile(projection, 75)]

        points = []
        for values in (tip, heel):
            low = values[values[:, 2] <= np.percentile(values[:, 2], 15)]
            value = np.median(low, axis=0)
            value[2] = vertices[:, 2].min()
            points.append(rest[foot].inverted() @ Vector(value))
        markers[label] = points
    return markers


def sole_basis(forward: Vector) -> Matrix:
    """Use a world-up foot basis independent of the knee's axial rotation."""
    forward = forward.normalized()
    side = UP.cross(forward).normalized()
    normal = forward.cross(side).normalized()
    return Matrix((forward, side, normal)).transposed()


def corrected_feet(
    poses: list[Pose],
    rest: Pose,
    source: bpy.types.Object,
    source_poses: list[Pose],
    transform: Matrix,
    static: bool,
    contacts: np.ndarray,
    ratio: float,
) -> list[list[Matrix]]:
    """Orient the monster soles from tracked toe/heel directions and floor."""
    result = []
    for index, (side, label) in enumerate(zip(SIDES, SIDE_NAMES, strict=True)):
        name = MIXAMO + label + "Foot"
        rest_direction = horizontal(
            rest[MIXAMO + label + "ToeBase"].translation
            - rest[name].translation
        )
        rest_basis = sole_basis(rest_direction)
        source_foot = f"foot.{side}"
        heel = f"heel.02.{side}"
        foot_length = source.data.bones[source_foot].length
        heel_length = source.data.bones[heel].length
        directions = []
        for pose in source_poses:
            toe = pose[source_foot] @ Vector((0, foot_length, 0))
            back = pose[heel] @ Vector((0, heel_length, 0))
            directions.append(transform @ (toe - back))
        side_sign = 1 if side == SIDES[0] else -1
        headings = [heading(p) for p in poses]
        if static:
            headings = [headings[len(poses) // 2]] * len(poses)
        matrices = []
        lift_weights = np.zeros(len(poses))
        for start, end in clean.runs(~contacts[:, index]):
            samples = np.arange(start, end)
            # Ease in and out of swing, including short corrective steps.
            lift_weights[start:end] = np.minimum(
                1.0, np.minimum(samples - start + 1, end - samples) / 5.0
            )
        for frame, (pose, wanted) in enumerate(
            zip(poses, directions, strict=True)
        ):
            left, ahead = headings[frame]
            source_pose = source_poses[frame]
            offset = (
                transform
                @ (
                    source_pose[source_foot].translation
                    - source_pose["pelvis"].translation
                )
                * ratio
            )
            width = max(
                MIN_STANCE / 2,
                min(MAX_STANCE / 2, offset.dot(left) * side_sign),
            )
            location = pose[HIP].translation + ahead * offset.dot(ahead)
            location += left * (side_sign * width)
            planar = horizontal(wanted)
            # Bound toe-out relative to the pelvis. The captured heel
            # frequently points sideways even during a stationary pose.
            yaw = math.atan2(planar.dot(left), planar.dot(ahead))
            yaw = max(-MAX_FOOT_YAW, min(MAX_FOOT_YAW, yaw * 0.4))
            pitch = math.atan2(wanted.z, planar.length)
            pitch = max(-MAX_FOOT_PITCH, min(MAX_FOOT_PITCH, pitch))
            pitch *= lift_weights[frame]
            forward = Quaternion(UP, yaw) @ ahead
            forward = forward * math.cos(pitch) + UP * math.sin(pitch)
            rotation = (
                sole_basis(forward) @ rest_basis.transposed()
            ).to_quaternion()
            matrices.append(
                Matrix.LocRotScale(
                    location,
                    rotation @ rest[name].to_quaternion(),
                    rest[name].to_scale(),
                )
            )
        # A planted sole has one position and one orientation. Blend the
        # adjacent swing into the fixed rotation before solving the knees.
        blend = 5
        for first, last in clean.runs(contacts[:, index]):
            anchor = matrices[(first + last) // 2].to_quaternion()
            for frame in range(
                max(0, first - blend), min(len(poses), last + blend)
            ):
                distance = max(first - frame, frame - last + 1, 0)
                if distance and contacts[frame, index]:
                    continue
                old = matrices[frame]
                rotation = anchor.slerp(old.to_quaternion(), distance / blend)
                matrices[frame] = Matrix.LocRotScale(
                    old.translation, rotation, old.to_scale()
                )
        result.append(matrices)
    return result


def contact_targets(
    poses: list[Pose],
    local_markers: dict[str, list[Vector]],
    source_poses: list[Pose],
    orientations: list[list[Matrix]],
    contacts: np.ndarray,
    ratio: float,
    static: bool,
    fps: float,
) -> tuple[FloatArray, list[list[Matrix]]]:
    """Reapply the capture timing to the monster foot contacts."""
    count = len(poses)
    ankles = np.empty((count, 2, 3))
    foot_matrices = []
    blend_frames = max(1, round(fps * clean.CONTACT_BLEND_SECONDS))
    for i, label in enumerate(SIDE_NAMES):
        foot = orientations[i]
        original = np.asarray([matrix.translation for matrix in foot])
        offsets = np.asarray(
            [
                [matrix.to_3x3() @ marker for marker in local_markers[label]]
                for matrix in foot
            ]
        )
        positions = original[:, None, :] + offsets
        target = original.copy()
        side = SIDES[i]
        # The corrected source ankle moves upward when the foot swings.
        z = np.asarray([p[f"foot.{side}"].translation.z for p in source_poses])
        baseline = (
            np.median(z[contacts[:, i]]) if contacts[:, i].any() else z.min()
        )
        lift = np.maximum(0, (z - baseline) * ratio)
        lift = clean.ensure_swing_clearance(
            np.column_stack((lift, lift)),
            np.column_stack((contacts[:, i], contacts[:, i])),
            fps,
        )[:, 0]
        # A noisy ankle may move by a decimetre on the first frame of a
        # step. Ease its height down to zero on both contact boundaries.
        ramp = fps * SWING_RAMP_SECONDS
        lift = clean.smooth(lift[:, None], fps * SWING_SMOOTH_SECONDS)[:, 0]
        for start, end in clean.runs(~contacts[:, i]):
            samples = np.arange(start, end)
            distance = np.full(end - start, ramp)
            if start:
                distance = np.minimum(distance, samples - start + 1)
            if end < count:
                distance = np.minimum(distance, end - samples)
            weight = distance / ramp
            lift[start:end] *= weight * weight * (3 - 2 * weight)
        target[:, 2] = np.where(contacts[:, i], 0, lift) - offsets[
            :, :, 2
        ].min(axis=1)
        if static:
            target[:, :2] = np.median(original[:, :2], axis=0)
        else:
            adjustment = np.zeros((count, 2))
            for start, end in clean.runs(contacts[:, i]):
                pivot = int(
                    np.argmin(np.median(positions[start:end, :, 2], axis=0))
                )
                anchor = np.median(positions[start:end, pivot, :2], axis=0)
                delta = (
                    anchor
                    - offsets[start:end, pivot, :2]
                    - original[start:end, :2]
                )
                adjustment[start:end] = delta
                for distance in range(1, blend_frames + 1):
                    weight = 1 - distance / (blend_frames + 1)
                    weight = weight * weight * (3 - 2 * weight)
                    for frame, edge in (
                        (start - distance, delta[0]),
                        (end - 1 + distance, delta[-1]),
                    ):
                        if 0 <= frame < count and not contacts[frame, i]:
                            adjustment[frame] += edge * weight
            target[:, :2] += adjustment
        ankles[:, i] = target
        foot_matrices.append(foot)
    if not static:
        # Separate the free foot only, so a changing pelvic heading cannot
        # push the support foot sideways during a long stride.
        for frame, pose in enumerate(poses):
            left = np.asarray(heading(pose)[0])
            separation = np.dot(ankles[frame, 0] - ankles[frame, 1], left)
            missing = max(0, MIN_STANCE / 2 - separation)
            if not contacts[frame, 0]:
                ankles[frame, 0] += left * missing
            elif not contacts[frame, 1]:
                ankles[frame, 1] -= left * missing
    return ankles, foot_matrices


def leg_aliases(pose: Pose) -> Pose:
    """Match the source cleaner's generic analytic solver to the monster."""
    result = {}
    for side, label in zip(SIDES, SIDE_NAMES, strict=True):
        for key, suffix in (
            ("thigh", "UpLeg"),
            ("shin", "Leg"),
            ("foot", "Foot"),
        ):
            result[f"{key}.{side}"] = pose[MIXAMO + label + suffix]
    return result


def solve_knee(
    rest: Pose,
    output: Pose,
    label: str,
    target: Vector,
    lengths: tuple[float, float],
) -> Vector:
    """Keep the knee in front of the hip-ankle line even near extension."""
    left, ahead = heading(output)
    prefix = MIXAMO + label
    thigh, shin, foot = (prefix + name for name in ("UpLeg", "Leg", "Foot"))
    hip = output[thigh].translation
    axis = (target - hip).normalized()
    outward = left if label == SIDE_NAMES[0] else -left
    pole = ahead + outward * 0.18
    pole = (pole - axis * pole.dot(axis)).normalized()
    upper, lower = lengths
    distance = min((target - hip).length, upper + lower - clean.REACH_MARGIN)
    distance = max(distance, abs(upper - lower) + clean.REACH_MARGIN)
    along = (upper**2 - lower**2 + distance**2) / (2 * distance)
    knee = hip + axis * along + pole * math.sqrt(max(0, upper**2 - along**2))
    ankle = hip + axis * distance
    yaw = Quaternion(UP, math.atan2(left.y, left.x))
    for joint, child, start, end in (
        (thigh, shin, hip, knee),
        (shin, foot, knee, ankle),
    ):
        bind = rest[child].translation - rest[joint].translation
        swing = (yaw @ bind).rotation_difference(end - start)
        output[joint] = Matrix.LocRotScale(
            start,
            swing @ yaw @ rest[joint].to_quaternion(),
            rest[joint].to_scale(),
        )
    return ankle


def ground_poses(
    poses: list[Pose],
    rest: Pose,
    targets: FloatArray,
    feet: list[list[Matrix]],
    fps: float,
) -> list[Pose]:
    """Use the same two-bone contact solve on the monster's real lengths."""
    aliases = leg_aliases(rest)
    lengths = []
    for side in SIDES:
        hip, knee, ankle = [
            aliases[f"{n}.{side}"].translation
            for n in ("thigh", "shin", "foot")
        ]
        lengths.append(((knee - hip).length, (ankle - knee).length))
    # Keep a little flexion in both knees. At full extension a millimetre
    # of mocap noise can cause a large angular change in the shin.
    reachable = [(a, b - KNEE_MARGIN) for a, b in lengths]
    offsets = clean.smooth(
        np.asarray(
            [
                clean.fit_pelvis(leg_aliases(pose), goal, reachable)
                for pose, goal in zip(poses, targets, strict=True)
            ]
        ),
        max(0.5, fps * clean.SMOOTH_SIGMA_SECONDS),
    )
    corrected = []
    for frame, pose in enumerate(poses):
        delta = Vector(offsets[frame])
        shifted = leg_aliases(
            {n: Matrix.Translation(delta) @ m for n, m in pose.items()}
        )
        delta += clean.fit_pelvis(shifted, targets[frame], reachable)
        output = {n: Matrix.Translation(delta) @ m for n, m in pose.items()}
        for i, label in enumerate(SIDE_NAMES):
            ankle = solve_knee(
                rest, output, label, Vector(targets[frame, i]), lengths[i]
            )
            foot_name = MIXAMO + label + "Foot"
            toe_name = MIXAMO + label + "ToeBase"
            foot = feet[i][frame].copy()
            foot.translation = ankle
            output[toe_name] = (
                foot @ output[foot_name].inverted() @ output[toe_name]
            )
            output[foot_name] = foot
        corrected.append(output)
    return corrected


def protect_hands(
    rig: bpy.types.Object,
    action: bpy.types.Action,
    fps: float,
    journal: object | None,
) -> dict:
    """Resolve collisions on the evaluated action after local smoothing."""
    poses = []
    for frame in range(1, round(action.frame_range[1]) + 1):
        bpy.context.scene.frame_set(frame)
        poses.append(
            {b.name: rig.matrix_world @ b.matrix for b in rig.pose.bones}
        )
    if journal:
        journal.poses("smoothed", poses, fps=fps)
    result = {}
    bag = action_ensure_channelbag_for_slot(action, action.slots[0])
    inverse = rig.matrix_world.inverted()
    for side in SIDE_NAMES:
        result[side] = guard.solve(poses, side, fps)
        joint = MIXAMO + side + ARM
        parent = rig.data.bones[joint].parent.name
        rotations = clean.continuous_quaternions(
            np.asarray(
                [
                    clean.local_transform(
                        rig, joint, inverse @ p[joint], inverse @ p[parent]
                    )[3:7]
                    for p in poses
                ]
            )
        )
        path = f'pose.bones["{joint}"].rotation_quaternion'
        for curve in bag.fcurves:
            if curve.data_path == path:
                clean.write_curve(curve, rotations[:, curve.array_index])
    if journal:
        journal.poses(
            "guarded",
            poses,
            padding_m=guard.PADDING,
            solver=clean.history.digest(Path(guard.__file__)),
        )
    return result


def smooth_rotations(rotations: FloatArray) -> FloatArray:
    """Reject short tracking flips on either side of an arm key."""
    filtered = clean.smooth(rotations, 1.65)
    result = clean.continuous_quaternions(filtered)
    for samples in (result, result[::-1]):
        previous = Quaternion(samples[0])
        for i in range(1, len(samples)):
            current = Quaternion(samples[i])
            delta = previous.rotation_difference(current).angle
            if delta > MAX_LOCAL_STEP:
                current = previous.slerp(current, MAX_LOCAL_STEP / delta)
                samples[i] = current
            previous = current
    return result


def action_for(
    rig: bpy.types.Object, take: str, poses: list[Pose]
) -> bpy.types.Action:
    """Bake every target bone into one named Action on the original rig."""
    action = bpy.data.actions.new(take)
    action.use_fake_user = True
    slot = action.slots.new(id_type="OBJECT", name=rig.name)
    bag = action_ensure_channelbag_for_slot(action, slot)
    inverse = rig.matrix_world.inverted()
    for bone in rig.data.bones:
        name = bone.name
        values = []
        for pose in poses:
            parent = inverse @ pose[bone.parent.name] if bone.parent else None
            values.append(
                clean.local_transform(rig, name, inverse @ pose[name], parent)
            )
        channels = np.asarray(values)
        channels[:, 3:7] = clean.continuous_quaternions(channels[:, 3:7])
        if name.endswith(("Arm", "Hand", "Head", "Neck")):
            channels[:, 3:7] = smooth_rotations(channels[:, 3:7])
        for prop, start, end in (
            ("location", 0, 3),
            ("rotation_quaternion", 3, 7),
            ("scale", 7, 10),
        ):
            for index in range(end - start):
                curve = bag.fcurves.new(
                    data_path=f'pose.bones["{name}"].{prop}', index=index
                )
                clean.write_curve(curve, channels[:, start + index])
    return action


def hand_contact_candidates(poses: list[Pose], family: str) -> list[dict]:
    """Estimate reach windows; the capture does not contain prop contacts."""
    if not family.startswith(INTERACTION_FAMILIES):
        return []
    values = {}
    count = len(poses)
    initial_count = max(1, count // 10)
    for side in SIDES:
        wrist = np.asarray(
            [
                pose[MIXAMO + label + "Hand"].translation
                - pose[HIP].translation
                for pose in poses
                for label in (SIDE_NAMES[SIDES.index(side)],)
            ]
        )
        displacement = np.linalg.norm(
            wrist - np.median(wrist[:initial_count], axis=0), axis=1
        )
        values[side] = displacement
    if family.endswith("_left"):
        selected = ["L"]
    elif family.endswith("_right"):
        selected = ["R"]
    else:
        maximum = max(float(v.max()) for v in values.values())
        selected = [
            side
            for side, v in values.items()
            if v.max() >= BIMANUAL_RATIO * maximum
        ]
    result = []
    for side in selected:
        excursion = values[side]
        peak = int(np.argmax(excursion))
        threshold = REACH_THRESHOLD * excursion[peak]
        span = next(
            (
                (start, end)
                for start, end in clean.runs(excursion >= threshold)
                if start <= peak < end
            ),
            (peak, peak + 1),
        )
        result.append(
            {
                "hand": side,
                "start_frame": int(span[0]),
                "end_frame": int(span[1]),
                "source": "estimated wrist excursion; review against object",
            }
        )
    return result


def check_contact(
    poses: list[Pose],
    local_markers: dict[str, list[Vector]],
    contacts: np.ndarray,
    static: bool,
) -> dict:
    """Measure the target rig's own sole, independently of the source rig."""
    points = np.asarray(
        [
            [
                [
                    pose[MIXAMO + label + "Foot"] @ marker
                    for marker in local_markers[label]
                ]
                for label in SIDE_NAMES
            ]
            for pose in poses
        ]
    )
    heights = points[..., 2].min(axis=2)
    result = {
        "max_support_height_m": float(np.abs(heights[contacts]).max()),
        "max_penetration_m": float(max(0, -heights.min())),
        "unsupported_frames": int(
            np.count_nonzero(
                np.min(np.abs(heights), axis=1) > CONTACT_TOLERANCE
            )
        ),
    }
    if static:
        result["max_static_drift_m"] = float(
            np.linalg.norm(points - points[0], axis=3).max()
        )
    return result


def activate(rig: bpy.types.Object, action: bpy.types.Action) -> None:
    """Select an action without mutating its keys."""
    rig.animation_data_create()
    rig.animation_data.action = action
    rig.animation_data.action_slot = action.slots[0]


def run_take(
    rig: bpy.types.Object,
    rest: Pose,
    reference: Matrix,
    local_markers: dict[str, list[Vector]],
    source_path: Path,
    record: dict,
    journal: object | None,
) -> tuple[bpy.types.Action, dict]:
    """Import one cleaned take, retarget, enforce contact, then export."""
    existing_objects = set(bpy.data.objects)
    existing_actions = set(bpy.data.actions)
    bpy.ops.import_scene.fbx(
        filepath=str(source_path), use_image_search=False, anim_offset=0
    )
    imported = [
        obj for obj in bpy.context.scene.objects if obj not in existing_objects
    ]
    source = next(obj for obj in imported if obj.type == clean.ARMATURE)
    ratio = length_ratio(source, rest)
    directions, source_poses, transform = read_source(source, reference)
    count = len(source_poses)
    contacts = np.zeros((count, 2), dtype=bool)
    for index, side in enumerate(SIDES):
        for start, end in record["contact_intervals"][side]:
            contacts[start:end, index] = True
    if not contacts.any(axis=1).all():
        raise ValueError(f"Contact sample count mismatch: {source_path}")
    poses = [
        forward_kinematics(
            rig, rest, source_pose, direction_map, transform, reference, ratio
        )
        for source_pose, direction_map in zip(
            source_poses, directions, strict=True
        )
    ]
    if journal:
        journal.poses(
            "retarget",
            poses,
            scale=ratio,
            basis=[list(row) for row in transform],
            max_hunch_deg=math.degrees(HUNCH),
            tool=clean.history.digest(Path(__file__)),
        )
    roots = np.asarray([pose[HIP].translation for pose in poses])
    filtered = clean.smooth(roots, record["fps"] * SWING_SMOOTH_SECONDS)
    for pose, shift in zip(poses, filtered - roots, strict=True):
        for matrix in pose.values():
            matrix.translation += Vector(shift)
    orientations = corrected_feet(
        poses,
        rest,
        source,
        source_poses,
        transform,
        record["static"],
        contacts,
        ratio,
    )
    targets, feet = contact_targets(
        poses,
        local_markers,
        source_poses,
        orientations,
        contacts,
        ratio,
        record["static"],
        record["fps"],
    )
    poses = ground_poses(poses, rest, targets, feet, record["fps"])
    if journal:
        journal.poses("grounded", poses, fps=record["fps"])
    metrics = check_contact(poses, local_markers, contacts, record["static"])
    for obj in imported:
        bpy.data.objects.remove(obj, do_unlink=True)
    for action in list(bpy.data.actions):
        if action not in existing_actions:
            bpy.data.actions.remove(action)
    take = record["take"]
    action = action_for(rig, take, poses)
    activate(rig, action)
    metrics["hand_guard"] = protect_hands(rig, action, PLAYBACK_FPS, journal)
    bpy.context.scene.frame_start = 1
    bpy.context.scene.frame_end = count
    bpy.context.scene.render.fps = round(record["fps"])
    bpy.context.scene.frame_set(1)
    metrics.update(
        {
            "take": take,
            "frames": count,
            "capture_fps": record["fps"],
            "playback_fps": PLAYBACK_FPS,
            "playback_ratio": PLAYBACK_FPS / record["fps"],
            "scale_ratio": ratio,
            "coordinate_reflection": bool(transform.determinant() < 0),
            "static": record["static"],
            "contact_intervals": record["contact_intervals"],
            "hand_contact_candidates": hand_contact_candidates(
                poses, record["family"]
            ),
        }
    )
    return action, metrics


def main() -> None:
    """Retarget every selected cleaned take and save the review library."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("corrected", type=Path)
    parser.add_argument("target", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--take", nargs="*")
    parser.add_argument("--trace", type=Path)
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1 :])
    args.output.mkdir(parents=True, exist_ok=True)
    records = json.loads((args.corrected / "contact-report.json").read_text())
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(args.target), use_image_search=False)
    rig = next(
        obj for obj in bpy.context.scene.objects if obj.type == clean.ARMATURE
    )
    meshes = [
        obj for obj in bpy.context.scene.objects if obj.type == MESH_TYPE
    ]
    mesh = max(meshes, key=lambda obj: len(obj.data.vertices))
    rig.animation_data_clear()
    for action in list(bpy.data.actions):
        bpy.data.actions.remove(action)
    rest = {
        bone.name: rig.matrix_world @ bone.matrix_local
        for bone in rig.data.bones
    }
    reference = reference_basis(rig, rest)
    local_markers = foot_markers(rig, rest, mesh)
    for obj in meshes:
        obj.hide_viewport = True
    results = {}
    for take in sorted(records):
        if args.take and take not in args.take:
            continue
        record = records[take]
        source = args.corrected / record["family"] / f"{take}.fbx"
        journal = (
            clean.history.History(args.trace, take) if args.trace else None
        )
        if journal:
            # Keep the cleaned prefix when only the rig settings changed.
            end = next(
                i
                for i, entry in enumerate(journal.entries)
                if entry["stage"] == motion.CLEAN_STAGE
            )
            del journal.entries[end + 1 :]
            if journal.entries[-1]["sha256"] != clean.history.digest(source):
                raise ValueError(f"Cleaned file and journal disagree: {take}")
            journal.record("bind", args.target)
        try:
            _, result = run_take(
                rig,
                rest,
                reference,
                local_markers,
                source,
                record,
                journal,
            )
            results[take] = result
            print("RETARGETED", json.dumps(result), flush=True)
        except Exception as error:
            results[take] = {"error": repr(error)}
            print("ERROR", take, repr(error), flush=True)
            raise
        finally:
            (args.output / "retarget-report.json").write_text(
                json.dumps(results, indent=2) + "\n"
            )
    for obj in meshes:
        obj.hide_viewport = False
    # The full set of actions remains available in the Action Editor.
    review = bpy.data.actions.get("idle_1") or next(iter(bpy.data.actions))
    activate(rig, review)
    bpy.context.scene.render.fps = PLAYBACK_FPS
    bpy.context.scene.frame_start = 1
    bpy.context.scene.frame_end = round(review.frame_range[1])
    bpy.context.scene.frame_set(1)
    exporter = importlib.import_module("src.retargeting.library")
    exporter.export_library(args.output)
    controls = importlib.import_module("src.rigging.limbs")
    controls.add_controls(args.output.resolve())


if __name__ == "__main__":
    main()
