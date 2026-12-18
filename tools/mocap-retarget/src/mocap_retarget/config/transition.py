"""Describe a transition between two trimmed animation boundaries."""

from pathlib import Path
from typing import ClassVar

from pydantic import BaseModel, ConfigDict, Field

from mocap_retarget.utils.constants import (
    DEFAULT_TRANSITION_GAP,
    FORBID,
    TAKE_PATTERN,
)


class TransitionSettings(BaseModel):
    """Select left tail, gap length and right head in animation frames."""

    model_config: ClassVar[ConfigDict] = ConfigDict(extra=FORBID, frozen=True)

    name: str = Field(pattern=TAKE_PATTERN)
    left: Path
    right: Path
    left_stop: int | None = Field(default=None, gt=0)
    right_start: int = Field(default=0, ge=0)
    anchors: int = Field(default=4, ge=2)
    gap: int = Field(default=DEFAULT_TRANSITION_GAP, ge=1)
