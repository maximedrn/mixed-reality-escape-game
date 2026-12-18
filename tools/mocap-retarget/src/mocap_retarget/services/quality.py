"""Measure contact sliding relative to the temporary world root trajectory."""

from numpy import bool_, diff, float64, mean
from numpy.linalg import norm
from numpy.typing import NDArray

from mocap_retarget.models.quality import FootQuality
from mocap_retarget.models.skeleton import Animation
from mocap_retarget.services.contacts import planted_ranges
from mocap_retarget.services.skeleton import short_name, world_pose
from mocap_retarget.utils.constants import INPLACE_AXES, LEGS


def measure_feet(
    animation: Animation, contacts: NDArray[bool_]
) -> tuple[FootQuality, FootQuality]:
    """Measure accepted contacts on the unclipped world animation.

    :param animation: Animation with motion in world coordinates.
    :type animation: Animation
    :param contacts: Per-frame stance mask from the capture.
    :type contacts: NDArray[bool_]
    :return: Left and right ankle sliding measurements.
    :rtype: tuple[FootQuality, FootQuality]
    """
    positions, _ = world_pose(animation)
    return measure_positions(
        positions, animation.skeleton.names, contacts, animation.fps
    )


def measure_positions(
    positions: NDArray[float64],
    bone_names: tuple[str, ...],
    contacts: NDArray[bool_],
    fps: int,
) -> tuple[FootQuality, FootQuality]:
    """Measure horizontal stance speed in the supplied coordinate space.

    :param positions: Joint heads by frame, bone and axis.
    :type positions: NDArray[float64]
    :param bone_names: Names matching the second array dimension.
    :type bone_names: tuple[str, ...]
    :param contacts: Per-frame stance mask from the capture.
    :type contacts: NDArray[bool_]
    :param fps: Animation frames per second.
    :type fps: int
    :return: Mean measured speed for the left and right stance intervals.
    :rtype: tuple[FootQuality, FootQuality]
    """
    names: tuple[str, ...] = tuple(map(short_name, bone_names))
    feet: list[FootQuality] = []
    for side, (_, _, foot, _, _) in enumerate(LEGS):
        ankle: NDArray[float64] = positions[:, names.index(foot)][
            :, INPLACE_AXES
        ]
        intervals: tuple[tuple[int, int], ...] = tuple(
            (int(span.start), int(span.stop))
            for span in planted_ranges(contacts[:, side])
        )
        velocities: list[float] = [
            velocity
            for start, stop in intervals
            for velocity in norm(diff(ankle[start:stop], axis=0), axis=1)
        ]
        feet.append(
            FootQuality(
                frames=sum(stop - start for start, stop in intervals),
                intervals=intervals,
                mean_slide_m_s=float(mean(velocities) * fps)
                if velocities
                else None,
            )
        )
    return feet[0], feet[1]
