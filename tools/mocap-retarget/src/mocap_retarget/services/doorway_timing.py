"""Map measured phases onto a continuous doorway timeline."""

from typing import ClassVar, Final

from numpy import (
    arange,
    asarray,
    clip,
    concatenate,
    float64,
    full,
    interp,
    linspace,
    maximum,
    ones,
    zeros,
)
from pydantic import BaseModel, ConfigDict
from scipy.interpolate import PchipInterpolator

from mocap_retarget.config.doorway import DoorwayProfile, FramePair
from mocap_retarget.services.anatomical_legs import Points
from mocap_retarget.services.clip_filter import lowpass
from mocap_retarget.utils.messages import DOORWAY_CAPTURE_PHASE

TRAVEL_TAPER_FRAMES: Final[int] = 7
DUCK_ONSET_FRAME: Final[int] = 6
DUCK_SETTLE_FRAMES: Final[int] = 5
DUCK_EASE_FRAMES: Final[int] = 10
CAPTURED_DUCK_WEIGHT: Final[float] = 0.30
POSTURE_CUTOFF_HZ: Final[float] = 3.2
STEP_TAPER_FRAMES: Final[int] = 12
QUINTIC_MIDDLE: Final[int] = 15


class DoorwayTimeline(BaseModel):
    """Store guide samples and continuous posture weights."""

    model_config: ClassVar[ConfigDict] = ConfigDict(
        arbitrary_types_allowed=True
    )

    sources: Points
    walk_clock: Points
    phase: Points
    moving: Points
    crouch: Points
    recovery: Points
    last_duck: int
    last_walk: int


def _ramp(times: Points, start: int, end: int) -> Points:
    """Ease from zero to one with zero velocity and acceleration at the ends.

    :param times: Times expressed in frames.
    :type times: Points
    :param start: First frame of the ramp.
    :type start: int
    :param end: Last frame of the ramp.
    :type end: int
    :return: Saturated quintic ramp evaluated at the sample times.
    :rtype: Points
    """
    phase: Points = clip((times - start) / (end - start), 0, 1)
    return phase * phase * phase * (phase * (6 * phase - QUINTIC_MIDDLE) + 10)


def measured_progress(
    signal: Points, frames: Points, span: FramePair
) -> Points:
    """Retain monotonic travel timing and taper to a smooth stop at contacts.

    :param signal: Observed position in the direction of travel.
    :type signal: Points
    :param frames: Source times at which to sample travel.
    :type frames: Points
    :param span: Inclusive source limits for this phase.
    :type span: FramePair
    :return: Progress from zero through one.
    :rtype: Points
    """
    start, end = span
    sustained: Points = maximum.accumulate(signal[start : end + 1])
    distance: float = float(sustained[-1] - sustained[0])
    if distance <= 0:
        raise ValueError(DOORWAY_CAPTURE_PHASE.format(start=start, end=end))
    progress: Points = (sustained - sustained[0]) / distance
    measured: Points = asarray(
        PchipInterpolator(arange(start, end + 1), progress)(
            clip(frames, start, end)
        )
    )
    linear: Points = _ramp(frames, start, end)
    taper: int = min(TRAVEL_TAPER_FRAMES, (end - start) // 2)
    weight: Points = _ramp(frames, start, start + taper) * (
        1 - _ramp(frames, end - taper, end)
    )
    return weight * measured + (1 - weight) * linear


def _duck_weight(head: Points, clock: Points, span: FramePair) -> Points:
    """Blend the measured lowering with a settled crouch at the first plant.

    :param head: Source head elevation in metres.
    :type head: Points
    :param clock: Capture samples spanning the lowering.
    :type clock: Points
    :param span: Inclusive source interval.
    :type span: FramePair
    :return: Lowering weight at each output frame.
    :rtype: Points
    """
    begin, end = span
    distance: float = float(head[begin] - head[end])
    if distance <= 0:
        raise ValueError(DOORWAY_CAPTURE_PHASE.format(start=begin, end=end))
    lowered: Points = _ramp(clock, begin + DUCK_ONSET_FRAME, end - 2)
    raw_lowered: Points = clip((head[begin] - head) / distance, 0, 1)
    lowered = (
        1 - CAPTURED_DUCK_WEIGHT
    ) * lowered + CAPTURED_DUCK_WEIGHT * interp(
        clock, arange(len(head)), raw_lowered
    )
    lowered *= _ramp(clock, begin, begin + DUCK_EASE_FRAMES)
    tail: Points = lowered[-DUCK_SETTLE_FRAMES:]
    tail += (1 - tail) * _ramp(
        arange(DUCK_SETTLE_FRAMES, dtype=float64),
        0,
        DUCK_SETTLE_FRAMES - 1,
    )
    return lowered


def doorway_timeline(
    head: Points,
    spans: tuple[FramePair, FramePair, FramePair],
    profile: DoorwayProfile,
    fps: int,
) -> DoorwayTimeline:
    """Preserve the two steps and delay recovery until both feet are planted.

    :param head: Measured world head elevation in metres.
    :type head: Points
    :param spans: Inclusive source ranges for lowering, steps and recovery.
    :type spans: tuple[FramePair, FramePair, FramePair]
    :param profile: Output lengths for the two posture phases.
    :type profile: DoorwayProfile
    :param fps: Sample rate of the output in frames per second.
    :type fps: int
    :return: Shared source clocks and pose weights.
    :rtype: DoorwayTimeline
    """
    duck, walk, rise = spans
    duck_source: Points = linspace(*duck, profile.duck_frames)
    walk_source: Points = arange(walk[0], walk[1] + 1, dtype=float64)
    rise_source: Points = linspace(*rise, profile.rise_frames)
    sources: Points = concatenate(
        (duck_source, walk_source[1:], rise_source[1:])
    )
    walk_clock: Points = concatenate(
        (duck_source, walk_source[1:], full(len(rise_source) - 1, walk[1]))
    )
    last_duck: int = len(duck_source) - 1
    last_walk: int = last_duck + len(walk_source) - 1
    rise_weight: Points = measured_progress(head, rise_source, rise)
    crouch: Points = concatenate(
        (
            _duck_weight(head, duck_source, duck),
            ones(len(walk_source) - 1),
            1 - rise_weight[1:],
        )
    )
    recovery: Points = zeros(len(sources))
    recovery[last_walk:] = rise_weight
    begin, end = walk
    return DoorwayTimeline(
        sources=sources,
        walk_clock=walk_clock,
        phase=(walk_clock - begin) / (end - begin),
        moving=_ramp(walk_clock, begin, begin + STEP_TAPER_FRAMES)
        * (1 - _ramp(walk_clock, end - STEP_TAPER_FRAMES, end)),
        crouch=clip(lowpass(crouch, fps, POSTURE_CUTOFF_HZ), 0, 1),
        recovery=recovery,
        last_duck=last_duck,
        last_walk=last_walk,
    )
