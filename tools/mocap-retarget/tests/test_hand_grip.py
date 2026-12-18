"""Verify an authored grip on the original monster rig."""

from pathlib import Path
from typing import Final, Literal

from numpy import array, asarray, float64, repeat
from numpy.linalg import norm
from numpy.testing import assert_array_equal
from numpy.typing import NDArray
from pytest import mark

from mocap_retarget.models.skeleton import Animation, Skeleton
from mocap_retarget.services import hand_grip
from mocap_retarget.services.skeleton import (
    load_skeleton,
    short_name,
    world_pose,
)
from mocap_retarget.utils.constants import FIST_GRIP_POSE, MODEL_FPS

RIG_PATH: Final[Path] = (
    Path(__file__).resolve().parents[3]
    / "assets/motion/monster/models/rigged.glb"
)
WEIGHTS: Final[NDArray[float64]] = array([0, 0.5, 1], dtype=float64)
DIGITS: Final = ("Thumb", "Index", "Middle", "Ring", "Pinky")
FIST_REACH_LIMIT_M: Final = 0.075


@mark.parametrize("side", ("left", "right"))
@mark.parametrize("pose", ("prop", "fist"))
def test_grip_curls_the_anatomical_fingers(
    side: hand_grip.HandSide, pose: Literal["prop", "fist"]
) -> None:
    """Curl the selected hand while preserving its wrist and the other joints.

    :param side: Side to pose.
    :type side: hand_grip.HandSide
    :param pose: The intended shape of the closed hand.
    :type pose: Literal["prop", "fist"]
    :return: No return value.
    :rtype: None
    """
    rig: Skeleton = load_skeleton(RIG_PATH)
    animation: Animation = Animation(
        skeleton=rig,
        rotations=repeat(rig.rotations[None], len(WEIGHTS), axis=0),
        root_positions=repeat(rig.offsets[:1], len(WEIGHTS), axis=0),
        fps=MODEL_FPS,
    )
    gripped: Animation = hand_grip.apply_hand_grip(
        animation, side, WEIGHTS, pose=pose
    )
    names: tuple[str, ...] = tuple(map(short_name, rig.names))
    hand: str = f"{side.title()}Hand"
    untouched: list[int] = [
        joint
        for joint, name in enumerate(names)
        if not name.startswith(hand) or name == hand
    ]
    assert_array_equal(gripped.root_positions, animation.root_positions)
    assert_array_equal(gripped.rotations[0], animation.rotations[0])
    assert_array_equal(
        gripped.rotations[:, untouched], animation.rotations[:, untouched]
    )

    positions, _ = world_pose(gripped)
    wrist: int = names.index(hand)
    for digit in DIGITS[1:]:
        distal: int = names.index(f"{hand}{digit}3")
        reach: NDArray[float64] = asarray(
            norm(positions[:, distal] - positions[:, wrist], axis=1)
        )
        assert reach[0] > reach[1] > reach[2]
        if pose == FIST_GRIP_POSE:
            assert reach[2] < FIST_REACH_LIMIT_M
    thumb: int = names.index(f"{hand}{DIGITS[0]}3")
    assert not (gripped.rotations[-1, thumb] == rig.rotations[thumb]).all()
