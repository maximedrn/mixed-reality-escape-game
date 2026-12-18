"""Build clips, automatic transitions and sequences from per-clip TOMLs."""

from collections.abc import Iterator
from pathlib import Path

from numpy import bool_
from numpy.typing import NDArray
from src.services.glb import Glb

from mocap_retarget.config.clip import (
    ClipSequence,
    ClipSettings,
    bone_index,
    frames_for_interval,
    load_clip_settings,
)
from mocap_retarget.config.doorway import DoorwayProfile, load_doorway_profile
from mocap_retarget.config.project import ProjectSettings, project_path
from mocap_retarget.models.capture import Capture, Cleanup
from mocap_retarget.models.configured import (
    BuildFailure,
    ClipArtifact,
    ConfiguredClip,
    ConfiguredJoin,
    ConfiguredReport,
    Edge,
    JoinArtifact,
)
from mocap_retarget.models.skeleton import Animation, Skeleton
from mocap_retarget.services.body import normalize_take
from mocap_retarget.services.clip_constraints import (
    ConstraintViolation,
    ConstraintWindow,
    constrain_clip,
    constraint_violations,
    constraint_windows,
)
from mocap_retarget.services.clip_filter import filtered_pose
from mocap_retarget.services.clip_transitions import BlendCandidate
from mocap_retarget.services.configured_export import (
    publish_action,
    publish_configured,
    publish_doorway,
)
from mocap_retarget.services.configured_joins import (
    JoinSearch,
    choose_chain,
    combine,
    render_sequence,
    search_join,
)
from mocap_retarget.services.doorway import DoorwayMotion, reconstruct_doorway
from mocap_retarget.services.files import atomic_text
from mocap_retarget.services.head_alignment import set_forward_gaze
from mocap_retarget.services.plant_blending import plant_blend_windows
from mocap_retarget.services.project import prepared_capture
from mocap_retarget.services.skeleton import load_skeleton, short_name
from mocap_retarget.services.sole import SolePair, sample_soles
from mocap_retarget.services.transitions import trim_clip
from mocap_retarget.services.turn import adjust_heading
from mocap_retarget.utils.constants import (
    BODY_LANDMARKS,
    CLEANUP_CUTOFF_FIELD,
    CLEANUP_FIELD,
    CLEANUP_RIGID_FIELD,
    COLLAR_ARMS,
    DOORWAY_CLIPS,
    DOORWAY_REPORT_FIELD,
    DOORWAY_SEQUENCE,
    GLB_SUFFIX,
    JOIN_NAME_FORMAT,
    JSON_SUFFIX,
    LEGS,
    NEWLINE,
    POSITION_HZ_FIELD,
    REPORT_FILE,
    ROTATION_HZ_FIELD,
    SPINE_FRACTIONS,
)
from mocap_retarget.utils.messages import (
    CLIP_CONSTRAINTS_FAILED,
    CLIP_DUPLICATE_OUTPUT,
    CLIP_DUPLICATE_SMOOTHING,
    CLIP_ISSUES,
    CLIP_LOOP_REQUIRED,
    CLIP_MISSING_EDGE,
    CLIP_NO_JOIN,
    CLIP_NO_POSITION_TRACK,
    CLIP_NO_SEQUENCE,
    CLIP_SEPARATE_BATCH,
    CLIP_SOURCE_UNAVAILABLE,
    CLIP_UNKNOWN_TRANSITION,
    DOORWAY_PROFILE_RULE,
    DOORWAY_SETTINGS,
    EXPORTED_CLIP,
    INVALID_CUTOFF,
)

type ClipInputs = dict[str, tuple[Path, ClipSettings]]


def join_name(edge: Edge) -> str:
    """Derive a stable animation filename from a source and target.

    :param edge: Source and target clip names.
    :type edge: Edge
    :return: Shared name for the GLB and motion JSON.
    :rtype: str
    """
    return JOIN_NAME_FORMAT.format(source=edge[0], target=edge[1])


def checked_inputs(path: Path, project: ProjectSettings) -> ClipInputs:
    """Load clip TOMLs and check names and references across the batch.

    :param path: Batch TOML path used for resolving clip TOML references.
    :type path: Path
    :param project: Validated batch settings.
    :type project: ProjectSettings
    :return: Input paths and options indexed by clip name.
    :rtype: ClipInputs
    """
    files: list[Path] = [
        project_path(path, entry) for entry in project.clip_configs
    ]
    clips: list[ClipSettings] = [load_clip_settings(file) for file in files]
    inputs: ClipInputs = {
        clip.name: (file, clip)
        for file, clip in zip(files, clips, strict=True)
    }
    names: list[str] = [
        *(clip.name for clip in clips),
        *(sequence.name for sequence in project.sequences),
    ]
    doorway_names: set[str] = set()
    if project.doorway_profile is not None:
        doorway_names.update(DOORWAY_CLIPS)
        if not doorway_names <= inputs.keys():
            raise ValueError(DOORWAY_SETTINGS)
        names.append(DOORWAY_SEQUENCE)
    edges: set[Edge] = set()
    for clip in clips:
        for rule in clip.transitions:
            edge: Edge = (clip.name, rule.target)
            if doorway_names.intersection(edge):
                raise ValueError(DOORWAY_PROFILE_RULE)
            if rule.target not in inputs:
                raise ValueError(
                    CLIP_UNKNOWN_TRANSITION.format(name=rule.target)
                )
            edges.add(edge)
            names.append(join_name(edge))
        if clip.loop and (clip.name, clip.name) not in edges:
            raise ValueError(CLIP_LOOP_REQUIRED.format(name=clip.name))
    for sequence in project.sequences:
        for source, target in zip(
            sequence.clips[:-1], sequence.clips[1:], strict=True
        ):
            if (source, target) not in edges:
                raise ValueError(
                    CLIP_MISSING_EDGE.format(source=source, target=target)
                )
    used: set[str] = set()
    for name in names:
        identity: str = name.casefold()
        if identity in used or identity + JSON_SUFFIX == REPORT_FILE:
            raise ValueError(CLIP_DUPLICATE_OUTPUT.format(name=name))
        used.add(identity)
    return inputs


def check_smoothing(
    settings: ClipSettings, rig: Skeleton, count: int, fps: int
) -> None:
    """Reject cutoff and scope conflicts on the resolved trimmed timeline.

    :param settings: One animation's configuration.
    :type settings: ClipSettings
    :param rig: Original target skeleton for canonical joint resolution.
    :type rig: Skeleton
    :param count: Number of output poses.
    :type count: int
    :param fps: Output sample rate.
    :type fps: int
    :return: None.
    :rtype: None
    """
    if (
        max(settings.smoothing.position_hz, settings.smoothing.rotation_hz)
        >= fps / 2
    ):
        raise ValueError(INVALID_CUTOFF)
    used: dict[tuple[int, bool, str], list[slice]] = {}
    for override in settings.smoothing_overrides:
        joint: int = bone_index(rig, override.bone)
        name_on_rig: str = short_name(rig.names[joint])
        if override.position_hz is not None and not (
            name_on_rig in BODY_LANDMARKS
            or name_on_rig in SPINE_FRACTIONS
            or name_on_rig in COLLAR_ARMS
        ):
            raise ValueError(CLIP_NO_POSITION_TRACK.format(bone=override.bone))
        frames: slice = frames_for_interval(override.interval_s, count, fps)
        for name, cutoff in (
            (POSITION_HZ_FIELD, override.position_hz),
            (ROTATION_HZ_FIELD, override.rotation_hz),
        ):
            if cutoff is None:
                continue
            if cutoff >= fps / 2:
                raise ValueError(INVALID_CUTOFF)
            records: list[slice] = used.setdefault(
                (joint, override.interval_s is not None, name), []
            )
            if any(
                item.start < frames.stop and frames.start < item.stop
                for item in records
            ):
                raise ValueError(
                    CLIP_DUPLICATE_SMOOTHING.format(
                        bone=override.bone, filter=name
                    )
                )
            records.append(frames)
    for constraint in settings.constraints:
        bone_index(rig, constraint.bone)
        frames_for_interval(constraint.interval_s, count, fps)


def capture_for_clip(
    path: Path, project: ProjectSettings, clip: ClipSettings
) -> Capture:
    """Read raw capture data, repair spikes and resample before filtering.

    :param path: Clip TOML containing the capture directory reference.
    :type path: Path
    :param project: Batch capture defaults.
    :type project: ProjectSettings
    :param clip: User settings for this individual recording.
    :type clip: ClipSettings
    :return: Normalized landmarks in metres at export sample rate.
    :rtype: Capture
    """
    cleanup: Cleanup = (clip.cleanup or project.cleanup).model_copy(
        update={CLEANUP_RIGID_FIELD: False, CLEANUP_CUTOFF_FIELD: 0.0}
    )
    capture: Capture = prepared_capture(
        path,
        project.model_copy(update={CLEANUP_FIELD: cleanup}),
        clip,
        playback_rate=1.0 if clip.turn is None else clip.turn.playback_rate,
    )
    floor: float | None = (
        clip.floor_y_m if clip.floor_y_m is not None else project.floor_y_m
    )
    return normalize_take(capture, floor)


def load_performance(
    path: Path,
    project: ProjectSettings,
    clip: ClipSettings,
    rig: Skeleton,
    soles: SolePair,
) -> tuple[ConfiguredClip, list[ConstraintViolation]]:
    """Construct and independently validate one corrected performance.

    :param path: Clip TOML used to resolve the capture folder.
    :type path: Path
    :param project: Common rates and default camera frame.
    :type project: ProjectSettings
    :param clip: Constraints and smoothing options for this recording.
    :type clip: ClipSettings
    :param rig: Original GLB skeleton.
    :type rig: Skeleton
    :param soles: Target mesh sole samples.
    :type soles: SolePair
    :return: Performance, plus any measured violations of hard constraints.
    :rtype: tuple[ConfiguredClip, list[ConstraintViolation]]
    """
    capture: Capture = capture_for_clip(path, project, clip)
    check_smoothing(clip, rig, len(capture.points), project.fps)
    baseline, contacts = filtered_pose(capture, rig, project.fps, clip, soles)
    if clip.turn is not None:
        baseline = adjust_heading(
            baseline, clip.turn.angle_deg, clip.turn.settle_s
        )
    windows: tuple[ConstraintWindow, ...] = constraint_windows(
        baseline, clip.constraints, soles
    )
    contact_mask: NDArray[bool_] = contacts.copy()
    for side, (_, _, name, _, _) in enumerate(LEGS):
        for window in windows:
            if (
                window.constraint.lock_position
                and short_name(rig.names[window.joint]) == name
            ):
                contact_mask[window.start : window.stop, side] = True
    limit: float = clip.pelvis.max_adjustment_m
    targets: tuple[ConstraintWindow, ...] = (
        *windows,
        *plant_blend_windows(baseline, windows),
    )
    fitted: Animation = constrain_clip(baseline, targets, limit)
    if clip.gaze_elevation_deg is not None:
        fitted = set_forward_gaze(fitted, clip.gaze_elevation_deg)
    violations: list[ConstraintViolation] = constraint_violations(
        fitted, targets, baseline.root_positions, limit
    )
    return ConfiguredClip(
        settings=clip,
        motion=fitted,
        baseline_root=baseline.root_positions,
        contacts=contact_mask,
        windows=windows,
    ), violations


def fit_performances(
    inputs: ClipInputs,
    project: ProjectSettings,
    rig: Skeleton,
    soles: SolePair,
    report: ConfiguredReport,
) -> dict[str, ConfiguredClip]:
    """Collect independently valid clips and record per-file failures.

    :param inputs: Clip settings and their source TOML locations.
    :type inputs: ClipInputs
    :param project: Batch settings.
    :type project: ProjectSettings
    :param rig: Target GLB skeleton.
    :type rig: Skeleton
    :param soles: Target mesh sole data.
    :type soles: SolePair
    :param report: Mutable export diagnostics for this batch.
    :type report: ConfiguredReport
    :return: Results that passed the explicitly configured hard limits.
    :rtype: dict[str, ConfiguredClip]
    """
    performances: dict[str, ConfiguredClip] = {}
    for name, (path, clip) in inputs.items():
        try:
            result, violations = load_performance(
                path, project, clip, rig, soles
            )
        except (OSError, ValueError) as error:
            report.errors.append(BuildFailure(name=name, message=str(error)))
            continue
        if violations:
            report.errors.append(
                BuildFailure(
                    name=name,
                    message=CLIP_CONSTRAINTS_FAILED,
                    violations=violations,
                )
            )
        else:
            performances[name] = result
    return performances


def build_searches(
    inputs: ClipInputs,
    performances: dict[str, ConfiguredClip],
    soles: SolePair,
    report: ConfiguredReport,
) -> dict[Edge, JoinSearch]:
    """Prepare searches for edges whose source and destination are valid.

    :param inputs: Original configured clip inputs.
    :type inputs: ClipInputs
    :param performances: Independently valid clips.
    :type performances: dict[str, ConfiguredClip]
    :param soles: Mesh sole data for contact checks.
    :type soles: SolePair
    :param report: Diagnostics to extend with bad transition windows.
    :type report: ConfiguredReport
    :return: Transition searches keyed by source and target clip.
    :rtype: dict[Edge, JoinSearch]
    """
    searches: dict[Edge, JoinSearch] = {}
    for source, (_, clip) in inputs.items():
        for rule in clip.transitions:
            edge: Edge = (source, rule.target)
            try:
                searches[edge] = search_join(
                    performances[source],
                    performances[rule.target],
                    rule,
                    soles,
                )
            except (ValueError, KeyError) as error:
                message: str = (
                    CLIP_SOURCE_UNAVAILABLE.format(name=error.args[0])
                    if isinstance(error, KeyError)
                    else str(error)
                )
                report.errors.append(
                    BuildFailure(
                        name=join_name(edge),
                        message=message,
                        exit_window_s=rule.exit_window_s,
                        entry_window_s=rule.entry_window_s,
                    )
                )
    return searches


def loop_options(
    edges: tuple[Edge, ...],
    searches: dict[Edge, JoinSearch],
    selected: dict[Edge, ConfiguredJoin],
) -> Iterator[dict[Edge, ConfiguredJoin]]:
    """Explore viable loop phases before fixing external joins.

    :param edges: Self transitions needed by the requested sequence.
    :type edges: tuple[Edge, ...]
    :param searches: Candidate lists keyed by departure and arrival clip.
    :type searches: dict[Edge, JoinSearch]
    :param selected: Choices already made for other exports.
    :type selected: dict[Edge, ConfiguredJoin]
    :yield: One coherent set of self transitions in preference order.
    :ytype: dict[Edge, ConfiguredJoin]
    """
    if not edges:
        yield selected
        return
    edge: Edge = edges[0]
    if edge in searches:
        for option in searches[edge].options():
            yield from loop_options(
                edges[1:], searches, {**selected, edge: option}
            )


def sequence_chain(
    sequence: ClipSequence,
    clips: dict[str, ConfiguredClip],
    searches: dict[Edge, JoinSearch],
    selected: dict[Edge, ConfiguredJoin],
) -> tuple[ConfiguredJoin, ...] | None:
    """Choose loops and adjacent overlaps with compatible playback phases.

    :param sequence: Ordered playback requested in the batch.
    :type sequence: ClipSequence
    :param clips: Individual performances that passed validation.
    :type clips: dict[str, ConfiguredClip]
    :param searches: Ranked searches including self transitions.
    :type searches: dict[Edge, JoinSearch]
    :param selected: Shared edge choices for the entire batch.
    :type selected: dict[Edge, ConfiguredJoin]
    :return: Matching overlaps in sequence order, or None.
    :rtype: tuple[ConfiguredJoin, ...] | None
    """
    edges: tuple[Edge, ...] = tuple(
        zip(sequence.clips[:-1], sequence.clips[1:], strict=True)
    )
    if not all(edge in searches for edge in edges):
        return None
    loops: tuple[Edge, ...] = tuple(
        (name, name)
        for name in dict.fromkeys(sequence.clips)
        if clips[name].settings.loop and (name, name) not in selected
    )
    for chosen in loop_options(loops, searches, selected):
        spans: dict[str, range] = playback_ranges(clips, chosen)
        chain: tuple[ConfiguredJoin, ...] | None = choose_chain(
            edges, searches, chosen, spans
        )
        if chain is not None:
            selected.update(chosen)
            selected.update(zip(edges, chain, strict=True))
            return chain
    return None


def fit_sequences(
    sequences: tuple[ClipSequence, ...],
    clips: dict[str, ConfiguredClip],
    searches: dict[Edge, JoinSearch],
    selected: dict[Edge, ConfiguredJoin],
    report: ConfiguredReport,
) -> dict[str, tuple[ConfiguredJoin, ...]]:
    """Select a coherent overlap chain before finalizing standalone edges.

    :param sequences: Named playback chains requested in the batch.
    :type sequences: tuple[ClipSequence, ...]
    :param clips: Independently valid performances.
    :type clips: dict[str, ConfiguredClip]
    :param searches: Candidate lists of all reachable edges.
    :type searches: dict[Edge, JoinSearch]
    :param selected: Accepted edges, shared with the standalone exporter.
    :type selected: dict[Edge, ConfiguredJoin]
    :param report: Export diagnostics.
    :type report: ConfiguredReport
    :return: Valid playable chains by sequence name.
    :rtype: dict[str, tuple[ConfiguredJoin, ...]]
    """
    chains: dict[str, tuple[ConfiguredJoin, ...]] = {}
    for sequence in sequences:
        chain: tuple[ConfiguredJoin, ...] | None = sequence_chain(
            sequence, clips, searches, selected
        )
        if chain is None:
            report.errors.append(
                BuildFailure(
                    name=sequence.name,
                    message=CLIP_NO_SEQUENCE.format(name=sequence.name),
                )
            )
        else:
            chains[sequence.name] = chain
    return chains


def rejected_span(
    search: JoinSearch, *, departing: bool
) -> tuple[int, int] | None:
    """Expose the rejected overlap that generated the measured violations.

    :param search: Search for one configured transition.
    :type search: JoinSearch
    :param departing: Select the original outgoing or incoming frame indices.
    :type departing: bool
    :return: Half-open original frame interval of the rejected overlap.
    :rtype: tuple[int, int] | None
    """
    pair: BlendCandidate | None = search.rejected
    if pair is None:
        return None
    start: int = pair.left_start if departing else pair.right_start
    return start, start + pair.count


def finalize_edges(
    searches: dict[Edge, JoinSearch],
    selected: dict[Edge, ConfiguredJoin],
    report: ConfiguredReport,
) -> None:
    """Select remaining valid edges and report rejected windows.

    :param searches: Searches for configured transitions.
    :type searches: dict[Edge, JoinSearch]
    :param selected: Edges selected for existing continuous outputs.
    :type selected: dict[Edge, ConfiguredJoin]
    :param report: Diagnostics for users adjusting the window or constraints.
    :type report: ConfiguredReport
    :return: None.
    :rtype: None
    """
    for edge, search in searches.items():
        if edge in selected:
            continue
        result: ConfiguredJoin | None = next(search.options(), None)
        if result is None:
            report.errors.append(
                BuildFailure(
                    name=join_name(edge),
                    message=CLIP_NO_JOIN.format(
                        source=edge[0], target=edge[1]
                    ),
                    violations=search.violations,
                    source_frames=rejected_span(search, departing=True),
                    target_frames=rejected_span(search, departing=False),
                    exit_window_s=search.rule.exit_window_s,
                    entry_window_s=search.rule.entry_window_s,
                )
            )
        else:
            selected[edge] = result


def playback_ranges(
    inputs: dict[str, ConfiguredClip], selected: dict[Edge, ConfiguredJoin]
) -> dict[str, range]:
    """Return original frame spans available before a baked loop seam.

    :param inputs: Corrected individual clips indexed by name.
    :type inputs: dict[str, ConfiguredClip]
    :param selected: Accepted self transitions used to close loop clips.
    :type selected: dict[Edge, ConfiguredJoin]
    :return: Source frame spans addressable on exported clip instances.
    :rtype: dict[str, range]
    """
    ranges: dict[str, range] = {}
    for name, clip in inputs.items():
        join: ConfiguredJoin | None = selected.get((name, name))
        if not clip.settings.loop:
            ranges[name] = range(len(clip.motion.rotations))
        elif join is not None:
            pair: BlendCandidate = join.candidate
            ranges[name] = range(
                pair.right_start + pair.count - 1, pair.left_start
            )
    return ranges


def lock_loop_ranges(
    searches: dict[Edge, JoinSearch],
    spans: dict[str, range],
    selected: dict[Edge, ConfiguredJoin],
) -> None:
    """Restrict joins to frames playable in each exported loop.

    :param searches: Candidate lists whose indices still use the raw timeline.
    :type searches: dict[Edge, JoinSearch]
    :param spans: Playback ranges of every usable export.
    :type spans: dict[str, range]
    :param selected: Self transitions already accepted.
    :type selected: dict[Edge, ConfiguredJoin]
    :return: None.
    :rtype: None
    """
    for edge, search in searches.items():
        if edge in selected:
            continue
        outgoing: range = spans.get(edge[0], range(0))
        incoming: range = spans.get(edge[1], range(0))
        search.playable = (outgoing, incoming)


def metadata_for_join(
    edge: Edge,
    join: ConfiguredJoin,
    source: range,
    target: range,
    *,
    target_loop: bool,
) -> JoinArtifact:
    """Record source selections, playback handoff and alignment.

    :param edge: Source and target clip names.
    :type edge: Edge
    :param join: The selected and validated transition.
    :type join: ConfiguredJoin
    :param source: Original frame range playable in the outgoing export.
    :type source: range
    :param target: Original frame range playable in the incoming export.
    :type target: range
    :param target_loop: Whether the destination includes a baked loop seam.
    :type target_loop: bool
    :return: Transition schedule and retained planar registration.
    :rtype: JoinArtifact
    """
    pair: BlendCandidate = join.candidate
    outgoing: int = pair.left_start
    incoming: int = pair.right_start + pair.count
    return JoinArtifact(
        name=join_name(edge),
        source=edge[0],
        target=edge[1],
        source_frames=(outgoing, outgoing + pair.count),
        target_frames=(pair.right_start, incoming),
        last_source_before=(
            outgoing - 1 - source.start if outgoing - 1 in source else None
        ),
        first_target_after=(
            incoming - target.start
            if incoming in target or (target_loop and incoming == target.stop)
            else None
        ),
        duration_s=(pair.count - 1) / join.motion.fps,
        yaw_radians=join.alignment.yaw_radians,
        translation_xyz=join.alignment.translation_xyz,
    )


def separate_clips(
    performances: dict[str, ConfiguredClip],
    selected: dict[Edge, ConfiguredJoin],
) -> Iterator[tuple[str, Animation, int, bool]]:
    """Emit complete clips or a periodic tail-to-head reconstruction.

    :param performances: Independently validated motions.
    :type performances: dict[str, ConfiguredClip]
    :param selected: Validated ordinary and self transitions.
    :type selected: dict[Edge, ConfiguredJoin]
    :yield: Clip name, world poses, source offset and loop flag.
    :ytype: tuple[str, Animation, int, bool]
    """
    for name, clip in performances.items():
        if not clip.settings.loop:
            yield name, clip.motion, 0, False
            continue
        join: ConfiguredJoin | None = selected.get((name, name))
        if join is None:
            continue
        pair: BlendCandidate = join.candidate
        start: int = pair.right_start + pair.count - 1
        period: Animation = combine(
            [
                trim_clip(clip.motion, slice(start, pair.left_start)),
                join.motion,
            ]
        )
        yield name, period, start, True


def publish_outputs(
    model: Path,
    output: Path,
    sequences: tuple[ClipSequence, ...],
    clips: dict[str, ConfiguredClip],
    selected: dict[Edge, ConfiguredJoin],
    chains: dict[str, tuple[ConfiguredJoin, ...]],
    report: ConfiguredReport,
) -> None:
    """Write all validated clips, overlaps and complete world motions.

    :param model: Target rig file used by the GLB exporter.
    :type model: Path
    :param output: Asset destination directory.
    :type output: Path
    :param sequences: Requested named chains in configuration order.
    :type sequences: tuple[ClipSequence, ...]
    :param clips: All individual clips that passed constraints.
    :type clips: dict[str, ConfiguredClip]
    :param selected: Accepted transitions by their source and target names.
    :type selected: dict[Edge, ConfiguredJoin]
    :param chains: Sequences that found a compatible overlap chain.
    :type chains: dict[str, tuple[ConfiguredJoin, ...]]
    :param report: Current clip and transition diagnostics to complete.
    :type report: ConfiguredReport
    :return: None.
    :rtype: None
    """
    playable: dict[str, range] = playback_ranges(clips, selected)
    gltf: Glb = Glb(model)
    for name, clip, start, loop in separate_clips(clips, selected):
        artifact: ClipArtifact = publish_action(
            gltf,
            model,
            output,
            name,
            clip,
            loop,
            clips[name].settings.final_pose,
        )
        artifact.source_frame_start = start
        report.artifacts.append(artifact)
    for edge, join in selected.items():
        info: JoinArtifact = metadata_for_join(
            edge,
            join,
            playable[edge[0]],
            playable[edge[1]],
            target_loop=clips[edge[1]].settings.loop,
        )
        report.artifacts.append(
            publish_configured(
                gltf, model, output, info.name, join.motion, in_place=True
            )
        )
        report.transitions.append(info)
    for sequence in sequences:
        if sequence.name in chains:
            motion: Animation = render_sequence(
                tuple(clips[name] for name in sequence.clips),
                chains[sequence.name],
            )
            report.artifacts.append(
                publish_configured(
                    gltf, model, output, sequence.name, motion, in_place=False
                )
            )


def export_results(
    config: Path,
    settings: ProjectSettings,
    output: Path,
    clips: dict[str, ConfiguredClip],
    searches: dict[Edge, JoinSearch],
    report: ConfiguredReport,
) -> ConfiguredReport:
    """Publish shared join choices as separate and continuous animation files.

    :param config: Batch configuration path.
    :type config: Path
    :param settings: Batch options and ordered sequences.
    :type settings: ProjectSettings
    :param output: Asset destination directory.
    :type output: Path
    :param clips: All individual clips that passed constraints.
    :type clips: dict[str, ConfiguredClip]
    :param searches: Transition candidate searches.
    :type searches: dict[Edge, JoinSearch]
    :param report: Current clip and transition diagnostics.
    :type report: ConfiguredReport
    :return: Final report with generated asset names and paths.
    :rtype: ConfiguredReport
    """
    selected: dict[Edge, ConfiguredJoin] = {}
    chains: dict[str, tuple[ConfiguredJoin, ...]] = fit_sequences(
        settings.sequences, clips, searches, selected, report
    )
    finalize_edges(
        {
            edge: search
            for edge, search in searches.items()
            if edge[0] == edge[1]
        },
        selected,
        report,
    )
    playable: dict[str, range] = playback_ranges(clips, selected)
    remaining: dict[Edge, JoinSearch] = {
        edge: search for edge, search in searches.items() if edge[0] != edge[1]
    }
    lock_loop_ranges(remaining, playable, selected)
    finalize_edges(remaining, selected, report)
    publish_outputs(
        project_path(config, settings.model),
        output,
        settings.sequences,
        clips,
        selected,
        chains,
        report,
    )
    return report


def build_configured(
    config: Path, settings: ProjectSettings, output: Path
) -> ConfiguredReport:
    """Generate the checked geometric build with independent error reporting.

    :param config: Batch-level TOML.
    :type config: Path
    :param settings: Batch model, cadence and clip configurations.
    :type settings: ProjectSettings
    :param output: Destination for clips and sequence files.
    :type output: Path
    :return: Export and constraint diagnostics.
    :rtype: ConfiguredReport
    """
    inputs: ClipInputs = checked_inputs(config, settings)
    original: Path = project_path(config, settings.model)
    rig: Skeleton = load_skeleton(original)
    soles: SolePair = sample_soles(Glb(original), rig)
    report: ConfiguredReport = ConfiguredReport()
    if settings.doorway_profile is not None:
        doorway_inputs: tuple[tuple[Path, ClipSettings], ...] = tuple(
            inputs.pop(name) for name in DOORWAY_CLIPS
        )
        try:
            profile: DoorwayProfile = load_doorway_profile(
                project_path(config, settings.doorway_profile)
            )
            doorway: DoorwayMotion = reconstruct_doorway(
                settings, doorway_inputs, profile, rig, soles
            )
            publish_doorway(
                doorway,
                original,
                output,
                report,
                doorway_inputs[1][1].final_pose,
            )
        except (OSError, ValueError) as error:
            report.errors.append(
                BuildFailure(name=DOORWAY_SEQUENCE, message=str(error))
            )
    clips: dict[str, ConfiguredClip] = fit_performances(
        inputs, settings, rig, soles, report
    )
    searches: dict[Edge, JoinSearch] = build_searches(
        inputs, clips, soles, report
    )
    return export_results(config, settings, output, clips, searches, report)


def write_configured_build(
    path: Path, settings: ProjectSettings, report_path: Path
) -> None:
    """Publish a configured build and report all rejected requests.

    :param path: Batch TOML used for relative paths.
    :type path: Path
    :param settings: Validated batch settings.
    :type settings: ProjectSettings
    :param report_path: Destination for the complete batch report.
    :type report_path: Path
    :return: None.
    :rtype: None
    """
    if settings.takes or settings.transitions or settings.constraints:
        raise ValueError(CLIP_SEPARATE_BATCH)
    report_path.parent.mkdir(parents=True, exist_ok=True)
    report: ConfiguredReport = build_configured(
        path, settings, report_path.parent
    )
    atomic_text(
        report_path,
        report.model_dump_json(
            indent=2,
            exclude={DOORWAY_REPORT_FIELD} if report.doorway is None else None,
        )
        + NEWLINE,
    )
    for artifact in report.artifacts:
        print(
            EXPORTED_CLIP.format(
                clip=artifact.name,
                frames=artifact.frames,
                path=report_path.parent / (artifact.name + GLB_SUFFIX),
            )
        )
    if report.errors:
        raise ValueError(CLIP_ISSUES.format(report=report_path))
