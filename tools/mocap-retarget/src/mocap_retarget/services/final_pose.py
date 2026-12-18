"""Apply the final stance, arm clearance and grip to complete action clips."""

from typing import Final

from numpy import (
    arange,
    arctan2,
    asarray,
    clip,
    float64,
    full,
    linspace,
    maximum,
    minimum,
    ones,
)
from numpy import degrees as to_degrees
from scipy.spatial.transform import Rotation

from mocap_retarget.config.clip import (
    ClipConstraint,
    FinalPose,
    GripTiming,
    Interval,
    bone_index,
)
from mocap_retarget.models.skeleton import Animation, Skeleton
from mocap_retarget.services.anatomical_legs import Points
from mocap_retarget.services.arm_clearance import clear_arms
from mocap_retarget.services.clip_constraints import (
    ConstraintWindow,
    constrain_clip,
    constraint_windows,
)
from mocap_retarget.services.clip_filter import continuous_quaternions
from mocap_retarget.services.elbow_hinge import stabilize_elbow
from mocap_retarget.services.geometry import apply_rotation, vector_length
from mocap_retarget.services.hand_grip import HandSide, apply_hand_grip
from mocap_retarget.services.skeleton import rest_pose, world_pose
from mocap_retarget.services.sole import SolePair
from mocap_retarget.utils.constants import (
    ARM_CLEARANCE_CHAINS,
    FRONT_VECTOR,
    INPLACE_AXES,
    PLANT_BONES,
    ROOT_POSITIONS_FIELD,
    ROTATIONS_FIELD,
    SIDE_LANDMARK_PREFIXES,
)

WINDUP_FEATHER_S: Final[float] = 0.20
PELVIS_TRAVEL_M: Final[float] = 0.08
LOOP_TRAVEL_TOLERANCE_M: Final[float] = 1e-5


def _ease(value: Points) -> Points:
    """Interpolate smoothly between open and closed values.

    :param value: Unclamped fraction of a time interval.
    :type value: Points
    :return: Smoothed fraction with zero slope at each end.
    :rtype: Points
    """
    phase: Points = clip(value, 0, 1)
    return phase * phase * (3 - 2 * phase)


def _forward_weight(
    animation: Animation, windows: tuple[Interval, ...]
) -> Points:
    """Fade out the forward requirement only during a configured windup.

    :param animation: Animation at a uniform output rate.
    :type animation: Animation
    :param windows: Windup intervals on the standalone action timeline.
    :type windows: tuple[Interval, ...]
    :return: Arm clearance weight for each frame.
    :rtype: Points
    """
    time: Points = (
        arange(len(animation.rotations), dtype=float64) / animation.fps
    )
    weight: Points = ones(len(time), dtype=float64)
    for enter, leave in windows:
        distance: Points = maximum(enter - time, time - leave)
        weight = minimum(weight, _ease(distance / WINDUP_FEATHER_S))
    return weight


def _grip_weight(
    animation: Animation, strength: float, timing: GripTiming | None
) -> Points:
    """Close the active fingers on contact and reopen during the release.

    :param animation: Playable motion whose frames are being exported.
    :type animation: Animation
    :param strength: Grip amount while holding the object.
    :type strength: float
    :param timing: Closing start, contact, release start and open end times.
    :type timing: GripTiming | None
    :return: Finger pose blend weight at each frame.
    :rtype: Points
    """
    count: int = len(animation.rotations)
    if timing is None:
        return full(count, strength, dtype=float64)
    close_start, contact, release, open_end = timing
    time: Points = arange(count, dtype=float64) / animation.fps
    closing: Points = _ease((time - close_start) / (contact - close_start))
    holding: Points = _ease((open_end - time) / (open_end - release))
    return strength * minimum(closing, holding)


def _plant_both(animation: Animation, soles: SolePair) -> Animation:
    """Keep the original initial stance and fix both sole poses on the floor.

    :param animation: Motion containing captured upper-body weight shifts.
    :type animation: Animation
    :param soles: Target mesh sole samples.
    :type soles: SolePair
    :return: Feet and knees solved in world space with fixed sole poses.
    :rtype: Animation
    """
    rig: Skeleton = animation.skeleton
    _, captured = world_pose(animation)
    _, bind = world_pose(rest_pose(rig))
    rules: list[ClipConstraint] = []
    for bone in PLANT_BONES:
        index: int = bone_index(rig, bone)
        relative: Rotation = captured[index][0] * bind[index][0].inv()
        forward: Points = apply_rotation(
            relative, asarray(FRONT_VECTOR, dtype=float64)
        )
        yaw: float = float(to_degrees(arctan2(forward[0], forward[2])))
        rules.append(
            ClipConstraint(bone=bone, lock_position=True, planted_yaw_deg=yaw)
        )
    windows: tuple[ConstraintWindow, ...] = constraint_windows(
        animation, tuple(rules), soles
    )
    return constrain_clip(animation, windows, PELVIS_TRAVEL_M)


def _bridge_arm(
    motion: Animation, side: int, windows: tuple[Interval, ...]
) -> Animation:
    """Replace a short noisy arm section with an endpoint-matched rotation.

    :param motion: Corrected motion with stable samples at the window edges.
    :type motion: Animation
    :param side: Zero for left or one for right.
    :type side: int
    :param windows: Inclusive bridge endpoints in standalone seconds.
    :type windows: tuple[Interval, ...]
    :return: Arm tracks with the intermediate local rotations rebuilt.
    :rtype: Animation
    """
    if not windows:
        return motion
    rot: Points = motion.rotations.copy()
    last: int = len(rot) - 1
    for start, end in windows:
        begin: int = min(round(start * motion.fps), last)
        finish: int = min(round(end * motion.fps), last)
        phase: Points = linspace(0, 1, finish - begin + 1)
        for bone in ARM_CLEARANCE_CHAINS[side][0]:
            joint: int = bone_index(motion.skeleton, bone)
            left: Rotation = Rotation.from_quat(rot[begin, joint])
            right: Rotation = Rotation.from_quat(rot[finish, joint])
            delta: Points = asarray(
                (left.inv() * right).as_rotvec(), dtype=float64
            )
            rot[begin : finish + 1, joint] = (
                left * Rotation.from_rotvec(delta * phase[:, None])
            ).as_quat()
    return motion.model_copy(
        update={ROTATIONS_FIELD: continuous_quaternions(rot)}
    )


def finalize_action(
    animation: Animation, settings: FinalPose, soles: SolePair
) -> Animation:
    """Complete an action after its playable range has been cut or looped.

    :param animation: Original corrected world motion in the playback range.
    :type animation: Animation
    :param settings: Arm, foot and finger constraints for this exported clip.
    :type settings: FinalPose
    :param soles: Target mesh sole samples used for planted feet.
    :type soles: SolePair
    :return: Finished world motion with intact skeletal proportions.
    :rtype: Animation
    """
    stance: Animation = (
        _plant_both(animation, soles) if settings.lock_feet else animation
    )
    result: Animation = clear_arms(
        stance,
        (
            _forward_weight(stance, settings.left_windup_s),
            _forward_weight(stance, settings.right_windup_s),
        ),
        settings,
    )
    result = _bridge_arm(result, 0, settings.left_arm_bridge_s)
    result = _bridge_arm(result, 1, settings.right_arm_bridge_s)
    result = stabilize_elbow(result, 1, settings.right_elbow_hinge_until_s)
    grips: tuple[tuple[HandSide, float, GripTiming | None], ...] = (
        (
            SIDE_LANDMARK_PREFIXES[0],
            settings.left_grip,
            settings.left_grip_timing_s,
        ),
        (
            SIDE_LANDMARK_PREFIXES[1],
            settings.right_grip,
            settings.right_grip_timing_s,
        ),
    )
    for side, strength, timing in grips:
        if strength:
            result = apply_hand_grip(
                result,
                side,
                _grip_weight(result, strength, timing),
                pose=settings.grip_pose,
            )
    return result


def recenter_path(animation: Animation) -> Animation:
    """Start a standalone clip with its horizontal root at the origin.

    :param animation: Finished world motion.
    :type animation: Animation
    :return: The same world motion translated to its start.
    :rtype: Animation
    """
    root: Points = animation.root_positions.copy()
    root[:, INPLACE_AXES] -= root[0, INPLACE_AXES]
    return animation.model_copy(update={ROOT_POSITIONS_FIELD: root})


def path_closes(animation: Animation) -> bool:
    """Check whether the root channel can repeat as a closed GLB loop.

    :param animation: Motion with optional planar displacement.
    :type animation: Animation
    :return: True for an identical first and last root translation.
    :rtype: bool
    """
    root: Points = animation.root_positions
    return vector_length(root[-1] - root[0]) < LOOP_TRAVEL_TOLERANCE_M
