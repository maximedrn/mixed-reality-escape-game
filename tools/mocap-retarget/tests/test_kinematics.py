"""Exercise the shared skeletal solve and plantar locking."""

from typing import Final

from numpy import array, asarray, float64, repeat
from numpy.linalg import norm
from numpy.testing import assert_allclose
from numpy.typing import NDArray
from scipy.spatial.transform import Rotation

from mocap_retarget.services.geometry import align_directions, fit_knee

EPSILON: Final = 1e-08
RADIAN: Final = 1.0


def test_antiparallel_directions_are_aligned() -> None:
    """A 180-degree reversal yields a finite rotation.

    :return: No return value.
    :rtype: None
    """
    points: NDArray[float64] = array([[1, 0, 0], [1, 0, 0]], dtype=float64)
    target: NDArray[float64] = array([[-1, 0, 0], [0, 1, 0]], dtype=float64)
    result: Rotation = align_directions(points, target)
    assert_allclose(asarray(result.apply(points)), target, atol=EPSILON)


def test_knee_solver_preserves_bone_lengths() -> None:
    """Retain both segment lengths while holding a reachable ankle target.

    :return: No return value.
    :rtype: None
    """
    hip: NDArray[float64] = repeat(array([[0.0, 1.0, 0.0]]), 2, axis=0)
    old_knee: NDArray[float64] = array([[0.0, 0.5, 0.2], [0.0, 0.5, 0.2]])
    target: NDArray[float64] = array([[0.0, 0.1, 0.0], [0.0, 0.1, 0.1]])
    knee, ankle = fit_knee(hip, old_knee, target, 0.5, 0.5)
    assert_allclose(ankle, target)
    assert_allclose(norm(knee - hip, axis=1), 0.5)
    assert_allclose(norm(ankle - knee, axis=1), 0.5)
