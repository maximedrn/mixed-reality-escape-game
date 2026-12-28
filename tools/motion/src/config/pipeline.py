"""Resolve stage files once, before running a Blender process."""

from json import dumps
from pathlib import Path

from src.config.runtime import FINGERS, REFERENCES
from src.config.settings import load_config, project_path
from src.models.ik import Contacts
from src.models.pipeline import (
    Cleaning,
    Direction,
    Pipeline,
    Profiles,
    Retargeting,
    Rigging,
    Selection,
    Stage,
    Validation,
)


def load_parameters(file: Path, pipeline: Pipeline) -> str:
    """Validate every profile and resolve optional reference directories.

    :param file: Project TOML.
    :type file: Path
    :param pipeline: Selected pipeline.
    :type pipeline: Pipeline
    :return: JSON for workers running outside the project environment.
    :rtype: str
    """
    profiles: Profiles = pipeline.settings
    checks: Path = project_path(file, profiles.validation)
    rules: Validation = load_config(checks, Validation)
    pose: Direction = load_config(
        project_path(file, profiles.direction), Direction
    )
    references: dict[str, Path | None] = {
        "gait": rules.gait,
        "turn": rules.turn,
        "previous": rules.previous,
    }
    return dumps(
        {
            "cleaning": load_config(
                project_path(file, profiles.cleaning), Cleaning
            ).model_dump(),
            "retargeting": load_config(
                project_path(file, profiles.retargeting), Retargeting
            ).model_dump(),
            "rigging": load_config(
                project_path(file, profiles.rigging), Rigging
            ).model_dump(),
            "ik": load_config(
                project_path(file, profiles.ik), Contacts
            ).model_dump(),
            "selection": load_config(
                project_path(file, profiles.selection), Selection
            ).model_dump(),
            "direction": pose.model_dump(exclude={FINGERS}),
            FINGERS: pose.fingers.model_dump(),
            "validation": rules.model_dump(exclude=set(references)),
            REFERENCES: {
                name: str(project_path(checks, path))
                for name, path in references.items()
                if path is not None
            },
        },
        sort_keys=True,
    )


def ordered_steps(stages: tuple[Stage, ...]) -> tuple[Stage, ...]:
    """Reject duplicate or inverted operations before writing files.

    :param stages: Steps in the requested order.
    :type stages: tuple[Stage, ...]
    :return: Checked step list.
    :rtype: tuple[Stage, ...]
    """
    if tuple(step for step in Stage if step in stages) != stages:
        raise ValueError("Stages must be unique and in pipeline order.")
    return stages
