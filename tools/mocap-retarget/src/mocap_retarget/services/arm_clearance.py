"""Constrain the arms relative to the character's legs and torso."""

from typing import Final

from numpy import abs as absolute
from numpy import array, clip, cross, einsum, maximum, sqrt, stack, tile, where
from scipy.spatial.transform import Rotation

from mocap_retarget.config.clip import FinalPose
from mocap_retarget.models.skeleton import Animation, Skeleton
from mocap_retarget.services.anatomical_legs import Points, WorldPose, facing
from mocap_retarget.services.clip_filter import continuous_quaternions
from mocap_retarget.services.geometry import (
    align_directions,
    fit_knee,
    vector_length,
)
from mocap_retarget.services.skeleton import rest_pose, short_name, world_pose
from mocap_retarget.utils.constants import (
    ARM_CLEARANCE_CHAINS,
    ARM_LOCAL_TO_WORLD,
    ARM_WORLD_TO_LOCAL,
    INPLACE_AXES,
    ROTATIONS_FIELD,
    UP_VECTOR,
    Joint,
)

EDGE_BLEND_M: Final[float] = 0.015
MIN_LEG_HEIGHT_M: Final[float] = 1e-4
HAND_SIDE_M: Final[float] = 0.220
ELBOW_SIDE_M: Final[float] = 0.245
HAND_TRUNK_DEPTH_M: Final[float] = 0.160
ELBOW_TRUNK_DEPTH_M: Final[float] = 0.120
TRUNK_FEATHER_M: Final[float] = 0.100
ELBOW_FEATHER_M: Final[float] = 0.080
ELBOW_POLE_BIAS_M: Final[float] = 0.055
HAND_HEIGHT_START_M: Final[float] = 0.020
ELBOW_HEIGHT_START_M: Final[float] = 0.025
ELBOW_HEIGHT_FEATHER_M: Final[float] = 0.170
ELBOW_FORWARD_FRACTION: Final[float] = 0.43
WRIST_REACH_MARGIN_M: Final[float] = 0.008
WRIST_REFIT_FRACTION: Final[float] = 0.85
REFIT_COUNT: Final[int] = 3
CROSSING_FEATHER_M: Final[float] = 0.15
CROSSING_BAND_M: Final[float] = 0.12
HEAD_CROSSING_FEATHER_M: Final[float] = 0.13

type Chain = tuple[Points, Points, Points]
type Indices = tuple[int, int, int]


def _smooth_gap(distance: Points) -> Points:
    """Apply a smooth positive part near a clearance boundary.

    :param distance: Signed distances still needed to meet the boundary.
    :type distance: Points
    :return: Nonnegative smooth displacement.
    :rtype: Points
    """
    positive: Points = maximum(distance, 0)
    return where(
        positive < EDGE_BLEND_M,
        positive**2 / (2 * EDGE_BLEND_M),
        positive - EDGE_BLEND_M / 2,
    )


def _leg_depth(height: Points, leg: Chain) -> Points:
    """Interpolate the knee chain's forward position at a given elevation.

    :param height: The arm point elevation in the character frame.
    :type height: Points
    :param leg: Hip, knee and ankle in the same frame.
    :type leg: Chain
    :return: Forward leg-centre positions at these elevations.
    :rtype: Points
    """
    hip, knee, ankle = leg

    def segment(top: Points, bottom: Points) -> Points:
        """Sample one segment at the requested elevation.

        :param top: Proximal end of the segment.
        :type top: Points
        :param bottom: Distal end of the segment.
        :type bottom: Points
        :return: Forward coordinate clamped to that part of the leg.
        :rtype: Points
        """
        vertical: Points = top[:, 1] - bottom[:, 1]
        fraction: Points = clip(
            (top[:, 1] - height)
            / where(
                absolute(vertical) < MIN_LEG_HEIGHT_M,
                MIN_LEG_HEIGHT_M,
                vertical,
            ),
            0,
            1,
        )
        return top[:, 2] + fraction * (bottom[:, 2] - top[:, 2])

    return where(height > knee[:, 1], segment(hip, knee), segment(knee, ankle))


def _reachable_height(hand: Points, shoulder: Points, length: float) -> None:
    """Raise a low wrist to retain its horizontal clearance at full reach.

    :param hand: Desired position to update in place.
    :type hand: Points
    :param shoulder: Position of the arm's fixed origin.
    :type shoulder: Points
    :param length: Combined upper and lower arm lengths.
    :type length: float
    :return: None.
    :rtype: None
    """
    planar: Points = hand[:, INPLACE_AXES] - shoulder[:, INPLACE_AXES]
    vertical: Points = sqrt(
        maximum(
            (length - WRIST_REACH_MARGIN_M) ** 2
            - (planar * planar).sum(axis=1),
            0,
        )
    )
    hand[:, 1] = clip(
        hand[:, 1], shoulder[:, 1] - vertical, shoulder[:, 1] + vertical
    )


def _avoid_crossing(
    arm: Chain, body: tuple[Points, Points], side: int, settings: FinalPose
) -> None:
    """Guide a reach past the torso and preserve space for a passive arm.

    :param arm: Shoulder, elbow pole and wrist target.
    :type arm: Chain
    :param body: Upper-spine and head positions in the character frame.
    :type body: tuple[Points, Points]
    :param side: Positive for the left arm, negative for the right arm.
    :type side: int
    :param settings: Arm separation during gestures across the body.
    :type settings: FinalPose
    :return: None.
    :rtype: None
    """
    _, pole, hand = arm
    chest, head = body
    side_limit: float = (
        settings.left_side_m if side > 0 else settings.right_side_m
    )
    if side_limit:
        hand[:, 0] += side * _smooth_gap(side_limit - side * hand[:, 0])
    if settings.crossing_depth_m:
        across: Points = clip(
            (CROSSING_BAND_M - side * (hand[:, 0] - chest[:, 0]))
            / CROSSING_FEATHER_M,
            0,
            1,
        )
        high: Points = clip(
            1 - absolute(hand[:, 1] - head[:, 1]) / HEAD_CROSSING_FEATHER_M,
            0,
            1,
        )
        depth: Points = chest[:, 2] + high * maximum(
            head[:, 2] - chest[:, 2], 0
        )
        hand[:, 2] += across * _smooth_gap(
            depth + settings.crossing_depth_m - hand[:, 2]
        )
        pole[:, 2] += across * _smooth_gap(
            chest[:, 2] + ELBOW_TRUNK_DEPTH_M - pole[:, 2]
        )


def _arm_targets(
    arm: Chain,
    leg: Chain,
    body: tuple[Points, Points],
    lengths: tuple[float, float],
    side: int,
    forward_weight: Points,
    settings: FinalPose,
) -> tuple[Points, Points]:
    """Solve forearm and wrist positions without extending the original bones.

    :param arm: Shoulder, elbow and wrist in the character frame.
    :type arm: Chain
    :param leg: Hip, knee and ankle on the arm's side.
    :type leg: Chain
    :param body: Upper-spine and head positions in the character frame.
    :type body: tuple[Points, Points]
    :param lengths: Upper and lower arm lengths in metres.
    :type lengths: tuple[float, float]
    :param side: Positive for the left arm, negative for the right arm.
    :type side: int
    :param forward_weight: Forward clearance amount per frame.
    :type forward_weight: Points
    :param settings: Desired clearance and action-specific arm corrections.
    :type settings: FinalPose
    :return: Corrected elbow and wrist points in the character frame.
    :rtype: tuple[Points, Points]
    """
    shoulder, pole, hand = arm
    reach: float = sum(lengths)
    chest, _ = body
    crossing_first: bool = side < 0 and settings.right_cross_body_reach
    if crossing_first:
        _avoid_crossing(arm, body, side, settings)
    low_hand: Points = clip(
        (chest[:, 1] - HAND_HEIGHT_START_M - hand[:, 1]) / TRUNK_FEATHER_M,
        0,
        1,
    )
    low_elbow: Points = clip(
        (chest[:, 1] + ELBOW_HEIGHT_START_M - pole[:, 1])
        / ELBOW_HEIGHT_FEATHER_M,
        0,
        1,
    )
    elbow_depth: Points = (
        _leg_depth(pole[:, 1], leg)
        + settings.arm_clearance_m * ELBOW_FORWARD_FRACTION
    )
    hand[:, 2] += (
        forward_weight
        * low_hand
        * _smooth_gap(
            _leg_depth(hand[:, 1], leg) + settings.arm_clearance_m - hand[:, 2]
        )
    )
    pole[:, 2] += (
        forward_weight * low_elbow * _smooth_gap(elbow_depth - pole[:, 2])
    )
    hand_side: Points = clip(
        (chest[:, 2] + HAND_TRUNK_DEPTH_M - hand[:, 2]) / TRUNK_FEATHER_M, 0, 1
    )
    elbow_side: Points = clip(
        (chest[:, 2] + ELBOW_TRUNK_DEPTH_M - pole[:, 2]) / ELBOW_FEATHER_M,
        0,
        1,
    )
    hand[:, 0] += (
        side * hand_side * _smooth_gap(HAND_SIDE_M - side * hand[:, 0])
    )
    pole[:, 0] += side * (
        elbow_side * _smooth_gap(ELBOW_SIDE_M - side * pole[:, 0])
        + ELBOW_POLE_BIAS_M * low_hand
    )
    if not crossing_first:
        _avoid_crossing(arm, body, side, settings)
    _reachable_height(hand, shoulder, reach)
    corrected_elbow, corrected_hand = fit_knee(shoulder, pole, hand, *lengths)
    for _ in range(REFIT_COUNT):
        hand[:, 2] += (
            forward_weight
            * low_hand
            * _smooth_gap(
                _leg_depth(corrected_hand[:, 1], leg)
                + settings.arm_clearance_m * WRIST_REFIT_FRACTION
                - corrected_hand[:, 2]
            )
        )
        _reachable_height(hand, shoulder, reach)
        pole[:, 2] += (
            forward_weight
            * low_elbow
            * _smooth_gap(elbow_depth - corrected_elbow[:, 2])
        )
        corrected_elbow, corrected_hand = fit_knee(
            shoulder, pole, hand, *lengths
        )
    return corrected_elbow, corrected_hand


def _apply_arm(
    motion: Animation,
    pose: WorldPose,
    basis: Points,
    chain: Indices,
    elbow: Points,
    hand: Points,
    strength: float,
) -> None:
    """Aim the bones at the solved points and retain the authored twist.

    :param motion: Animation whose arm track is updated.
    :type motion: Animation
    :param pose: World positions and rotations before arm correction.
    :type pose: WorldPose
    :param basis: One world-to-character transform per frame.
    :type basis: Points
    :param chain: Upper arm, forearm and wrist indices.
    :type chain: Indices
    :param elbow: Target elbow in the character frame.
    :type elbow: Points
    :param hand: Target wrist in the character frame.
    :type hand: Points
    :param strength: Blend weight from the original pose to the clearance pose.
    :type strength: float
    :return: None.
    :rtype: None
    """
    points, rotations = pose
    arm, forearm, wrist = chain
    target_elbow: Points = (
        einsum(ARM_LOCAL_TO_WORLD, basis, elbow) + points[:, 0]
    )
    target_wrist: Points = (
        einsum(ARM_LOCAL_TO_WORLD, basis, hand) + points[:, 0]
    )
    upper: Rotation = (
        align_directions(
            points[:, forearm] - points[:, arm], target_elbow - points[:, arm]
        )
        * rotations[arm]
    )
    lower: Rotation = (
        align_directions(
            points[:, wrist] - points[:, forearm], target_wrist - target_elbow
        )
        * rotations[forearm]
    )
    targets: tuple[Rotation, Rotation] = (
        rotations[motion.skeleton.parents[arm]].inv() * upper,
        upper.inv() * lower,
    )
    for joint, target in zip((arm, forearm), targets, strict=True):
        if strength < 1:
            source: Rotation = Rotation.from_quat(motion.rotations[:, joint])
            target = source * Rotation.from_rotvec(
                strength * (source.inv() * target).as_rotvec()
            )
        motion.rotations[:, joint] = target.as_quat()


def _correct_side(
    corrected: Animation,
    pose: WorldPose,
    basis: Points,
    local: Points,
    side: int,
    weight: Points,
    settings: FinalPose,
) -> None:
    """Resolve and update one arm against its neighbouring leg.

    :param corrected: Motion whose arm rotations are updated.
    :type corrected: Animation
    :param pose: The original world tracks.
    :type pose: WorldPose
    :param basis: Transform to the character's horizontal heading.
    :type basis: Points
    :param local: Centred joint tracks in the character frame.
    :type local: Points
    :param side: Zero for the left arm or one for the right arm.
    :type side: int
    :param weight: Forward requirement at each output frame.
    :type weight: Points
    :param settings: Arm clearance and crossing settings.
    :type settings: FinalPose
    :return: None.
    :rtype: None
    """
    strength: float = (settings.left_arm_guide, settings.right_arm_guide)[side]
    if not strength:
        return
    joints: dict[str, int] = {
        short_name(name): i for i, name in enumerate(corrected.skeleton.names)
    }
    arm_names, leg_names, sign = ARM_CLEARANCE_CHAINS[side]
    arm, elbow, hand = (joints[name] for name in arm_names)
    hip, knee, ankle = (joints[name] for name in leg_names)
    target_elbow, target_hand = _arm_targets(
        (local[:, arm], local[:, elbow].copy(), local[:, hand].copy()),
        (local[:, hip], local[:, knee], local[:, ankle]),
        (local[:, joints[Joint.SPINE2]], local[:, joints[Joint.HEAD]]),
        (
            vector_length(corrected.skeleton.offsets[elbow]),
            vector_length(corrected.skeleton.offsets[hand]),
        ),
        sign,
        weight,
        settings,
    )
    _apply_arm(
        corrected,
        pose,
        basis,
        (arm, elbow, hand),
        target_elbow,
        target_hand,
        strength,
    )


def clear_arms(
    animation: Animation,
    forward_weights: tuple[Points, Points],
    settings: FinalPose,
) -> Animation:
    """Keep the arms clear with a planted or moving leg pose as reference.

    :param animation: Motion to correct with its original ground-space path.
    :type animation: Animation
    :param forward_weights: Forward clearance strength per side and frame.
    :type forward_weights: tuple[Points, Points]
    :param settings: Desired clearance and action-specific arm corrections.
    :type settings: FinalPose
    :return: Animation with corrected arm tracks and the original lower body.
    :rtype: Animation
    """
    rig: Skeleton = animation.skeleton
    pose: WorldPose = world_pose(animation)
    points, rotations = pose
    _, rest = world_pose(rest_pose(rig))
    forward: Points = facing(rotations[0], rest[0][0])
    basis: Points = stack(
        (
            cross(array(UP_VECTOR), forward),
            tile(UP_VECTOR, (len(points), 1)),
            forward,
        ),
        axis=1,
    )
    local: Points = einsum(ARM_WORLD_TO_LOCAL, basis, points - points[:, [0]])
    corrected: Animation = animation.model_copy(
        update={ROTATIONS_FIELD: animation.rotations.copy()}
    )
    for side, weight in enumerate(forward_weights):
        _correct_side(corrected, pose, basis, local, side, weight, settings)
    return corrected.model_copy(
        update={ROTATIONS_FIELD: continuous_quaternions(corrected.rotations)}
    )
