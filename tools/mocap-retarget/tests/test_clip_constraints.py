"""Exercise simultaneous angular, linear and contact constraints on a rig."""

from typing import Final

from numpy import array, asarray, float64, repeat
from numpy.linalg import norm
from numpy.testing import assert_allclose
from numpy.typing import NDArray
from scipy.spatial.transform import Rotation

from mocap_retarget.config.clip import ClipConstraint
from mocap_retarget.models.skeleton import Animation, Skeleton
from mocap_retarget.services.clip_constraints import (
    ConstraintViolation,
    ConstraintWindow,
    constrain_clip,
    constraint_violations,
    constraint_windows,
)
from mocap_retarget.services.plant_blending import plant_blend_windows
from mocap_retarget.services.skeleton import rest_pose, world_pose
from mocap_retarget.utils.constants import ROOT_POSITIONS_FIELD, Axis

SOLE: NDArray[float64] = array([[0.0, -0.1, 0.0]], dtype=float64)
TOLERANCE: Final = 0.002
LEFT_FOOT: Final = "LeftFoot"
HEAD: Final = "Head"
HAND: Final = "Hand"
HIPS: Final = "Hips"
INTRINSIC_XYZ: Final = "XYZ"
LOCK_POSITION: Final = "lock_position"
PLANTED_YAW_DEG: Final = 20.0
BIND_ROLL: Final = 30.0
ROOT_SPEED: Final = 2.0
ROOT_DISTANCE: Final = 0.3
ROOT_ADJUSTMENT: Final = 0.8
UNREACHABLE_X: Final = 2.0
HAND_END_X: Final = 0.3
LATERAL_THIGH_OFFSET: Final = 0.1
LATERAL_SHIN_OFFSET: Final = -0.05


def small_rig_motion(
    *, last_x: float = 0.7, inclined_leg: bool = False
) -> Animation:
    """Build a translated rig with one leg and one arm.

    :param last_x: The pelvis X position at the last frame.
    :type last_x: float
    :param inclined_leg: Include lateral thigh and shin offsets as on the rig.
    :type inclined_leg: bool
    :return: World-root motion at ten frames per second.
    :rtype: Animation
    """
    bind: NDArray[float64] = Rotation.identity(7).as_quat()
    bind[4] = Rotation.from_euler("Z", BIND_ROLL, degrees=True).as_quat()
    rig: Skeleton = Skeleton(
        names=(
            "mixamorig:Hips",
            "LeftUpLeg",
            "LeftLeg",
            LEFT_FOOT,
            HEAD,
            "Arm",
            HAND,
        ),
        parents=(-1, 0, 1, 2, 0, 0, 5),
        offsets=array(
            [
                [0.0, 0.9, 0.0],
                [0.0, 0.0, 0.0],
                [LATERAL_THIGH_OFFSET if inclined_leg else 0.0, -0.5, 0.0],
                [LATERAL_SHIN_OFFSET if inclined_leg else 0.0, -0.5, 0.0],
                [0.0, 0.5, 0.0],
                [0.0, 0.4, 0.0],
                [0.0, 0.0, 0.5],
            ],
            dtype=float64,
        ),
        rotations=asarray(bind, dtype=float64),
    )
    rotations: NDArray[float64] = repeat(rig.rotations[None], 3, axis=0)
    rotations[:, 4] = (
        Rotation.from_quat(rig.rotations[4])
        * Rotation.from_euler(INTRINSIC_XYZ, [35.0, 20.0, -10.0], degrees=True)
    ).as_quat()
    return Animation(
        skeleton=rig,
        rotations=rotations,
        fps=10,
        root_positions=array(
            [[0.0, 0.9, 0.0], [0.5, 0.9, 0.0], [last_x, 0.9, 0.0]],
            dtype=float64,
        ),
    )


def test_root_speed_and_distance_apply_together() -> None:
    """Project root motion into both the speed and distance limits.

    :return: None.
    :rtype: None
    """
    motion: Animation = small_rig_motion()
    rule: ClipConstraint = ClipConstraint(
        bone=HIPS, max_speed_mps=ROOT_SPEED, max_distance_m=ROOT_DISTANCE
    )
    windows: tuple[ConstraintWindow, ...] = constraint_windows(
        motion, (rule,), (SOLE, SOLE)
    )
    corrected: Animation = constrain_clip(motion, windows, ROOT_ADJUSTMENT)

    assert_allclose(corrected.root_positions[:, 0], [0.0, 0.2, 0.3])
    assert not constraint_violations(
        corrected, windows, motion.root_positions, ROOT_ADJUSTMENT
    )


def test_intrinsic_rotation_ranges_use_local_bind_axes() -> None:
    """Clamp overlapping bind-relative angular ranges inside their window.

    :return: None.
    :rtype: None
    """
    motion: Animation = small_rig_motion()
    broad: ClipConstraint = ClipConstraint(
        bone=HEAD, rotation_deg={Axis.X: (-25, 30)}
    )
    narrow: ClipConstraint = ClipConstraint(
        bone=HEAD, interval_s=(0.1, 0.2), rotation_deg={Axis.X: (0, 15)}
    )
    windows: tuple[ConstraintWindow, ...] = constraint_windows(
        motion, (broad, narrow), (SOLE, SOLE)
    )
    corrected: Animation = constrain_clip(motion, windows, 0.0)
    relative: Rotation = Rotation.from_quat(
        motion.skeleton.rotations[4]
    ).inv() * (Rotation.from_quat(corrected.rotations[:, 4]))

    assert_allclose(
        relative.as_euler(INTRINSIC_XYZ, degrees=True),
        [[30.0, 20.0, -10.0], [15.0, 20.0, -10.0], [30.0, 20.0, -10.0]],
    )


def test_locked_sole_is_grounded_with_bounded_pelvis_adjustment() -> None:
    """Use a fixed sole point and allow the pelvis to keep it reachable.

    :return: None.
    :rtype: None
    """
    motion: Animation = small_rig_motion()
    windows: tuple[ConstraintWindow, ...] = constraint_windows(
        motion,
        (ClipConstraint(bone=LEFT_FOOT, lock_position=True),),
        (SOLE, SOLE),
    )
    max_adjustment: float = 0.15
    corrected: Animation = constrain_clip(motion, windows, max_adjustment)
    positions, orientations = world_pose(corrected)
    tip: NDArray[float64] = positions[:, 3] + asarray(
        orientations[3].apply(SOLE), dtype=float64
    )

    assert_allclose(tip, repeat(tip[:1], 3, axis=0), atol=TOLERANCE)
    assert_allclose(tip[:, 1], 0.0, atol=TOLERANCE)
    assert_allclose(norm(positions[:, 2] - positions[:, 1], axis=1), 0.5)
    assert_allclose(norm(positions[:, 3] - positions[:, 2], axis=1), 0.5)
    adjustment: NDArray[float64] = norm(
        corrected.root_positions - motion.root_positions, axis=1
    )
    assert TOLERANCE < float(adjustment[-1]) <= max_adjustment
    assert not constraint_violations(
        corrected, windows, motion.root_positions, max_adjustment
    )


def test_planted_foot_keeps_its_world_position_and_heading() -> None:
    """Keep the sole fixed while the moving pelvis changes the leg angles.

    :return: None.
    :rtype: None
    """
    motion: Animation = small_rig_motion()
    rule: ClipConstraint = ClipConstraint(
        bone=LEFT_FOOT, lock_position=True, planted_yaw_deg=PLANTED_YAW_DEG
    )
    windows: tuple[ConstraintWindow, ...] = constraint_windows(
        motion, (rule,), (SOLE, SOLE)
    )
    corrected: Animation = constrain_clip(motion, windows, ROOT_ADJUSTMENT)
    positions, orientations = world_pose(corrected)
    _, bind = world_pose(rest_pose(motion.skeleton))
    expected: Rotation = (
        Rotation.from_euler("Y", PLANTED_YAW_DEG, degrees=True) * bind[3][0]
    )
    sole: NDArray[float64] = positions[:, 3] + asarray(
        orientations[3].apply(SOLE[0]), dtype=float64
    )

    assert_allclose(sole, repeat(sole[:1], 3, axis=0), atol=TOLERANCE)
    assert_allclose(
        (expected.inv() * orientations[3]).magnitude(), 0.0, atol=TOLERANCE
    )
    assert not constraint_violations(
        corrected, windows, motion.root_positions, ROOT_ADJUSTMENT
    )


def test_plant_release_eases_the_ankle_toward_the_recorded_track() -> None:
    """Hold the posed frame and reduce the jump to the unconstrained track.

    :return: None.
    :rtype: None
    """
    motion: Animation = small_rig_motion()
    rule: ClipConstraint = ClipConstraint(
        bone=LEFT_FOOT,
        interval_s=(0.0, 0.1),
        lock_position=True,
        planted_yaw_deg=0.0,
        plant_blend_s=(0.0, 0.2),
    )
    hard: tuple[ConstraintWindow, ...] = constraint_windows(
        motion, (rule,), (SOLE, SOLE)
    )
    windows: tuple[ConstraintWindow, ...] = (
        *hard,
        *plant_blend_windows(motion, hard),
    )
    corrected: Animation = constrain_clip(motion, windows, ROOT_ADJUSTMENT)
    positions, _ = world_pose(corrected)
    original, _ = world_pose(motion)
    assert positions[0, 3, 0] == 0.0
    assert 0 < positions[1, 3, 0] < original[1, 3, 0]
    assert positions[1, 3, 0] < positions[2, 3, 0] < original[2, 3, 0]
    assert not constraint_violations(
        corrected, windows, motion.root_positions, ROOT_ADJUSTMENT
    )


def test_unreachable_sole_reports_the_final_contact_residual() -> None:
    """Report an impossible foot target when the root limit is exhausted.

    :return: None.
    :rtype: None
    """
    motion: Animation = small_rig_motion(last_x=UNREACHABLE_X)
    windows: tuple[ConstraintWindow, ...] = constraint_windows(
        motion,
        (ClipConstraint(bone=LEFT_FOOT, lock_position=True),),
        (SOLE, SOLE),
    )
    max_adjustment: float = 0.05
    corrected: Animation = constrain_clip(motion, windows, max_adjustment)
    violations: list[ConstraintViolation] = constraint_violations(
        corrected, windows, motion.root_positions, max_adjustment
    )

    assert [(item.bone, item.frame, item.metric) for item in violations] == [
        (LEFT_FOOT, 2, LOCK_POSITION)
    ]
    assert violations[0].observed > 1.0
    assert violations[0].maximum == 0.0


def test_hand_lock_uses_the_chain_with_the_pelvis_fixed() -> None:
    """Use a generic joint chain for positional constraints away from a leg.

    :return: None.
    :rtype: None
    """
    motion: Animation = small_rig_motion(last_x=HAND_END_X)
    windows: tuple[ConstraintWindow, ...] = constraint_windows(
        motion,
        (
            ClipConstraint(
                bone=HAND, interval_s=(0.1, 0.3), lock_position=True
            ),
        ),
        (SOLE, SOLE),
    )
    corrected: Animation = constrain_clip(motion, windows, 0.0)
    positions, _ = world_pose(corrected)

    assert_allclose(positions[1:, 6], [[0.5, 1.3, 0.5]] * 2, atol=TOLERANCE)
    assert_allclose(corrected.root_positions, motion.root_positions)


def test_hand_distance_can_use_a_configured_center() -> None:
    """Solve toward a configured point distinct from the captured hand pose.

    :return: None.
    :rtype: None
    """
    motion: Animation = small_rig_motion()
    center: tuple[float, float, float] = (0.14, 1.3, 0.48)
    rule: ClipConstraint = ClipConstraint(
        bone=HAND,
        interval_s=(0.0, 0.1),
        max_distance_m=0.0,
        distance_center_m=center,
    )
    windows: tuple[ConstraintWindow, ...] = constraint_windows(
        motion, (rule,), (SOLE, SOLE)
    )
    corrected: Animation = constrain_clip(motion, windows, 0.0)
    positions, _ = world_pose(corrected)
    source_positions, _ = world_pose(motion)

    assert_allclose(positions[0, 6], center, atol=TOLERANCE)
    assert_allclose(positions[1:], source_positions[1:])
    assert not constraint_violations(
        corrected, windows, motion.root_positions, 0.0
    )


def test_euler_limits_hold_at_the_intrinsic_xyz_singularity() -> None:
    """Use the authored X and Z limits when the middle angle reaches 90°.

    :return: None.
    :rtype: None
    """
    motion: Animation = small_rig_motion()
    rule: ClipConstraint = ClipConstraint(
        bone=HEAD,
        rotation_deg={Axis.X: (10, 10), Axis.Y: (90, 90), Axis.Z: (20, 20)},
    )
    windows: tuple[ConstraintWindow, ...] = constraint_windows(
        motion, (rule,), (SOLE, SOLE)
    )
    corrected: Animation = constrain_clip(motion, windows, 0.0)
    assert not constraint_violations(
        corrected, windows, motion.root_positions, 0.0
    )


def test_inclined_bind_leg_reaches_the_grounded_anchor() -> None:
    """Solve exactly when the leg offsets have authored lateral components.

    :return: None.
    :rtype: None
    """
    motion: Animation = small_rig_motion(last_x=HAND_END_X, inclined_leg=True)
    rule: ClipConstraint = ClipConstraint(bone=LEFT_FOOT, lock_position=True)
    windows: tuple[ConstraintWindow, ...] = constraint_windows(
        motion, (rule,), (SOLE, SOLE)
    )
    corrected: Animation = constrain_clip(motion, windows, 0.0)
    assert not constraint_violations(
        corrected, windows, motion.root_positions, 0.0
    )


def test_speed_constraints_anticipate_a_later_lock() -> None:
    """Use a later anchor to enforce the speed cap on its approach.

    :return: None.
    :rtype: None
    """
    motion: Animation = small_rig_motion()
    speed: ClipConstraint = ClipConstraint(bone=HIPS, max_speed_mps=1.0)
    lock: ClipConstraint = ClipConstraint(
        bone=speed.bone, interval_s=(0.2, 0.3), lock_position=True
    )
    windows: tuple[ConstraintWindow, ...] = constraint_windows(
        motion, (speed, lock), (SOLE, SOLE)
    )
    corrected: Animation = constrain_clip(motion, windows, ROOT_ADJUSTMENT)
    assert_allclose(corrected.root_positions[:, 0], [0.5, 0.6, 0.7])


def test_disjoint_rotation_limits_report_their_original_intervals() -> None:
    """Report simultaneous incompatible angle ranges on the edited frame.

    :return: None.
    :rtype: None
    """
    motion: Animation = small_rig_motion()
    first: ClipConstraint = ClipConstraint(
        bone=HEAD, rotation_deg={Axis.X: (-10, 0)}
    )
    second: ClipConstraint = ClipConstraint(
        bone=HEAD, interval_s=(0.1, 0.2), rotation_deg={Axis.X: (10, 20)}
    )
    windows: tuple[ConstraintWindow, ...] = constraint_windows(
        motion, (first, second), (SOLE, SOLE)
    )
    corrected: Animation = constrain_clip(motion, windows, 0.0)
    violations: list[ConstraintViolation] = constraint_violations(
        corrected, windows, motion.root_positions, 0.0
    )
    assert [(item.start, item.stop, item.frame) for item in violations] == [
        (0, 3, 1),
        (1, 2, 1),
    ]
    assert_allclose([item.observed for item in violations], [5.0, 5.0])


def test_earlier_correction_does_not_shift_pelvis_budget() -> None:
    """Resolve the target around the smoothed reference after previous edits.

    :return: None.
    :rtype: None
    """
    motion: Animation = small_rig_motion()
    reference: NDArray[float64] = motion.root_positions.copy()
    reference[1, 0] = 0.35
    target: Animation = motion.model_copy(
        update={ROOT_POSITIONS_FIELD: reference}
    )
    rule: ClipConstraint = ClipConstraint(
        bone=HIPS, interval_s=(0.1, 0.2), lock_position=True
    )
    windows: tuple[ConstraintWindow, ...] = constraint_windows(
        target, (rule,), (SOLE, SOLE)
    )
    maximum: float = 0.04
    corrected: Animation = constrain_clip(
        motion, windows, maximum, baseline_root=reference
    )
    assert_allclose(corrected.root_positions, reference)
    assert not constraint_violations(corrected, windows, reference, maximum)
