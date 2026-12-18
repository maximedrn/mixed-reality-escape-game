"""Verify aim in world coordinates with the rig's authored head axes."""

from math import sqrt
from typing import Final

from numpy import array, asarray, float64, repeat
from numpy.testing import assert_allclose, assert_array_equal
from numpy.typing import NDArray
from scipy.spatial.transform import Rotation

from mocap_retarget.models.skeleton import Animation, Skeleton
from mocap_retarget.services.geometry import EPSILON
from mocap_retarget.services.head_alignment import set_forward_gaze
from mocap_retarget.services.skeleton import rest_pose, world_pose
from mocap_retarget.utils.constants import FRONT_VECTOR, MODEL_FPS, Joint

NECK: Final[int] = 2
HEAD: Final[int] = 3
UNCHANGED: Final[list[int]] = [0, 1, 4]
ELEVATION_DEG: Final[float] = -30
BIND_HEAD_PITCH_DEG: Final[float] = 35
PITCH_AXIS: Final[str] = "X"


def test_forward_gaze_aims_in_the_pelvis_heading() -> None:
    """Keep the chosen elevation as the pelvis turns and the torso bends.

    :return: None.
    :rtype: None
    """
    bind: NDArray[float64] = Rotation.identity(5).as_quat()
    bind[HEAD] = Rotation.from_euler(
        PITCH_AXIS, BIND_HEAD_PITCH_DEG, degrees=True
    ).as_quat()
    rig: Skeleton = Skeleton(
        names=(
            Joint.HIPS,
            Joint.SPINE,
            Joint.NECK,
            Joint.HEAD,
            Joint.LEFT_ARM,
        ),
        parents=(-1, 0, 1, NECK, 1),
        offsets=array(
            [[0, 1, 0], [0, 0.2, 0], [0, 0.3, 0], [0, 0.1, 0], [0.2, 0, 0]]
        ),
        rotations=bind,
    )
    local: NDArray[float64] = repeat(bind[None], 2, axis=0)
    local[:, 0] = Rotation.from_euler("Y", [[0], [90]], degrees=True).as_quat()
    local[:, 1] = Rotation.from_euler(
        PITCH_AXIS, [[65], [75]], degrees=True
    ).as_quat()
    motion: Animation = Animation(
        skeleton=rig,
        rotations=local,
        root_positions=array([[0, 1, 0], [0, 1, 0.1]]),
        fps=MODEL_FPS,
    )

    corrected: Animation = set_forward_gaze(motion, ELEVATION_DEG)

    _, orientation = world_pose(corrected)
    _, rest = world_pose(rest_pose(rig))
    face: NDArray[float64] = asarray(FRONT_VECTOR, dtype=float64)
    assert_allclose(
        (orientation[HEAD] * rest[HEAD][0].inv()).apply(face),
        [[0, -0.5, sqrt(3) / 2], [sqrt(3) / 2, -0.5, 0]],
        atol=EPSILON,
    )
    assert_array_equal(corrected.rotations[:, UNCHANGED], local[:, UNCHANGED])
    assert_array_equal(corrected.root_positions, motion.root_positions)
