"""Check that corrupt vertical landmarks leave planted contacts intact."""

from typing import Final

from numpy import arange, bool_, column_stack, float64, zeros
from numpy.testing import assert_allclose
from numpy.typing import NDArray

from mocap_retarget.services.locomotion import contact_mask, swing_clearance

FRAMES: Final = 30
FPS: Final = 30
DRIFT_M: Final = 0.4


def test_stationary_contacts_survive_apparent_floor_drift() -> None:
    """Horizontal stance survives large monotone altitude drift.

    :return: None.
    :rtype: None
    """
    t: NDArray[float64] = arange(FRAMES, dtype=float64) / (FRAMES - 1)
    feet: NDArray[float64] = column_stack((zeros(FRAMES), -t * DRIFT_M, t * 0))
    contact: NDArray[bool_] = contact_mask(feet, FPS)
    assert contact.all()
    assert_allclose(swing_clearance(feet[:, 1], contact), 0.0)
