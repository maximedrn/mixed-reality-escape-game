"""Shared clip, transition and export data for the configured batch."""

from typing import ClassVar

from numpy import bool_, float64
from numpy.typing import NDArray
from pydantic import BaseModel, ConfigDict, Field

from mocap_retarget.config.clip import ClipSettings
from mocap_retarget.models.skeleton import Animation
from mocap_retarget.services.clip_constraints import (
    ConstraintViolation,
    ConstraintWindow,
)
from mocap_retarget.services.clip_transitions import (
    BlendCandidate,
    PlanarAlignment,
)
from mocap_retarget.services.doorway import DoorwayReport

type Edge = tuple[str, str]


class ConfiguredClip(BaseModel):
    """Keep corrected frames and the reference needed for hard limits."""

    model_config: ClassVar[ConfigDict] = ConfigDict(
        arbitrary_types_allowed=True, frozen=True
    )

    settings: ClipSettings
    motion: Animation
    baseline_root: NDArray[float64]
    contacts: NDArray[bool_]
    windows: tuple[ConstraintWindow, ...]


class ConfiguredJoin(BaseModel):
    """Preserve the accepted blend and its recentering transform."""

    candidate: BlendCandidate
    alignment: PlanarAlignment
    motion: Animation


class ClipArtifact(BaseModel):
    """Give the source timeline and unstripped horizontal path of a GLB."""

    name: str
    frames: int
    fps: int
    in_place: bool
    root_xz_m: list[list[float]]
    source_frame_start: int = 0


class JoinArtifact(BaseModel):
    """Describe exactly how to play a baked transition between clips."""

    name: str
    source: str
    target: str
    source_frames: tuple[int, int]
    target_frames: tuple[int, int]
    last_source_before: int | None
    first_target_after: int | None
    duration_s: float
    yaw_radians: float
    translation_xyz: tuple[float, float, float]


class BuildFailure(BaseModel):
    """Report one failed export request and its measured constraints."""

    name: str
    message: str
    violations: list[ConstraintViolation] = Field(
        default_factory=list[ConstraintViolation]
    )
    exit_window_s: tuple[float, float] | None = None
    entry_window_s: tuple[float, float] | None = None
    source_frames: tuple[int, int] | None = None
    target_frames: tuple[int, int] | None = None


class ConfiguredReport(BaseModel):
    """Record all successfully generated assets and failed requests."""

    artifacts: list[ClipArtifact] = Field(default_factory=list[ClipArtifact])
    transitions: list[JoinArtifact] = Field(default_factory=list[JoinArtifact])
    errors: list[BuildFailure] = Field(default_factory=list[BuildFailure])
    doorway: DoorwayReport | None = None
