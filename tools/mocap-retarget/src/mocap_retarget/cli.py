"""Command-line entrypoint for offline mocap processing."""

from argparse import ArgumentParser, Namespace
from collections.abc import Callable
from json import dumps
from pathlib import Path

from mocap_retarget.config.project import (
    ProjectSettings,
    load_project,
    project_path,
)
from mocap_retarget.services.configured_build import write_configured_build
from mocap_retarget.services.files import atomic_text
from mocap_retarget.services.project import build_batch
from mocap_retarget.services.transitions import build_transition_batch
from mocap_retarget.utils.constants import (
    BACKEND_OPTION,
    BUILD_COMMAND,
    CLI_NAME,
    COMMAND_KEY,
    CONFIG_OPTION,
    GEOMETRIC_BACKEND,
    JSON_MODE,
    NEWLINE,
    REPORT_FILE,
    TRANSITION_COMMAND,
)
from mocap_retarget.utils.messages import (
    CLI_DESCRIPTION,
    EXPORTED_CLIP,
)


def make_parser() -> ArgumentParser:
    """Define batch and manual transition commands.

    :return: Argument parser for the offline motion CLI.
    :rtype: ArgumentParser
    """
    parser: ArgumentParser = ArgumentParser(
        prog=CLI_NAME, description=CLI_DESCRIPTION, allow_abbrev=False
    )
    add_command: Callable[..., ArgumentParser] = parser.add_subparsers(
        dest=COMMAND_KEY, required=True
    ).add_parser
    build: ArgumentParser = add_command(BUILD_COMMAND, allow_abbrev=False)
    build.add_argument(CONFIG_OPTION, type=Path, required=True)
    build.add_argument(
        BACKEND_OPTION,
        choices=(GEOMETRIC_BACKEND,),
        default=GEOMETRIC_BACKEND,
    )
    transition: ArgumentParser = add_command(
        TRANSITION_COMMAND, allow_abbrev=False
    )
    transition.add_argument(CONFIG_OPTION, type=Path, required=True)
    transition.add_argument(
        BACKEND_OPTION,
        choices=(GEOMETRIC_BACKEND,),
        default=GEOMETRIC_BACKEND,
    )
    return parser


def export_build(config: Path, settings: ProjectSettings) -> None:
    """Run the retargeting batch and save its contact measurements.

    :param config: Project configuration file.
    :type config: Path
    :param settings: Already validated project settings.
    :type settings: ProjectSettings
    :return: No return value.
    :rtype: None
    """
    path: Path = (
        project_path(config, settings.output) / GEOMETRIC_BACKEND / REPORT_FILE
    )
    if settings.clip_configs:
        write_configured_build(config, settings, path)
        return
    reports: list[dict[str, object]] = []
    for report in build_batch(config, settings):
        reports.append(report.model_dump(mode=JSON_MODE))
        print(
            EXPORTED_CLIP.format(
                clip=report.clip, frames=report.frames, path=report.output
            )
        )
    atomic_text(path, dumps(reports, indent=2) + NEWLINE)


def main() -> None:
    """Run the requested operation and surface actionable CLI errors.

    :return: No return value.
    :rtype: None
    """
    parser: ArgumentParser = make_parser()
    arguments: Namespace = parser.parse_args()
    try:
        config: Path = arguments.config.expanduser().resolve()
        settings: ProjectSettings = load_project(config)
        if arguments.command == TRANSITION_COMMAND:
            for path in build_transition_batch(config, settings):
                print(path)
        else:
            export_build(config, settings)
    except (OSError, ValueError, RuntimeError) as error:
        parser.error(str(error))
