"""Bake in-place slices using the existing motion schema and GLB validator."""

from pathlib import Path
from tempfile import TemporaryDirectory

from numpy import asarray, float64, linspace, quantile
from numpy.typing import NDArray
from scipy.spatial.transform import Rotation
from src.models.motion import (
    ClipInfo,
    CoordinateSystem,
    CoordinateValue,
    Marker,
    Motion,
    RigPose,
)
from src.services.build import validate_export
from src.services.constraints import constrain_motion
from src.services.glb import Glb, build_animated_glb, marker_trajectories

from mocap_retarget.models.skeleton import Animation
from mocap_retarget.services.skeleton import short_name
from mocap_retarget.utils.constants import (
    GLB_SUFFIX,
    GROUND_QUANTILE,
    INPLACE_AXES,
    JSON_SUFFIX,
    LOOP_BLEND_FRAMES,
    LOOP_MIN_FRAMES,
    NEWLINE,
    UTF8,
    Joint,
)
from mocap_retarget.utils.messages import LOOP_TOO_SHORT, REPLACE_INPUT


def close_loop(animation: Animation) -> Animation:
    """Distribute loop-end alignment across the last few frames.

    :param animation: A trimmed period with close start and end poses.
    :type animation: Animation
    :return: Pose sequence with exactly matching boundary rotations.
    :rtype: Animation
    """
    frames: int = len(animation.rotations)
    if frames < LOOP_MIN_FRAMES:
        raise ValueError(LOOP_TOO_SHORT)
    length: int = min(LOOP_BLEND_FRAMES, frames // 2)
    weights: NDArray[float64] = linspace(0, 1, length)
    weights = weights * weights * (3 - 2 * weights)
    rotations: NDArray[float64] = animation.rotations.copy()
    root: NDArray[float64] = animation.root_positions.copy()
    for joint in range(len(animation.skeleton.names)):
        source: Rotation = Rotation.from_quat(rotations[-length:, joint])
        target: Rotation = Rotation.from_quat(rotations[0, joint])
        delta: NDArray[float64] = asarray(
            (source.inv() * target).as_rotvec(), dtype=float64
        )
        rotations[-length:, joint] = (
            source * Rotation.from_rotvec(delta * weights[:, None])
        ).as_quat()
    root[-length:, 1] += (root[0, 1] - root[-length:, 1]) * weights
    rotations[-1] = rotations[0]
    return Animation(
        skeleton=animation.skeleton,
        rotations=rotations,
        root_positions=root,
        fps=animation.fps,
    )


def make_motion(
    rig: Glb,
    animation: Animation,
    name: str,
    *,
    loop: bool = False,
    ground_offset: float | None = None,
    remove_root_motion: bool = True,
    bake_loop: bool = True,
) -> Motion:
    """Build a motion JSON object with the source rig signature.

    :param rig: Original source GLB read by the motion exporter.
    :type rig: Glb
    :param animation: Animated local rotations and absolute root path.
    :type animation: Animation
    :param name: Public clip name.
    :type name: str
    :param loop: Whether a period should be closed at its boundary.
    :type loop: bool
    :param ground_offset: Fixed floor offset, or estimate from toe positions.
    :type ground_offset: float | None
    :param remove_root_motion: Remove the captured world-space planar path.
    :type remove_root_motion: bool
    :param bake_loop: Whether to close a loop during export.
    :type bake_loop: bool
    :return: Validated motion with regenerated marker positions.
    :rtype: Motion
    """
    if loop and bake_loop:
        animation = close_loop(animation)
    names: list[str] = list(animation.skeleton.names)
    root: NDArray[float64] = animation.root_positions.copy()
    if remove_root_motion:
        root[:, INPLACE_AXES] = 0
    translations: NDArray[float64] = root[:, None]
    positions: NDArray[float64] = marker_trajectories(
        rig, names, names, animation.rotations, names[:1], translations
    )
    toes: list[int] = [
        index
        for index, bone in enumerate(names)
        if short_name(bone) in (Joint.LEFT_TOE, Joint.RIGHT_TOE)
    ]
    ground: float | None = ground_offset
    if ground is None:
        ground = (
            -float(quantile(positions[:, toes, 1], GROUND_QUANTILE))
            if toes
            else 0.0
        )
    positions[:, :, 1] += ground
    return Motion(
        schema_version=2,
        clip=ClipInfo(
            name=name,
            fps=animation.fps,
            loop=loop,
            in_place=remove_root_motion,
        ),
        coordinates=CoordinateSystem(
            space=CoordinateValue.SPACE,
            units=CoordinateValue.UNITS,
            up=CoordinateValue.UP,
            forward=CoordinateValue.FORWARD,
        ),
        source_rig_signature=rig.signature(2),
        markers=[Marker(name=bone, bone=bone) for bone in names],
        positions_xyz=positions.tolist(),
        rig_pose=RigPose(
            bone_names=names,
            rotations_xyzw=animation.rotations.tolist(),
            translation_bone_names=names[:1],
            translations_xyz=translations.tolist(),
        ),
        ground_offset_y=ground,
    )


def publish_clip(
    model: Path, directory: Path, motion: Motion, constraints: Path | None
) -> Path:
    """Validate the animation payload before publishing its JSON and GLB.

    :param model: Static base rig file.
    :type model: Path
    :param directory: Output folder for one backend.
    :type directory: Path
    :param motion: Validated in-place motion.
    :type motion: Motion
    :param constraints: Optional existing joint limits JSON.
    :type constraints: Path | None
    :return: Path to the verified animation GLB.
    :rtype: Path
    """
    name: str = motion.clip.name
    glb: Path = directory / (name + GLB_SUFFIX)
    motion_json: Path = directory / (name + JSON_SUFFIX)
    if (
        model.resolve() == glb.resolve()
        or constraints == motion_json.resolve()
    ):
        raise ValueError(REPLACE_INPUT)
    directory.mkdir(parents=True, exist_ok=True)
    if constraints is not None:
        motion = constrain_motion(model, motion, constraints).motion
    with TemporaryDirectory(dir=directory) as temporary:
        staged: Path = Path(temporary) / glb.name
        build_animated_glb(model, motion, staged)
        validate_export(staged, motion)
        staged_json: Path = Path(temporary) / motion_json.name
        staged_json.write_text(
            motion.model_dump_json(indent=2) + NEWLINE, encoding=UTF8
        )
        staged.replace(glb)
        staged_json.replace(motion_json)
    return glb
