"""Publish the finished clip data with or without its original root path."""

from pathlib import Path

from src.services.glb import Glb

from mocap_retarget.config.clip import FinalPose
from mocap_retarget.models.configured import ClipArtifact, ConfiguredReport
from mocap_retarget.models.skeleton import Animation
from mocap_retarget.services.doorway import DoorwayMotion
from mocap_retarget.services.export import make_motion, publish_clip
from mocap_retarget.services.final_pose import (
    finalize_action,
    path_closes,
    recenter_path,
)
from mocap_retarget.services.sole import SolePair, sample_soles
from mocap_retarget.services.transitions import trim_clip
from mocap_retarget.utils.constants import DOORWAY_SEQUENCE, INPLACE_AXES


def publish_configured(
    gltf: Glb,
    model: Path,
    output: Path,
    name: str,
    animation: Animation,
    *,
    in_place: bool,
    loop: bool = False,
) -> ClipArtifact:
    """Publish consistent GLB and JSON data and preserve the world path.

    :param gltf: Open original target GLB.
    :type gltf: Glb
    :param model: Target rig file used by the exporter.
    :type model: Path
    :param output: Output directory for the two files.
    :type output: Path
    :param name: Name of the motion clip and output files.
    :type name: str
    :param animation: Final validated world-space animation.
    :type animation: Animation
    :param in_place: Remove world XZ translations in the published files.
    :type in_place: bool
    :param loop: Mark the period as a loop for consumers.
    :type loop: bool
    :return: Clip timing and captured path for the report.
    :rtype: ClipArtifact
    """
    publish_clip(
        model,
        output,
        make_motion(
            gltf,
            animation,
            name,
            loop=loop,
            ground_offset=0,
            remove_root_motion=in_place,
            bake_loop=False,
        ),
        None,
    )
    return ClipArtifact(
        name=name,
        frames=len(animation.root_positions),
        fps=animation.fps,
        in_place=in_place,
        root_xz_m=animation.root_positions[:, INPLACE_AXES].tolist(),
    )


def publish_action(
    gltf: Glb,
    model: Path,
    output: Path,
    name: str,
    clip: Animation,
    loop: bool,
    final_pose: FinalPose | None,
) -> ClipArtifact:
    """Finish and publish an independent playable action.

    :param gltf: Original target GLB.
    :type gltf: Glb
    :param model: Target GLB path used by the exporter.
    :type model: Path
    :param output: Output directory for the two files.
    :type output: Path
    :param name: Public name of the clip.
    :type name: str
    :param clip: Playable source track after trimming and loop selection.
    :type clip: Animation
    :param loop: Whether the source is a periodic cycle.
    :type loop: bool
    :param final_pose: Optional corrections for the playable action.
    :type final_pose: FinalPose | None
    :return: Timing, name and horizontal path for the report.
    :rtype: ClipArtifact
    """
    if final_pose is not None:
        soles: SolePair = sample_soles(gltf, clip.skeleton)
        clip = recenter_path(finalize_action(clip, final_pose, soles))
        loop = loop and path_closes(clip)
    return publish_configured(
        gltf, model, output, name, clip, in_place=final_pose is None, loop=loop
    )


def publish_doorway(
    result: DoorwayMotion,
    model: Path,
    output: Path,
    report: ConfiguredReport,
    final_pose: FinalPose | None,
) -> None:
    """Export the three exact cuts and the continuous world asset.

    :param result: Validated complete doorway motion and its timeline.
    :type result: DoorwayMotion
    :param model: Target GLB file.
    :type model: Path
    :param output: Destination used by the rest of the batch.
    :type output: Path
    :param report: Batch report to update with the export records.
    :type report: ConfiguredReport
    :param final_pose: Shared arm correction for all doorway phases.
    :type final_pose: FinalPose | None
    :return: None.
    :rtype: None
    """
    gltf: Glb = Glb(model)
    world: Animation = result.motion
    if final_pose is not None:
        world = finalize_action(
            world, final_pose, sample_soles(gltf, world.skeleton)
        )
    for name, (start, end) in result.report.timeline_ranges_inclusive.items():
        motion: Animation = trim_clip(world, slice(start, end + 1))
        report.artifacts.append(
            publish_configured(
                gltf, model, output, name, motion, in_place=final_pose is None
            )
        )
    report.artifacts.append(
        publish_configured(
            gltf,
            model,
            output,
            DOORWAY_SEQUENCE,
            world,
            in_place=False,
        )
    )
    report.doorway = result.report
