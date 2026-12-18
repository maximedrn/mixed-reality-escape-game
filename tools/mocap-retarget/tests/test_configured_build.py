"""Exercise the clip TOMLs through the public build command."""

from json import loads
from pathlib import Path
from subprocess import run
from sys import executable
from typing import Final

from numpy import arange, asarray, float64, ptp
from numpy.testing import assert_allclose
from numpy.typing import NDArray
from pytest import mark
from src.models.motion import Motion
from src.services.build import validate_export
from src.services.motion_io import load_motion, validate_trajectories

from mocap_retarget.config.clip import FinalPose, load_clip_settings
from mocap_retarget.models.skeleton import Skeleton
from mocap_retarget.services.skeleton import load_skeleton
from mocap_retarget.utils.constants import DOORWAY_CLIPS, REPORT_FILE

UTF8: Final = "utf-8"
CAPTURE_CLEANUP: Final = "[cleanup]\nsource_fps = 30\nrigid = false\n"
BLEND_FRAMES: Final = 7
NONZERO_PATH_M: Final = 0.02
EPSILON: Final = 1e-8
HUMANOID_SIDES: Final = 2
GRIP_DOT_LIMIT: Final = 0.99
ASSETS: Final[Path] = (
    Path(__file__).resolve().parents[3] / "assets/motion/monster"
)
RIG: Final[Path] = ASSETS / "models/rigged.glb"
CLIPS: Final[Path] = ASSETS / "animation/retarget"
BUILD_COMMAND: Final[tuple[str, ...]] = (
    executable,
    "-m",
    "mocap_retarget",
    "build",
    "--config",
)


def test_configured_build_exports_blend_and_world_sequence(
    tmp_path: Path,
) -> None:
    """Write separate clips and one full path from two actual capture ranges.

    :param tmp_path: Temporary input TOMLs and output directory.
    :type tmp_path: Path
    :return: None.
    :rtype: None
    """
    capture: Path = ASSETS / "animation/capture/raw/walk_1"
    (tmp_path / "left.toml").write_text(
        f'name = "left"\ncapture = "{capture}"\nstart = 52\nstop = 104\n'
        '[[transitions]]\ntarget = "right"\nexit_window_s = [0.7, 1.4]\n'
        "entry_window_s = [0.0, 0.9]\nduration_s = 0.2\n",
        encoding=UTF8,
    )
    (tmp_path / "right.toml").write_text(
        f'name = "right"\ncapture = "{capture}"\nstart = 75\nstop = 124\n',
        encoding=UTF8,
    )
    config: Path = tmp_path / "project.toml"
    config.write_text(
        f'model = "{RIG}"\noutput = "generated"\nfloor_y_m = -0.69\n'
        'clip_configs = ["left.toml", "right.toml"]\n'
        + CAPTURE_CLEANUP
        + '[[sequences]]\nname = "sequence"\nclips = ["left", "right"]\n',
        encoding=UTF8,
    )
    run(
        [*BUILD_COMMAND, str(config)],
        check=True,
    )
    directory: Path = tmp_path / "generated/geometric"
    blend: Motion = load_motion(directory / "left_to_right.json")
    sequence: Motion = load_motion(directory / "sequence.json")
    assert blend.frame_count == BLEND_FRAMES and blend.clip.in_place
    assert not sequence.clip.in_place
    root: NDArray[float64] = asarray(
        sequence.rig_pose.translations_xyz, dtype=float64
    )[:, 0]
    assert ptp(root[:, 2]) > NONZERO_PATH_M
    assert_allclose(asarray(blend.rig_pose.translations_xyz)[:, 0, [0, 2]], 0)
    for name in ("left", "right", "left_to_right", "sequence"):
        motion: Motion = load_motion(directory / f"{name}.json")
        validate_export(directory / f"{name}.glb", motion)
        assert validate_trajectories(RIG, motion) < EPSILON
    report: dict[str, object] = loads(
        (directory / REPORT_FILE).read_text(encoding=UTF8)
    )
    assert report["errors"] == []


def test_doorway_build_shares_exact_boundary_poses(tmp_path: Path) -> None:
    """Export the doorway from one raw take and keep its supporting foot fixed.

    :param tmp_path: Temporary config and export destination.
    :type tmp_path: Path
    :return: None.
    :rtype: None
    """
    names: tuple[str, str, str] = DOORWAY_CLIPS
    entries: str = ", ".join(f'"{CLIPS / (name + ".toml")}"' for name in names)
    config: Path = tmp_path / "doorway.toml"
    config.write_text(
        f'model = "{RIG}"\noutput = "review"\nclip_configs = [{entries}]\n'
        f'doorway_profile = "{CLIPS / "doorway_profile.toml"}"\n'
        + CAPTURE_CLEANUP,
        encoding=UTF8,
    )
    run(
        [*BUILD_COMMAND, str(config)],
        check=True,
    )
    directory: Path = tmp_path / "review/geometric"
    duck, walk, stand = (
        load_motion(directory / f"{name}.json") for name in names
    )
    assert duck.rig_pose.rotations_xyzw[-1] == walk.rig_pose.rotations_xyzw[0]
    assert walk.rig_pose.rotations_xyzw[-1] == stand.rig_pose.rotations_xyzw[0]
    sequence: Motion = load_motion(directory / "door_crossing.json")
    assert (
        sequence.frame_count
        == sum(motion.frame_count for motion in (duck, walk, stand))
        - len(names)
        + 1
    )
    assert not sequence.clip.in_place
    door: dict[str, object] = loads(
        (directory / REPORT_FILE).read_text(encoding=UTF8)
    )["doorway"]
    source_start: int = door["source_ranges_inclusive"][names[1]][0]
    output_start: int = door["timeline_ranges_inclusive"][names[1]][0]
    offset: int = output_start - source_start
    positions: NDArray[float64] = asarray(sequence.positions_xyz)
    for (first, last), name in zip(
        door["swing_source_frames"], ("RightFoot", "LeftFoot"), strict=True
    ):
        marker: int = next(
            index
            for index, joint in enumerate(sequence.markers)
            if joint.name.endswith(name)
        )
        support: NDArray[float64] = positions[
            first + offset : last + offset + 1, marker
        ]
        assert_allclose(ptp(support, axis=0), 0, atol=EPSILON)
    validate_export(directory / "door_crossing.glb", sequence)
    assert validate_trajectories(RIG, sequence) < EPSILON


@mark.parametrize(
    "clip_name",
    (
        "barrel_open",
        "chest_open",
        "curtain_open_left",
        "curtain_open_right",
        "locker_open",
    ),
)
def test_prop_action_exports_planted_feet_and_active_hand_grip(
    tmp_path: Path,
    clip_name: str,
) -> None:
    """Plant both feet and curl only the hand that reaches for the prop.

    :param tmp_path: Temporary config and export destination.
    :type tmp_path: Path
    :param clip_name: Configured prop action with a right-handed reach.
    :type clip_name: str
    :return: None.
    :rtype: None
    """
    clip: Path = CLIPS / f"{clip_name}.toml"
    config: Path = tmp_path / "prop.toml"
    config.write_text(
        f'model = "{RIG}"\noutput = "prop"\nfloor_y_m = -0.69\n'
        f'clip_configs = ["{clip}"]\n' + CAPTURE_CLEANUP,
        encoding=UTF8,
    )
    run([*BUILD_COMMAND, str(config)], check=True)
    directory: Path = tmp_path / "prop/geometric"
    motion: Motion = load_motion(directory / f"{clip_name}.json")
    assert not motion.clip.in_place
    positions: NDArray[float64] = asarray(motion.positions_xyz)
    feet: list[int] = [
        index
        for index, marker in enumerate(motion.markers)
        if marker.name.endswith("Foot")
    ]
    assert len(feet) == HUMANOID_SIDES
    assert_allclose(ptp(positions[:, feet], axis=0), 0, atol=EPSILON)
    rig: Skeleton = load_skeleton(RIG)
    rotations: NDArray[float64] = asarray(motion.rig_pose.rotations_xyzw)
    left_fingers: list[int] = [
        index
        for index, name in enumerate(rig.names)
        if name.startswith("mixamorig:LeftHand") and name[-1].isdigit()
    ]
    assert left_fingers
    left_alignment: NDArray[float64] = abs(
        (rotations[:, left_fingers] * rig.rotations[left_fingers]).sum(axis=-1)
    )
    assert_allclose(left_alignment, 1, rtol=0, atol=EPSILON)
    right_index: int = next(
        index
        for index, name in enumerate(rig.names)
        if name.endswith("RightHandIndex1")
    )
    right_alignment: NDArray[float64] = abs(
        rotations[:, right_index] @ rig.rotations[right_index]
    )
    final_pose: FinalPose | None = load_clip_settings(clip).final_pose
    assert (
        final_pose is not None and final_pose.right_grip_timing_s is not None
    )
    close_start, contact, release, open_end = final_pose.right_grip_timing_s
    time: NDArray[float64] = (
        arange(motion.frame_count, dtype=float64) / motion.clip.fps
    )
    assert_allclose(
        right_alignment[time <= close_start], 1, rtol=0, atol=EPSILON
    )
    held: NDArray[float64] = right_alignment[
        (time >= contact) & (time <= release)
    ]
    assert held.size and (held < GRIP_DOT_LIMIT).all()
    closing: NDArray[float64] = right_alignment[
        (time > close_start) & (time < contact)
    ]
    assert ((closing < 1 - EPSILON) & (closing >= GRIP_DOT_LIMIT)).any()
    assert_allclose(right_alignment[time >= open_end], 1, rtol=0, atol=EPSILON)
    validate_export(directory / f"{clip_name}.glb", motion)
    assert validate_trajectories(RIG, motion) < EPSILON
