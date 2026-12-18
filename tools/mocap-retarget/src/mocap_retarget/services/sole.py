"""Keep the original monster's skinned soles on the calibrated floor."""

from numpy import (
    arange,
    asarray,
    bool_,
    clip,
    float64,
    int64,
    isin,
    maximum,
    median,
    minimum,
    quantile,
    sqrt,
    zeros,
)
from numpy.linalg import norm
from numpy.typing import NDArray
from pydantic import BaseModel, TypeAdapter
from scipy.ndimage import gaussian_filter1d
from scipy.spatial.transform import Rotation
from src.services.glb import Glb

from mocap_retarget.models.skeleton import Animation, Skeleton
from mocap_retarget.services.anatomical_legs import (
    solve_anatomical_legs,
    stabilize_feet,
)
from mocap_retarget.services.contacts import planted_ranges
from mocap_retarget.services.geometry import apply_rotation, vector_length
from mocap_retarget.services.skeleton import rest_pose, short_name, world_pose
from mocap_retarget.utils.constants import (
    AIM_CHILDREN,
    INPLACE_AXES,
    LEGS,
    MESHES_KEY,
    ROOT_POSITIONS_FIELD,
    SOLE_BLEND_FRAMES,
    SOLE_DISTANCE_EPSILON_M,
    SOLE_FLOOR_MARGIN_M,
    SOLE_JOINT_ATTRIBUTE,
    SOLE_LOW_VERTEX_QUANTILE,
    SOLE_MAX_PELVIS_DROP_M,
    SOLE_POSITION_ATTRIBUTE,
    SOLE_REACH_MARGIN_M,
    SOLE_ROOT_SMOOTH_FRAMES,
    SOLE_WEIGHT_ATTRIBUTE,
    SOLE_WEIGHT_THRESHOLD,
    STEP_PELVIS_BEND_M,
)
from mocap_retarget.utils.messages import SOLE_MESH_FORMAT

type SolePair = tuple[NDArray[float64], NDArray[float64]]


class SkinnedPrimitive(BaseModel):
    """Accessor indices from one standard skinned glTF primitive."""

    attributes: dict[str, int]


class SkinnedMesh(BaseModel):
    """One glTF mesh containing a list of skinned primitives."""

    primitives: list[SkinnedPrimitive]


def sample_soles(model: Glb, rig: Skeleton) -> SolePair:
    """Find resting low vertices controlled by each foot and toe bone.

    :param model: Target skin in its original bind pose.
    :type model: Glb
    :param rig: Original target joint hierarchy.
    :type rig: Skeleton
    :return: Left and right mesh samples in each foot's local axes.
    :rtype: SolePair
    """
    try:
        meshes: list[SkinnedMesh] = TypeAdapter(
            list[SkinnedMesh]
        ).validate_python(model.data.model_dump().get(MESHES_KEY))
        primitive: dict[str, int] = meshes[0].primitives[0].attributes
        positions: NDArray[float64] = asarray(
            model.accessor(primitive[SOLE_POSITION_ATTRIBUTE]), dtype=float64
        )
        joints: NDArray[int64] = asarray(
            model.accessor(primitive[SOLE_JOINT_ATTRIBUTE]), dtype=int64
        )
        weights: NDArray[float64] = asarray(
            model.accessor(primitive[SOLE_WEIGHT_ATTRIBUTE]), dtype=float64
        )
    except (IndexError, KeyError, TypeError) as error:
        raise ValueError(SOLE_MESH_FORMAT) from error
    indices: list[int] = model.data.skins[0].joints
    world_positions, orientations = world_pose(rest_pose(rig))
    names: tuple[str, ...] = tuple(map(short_name, rig.names))
    samples: list[NDArray[float64]] = []
    for _, _, foot, _, _ in LEGS:
        joint: int = names.index(foot)
        toe: int = names.index(AIM_CHILDREN[foot])
        ids: list[int] = [
            indices.index(model.by_name[rig.names[column]])
            for column in (joint, toe)
        ]
        selection: NDArray[bool_] = (weights * isin(joints, ids)).sum(
            axis=1
        ) > SOLE_WEIGHT_THRESHOLD * weights.sum(axis=1)
        vertices: NDArray[float64] = positions[selection]
        if vertices.size == 0:
            raise ValueError(SOLE_MESH_FORMAT)
        low: NDArray[float64] = vertices[
            vertices[:, 1]
            <= quantile(vertices[:, 1], SOLE_LOW_VERTEX_QUANTILE)
        ]
        samples.append(
            apply_rotation(
                orientations[joint][0].inv(), low - world_positions[0, joint]
            )
        )
    return samples[0], samples[1]


def stance_weight(span: slice, count: int) -> NDArray[float64]:
    """Feather motion into and out of a detected support interval.

    :param span: Contiguous left or right contact.
    :type span: slice
    :param count: Total take frames.
    :type count: int
    :return: Smooth lock weights for the selected interval only.
    :rtype: NDArray[float64]
    """
    length: int = int(span.stop) - int(span.start)
    index: NDArray[float64] = arange(length, dtype=float64)
    weights: NDArray[float64] = zeros(length, dtype=float64) + 1
    if span.start > 0:
        weights = minimum(weights, (index + 1) / (SOLE_BLEND_FRAMES + 1))
    if span.stop < count:
        weights = minimum(weights, (length - index) / (SOLE_BLEND_FRAMES + 1))
    return weights * weights * (3 - 2 * weights)


def ground_ankles(
    placement: NDArray[float64],
    orientation: Rotation,
    samples: NDArray[float64],
    contacts: NDArray[bool_],
    *,
    relative_clearance: bool = False,
) -> NDArray[float64]:
    """Set each planted foot's ankle height from its lowest skinned point.

    :param placement: World ankle targets with absolute or relative Y.
    :type placement: NDArray[float64]
    :param orientation: The current world ankle orientations.
    :type orientation: Rotation
    :param samples: Low foot vertices expressed relative to that ankle.
    :type samples: NDArray[float64]
    :param contacts: The measured stance mask for this foot.
    :type contacts: NDArray[bool_]
    :param relative_clearance: Whether Y is clearance above a flat floor.
    :type relative_clearance: bool
    :return: Goals preserving swing and keeping supporting soles near ground.
    :rtype: NDArray[float64]
    """
    matrix: NDArray[float64] = asarray(orientation.as_matrix(), dtype=float64)
    floor_height: NDArray[float64] = SOLE_FLOOR_MARGIN_M - (
        matrix[:, 1] @ samples.T
    ).min(axis=1)
    goal: NDArray[float64] = placement.copy()
    goal[:, 1] = (
        floor_height + goal[:, 1]
        if relative_clearance
        else maximum(goal[:, 1], floor_height)
    )
    for support in planted_ranges(contacts):
        fixed: NDArray[float64] = asarray(
            median(goal[support], axis=0), dtype=float64
        )
        desired: NDArray[float64] = (
            zeros(goal[support].shape, dtype=float64) + fixed
        )
        desired[:, 1] = floor_height[support]
        goal[support] += stance_weight(support, len(goal))[:, None] * (
            desired - goal[support]
        )
    return goal


def reach_drop(
    hip: NDArray[float64], targets: NDArray[float64], leg: float
) -> NDArray[float64]:
    """Estimate the pelvis drop needed to reach the support goals.

    :param hip: Current thigh head positions.
    :type hip: NDArray[float64]
    :param targets: Desired ankle positions.
    :type targets: NDArray[float64]
    :param leg: Combined lengths of the thigh and shin.
    :type leg: float
    :return: Nonnegative height offsets required by the leg reach.
    :rtype: NDArray[float64]
    """
    delta: NDArray[float64] = hip - targets
    horizontal: NDArray[float64] = norm(delta[:, INPLACE_AXES], axis=1)
    span: NDArray[float64] = sqrt(
        maximum((leg - SOLE_REACH_MARGIN_M) ** 2 - horizontal**2, 0)
    )
    return clip(delta[:, 1] - span, 0, SOLE_MAX_PELVIS_DROP_M)


def authored_height(rig: Skeleton, samples: SolePair) -> float:
    """Get the authored pelvis height when both soles rest on the ground.

    :param rig: Original target hierarchy and bind transforms.
    :type rig: Skeleton
    :param samples: Low skinned vertices expressed relative to each foot.
    :type samples: SolePair
    :return: Vertical distance from the lowest sole to the pelvis.
    :rtype: float
    """
    rest, bind = world_pose(rest_pose(rig))
    names: tuple[str, ...] = tuple(map(short_name, rig.names))
    heights: list[float] = []
    for side, (_, _, foot, _, _) in enumerate(LEGS):
        index: int = names.index(foot)
        surface: NDArray[float64] = apply_rotation(
            bind[index][0], samples[side]
        )
        heights.append(float(rest[0, index, 1] + surface[:, 1].min()))
    return float(rest[0, 0, 1]) - min(heights)


def clamp_stride(
    hip: NDArray[float64], targets: NDArray[float64], leg: float
) -> NDArray[float64]:
    """Shorten unreachable steps horizontally while preserving sole height.

    :param hip: Current thigh head positions.
    :type hip: NDArray[float64]
    :param targets: World ankle targets at the desired ground clearance.
    :type targets: NDArray[float64]
    :param leg: Combined lengths of the thigh and shin.
    :type leg: float
    :return: Closest planar targets within the comfortable extension limit.
    :rtype: NDArray[float64]
    """
    axes: list[int] = list(INPLACE_AXES)
    planar: NDArray[float64] = targets[:, axes] - hip[:, axes]
    vertical: NDArray[float64] = targets[:, 1] - hip[:, 1]
    radius: NDArray[float64] = sqrt(
        maximum((leg - SOLE_REACH_MARGIN_M) ** 2 - vertical**2, 0)
    )
    weight: NDArray[float64] = minimum(
        radius / maximum(norm(planar, axis=1), SOLE_DISTANCE_EPSILON_M), 1
    )
    fitted: NDArray[float64] = targets.copy()
    fitted[:, axes] = hip[:, axes] + planar * weight[:, None]
    return fitted


def reachable_steps(
    animation: Animation,
    contacts: NDArray[bool_],
    samples: SolePair,
    placement: NDArray[float64],
) -> tuple[Animation, SolePair]:
    """Keep the pelvis smooth and limit steps to the target leg length.

    :param animation: Motion with stable foot twist and nominal height.
    :type animation: Animation
    :param contacts: Support mask used to anchor each sole.
    :type contacts: NDArray[bool_]
    :param samples: Low skinned vertices expressed relative to each foot.
    :type samples: SolePair
    :param placement: World planar ankle positions and vertical clearance.
    :type placement: NDArray[float64]
    :return: Updated pelvis motion and reachable world ankle targets.
    :rtype: tuple[Animation, SolePair]
    """
    rig: Skeleton = animation.skeleton
    names: tuple[str, ...] = tuple(map(short_name, rig.names))
    positions, orientations = world_pose(animation)
    hips: list[NDArray[float64]] = []
    legs: list[float] = []
    goals: list[NDArray[float64]] = []
    drop: NDArray[float64] = zeros(len(positions), dtype=float64)
    for side, (upper, lower, foot, _, _) in enumerate(LEGS):
        ankle: int = names.index(foot)
        hips.append(positions[:, names.index(upper)].copy())
        legs.append(
            vector_length(rig.offsets[names.index(lower)])
            + vector_length(rig.offsets[ankle])
        )
        goals.append(
            ground_ankles(
                placement[:, side],
                orientations[ankle],
                samples[side],
                contacts[:, side],
                relative_clearance=True,
            )
        )
        drop = maximum(drop, reach_drop(hips[-1], goals[-1], legs[-1]))
    lower_pelvis: NDArray[float64] = gaussian_filter1d(
        drop, sigma=SOLE_ROOT_SMOOTH_FRAMES
    )
    root: NDArray[float64] = animation.root_positions.copy()
    root[:, 1] -= lower_pelvis
    for side, hip in enumerate(hips):
        hip[:, 1] -= lower_pelvis
        goals[side] = clamp_stride(hip, goals[side], legs[side])
    return animation.model_copy(update={ROOT_POSITIONS_FIELD: root}), (
        goals[0],
        goals[1],
    )


def ground_soles(
    animation: Animation,
    contacts: NDArray[bool_],
    samples: SolePair,
    placement: NDArray[float64],
) -> Animation:
    """Align supporting feet to ground and preserve the original timing.

    :param animation: Retargeted motion with its temporary world root path.
    :type animation: Animation
    :param contacts: Measured left and right stance masks.
    :type contacts: NDArray[bool_]
    :param samples: Rest sole mesh vertices of the left and right foot.
    :type samples: SolePair
    :param placement: World planar ankle positions and vertical clearance.
    :type placement: NDArray[float64]
    :return: World motion with supporting feet and feasible pelvis height.
    :rtype: Animation
    """
    animation = stabilize_feet(animation, contacts)
    root: NDArray[float64] = animation.root_positions.copy()
    root[:, 1] += (
        authored_height(animation.skeleton, samples)
        - STEP_PELVIS_BEND_M
        - median(root[:, 1])
    )
    animation = animation.model_copy(update={ROOT_POSITIONS_FIELD: root})
    adjusted, goals = reachable_steps(animation, contacts, samples, placement)
    return solve_anatomical_legs(adjusted, goals)
