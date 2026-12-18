"""Verify clip-local time spans and precise configuration errors."""

from typing import Final

from pydantic import ValidationError
from pytest import raises

from mocap_retarget.config.clip import ClipConstraint, frames_for_interval

FPS: Final = 30
FRAME_COUNT: Final = 60


def test_frame_interval_is_half_open() -> None:
    """Select samples according to their timestamps.

    :return: None.
    :rtype: None
    """
    assert frames_for_interval((0.105, 0.2), FRAME_COUNT, FPS) == slice(4, 6)


def test_empty_interval_is_rejected() -> None:
    """Reject intervals that contain no sample in the output.

    :return: None.
    :rtype: None
    """
    with raises(ValueError, match="interval"):
        frames_for_interval((0.11, 0.12), FRAME_COUNT, FPS)


def test_inverted_rotation_bounds_are_rejected() -> None:
    """Reject an impossible single angular range before fitting.

    :return: None.
    :rtype: None
    """
    with raises(ValidationError, match="rotation"):
        ClipConstraint(bone="RightLeg", rotation_deg={"x": (20.0, -20.0)})


def test_distance_center_requires_a_distance_limit() -> None:
    """Reject a center that would not be used by a positional rule.

    :return: None.
    :rtype: None
    """
    with raises(ValidationError, match="requires max_distance_m"):
        ClipConstraint(
            bone="LeftHand", lock_position=True, distance_center_m=(0, 0, 0)
        )
