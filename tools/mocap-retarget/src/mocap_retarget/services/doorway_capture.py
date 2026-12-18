"""Level the common take from feet observed on the doorway floor."""

from pathlib import Path
from typing import Final

from numpy import abs as absolute
from numpy import (
    array,
    concatenate,
    degrees,
    float64,
    isfinite,
    median,
    nanmedian,
)
from numpy.linalg import lstsq
from numpy.typing import NDArray
from pydantic import BaseModel
from scipy.optimize import OptimizeResult, least_squares
from scipy.spatial.transform import Rotation

from mocap_retarget.config.doorway import DoorwayProfile, FramePair
from mocap_retarget.models.capture import Capture, Cleanup
from mocap_retarget.services.body import normalize_take
from mocap_retarget.services.capture import (
    MILLIMETRES_PER_METRE,
    clean_points,
    read_capture,
)
from mocap_retarget.services.geometry import align_directions
from mocap_retarget.utils.constants import (
    CAPTURE_POINTS_FIELD,
    FLOOR_LEVEL_LOSS,
    FLOOR_MARKER_PARTS,
    LANDMARK_NAME,
    OUTPUT_DATA,
    RAW_NPY,
    SIDE_LANDMARK_PREFIXES,
    UP_VECTOR,
)
from mocap_retarget.utils.messages import (
    DOORWAY_CALIBRATION_PLANE,
    DOORWAY_CALIBRATION_SPANS,
    DOORWAY_CALIBRATION_TAKE,
)

FLOOR_LOSS_SCALE_M: Final[float] = 0.012
SMALL_TOE_INDEX: Final[int] = 2


class DoorwayLeveling(BaseModel):
    """Describe the fitted camera tilt and residual marker heights."""

    rotation_degrees: float
    median_fit_error_mm: float
    max_fit_error_mm: float


def _floor_observations(
    capture: Capture, spans: tuple[FramePair, ...]
) -> tuple[NDArray[float64], NDArray[float64]]:
    """Collect height observations with separate offsets per marker type.

    :param capture: Measured landmarks in camera coordinates.
    :type capture: Capture
    :param spans: Half-open stable spans with both feet supported.
    :type spans: tuple[FramePair, ...]
    :return: Least-squares rows and sample heights.
    :rtype: tuple[NDArray[float64], NDArray[float64]]
    """
    if not spans or any(
        not 0 <= start < stop <= len(capture.points) for start, stop in spans
    ):
        raise ValueError(DOORWAY_CALIBRATION_SPANS)
    samples: list[tuple[float, float, int, bool, bool]] = []
    elevations: list[float] = []
    for side in SIDE_LANDMARK_PREFIXES:
        for marker_index, name in enumerate(FLOOR_MARKER_PARTS):
            index: int = capture.names.index(
                LANDMARK_NAME.format(side=side, part=name)
            )
            for start, stop in spans:
                x, y, z = nanmedian(capture.points[start:stop, index], axis=0)
                samples.append(
                    (
                        x,
                        z,
                        1,
                        marker_index == 1,
                        marker_index == SMALL_TOE_INDEX,
                    )
                )
                elevations.append(y)
    return array(samples, dtype=float64), array(elevations)


def _fit_floor(
    table: NDArray[float64], elevations: NDArray[float64]
) -> tuple[Rotation, DoorwayLeveling]:
    """Fit the floor normal and the offsets for each marker type.

    :param table: World XZ, intercept and marker type rows.
    :type table: NDArray[float64]
    :param elevations: Measured camera heights in metres.
    :type elevations: NDArray[float64]
    :return: Correction rotation and error statistics.
    :rtype: tuple[Rotation, DoorwayLeveling]
    """
    if not (isfinite(table).all() and isfinite(elevations).all()):
        raise ValueError(DOORWAY_CALIBRATION_PLANE)
    fit, _, rank, _ = lstsq(table, elevations, rcond=None)
    if rank != table.shape[1]:
        raise ValueError(DOORWAY_CALIBRATION_PLANE)

    def residual(parameters: NDArray[float64]) -> NDArray[float64]:
        """Evaluate the marker residuals in metres.

        :param parameters: Floor slopes, height and marker offsets.
        :type parameters: NDArray[float64]
        :return: Predicted heights minus the observations.
        :rtype: NDArray[float64]
        """
        return table @ parameters - elevations

    result: OptimizeResult = least_squares(
        residual, fit, loss=FLOOR_LEVEL_LOSS, f_scale=FLOOR_LOSS_SCALE_M
    )
    up: NDArray[float64] = array((-result.x[0], 1, -result.x[1]))
    leveling: Rotation = align_directions(
        up[None], array([UP_VECTOR], dtype=float64)
    )[0]
    errors: NDArray[float64] = absolute(result.fun) * MILLIMETRES_PER_METRE
    return leveling, DoorwayLeveling(
        rotation_degrees=float(degrees(leveling.magnitude())),
        median_fit_error_mm=float(median(errors)),
        max_fit_error_mm=float(errors.max()),
    )


def level_doorway_capture(
    capture_dir: Path, cleanup: Cleanup, profile: DoorwayProfile
) -> tuple[Capture, DoorwayLeveling]:
    """Fit a robust floor plane and rotate the selected take onto it.

    :param capture_dir: Selected raw take in the common calibration session.
    :type capture_dir: Path
    :param cleanup: Capture axes and spike limit.
    :type cleanup: Cleanup
    :param profile: Stable spans and floor elevation after leveling.
    :type profile: DoorwayProfile
    :return: Normalized landmarks and camera leveling measurements.
    :rtype: tuple[Capture, DoorwayLeveling]
    """
    design: list[NDArray[float64]] = []
    heights: list[NDArray[float64]] = []
    captures: dict[str, Capture] = {}
    for take, spans in profile.calibration_plateaus.items():
        path: Path = capture_dir.parent / take / OUTPUT_DATA / RAW_NPY
        capture: Capture = read_capture(path, cleanup.axes)
        captures[take] = capture
        rows, samples = _floor_observations(capture, spans)
        design.append(rows)
        heights.append(samples)
    if capture_dir.name not in captures:
        raise ValueError(DOORWAY_CALIBRATION_TAKE)
    table: NDArray[float64] = concatenate(design)
    elevations: NDArray[float64] = concatenate(heights)
    leveling, report = _fit_floor(table, elevations)
    selected: Capture = captures[capture_dir.name]
    leveled: NDArray[float64] = leveling.apply(
        selected.points.reshape(-1, len(cleanup.axes))
    ).reshape(selected.points.shape)
    clean: NDArray[float64] = clean_points(
        leveled, cleanup.source_fps, 0, cleanup.max_spike_m
    )
    return normalize_take(
        selected.model_copy(update={CAPTURE_POINTS_FIELD: clean}),
        profile.leveled_floor_y_m,
    ), report
