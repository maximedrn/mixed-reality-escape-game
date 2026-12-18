"""Build geometric retargets from the selected capture takes."""

from collections.abc import Iterator
from math import floor as floor_count
from pathlib import Path

from numpy import arange, asarray, bool_, float64, isfinite
from numpy.typing import NDArray
from scipy.interpolate import PchipInterpolator
from src.models.motion import Motion
from src.services.glb import Glb
from src.services.motion_io import load_motion

from mocap_retarget.config.project import ProjectSettings, project_path
from mocap_retarget.models.capture import Capture, Cleanup, Take
from mocap_retarget.models.quality import QualityReport
from mocap_retarget.models.skeleton import Animation, Skeleton
from mocap_retarget.services.body import (
    build_human,
    normalize_take,
    sample_body,
)
from mocap_retarget.services.capture import (
    MIN_FRAMES,
    clean_points,
    read_capture,
)
from mocap_retarget.services.contacts import lock_contacts, planted_feet
from mocap_retarget.services.export import make_motion, publish_clip
from mocap_retarget.services.quality import measure_feet, measure_positions
from mocap_retarget.services.skeleton import (
    load_skeleton,
)
from mocap_retarget.services.solve import leg_length, solve_pose
from mocap_retarget.utils.constants import (
    CSV_SUFFIX,
    GEOMETRIC_BACKEND,
    GLB_SUFFIX,
    JSON_SUFFIX,
    OUTPUT_DATA,
    RAW_NPY,
    REPORT_FILE,
    RIGID_NPY,
    Joint,
)
from mocap_retarget.utils.messages import (
    DUPLICATE_TAKE_NAMES,
    NO_TAKES,
    NONFINITE_ANIMATION,
    REPLACE_INPUT,
    RESERVED_TAKE_NAME,
    TRIM_RANGE,
)


def selected_take(config: Path, take: Take, cleanup: Cleanup) -> Capture:
    """Read and trim one configured FreeMoCap take.

    :param config: File declaring input paths.
    :type config: Path
    :param take: Capture directory, name and half-open trim range.
    :type take: Take
    :param cleanup: Capture convention shared by the batch.
    :type cleanup: Cleanup
    :return: Calibrated capture with the selected source frames.
    :rtype: Capture
    """
    source: str = RIGID_NPY if cleanup.rigid else RAW_NPY
    capture: Capture = read_capture(
        project_path(config, take.capture) / OUTPUT_DATA / source, cleanup.axes
    )
    stop: int = take.stop if take.stop is not None else len(capture.points)
    if stop > len(capture.points) or stop - take.start < MIN_FRAMES:
        raise ValueError(TRIM_RANGE.format(take=take.name))
    return Capture(
        names=capture.names, points=capture.points[take.start : stop]
    )


def resample_take(
    capture: Capture, cleanup: Cleanup, fps: int, *, playback_rate: float = 1
) -> Capture:
    """Resample clean observations at the chosen model or export rate.

    :param capture: Normalized units and axes for the selected range.
    :type capture: Capture
    :param cleanup: Filtering parameters and original FPS.
    :type cleanup: Cleanup
    :param fps: Desired skeletal sample rate.
    :type fps: int
    :param playback_rate: Playback speed relative to the recording.
    :type playback_rate: float
    :return: Frame-aligned observations at the requested rate.
    :rtype: Capture
    """
    points: NDArray[float64] = capture.points
    playback_fps: float = cleanup.source_fps * playback_rate
    if playback_fps == fps:
        return Capture(names=capture.names, points=points)
    new_count: int = floor_count((len(points) - 1) * fps / playback_fps) + 1
    if new_count < MIN_FRAMES:
        raise ValueError(TRIM_RANGE.format(take=RAW_NPY))
    origin: NDArray[float64] = (
        arange(len(points), dtype=float64) / playback_fps
    )
    target: NDArray[float64] = arange(new_count, dtype=float64) / fps
    return Capture(
        names=capture.names,
        points=asarray(
            PchipInterpolator(origin, points, axis=0)(target), dtype=float64
        ),
    )


def build_batch(
    config: Path, settings: ProjectSettings
) -> Iterator[QualityReport]:
    """Process the selected takes and publish verified animation clips.

    :param config: TOML file used for relative path resolution.
    :type config: Path
    :param settings: Validated project configuration.
    :type settings: ProjectSettings
    :yield: A quality report for each exported clip.
    :ytype: QualityReport
    """
    if not settings.takes:
        raise ValueError(NO_TAKES)
    if len({take.name.casefold() for take in settings.takes}) != len(
        settings.takes
    ):
        raise ValueError(DUPLICATE_TAKE_NAMES)
    for take in settings.takes:
        if take.name.casefold() + JSON_SUFFIX == REPORT_FILE:
            raise ValueError(RESERVED_TAKE_NAME.format(name=take.name))
    model: Path = project_path(config, settings.model)
    rig: Skeleton = load_skeleton(model)
    gltf: Glb = Glb(model)
    output: Path = project_path(config, settings.output) / GEOMETRIC_BACKEND
    limits: Path | None = (
        project_path(config, settings.constraints)
        if settings.constraints
        else None
    )
    guard_build_outputs(config, settings, output)
    for take, reference, final, contacts in solve_batch(config, settings, rig):
        motion: Motion = make_motion(
            gltf,
            final,
            take.name,
            loop=take.loop,
        )
        destination: Path = publish_clip(model, output, motion, limits)
        exported: Motion = load_motion(destination.with_suffix(JSON_SUFFIX))
        yield QualityReport(
            clip=take.name,
            output=destination,
            frames=motion.frame_count,
            fps=settings.fps,
            world_feet=measure_feet(final, contacts),
            in_place_feet=measure_positions(
                asarray(exported.positions_xyz, dtype=float64),
                tuple(marker.bone for marker in exported.markers),
                contacts,
                settings.fps,
            ),
            geometric_before_lock_feet=measure_feet(reference, contacts),
        )


type SolvedTake = tuple[Take, Animation, Animation, NDArray[bool_]]


def solve_batch(
    config: Path,
    settings: ProjectSettings,
    rig: Skeleton,
) -> Iterator[SolvedTake]:
    """Solve all requested poses before the shared GLB export step.

    :param config: File declaring capture paths.
    :type config: Path
    :param settings: Validated project settings and take selection.
    :type settings: ProjectSettings
    :param rig: Original target rig.
    :type rig: Skeleton
    :yield: The take, reference, reconstructed pose and observed contacts.
    :ytype: SolvedTake
    """
    for take in settings.takes:
        capture: Capture = prepared_capture(config, settings, take)
        normalized: Capture = normalize_take(capture, settings.floor_y_m)
        yield (take, *fit_take(normalized, rig, settings.fps))


def prepared_capture(
    config: Path,
    settings: ProjectSettings,
    take: Take,
    *,
    playback_rate: float = 1,
) -> Capture:
    """Load cleaned landmarks at export FPS before camera-floor normalization.

    :param config: Project configuration declaring the source paths.
    :type config: Path
    :param settings: Cleanup policy and export FPS.
    :type settings: ProjectSettings
    :param take: Capture directory and optional source-frame crop.
    :type take: Take
    :param playback_rate: Playback speed relative to the recording.
    :type playback_rate: float
    :return: Cleaned landmarks in converted camera axes.
    :rtype: Capture
    """
    capture: Capture = selected_take(config, take, settings.cleanup)
    cleanup: Cleanup = settings.cleanup
    clean: Capture = Capture(
        names=capture.names,
        points=clean_points(
            capture.points,
            cleanup.source_fps,
            cleanup.cutoff_hz,
            cleanup.max_spike_m,
        ),
    )
    return resample_take(
        clean, cleanup, settings.fps, playback_rate=playback_rate
    )


def fit_take(
    capture: Capture, rig: Skeleton, fps: int
) -> tuple[Animation, Animation, NDArray[bool_]]:
    """Retarget one capture and stabilize its supporting feet.

    :param capture: Normalized landmarks at output FPS.
    :type capture: Capture
    :param rig: Target skinned skeleton.
    :type rig: Skeleton
    :param fps: Animation sample rate.
    :type fps: int
    :return: Reference, locked output and accepted contact mask.
    :rtype: tuple[Animation, Animation, NDArray[bool_]]
    """
    points: dict[Joint, NDArray[float64]] = sample_body(capture)
    source: Skeleton = build_human(points)
    contacts: NDArray[bool_] = planted_feet(capture, fps)
    reference: Animation = solve_pose(
        rig, points, fps, leg_length(rig) / leg_length(source)
    )
    if (
        not isfinite(reference.rotations).all()
        or not isfinite(reference.root_positions).all()
    ):
        raise ValueError(NONFINITE_ANIMATION)
    return reference, lock_contacts(reference, contacts), contacts


def guard_build_outputs(
    config: Path, settings: ProjectSettings, output: Path
) -> None:
    """Protect configuration, rig and input assets from planned outputs.

    :param config: File declaring all relative paths.
    :type config: Path
    :param settings: Project settings and optional input assets.
    :type settings: ProjectSettings
    :param output: Output directory for the requested backend.
    :type output: Path
    :return: No return value.
    :rtype: None
    """
    protected: set[Path] = {config, project_path(config, settings.model)}
    if settings.constraints is not None:
        protected.add(project_path(config, settings.constraints))
    source: str = RIGID_NPY if settings.cleanup.rigid else RAW_NPY
    for take in settings.takes:
        points: Path = (
            project_path(config, take.capture) / OUTPUT_DATA / source
        )
        protected.update(
            (points.resolve(), points.with_suffix(CSV_SUFFIX).resolve())
        )
    paths: set[Path] = {(output / REPORT_FILE).resolve()}
    paths.update(
        (output / (take.name + extension)).resolve()
        for take in settings.takes
        for extension in (GLB_SUFFIX, JSON_SUFFIX)
    )
    if {str(path).casefold() for path in protected} & {
        str(path).casefold() for path in paths
    }:
        raise ValueError(REPLACE_INPUT)
