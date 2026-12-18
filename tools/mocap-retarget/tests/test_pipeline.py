"""Exercise the normal CLI path with a real FreeMoCap and glTF fixture."""

from pathlib import Path
from subprocess import run
from sys import executable
from typing import Final

from numpy import asarray, float64
from numpy.testing import assert_allclose
from numpy.typing import NDArray
from src.models.motion import Motion
from src.services.glb import Glb
from src.services.motion_io import load_motion, validate_trajectories

EXPECTED_FRAMES: Final = 25
EPSILON: Final = 1e-08


def test_walking_clip_exports_on_original_rig(tmp_path: Path) -> None:
    """Export and re-read exact glTF-local rotation tracks for a real take.

    :param tmp_path: Temporary configuration and build output.
    :type tmp_path: Path
    :return: No return value.
    :rtype: None
    """
    assets: Path = (
        Path(__file__).resolve().parents[3] / "assets/motion/monster"
    )
    rig: Path = assets / "models/rigged.glb"
    capture: Path = assets / "animation/capture/raw/walk_1"
    config: Path = tmp_path / "retarget.toml"
    config.write_text(
        f'model = "{rig}"\noutput = "generated"\n'
        '[cleanup]\nsource_fps = 30\n[[takes]]\nname = "walk"\n'
        f'capture = "{capture}"\nstart = 30\nstop = 55\n',
        encoding="utf-8",
    )
    run(
        [executable, "-m", "mocap_retarget", "build", "--config", str(config)],
        check=True,
    )
    directory: Path = tmp_path / "generated/geometric"
    exported: Motion = load_motion(directory / "walk.json")
    glb: Glb = Glb(directory / "walk.glb")
    assert exported.frame_count == EXPECTED_FRAMES
    assert exported.clip.in_place
    assert len(glb.data.animations) == 1
    assert validate_trajectories(rig, exported) < EPSILON
    translations: NDArray[float64] = asarray(
        exported.rig_pose.translations_xyz
    )[:, 0]
    assert_allclose(translations[:, [0, 2]], 0)
