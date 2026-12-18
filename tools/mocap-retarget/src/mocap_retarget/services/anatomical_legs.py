"""Solve hips, knees and feet in the monster's anatomical bases."""

from numpy import (
    arctan2,
    argmin,
    asarray,
    bool_,
    clip,
    cos,
    cross,
    eye,
    float64,
    sin,
    where,
)
from numpy.linalg import norm
from numpy.typing import NDArray
from scipy.ndimage import gaussian_filter1d
from scipy.spatial.transform import Rotation

from mocap_retarget.models.skeleton import Animation, Skeleton
from mocap_retarget.services.geometry import (
    EPSILON,
    apply_rotation,
    body_basis,
    directions,
    fit_knee,
    vector_length,
)
from mocap_retarget.services.skeleton import rest_pose, short_name, world_pose
from mocap_retarget.utils.constants import (
    AIM_CHILDREN,
    FOOT_PITCH_DOWN_LIMIT_RAD,
    FOOT_PITCH_UP_LIMIT_RAD,
    FOOT_POSE_SMOOTH_FRAMES,
    FOOT_YAW_LIMIT_RAD,
    FRONT_VECTOR,
    INPLACE_AXES,
    LEFTWARD_VECTOR,
    LEGS,
    ROTATIONS_FIELD,
)

type Points = NDArray[float64]
type WorldPose = tuple[Points, list[Rotation]]


def anatomical_knee(
    hip: Points, ankle: Points, forward: Points, upper: float, lower: float
) -> tuple[Points, Points, Points]:
    """Use the pelvis-facing pole even as the knee passes through extension.

    :param hip: Hip positions per frame.
    :type hip: Points
    :param ankle: Requested ankle positions.
    :type ankle: Points
    :param forward: World-facing pole directions from the pelvis orientation.
    :type forward: Points
    :param upper: Length of the thigh.
    :type upper: float
    :param lower: Length of the shin.
    :type lower: float
    :return: Solved knee, reached ankle and lateral hinge axis.
    :rtype: tuple[Points, Points, Points]
    """
    knee, end = fit_knee(hip, hip + forward, ankle, upper, lower)
    side: Points = directions(cross(hip - end, knee - hip))
    return knee, end, side


def facing(current: Rotation, bind: Rotation) -> Points:
    """Get a horizontal forward vector from authored pelvis axes.

    :param current: Current world orientation of the pelvis.
    :type current: Rotation
    :param bind: Corresponding authored world orientation.
    :type bind: Rotation
    :return: World-facing direction at every frame.
    :rtype: Points
    """
    vector: Points = apply_rotation(
        current * bind.inv(), asarray(FRONT_VECTOR, dtype=float64)
    )
    vector[:, 1] = 0
    return directions(vector)


def foot_pitch(aim: Points, bind_aim: Points) -> Points:
    """Measure pitch relative to the real rig's flat sole bind orientation.

    :param aim: Animated ankle-to-toe world vectors.
    :type aim: Points
    :param bind_aim: Authored ankle-to-toe vector in the rest pose.
    :type bind_aim: Points
    :return: Pitch relative to the flat bind foot in radians.
    :rtype: Points
    """
    horizontal: Points = norm(aim[:, INPLACE_AXES], axis=1)
    base: float = float(
        arctan2(bind_aim[1], vector_length(bind_aim[list(INPLACE_AXES)]))
    )
    return arctan2(aim[:, 1], horizontal) - base


def foot_orientation(
    pelvis_forward: Points,
    aim: Points,
    bind_aim: Points,
    bind_rotation: Rotation,
    stance: NDArray[bool_],
) -> Rotation:
    """Control foot yaw and pitch without preserving the codec's axial roll.

    :param pelvis_forward: Stable yaw reference from the hips.
    :type pelvis_forward: Points
    :param aim: Foot direction of the decoded movement.
    :type aim: Points
    :param bind_aim: Rest direction of the foot before posing.
    :type bind_aim: Points
    :param bind_rotation: Foot's original world rest orientation.
    :type bind_rotation: Rotation
    :param stance: Captured support intervals for this foot.
    :type stance: NDArray[bool_]
    :return: Roll-free foot orientation with flat soles in stance.
    :rtype: Rotation
    """
    yaw_base: float = float(arctan2(bind_aim[0], bind_aim[2]))
    root_yaw: Points = arctan2(pelvis_forward[:, 0], pelvis_forward[:, 2])
    delta: Points = arctan2(aim[:, 0], aim[:, 2]) - (root_yaw + yaw_base)
    yaw: Points = root_yaw + clip(
        arctan2(sin(delta), cos(delta)),
        -FOOT_YAW_LIMIT_RAD,
        FOOT_YAW_LIMIT_RAD,
    )
    support: Points = gaussian_filter1d(
        asarray(stance, dtype=float64), sigma=FOOT_POSE_SMOOTH_FRAMES
    )
    pitch: Points = clip(
        foot_pitch(aim, bind_aim),
        -FOOT_PITCH_DOWN_LIMIT_RAD,
        FOOT_PITCH_UP_LIMIT_RAD,
    ) * (1 - support)
    yaw_axes: Points = asarray((0, 1, 0), dtype=float64)
    pitch_axes: Points = asarray(LEFTWARD_VECTOR, dtype=float64)
    return (
        Rotation.from_rotvec(yaw[:, None] * yaw_axes)
        * Rotation.from_rotvec(-pitch[:, None] * pitch_axes)
        * bind_rotation
    )


def stabilize_feet(
    animation: Animation, contacts: NDArray[bool_]
) -> Animation:
    """Replace foot wobble before computing the skinned sole targets.

    :param animation: Decoded and retargeted local glTF motion.
    :type animation: Animation
    :param contacts: Observed left and right plant flags.
    :type contacts: NDArray[bool_]
    :return: Motion with stable foot twist and grounded stance pitch.
    :rtype: Animation
    """
    rig: Skeleton = animation.skeleton
    positions, world = world_pose(animation)
    neutral, bind = world_pose(rest_pose(rig))
    names: tuple[str, ...] = tuple(map(short_name, rig.names))
    forward: Points = facing(world[0], bind[0][0])
    rotations: Points = animation.rotations.copy()
    for side, (_, _, foot, _, _) in enumerate(LEGS):
        ankle: int = names.index(foot)
        toe: int = names.index(AIM_CHILDREN[foot])
        target: Rotation = foot_orientation(
            forward,
            positions[:, toe] - positions[:, ankle],
            neutral[0, toe] - neutral[0, ankle],
            bind[ankle][0],
            contacts[:, side],
        )
        rotations[:, ankle] = (
            world[rig.parents[ankle]].inv() * target
        ).as_quat()
    return animation.model_copy(update={ROTATIONS_FIELD: rotations})


def limb_basis(lateral: Points, segment: Points) -> Rotation:
    """Align the anatomical vertical axis to the exact bone segment.

    :param lateral: Approximate leftward axis of the knee hinge.
    :type lateral: Points
    :param segment: Bone direction towards its proximal joint.
    :type segment: Points
    :return: Limb orientation with its lateral axis perpendicular to the bone.
    :rtype: Rotation
    """
    vertical: Points = directions(segment)
    forward: Points = cross(lateral, vertical)
    fallback: Points = eye(3)[argmin(abs(vertical), axis=-1)]
    forward = where(
        norm(forward, axis=-1, keepdims=True) > EPSILON,
        forward,
        cross(fallback, vertical),
    )
    return body_basis(cross(vertical, forward), vertical)


def fitted_leg(
    rig: Skeleton,
    pose: WorldPose,
    neutral: WorldPose,
    chain: tuple[int, int, int],
    goal: Points,
) -> tuple[Rotation, Rotation, Rotation]:
    """Place an intact knee hinge between the authored hip and ankle axes.

    :param rig: Original hierarchy and local rest transforms.
    :type rig: Skeleton
    :param pose: Current global positions and orientations.
    :type pose: WorldPose
    :param neutral: Authored global positions and orientations.
    :type neutral: WorldPose
    :param chain: Indices of thigh, shin and foot in the rig.
    :type chain: tuple[int, int, int]
    :param goal: World ankle target at every frame.
    :type goal: Points
    :return: The three corrected local rotations in chain order.
    :rtype: tuple[Rotation, Rotation, Rotation]
    """
    hip, knee, ankle = chain
    positions, world = pose
    rest, bind = neutral
    pole: Points = facing(world[0], bind[0][0])
    bend, end, side = anatomical_knee(
        positions[:, hip],
        goal,
        pole,
        vector_length(rig.offsets[knee]),
        vector_length(rig.offsets[ankle]),
    )
    hip_basis: Rotation = limb_basis(
        asarray(LEFTWARD_VECTOR, dtype=float64), rest[0, hip] - rest[0, knee]
    )
    knee_basis: Rotation = limb_basis(
        asarray(LEFTWARD_VECTOR, dtype=float64), rest[0, knee] - rest[0, ankle]
    )
    upper: Rotation = (
        limb_basis(side, positions[:, hip] - bend)
        * hip_basis.inv()
        * bind[hip][0]
    )
    lower: Rotation = (
        limb_basis(side, bend - end) * knee_basis.inv() * bind[knee][0]
    )
    return (
        world[rig.parents[hip]].inv() * upper,
        upper.inv() * lower,
        lower.inv() * world[ankle],
    )


def solve_anatomical_legs(
    animation: Animation, targets: tuple[Points, Points]
) -> Animation:
    """Apply the stable hinge solve for both supporting leg chains.

    :param animation: Motion with the corrected world pelvis and foot yaw.
    :type animation: Animation
    :param targets: Left and right world ankle targets per frame.
    :type targets: tuple[Points, Points]
    :return: Original rig pose with temporally stable planted leg bends.
    :rtype: Animation
    """
    rig: Skeleton = animation.skeleton
    names: tuple[str, ...] = tuple(map(short_name, rig.names))
    pose: WorldPose = world_pose(animation)
    neutral: WorldPose = world_pose(rest_pose(rig))
    rotations: Points = animation.rotations.copy()
    for (hip, knee, foot, _, _), goal in zip(LEGS, targets, strict=True):
        chain: tuple[int, int, int] = (
            names.index(hip),
            names.index(knee),
            names.index(foot),
        )
        for joint, rotation in zip(
            chain, fitted_leg(rig, pose, neutral, chain, goal), strict=True
        ):
            rotations[:, joint] = rotation.as_quat()
    return animation.model_copy(update={ROTATIONS_FIELD: rotations})
