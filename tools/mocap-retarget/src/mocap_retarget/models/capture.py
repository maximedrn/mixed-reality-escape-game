"""Validated inputs and trajectories for a captured take."""

from pathlib import Path
from typing import ClassVar

from numpy import float64
from numpy.typing import NDArray
from pydantic import BaseModel, ConfigDict, Field

from mocap_retarget.utils.constants import (
    DEFAULT_SPIKE_M,
    FORBID,
    MAX_FPS,
    TAKE_PATTERN,
)


class Capture(BaseModel):
    """Store ordered landmarks in metres in the glTF coordinate system."""

    model_config: ClassVar[ConfigDict] = ConfigDict(
        arbitrary_types_allowed=True, frozen=True
    )

    names: tuple[str, ...]
    points: NDArray[float64]


class Cleanup(BaseModel):
    """Configure robust temporal cleanup for one batch."""

    model_config: ClassVar[ConfigDict] = ConfigDict(extra=FORBID, frozen=True)

    source_fps: float = Field(gt=0, le=MAX_FPS)
    axes: tuple[int, int, int] = (2, -1, -3)
    cutoff_hz: float = Field(default=6, ge=0)
    max_spike_m: float = Field(default=DEFAULT_SPIKE_M, gt=0)
    rigid: bool = True


class Take(BaseModel):
    """Identify a clip inside a capture folder with an optional frame range."""

    model_config: ClassVar[ConfigDict] = ConfigDict(extra=FORBID, frozen=True)

    name: str = Field(pattern=TAKE_PATTERN)
    capture: Path
    start: int = Field(default=0, ge=0)
    stop: int | None = Field(default=None, gt=0)
    loop: bool = False
