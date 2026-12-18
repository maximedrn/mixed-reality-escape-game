"""Verify geometric transition windows, support alignment and blending."""

from math import pi
from typing import Final

from numpy import arange, array, asarray, bool_, float64, repeat, zeros
from numpy.testing import assert_allclose, assert_array_equal
from numpy.typing import NDArray
from scipy.spatial.transform import Rotation

from mocap_retarget.config.clip import ClipTransition
from mocap_retarget.models.skeleton import Animation, Skeleton
from mocap_retarget.services.clip_transitions import (
    BlendCandidate,
    align_clip,
    blend_candidate,
    ranked_candidates,
)
from mocap_retarget.services.skeleton import world_pose
from mocap_retarget.utils.constants import Joint

FPS: Final[int] = 10
FRAME_COUNT: Final[int] = 5
LEFT_FOOT: Final[int] = 2
LATE_ENTRY_FRAME: Final[int] = 2
BLEND_DURATION_S: Final[float] = 0.2
LONGER_BLEND_S: Final[float] = 0.3
FULL_WINDOW_S: Final[tuple[float, float]] = (0.0, 0.5)
DESTINATION: Final[str] = "incoming"
ABSOLUTE_TOLERANCE: Final[float] = 1e-12
QUARTER_TURN_DEG: Final[float] = 90
SLERP_SWEEP_DEG: Final[float] = 120
EXPECTED_HEIGHTS: Final[tuple[float, ...]] = (
    1,
    1.3592592592592594,
    1.9407407407407407,
    2.3,
)
EXPECTED_ANGLES: Final[tuple[float, ...]] = (
    0,
    31.11111111111111,
    88.88888888888889,
    SLERP_SWEEP_DEG,
)


def clip(
    *,
    origin: tuple[float, float, float] = (0.0, 1.0, 0.0),
    heading_deg: float = 0.0,
    bend_deg: float = 0.0,
) -> Animation:
    """Build a simple rig with feet that can differ in world coordinates.

    :param origin: Static pelvis position in metres.
    :type origin: tuple[float, float, float]
    :param heading_deg: Root angle around the ground normal.
    :type heading_deg: float
    :param bend_deg: Angle rotating the left thigh in the frontal plane.
    :type bend_deg: float
    :return: Five sampled poses on the fixture rig.
    :rtype: Animation
    """
    bind: NDArray[float64] = repeat(array([[0.0, 0.0, 0.0, 1.0]]), 4, axis=0)
    rig: Skeleton = Skeleton(
        names=(
            Joint.HIPS,
            Joint.LEFT_THIGH,
            Joint.LEFT_FOOT,
            Joint.RIGHT_FOOT,
        ),
        parents=(-1, 0, 1, 0),
        offsets=array(
            [[0, 1, 0], [0.25, 0, 0], [0, -1, 0], [-0.25, -1, 0]],
            dtype=float64,
        ),
        rotations=bind,
    )
    poses: NDArray[float64] = repeat(bind[None], FRAME_COUNT, axis=0)
    poses[:, 0] = Rotation.from_euler("y", heading_deg, degrees=True).as_quat()
    poses[:, 1] = Rotation.from_euler("z", bend_deg, degrees=True).as_quat()
    return Animation(
        skeleton=rig,
        fps=FPS,
        rotations=poses,
        root_positions=repeat(array([origin]), FRAME_COUNT, axis=0),
    )


def test_ranking_prefers_shared_support_over_geometric_fit() -> None:
    """Select overlapping left stances even when their source poses differ.

    :return: No return value.
    :rtype: None
    """
    left: Animation = clip()
    right: Animation = clip()
    right.root_positions[3:, 1] = 2.0
    left_contacts: NDArray[bool_] = zeros((FRAME_COUNT, 2), dtype=bool_)
    right_contacts: NDArray[bool_] = zeros((FRAME_COUNT, 2), dtype=bool_)
    left_contacts[1:4, 0] = True
    right_contacts[2:5, 0] = True
    rule: ClipTransition = ClipTransition(
        target=DESTINATION,
        exit_window_s=FULL_WINDOW_S,
        entry_window_s=FULL_WINDOW_S,
        duration_s=BLEND_DURATION_S,
    )
    best: BlendCandidate = ranked_candidates(
        left, right, rule, left_contacts, right_contacts
    )[0]
    assert (best.left_start, best.right_start, best.count) == (1, 2, 3)
    assert_array_equal(best.shared_contacts, [[True, False]] * 3)


def test_equal_candidates_use_earliest_starts_in_each_window() -> None:
    """Break equal costs using the actual frame starts in the two windows.

    :return: No return value.
    :rtype: None
    """
    motion: Animation = clip()
    contacts: NDArray[bool_] = zeros((FRAME_COUNT, 2), dtype=bool_)
    rule: ClipTransition = ClipTransition(
        target=DESTINATION,
        exit_window_s=(0.1, 0.5),
        entry_window_s=FULL_WINDOW_S,
        duration_s=BLEND_DURATION_S,
    )
    ranked: list[BlendCandidate] = ranked_candidates(
        motion, motion, rule, contacts, contacts
    )
    assert [(item.left_start, item.right_start) for item in ranked] == [
        (1, 0),
        (1, 1),
        (1, 2),
        (2, 0),
        (2, 1),
        (2, 2),
    ]


def test_window_must_contain_both_fade_endpoints() -> None:
    """Reject windows with insufficient samples for the elapsed duration.

    :return: No return value.
    :rtype: None
    """
    motion: Animation = clip()
    contacts: NDArray[bool_] = zeros((FRAME_COUNT, 2), dtype=bool_)
    rule: ClipTransition = ClipTransition(
        target=DESTINATION,
        exit_window_s=(0.0, 0.2),
        entry_window_s=FULL_WINDOW_S,
        duration_s=BLEND_DURATION_S,
    )
    assert ranked_candidates(motion, motion, rule, contacts, contacts) == []


def test_equal_poses_prefer_the_passage_matching_pelvis_velocity() -> None:
    """Use neighboring samples to distinguish otherwise identical poses.

    :return: No return value.
    :rtype: None
    """
    left: Animation = clip()
    right: Animation = clip()
    right.root_positions[0, 1] = 2
    contacts: NDArray[bool_] = zeros((FRAME_COUNT, 2), dtype=bool_)
    rule: ClipTransition = ClipTransition(
        target=DESTINATION,
        exit_window_s=(0.0, 0.3),
        entry_window_s=(0.1, 0.5),
        duration_s=BLEND_DURATION_S,
    )
    best: BlendCandidate = ranked_candidates(
        left, right, rule, contacts, contacts
    )[0]
    assert best.right_start == LATE_ENTRY_FRAME


def test_equal_positions_prefer_the_passage_matching_joint_rotation() -> None:
    """Compare pose even when a leaf joint moves no tracked position.

    :return: No return value.
    :rtype: None
    """
    left: Animation = clip()
    right: Animation = clip()
    right.rotations[0, LEFT_FOOT] = Rotation.from_euler(
        "x", QUARTER_TURN_DEG, degrees=True
    ).as_quat()
    contacts: NDArray[bool_] = zeros((FRAME_COUNT, 2), dtype=bool_)
    rule: ClipTransition = ClipTransition(
        target=DESTINATION,
        exit_window_s=(0.0, 0.3),
        entry_window_s=(0.0, 0.4),
        duration_s=BLEND_DURATION_S,
    )
    best: BlendCandidate = ranked_candidates(
        left, right, rule, contacts, contacts
    )[0]
    assert best.right_start == 1


def test_declared_sole_wins_over_competing_detected_contacts() -> None:
    """Prefer the overlap and alignment that match the declared support.

    :return: No return value.
    :rtype: None
    """
    motion: Animation = clip()
    contacts: NDArray[bool_] = repeat(
        array([[True, True]]), FRAME_COUNT, axis=0
    )
    left_explicit: NDArray[bool_] = zeros((FRAME_COUNT, 2), dtype=bool_)
    right_explicit: NDArray[bool_] = left_explicit.copy()
    right_explicit[-1, 1] = True
    left_soles: NDArray[float64] = zeros((FRAME_COUNT, 2, 3))
    right_soles: NDArray[float64] = left_soles.copy()
    right_soles[:, :, 0] = [1, 3]
    rule: ClipTransition = ClipTransition(
        target=DESTINATION,
        exit_window_s=(0.0, 0.3),
        entry_window_s=FULL_WINDOW_S,
        duration_s=BLEND_DURATION_S,
    )
    best: BlendCandidate = ranked_candidates(
        motion,
        motion,
        rule,
        contacts,
        contacts,
        sole_positions=(left_soles, right_soles),
        explicit_contacts=(left_explicit, right_explicit),
    )[0]
    assert best.right_start == LATE_ENTRY_FRAME
    assert_allclose(best.alignment.translation_xyz, [-3, 0, 0])


def test_yaw_and_translation_match_the_shared_foot() -> None:
    """Align a rotated incoming step around its support instead of its hips.

    :return: No return value.
    :rtype: None
    """
    left: Animation = clip()
    right: Animation = clip(
        origin=(5.0, 1.0, 7.0),
        heading_deg=QUARTER_TURN_DEG,
        bend_deg=QUARTER_TURN_DEG,
    )
    contacts: NDArray[bool_] = repeat(
        array([[True, False]]), FRAME_COUNT, axis=0
    )
    rule: ClipTransition = ClipTransition(
        target=DESTINATION,
        exit_window_s=FULL_WINDOW_S,
        entry_window_s=FULL_WINDOW_S,
        duration_s=BLEND_DURATION_S,
    )
    best: BlendCandidate = ranked_candidates(
        left, right, rule, contacts, contacts
    )[0]
    _, alignment = blend_candidate(left, right, best)
    aligned: Animation = align_clip(right, alignment)
    left_points, _ = world_pose(left)
    right_points, _ = world_pose(right)
    aligned_points, _ = world_pose(aligned)
    assert_allclose(alignment.yaw_radians, -pi / 2)
    assert_allclose(
        aligned.root_positions[0], [-1.0, 1.0, 0.0], atol=ABSOLUTE_TOLERANCE
    )
    assert_allclose(
        aligned_points[:, LEFT_FOOT][:, [0, 2]],
        left_points[:, LEFT_FOOT][:, [0, 2]],
        atol=ABSOLUTE_TOLERANCE,
    )
    assert_allclose(
        alignment.apply(right_points[:, LEFT_FOOT]),
        aligned_points[:, LEFT_FOOT],
        atol=ABSOLUTE_TOLERANCE,
    )


def test_overlap_uses_smoothstep_root_and_shortest_arc_rotations() -> None:
    """Sample both moving tracks with the same eased interpolation weight.

    :return: No return value.
    :rtype: None
    """
    left: Animation = clip()
    right: Animation = clip(origin=(0.0, 2.0, 0.0), bend_deg=SLERP_SWEEP_DEG)
    left.root_positions[:, 1] += arange(FRAME_COUNT) * 0.1
    right.root_positions[:, 1] += arange(FRAME_COUNT) * 0.1
    right.rotations[1::2, 1] *= -1
    contacts: NDArray[bool_] = zeros((FRAME_COUNT, 2), dtype=bool_)
    rule: ClipTransition = ClipTransition(
        target=DESTINATION,
        exit_window_s=(0.0, 0.4),
        entry_window_s=(0.0, 0.4),
        duration_s=LONGER_BLEND_S,
    )
    best: BlendCandidate = ranked_candidates(
        left, right, rule, contacts, contacts
    )[0]
    blend, alignment = blend_candidate(left, right, best)
    aligned: Animation = align_clip(right, alignment)
    assert_array_equal(blend.rotations[0], left.rotations[0])
    assert_array_equal(blend.rotations[-1], aligned.rotations[3])
    assert_array_equal(blend.root_positions[0], left.root_positions[0])
    assert_array_equal(blend.root_positions[-1], aligned.root_positions[3])
    assert_allclose(blend.root_positions[:, 1], EXPECTED_HEIGHTS)
    angles: NDArray[float64] = asarray(
        Rotation.from_quat(blend.rotations[:, 1]).as_euler(
            "xyz", degrees=True
        ),
        dtype=float64,
    )
    assert_allclose(angles[:, 2], EXPECTED_ANGLES)


def test_self_overlap_aligns_the_sole_without_changing_loop_yaw() -> None:
    """Register a periodic clip in the actual frame used at playback.

    :return: None.
    :rtype: None
    """
    motion: Animation = clip()
    motion.rotations[3:, 0] = Rotation.from_euler(
        "Y", QUARTER_TURN_DEG, degrees=True
    ).as_quat()
    contacts: NDArray[bool_] = zeros((FRAME_COUNT, 2), dtype=bool_)
    contacts[:, 0] = True
    rule: ClipTransition = ClipTransition(
        target=DESTINATION,
        exit_window_s=(0.3, 0.5),
        entry_window_s=(0.0, 0.2),
        duration_s=0.1,
    )
    selected: BlendCandidate = ranked_candidates(
        motion, motion, rule, contacts, contacts
    )[0]
    points, _ = world_pose(motion)
    assert selected.alignment.yaw_radians == 0
    assert_allclose(
        selected.alignment.apply(points[selected.right_start, LEFT_FOOT]),
        points[selected.left_start, LEFT_FOOT],
        atol=ABSOLUTE_TOLERANCE,
    )
