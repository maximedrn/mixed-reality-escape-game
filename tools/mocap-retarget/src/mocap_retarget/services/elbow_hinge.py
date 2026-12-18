"""Stabilize elbow roll during a clip's opening without moving the wrist."""

from math import ceil
from typing import Final

from numpy import arange, arctan2, asarray, clip, cross, float64, stack, unwrap
from numpy.linalg import norm
from scipy.spatial.transform import Rotation

from mocap_retarget.config.clip import bone_index
from mocap_retarget.models.skeleton import Animation
from mocap_retarget.services.anatomical_legs import Points
from mocap_retarget.services.clip_filter import continuous_quaternions
from mocap_retarget.services.geometry import (
    EPSILON,
    apply_rotation,
    directions,
    vector_length,
)
from mocap_retarget.services.skeleton import rest_pose, world_pose
from mocap_retarget.utils.constants import (
    ARM_CLEARANCE_CHAINS,
    ROTATIONS_FIELD,
)

HINGE_FEATHER_S: Final[float] = 1 / 6
MIN_BEND_SINE: Final[float] = 0.1

type ArmJoints = tuple[int, int, int]


def _bend_axes(
    points: Points, joints: ArmJoints
) -> tuple[Points, Points, Points]:
    """Measure the arm's segment directions and unnormalized bend normal.

    :param points: World positions of the joints at each frame.
    :type points: Points
    :param joints: Upper arm, forearm and hand indices.
    :type joints: ArmJoints
    :return: Directions of both bones and their cross product.
    :rtype: tuple[Points, Points, Points]
    """
    arm, forearm, hand = joints
    upper: Points = directions(points[:, forearm] - points[:, arm])
    lower: Points = directions(points[:, hand] - points[:, forearm])
    return upper, lower, cross(upper, lower)


def _roll_weight(bend: Points, fps: int, until_s: float) -> Points:
    """Fade out the correction and downweight poorly defined planes.

    :param bend: Cross product of the unit bone directions.
    :type bend: Points
    :param fps: Clip sampling rate.
    :type fps: int
    :param until_s: Time where the correction reaches zero.
    :type until_s: float
    :return: One correction amount per frame.
    :rtype: Points
    """
    phase: Points = clip(
        (until_s - arange(len(bend), dtype=float64) / fps) / HINGE_FEATHER_S,
        0,
        1,
    )
    return (
        phase
        * phase
        * (3 - 2 * phase)
        * clip(norm(bend, axis=1) / MIN_BEND_SINE, 0, 1)
    )


def _roll(
    orientation: Rotation,
    axis: Points,
    reference: Points,
    hinge: Points,
    weight: Points,
) -> Rotation:
    """Twist around a bone's solved direction to align its hinge axis.

    :param orientation: Existing world orientation of the bone.
    :type orientation: Rotation
    :param axis: Direction to the bone's child.
    :type axis: Points
    :param reference: Authored hinge normal in the bone's local coordinates.
    :type reference: Points
    :param hinge: Desired world-space normal of the bend.
    :type hinge: Points
    :param weight: Fraction of the twist correction at each sample.
    :type weight: Points
    :return: World orientation with its child at the same position.
    :rtype: Rotation
    """
    current: Points = apply_rotation(orientation, reference)
    angle: Points = arctan2(
        (axis * cross(current, hinge)).sum(axis=1),
        (current * hinge).sum(axis=1),
    )
    # Unwrap from the end so the roll returns smoothly to the original pose.
    twist: Points = unwrap(angle[::-1])[::-1] * weight
    return Rotation.from_rotvec(axis * twist[:, None]) * orientation


def stabilize_elbow(motion: Animation, side: int, until_s: float) -> Animation:
    """Restore the bind bend plane where the opening elbow roll is unstable.

    :param motion: Action whose arm positions and palm pose are already set.
    :type motion: Animation
    :param side: Zero for the left arm or one for the right arm.
    :type side: int
    :param until_s: Output time where correction fades out, or zero to skip.
    :type until_s: float
    :return: Action with corrected elbow orientation and preserved hand pose.
    :rtype: Animation
    """
    if not until_s:
        return motion
    arm, forearm, hand = (
        bone_index(motion.skeleton, joint)
        for joint in ARM_CLEARANCE_CHAINS[side][0]
    )
    channels: ArmJoints = (arm, forearm, hand)
    rest, bind = world_pose(rest_pose(motion.skeleton))
    rest_hinge: Points = asarray(
        _bend_axes(rest, channels)[2][0], dtype=float64
    )
    if vector_length(rest_hinge) < EPSILON:
        return motion
    end: int = ceil(min(until_s * motion.fps, len(motion.rotations) - 1)) + 1
    points, rotations = world_pose(motion)
    upper, lower, bend = _bend_axes(points[:end], channels)
    weight: Points = _roll_weight(bend, motion.fps, until_s)
    upper_world: Rotation = _roll(
        rotations[arm][:end],
        upper,
        apply_rotation(bind[arm][0].inv(), rest_hinge),
        bend,
        weight,
    )
    lower_world: Rotation = _roll(
        rotations[forearm][:end],
        lower,
        apply_rotation(bind[forearm][0].inv(), rest_hinge),
        bend,
        weight,
    )
    corrected: Points = motion.rotations.copy()
    corrected[:end, channels] = stack(
        (
            (
                rotations[motion.skeleton.parents[arm]][:end].inv()
                * upper_world
            ).as_quat(),
            (upper_world.inv() * lower_world).as_quat(),
            (lower_world.inv() * rotations[hand][:end]).as_quat(),
        ),
        axis=1,
    )
    corrected[:, channels] = continuous_quaternions(corrected[:, channels])
    return motion.model_copy(update={ROTATIONS_FIELD: corrected})
