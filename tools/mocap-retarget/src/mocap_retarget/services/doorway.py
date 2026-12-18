"""Reconstruct the monster's three doorway clips from one calibrated take."""

from pathlib import Path
from typing import ClassVar, Final

from pydantic import BaseModel, ConfigDict

from mocap_retarget.config.clip import ClipSettings, bone_index
from mocap_retarget.config.doorway import DoorwayProfile, FramePair
from mocap_retarget.config.project import ProjectSettings, project_path
from mocap_retarget.models.skeleton import Animation, Skeleton
from mocap_retarget.services.anatomical_legs import Points
from mocap_retarget.services.clip_filter import filtered_pose, lowpass
from mocap_retarget.services.doorway_capture import (
    DoorwayLeveling,
    level_doorway_capture,
)
from mocap_retarget.services.doorway_pose import (
    apply_doorway_legs,
    doorway_root,
    doorway_rotations,
)
from mocap_retarget.services.doorway_timing import (
    DoorwayTimeline,
    doorway_timeline,
)
from mocap_retarget.services.sole import SolePair
from mocap_retarget.utils.constants import (
    BODY_LANDMARKS,
    DOORWAY_CLIPS,
    LEFT_ANKLE_LANDMARK,
    RIGHT_ANKLE_LANDMARK,
    Joint,
)
from mocap_retarget.utils.messages import (
    DOORWAY_PROFILE_RULE,
    DOORWAY_SETTINGS,
    DOORWAY_TRIMS,
)

MIN_DUCK_SOURCE_FRAMES: Final[int] = 12
MIN_TRAVEL_INTERVAL: Final[int] = 2


class DoorwayReport(BaseModel):
    """Describe the exact shared keyframes and leveling measurements."""

    source_name: str
    leveling: DoorwayLeveling
    source_ranges_inclusive: dict[str, FramePair]
    timeline_ranges_inclusive: dict[str, FramePair]
    swing_source_frames: tuple[FramePair, FramePair]


class DoorwayMotion(BaseModel):
    """Retain the complete world clip with its production timeline."""

    model_config: ClassVar[ConfigDict] = ConfigDict(
        arbitrary_types_allowed=True
    )

    motion: Animation
    report: DoorwayReport


def _source_spans(
    clips: tuple[ClipSettings, ...], profile: DoorwayProfile, frames: int
) -> tuple[FramePair, FramePair, FramePair]:
    """Get span bounds and check that the source windows can be reconstructed.

    :param clips: The lowering, movement and rise configurations in that order.
    :type clips: tuple[ClipSettings, ...]
    :param profile: Shared foot swing and root travel intervals.
    :type profile: DoorwayProfile
    :param frames: Number of samples in the leveled source capture.
    :type frames: int
    :return: Inclusive source ranges for the three output clips.
    :rtype: tuple[FramePair, FramePair, FramePair]
    """
    duck, walk, rise = (
        (clip.start, (clip.stop if clip.stop is not None else frames) - 1)
        for clip in clips
    )
    left_swing, right_swing = profile.swing_source_frames
    if (
        any(
            not 0 <= start < end <= frames - 1
            or end - start < MIN_TRAVEL_INTERVAL
            for start, end in (
                duck,
                walk,
                rise,
                left_swing,
                right_swing,
                profile.root_advance_source_frames,
            )
        )
        or duck[1] - duck[0] < MIN_DUCK_SOURCE_FRAMES
        or duck[1] != walk[0]
        or not walk[0]
        <= left_swing[0]
        < left_swing[1]
        <= right_swing[0]
        < right_swing[1]
        <= walk[1]
    ):
        raise ValueError(DOORWAY_TRIMS)
    return duck, walk, rise


def reconstruct_doorway(
    project: ProjectSettings,
    inputs: tuple[tuple[Path, ClipSettings], ...],
    profile: DoorwayProfile,
    rig: Skeleton,
    soles: SolePair,
) -> DoorwayMotion:
    """Level the capture, solve all phases together, and expose exact cuts.

    :param project: Shared capture axes and output cadence.
    :type project: ProjectSettings
    :param inputs: Ordered source references and options.
    :type inputs: tuple[tuple[Path, ClipSettings], ...]
    :param profile: Shared silhouette, timing and contact corrections.
    :type profile: DoorwayProfile
    :param rig: Original monster skeleton.
    :type rig: Skeleton
    :param soles: Foot-local sole positions from the skinned mesh.
    :type soles: SolePair
    :return: Validated world track and the three source and output ranges.
    :rtype: DoorwayMotion
    """
    capture_dirs: set[Path] = {
        project_path(path, clip.capture) for path, clip in inputs
    }
    clips: tuple[ClipSettings, ...] = tuple(clip for _, clip in inputs)
    reference: ClipSettings = clips[1]
    if (
        len(capture_dirs) != 1
        or project.cleanup.source_fps != project.fps
        or project.cleanup.rigid
        or any(
            clip.smoothing != reference.smoothing
            or clip.min_stance_width_m != reference.min_stance_width_m
            or clip.final_pose != reference.final_pose
            for clip in clips
        )
    ):
        raise ValueError(DOORWAY_SETTINGS)
    if any(
        clip.cleanup
        or clip.floor_y_m is not None
        or clip.gaze_elevation_deg is not None
        or clip.turn is not None
        or clip.smoothing_overrides
        or clip.constraints
        or clip.transitions
        or clip.loop
        or clip.pelvis.max_adjustment_m
        for clip in clips
    ):
        raise ValueError(DOORWAY_PROFILE_RULE)
    for name in profile.joints:
        bone_index(rig, name)
    capture_dir: Path = capture_dirs.pop()
    capture, leveling = level_doorway_capture(
        capture_dir, project.cleanup, profile
    )
    spans: tuple[FramePair, FramePair, FramePair] = _source_spans(
        clips, profile, len(capture.points)
    )
    guide, _ = filtered_pose(capture, rig, project.fps, reference, soles)
    body: Points = lowpass(
        capture.points, project.fps, reference.smoothing.position_hz
    )
    timeline: DoorwayTimeline = doorway_timeline(
        body[:, capture.names.index(BODY_LANDMARKS[Joint.HEAD]), 1],
        spans,
        profile,
        project.fps,
    )
    pose: Animation = Animation(
        skeleton=rig,
        rotations=doorway_rotations(guide, timeline, profile),
        root_positions=doorway_root(
            body[:, capture.names.index(BODY_LANDMARKS[Joint.HIPS]), 2],
            timeline,
            profile,
        ),
        fps=project.fps,
    )
    apply_doorway_legs(
        pose,
        (
            body[:, capture.names.index(LEFT_ANKLE_LANDMARK), 2],
            body[:, capture.names.index(RIGHT_ANKLE_LANDMARK), 2],
        ),
        timeline,
        profile,
        soles,
    )
    return DoorwayMotion(
        motion=pose,
        report=DoorwayReport(
            source_name=capture_dir.name,
            leveling=leveling,
            source_ranges_inclusive=dict(
                zip(DOORWAY_CLIPS, spans, strict=True)
            ),
            timeline_ranges_inclusive=dict(
                zip(
                    DOORWAY_CLIPS,
                    (
                        (0, timeline.last_duck),
                        (timeline.last_duck, timeline.last_walk),
                        (timeline.last_walk, len(pose.rotations) - 1),
                    ),
                    strict=True,
                )
            ),
            swing_source_frames=profile.swing_source_frames,
        ),
    )
