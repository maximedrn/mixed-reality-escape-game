"""Read the monster rest hierarchy and evaluate its local transforms."""

from pathlib import Path
from typing import Final

from numpy import allclose, asarray, empty_like, float64
from numpy.typing import NDArray
from scipy.spatial.transform import Rotation
from src.models.gltf import Node
from src.services.glb import Glb

from mocap_retarget.models.skeleton import Animation, Skeleton
from mocap_retarget.services.geometry import apply_rotation
from mocap_retarget.utils.constants import MIXAMO_SEPARATOR, MODEL_FPS
from mocap_retarget.utils.messages import UNSUPPORTED_RIG

IDENTITY: Final[tuple[int, int, int, int]] = (0, 0, 0, 1)
ZERO: Final[tuple[int, int, int]] = (0, 0, 0)
UNIT_SCALE: Final[tuple[int, int, int]] = (1, 1, 1)


def short_name(name: str) -> str:
    """Remove the optional Mixamo namespace from a joint name.

    :param name: Full rig joint name.
    :type name: str
    :return: Name in the canonical humanoid joint namespace.
    :rtype: str
    """
    return name.rsplit(MIXAMO_SEPARATOR, 1)[-1]


def load_skeleton(path: Path) -> Skeleton:
    """Load a unit-scale, single-root humanoid skin hierarchically.

    :param path: Static glTF binary rig.
    :type path: Path
    :return: Parent-first animated skin joints and bind transforms.
    :rtype: Skeleton
    """
    rig: Glb = Glb(path)
    mapping: dict[int, int] = rig.parent_indices()
    by_index: dict[int, str] = dict(
        zip(rig.joint_indices, rig.joint_names, strict=True)
    )
    root_nodes: list[int] = [
        index for index in by_index if mapping.get(index) not in by_index
    ]
    if len(root_nodes) != 1:
        raise ValueError(UNSUPPORTED_RIG)
    root: int = root_nodes[0]
    parent: int | None = mapping.get(root)
    while parent is not None:
        ancestor: Node = rig.data.nodes[parent]
        if (
            not allclose(ancestor.rotation, IDENTITY)
            or not allclose(ancestor.translation, ZERO)
            or not allclose(ancestor.scale, UNIT_SCALE)
        ):
            raise ValueError(UNSUPPORTED_RIG)
        parent = mapping.get(parent)
    order: list[int] = [root]
    for node in order:
        order.extend(
            child
            for child in rig.data.nodes[node].children
            if child in by_index
        )
    if len(order) != len(by_index):
        raise ValueError(UNSUPPORTED_RIG)
    indices: dict[int, int] = {node: index for index, node in enumerate(order)}
    nodes: list[Node] = [rig.data.nodes[node] for node in order]
    if any(not allclose(node.scale, UNIT_SCALE) for node in nodes):
        raise ValueError(UNSUPPORTED_RIG)
    return Skeleton(
        names=tuple(by_index[node] for node in order),
        parents=(-1, *(indices[mapping[node]] for node in order[1:])),
        offsets=asarray([node.translation for node in nodes], dtype=float64),
        rotations=asarray([node.rotation for node in nodes], dtype=float64),
    )


def world_pose(
    animation: Animation,
) -> tuple[NDArray[float64], list[Rotation]]:
    """Evaluate every joint head and world orientation for a uniform clip.

    :param animation: Local poses and absolute root translations.
    :type animation: Animation
    :return: Global joint heads and one batched rotation per joint.
    :rtype: tuple[NDArray[float64], list[Rotation]]
    """
    rig: Skeleton = animation.skeleton
    positions: NDArray[float64] = empty_like(animation.rotations[..., :3])
    global_rotations: list[Rotation] = []
    for joint, parent in enumerate(rig.parents):
        local: Rotation = Rotation.from_quat(animation.rotations[:, joint])
        if parent < 0:
            positions[:, joint] = animation.root_positions
            global_rotations.append(local)
        else:
            basis: Rotation = global_rotations[parent]
            positions[:, joint] = positions[:, parent] + apply_rotation(
                basis, rig.offsets[joint]
            )
            global_rotations.append(basis * local)
    return positions, global_rotations


def rest_pose(rig: Skeleton) -> Animation:
    """Represent the rest state as a one-frame clip.

    :param rig: Skeleton with local bind transforms.
    :type rig: Skeleton
    :return: Static rest pose.
    :rtype: Animation
    """
    return Animation(
        skeleton=rig,
        rotations=rig.rotations[None],
        root_positions=rig.offsets[:1],
        fps=MODEL_FPS,
    )
