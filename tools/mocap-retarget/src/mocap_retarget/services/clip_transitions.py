"""Rank and blend overlapping motion on the target rig."""

from typing import ClassVar, Final

from numpy import (
    arctan2,
    array_equal,
    asarray,
    bool_,
    concatenate,
    cos,
    count_nonzero,
    float64,
    gradient,
    linspace,
    sin,
    zeros_like,
)
from numpy.linalg import norm
from numpy.typing import NDArray
from pydantic import BaseModel, ConfigDict
from scipy.spatial.transform import Rotation

from mocap_retarget.config.clip import (
    ClipTransition,
    bone_index,
    frames_for_interval,
)
from mocap_retarget.models.skeleton import Animation
from mocap_retarget.services.geometry import apply_rotation
from mocap_retarget.services.skeleton import world_pose
from mocap_retarget.utils.constants import FRONT_VECTOR, LEGS, UP_VECTOR
from mocap_retarget.utils.messages import TRANSITION_RIG_MISMATCH

QUATERNION_SIZE: Final[int] = 4
MIN_BLEND_SAMPLES: Final[int] = 2
POSE_RADIUS_M: Final[float] = 0.1
VELOCITY_LOOKAHEAD_S: Final[float] = 0.1
SCORE_DECIMALS: Final[int] = 12


class PlanarAlignment(BaseModel):
    """Store the Y-axis rotation and world translation of an incoming clip."""

    model_config: ClassVar[ConfigDict] = ConfigDict(frozen=True)

    yaw_radians: float
    translation_xyz: tuple[float, float, float]

    def apply(self, points: NDArray[float64]) -> NDArray[float64]:
        """Transform root samples or constraint origins in the ground frame.

        :param points: World positions with XYZ on the last dimension.
        :type points: NDArray[float64]
        :return: Transformed positions with the original shape.
        :rtype: NDArray[float64]
        """
        yaw: Rotation = yaw_rotation(self.yaw_radians)
        return apply_rotation(yaw, points.reshape(-1, 3)).reshape(
            points.shape
        ) + asarray(self.translation_xyz, dtype=float64)


class BlendCandidate(BaseModel):
    """Describe one possible overlap in the original timelines."""

    model_config: ClassVar[ConfigDict] = ConfigDict(
        arbitrary_types_allowed=True, frozen=True
    )

    left_start: int
    right_start: int
    count: int
    score: float
    shared_contact_count: int
    shared_explicit_count: int
    shared_contacts: NDArray[bool_]
    alignment: PlanarAlignment


class MatchTracks(BaseModel):
    """Store the reusable geometry, motion and support tracks of a clip."""

    model_config: ClassVar[ConfigDict] = ConfigDict(
        arbitrary_types_allowed=True, frozen=True
    )

    points: NDArray[float64]
    velocities: NDArray[float64]
    headings: NDArray[float64]
    rotations: NDArray[float64]
    contacts: NDArray[bool_]
    explicit: NDArray[bool_]


def yaw_rotation(angle: float) -> Rotation:
    """Rotate around the upward ground normal.

    :param angle: Rotation angle in radians.
    :type angle: float
    :return: World rotation with no roll or pitch.
    :rtype: Rotation
    """
    return Rotation.from_rotvec(asarray(UP_VECTOR, dtype=float64) * angle)


def oriented_pose(
    rotations: NDArray[float64], yaw: Rotation
) -> NDArray[float64]:
    """Rotate the root channel to reorient the entire local pose.

    :param rotations: Local joint quaternions in frame, joint, XYZW order.
    :type rotations: NDArray[float64]
    :param yaw: World rotation applied to the root.
    :type yaw: Rotation
    :return: Poses with the same child channels and reoriented roots.
    :rtype: NDArray[float64]
    """
    oriented: NDArray[float64] = rotations.copy()
    oriented[:, 0] = (yaw * Rotation.from_quat(rotations[:, 0])).as_quat()
    return oriented


def align_clip(animation: Animation, alignment: PlanarAlignment) -> Animation:
    """Apply the same rigid planar transform to every sample in a clip.

    :param animation: Local rig rotations and original world root path.
    :type animation: Animation
    :param alignment: Incoming alignment from the selected overlap.
    :type alignment: PlanarAlignment
    :return: An animation expressed in the outgoing clip's ground frame.
    :rtype: Animation
    """
    return Animation(
        skeleton=animation.skeleton,
        fps=animation.fps,
        root_positions=alignment.apply(animation.root_positions),
        rotations=oriented_pose(
            animation.rotations, yaw_rotation(alignment.yaw_radians)
        ),
    )


def motion_tracks(
    animation: Animation,
    contacts: NDArray[bool_],
    explicit: NDArray[bool_],
    soles: NDArray[float64] | None,
) -> MatchTracks:
    """Prepare pelvic and foot features once for all candidate windows.

    :param animation: Corrected rig motion in ground coordinates.
    :type animation: Animation
    :param contacts: Left and right support flags, including explicit locks.
    :type contacts: NDArray[bool_]
    :param explicit: Left and right declared support flags.
    :type explicit: NDArray[bool_]
    :param soles: Optional world sole points, one per foot and frame.
    :type soles: NDArray[float64] | None
    :return: Position, velocity, yaw, rotation and stance tracks.
    :rtype: MatchTracks
    """
    if soles is None:
        positions, _ = world_pose(animation)
        feet: list[int] = [
            bone_index(animation.skeleton, foot) for _, _, foot, _, _ in LEGS
        ]
        soles = positions[:, feet]
    points: NDArray[float64] = concatenate(
        (animation.root_positions[:, None], soles), axis=1
    )
    relative: Rotation = Rotation.from_quat(animation.rotations[:, 0]) * (
        Rotation.from_quat(animation.skeleton.rotations[0]).inv()
    )
    facing: NDArray[float64] = apply_rotation(
        relative, asarray(FRONT_VECTOR, dtype=float64)
    )
    return MatchTracks(
        points=points,
        velocities=asarray(gradient(points, 1 / animation.fps, axis=0)),
        headings=arctan2(facing[:, 0], facing[:, 2]),
        rotations=animation.rotations,
        contacts=contacts | explicit,
        explicit=explicit,
    )


def overlap_score(
    left: MatchTracks,
    right: MatchTracks,
    left_span: slice,
    right_span: slice,
    yaw: Rotation,
    position_delta: NDArray[float64],
) -> float:
    """Compare pelvis and foot positions, speeds and full rig pose.

    :param left: Features of the outgoing track.
    :type left: MatchTracks
    :param right: Features of the incoming track.
    :type right: MatchTracks
    :param left_span: Contributing outgoing frames.
    :type left_span: slice
    :param right_span: Contributing incoming frames.
    :type right_span: slice
    :param yaw: World orientation correction of the incoming clip.
    :type yaw: Rotation
    :param position_delta: Difference between the aligned tracking points.
    :type position_delta: NDArray[float64]
    :return: Mean geometric deviation expressed in metres.
    :rtype: float
    """
    velocities: NDArray[float64] = apply_rotation(
        yaw, right.velocities[right_span].reshape(-1, 3)
    )
    position_error: float = float(norm(position_delta, axis=-1).mean())
    velocity_error: float = float(
        norm(
            left.velocities[left_span].reshape(-1, 3) - velocities, axis=-1
        ).mean()
    )
    oriented: NDArray[float64] = oriented_pose(
        right.rotations[right_span], yaw
    )
    outgoing: Rotation = Rotation.from_quat(
        left.rotations[left_span].reshape(-1, QUATERNION_SIZE)
    )
    incoming: Rotation = Rotation.from_quat(
        oriented.reshape(-1, QUATERNION_SIZE)
    )
    rotation_error: float = float(
        (outgoing.inv() * incoming).magnitude().mean()
    )
    return (
        position_error
        + velocity_error * VELOCITY_LOOKAHEAD_S
        + rotation_error * POSE_RADIUS_M
    )


def candidate_for(
    left: MatchTracks,
    right: MatchTracks,
    left_start: int,
    right_start: int,
    count: int,
    *,
    keep_yaw: bool,
) -> BlendCandidate:
    """Estimate one alignment and score its aligned overlap.

    :param left: Prepared outgoing pose and support tracks.
    :type left: MatchTracks
    :param right: Prepared incoming pose and support tracks.
    :type right: MatchTracks
    :param left_start: First outgoing source frame in the overlap.
    :type left_start: int
    :param right_start: First incoming source frame in the overlap.
    :type right_start: int
    :param count: Number of paired samples.
    :type count: int
    :param keep_yaw: Whether both windows belong to the same loop.
    :type keep_yaw: bool
    :return: Ranked candidate with its rigid alignment.
    :rtype: BlendCandidate
    """
    left_span: slice = slice(left_start, left_start + count)
    right_span: slice = slice(right_start, right_start + count)
    headings: NDArray[float64] = (
        left.headings[left_span] - right.headings[right_span]
    )
    angle: float = (
        0.0
        if keep_yaw
        else float(arctan2(sin(headings).mean(), cos(headings).mean()))
    )
    yaw: Rotation = yaw_rotation(angle)
    shared: NDArray[bool_] = (
        left.contacts[left_span] & right.contacts[right_span]
    )
    declared: NDArray[bool_] = shared & (
        left.explicit[left_span] | right.explicit[right_span]
    )
    support: NDArray[bool_] = declared if declared.any() else shared
    right_points: NDArray[float64] = right.points[right_span]
    rotated: NDArray[float64] = apply_rotation(
        yaw, right_points.reshape(-1, 3)
    ).reshape(right_points.shape)
    delta: NDArray[float64] = left.points[left_span] - rotated
    anchor_delta: NDArray[float64] = (
        delta[:, 1:][support] if support.any() else delta[:, 0]
    )
    offset: NDArray[float64] = anchor_delta.mean(axis=0)
    offset[1] = 0
    return BlendCandidate(
        left_start=left_start,
        right_start=right_start,
        count=count,
        score=overlap_score(
            left, right, left_span, right_span, yaw, delta - offset
        ),
        shared_contact_count=int(count_nonzero(shared)),
        shared_explicit_count=int(count_nonzero(declared)),
        shared_contacts=shared,
        alignment=PlanarAlignment(
            yaw_radians=angle,
            translation_xyz=(float(offset[0]), 0.0, float(offset[2])),
        ),
    )


def ranked_candidates(
    left: Animation,
    right: Animation,
    rule: ClipTransition,
    left_contacts: NDArray[bool_],
    right_contacts: NDArray[bool_],
    *,
    sole_positions: tuple[NDArray[float64], NDArray[float64]] | None = None,
    explicit_contacts: tuple[NDArray[bool_], NDArray[bool_]] | None = None,
) -> list[BlendCandidate]:
    """Find complete overlaps ordered by shared support and geometric error.

    :param left: Corrected recording from which playback exits.
    :type left: Animation
    :param right: Corrected recording to which playback passes.
    :type right: Animation
    :param rule: Half-open search windows and required fade duration.
    :type rule: ClipTransition
    :param left_contacts: Per-frame outgoing left and right foot contacts.
    :type left_contacts: NDArray[bool_]
    :param right_contacts: Per-frame incoming left and right foot contacts.
    :type right_contacts: NDArray[bool_]
    :param sole_positions: Optional sole trajectories of both clips.
    :type sole_positions: tuple[NDArray[float64], NDArray[float64]] | None
    :param explicit_contacts: Optional declared contact masks of both clips.
    :type explicit_contacts: tuple[NDArray[bool_], NDArray[bool_]] | None
    :return: Ranked candidates with earliest offsets breaking ties.
    :rtype: list[BlendCandidate]
    """
    if (
        left.fps != right.fps
        or left.skeleton.names != right.skeleton.names
        or left.skeleton.parents != right.skeleton.parents
        or not array_equal(left.skeleton.offsets, right.skeleton.offsets)
        or not array_equal(left.skeleton.rotations, right.skeleton.rotations)
    ):
        raise ValueError(TRANSITION_RIG_MISMATCH)
    exit_span: slice = frames_for_interval(
        rule.exit_window_s, len(left.rotations), left.fps
    )
    entry_span: slice = frames_for_interval(
        rule.entry_window_s, len(right.rotations), right.fps
    )
    count: int = round(rule.duration_s * left.fps) + 1
    left_starts: range = range(exit_span.start, exit_span.stop - count + 1)
    right_starts: range = range(entry_span.start, entry_span.stop - count + 1)
    if count < MIN_BLEND_SAMPLES or not left_starts or not right_starts:
        return []
    left_soles, right_soles = sole_positions or (None, None)
    left_explicit, right_explicit = explicit_contacts or (
        zeros_like(left_contacts),
        zeros_like(right_contacts),
    )
    left_tracks: MatchTracks = motion_tracks(
        left, left_contacts, left_explicit, left_soles
    )
    right_tracks: MatchTracks = motion_tracks(
        right, right_contacts, right_explicit, right_soles
    )
    return sorted(
        (
            candidate_for(
                left_tracks,
                right_tracks,
                outgoing,
                incoming,
                count,
                keep_yaw=left is right,
            )
            for outgoing in left_starts
            for incoming in right_starts
        ),
        key=lambda item: (
            -item.shared_explicit_count,
            -item.shared_contact_count,
            round(item.score, SCORE_DECIMALS),
            item.left_start,
            item.right_start,
        ),
    )


def blend_candidate(
    left: Animation, right: Animation, candidate: BlendCandidate
) -> tuple[Animation, PlanarAlignment]:
    """Blend paired samples and retain both boundary poses exactly.

    :param left: Corrected outgoing motion providing the first endpoint.
    :type left: Animation
    :param right: Corrected incoming motion providing the last endpoint.
    :type right: Animation
    :param candidate: Chosen overlap and incoming clip alignment.
    :type candidate: BlendCandidate
    :return: Smooth overlap and the transform for the remaining incoming clip.
    :rtype: tuple[Animation, PlanarAlignment]
    """
    alignment: PlanarAlignment = candidate.alignment
    left_span: slice = slice(
        candidate.left_start, candidate.left_start + candidate.count
    )
    right_span: slice = slice(
        candidate.right_start, candidate.right_start + candidate.count
    )
    left_pose: NDArray[float64] = left.rotations[left_span]
    right_pose: NDArray[float64] = oriented_pose(
        right.rotations[right_span], yaw_rotation(alignment.yaw_radians)
    )
    weights: NDArray[float64] = linspace(0, 1, candidate.count)
    weights = weights * weights * (3 - 2 * weights)
    start: Rotation = Rotation.from_quat(
        left_pose.reshape(-1, QUATERNION_SIZE)
    )
    end: Rotation = Rotation.from_quat(right_pose.reshape(-1, QUATERNION_SIZE))
    delta: NDArray[float64] = asarray(
        (start.inv() * end).as_rotvec(), dtype=float64
    )
    path: NDArray[float64] = delta.reshape((*left_pose.shape[:2], 3))
    steps: Rotation = Rotation.from_rotvec(
        (path * weights[:, None, None]).reshape(-1, 3)
    )
    blended: NDArray[float64] = asarray(
        (start * steps).as_quat(), dtype=float64
    ).reshape(left_pose.shape)
    blended[0], blended[-1] = left_pose[0], right_pose[-1]
    left_root: NDArray[float64] = left.root_positions[left_span]
    right_root: NDArray[float64] = alignment.apply(
        right.root_positions[right_span]
    )
    root: NDArray[float64] = (
        left_root * (1 - weights[:, None]) + right_root * weights[:, None]
    )
    return Animation(
        skeleton=left.skeleton,
        fps=left.fps,
        root_positions=root,
        rotations=blended,
    ), alignment
