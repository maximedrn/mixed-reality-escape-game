"""Validate joins and compose complete motions from accepted overlaps."""

from collections.abc import Iterator
from typing import ClassVar

from numpy import arange, bool_, concatenate, float64, minimum, zeros
from numpy import clip as bound_values
from numpy.typing import NDArray
from pydantic import BaseModel, ConfigDict
from scipy.spatial.transform import Rotation

from mocap_retarget.config.clip import (
    ClipConstraint,
    ClipTransition,
    bone_index,
)
from mocap_retarget.models.configured import (
    ConfiguredClip,
    ConfiguredJoin,
    Edge,
)
from mocap_retarget.models.skeleton import Animation
from mocap_retarget.services.clip_constraints import (
    ConstraintViolation,
    ConstraintWindow,
    constrain_clip,
    constraint_violations,
    constraint_windows,
)
from mocap_retarget.services.clip_transitions import (
    BlendCandidate,
    PlanarAlignment,
    align_clip,
    blend_candidate,
    ranked_candidates,
    yaw_rotation,
)
from mocap_retarget.services.contacts import planted_ranges
from mocap_retarget.services.geometry import apply_rotation
from mocap_retarget.services.skeleton import world_pose
from mocap_retarget.services.sole import SolePair
from mocap_retarget.services.transitions import trim_clip
from mocap_retarget.utils.constants import (
    LEGS,
    ROOT_POSITIONS_FIELD,
    ROTATIONS_FIELD,
    SOFT_CONTACT_RAMP_FRAMES,
    WINDOW_DISTANCE_ORIGIN,
    WINDOW_ORIENTATION,
    WINDOW_ORIGIN,
    WINDOW_START,
    WINDOW_STOP,
)

type Roots = NDArray[float64]


def project_windows(
    windows: tuple[ConstraintWindow, ...],
    selection: slice,
    alignment: PlanarAlignment | None = None,
) -> tuple[ConstraintWindow, ...]:
    """Restrict the source rules to one blend and rebase their world anchors.

    :param windows: Hard constraints on the complete original clip.
    :type windows: tuple[ConstraintWindow, ...]
    :param selection: Original sample span included in the overlap.
    :type selection: slice
    :param alignment: Incoming clip's transformation to the outgoing frame.
    :type alignment: PlanarAlignment | None
    :return: Constraints over the blend's zero-based timeline.
    :rtype: tuple[ConstraintWindow, ...]
    """
    shifted: list[ConstraintWindow] = []
    for window in windows:
        start: int = max(window.start, selection.start)
        stop: int = min(window.stop, selection.stop)
        if start >= stop:
            continue
        origin: Roots = window.origin
        distance: Roots | None = window.distance_origin
        orientation: Rotation | None = window.orientation
        if alignment is not None:
            origin = alignment.apply(origin)
            if distance is not None:
                distance = alignment.apply(distance)
            if orientation is not None:
                orientation = yaw_rotation(alignment.yaw_radians) * orientation
        shifted.append(
            window.model_copy(
                update={
                    WINDOW_START: start - selection.start,
                    WINDOW_STOP: stop - selection.start,
                    WINDOW_ORIGIN: origin,
                    WINDOW_DISTANCE_ORIGIN: distance,
                    WINDOW_ORIENTATION: orientation,
                }
            )
        )
    return tuple(shifted)


def inferred_windows(
    motion: Animation,
    shared: NDArray[bool_],
    hard: tuple[ConstraintWindow, ...],
    soles: SolePair,
) -> tuple[ConstraintWindow, ...]:
    """Set support targets where the blend preserves a detected common plant.

    :param motion: Initial overlap of the two clips.
    :type motion: Animation
    :param shared: Shared support per blend frame and leg.
    :type shared: NDArray[bool_]
    :param hard: Rules explicitly supplied in the animation TOMLs.
    :type hard: tuple[ConstraintWindow, ...]
    :param soles: Target mesh sole samples.
    :type soles: SolePair
    :return: Additional foot targets outside declared positional rules.
    :rtype: tuple[ConstraintWindow, ...]
    """
    contacts: NDArray[bool_] = shared.copy()
    inferred: list[ClipConstraint] = []
    for side, (_, _, name, _, _) in enumerate(LEGS):
        joint: int = bone_index(motion.skeleton, name)
        for window in hard:
            if window.joint == joint:
                contacts[window.start : window.stop, side] = False
        for support in planted_ranges(contacts[:, side]):
            inferred.append(
                ClipConstraint(
                    bone=name,
                    interval_s=(
                        support.start / motion.fps,
                        support.stop / motion.fps,
                    ),
                    lock_position=True,
                )
            )
    return constraint_windows(motion, tuple(inferred), soles)


def endpoint_poses(corrected: Animation, original: Animation) -> Animation:
    """Preserve the two exact samples shared with neighboring source poses.

    :param corrected: Candidate after applying its constraints.
    :type corrected: Animation
    :param original: Blended source at its exact entry and exit.
    :type original: Animation
    :return: Candidate keeping both source boundary poses.
    :rtype: Animation
    """
    root: Roots = corrected.root_positions.copy()
    rotations: Roots = corrected.rotations.copy()
    root[[0, -1]] = original.root_positions[[0, -1]]
    rotations[[0, -1]] = original.rotations[[0, -1]]
    return corrected.model_copy(
        update={ROTATIONS_FIELD: rotations, ROOT_POSITIONS_FIELD: root}
    )


def ease_contact_correction(
    overlap: Animation, grounded: Animation
) -> Animation:
    """Preserve endpoint slopes while blending inferred foot corrections.

    :param overlap: Motion before contact corrections.
    :type overlap: Animation
    :param grounded: Motion after applying inferred targets.
    :type grounded: Animation
    :return: Correction tapered away near both untouched clip boundaries.
    :rtype: Animation
    """
    count: int = len(overlap.rotations)
    frames: Roots = arange(count, dtype=float64)
    ease: Roots = bound_values(
        (minimum(frames, count - 1 - frames) - 1) / SOFT_CONTACT_RAMP_FRAMES,
        0,
        1,
    )
    ease = ease * ease * (3 - 2 * ease)
    initial: Rotation = Rotation.from_quat(overlap.rotations.reshape(-1, 4))
    adjusted: Rotation = Rotation.from_quat(grounded.rotations.reshape(-1, 4))
    delta: Roots = (initial.inv() * adjusted).as_rotvec().reshape(count, -1, 3)
    correction: Rotation = Rotation.from_rotvec(
        (delta * ease[:, None, None]).reshape(-1, 3)
    )
    root: Roots = (
        overlap.root_positions
        + (grounded.root_positions - overlap.root_positions) * ease[:, None]
    )
    return overlap.model_copy(
        update={
            ROTATIONS_FIELD: (initial * correction)
            .as_quat()
            .reshape(overlap.rotations.shape),
            ROOT_POSITIONS_FIELD: root,
        }
    )


def correct_candidate(
    left: ConfiguredClip,
    right: ConfiguredClip,
    candidate: BlendCandidate,
    soles: SolePair,
) -> tuple[ConfiguredJoin, list[ConstraintViolation]]:
    """Apply both clips' limits and check the solved overlap.

    :param left: Outgoing performance and constraints.
    :type left: ConfiguredClip
    :param right: Incoming performance and constraints.
    :type right: ConfiguredClip
    :param candidate: One selected pair of overlapping source windows.
    :type candidate: BlendCandidate
    :param soles: Target surfaces used for supporting feet.
    :type soles: SolePair
    :return: The corrected blend and any unsatisfied hard constraints.
    :rtype: tuple[ConfiguredJoin, list[ConstraintViolation]]
    """
    overlap, alignment = blend_candidate(left.motion, right.motion, candidate)
    left_frames: slice = slice(
        candidate.left_start, candidate.left_start + candidate.count
    )
    right_frames: slice = slice(
        candidate.right_start, candidate.right_start + candidate.count
    )
    windows: tuple[ConstraintWindow, ...] = (
        *project_windows(left.windows, left_frames),
        *project_windows(right.windows, right_frames, alignment),
    )
    limit: float = min(
        left.settings.pelvis.max_adjustment_m,
        right.settings.pelvis.max_adjustment_m,
    )
    reference, _ = blend_candidate(
        left.motion.model_copy(
            update={ROOT_POSITIONS_FIELD: left.baseline_root}
        ),
        right.motion.model_copy(
            update={ROOT_POSITIONS_FIELD: right.baseline_root}
        ),
        candidate,
    )
    inferred: tuple[ConstraintWindow, ...] = inferred_windows(
        overlap, candidate.shared_contacts, windows, soles
    )
    base: Animation = (
        ease_contact_correction(
            overlap,
            constrain_clip(
                overlap,
                inferred,
                limit,
                baseline_root=reference.root_positions,
            ),
        )
        if inferred
        else overlap
    )
    corrected: Animation = endpoint_poses(
        constrain_clip(
            base, windows, limit, baseline_root=reference.root_positions
        ),
        overlap,
    )
    violations: list[ConstraintViolation] = constraint_violations(
        corrected, windows, reference.root_positions, limit
    )
    if inferred and violations:
        corrected = endpoint_poses(
            constrain_clip(
                overlap, windows, limit, baseline_root=reference.root_positions
            ),
            overlap,
        )
        violations = constraint_violations(
            corrected, windows, reference.root_positions, limit
        )
    return ConfiguredJoin(
        candidate=candidate, alignment=alignment, motion=corrected
    ), violations


class JoinSearch(BaseModel):
    """Evaluate ranked pairs on demand and remember validated candidates."""

    model_config: ClassVar[ConfigDict] = ConfigDict(
        arbitrary_types_allowed=True
    )

    left: ConfiguredClip
    right: ConfiguredClip
    rule: ClipTransition
    soles: SolePair
    ranked: list[BlendCandidate]
    accepted: dict[int, ConfiguredJoin | None]
    violations: list[ConstraintViolation]
    playable: tuple[range, range] | None = None
    rejected: BlendCandidate | None = None

    def options(
        self, earliest: int = 0, playable: tuple[range, range] | None = None
    ) -> Iterator[ConfiguredJoin]:
        """Yield feasible raccords in score order after an earlier junction.

        :param earliest: First source frame available for this raccord.
        :type earliest: int
        :param playable: Optional source and target playback spans.
        :type playable: tuple[range, range] | None
        :yield: Validated overlap with its original frame locations.
        :ytype: ConfiguredJoin
        """
        spans: tuple[range, range] | None = playable or self.playable
        for index, candidate in enumerate(self.ranked):
            if candidate.left_start < earliest or (
                spans is not None and not fits_playback(candidate, spans)
            ):
                continue
            if index not in self.accepted:
                join, issues = correct_candidate(
                    self.left, self.right, candidate, self.soles
                )
                if issues and self.rejected is None:
                    self.violations.extend(issues)
                    self.rejected = candidate
                self.accepted[index] = join if not issues else None
            result: ConfiguredJoin | None = self.accepted[index]
            if result is not None:
                yield result


def support_tracks(
    clip: ConfiguredClip, soles: SolePair
) -> tuple[Roots, NDArray[bool_]]:
    """Compute physical foot tracks and distinguish declared constraints.

    :param clip: Corrected clip and the references of its hard limits.
    :type clip: ConfiguredClip
    :param soles: Target mesh sole samples in local ankle coordinates.
    :type soles: SolePair
    :return: World sole references and explicitly locked foot intervals.
    :rtype: tuple[Roots, NDArray[bool_]]
    """
    positions, orientations = world_pose(clip.motion)
    flags: NDArray[bool_] = zeros(clip.contacts.shape, dtype=bool_)
    tracks: Roots = zeros((*flags.shape, 3), dtype=float64)
    for side, (_, _, name, _, _) in enumerate(LEGS):
        joint: int = bone_index(clip.motion.skeleton, name)
        tracks[:, side] = positions[:, joint] + apply_rotation(
            orientations[joint], soles[side].mean(axis=0)
        )
        for window in clip.windows:
            if window.joint == joint and window.sole_point is not None:
                span: slice = slice(window.start, window.stop)
                flags[span, side] = True
                tracks[span, side] = window.origin
    return tracks, flags


def search_join(
    left: ConfiguredClip,
    right: ConfiguredClip,
    rule: ClipTransition,
    soles: SolePair,
) -> JoinSearch:
    """Prepare a ranked search from two independently corrected performances.

    :param left: Corrected outgoing clip.
    :type left: ConfiguredClip
    :param right: Corrected incoming clip.
    :type right: ConfiguredClip
    :param rule: The allowed windows and blend duration.
    :type rule: ClipTransition
    :param soles: Sole surfaces of the shared rig.
    :type soles: SolePair
    :return: Search engine for the declared edge.
    :rtype: JoinSearch
    """
    left_soles, left_fixed = support_tracks(left, soles)
    right_soles, right_fixed = support_tracks(right, soles)
    options: list[BlendCandidate] = ranked_candidates(
        left.motion,
        right.motion,
        rule,
        left.contacts,
        right.contacts,
        sole_positions=(left_soles, right_soles),
        explicit_contacts=(left_fixed, right_fixed),
    )
    if left.settings.name == right.settings.name:
        options = [
            option
            for option in options
            if option.right_start + option.count < option.left_start
        ]
    return JoinSearch(
        left=left,
        right=right,
        rule=rule,
        soles=soles,
        ranked=options,
        accepted={},
        violations=[],
    )


def fits_playback(
    candidate: BlendCandidate, playable: tuple[range, range]
) -> bool:
    """Check that the seam starts and ends on the exported clip timelines.

    :param candidate: A transition in the original sample coordinates.
    :type candidate: BlendCandidate
    :param playable: Source and target playable ranges before a loop seam.
    :type playable: tuple[range, range]
    :return: Whether both seam ends are reachable in the respective assets.
    :rtype: bool
    """
    source, target = playable
    return (
        candidate.left_start in source
        and candidate.right_start + candidate.count - 1 in target
    )


def choose_chain(
    edges: tuple[Edge, ...],
    searches: dict[Edge, JoinSearch],
    selected: dict[Edge, ConfiguredJoin],
    playable: dict[str, range],
    earliest: int = 0,
) -> tuple[ConfiguredJoin, ...] | None:
    """Find pair choices with nonoverlapping ranges on intermediate clips.

    :param edges: Ordered transitions of the requested sequence.
    :type edges: tuple[Edge, ...]
    :param searches: Available ranked searches by source and target names.
    :type searches: dict[Edge, JoinSearch]
    :param selected: Pairs fixed by other valid exports in the same batch.
    :type selected: dict[Edge, ConfiguredJoin]
    :param playable: Original frame ranges for the exported clips.
    :type playable: dict[str, range]
    :param earliest: First source frame after the previous overlap.
    :type earliest: int
    :return: A coherent selection or None if no nonoverlapping path exists.
    :rtype: tuple[ConfiguredJoin, ...] | None
    """
    if not edges:
        return ()
    edge: Edge = edges[0]
    spans: tuple[range, range] = (playable[edge[0]], playable[edge[1]])
    options: Iterator[ConfiguredJoin] = (
        iter((selected[edge],))
        if edge in selected
        else searches[edge].options(earliest, spans)
    )
    for option in options:
        pair: BlendCandidate = option.candidate
        if pair.left_start < earliest or not fits_playback(pair, spans):
            continue
        tail: tuple[ConfiguredJoin, ...] | None = choose_chain(
            edges[1:],
            searches,
            {**selected, edge: option},
            playable,
            pair.right_start + pair.count + 1,
        )
        if tail is not None:
            return (option, *tail)
    return None


def combine(motions: list[Animation]) -> Animation:
    """Concatenate consecutive segments at the rig's single frame rate.

    :param motions: Ordered and already aligned source and blend segments.
    :type motions: list[Animation]
    :return: Complete motion track without repeated transition frames.
    :rtype: Animation
    """
    return motions[0].model_copy(
        update={
            ROTATIONS_FIELD: concatenate([clip.rotations for clip in motions]),
            ROOT_POSITIONS_FIELD: concatenate(
                [clip.root_positions for clip in motions]
            ),
        }
    )


def render_sequence(
    clips: tuple[ConfiguredClip, ...], joins: tuple[ConfiguredJoin, ...]
) -> Animation:
    """Compose the requested chain with the accumulated world displacement.

    :param clips: Performances in playback order.
    :type clips: tuple[ConfiguredClip, ...]
    :param joins: Adjacent overlaps selected by the batch search.
    :type joins: tuple[ConfiguredJoin, ...]
    :return: World-track sequence suitable for visual verification.
    :rtype: Animation
    """
    segments: list[Animation] = []
    alignments: list[PlanarAlignment] = []
    resume: int = 0
    for performance, join in zip(clips[:-1], joins, strict=True):
        base: Animation = trim_clip(
            performance.motion, slice(resume, join.candidate.left_start)
        )
        blended: Animation = join.motion
        for alignment in reversed(alignments):
            if len(base.rotations):
                base = align_clip(base, alignment)
            blended = align_clip(blended, alignment)
        if len(base.rotations):
            segments.append(base)
        segments.append(blended)
        alignments.append(join.alignment)
        resume = join.candidate.right_start + join.candidate.count
    last: Animation = trim_clip(clips[-1].motion, slice(resume, None))
    if len(last.rotations):
        for alignment in reversed(alignments):
            last = align_clip(last, alignment)
        segments.append(last)
    return combine(segments)
