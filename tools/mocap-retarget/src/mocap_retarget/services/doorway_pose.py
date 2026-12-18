"""Fit the doorway silhouette and pin each supporting foot during the steps."""

from typing import Final

from numpy import (
    arange,
    array,
    broadcast_to,
    clip,
    column_stack,
    interp,
    median,
    pi,
    sin,
)
from numpy.linalg import norm
from scipy.spatial.transform import Rotation

from mocap_retarget.config.clip import bone_index
from mocap_retarget.config.doorway import DoorwayProfile, FramePair
from mocap_retarget.models.skeleton import Animation, Skeleton
from mocap_retarget.services.anatomical_legs import (
    Points,
    WorldPose,
    fitted_leg,
)
from mocap_retarget.services.clip_filter import continuous_quaternions
from mocap_retarget.services.doorway_timing import (
    DoorwayTimeline,
    measured_progress,
)
from mocap_retarget.services.skeleton import rest_pose, world_pose
from mocap_retarget.services.sole import SolePair
from mocap_retarget.utils.constants import (
    DOORWAY_AXIS_PITCH,
    DOORWAY_AXIS_YAW,
    LEGS,
    XYZ_EULER,
)
from mocap_retarget.utils.messages import DOORWAY_UNREACHABLE

BACK_SHIFT_M: Final[float] = -0.040
SIDE_SHIFT_M: Final[float] = -0.025
WALK_BOB_M: Final[float] = 0.010
STILL_CAPTURE_WEIGHT: Final[float] = 0.35
SOLE_CLEARANCE_M: Final[float] = 0.0004
ANKLE_SOLVE_TOLERANCE_M: Final[float] = 1e-5
SWING_PITCH_DEG: Final[float] = 7
SWING_TOE_IN_DEG: Final[float] = 2
SWING_SIDE_M: Final[float] = 0.015
FOOT_BASE_YAW_DEG: Final[tuple[float, float]] = (6, -7)
FOOT_START_Z_M: Final[tuple[float, float]] = (0.058, -0.065)
STEP_LENGTH_M: Final[tuple[float, float]] = (0.44, 0.46)
QUATERNION_SIZE: Final[int] = 4


def doorway_root(
    forward: Points, timeline: DoorwayTimeline, profile: DoorwayProfile
) -> Points:
    """Use measured pelvis travel and maintain the configured crouch height.

    :param forward: Source pelvis position on the forward axis.
    :type forward: Points
    :param timeline: Shared clocks and pose weights.
    :type timeline: DoorwayTimeline
    :param profile: Pelvis heights and root travel parameters.
    :type profile: DoorwayProfile
    :return: World pelvis translations.
    :rtype: Points
    """
    standing, crouching, recovered = profile.hip_heights_m
    phase: Points = 2 * pi * timeline.phase
    return column_stack(
        (
            SIDE_SHIFT_M * timeline.crouch * sin(phase) * timeline.moving,
            standing
            + (crouching - standing) * timeline.crouch
            + (recovered - standing) * timeline.recovery
            + WALK_BOB_M * sin(2 * phase) * timeline.moving,
            BACK_SHIFT_M * timeline.crouch
            + profile.root_advance_m
            * measured_progress(
                forward,
                timeline.walk_clock + profile.root_advance_lead_frames,
                profile.root_advance_source_frames,
            ),
        )
    )


def doorway_rotations(
    guide: Animation, timeline: DoorwayTimeline, profile: DoorwayProfile
) -> Points:
    """Apply correction poses with bounded movement from the original capture.

    :param guide: Full measured, smoothed orientation track.
    :type guide: Animation
    :param timeline: Source sampling times and posture weights.
    :type timeline: DoorwayTimeline
    :param profile: Local standing, lowered and swing angle targets.
    :type profile: DoorwayProfile
    :return: Local joint orientations with legs still in bind pose.
    :rtype: Points
    """
    rig: Skeleton = guide.skeleton
    bind: Points = broadcast_to(rig.rotations, guide.rotations.shape)
    observed: Points = (
        (
            Rotation.from_quat(bind.reshape(-1, QUATERNION_SIZE)).inv()
            * Rotation.from_quat(guide.rotations.reshape(-1, QUATERNION_SIZE))
        )
        .as_euler(XYZ_EULER, degrees=True)
        .reshape(len(guide.rotations), len(rig.names), -1)
    )
    rotations: Points = broadcast_to(
        rig.rotations, (len(timeline.sources), *rig.rotations.shape)
    ).copy()
    swing: Points = sin(2 * pi * timeline.phase) * timeline.moving
    capture_weight: Points = timeline.moving + STILL_CAPTURE_WEIGHT * (
        1 - timeline.moving
    )
    for name, rule in profile.joints.items():
        joint: int = bone_index(rig, name)
        stand: Points = array(rule.standing_deg)
        angles: Points = stand[None] + timeline.crouch[:, None] * (
            array(rule.crouching_deg) - stand
        )
        angles += swing[:, None] * array(rule.swing_deg)
        for axis, allowance in enumerate(rule.capture_deg):
            value: Points = observed[:, joint, axis]
            correction: Points = clip(
                value - median(value), -abs(allowance), abs(allowance)
            )
            angles[:, axis] += capture_weight * interp(
                timeline.sources, arange(len(value)), correction
            )
        rotations[:, joint] = (
            Rotation.from_quat(rig.rotations[joint])
            * Rotation.from_euler(XYZ_EULER, angles, degrees=True)
        ).as_quat()
    return rotations


def _step_target(
    side: int,
    forward: Points,
    clock: Points,
    sole: Points,
    bind: Rotation,
    profile: DoorwayProfile,
) -> tuple[Points, Rotation]:
    """Compute an ankle arc between two flat, rigid sole poses.

    :param side: Zero for left or one for right.
    :type side: int
    :param forward: Source ankle position on the forward axis.
    :type forward: Points
    :param clock: Source times for walking, frozen during recovery.
    :type clock: Points
    :param sole: Mesh sole samples local to the foot.
    :type sole: Points
    :param bind: Authored world foot orientation.
    :type bind: Rotation
    :param profile: Stance dimensions, foot clearance and swing windows.
    :type profile: DoorwayProfile
    :return: World ankle positions and orientations.
    :rtype: tuple[Points, Rotation]
    """
    span: FramePair = profile.swing_source_frames[side]
    start, end = span
    progress: Points = measured_progress(forward, clock, span)
    ratio: Points = clip((clock - start) / (end - start), 0, 1)
    lift: Points = sin(pi * ratio) ** 2
    yaw: Points = FOOT_BASE_YAW_DEG[side] - SWING_TOE_IN_DEG * progress
    pitch: Points = SWING_PITCH_DEG * sin(2 * pi * ratio) * lift
    orientation: Rotation = (
        Rotation.from_euler(DOORWAY_AXIS_YAW, yaw[:, None], degrees=True)
        * Rotation.from_euler(DOORWAY_AXIS_PITCH, pitch[:, None], degrees=True)
        * bind
    )
    sole_low: Points = (orientation.as_matrix() @ sole.T)[:, 1, :].min(axis=1)
    goal: Points = column_stack(
        (
            (1 - 2 * side)
            * (profile.stance_width_m / 2 + SWING_SIDE_M * lift),
            -sole_low + SOLE_CLEARANCE_M + profile.foot_lift_m[side] * lift,
            FOOT_START_Z_M[side] + STEP_LENGTH_M[side] * progress,
        )
    )
    return goal, orientation


def _solve_step(
    animation: Animation,
    pose: WorldPose,
    neutral: WorldPose,
    chain: tuple[int, int, int],
    goal: Points,
    angle: Points,
) -> None:
    """Apply one two-bone solve with the configured outward knee pole.

    :param animation: Animation whose leg will be updated.
    :type animation: Animation
    :param pose: Shared world pose before solving either leg.
    :type pose: WorldPose
    :param neutral: Original bind pose in world coordinates.
    :type neutral: WorldPose
    :param chain: Indices of the thigh, shin and foot.
    :type chain: tuple[int, int, int]
    :param goal: World ankle targets.
    :type goal: Points
    :param angle: Outward pelvis-pole offset in degrees.
    :type angle: Points
    :return: None.
    :rtype: None
    """
    positions, orientations = pose
    bias: Rotation = Rotation.from_euler(
        DOORWAY_AXIS_YAW, angle[:, None], degrees=True
    )
    leg_world: list[Rotation] = orientations.copy()
    leg_world[0] = bias * leg_world[0]
    upper, lower, ankle = fitted_leg(
        animation.skeleton, (positions, leg_world), neutral, chain, goal
    )
    # Express the solved thigh in its actual parent basis.
    upper = orientations[0].inv() * leg_world[0] * upper
    for joint, rotation in zip(chain, (upper, lower, ankle), strict=True):
        animation.rotations[:, joint] = rotation.as_quat()


def apply_doorway_legs(
    animation: Animation,
    forwards: tuple[Points, Points],
    timeline: DoorwayTimeline,
    profile: DoorwayProfile,
    soles: SolePair,
) -> None:
    """Solve the legs against the flat foot targets and check anatomical reach.

    :param animation: Shared doorway pose to complete with local leg rotations.
    :type animation: Animation
    :param forwards: Source ankle positions on the forward axis by side.
    :type forwards: tuple[Points, Points]
    :param timeline: Continuous walking clock and crouch weights.
    :type timeline: DoorwayTimeline
    :param profile: Foot targets and outward knee correction.
    :type profile: DoorwayProfile
    :param soles: Local outsole samples for left and right feet.
    :type soles: SolePair
    :return: None.
    :rtype: None
    """
    rig: Skeleton = animation.skeleton
    neutral: WorldPose = world_pose(rest_pose(rig))
    pose: WorldPose = world_pose(animation)
    targets: list[tuple[int, Points, Rotation]] = []
    for side, (thigh, shin, foot_name, _, _) in enumerate(LEGS):
        chain: tuple[int, int, int] = (
            bone_index(rig, thigh),
            bone_index(rig, shin),
            bone_index(rig, foot_name),
        )
        foot: int = chain[-1]
        goal, desired = _step_target(
            side,
            forwards[side],
            timeline.walk_clock,
            soles[side],
            neutral[1][foot][0],
            profile,
        )
        targets.append((foot, goal, desired))
        angle: Points = (
            (1 - 2 * side) * profile.knee_outward_deg * timeline.crouch
        )
        _solve_step(animation, pose, neutral, chain, goal, angle)
    solved, world = world_pose(animation)
    for foot, goal, desired in targets:
        if (
            norm(solved[:, foot] - goal, axis=1).max()
            > ANKLE_SOLVE_TOLERANCE_M
        ):
            raise ValueError(DOORWAY_UNREACHABLE.format(bone=rig.names[foot]))
        animation.rotations[:, foot] = (
            world[rig.parents[foot]].inv() * desired
        ).as_quat()
    animation.rotations[:] = continuous_quaternions(animation.rotations)
