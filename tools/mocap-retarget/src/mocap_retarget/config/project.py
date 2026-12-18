"""Read retargeting paths and batch settings from one TOML file."""

from pathlib import Path
from tomllib import load
from typing import ClassVar

from pydantic import BaseModel, ConfigDict, Field

from mocap_retarget.config.clip import ClipSequence
from mocap_retarget.config.transition import TransitionSettings
from mocap_retarget.models.capture import Cleanup, Take
from mocap_retarget.utils.constants import (
    FORBID,
    MAX_FPS,
    MODEL_FPS,
    READ_BYTES,
)


class ProjectSettings(BaseModel):
    """Define inputs, clip selection, cleanup and transition configuration."""

    model_config: ClassVar[ConfigDict] = ConfigDict(extra=FORBID, frozen=True)

    model: Path
    output: Path
    cleanup: Cleanup
    takes: tuple[Take, ...] = ()
    clip_configs: tuple[Path, ...] = ()
    sequences: tuple[ClipSequence, ...] = ()
    fps: int = Field(default=MODEL_FPS, gt=0, le=MAX_FPS)
    constraints: Path | None = None
    floor_y_m: float | None = None
    transitions: tuple[TransitionSettings, ...] = ()
    doorway_profile: Path | None = None


def load_project(path: Path) -> ProjectSettings:
    """Load a TOML file and validate its field values.

    :param path: Path to the project configuration.
    :type path: Path
    :return: Typed project without resolving configuration-relative paths.
    :rtype: ProjectSettings
    """
    with path.open(READ_BYTES) as file:
        return ProjectSettings.model_validate(load(file))


def project_path(config: Path, path: Path) -> Path:
    """Resolve an absolute, home-relative or project-relative path.

    :param config: The configuration file declaring the path.
    :type config: Path
    :param path: Path exactly as declared in the file.
    :type path: Path
    :return: Expanded absolute path.
    :rtype: Path
    """
    return (config.parent / path.expanduser()).resolve()
