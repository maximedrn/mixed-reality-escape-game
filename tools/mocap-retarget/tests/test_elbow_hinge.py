"""Verify that elbow roll correction preserves the captured action."""

from typing import Final

from numpy import array, asarray, float64, repeat
from numpy.testing import assert_allclose, assert_array_equal
from numpy.typing import NDArray
from scipy.spatial.transform import Rotation

from mocap_retarget.models.skeleton import Animation, Skeleton
from mocap_retarget.services.elbow_hinge import stabilize_elbow
from mocap_retarget.services.geometry import EPSILON
from mocap_retarget.services.skeleton import world_pose
from mocap_retarget.utils.constants import Joint

ARM: Final[int] = 1
FOREARM: Final[int] = 2
HAND: Final[int] = 3
FRAME_COUNT: Final[int] = 5
FPS: Final[int] = 10
FIRST_UNCORRECTED_FRAME: Final[int] = 3
FULL_WEIGHT_FRAMES: Final[int] = 2
BIND_NORMAL: Final[tuple[float, float, float]] = (0, 0, 1)
BIND_FLEXION_DEG: Final[int] = 35
UPPER_ROLL_DEG: Final[int] = 120
HAND_YAW_DEG: Final[int] = 30
Y_AXIS: Final[str] = "Y"


def _twisted_arm_motion() -> Animation:
    """Create an arm whose bones have independent roll around their axes.

    :return: Five translated and turned poses with the same elbow bend.
    :rtype: Animation
    """
    bind: NDArray[float64] = Rotation.identity(6).as_quat()
    bind[FOREARM] = Rotation.from_euler(
        "Z", BIND_FLEXION_DEG, degrees=True
    ).as_quat()
    rig: Skeleton = Skeleton(
        names=(
            Joint.HIPS,
            Joint.RIGHT_ARM,
            Joint.RIGHT_FOREARM,
            Joint.RIGHT_HAND,
            "RightHandIndex1",
            Joint.RIGHT_FOOT,
        ),
        parents=(-1, 0, ARM, FOREARM, HAND, 0),
        offsets=array(
            [
                [0.0, 0.9, 0.0],
                [-0.2, 0.4, 0.0],
                [-0.25, 0.0, 0.0],
                [-0.23, 0.0, 0.0],
                [-0.05, 0.0, 0.02],
                [-0.18, -0.9, 0.0],
            ],
            dtype=float64,
        ),
        rotations=bind,
    )
    upper: Rotation = Rotation.from_euler("X", UPPER_ROLL_DEG, degrees=True)
    lower: Rotation = Rotation.from_euler("ZX", [75, -55], degrees=True)
    local: NDArray[float64] = repeat(bind[None], FRAME_COUNT, axis=0)
    local[:, 0] = Rotation.from_euler(
        Y_AXIS, [[10], [20], [30], [40], [50]], degrees=True
    ).as_quat()
    local[:, ARM] = upper.as_quat()
    local[:, FOREARM] = (upper.inv() * lower).as_quat()
    local[:, HAND] = Rotation.from_euler(
        Y_AXIS, HAND_YAW_DEG, degrees=True
    ).as_quat()
    return Animation(
        skeleton=rig,
        rotations=local,
        root_positions=array(
            [
                [0.0, 0.9, 0.0],
                [0.1, 0.9, 0.0],
                [0.2, 0.9, 0.0],
                [0.3, 0.9, 0.0],
                [0.4, 0.9, 0.0],
            ],
            dtype=float64,
        ),
        fps=FPS,
    )


def test_stabilize_elbow_corrects_roll_without_moving_wrist() -> None:
    """Align the hinge during the opening and retain the hand and foot pose.

    :return: None.
    :rtype: None
    """
    motion: Animation = _twisted_arm_motion()
    before_points, before = world_pose(motion)
    corrected: Animation = stabilize_elbow(
        motion, 1, FIRST_UNCORRECTED_FRAME / FPS
    )
    after_points, after = world_pose(corrected)

    normal: NDArray[float64] = asarray(BIND_NORMAL, dtype=float64)
    expected: NDArray[float64] = asarray(before[0].apply(normal))
    for joint in (ARM, FOREARM):
        assert_allclose(
            after[joint][:FULL_WEIGHT_FRAMES].apply(normal),
            expected[:FULL_WEIGHT_FRAMES],
            atol=EPSILON,
        )
        assert_allclose(
            after[joint][FIRST_UNCORRECTED_FRAME:].as_matrix(),
            before[joint][FIRST_UNCORRECTED_FRAME:].as_matrix(),
            atol=EPSILON,
        )
    assert_allclose(after_points, before_points, atol=EPSILON)
    assert_allclose(
        after[HAND].as_matrix(), before[HAND].as_matrix(), atol=EPSILON
    )
    assert_array_equal(corrected.rotations[:, 4:], motion.rotations[:, 4:])
    assert_array_equal(corrected.root_positions, motion.root_positions)
