"""Ease into and out of a rigid foot lock outside its contact interval."""

from collections.abc import Iterator

from numpy import asarray, float64
from scipy.spatial.transform import Rotation

from mocap_retarget.config.clip import ClipConstraint
from mocap_retarget.models.skeleton import Animation
from mocap_retarget.services.anatomical_legs import WorldPose
from mocap_retarget.services.clip_constraints import ConstraintWindow, Points
from mocap_retarget.services.geometry import apply_rotation
from mocap_retarget.services.skeleton import world_pose


def _blend_edge(
    pose: WorldPose, window: ConstraintWindow, edge: range
) -> Iterator[ConstraintWindow]:
    """Build ankle targets from the plant outwards toward the recorded pose.

    :param pose: World ankle positions and orientations before correction.
    :type pose: WorldPose
    :param window: Exact plant that defines the interpolation endpoint.
    :type window: ConstraintWindow
    :param edge: Free frames, ordered from the plant to the capture.
    :type edge: range
    :yield: A position and orientation target for each easing frame.
    :ytype: ConstraintWindow
    """
    ground_rotation: Rotation | None = window.orientation
    if ground_rotation is None or window.sole_point is None:
        return
    grounded: Points = window.origin - apply_rotation(
        ground_rotation, window.sole_point
    )
    joint: int = window.joint
    positions, orientations = pose
    rule: ClipConstraint = ClipConstraint(
        bone=window.constraint.bone, lock_position=True
    )
    for offset, frame in enumerate(edge, start=1):
        phase: float = offset / (len(edge) + 1)
        weight: float = phase * phase * (3 - 2 * phase)
        raw: Rotation = orientations[joint][frame]
        delta: Points = asarray(
            (ground_rotation.inv() * raw).as_rotvec(), dtype=float64
        )
        yield ConstraintWindow(
            constraint=rule,
            joint=joint,
            start=frame,
            stop=frame + 1,
            origin=grounded + weight * (positions[frame, joint] - grounded),
            orientation=ground_rotation * Rotation.from_rotvec(weight * delta),
        )


def plant_blend_windows(
    animation: Animation, windows: tuple[ConstraintWindow, ...]
) -> tuple[ConstraintWindow, ...]:
    """Interpolate the unlocked frames next to each configured plant.

    :param animation: Unconstrained pose sequence after capture filtering.
    :type animation: Animation
    :param windows: Hard rules and their world references on this clip.
    :type windows: tuple[ConstraintWindow, ...]
    :return: Additional world targets that leave the hard intervals intact.
    :rtype: tuple[ConstraintWindow, ...]
    """
    if not any(any(window.constraint.plant_blend_s) for window in windows):
        return ()
    pose: WorldPose = world_pose(animation)
    last: int = len(animation.rotations)
    targets: list[ConstraintWindow] = []
    for plant in windows:
        approach, release = plant.constraint.plant_blend_s
        if not (approach or release):
            continue
        neighbors: list[ConstraintWindow] = [
            window
            for window in windows
            if window.joint == plant.joint and window.constraint.lock_position
        ]
        previous: int = max(
            (
                window.stop
                for window in neighbors
                if window.start < plant.start
            ),
            default=-plant.start,
        )
        following: int = min(
            (window.start for window in neighbors if window.stop > plant.stop),
            default=2 * last - plant.stop,
        )
        before: int = min(
            round(animation.fps * approach), (plant.start - previous) // 2
        )
        after: int = min(
            round(animation.fps * release), (following - plant.stop) // 2
        )
        targets.extend(
            _blend_edge(
                pose,
                plant,
                range(plant.start - 1, plant.start - 1 - before, -1),
            )
        )
        targets.extend(
            _blend_edge(pose, plant, range(plant.stop, plant.stop + after))
        )
    return tuple(targets)
