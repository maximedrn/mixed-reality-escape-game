"""Fit humanoid observations to fixed bone lengths by recursive joint aims."""

from numpy import asarray, broadcast_to, empty, float64, median
from numpy.typing import NDArray
from scipy.spatial.transform import Rotation

from mocap_retarget.models.skeleton import Animation, Skeleton
from mocap_retarget.services.geometry import (
    align_directions,
    apply_rotation,
    body_basis,
    vector_length,
)
from mocap_retarget.services.skeleton import rest_pose, short_name, world_pose
from mocap_retarget.utils.constants import (
    AIM_CHILDREN,
    COLLAR_ARMS,
    UP_VECTOR,
    Joint,
)
from mocap_retarget.utils.messages import INVALID_LEG_LENGTH, UNSUPPORTED_RIG


def leg_length(rig: Skeleton) -> float:
    """Measure the average sum of thigh and shin lengths.

    :param rig: Source or target skeletal topology.
    :type rig: Skeleton
    :return: Mean leg length in metres.
    :rtype: float
    """
    names: tuple[str, ...] = tuple(map(short_name, rig.names))
    length: float = float(
        median(
            [
                vector_length(rig.offsets[names.index(Joint.LEFT_SHIN)])
                + vector_length(rig.offsets[names.index(Joint.LEFT_FOOT)]),
                vector_length(rig.offsets[names.index(Joint.RIGHT_SHIN)])
                + vector_length(rig.offsets[names.index(Joint.RIGHT_FOOT)]),
            ]
        )
    )
    if length <= 0:
        raise ValueError(INVALID_LEG_LENGTH)
    return length


def solve_pose(
    rig: Skeleton,
    points: dict[Joint, NDArray[float64]],
    fps: int,
    scale: float,
    *,
    calibrate_upper_body: bool = False,
) -> Animation:
    """Drive corresponding directions on a fixed-length source or target rig.

    :param rig: Parent-first hierarchy with authored local joint axes.
    :type rig: Skeleton
    :param points: Anatomically labelled source observations.
    :type points: dict[Joint, NDArray[float64]]
    :param fps: Motion frame rate.
    :type fps: int
    :param scale: Ratio of target and source leg lengths for root motion.
    :type scale: float
    :param calibrate_upper_body: Use rig neck and measured collar variation.
    :type calibrate_upper_body: bool
    :return: Reconstructed local pose and world root path.
    :rtype: Animation
    """
    names: tuple[str, ...] = tuple(map(short_name, rig.names))
    if names[0] != Joint.HIPS or not points.keys() <= set(names):
        raise ValueError(UNSUPPORTED_RIG)
    root_positions: NDArray[float64] = points[Joint.HIPS] * scale
    frame_count: int = len(root_positions)
    rotations: NDArray[float64] = empty(
        (frame_count, len(names), 4), dtype=float64
    )
    orientations: list[Rotation] = [fit_pelvis(rig, points, names)]
    rotations[:, 0] = orientations[0].as_quat()
    for index, name in enumerate(names[1:], start=1):
        parent: Rotation = orientations[rig.parents[index]]
        bind: Rotation = Rotation.from_quat(rig.rotations[index])
        child: Joint | None = AIM_CHILDREN.get(name)
        world: Rotation = parent * bind
        if calibrate_upper_body and name == Joint.NECK:
            child = None
        if child is not None:
            aim: NDArray[float64] = points[child] - points[Joint(name)]
            if calibrate_upper_body and name in COLLAR_ARMS:
                world = parent * collar_swing(parent, aim) * bind
            else:
                rest_direction: NDArray[float64] = apply_rotation(
                    world, rig.offsets[names.index(child)]
                )
                world = align_directions(rest_direction, aim) * world
        rotations[:, index] = (parent.inv() * world).as_quat()
        orientations.append(world)
    return Animation(
        skeleton=rig,
        rotations=rotations,
        root_positions=root_positions,
        fps=fps,
    )


def collar_swing(parent: Rotation, aim: NDArray[float64]) -> Rotation:
    """Transfer clavicle variation around the rig's authored collar pose.

    :param parent: World rotation of the upper chest per frame.
    :type parent: Rotation
    :param aim: Captured direction from the estimated collar to the arm.
    :type aim: NDArray[float64]
    :return: Motion relative to the median captured collar direction.
    :rtype: Rotation
    """
    local: NDArray[float64] = apply_rotation(parent.inv(), aim)
    reference: NDArray[float64] = broadcast_to(
        median(local, axis=0), local.shape
    )
    return align_directions(reference, local)


def fit_pelvis(
    rig: Skeleton,
    points: dict[Joint, NDArray[float64]],
    names: tuple[str, ...],
) -> Rotation:
    """Align the rig's authored pelvis basis to the measured hip direction.

    :param rig: Original skeletal bind pose.
    :type rig: Skeleton
    :param points: Anatomically labelled source observations.
    :type points: dict[Joint, NDArray[float64]]
    :param names: Canonical joint names in rig order.
    :type names: tuple[str, ...]
    :return: World orientation of the pelvis for every frame.
    :rtype: Rotation
    """
    positions, _ = world_pose(rest_pose(rig))
    lateral: NDArray[float64] = (
        points[Joint.LEFT_THIGH] - points[Joint.RIGHT_THIGH]
    )
    rest_lateral: NDArray[float64] = (
        positions[0, names.index(Joint.LEFT_THIGH)]
        - positions[0, names.index(Joint.RIGHT_THIGH)]
    )
    up: NDArray[float64] = asarray(UP_VECTOR, dtype=float64)
    bind_basis: Rotation = body_basis(rest_lateral, up)
    return (
        body_basis(lateral, up)
        * bind_basis.inv()
        * Rotation.from_quat(rig.rotations[0])
    )
