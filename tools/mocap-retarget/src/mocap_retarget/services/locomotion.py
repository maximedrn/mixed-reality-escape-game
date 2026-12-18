"""Recover walking support and foot placement from drifting capture data."""

from numpy import (
    absolute,
    arange,
    bool_,
    clip,
    column_stack,
    float64,
    gradient,
    interp,
    maximum,
    median,
    quantile,
    zeros,
)
from numpy.linalg import norm
from numpy.typing import NDArray
from scipy.ndimage import gaussian_filter1d

from mocap_retarget.models.capture import Capture
from mocap_retarget.models.skeleton import Animation, Skeleton
from mocap_retarget.services.anatomical_legs import facing
from mocap_retarget.services.body import landmark
from mocap_retarget.services.contacts import planted_ranges
from mocap_retarget.services.skeleton import rest_pose, short_name, world_pose
from mocap_retarget.utils.constants import (
    BODY_LANDMARKS,
    CONTACT_HEIGHT_QUANTILE,
    INPLACE_AXES,
    LEGS,
    STEP_CLEARANCE_LIMIT_M,
    STEP_CONTACT_SPEED_MPS,
    STEP_MIN_STANCE_WIDTH,
    STEP_SMOOTH_FRAMES,
    Joint,
)

type Points = NDArray[float64]
type Mask = NDArray[bool_]


def contact_mask(feet: Points, fps: int) -> Mask:
    """Find sustained low planar velocity independently of altitude.

    :param feet: Observed heel-to-toe centres in world coordinates.
    :type feet: Points
    :param fps: Capture frames per second.
    :type fps: int
    :return: Accepted ground support frames from the planar observation.
    :rtype: Mask
    """
    planar: Points = gaussian_filter1d(
        feet[:, INPLACE_AXES], sigma=STEP_SMOOTH_FRAMES, axis=0
    )
    speed: Points = norm(gradient(planar, axis=0), axis=1) * fps
    contacts: Mask = zeros(len(feet), dtype=bool_)
    for interval in planted_ranges(speed < STEP_CONTACT_SPEED_MPS):
        contacts[interval] = True
    return contacts


def walking_contacts(capture: Capture, fps: int) -> Mask:
    """Estimate left and right support phases for a walking take.

    :param capture: Cleaned landmarks before skeletal projection.
    :type capture: Capture
    :param fps: Capture frames per second.
    :type fps: int
    :return: Per-frame support flags in left, right order.
    :rtype: Mask
    """
    return column_stack(
        [
            contact_mask(
                (landmark(capture, heel) + landmark(capture, toe)) * 0.5,
                fps,
            )
            for _, _, _, heel, toe in LEGS
        ]
    )


def swing_clearance(height: Points, support: Mask) -> Points:
    """Measure foot lift relative to the surrounding supporting heights.

    :param height: The observed or reconstructed ankle altitude.
    :type height: Points
    :param support: Accepted support mask for the same foot.
    :type support: Mask
    :return: Nonnegative swing height with slow reconstruction drift removed.
    :rtype: Points
    """
    intervals: tuple[slice, ...] = tuple(planted_ranges(support))
    if not intervals:
        return maximum(height - quantile(height, CONTACT_HEIGHT_QUANTILE), 0)
    anchors: list[float] = [
        (int(interval.start) + int(interval.stop) - 1) * 0.5
        for interval in intervals
    ]
    baseline: Points = interp(
        arange(len(height)),
        anchors,
        [float(median(height[interval])) for interval in intervals],
    )
    lift: Points = maximum(height - baseline, 0)
    lift[support] = 0
    return gaussian_filter1d(lift, sigma=STEP_SMOOTH_FRAMES)


def widen_stance(goals: Points, forward: Points, width: float) -> None:
    """Set a minimum lateral ankle separation relative to the pelvis.

    :param goals: Frame by side by XYZ targets to adjust in place.
    :type goals: Points
    :param forward: Per-frame horizontal body-facing unit vectors.
    :type forward: Points
    :param width: Minimum neutral-separation fraction in metres.
    :type width: float
    :return: No return value.
    :rtype: None
    """
    leftward: Points = column_stack(
        (forward[:, 2], zeros(len(forward)), -forward[:, 0])
    )
    separation: Points = ((goals[:, 0] - goals[:, 1]) * leftward).sum(axis=1)
    correction: Points = maximum(width - separation, 0)[:, None] * leftward
    goals[:, 0] += 0.5 * correction
    goals[:, 1] -= 0.5 * correction


def walking_ankles(
    animation: Animation,
    capture: Capture,
    scale: float,
    support: Mask,
    *,
    min_stance_width_m: float | None = None,
) -> Points:
    """Fit the measured steps and estimate swing height from the rig pose.

    :param animation: Geometrically fitted poses on the target rig.
    :type animation: Animation
    :param capture: Cleaned observations before skeletal projection.
    :type capture: Capture
    :param scale: Conversion from observed strides to target proportions.
    :type scale: float
    :param support: Contact phases detected from the capture.
    :type support: Mask
    :param min_stance_width_m: Minimum ankle target width in metres.
    :type min_stance_width_m: float | None
    :return: Per-foot planar world targets with vertical sole clearance.
    :rtype: Points
    """
    rig: Skeleton = animation.skeleton
    names: tuple[str, ...] = tuple(map(short_name, rig.names))
    neutral, bind = world_pose(rest_pose(rig))
    world, orientations = world_pose(animation)
    observed_root: Points = landmark(capture, BODY_LANDMARKS[Joint.HIPS])
    ankle_ids: list[int] = [names.index(foot) for _, _, foot, _, _ in LEGS]
    targets: Points = zeros((len(world), len(LEGS), 3), dtype=float64)
    for side, ((_, _, foot, _, _), index) in enumerate(
        zip(LEGS, ankle_ids, strict=True)
    ):
        ankle: Points = landmark(capture, BODY_LANDMARKS[foot])
        goals: Points = world[:, 0] + (ankle - observed_root) * scale
        goals[:, 1] = clip(
            0.5
            * (
                swing_clearance(ankle[:, 1], support[:, side]) * scale
                + swing_clearance(world[:, index, 1], support[:, side])
            ),
            0,
            STEP_CLEARANCE_LIMIT_M,
        )
        targets[:, side] = goals
    neutral_width: float = float(
        absolute(neutral[0, ankle_ids[0], 0] - neutral[0, ankle_ids[1], 0])
    )
    widen_stance(
        targets,
        facing(orientations[0], bind[0][0]),
        neutral_width * STEP_MIN_STANCE_WIDTH
        if min_stance_width_m is None
        else min_stance_width_m,
    )
    return targets
