"""Per-take floor contact and retargeting measurements."""

from pathlib import Path
from typing import ClassVar

from pydantic import BaseModel, ConfigDict


class FootQuality(BaseModel):
    """Report ankle slip in world space within accepted static contacts."""

    model_config: ClassVar[ConfigDict] = ConfigDict(frozen=True)

    frames: int
    intervals: tuple[tuple[int, int], ...]
    mean_slide_m_s: float | None


class QualityReport(BaseModel):
    """Summarize output and the geometric reference for a take."""

    model_config: ClassVar[ConfigDict] = ConfigDict(frozen=True)

    clip: str
    output: Path
    frames: int
    fps: int
    world_feet: tuple[FootQuality, FootQuality]
    in_place_feet: tuple[FootQuality, FootQuality]
    geometric_before_lock_feet: tuple[FootQuality, FootQuality]
