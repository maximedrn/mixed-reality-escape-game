"""Pose a grip or fist on the original monster's finger chains."""

from typing import Literal

from numpy import array, asarray, bool_, float64
from numpy.typing import NDArray
from scipy.spatial.transform import Rotation

from mocap_retarget.config.clip import GripPose
from mocap_retarget.models.skeleton import Animation, Skeleton
from mocap_retarget.services.skeleton import short_name
from mocap_retarget.utils.constants import (
    DIGIT_POSES,
    GRIP_JOINT_NAME,
    PROP_GRIP_POSE,
    ROTATIONS_FIELD,
    SIDE_LANDMARK_PREFIXES,
    Joint,
)

type HandSide = Literal["left", "right"]  # noqa: WPS226


def grip_targets(
    rig: Skeleton, side: HandSide, pose: GripPose = PROP_GRIP_POSE
) -> dict[int, Rotation]:
    """Express the authored wrist-space curl on each bone's bind axes.

    :param rig: Original monster skeleton.
    :type rig: Skeleton
    :param side: Hand to pose.
    :type side: HandSide
    :param pose: The intended shape of the closed hand.
    :type pose: GripPose
    :return: Closed local rotations indexed by joint.
    :rtype: dict[int, Rotation]
    """
    names: tuple[str, ...] = tuple(map(short_name, rig.names))
    left: bool = side == SIDE_LANDMARK_PREFIXES[0]
    hand: str = Joint.LEFT_HAND if left else Joint.RIGHT_HAND
    mirror: int = 1 if left else -1
    axis_sign: NDArray[float64] = array([1, mirror, mirror], dtype=float64)
    closed: dict[int, Rotation] = {}
    for digit, shapes in DIGIT_POSES.items():
        wrist_from_bone: Rotation = Rotation.identity()
        for segment, bend in enumerate(shapes[pose], start=1):
            joint: int = names.index(
                GRIP_JOINT_NAME.format(hand=hand, digit=digit, segment=segment)
            )
            bind: Rotation = Rotation.from_quat(rig.rotations[joint])
            wrist_from_bone = wrist_from_bone * bind
            vector: NDArray[float64] = asarray(
                wrist_from_bone.inv().apply(axis_sign * bend), dtype=float64
            )
            closed[joint] = bind * Rotation.from_rotvec(vector, degrees=True)
    return closed


def apply_hand_grip(
    animation: Animation,
    side: HandSide,
    weights: NDArray[float64],
    *,
    pose: GripPose = PROP_GRIP_POSE,
) -> Animation:
    """Blend the selected fingers into the authored grip.

    :param animation: Motion with local finger and wrist rotations.
    :type animation: Animation
    :param side: Hand to pose.
    :type side: HandSide
    :param weights: Grip strength in [0, 1] for each frame.
    :type weights: NDArray[float64]
    :param pose: The intended shape of the closed hand.
    :type pose: GripPose
    :return: Motion with the weighted finger pose.
    :rtype: Animation
    """
    active: NDArray[bool_] = weights > 0
    if not active.any():
        return animation
    amounts: NDArray[float64] = weights[active, None]
    rotations: NDArray[float64] = animation.rotations.copy()
    for joint, target in grip_targets(animation.skeleton, side, pose).items():
        source: Rotation = Rotation.from_quat(rotations[active, joint])
        delta: NDArray[float64] = asarray(
            (source.inv() * target).as_rotvec(), dtype=float64
        )
        rotations[active, joint] = (
            source * Rotation.from_rotvec(delta * amounts)
        ).as_quat()
    return animation.model_copy(update={ROTATIONS_FIELD: rotations})
