"""Recover a deterministic rig pose from separately smoothed observations."""

from collections.abc import Iterator
from typing import Final

from numpy import (
    arange,
    asarray,
    bool_,
    concatenate,
    cumprod,
    float64,
    maximum,
    minimum,
    ones,
    where,
    zeros,
)
from numpy.linalg import norm
from numpy.typing import NDArray
from scipy.signal import butter, sosfiltfilt
from scipy.spatial.transform import Rotation

from mocap_retarget.config.clip import (
    ClipSettings,
    SmoothingOverride,
    bone_index,
    frames_for_interval,
)
from mocap_retarget.models.capture import Capture
from mocap_retarget.models.skeleton import Animation, Skeleton
from mocap_retarget.services.body import build_human, landmark, sample_body
from mocap_retarget.services.capture import FILTER_ORDER, MIN_FILTER_FRAMES
from mocap_retarget.services.contacts import planted_ranges
from mocap_retarget.services.geometry import EPSILON
from mocap_retarget.services.head_alignment import set_captured_head
from mocap_retarget.services.locomotion import (
    contact_mask,
    walking_ankles,
    walking_contacts,
)
from mocap_retarget.services.skeleton import short_name, world_pose
from mocap_retarget.services.sole import SolePair, ground_soles
from mocap_retarget.services.solve import leg_length, solve_pose
from mocap_retarget.utils.constants import (
    CONTACT_NEAR_FLOOR_M,
    FILTER_OUTPUT,
    LEFT_EAR_LANDMARK,
    LEFT_HEEL_LANDMARK,
    LEGS,
    NOSE_LANDMARK,
    RIGHT_EAR_LANDMARK,
    RIGHT_HEEL_LANDMARK,
    ROTATIONS_FIELD,
    SOLE_BLEND_FRAMES,
    SOLE_FLOOR_MARGIN_M,
    SOLE_REACH_MARGIN_M,
    Joint,
)

type Points = NDArray[float64]
type Contacts = NDArray[bool_]
type Overrides = tuple[tuple[int, slice, SmoothingOverride], ...]

ADDITIONAL_LANDMARKS: Final[dict[Joint, tuple[str, ...]]] = {
    Joint.HEAD: (LEFT_EAR_LANDMARK, RIGHT_EAR_LANDMARK, NOSE_LANDMARK),
    Joint.LEFT_FOOT: (LEFT_HEEL_LANDMARK,),
    Joint.RIGHT_FOOT: (RIGHT_HEEL_LANDMARK,),
}


def lowpass(values: Points, fps: int, cutoff: float) -> Points:
    """Apply a zero-phase Butterworth filter along the temporal axis.

    :param values: Frame-aligned channels with time as the first axis.
    :type values: Points
    :param fps: Frames per second.
    :type fps: int
    :param cutoff: Validated cutoff frequency or zero to bypass filtering.
    :type cutoff: float
    :return: Filtered values in the same shape.
    :rtype: Points
    """
    if not cutoff or len(values) <= 1:
        return values
    sections: Points = butter(
        FILTER_ORDER, cutoff, fs=fps, output=FILTER_OUTPUT
    )
    return asarray(
        sosfiltfilt(
            sections,
            values,
            axis=0,
            padlen=min(MIN_FILTER_FRAMES, len(values)) - 1,
        ),
        dtype=float64,
    )


def continuous_quaternions(rotations: Points) -> Points:
    """Choose nearby quaternion representatives along each temporal track.

    :param rotations: Frame-aligned quaternion tracks with XYZW last.
    :type rotations: Points
    :return: Identical rotations with consistent quaternion signs.
    :rtype: Points
    """
    dots: Points = (rotations[1:] * rotations[:-1]).sum(axis=-1, keepdims=True)
    return concatenate(
        (
            rotations[:1],
            rotations[1:] * cumprod(where(dots < 0, -1.0, 1.0), axis=0),
        ),
        axis=0,
    )


def smooth_quaternions(rotations: Points, fps: int, cutoff: float) -> Points:
    """Filter sign-aligned quaternions and project them onto the unit sphere.

    :param rotations: Unit quaternion tracks with XYZW last.
    :type rotations: Points
    :param fps: Frames per second.
    :type fps: int
    :param cutoff: Validated cutoff frequency or zero to bypass smoothing.
    :type cutoff: float
    :return: Sign-continuous unit quaternion tracks.
    :rtype: Points
    """
    aligned: Points = continuous_quaternions(rotations)
    filtered: Points = lowpass(aligned, fps, cutoff)
    lengths: Points = norm(filtered, axis=-1, keepdims=True)
    filtered = where(lengths > EPSILON, filtered, aligned)
    return continuous_quaternions(
        filtered / norm(filtered, axis=-1, keepdims=True)
    )


def override_windows(
    clip: ClipSettings, rig: Skeleton, count: int, fps: int
) -> Iterator[tuple[int, slice, SmoothingOverride]]:
    """Resolve whole-clip overrides before finer interval overrides.

    :param clip: Settings with validated smoothing scopes.
    :type clip: ClipSettings
    :param rig: Original target hierarchy.
    :type rig: Skeleton
    :param count: Output frame count after trimming and resampling.
    :type count: int
    :param fps: Frames per second.
    :type fps: int
    :yield: Target joint index, frame interval and smoothing override.
    :ytype: tuple[int, slice, SmoothingOverride]
    """
    for override in sorted(
        clip.smoothing_overrides, key=lambda rule: rule.interval_s is not None
    ):
        yield (
            bone_index(rig, override.bone),
            frames_for_interval(override.interval_s, count, fps),
            override,
        )


def override_weight(window: slice, count: int) -> Points:
    """Feather towards the new filter inside the interval's temporal edges.

    :param window: Half-open interval on the output frame timeline.
    :type window: slice
    :param count: Total output frames.
    :type count: int
    :return: One smoothstep blend weight per selected frame.
    :rtype: Points
    """
    first: int = int(window.start)
    stop: int = int(window.stop)
    length: int = stop - first
    width: int = min(SOLE_BLEND_FRAMES, (length - 1) // 2) + 1
    frame: Points = arange(length, dtype=float64)
    weights: Points = ones(length, dtype=float64)
    if first:
        weights = minimum(weights, (frame + 1) / width)
    if stop < count:
        weights = minimum(weights, (length - frame) / width)
    return weights * weights * (3 - 2 * weights)


def replace_position(
    filtered: Points, raw: Points, window: slice, fps: int, cutoff: float
) -> None:
    """Replace a position track's filter inside an override interval.

    :param filtered: Current trajectory updated in place.
    :type filtered: Points
    :param raw: Unfiltered track used to compute an independent candidate.
    :type raw: Points
    :param window: Half-open slice where the candidate applies.
    :type window: slice
    :param fps: Frames per second.
    :type fps: int
    :param cutoff: Candidate position filter cutoff or zero.
    :type cutoff: float
    :return: No return value.
    :rtype: None
    """
    weight: Points = override_weight(window, len(raw))[:, None]
    filtered[window] += weight * (
        lowpass(raw, fps, cutoff)[window] - filtered[window]
    )


def position_tracks(
    capture: Capture,
    rig: Skeleton,
    fps: int,
    cutoff: float,
    overrides: Overrides,
) -> tuple[Capture, dict[Joint, Points]]:
    """Smooth the marker trajectories used for geometric joint placement.

    :param capture: Normalized source observations at the export rate.
    :type capture: Capture
    :param rig: Target rig defining the namespace of the overrides.
    :type rig: Skeleton
    :param fps: Frames per second.
    :type fps: int
    :param cutoff: Default position cutoff or zero.
    :type cutoff: float
    :param overrides: Validated overrides in increasing order of specificity.
    :type overrides: Overrides
    :return: Filtered source landmarks and their anatomical joint centres.
    :rtype: tuple[Capture, dict[Joint, Points]]
    """
    filtered: Capture = Capture(
        names=capture.names, points=lowpass(capture.points, fps, cutoff).copy()
    )
    joints: dict[Joint, Points] = sample_body(filtered)
    raw_joints: dict[Joint, Points] = sample_body(capture)
    for index, window, override in overrides:
        frequency: float | None = override.position_hz
        name: str = short_name(rig.names[index])
        if frequency is None or name not in raw_joints:
            continue
        joint: Joint = Joint(name)
        replace_position(
            joints[joint], raw_joints[joint], window, fps, frequency
        )
        for marker in ADDITIONAL_LANDMARKS.get(joint, ()):
            column: int = capture.names.index(marker)
            replace_position(
                filtered.points[:, column],
                capture.points[:, column],
                window,
                fps,
                frequency,
            )
    return filtered, joints


def rotation_tracks(
    animation: Animation, cutoff: float, overrides: Overrides
) -> Animation:
    """Smooth local orientations on the rig and feather per-bone overrides.

    :param animation: Geometric pose and root path before rotation filtering.
    :type animation: Animation
    :param cutoff: Default rotation filter cutoff or zero.
    :type cutoff: float
    :param overrides: Validated override scopes in precedence order.
    :type overrides: Overrides
    :return: Motion with filtered local quaternions.
    :rtype: Animation
    """
    source: Points = animation.rotations
    rotations: Points = smooth_quaternions(source, animation.fps, cutoff)
    for index, window, override in overrides:
        frequency: float | None = override.rotation_hz
        if frequency is None:
            continue
        candidate: Points = smooth_quaternions(
            source[:, index], animation.fps, frequency
        )
        reference: Rotation = Rotation.from_quat(rotations[window, index])
        target: Rotation = Rotation.from_quat(candidate[window])
        delta: Points = asarray(
            (reference.inv() * target).as_rotvec(), dtype=float64
        )
        weight: Points = override_weight(window, len(source))[:, None]
        rotations[window, index] = (
            reference * Rotation.from_rotvec(delta * weight)
        ).as_quat()
    return animation.model_copy(
        update={ROTATIONS_FIELD: continuous_quaternions(rotations)}
    )


def observed_contacts(
    capture: Capture, fps: int, scale: float
) -> tuple[Contacts, Points]:
    """Use measured heel and toe height to keep stationary swing feet raised.

    :param capture: Filtered source landmarks in the calibrated floor frame.
    :type capture: Capture
    :param fps: Capture frames per second.
    :type fps: int
    :param scale: Conversion from measured distances to rig distances.
    :type scale: float
    :return: Planar support candidates and per-foot measured floor clearances.
    :rtype: tuple[Contacts, Points]
    """
    inferred: Contacts = walking_contacts(capture, fps)
    clearance: Points = zeros(inferred.shape, dtype=float64)
    for side, (_, _, _, heel, toe) in enumerate(LEGS):
        above_floor: Points = (
            minimum(
                landmark(capture, heel)[:, 1], landmark(capture, toe)[:, 1]
            )
            * scale
        )
        inferred[:, side] &= above_floor < CONTACT_NEAR_FLOOR_M
        clearance[:, side] = maximum(above_floor, 0)
    return inferred, clearance


def sole_contacts(
    animation: Animation, soles: SolePair, inferred: Contacts
) -> Contacts:
    """Keep inferred supports that reach the ground with little sole motion.

    :param animation: Smoothed geometry in the ground reference frame.
    :type animation: Animation
    :param soles: Low mesh vertices in the respective local foot axes.
    :type soles: SolePair
    :param inferred: Support candidates from observed foot speed.
    :type inferred: Contacts
    :return: Sustained contacts in left and right order.
    :rtype: Contacts
    """
    positions, orientations = world_pose(animation)
    names: tuple[str, ...] = tuple(map(short_name, animation.skeleton.names))
    supports: Contacts = zeros(inferred.shape, dtype=bool_)
    for side, (_, _, foot, _, _) in enumerate(LEGS):
        joint: int = names.index(foot)
        matrix: Points = asarray(
            orientations[joint].as_matrix(), dtype=float64
        )
        sole: Points = positions[:, joint, None, :] + (
            matrix @ soles[side].T
        ).swapaxes(1, 2)
        height: Points = sole[:, :, 1].min(axis=1)
        near_floor: Contacts = (
            abs(height - SOLE_FLOOR_MARGIN_M) <= SOLE_REACH_MARGIN_M
        )
        still: Contacts = contact_mask(sole.mean(axis=1), animation.fps)
        for span in planted_ranges(inferred[:, side] & near_floor & still):
            supports[span, side] = True
    return supports


def filtered_pose(
    capture: Capture,
    rig: Skeleton,
    fps: int,
    clip: ClipSettings,
    soles: SolePair,
) -> tuple[Animation, Contacts]:
    """Reconstruct the world pose with grounded feet and filtered rotations.

    :param capture: Repaired, resampled FreeMoCap tracks relative to ground.
    :type capture: Capture
    :param rig: Target rig with authored bind transforms and bone lengths.
    :type rig: Skeleton
    :param fps: Desired output frame rate.
    :type fps: int
    :param clip: Validated clip options and per-bone smoothing overrides.
    :type clip: ClipSettings
    :param soles: Low vertices on the target's left and right foot.
    :type soles: SolePair
    :return: Smoothed rig motion and per-frame detected supports.
    :rtype: tuple[Animation, Contacts]
    """
    overrides: Overrides = tuple(
        override_windows(clip, rig, len(capture.points), fps)
    )
    filtered, points = position_tracks(
        capture, rig, fps, clip.smoothing.position_hz, overrides
    )
    scale: float = leg_length(rig) / leg_length(
        build_human(sample_body(capture))
    )
    pose: Animation = set_captured_head(
        solve_pose(rig, points, fps, scale, calibrate_upper_body=True),
        filtered,
    )
    inferred, clearance = observed_contacts(filtered, fps, scale)
    targets: Points = walking_ankles(
        pose,
        filtered,
        scale,
        inferred,
        min_stance_width_m=clip.min_stance_width_m,
    )
    targets[:, :, 1] = maximum(targets[:, :, 1], clearance)
    grounded: Animation = ground_soles(pose, inferred, soles, targets)
    motion: Animation = rotation_tracks(
        grounded, clip.smoothing.rotation_hz, overrides
    )
    return motion, sole_contacts(motion, soles, inferred)
