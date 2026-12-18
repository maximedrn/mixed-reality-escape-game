"""Describe the shared calibration and rig targets of the doorway capture."""

from pathlib import Path
from tomllib import load

from pydantic import Field, PositiveFloat

from mocap_retarget.config.clip import ClipOptions
from mocap_retarget.utils.constants import READ_BYTES

type FramePair = tuple[int, int]
type Vector = tuple[float, float, float]


class DoorwayJoint(ClipOptions):
    """Set bind-relative joint angles and the allowed captured variation."""

    standing_deg: Vector
    crouching_deg: Vector
    swing_deg: Vector = (0, 0, 0)
    capture_deg: Vector = (0, 0, 0)


class DoorwayProfile(ClipOptions):
    """Share setup across lowering, walking, and recovery from one take."""

    leveled_floor_y_m: float
    hip_heights_m: tuple[PositiveFloat, PositiveFloat, PositiveFloat]
    stance_width_m: PositiveFloat
    knee_outward_deg: float
    foot_lift_m: tuple[PositiveFloat, PositiveFloat]
    swing_source_frames: tuple[FramePair, FramePair]
    duck_frames: int = Field(ge=6)
    rise_frames: int = Field(ge=2)
    root_advance_m: PositiveFloat
    root_advance_source_frames: FramePair
    root_advance_lead_frames: int
    calibration_plateaus: dict[str, tuple[FramePair, ...]]
    joints: dict[str, DoorwayJoint]


def load_doorway_profile(path: Path) -> DoorwayProfile:
    """Read the shared doorway settings from a TOML file.

    :param path: Path to the doorway profile.
    :type path: Path
    :return: Shared calibration, pose targets and timing.
    :rtype: DoorwayProfile
    """
    with path.open(READ_BYTES) as stream:
        return DoorwayProfile.model_validate(load(stream))
