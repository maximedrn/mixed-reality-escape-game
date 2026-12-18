"""Load named RTMPose trajectories and repair unreliable observations."""

from csv import DictReader
from itertools import takewhile
from pathlib import Path
from typing import Final

from numpy import (
    allclose,
    arange,
    asarray,
    bool_,
    float64,
    int64,
    interp,
    isfinite,
    load,
    nan,
)
from numpy.linalg import norm
from numpy.typing import NDArray
from scipy.signal import butter, sosfiltfilt

from mocap_retarget.models.capture import Capture
from mocap_retarget.utils.constants import (
    CAPTURE_CSV_TOLERANCE_MM,
    CSV_COORDINATES,
    CSV_FRAME,
    CSV_KEYPOINT,
    CSV_SUFFIX,
    EMPTY,
    FILTER_OUTPUT,
    FIRST_FRAME,
    UTF8,
)
from mocap_retarget.utils.messages import (
    CAPTURE_SHAPE,
    INVALID_AXES,
    INVALID_CUTOFF,
    MISSING_OBSERVATIONS,
)

AXES: Final[frozenset[int]] = frozenset((1, 2, 3))
MILLIMETRES_PER_METRE: Final[int] = 1000
MIN_FRAMES: Final[int] = 2
MIN_FILTER_FRAMES: Final[int] = 8
FILTER_ORDER: Final[int] = 2


def read_capture(file: Path, axes: tuple[int, int, int]) -> Capture:
    """Read one FreeMoCap body NPY and its matching keypoint CSV.

    :param file: Location of the FreeMoCap NPY.
    :type file: Path
    :param axes: Signed one-based indices for output X, Y and Z.
    :type axes: tuple[int, int, int]
    :return: Capture in glTF coordinates and metres.
    :rtype: Capture
    """
    if frozenset(abs(axis) for axis in axes) != AXES:
        raise ValueError(INVALID_AXES)
    with file.with_suffix(CSV_SUFFIX).open(
        encoding=UTF8, newline=EMPTY
    ) as csv:
        rows: DictReader[str] = DictReader(csv)
        if not {CSV_FRAME, CSV_KEYPOINT, *CSV_COORDINATES} <= set(
            rows.fieldnames or ()
        ):
            raise ValueError(CAPTURE_SHAPE)
        first_frame: list[dict[str, str]] = list(
            takewhile(lambda row: row[CSV_FRAME] == FIRST_FRAME, rows)
        )
    names: tuple[str, ...] = tuple(row[CSV_KEYPOINT] for row in first_frame)
    if not names or not all(names) or len(set(names)) != len(names):
        raise ValueError(CAPTURE_SHAPE)
    csv_positions: NDArray[float64] = asarray(
        [
            [
                float(row[axis]) if row[axis] else nan
                for axis in CSV_COORDINATES
            ]
            for row in first_frame
        ],
        dtype=float64,
    )
    raw: NDArray[float64] = asarray(
        load(file, allow_pickle=False), dtype=float64
    )
    if (
        raw.ndim != len(AXES)
        or raw.shape[1:] != (len(names), len(AXES))
        or len(raw) < MIN_FRAMES
        or not allclose(
            raw[0],
            csv_positions,
            rtol=0,
            atol=CAPTURE_CSV_TOLERANCE_MM,
            equal_nan=True,
        )
    ):
        raise ValueError(CAPTURE_SHAPE)
    source: list[int] = [abs(axis) - 1 for axis in axes]
    signs: NDArray[float64] = asarray(
        [1 if axis > 0 else -1 for axis in axes], dtype=float64
    )
    return Capture(
        names=names, points=raw[..., source] * signs / MILLIMETRES_PER_METRE
    )


def clean_points(
    points: NDArray[float64], fps: float, cutoff: float, max_spike: float
) -> NDArray[float64]:
    """Repair invalid samples and isolated spikes before filtering.

    An isolated spike departs from both neighbours while those neighbours
    agree. Sustained fast motion survives the spike check.

    :param points: Frame, keypoint and coordinate array in metres.
    :type points: NDArray[float64]
    :param fps: Capture frames per second.
    :type fps: float
    :param cutoff: Zero-phase Butterworth cutoff in hertz, or zero to bypass.
    :type cutoff: float
    :param max_spike: Minimum distance triggering isolated-spike removal.
    :type max_spike: float
    :return: Cleaned observations.
    :rtype: NDArray[float64]
    """
    if not 0 <= cutoff < fps / 2:
        raise ValueError(INVALID_CUTOFF)
    valid: NDArray[bool_] = isfinite(points).all(axis=2)
    before: NDArray[float64] = norm(points[1:-1] - points[:-2], axis=2)
    after: NDArray[float64] = norm(points[1:-1] - points[2:], axis=2)
    neighbours: NDArray[float64] = norm(points[:-2] - points[2:], axis=2)
    valid[1:-1] &= ~(
        (before > max_spike) & (after > max_spike) & (neighbours < max_spike)
    )
    result: NDArray[float64] = points.copy()
    frames: NDArray[int64] = arange(len(points))
    for joint, mask in enumerate(valid.T):
        if not mask.any():
            raise ValueError(MISSING_OBSERVATIONS.format(joint=joint))
        for axis in range(len(AXES)):
            result[:, joint, axis] = interp(
                frames, frames[mask], points[mask, joint, axis]
            )
    if cutoff and len(points) >= MIN_FILTER_FRAMES:
        sections: NDArray[float64] = butter(
            FILTER_ORDER, cutoff, fs=fps, output=FILTER_OUTPUT
        )
        return asarray(
            sosfiltfilt(
                sections, result, axis=0, padlen=MIN_FILTER_FRAMES - 1
            ),
            dtype=float64,
        )
    return result
