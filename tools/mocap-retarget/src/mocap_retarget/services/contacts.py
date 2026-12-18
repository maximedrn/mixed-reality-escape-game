"""Detect plantar contacts and stabilize fixed-length legs during stance."""

from collections.abc import Iterator

from numpy import (
    asarray,
    bool_,
    diff,
    flatnonzero,
    float64,
    intp,
    median,
    minimum,
    pad,
    quantile,
)
from numpy.linalg import norm
from numpy.typing import NDArray
from scipy.spatial.transform import Rotation

from mocap_retarget.models.capture import Capture
from mocap_retarget.models.skeleton import Animation, Skeleton
from mocap_retarget.services.body import landmark
from mocap_retarget.services.geometry import (
    align_directions,
    fit_knee,
    vector_length,
)
from mocap_retarget.services.skeleton import short_name, world_pose
from mocap_retarget.utils.constants import (
    CONTACT_HEIGHT_QUANTILE,
    CONTACT_NEAR_FLOOR_M,
    CONTACT_SPEED_MPS,
    LEGS,
    MIN_CONTACT_FRAMES,
    ROTATIONS_FIELD,
)


def planted_ranges(mask: NDArray[bool_]) -> Iterator[slice]:
    """Yield contiguous contact ranges long enough to establish an anchor.

    :param mask: One contact flag per frame.
    :type mask: NDArray[bool_]
    :yield: A slice for each accepted ground contact.
    :ytype: slice
    """
    boundaries: NDArray[intp] = flatnonzero(diff(pad(mask, (1, 1))))
    for start, stop in zip(boundaries[::2], boundaries[1::2], strict=True):
        if stop - start >= MIN_CONTACT_FRAMES:
            yield slice(int(start), int(stop))


def planted_feet(capture: Capture, fps: int) -> NDArray[bool_]:
    """Estimate stance from heel/toe height and speed in world space.

    :param capture: Normalized source take at the animation frame rate.
    :type capture: Capture
    :param fps: Frames per second.
    :type fps: int
    :return: Left and right planted-foot flags for every frame.
    :rtype: NDArray[bool_]
    """
    contacts: list[NDArray[bool_]] = []
    for _, _, _, heel_name, toe_name in LEGS:
        heel: NDArray[float64] = landmark(capture, heel_name)
        toe: NDArray[float64] = landmark(capture, toe_name)
        feet: NDArray[float64] = (heel + toe) * 0.5
        speed: NDArray[float64] = (
            norm(diff(feet, axis=0, prepend=feet[:1]), axis=1) * fps
        )
        height: NDArray[float64] = minimum(heel[:, 1], toe[:, 1])
        floor: float = float(quantile(height, CONTACT_HEIGHT_QUANTILE))
        contacts.append(
            (height < floor + CONTACT_NEAR_FLOOR_M)
            & (speed < CONTACT_SPEED_MPS)
        )
    return asarray(contacts, dtype=bool_).T


def lock_contacts(animation: Animation, contacts: NDArray[bool_]) -> Animation:
    """Lock stance ankles to a robust anchor using a two-bone IK solve.

    :param animation: Motion including its temporary world root path.
    :type animation: Animation
    :param contacts: Per-frame left and right stance masks.
    :type contacts: NDArray[bool_]
    :return: Corrected leg rotations with preserved foot orientation.
    :rtype: Animation
    """
    names: tuple[str, ...] = tuple(map(short_name, animation.skeleton.names))
    positions, _ = world_pose(animation)
    targets: list[NDArray[float64]] = []
    for side, (_, _, foot, _, _) in enumerate(LEGS):
        goal: NDArray[float64] = positions[:, names.index(foot)].copy()
        for support in planted_ranges(contacts[:, side]):
            goal[support] = median(goal[support], axis=0)
        targets.append(goal)
    return fit_ankles(animation, (targets[0], targets[1]))


def fit_ankles(
    animation: Animation, targets: tuple[NDArray[float64], NDArray[float64]]
) -> Animation:
    """Solve both two-bone chains while retaining their world foot orientation.

    :param animation: Local rig rotations and temporary world root path.
    :type animation: Animation
    :param targets: Desired ankle trajectories in world XYZ, left then right.
    :type targets: tuple[NDArray[float64], NDArray[float64]]
    :return: Rig motion with fitted ankles.
    :rtype: Animation
    """
    rig: Skeleton = animation.skeleton
    names: tuple[str, ...] = tuple(map(short_name, rig.names))
    positions, world = world_pose(animation)
    rotations: NDArray[float64] = animation.rotations.copy()
    for (upper, lower, foot, _, _), goal in zip(LEGS, targets, strict=True):
        hip, knee, ankle = (
            names.index(upper),
            names.index(lower),
            names.index(foot),
        )
        solved_knee, solved_ankle = fit_knee(
            positions[:, hip],
            positions[:, knee],
            goal,
            vector_length(rig.offsets[knee]),
            vector_length(rig.offsets[ankle]),
        )
        new_hip: Rotation = (
            align_directions(
                positions[:, knee] - positions[:, hip],
                solved_knee - positions[:, hip],
            )
            * world[hip]
        )
        new_knee: Rotation = (
            align_directions(
                positions[:, ankle] - positions[:, knee],
                solved_ankle - solved_knee,
            )
            * world[knee]
        )
        rotations[:, hip] = (world[rig.parents[hip]].inv() * new_hip).as_quat()
        rotations[:, knee] = (new_hip.inv() * new_knee).as_quat()
        rotations[:, ankle] = (new_knee.inv() * world[ankle]).as_quat()
    return animation.model_copy(update={ROTATIONS_FIELD: rotations})
