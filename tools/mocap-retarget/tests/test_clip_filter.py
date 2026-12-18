"""Exercise the configured geometric pose and its independent filters."""

from pathlib import Path
from typing import Final

from numpy import (
    arange,
    asarray,
    cos,
    float64,
    linspace,
    pi,
    ptp,
    repeat,
    sin,
    where,
)
from numpy.linalg import norm
from numpy.testing import assert_allclose, assert_array_equal
from numpy.typing import NDArray
from scipy.spatial.transform import Rotation
from src.services.glb import Glb

from mocap_retarget.config.clip import (
    ClipSettings,
    ClipSmoothing,
    SmoothingOverride,
    bone_index,
)
from mocap_retarget.models.capture import Capture
from mocap_retarget.models.skeleton import Animation, Skeleton
from mocap_retarget.services.body import normalize_take
from mocap_retarget.services.capture import clean_points, read_capture
from mocap_retarget.services.clip_filter import (
    filtered_pose,
    smooth_quaternions,
)
from mocap_retarget.services.skeleton import load_skeleton, world_pose
from mocap_retarget.services.sole import SolePair, sample_soles
from mocap_retarget.utils.constants import (
    BODY_LANDMARKS,
    DEFAULT_SPIKE_M,
    LEGS,
    NOSE_LANDMARK,
    OUTPUT_DATA,
    RAW_NPY,
    Joint,
)

FPS: Final = 30
FRAMES: Final = 121
CUTOFF: Final = 4.0
TOLERANCE: Final = 1e-8
POSITION_NOISE_M: Final = 0.02
FACE_NOISE_M: Final = 0.08
NOISE_HZ: Final = 11
HEADING_AXIS: Final = "y"
REVERSAL_START_DEG: Final = 160
REVERSAL_STOP_DEG: Final = 200
ANGULAR_TOLERANCE_RAD: Final = 0.003
FILTER_EDGE_FRAMES: Final = 12
RAISED_HEIGHT_M: Final = 0.25
STANCE_WIDTH_M: Final = 0.24
STANCE_TOLERANCE_M: Final = 0.001
ASSETS: Final = Path(__file__).resolve().parents[3] / "assets/motion/monster"
TAKE: Final = ASSETS / "animation/capture/raw/walk_start_1"
RIG_PATH: Final = ASSETS / "models/rigged.glb"


def capture_walk_start() -> Capture:
    """Use repaired raw observations for the pilot's walk start.

    :return: Repaired marker tracks in glTF axes.
    :rtype: Capture
    """
    capture: Capture = read_capture(TAKE / OUTPUT_DATA / RAW_NPY, (2, -1, -3))
    return Capture(
        names=capture.names,
        points=clean_points(capture.points, FPS, 0, DEFAULT_SPIKE_M),
    )


def static_capture() -> Capture:
    """Repeat one captured frame at its own standing floor level.

    :return: Normalized static pose sampled for the test duration.
    :rtype: Capture
    """
    captured: Capture = capture_walk_start()
    return normalize_take(
        Capture(
            names=captured.names,
            points=repeat(captured.points[:1], FRAMES, axis=0),
        )
    )


def filtered_stance(
    smoothing: ClipSmoothing, *overrides: SmoothingOverride
) -> tuple[Animation, NDArray[float64]]:
    """Add pelvis and head oscillation to a stationary captured pose.

    :param smoothing: Baseline position and rotation filter frequencies.
    :type smoothing: ClipSmoothing
    :param *overrides: Changes targeted at individual bones.
    :type *overrides: SmoothingOverride
    :return: Solved frames and their unfiltered horizontal translation signal.
    :rtype: tuple[Animation, NDArray[float64]]
    """
    capture: Capture = static_capture()
    t: NDArray[float64] = arange(FRAMES, dtype=float64) / FPS
    root: NDArray[float64] = POSITION_NOISE_M * cos(2 * pi * t * NOISE_HZ)
    jitter: NDArray[float64] = FACE_NOISE_M * sin(2 * pi * t * NOISE_HZ)
    points: NDArray[float64] = capture.points.copy()
    points[:, :, 0] += root[:, None]
    points[:, capture.names.index(NOSE_LANDMARK), 0] += jitter
    rig: Skeleton = load_skeleton(RIG_PATH)
    soles: SolePair = sample_soles(Glb(RIG_PATH), rig)
    motion, _ = filtered_pose(
        Capture(names=capture.names, points=points),
        rig,
        FPS,
        ClipSettings(
            name="stance",
            capture=TAKE,
            smoothing=smoothing,
            smoothing_overrides=overrides,
        ),
        soles,
    )
    return motion, root


def test_stance_width_sets_ankle_targets_before_the_ground_solve() -> None:
    """Widen a grounded pose without displacing its supporting feet upwards.

    :return: None.
    :rtype: None
    """
    rig: Skeleton = load_skeleton(RIG_PATH)
    soles: SolePair = sample_soles(Glb(RIG_PATH), rig)
    clip: ClipSettings = ClipSettings(
        name="wide_stance", capture=TAKE, min_stance_width_m=STANCE_WIDTH_M
    )
    motion, contacts = filtered_pose(static_capture(), rig, FPS, clip, soles)
    positions, _ = world_pose(motion)
    left: int = bone_index(rig, Joint.LEFT_FOOT)
    right: int = bone_index(rig, Joint.RIGHT_FOOT)
    width: NDArray[float64] = positions[:, left, 0] - positions[:, right, 0]

    assert_allclose(width, STANCE_WIDTH_M, atol=STANCE_TOLERANCE_M)
    assert contacts.all()


def test_scoped_position_override_restores_unfiltered_root() -> None:
    """Restore the measured motion inside the scope with feathered boundaries.

    :return: No return value.
    :rtype: None
    """
    smoothing: ClipSmoothing = ClipSmoothing(position_hz=CUTOFF, rotation_hz=0)
    baseline, _ = filtered_stance(smoothing)
    raw, _ = filtered_stance(ClipSmoothing(position_hz=0, rotation_hz=0))
    adjusted, _ = filtered_stance(
        smoothing,
        SmoothingOverride(bone=Joint.HIPS, interval_s=(1, 3), position_hz=0),
    )
    start: int = FPS
    stop: int = 3 * FPS
    assert_array_equal(
        adjusted.root_positions[:start], baseline.root_positions[:start]
    )
    assert_array_equal(
        adjusted.root_positions[stop:], baseline.root_positions[stop:]
    )
    assert_allclose(
        adjusted.root_positions[start + 5 : stop - 5, 0],
        raw.root_positions[start + 5 : stop - 5, 0],
        atol=TOLERANCE,
    )
    edge: float = float(adjusted.root_positions[start, 0])
    assert (
        min(raw.root_positions[start, 0], baseline.root_positions[start, 0])
        < edge
    )
    assert edge < max(
        raw.root_positions[start, 0], baseline.root_positions[start, 0]
    )


def test_rotation_override_leaves_root_translation_unchanged() -> None:
    """Filter the named orientation while keeping the observed translation.

    :return: No return value.
    :rtype: None
    """
    smoothing: ClipSmoothing = ClipSmoothing(position_hz=0, rotation_hz=0)
    baseline, root = filtered_stance(smoothing)
    adjusted, _ = filtered_stance(
        smoothing, SmoothingOverride(bone=Joint.HEAD, rotation_hz=CUTOFF)
    )
    head: int = bone_index(adjusted.skeleton, Joint.HEAD)
    assert_array_equal(adjusted.root_positions, baseline.root_positions)
    assert_array_equal(
        adjusted.rotations[:, :head], baseline.rotations[:, :head]
    )
    assert ptp(adjusted.root_positions[:, 0]) > POSITION_NOISE_M
    assert_allclose(
        adjusted.root_positions[:, 0] - adjusted.root_positions[:, 0].mean(),
        (root - root.mean())
        * (ptp(adjusted.root_positions[:, 0]) / ptp(root)),
        atol=TOLERANCE,
    )
    change: NDArray[float64] = norm(
        adjusted.rotations[1:, head] - adjusted.rotations[:-1, head], axis=1
    )
    unfiltered: NDArray[float64] = norm(
        baseline.rotations[1:, head] - baseline.rotations[:-1, head], axis=1
    )
    assert change.mean() < unfiltered.mean() / 4


def test_scoped_rotation_takes_priority_over_whole_bone_filter() -> None:
    """Use the finer rotation cutoff regardless of override declaration order.

    :return: No return value.
    :rtype: None
    """
    smoothing: ClipSmoothing = ClipSmoothing(position_hz=0, rotation_hz=0)
    whole: SmoothingOverride = SmoothingOverride(
        bone=Joint.HEAD, rotation_hz=CUTOFF
    )
    scoped: SmoothingOverride = SmoothingOverride(
        bone=Joint.HEAD, interval_s=(1, 3), rotation_hz=0
    )
    untreated, _ = filtered_stance(smoothing)
    baseline, _ = filtered_stance(smoothing, whole)
    adjusted, _ = filtered_stance(smoothing, scoped, whole)
    head: int = bone_index(adjusted.skeleton, Joint.HEAD)
    start: int = FPS
    stop: int = 3 * FPS
    center: slice = slice(start + 5, stop - 5)
    assert_allclose(
        adjusted.rotations[:start, head],
        baseline.rotations[:start, head],
        atol=TOLERANCE,
    )
    assert_allclose(
        adjusted.rotations[stop:, head],
        baseline.rotations[stop:, head],
        atol=TOLERANCE,
    )
    assert_allclose(
        adjusted.rotations[center, head],
        untreated.rotations[center, head],
        atol=TOLERANCE,
    )


def test_quaternion_filter_follows_heading_across_half_turn() -> None:
    """Remove jitter without resetting a heading or reacting to sign flips.

    :return: No return value.
    :rtype: None
    """
    angles: NDArray[float64] = linspace(
        REVERSAL_START_DEG, REVERSAL_STOP_DEG, FRAMES
    )
    noise: NDArray[float64] = 4 * cos(2 * pi * arange(FRAMES) * NOISE_HZ / FPS)
    noisy: NDArray[float64] = asarray(
        Rotation.from_euler(
            HEADING_AXIS, (angles + noise)[:, None], degrees=True
        ).as_quat(),
        dtype=float64,
    )
    flips: NDArray[float64] = where(arange(FRAMES) % 2, -1.0, 1.0)
    filtered: NDArray[float64] = smooth_quaternions(
        noisy * flips[:, None], FPS, CUTOFF
    )
    delta: Rotation = Rotation.from_euler(
        HEADING_AXIS, angles[:, None], degrees=True
    ).inv() * Rotation.from_quat(filtered)
    assert_allclose(norm(filtered, axis=1), 1.0, atol=TOLERANCE)
    assert_allclose(
        delta.magnitude()[FILTER_EDGE_FRAMES:-FILTER_EDGE_FRAMES],
        0,
        atol=ANGULAR_TOLERANCE_RAD,
    )
    assert ((filtered[1:] * filtered[:-1]).sum(axis=1) > 0).all()
    assert_allclose(smooth_quaternions(noisy, FPS, 0), noisy, atol=TOLERANCE)


def test_geometric_walking_pose_detects_contact_on_rig() -> None:
    """Retarget the real take with finite poses and sustained ground support.

    :return: No return value.
    :rtype: None
    """
    capture: Capture = normalize_take(capture_walk_start())
    rig: Skeleton = load_skeleton(RIG_PATH)
    soles: SolePair = sample_soles(Glb(RIG_PATH), rig)
    motion, contacts = filtered_pose(
        capture,
        rig,
        FPS,
        ClipSettings(name="walk_start", capture=TAKE),
        soles,
    )
    positions, _ = world_pose(motion)
    assert contacts.shape == (len(capture.points), 2)
    assert contacts.any(axis=0).all()
    assert (~contacts).any(axis=0).all()
    assert_allclose(norm(motion.rotations, axis=2), 1.0, atol=TOLERANCE)
    for joint, parent in enumerate(rig.parents[1:], start=1):
        assert_allclose(
            norm(positions[:, joint] - positions[:, parent], axis=1),
            norm(rig.offsets[joint]),
            atol=TOLERANCE,
        )


def test_stationary_raised_foot_is_not_a_ground_contact() -> None:
    """Keep the raised sole clear of the ground when both feet are still.

    :return: No return value.
    :rtype: None
    """
    capture: Capture = static_capture()
    points: NDArray[float64] = capture.points.copy()
    _, _, _, heel, toe = LEGS[0]
    for marker in (BODY_LANDMARKS[Joint.LEFT_FOOT], heel, toe):
        points[:, capture.names.index(marker), 1] += RAISED_HEIGHT_M
    rig: Skeleton = load_skeleton(RIG_PATH)
    soles: SolePair = sample_soles(Glb(RIG_PATH), rig)
    motion, contacts = filtered_pose(
        Capture(names=capture.names, points=points),
        rig,
        FPS,
        ClipSettings(name="lift", capture=TAKE),
        soles,
    )
    joints, _ = world_pose(motion)
    foot: int = bone_index(rig, Joint.LEFT_FOOT)
    assert contacts[:, 1].all()
    assert not contacts[:, 0].any()
    assert (joints[:, foot, 1] > RAISED_HEIGHT_M / 2).all()


def test_negative_marker_drift_preserves_ground_support() -> None:
    """Use stationary plantar observations below the estimated floor.

    :return: No return value.
    :rtype: None
    """
    capture: Capture = static_capture()
    points: NDArray[float64] = capture.points.copy()
    _, _, _, heel, toe = LEGS[0]
    for marker in (heel, toe):
        points[:, capture.names.index(marker), 1] -= RAISED_HEIGHT_M
    rig: Skeleton = load_skeleton(RIG_PATH)
    soles: SolePair = sample_soles(Glb(RIG_PATH), rig)
    _, contacts = filtered_pose(
        Capture(names=capture.names, points=points),
        rig,
        FPS,
        ClipSettings(name="drift", capture=TAKE),
        soles,
    )
    assert contacts.all()


def test_idle_upper_body_preserves_authored_collar_and_neck() -> None:
    """Keep the collar and neck close to rest through the quiet idle take.

    :return: None.
    :rtype: None
    """
    start: int = 146
    stop: int = 387
    floor: float = -0.69
    position_hz: float = 2.0
    rotation_hz: float = 2.4
    folder: Path = ASSETS / "animation/capture/raw/idle_3"
    raw: Capture = read_capture(folder / OUTPUT_DATA / RAW_NPY, (2, -1, -3))
    observed: Capture = normalize_take(
        Capture(names=raw.names, points=raw.points[start:stop]), floor
    )
    rig: Skeleton = load_skeleton(RIG_PATH)
    settings: ClipSettings = ClipSettings(
        name="idle",
        capture=folder,
        smoothing=ClipSmoothing(
            position_hz=position_hz, rotation_hz=rotation_hz
        ),
    )
    pose, _ = filtered_pose(
        observed, rig, FPS, settings, sample_soles(Glb(RIG_PATH), rig)
    )
    limit: float = 0.26
    for name in (Joint.NECK, Joint.LEFT_SHOULDER, Joint.RIGHT_SHOULDER):
        index: int = bone_index(rig, name)
        rest: Rotation = Rotation.from_quat(rig.rotations[index])
        local: Rotation = Rotation.from_quat(pose.rotations[:, index])
        assert (rest.inv() * local).magnitude().max() < limit
        travel: float = float((local[0].inv() * local).magnitude().max())
        assert travel > ANGULAR_TOLERANCE_RAD
