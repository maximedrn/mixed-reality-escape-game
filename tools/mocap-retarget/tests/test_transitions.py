"""Verify bridge windows and exact anchor preservation."""

from typing import Final

from numpy import array, asarray, float64, repeat
from numpy.testing import assert_allclose
from numpy.typing import NDArray
from scipy.spatial.transform import Rotation

from mocap_retarget.models.skeleton import Animation, Skeleton
from mocap_retarget.services.transitions import transition_seed

FPS: Final = 30
TURN_DEG: Final = 60
CLIP_FRAMES: Final = 5
GAP: Final = 3
ROOT_JOINT: Final = "Hips"
FILTER_TEST_FRAMES: Final = 12
SEAM_LIMIT_RAD: Final = 0.1


def test_bridge_retains_both_anchor_windows() -> None:
    """Keep the source and destination poses while interpolating a gap.

    :return: No return value.
    :rtype: None
    """
    bind: NDArray[float64] = array([[0.0, 0.0, 0.0, 1.0]])
    skeleton: Skeleton = Skeleton(
        names=(ROOT_JOINT,),
        parents=(-1,),
        offsets=array([[0.0, 1.0, 0.0]]),
        rotations=bind,
    )
    frames: int = 5
    start: Animation = Animation(
        skeleton=skeleton,
        rotations=repeat(bind[None], frames, axis=0),
        root_positions=repeat(skeleton.offsets, frames, axis=0),
        fps=FPS,
    )
    turned: NDArray[float64] = asarray(
        Rotation.from_euler("y", TURN_DEG, degrees=True).as_quat(),
        dtype=float64,
    )
    end: Animation = Animation(
        skeleton=skeleton,
        rotations=repeat(turned[None, None], frames, axis=0),
        root_positions=start.root_positions + array([0.0, 0.2, 0.0]),
        fps=FPS,
    )
    result, anchors = transition_seed(start, end, 2, GAP)
    assert anchors == (0, 1, 5, 6)
    assert_allclose(result.rotations[:2], start.rotations[-2:])
    assert_allclose(result.rotations[-2:], end.rotations[:2])
    assert_allclose(
        result.root_positions[:, 1],
        [1.0, 1.0, 1.03125, 1.1, 1.16875, 1.2, 1.2],
    )
