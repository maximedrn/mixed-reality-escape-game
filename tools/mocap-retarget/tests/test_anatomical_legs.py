"""Verify stable knee bends and planted feet through difficult transitions."""

from typing import Final

from numpy import array, asarray, float64, repeat
from numpy.testing import assert_allclose
from numpy.typing import NDArray
from scipy.spatial.transform import Rotation

from mocap_retarget.services.anatomical_legs import anatomical_knee, foot_pitch

LENGTH: Final = 0.4
SIDE_TOLERANCE: Final = 0.002
EXPECTED_FLAT_PITCH: Final = 0.0


def test_knee_stays_on_the_forward_side_of_the_leg() -> None:
    """Keep the bend side across perturbations of a nearly straight chain.

    :return: None.
    :rtype: None
    """
    hip: NDArray[float64] = array([[0.0, 0.75, 0.0], [0.0, 0.75, 0.0]])
    foot: NDArray[float64] = array([[0.01, 0.0, 0.0], [-0.01, 0.0, 0.0]])
    forward: NDArray[float64] = repeat(array([[0.0, 0.0, 1.0]]), 2, axis=0)
    knee, end, side = anatomical_knee(hip, foot, forward, LENGTH, LENGTH)
    assert (knee[:, 2] > 0).all()
    assert_allclose(end, foot)
    assert_allclose(side[:, 0], [1.0, 1.0], atol=SIDE_TOLERANCE)


def test_flat_bind_foot_has_zero_pitch() -> None:
    """A toes-below-ankle rest offset still represents a flat foot.

    :return: None.
    :rtype: None
    """
    direction: NDArray[float64] = asarray(
        Rotation.identity().apply([0.0, -0.05, 0.09]), dtype=float64
    )
    assert_allclose(
        foot_pitch(direction[None], direction), EXPECTED_FLAT_PITCH
    )
