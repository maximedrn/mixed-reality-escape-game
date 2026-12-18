"""Exercise RTMPose capture input and robust temporal cleanup."""

from pathlib import Path
from typing import Final

from numpy import arange, array, float64, nan, repeat, save
from numpy.testing import assert_allclose
from numpy.typing import NDArray
from pytest import raises

from mocap_retarget.models.capture import Capture, Cleanup
from mocap_retarget.services.capture import clean_points, read_capture

NPY_SUFFIX: Final = ".npy"
CSV_SUFFIX: Final = ".csv"
UTF8: Final = "utf-8"
SAMPLE_COUNT: Final = 11
SAMPLE_STEP: Final = 0.01
FPS: Final = 30
SPIKE_THRESHOLD: Final = 0.08
NTSC_NUMERATOR: Final = 30_000
NTSC_DENOMINATOR: Final = 1001
FRACTIONAL_RATE: Final = NTSC_NUMERATOR / NTSC_DENOMINATOR
FILTER_CUTOFF: Final = 6.0


def test_capture_reads_landmark_order_and_normalizes_axes(
    tmp_path: Path,
) -> None:
    """Use the labels in the capture CSV and convert millimetres to metres.

    :param tmp_path: Temporary capture folder.
    :type tmp_path: Path
    :return: No return value.
    :rtype: None
    """
    stem: Path = tmp_path / "rtmpose_body_3d_xyz"
    stem.with_suffix(CSV_SUFFIX).write_text(
        "frame,keypoint,x,y,z\n0,first,1000,2000,-3000\n0,second,1000,2000,-3000\n"
        "1,first,0,0,0\n1,second,0,0,0\n",
        encoding=UTF8,
    )
    save(stem.with_suffix(NPY_SUFFIX), array([[[1000, 2000, -3000]] * 2] * 2))
    capture: Capture = read_capture(stem.with_suffix(NPY_SUFFIX), (1, -3, 2))
    assert capture.names == ("first", "second")
    assert_allclose(capture.points[0, 0], [1, 3, 2])


def test_cleanup_repairs_isolated_jumps_without_lag() -> None:
    """Preserve a steady trajectory while repairing gaps and isolated spikes.

    :return: No return value.
    :rtype: None
    """
    reference: NDArray[float64] = repeat(
        arange(SAMPLE_COUNT, dtype=float64)[:, None, None] * SAMPLE_STEP,
        3,
        axis=2,
    )
    corrupted: NDArray[float64] = reference.copy()
    corrupted[3] = nan
    corrupted[6] += 1
    assert_allclose(
        clean_points(corrupted, FPS, 0, SPIKE_THRESHOLD), reference
    )


def test_malformed_capture_csv_reports_shape_error(tmp_path: Path) -> None:
    """Reject incorrect CSV headers before handing data to the skeletal solve.

    :param tmp_path: Temporary capture folder.
    :type tmp_path: Path
    :return: No return value.
    :rtype: None
    """
    file: Path = tmp_path / "bad.npy"
    file.with_suffix(CSV_SUFFIX).write_text(
        "frame,other\n0,first\n", encoding=UTF8
    )
    save(file, array([[[0, 0, 0]]] * 2))
    with raises(ValueError, match="keypoint CSV disagree"):
        read_capture(file, (1, -3, 2))


def test_capture_accepts_fractional_recording_rate() -> None:
    """The native source rate can represent fractional camera frame rates.

    :return: No return value.
    :rtype: None
    """
    settings: Cleanup = Cleanup(source_fps=FRACTIONAL_RATE)
    assert settings.source_fps == FRACTIONAL_RATE


def test_short_fast_motion_survives_cleanup() -> None:
    """Keep a consistently fast gesture even when the clip is very short.

    :return: No return value.
    :rtype: None
    """
    points: NDArray[float64] = array(
        [[[0.0, 0.0, 0.0]], [[0.0, 0.0, 0.3]], [[0.0, 0.0, 0.6]]]
    )
    assert_allclose(
        clean_points(points, FPS, FILTER_CUTOFF, SPIKE_THRESHOLD), points
    )
