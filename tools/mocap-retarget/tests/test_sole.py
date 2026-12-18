"""Verify the floor clearance of the skinned feet."""

from numpy import array, bool_, float64
from numpy.testing import assert_allclose
from numpy.typing import NDArray
from scipy.spatial.transform import Rotation

from mocap_retarget.services.sole import ground_ankles


def test_sole_floor_prevents_penetration_during_swing() -> None:
    """Keep the sole above the floor while preserving horizontal swing.

    :return: No return value.
    :rtype: None
    """
    ankles: NDArray[float64] = array([[0.2, 0.03, 0.4], [0.2, 0.15, 0.6]])
    samples: NDArray[float64] = array([[0.0, -0.08, 0.03]])
    moving: NDArray[bool_] = array([False, False])
    actual: NDArray[float64] = ground_ankles(
        ankles, Rotation.identity(2), samples, moving
    )
    assert_allclose(actual[:, [0, 2]], ankles[:, [0, 2]])
    assert_allclose(actual[:, 1], [0.082, 0.15])
