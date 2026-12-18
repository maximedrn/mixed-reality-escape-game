"""Solve batched orientation and two-bone geometry."""

from typing import Final

from numpy import (
    abs as absolute,
)
from numpy import (
    argmin,
    array,
    asarray,
    bool_,
    clip,
    concatenate,
    cross,
    eye,
    float64,
    maximum,
    sqrt,
    stack,
)
from numpy import (
    sum as vector_sum,
)
from numpy.linalg import norm
from numpy.typing import NDArray
from scipy.spatial.transform import Rotation

EPSILON: Final[float] = 1e-8
HALF_TURN_TOLERANCE: Final[float] = 1e-6


def directions(vectors: NDArray[float64]) -> NDArray[float64]:
    """Normalize vectors without dividing by zero.

    :param vectors: Array with XYZ in the final dimension.
    :type vectors: NDArray[float64]
    :return: Directions, with zero vectors unchanged.
    :rtype: NDArray[float64]
    """
    return vectors / maximum(norm(vectors, axis=-1, keepdims=True), EPSILON)


def align_directions(
    source: NDArray[float64], target: NDArray[float64]
) -> Rotation:
    """Find the shortest rotations between corresponding 3D directions.

    :param source: Reference vectors.
    :type source: NDArray[float64]
    :param target: Desired vectors, one per frame.
    :type target: NDArray[float64]
    :return: Swing rotations, including a stable antiparallel solution.
    :rtype: Rotation
    """
    unit_source: NDArray[float64] = directions(source)
    unit_target: NDArray[float64] = directions(target)
    scalar: NDArray[float64] = 1 + vector_sum(
        unit_source * unit_target, axis=-1, keepdims=True
    )
    axis: NDArray[float64] = cross(unit_source, unit_target)
    opposite: NDArray[bool_] = (scalar < HALF_TURN_TOLERANCE).ravel()
    if opposite.any():
        bases: NDArray[float64] = eye(3)[
            argmin(absolute(unit_source), axis=-1)
        ]
        axis[opposite] = directions(cross(unit_source, bases))[opposite]
        scalar[opposite] = 0
    return Rotation.from_quat(concatenate((axis, scalar), axis=-1))


def body_basis(lateral: NDArray[float64], up: NDArray[float64]) -> Rotation:
    """Build a frame with left and up as the positive first two axes.

    :param lateral: Vectors pointing towards the actor's left side.
    :type lateral: NDArray[float64]
    :param up: Approximate anatomical up vectors.
    :type up: NDArray[float64]
    :return: Orthonormal rotations from anatomical to world coordinates.
    :rtype: Rotation
    """
    horizontal: NDArray[float64] = directions(lateral)
    forward: NDArray[float64] = directions(cross(horizontal, up))
    corrected_up: NDArray[float64] = cross(forward, horizontal)
    return Rotation.from_matrix(
        stack((horizontal, corrected_up, forward), axis=-1)
    )


def fit_knee(
    hip: NDArray[float64],
    knee: NDArray[float64],
    target: NDArray[float64],
    upper_length: float,
    lower_length: float,
) -> tuple[NDArray[float64], NDArray[float64]]:
    """Place a bent knee and ankle at the closest reachable target.

    :param hip: Hip positions in world coordinates.
    :type hip: NDArray[float64]
    :param knee: Original knees specifying the bend plane.
    :type knee: NDArray[float64]
    :param target: Desired ankle positions in world coordinates.
    :type target: NDArray[float64]
    :param upper_length: Thigh length in metres.
    :type upper_length: float
    :param lower_length: Shin length in metres.
    :type lower_length: float
    :return: Solved knee and ankle trajectories in world coordinates.
    :rtype: tuple[NDArray[float64], NDArray[float64]]
    """
    ray: NDArray[float64] = target - hip
    distance: NDArray[float64] = norm(ray, axis=1, keepdims=True)
    direction: NDArray[float64] = directions(ray)
    direction[(distance <= EPSILON).ravel()] = array([0, -1, 0])
    length: NDArray[float64] = clip(
        distance,
        abs(upper_length - lower_length) + EPSILON,
        upper_length + lower_length - EPSILON,
    )
    projection: NDArray[float64] = (
        upper_length**2 + length**2 - lower_length**2
    ) / (2 * length)
    pole: NDArray[float64] = knee - hip
    pole -= vector_sum(pole * direction, axis=1, keepdims=True) * direction
    straight: NDArray[bool_] = norm(pole, axis=1) < EPSILON
    bases: NDArray[float64] = eye(3)[argmin(absolute(direction), axis=1)]
    pole[straight] = cross(direction, bases)[straight]
    bend: NDArray[float64] = sqrt(maximum(upper_length**2 - projection**2, 0))
    return hip + projection * direction + bend * directions(
        pole
    ), hip + length * direction


def apply_rotation(
    rotation: Rotation, vector: NDArray[float64]
) -> NDArray[float64]:
    """Apply a rotation while keeping the motion array dtype explicit.

    :param rotation: One rotation or a rotation per frame.
    :type rotation: Rotation
    :param vector: XYZ to transform.
    :type vector: NDArray[float64]
    :return: Rotated vectors.
    :rtype: NDArray[float64]
    """
    return asarray(rotation.apply(vector), dtype=float64)


def vector_length(vector: NDArray[float64]) -> float:
    """Measure the Euclidean length of one XYZ vector.

    :param vector: Vector whose norm is required.
    :type vector: NDArray[float64]
    :return: Length as a regular Python float.
    :rtype: float
    """
    return float(norm(vector, axis=-1))
