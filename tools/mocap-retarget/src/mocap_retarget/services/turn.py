"""Fit the recorded turn's heading before enforcing world-space foot plants."""

from typing import Final

from numpy import (
    arange,
    arctan2,
    asarray,
    clip,
    degrees,
    float64,
    radians,
    unwrap,
)
from numpy.typing import NDArray
from scipy.spatial.transform import Rotation

from mocap_retarget.models.skeleton import Animation
from mocap_retarget.services.anatomical_legs import facing
from mocap_retarget.services.clip_transitions import oriented_pose
from mocap_retarget.utils.constants import ROTATIONS_FIELD, UP_VECTOR
from mocap_retarget.utils.messages import CLIP_TURN_HEADING

MIN_CAPTURED_TURN_DEG: Final[float] = 1.0
type Points = NDArray[float64]


def adjust_heading(
    animation: Animation, angle_deg: float, settle_s: float = 0
) -> Animation:
    """Scale pelvis yaw relative to its first pose with an optional eased end.

    :param animation: Smoothed capture before any authored foot constraints.
    :type animation: Animation
    :param angle_deg: Signed start-to-finish change about world up.
    :type angle_deg: float
    :param settle_s: Final seconds eased into the authored heading.
    :type settle_s: float
    :return: Corrected pelvis orientation and original root position track.
    :rtype: Animation
    """
    forward: Points = facing(
        Rotation.from_quat(animation.rotations[:, 0]),
        Rotation.from_quat(animation.skeleton.rotations[0]),
    )
    heading: Points = degrees(unwrap(arctan2(forward[:, 0], forward[:, 2])))
    heading -= heading[0]
    captured_angle: float = float(heading[-1])
    if abs(captured_angle) < MIN_CAPTURED_TURN_DEG:
        raise ValueError(CLIP_TURN_HEADING)
    desired: Points = heading * (angle_deg / captured_angle)
    if settle_s:
        remaining: Points = (
            arange(len(heading) - 1, -1, -1, dtype=float64) / animation.fps
        )
        duration: float = min(settle_s, float(remaining[0]))
        settle: Points = 1 - clip(remaining / duration, 0, 1)
        desired += (angle_deg - desired) * settle * settle * (3 - 2 * settle)
    correction: Points = radians(desired - heading)
    yaw: Rotation = Rotation.from_rotvec(
        correction[:, None] * asarray(UP_VECTOR, dtype=float64)
    )
    return animation.model_copy(
        update={ROTATIONS_FIELD: oriented_pose(animation.rotations, yaw)}
    )
