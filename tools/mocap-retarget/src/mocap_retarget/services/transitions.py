"""Create in-between animations with exact incoming and outgoing anchors."""

from collections.abc import Iterator
from pathlib import Path

from numpy import asarray, bool_, concatenate, float64, linspace, repeat, zeros
from numpy.typing import NDArray
from scipy.spatial.transform import Rotation
from src.models.motion import Motion, RigPose
from src.services.glb import Glb
from src.services.motion_io import load_motion

from mocap_retarget.config.project import ProjectSettings, project_path
from mocap_retarget.config.transition import TransitionSettings
from mocap_retarget.models.skeleton import Animation, Skeleton
from mocap_retarget.services.contacts import lock_contacts
from mocap_retarget.services.export import make_motion, publish_clip
from mocap_retarget.services.geometry import vector_length
from mocap_retarget.services.skeleton import (
    load_skeleton,
    short_name,
    world_pose,
)
from mocap_retarget.utils.constants import (
    GEOMETRIC_BACKEND,
    GLB_SUFFIX,
    JSON_SUFFIX,
    LEGS,
    TRANSITION_DIRECTORY,
    TRANSITION_STANCE_DISTANCE_M,
    TRANSITION_STANCE_HEIGHT_M,
    TRANSITION_STANCE_SPEED_MPS,
)
from mocap_retarget.utils.messages import (
    DUPLICATE_TAKE_NAMES,
    NO_TRANSITIONS,
    OUTPUT_ANCHOR_COLLISION,
    TRANSITION_ANCHORS,
    TRANSITION_RIG_MISMATCH,
    TRANSITION_ROOT_TRANSLATION,
)


def load_clip(path: Path, skeleton: Skeleton, gltf: Glb) -> Animation:
    """Read a motion JSON on the original rig with spatially grounded roots.

    :param path: Compatible motion JSON exported by the tool or motion CLI.
    :type path: Path
    :param skeleton: Parent-first ordering of the static rig.
    :type skeleton: Skeleton
    :param gltf: Static glTF used to verify rest signature.
    :type gltf: Glb
    :return: Animation ready for anchored transition windows.
    :rtype: Animation
    """
    motion: Motion = load_motion(path)
    if motion.source_rig_signature != gltf.signature(motion.schema_version):
        raise ValueError(TRANSITION_RIG_MISMATCH)
    pose: RigPose = motion.rig_pose
    rotations: NDArray[float64] = repeat(
        skeleton.rotations[None], motion.frame_count, axis=0
    )
    for index, name in enumerate(pose.bone_names):
        rotations[:, skeleton.names.index(name)] = asarray(
            pose.rotations_xyzw, dtype=float64
        )[:, index]
    root_positions: NDArray[float64] = repeat(
        skeleton.offsets[:1], motion.frame_count, axis=0
    )
    if pose.translation_bone_names:
        if pose.translation_bone_names != [skeleton.names[0]]:
            raise ValueError(TRANSITION_ROOT_TRANSLATION)
        root_positions = asarray(pose.translations_xyz, dtype=float64)[
            :, 0
        ].copy()
    root_positions[:, 1] += motion.ground_offset_y
    return Animation(
        skeleton=skeleton,
        rotations=rotations,
        root_positions=root_positions,
        fps=motion.clip.fps,
    )


def transition_seed(
    left: Animation, right: Animation, anchors: int, gap: int
) -> tuple[Animation, tuple[int, ...]]:
    """Copy both anchor windows and interpolate a placeholder for the gap.

    :param left: Clip ending at the last incoming anchor.
    :type left: Animation
    :param right: Clip starting at the first outgoing anchor.
    :type right: Animation
    :param anchors: Number of fixed frames to preserve at each boundary.
    :type anchors: int
    :param gap: Number of frames generated between the anchors.
    :type gap: int
    :return: Same-rig placeholder and exact frame indices passed to the model.
    :rtype: tuple[Animation, tuple[int, ...]]
    """
    if left.fps != right.fps or left.skeleton.names != right.skeleton.names:
        raise ValueError(TRANSITION_RIG_MISMATCH)
    if min(len(left.rotations), len(right.rotations)) < anchors:
        raise ValueError(TRANSITION_ANCHORS)
    weights: NDArray[float64] = linspace(0, 1, gap + 2)[1:-1]
    weights = weights * weights * (3 - 2 * weights)
    start: Rotation = Rotation.from_quat(left.rotations[-1])
    end: Rotation = Rotation.from_quat(right.rotations[0])
    delta: NDArray[float64] = asarray(
        (start.inv() * end).as_rotvec(), dtype=float64
    )
    middle: NDArray[float64] = asarray(
        [
            (start * Rotation.from_rotvec(delta * weight)).as_quat()
            for weight in weights
        ],
        dtype=float64,
    )
    root_start: NDArray[float64] = left.root_positions[-1]
    root_end: NDArray[float64] = right.root_positions[0]
    root: NDArray[float64] = (
        root_start + (root_end - root_start) * weights[:, None]
    )
    return Animation(
        skeleton=left.skeleton,
        fps=left.fps,
        rotations=concatenate(
            (left.rotations[-anchors:], middle, right.rotations[:anchors])
        ),
        root_positions=concatenate(
            (
                left.root_positions[-anchors:],
                root,
                right.root_positions[:anchors],
            )
        ),
    ), (*range(anchors), *range(anchors + gap, anchors * 2 + gap))


def trim_clip(animation: Animation, frames: slice) -> Animation:
    """Take a contiguous set of frames without touching timing or topology.

    :param animation: Local rotation and root track samples.
    :type animation: Animation
    :param frames: Start and exclusive stop supplied by the transition config.
    :type frames: slice
    :return: The selected part of the animation.
    :rtype: Animation
    """
    return Animation(
        skeleton=animation.skeleton,
        fps=animation.fps,
        rotations=animation.rotations[frames],
        root_positions=animation.root_positions[frames],
    )


def match_stance(seed: Animation, left: int, right: int) -> Animation:
    """Stabilize a shared stationary foot and restore the fixed boundary poses.

    :param seed: Interpolated bridge and its preserved source poses.
    :type seed: Animation
    :param left: Last incoming anchor index.
    :type left: int
    :param right: First outgoing anchor index.
    :type right: int
    :return: Motion with stabilized stance on the new interior frames.
    :rtype: Animation
    """
    names: tuple[str, ...] = tuple(map(short_name, seed.skeleton.names))
    points, _ = world_pose(seed)
    contacts: NDArray[bool_] = zeros((len(points), len(LEGS)), dtype=bool_)
    for side, (_, _, name, _, _) in enumerate(LEGS):
        ankle: NDArray[float64] = points[:, names.index(name)]
        incoming: float = (
            vector_length(ankle[left] - ankle[left - 1]) * seed.fps
        )
        outgoing: float = (
            vector_length(ankle[right + 1] - ankle[right]) * seed.fps
        )
        matches: bool = (
            vector_length(ankle[left] - ankle[right])
            < TRANSITION_STANCE_DISTANCE_M
        )
        grounded: bool = (
            max(ankle[left, 1], ankle[right, 1]) < TRANSITION_STANCE_HEIGHT_M
        )
        if (
            matches
            and grounded
            and max(incoming, outgoing) < TRANSITION_STANCE_SPEED_MPS
        ):
            contacts[left : right + 1, side] = True
    if not contacts.any():
        return seed
    corrected: Animation = lock_contacts(seed, contacts)
    rotations: NDArray[float64] = seed.rotations.copy()
    rotations[left + 1 : right] = corrected.rotations[left + 1 : right]
    return Animation(
        skeleton=seed.skeleton,
        rotations=rotations,
        root_positions=seed.root_positions,
        fps=seed.fps,
    )


def build_transition_batch(
    config: Path, settings: ProjectSettings
) -> Iterator[Path]:
    """Join the explicitly selected endpoint phases and export each bridge.

    :param config: File declaring all relative paths.
    :type config: Path
    :param settings: Configured model, inputs and selected windows.
    :type settings: ProjectSettings
    :yield: Path to each verified GLB.
    :ytype: Path
    """
    if not settings.transitions:
        raise ValueError(NO_TRANSITIONS)
    if len({item.name.casefold() for item in settings.transitions}) != len(
        settings.transitions
    ):
        raise ValueError(DUPLICATE_TAKE_NAMES)
    model: Path = project_path(config, settings.model)
    rig: Skeleton = load_skeleton(model)
    gltf: Glb = Glb(model)
    output: Path = (
        project_path(config, settings.output)
        / TRANSITION_DIRECTORY
        / GEOMETRIC_BACKEND
    )
    guard_anchor_outputs(config, output, settings.transitions)
    item: TransitionSettings
    for item in settings.transitions:
        left: Animation = load_clip(project_path(config, item.left), rig, gltf)
        right: Animation = load_clip(
            project_path(config, item.right), rig, gltf
        )
        if item.left_stop is not None and item.left_stop > len(left.rotations):
            raise ValueError(TRANSITION_ANCHORS)
        seed, _ = transition_seed(
            trim_clip(left, slice(None, item.left_stop)),
            trim_clip(right, slice(item.right_start, None)),
            item.anchors,
            item.gap,
        )
        result: Animation = match_stance(
            seed, item.anchors - 1, item.anchors + item.gap
        )
        yield publish_clip(
            model,
            output,
            make_motion(
                gltf,
                result,
                item.name,
                ground_offset=0,
                remove_root_motion=False,
            ),
            None,
        )


def guard_anchor_outputs(
    config: Path, output: Path, transitions: tuple[TransitionSettings, ...]
) -> None:
    """Check every input against every planned bridge before publishing.

    :param config: File used to resolve input paths.
    :type config: Path
    :param output: Folder for all generated bridges of this backend.
    :type output: Path
    :param transitions: Configured source clips and output names.
    :type transitions: tuple[TransitionSettings, ...]
    :return: No return value.
    :rtype: None
    """
    sources: set[str] = {
        str(project_path(config, path)).casefold()
        for item in transitions
        for path in (item.left, item.right)
    }
    destinations: set[str] = {
        str((output / (item.name + suffix)).resolve()).casefold()
        for item in transitions
        for suffix in (JSON_SUFFIX, GLB_SUFFIX)
    }
    if sources & destinations:
        raise ValueError(OUTPUT_ANCHOR_COLLISION)
