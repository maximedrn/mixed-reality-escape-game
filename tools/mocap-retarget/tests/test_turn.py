"""Verify the authored heading and duration of a retargeted turn."""

from typing import Final

from numpy import (
    arange,
    arctan2,
    array,
    asarray,
    degrees,
    float64,
    repeat,
    unwrap,
)
from numpy.testing import assert_allclose, assert_array_equal
from numpy.typing import NDArray
from pytest import mark
from scipy.spatial.transform import Rotation

from mocap_retarget.models.capture import Capture, Cleanup
from mocap_retarget.models.skeleton import Animation, Skeleton
from mocap_retarget.services.anatomical_legs import facing
from mocap_retarget.services.project import resample_take
from mocap_retarget.services.turn import adjust_heading
from mocap_retarget.utils.constants import MODEL_FPS, Joint

YAW_AXIS: Final[str] = "Y"
RATE: Final[float] = 0.8
COUNT: Final[int] = 5
ROOT_STEP_M: Final[float] = 0.01


@mark.parametrize(("direction", "target"), [(1.0, 90.0), (-1.0, -90.0)])
def test_heading_follows_the_captured_turn(
    direction: float, target: float
) -> None:
    """Scale yaw across its branch cut without moving the root or arms.

    :param direction: Left or right turn sign.
    :type direction: float
    :param target: Requested signed change in heading, in degrees.
    :type target: float
    :return: None.
    :rtype: None
    """
    bind: Rotation = Rotation.from_euler(YAW_AXIS, [[30], [0]], degrees=True)
    bind_quaternions: NDArray[float64] = asarray(bind.as_quat(), dtype=float64)
    rig: Skeleton = Skeleton(
        names=(Joint.HIPS, Joint.SPINE),
        parents=(-1, 0),
        offsets=array([[0, 1, 0], [0, 0.2, 0]]),
        rotations=bind_quaternions,
    )
    yaw: NDArray[float64] = direction * array([170, 170, 180, 193, 205])
    rotations: NDArray[float64] = repeat(bind_quaternions[None], COUNT, axis=0)
    rotations[:, 0] = (
        Rotation.from_euler(YAW_AXIS, yaw[:, None], degrees=True) * bind[0]
    ).as_quat()
    root: NDArray[float64] = array(
        [[0, 1, ROOT_STEP_M * index] for index in range(COUNT)]
    )
    clip: Animation = Animation(
        skeleton=rig, rotations=rotations, root_positions=root, fps=MODEL_FPS
    )

    result: Animation = adjust_heading(clip, target)

    forward: NDArray[float64] = facing(
        Rotation.from_quat(result.rotations[:, 0]), bind[0]
    )
    heading: NDArray[float64] = degrees(
        unwrap(arctan2(forward[:, 0], forward[:, 2]))
    )
    assert_allclose(heading[0], yaw[0])
    assert_allclose(heading[-1] - heading[0], target)
    assert_allclose(heading[1], heading[0])
    assert_array_equal(result.root_positions, root)
    assert_array_equal(result.rotations[:, 1], rotations[:, 1])
    duration: float = (COUNT - 1) / MODEL_FPS
    assert_allclose(
        adjust_heading(clip, target, 2 * duration).rotations,
        adjust_heading(clip, target, duration).rotations,
    )


def test_playback_rate_changes_duration_but_keeps_output_sampling() -> None:
    """Evaluate the same fixed set of landmarks on a longer timeline.

    :return: None.
    :rtype: None
    """
    time: NDArray[float64] = arange(COUNT, dtype=float64)
    capture: Capture = Capture(
        names=("landmark",), points=repeat(time[:, None, None], 3, axis=2)
    )
    cleanup: Cleanup = Cleanup(source_fps=MODEL_FPS)

    slowed: Capture = resample_take(
        capture, cleanup, MODEL_FPS, playback_rate=RATE
    )

    assert_allclose(slowed.points[:, 0, 0], arange(COUNT + 1) * RATE)
