"""Use FreeMoCap's Blender addon to publish a verified FBX animation."""

from importlib.machinery import ModuleSpec
from importlib.util import find_spec
from json import dumps
from pathlib import Path
from subprocess import CompletedProcess, TimeoutExpired, run

from src.models.runtime import FbxExport
from src.utils.constants import (
    BINARY_READ_MODE,
    BLEND_EXTENSION,
    BLENDER_ADDON_MODULE,
    BLENDER_BACKGROUND,
    BLENDER_DISABLE_AUTOEXEC,
    BLENDER_EXIT_CODE,
    BLENDER_EXPRESSION,
    BLENDER_FACTORY,
    BLENDER_FAILURE_CODE,
    BLENDER_HELPER_MODULE,
    BLENDER_LOG_LIMIT,
    BLENDER_SCRIPT,
    BLENDER_SEPARATOR,
    BLENDER_STARTUP,
    DECODE_ERRORS,
    EXPORT_OPTIONS,
    FBX_DIRECTORY,
    FBX_EXTENSION,
    FBX_FORMAT,
    FBX_HEADER,
    FORMATS_OPTION,
    FPS_OPTION,
    REST_POSE_OPTION,
    RIG_OPTIONS,
    TIMING_OPTIONS,
    UTF8_ENCODING,
)
from src.utils.messages import (
    BLENDER_EXPORT_FAILED,
    MISSING_FBX,
    MISSING_FREEMOCAP,
    PROCESS_TIMED_OUT,
)


def module_path(name: str) -> Path:
    """Locate a script or package installed by the locked FreeMoCap dependency.

    :param name: Import name of the script or package.
    :type name: str
    :return: Absolute path to the Python source file.
    :rtype: Path
    """
    spec: ModuleSpec | None = find_spec(name)
    if spec is None or spec.origin is None:
        raise RuntimeError(MISSING_FREEMOCAP)
    return Path(spec.origin).resolve()


def export_fbx(
    recording: Path, config: FbxExport, fps: float, timeout: float
) -> None:
    """Export the MediaPipe recording with Blender's own Python libraries.

    :param recording: Staged recording with native MediaPipe outputs.
    :type recording: Path
    :param config: Validated Blender path and rest pose.
    :type config: FbxExport
    :param fps: Frame rate read from the synchronized input videos.
    :type fps: float
    :param timeout: Seconds remaining for the clip.
    :type timeout: float
    :return: No return value.
    :rtype: None
    """
    if timeout <= 0:
        raise TimeoutError(PROCESS_TIMED_OUT.format(name=recording.name))
    site_packages: Path = module_path(BLENDER_ADDON_MODULE).parent.parent
    options: str = dumps(
        {
            EXPORT_OPTIONS: {FORMATS_OPTION: [FBX_FORMAT]},
            RIG_OPTIONS: {REST_POSE_OPTION: config.rest_pose},
            TIMING_OPTIONS: {FPS_OPTION: fps},
        }
    )
    command: list[str] = [
        str(config.blender_executable),
        BLENDER_BACKGROUND,
        BLENDER_FACTORY,
        BLENDER_DISABLE_AUTOEXEC,
        BLENDER_EXIT_CODE,
        BLENDER_FAILURE_CODE,
        BLENDER_EXPRESSION,
        BLENDER_STARTUP,
        BLENDER_SCRIPT,
        str(module_path(BLENDER_HELPER_MODULE)),
        BLENDER_SEPARATOR,
        str(site_packages),
        str(recording),
        str(recording.with_suffix(BLEND_EXTENSION)),
        options,
    ]
    try:
        result: CompletedProcess[str] = run(
            command,
            cwd=recording.parent,
            check=False,
            capture_output=True,
            encoding=UTF8_ENCODING,
            errors=DECODE_ERRORS,
            timeout=timeout,
        )
    except TimeoutExpired as error:
        raise TimeoutError(
            PROCESS_TIMED_OUT.format(name=recording.name)
        ) from error
    if result.returncode:
        detail: str = (result.stderr or result.stdout)[-BLENDER_LOG_LIMIT:]
        raise RuntimeError(BLENDER_EXPORT_FAILED.format(detail=detail.strip()))
    path: Path = recording / FBX_DIRECTORY / (recording.name + FBX_EXTENSION)
    if not path.is_file() or path.stat().st_size <= len(FBX_HEADER):
        raise RuntimeError(MISSING_FBX.format(path=path))
    with path.open(BINARY_READ_MODE) as stream:
        if stream.read(len(FBX_HEADER)) != FBX_HEADER:
            raise RuntimeError(MISSING_FBX.format(path=path))
