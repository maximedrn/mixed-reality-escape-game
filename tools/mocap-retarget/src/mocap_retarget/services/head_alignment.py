"""Distribute the desired face orientation across the neck and head."""

from typing import Final

from numpy import asarray, cross, deg2rad, float64
from numpy.typing import NDArray
from scipy.spatial.transform import Rotation

from mocap_retarget.models.capture import Capture
from mocap_retarget.models.skeleton import Animation, Skeleton
from mocap_retarget.services.anatomical_legs import facing
from mocap_retarget.services.body import landmark
from mocap_retarget.services.geometry import body_basis
from mocap_retarget.services.skeleton import rest_pose, short_name, world_pose
from mocap_retarget.utils.constants import (
    LEFT_EAR_LANDMARK,
    LEFTWARD_VECTOR,
    NOSE_LANDMARK,
    RIGHT_EAR_LANDMARK,
    ROTATIONS_FIELD,
    UP_VECTOR,
    Joint,
)

NECK_AIM_FRACTION: Final = 0.35


def set_captured_head(animation: Animation, capture: Capture) -> Animation:
    """Drive head aim using the nose and ears measured in the capture.

    :param animation: Motion to update in the target rig's local bases.
    :type animation: Animation
    :param capture: Cleaned and leveled capture at the animation rate.
    :type capture: Capture
    :return: Animation with captured head aim on the authored head bind axes.
    :rtype: Animation
    """
    left: NDArray[float64] = landmark(capture, LEFT_EAR_LANDMARK)
    right: NDArray[float64] = landmark(capture, RIGHT_EAR_LANDMARK)
    face: NDArray[float64] = (
        landmark(capture, NOSE_LANDMARK) - (left + right) / 2
    )
    lateral: NDArray[float64] = left - right
    basis: Rotation = body_basis(lateral, cross(face, lateral))
    rig: Skeleton = animation.skeleton
    names: tuple[str, ...] = tuple(map(short_name, rig.names))
    head: int = names.index(Joint.HEAD)
    _, model_world = world_pose(animation)
    _, bind_world = world_pose(rest_pose(rig))
    desired: Rotation = basis * bind_world[head]
    return _aim_head(animation, model_world, head, desired)


def set_forward_gaze(animation: Animation, elevation_deg: float) -> Animation:
    """Aim the bind face forward relative to the pelvis's horizontal heading.

    :param animation: Motion to update in the target rig's local bases.
    :type animation: Animation
    :param elevation_deg: Angle above the horizontal in degrees.
    :type elevation_deg: float
    :return: Animation with the gaze directed forward.
    :rtype: Animation
    """
    rig: Skeleton = animation.skeleton
    names: tuple[str, ...] = tuple(map(short_name, rig.names))
    head: int = names.index(Joint.HEAD)
    hips: int = names.index(Joint.HIPS)
    _, model_world = world_pose(animation)
    _, bind_world = world_pose(rest_pose(rig))
    up: NDArray[float64] = asarray(UP_VECTOR, dtype=float64)
    heading: NDArray[float64] = facing(model_world[hips], bind_world[hips][0])
    yaw: Rotation = body_basis(cross(up, heading), up)
    pitch: Rotation = Rotation.from_rotvec(
        -deg2rad(elevation_deg) * asarray(LEFTWARD_VECTOR, dtype=float64)
    )
    desired: Rotation = yaw * pitch * bind_world[head][0]
    return _aim_head(animation, model_world, head, desired)


def _aim_head(
    animation: Animation,
    model_world: list[Rotation],
    head: int,
    desired: Rotation,
) -> Animation:
    """Share the head orientation correction with its parent neck joint.

    :param animation: Motion before aim correction.
    :type animation: Animation
    :param model_world: Animated world orientations before aim correction.
    :type model_world: list[Rotation]
    :param head: Index of the head joint.
    :type head: int
    :param desired: Target world orientation per frame.
    :type desired: Rotation
    :return: Motion with new neck and head rotations.
    :rtype: Animation
    """
    neck: int = animation.skeleton.parents[head]
    torso: Rotation = model_world[animation.skeleton.parents[neck]]
    delta: Rotation = desired * model_world[head].inv()
    neck_world: Rotation = (
        Rotation.from_rotvec(delta.as_rotvec() * NECK_AIM_FRACTION)
        * model_world[neck]
    )
    rotations: NDArray[float64] = animation.rotations.copy()
    rotations[:, neck] = (torso.inv() * neck_world).as_quat()
    rotations[:, head] = (neck_world.inv() * desired).as_quat()
    return animation.model_copy(update={ROTATIONS_FIELD: rotations})
