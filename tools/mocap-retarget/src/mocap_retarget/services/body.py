"""Build frame-aligned human observations and a fixed-length rest rig."""

from numpy import asarray, float64, median, quantile
from numpy.linalg import norm
from numpy.typing import NDArray
from scipy.spatial.transform import Rotation

from mocap_retarget.models.capture import Capture
from mocap_retarget.models.skeleton import Skeleton
from mocap_retarget.services.geometry import (
    apply_rotation,
    body_basis,
    directions,
    vector_length,
)
from mocap_retarget.utils.constants import (
    BODY_LANDMARKS,
    COLLAR_ARMS,
    COLLAR_FRACTION,
    FLOOR_QUANTILE,
    FOOT_LANDMARKS,
    FOOT_REST_HEIGHT,
    HUMAN_PARENTS,
    INITIAL_HEADING_FRAMES,
    REST_DIRECTIONS,
    SPINE_FRACTIONS,
    UP_VECTOR,
    Joint,
)
from mocap_retarget.utils.messages import (
    INVALID_LEG_LENGTH,
    MISSING_BODY_LANDMARK,
)


def landmark(capture: Capture, name: str) -> NDArray[float64]:
    """Select a landmark by its stable RTMPose label.

    :param capture: Normalized capture.
    :type capture: Capture
    :param name: Keypoint name from the export's schema.
    :type name: str
    :return: The landmark's XYZ samples in order.
    :rtype: NDArray[float64]
    """
    if name not in capture.names:
        raise ValueError(MISSING_BODY_LANDMARK.format(name=name))
    return capture.points[:, capture.names.index(name)]


def normalize_take(capture: Capture, floor: float | None = None) -> Capture:
    """Align initial heading and position and translate the floor to Y=0.

    :param capture: Calibrated capture in glTF axes and metres.
    :type capture: Capture
    :param floor: Optional measured floor height in capture coordinates.
    :type floor: float | None
    :return: Capture in a take-relative world coordinate system.
    :rtype: Capture
    """
    hips: NDArray[float64] = landmark(capture, BODY_LANDMARKS[Joint.HIPS])
    left: NDArray[float64] = landmark(
        capture, BODY_LANDMARKS[Joint.LEFT_THIGH]
    )
    right: NDArray[float64] = landmark(
        capture, BODY_LANDMARKS[Joint.RIGHT_THIGH]
    )
    lateral: NDArray[float64] = median(
        (left - right)[:INITIAL_HEADING_FRAMES], axis=0
    )
    lateral[1] = 0
    facing: Rotation = body_basis(
        lateral, asarray(UP_VECTOR, dtype=float64)
    ).inv()
    origin: NDArray[float64] = hips[0].copy()
    origin[1] = estimate_floor(capture) if floor is None else floor
    shape: tuple[int, ...] = capture.points.shape
    return Capture(
        names=capture.names,
        points=apply_rotation(
            facing, (capture.points - origin).reshape(-1, 3)
        ).reshape(shape),
    )


def estimate_floor(capture: Capture) -> float:
    """Estimate floor height robustly from the boot landmarks.

    :param capture: Capture before vertical normalization.
    :type capture: Capture
    :return: Floor height in metres.
    :rtype: float
    """
    feet: list[NDArray[float64]] = [
        landmark(capture, label)[:, 1] for label in FOOT_LANDMARKS
    ]
    lower_tail: list[float] = [
        float(quantile(heights, FLOOR_QUANTILE)) for heights in feet
    ]
    return float(median(lower_tail))


def sample_body(capture: Capture) -> dict[Joint, NDArray[float64]]:
    """Build the pose landmarks used to drive a Mixamo-style skeleton.

    :param capture: Labelled capture relative to ground and initial heading.
    :type capture: Capture
    :return: Named trajectories including estimated spine and collar heads.
    :rtype: dict[Joint, NDArray[float64]]
    """
    points: dict[Joint, NDArray[float64]] = {
        joint: landmark(capture, name)
        for joint, name in BODY_LANDMARKS.items()
    }
    torso: NDArray[float64] = points[Joint.NECK] - points[Joint.HIPS]
    for joint, fraction in SPINE_FRACTIONS.items():
        points[joint] = points[Joint.HIPS] + torso * fraction
    for joint, arm in COLLAR_ARMS.items():
        points[joint] = (
            points[Joint.SPINE2]
            + (points[arm] - points[Joint.SPINE2]) * COLLAR_FRACTION
        )
    return points


def build_human(points: dict[Joint, NDArray[float64]]) -> Skeleton:
    """Calibrate fixed source bone lengths from the take's median distances.

    :param points: The actor's observations in metres.
    :type points: dict[Joint, NDArray[float64]]
    :return: Uniform anatomical axes and a neutral T-pose.
    :rtype: Skeleton
    """
    names: tuple[Joint, ...] = tuple(HUMAN_PARENTS)
    offsets: NDArray[float64] = asarray(
        [REST_DIRECTIONS.get(joint, UP_VECTOR) for joint in names],
        dtype=float64,
    )
    offsets = directions(offsets)
    parents: list[int] = [-1]
    for index, name in enumerate(names[1:], start=1):
        parent: Joint | None = HUMAN_PARENTS[name]
        if parent is None:
            raise ValueError(INVALID_LEG_LENGTH)
        offsets[index] *= float(
            median(norm(points[name] - points[parent], axis=1))
        )
        parents.append(names.index(parent))
    leg: float = vector_length(
        offsets[names.index(Joint.LEFT_SHIN)]
    ) + vector_length(offsets[names.index(Joint.LEFT_FOOT)])
    offsets[0] = asarray(UP_VECTOR, dtype=float64) * (leg + FOOT_REST_HEIGHT)
    return Skeleton(
        names=names,
        parents=tuple(parents),
        offsets=offsets,
        rotations=asarray(
            Rotation.identity(len(names)).as_quat(), dtype=float64
        ),
    )
