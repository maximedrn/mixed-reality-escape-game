"""Define clip-local smoothing, limits, and transition windows."""

from bisect import bisect_left
from pathlib import Path
from tomllib import load
from typing import ClassVar, Final, Literal, Self

from pydantic import (
    BaseModel,
    ConfigDict,
    Field,
    NonNegativeFloat,
    model_validator,
)

from mocap_retarget.models.capture import Cleanup, Take
from mocap_retarget.models.skeleton import Skeleton
from mocap_retarget.services.skeleton import short_name
from mocap_retarget.utils.constants import (
    DEFAULT_ARM_CLEARANCE_M,
    DEFAULT_POSITION_HZ,
    DEFAULT_ROTATION_HZ,
    FORBID,
    MAX_ARM_CLEARANCE_M,
    MAX_GAZE_ELEVATION_DEG,
    PROP_GRIP_POSE,
    READ_BYTES,
    TAKE_PATTERN,
    Axis,
    Joint,
)
from mocap_retarget.utils.messages import (
    CLIP_DISTANCE_CENTER,
    CLIP_EMPTY_FILTER,
    CLIP_EMPTY_RULE,
    CLIP_GRIP_TIMING,
    CLIP_INTERVAL,
    CLIP_PLANT_BLEND,
    CLIP_PLANTED_YAW,
    CLIP_ROTATION_RANGE,
    CLIP_UNKNOWN_BONE,
)

type Interval = tuple[float, float]
type GripTiming = tuple[float, float, float, float]
type GripPose = Literal["prop", "fist"]
MAX_TURN_ANGLE_DEG: Final[float] = 180.0


class ClipOptions(BaseModel):
    """Reject misspelled keys and nonfinite numeric settings."""

    model_config: ClassVar[ConfigDict] = ConfigDict(
        extra=FORBID, frozen=True, allow_inf_nan=False
    )


class ClipSmoothing(ClipOptions):
    """Default low-pass cutoffs in hertz, zero disables the filter."""

    position_hz: float = Field(default=DEFAULT_POSITION_HZ, ge=0)
    rotation_hz: float = Field(default=DEFAULT_ROTATION_HZ, ge=0)


class SmoothingOverride(ClipOptions):
    """Override one or both filters on a joint track and time interval."""

    bone: str = Field(min_length=1)
    interval_s: Interval | None = None
    position_hz: float | None = Field(default=None, ge=0)
    rotation_hz: float | None = Field(default=None, ge=0)

    @model_validator(mode="after")  # noqa: WPS226
    def check_filter(self) -> Self:
        """Require one cutoff to be provided with the override.

        :return: Complete override.
        :rtype: Self
        """
        if self.position_hz is None and self.rotation_hz is None:
            raise ValueError(CLIP_EMPTY_FILTER)
        return self


class ClipConstraint(ClipOptions):
    """Describe bind-relative angles and world motion limits."""

    bone: str = Field(min_length=1)
    interval_s: Interval | None = None
    rotation_deg: dict[Axis, Interval] = Field(
        default_factory=dict[Axis, Interval]
    )
    max_speed_mps: float | None = Field(default=None, ge=0)
    max_distance_m: float | None = Field(default=None, ge=0)
    distance_center_m: tuple[float, float, float] | None = None
    lock_position: bool = False
    planted_yaw_deg: float | None = None
    plant_blend_s: tuple[NonNegativeFloat, NonNegativeFloat] = (0.0, 0.0)

    @model_validator(mode="after")  # noqa: WPS226
    def check_rule(self) -> Self:
        """Reject empty rules and reversed angle limits.

        :return: Complete constraint.
        :rtype: Self
        """
        if any(lower > upper for lower, upper in self.rotation_deg.values()):
            raise ValueError(CLIP_ROTATION_RANGE)
        if self.distance_center_m is not None and self.max_distance_m is None:
            raise ValueError(CLIP_DISTANCE_CENTER)
        if self.planted_yaw_deg is not None and (
            not self.lock_position
            or short_name(self.bone) not in (Joint.LEFT_FOOT, Joint.RIGHT_FOOT)
        ):
            raise ValueError(CLIP_PLANTED_YAW)
        if any(self.plant_blend_s) and self.planted_yaw_deg is None:
            raise ValueError(CLIP_PLANT_BLEND)
        if (
            not self.rotation_deg
            and self.max_speed_mps is None
            and self.max_distance_m is None
            and not self.lock_position
        ):
            raise ValueError(CLIP_EMPTY_RULE)
        return self


class ClipPelvis(ClipOptions):
    """Bound the pelvis correction from the smoothed input position."""

    max_adjustment_m: float = Field(default=0, ge=0)


class ClipTransition(ClipOptions):
    """Describe an automatic blend from one clip to another."""

    target: str = Field(pattern=TAKE_PATTERN)
    exit_window_s: Interval
    entry_window_s: Interval
    duration_s: float = Field(gt=0)


class ClipSequence(ClipOptions):
    """Name an ordered chain of clips connected by configured transitions."""

    name: str = Field(pattern=TAKE_PATTERN)
    clips: tuple[str, ...] = Field(min_length=2)


class ClipTurn(ClipOptions):
    """Set a signed turn angle and its playback timing."""

    angle_deg: float = Field(ge=-MAX_TURN_ANGLE_DEG, le=MAX_TURN_ANGLE_DEG)
    playback_rate: float = Field(default=1, gt=0, le=1)
    settle_s: NonNegativeFloat = 0


class FinalPose(ClipOptions):
    """Set post-blend stance, arm clearance and hand grip for an action."""

    arm_clearance_m: float = Field(
        default=DEFAULT_ARM_CLEARANCE_M, gt=0, le=MAX_ARM_CLEARANCE_M
    )
    left_arm_guide: float = Field(default=1, ge=0, le=1)
    right_arm_guide: float = Field(default=1, ge=0, le=1)
    lock_feet: bool = False
    left_side_m: float = Field(default=0, ge=0, le=MAX_ARM_CLEARANCE_M)
    right_side_m: float = Field(default=0, ge=0, le=MAX_ARM_CLEARANCE_M)
    crossing_depth_m: float = Field(default=0, ge=0, le=MAX_ARM_CLEARANCE_M)
    right_cross_body_reach: bool = False
    grip_pose: GripPose = PROP_GRIP_POSE
    left_grip: float = Field(default=0, ge=0, le=1)
    right_grip: float = Field(default=0, ge=0, le=1)
    left_grip_timing_s: GripTiming | None = None
    right_grip_timing_s: GripTiming | None = None
    left_windup_s: tuple[Interval, ...] = ()
    right_windup_s: tuple[Interval, ...] = ()
    left_arm_bridge_s: tuple[Interval, ...] = ()
    right_arm_bridge_s: tuple[Interval, ...] = ()
    right_elbow_hinge_until_s: NonNegativeFloat = 0

    @model_validator(mode="after")  # noqa: WPS226
    def check_timings(self) -> Self:
        """Validate all author-specified timing intervals.

        :return: Correction settings with increasing nonnegative times.
        :rtype: Self
        """
        for window in (
            *self.left_windup_s,
            *self.right_windup_s,
            *self.left_arm_bridge_s,
            *self.right_arm_bridge_s,
        ):
            if not 0 <= window[0] < window[1]:
                raise ValueError(CLIP_INTERVAL.format(interval=window))
        for timing in (self.left_grip_timing_s, self.right_grip_timing_s):
            if timing is not None:
                close_start, contact, release, open_end = timing
                if not 0 <= close_start < contact <= release < open_end:
                    raise ValueError(CLIP_GRIP_TIMING.format(timing=timing))
        return self


class ClipSettings(Take):
    """Store the input and correction options of one motion clip."""

    model_config: ClassVar[ConfigDict] = ConfigDict(allow_inf_nan=False)

    cleanup: Cleanup | None = None
    floor_y_m: float | None = None
    min_stance_width_m: float | None = Field(default=None, ge=0)
    smoothing: ClipSmoothing = Field(default_factory=ClipSmoothing)
    smoothing_overrides: tuple[SmoothingOverride, ...] = ()
    constraints: tuple[ClipConstraint, ...] = ()
    pelvis: ClipPelvis = Field(default_factory=ClipPelvis)
    turn: ClipTurn | None = None
    transitions: tuple[ClipTransition, ...] = ()
    gaze_elevation_deg: float | None = Field(
        default=None, ge=-MAX_GAZE_ELEVATION_DEG, le=MAX_GAZE_ELEVATION_DEG
    )
    final_pose: FinalPose | None = None


def load_clip_settings(path: Path) -> ClipSettings:
    """Load an animation's TOML with strict option validation.

    :param path: Clip configuration path.
    :type path: Path
    :return: Options with paths relative to this file.
    :rtype: ClipSettings
    """
    with path.open(READ_BYTES) as file:
        return ClipSettings.model_validate(load(file))


def frames_for_interval(
    interval: Interval | None, count: int, fps: int
) -> slice:
    """Resolve a half-open time window in the trimmed output timeline.

    :param interval: Optional lower and upper time in seconds.
    :type interval: Interval | None
    :param count: Number of poses in the clip.
    :type count: int
    :param fps: Animation frames per second.
    :type fps: int
    :return: Nonempty range of output samples.
    :rtype: slice
    """
    if interval is None:
        return slice(0, count)
    begin, end = interval
    indices: range = range(count)
    first: int = bisect_left(indices, begin, key=lambda index: index / fps)
    last: int = bisect_left(indices, end, key=lambda index: index / fps)
    if not 0 <= begin < end <= count / fps or first == last:
        raise ValueError(CLIP_INTERVAL.format(interval=interval))
    return slice(first, last)


def bone_index(rig: Skeleton, bone: str) -> int:
    """Resolve a full joint name or its unique glTF short name.

    :param rig: Original skeletal hierarchy.
    :type rig: Skeleton
    :param bone: Name from the user's TOML.
    :type bone: str
    :return: Parent-first index of the joint.
    :rtype: int
    """
    if bone in rig.names:
        return rig.names.index(bone)
    matches: list[int] = [
        index
        for index, name in enumerate(rig.names)
        if short_name(name) == bone
    ]
    if len(matches) != 1:
        raise ValueError(CLIP_UNKNOWN_BONE.format(bone=bone))
    return matches[0]
