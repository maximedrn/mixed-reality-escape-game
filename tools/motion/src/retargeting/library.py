"""Export retargeted actions with the original skinned monster bind pose."""

from __future__ import annotations

import argparse
import sys
from pathlib import Path

import bpy
from mathutils import Vector

ARMATURE = "ARMATURE"
MESH = "MESH"
LOW_DETAIL = "LOD1"


def export_library(output: Path) -> None:
    """Export one rig, its original meshes, and every compatible action."""
    scene = bpy.context.scene
    rig = next(obj for obj in scene.objects if obj.type == ARMATURE)
    if any(bone.name.startswith("IK.") for bone in rig.data.bones):
        raise ValueError("Export the skin before adding review controls")
    meshes = [
        obj
        for obj in scene.objects
        if obj.type == MESH
        and any(
            modifier.type == ARMATURE and modifier.object == rig
            for modifier in obj.modifiers
        )
    ]
    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    for mesh in meshes:
        mesh.hide_viewport = False
        mesh.hide_render = False
        mesh.select_set(True)
    bpy.ops.export_scene.fbx(
        filepath=str(output / "MonsterRetargeted.fbx"),
        use_selection=True,
        object_types={ARMATURE, MESH},
        add_leaf_bones=False,
        bake_anim=True,
        bake_anim_use_all_actions=True,
        bake_anim_use_nla_strips=False,
        bake_anim_step=1.0,
        bake_anim_simplify_factor=0.0,
        apply_scale_options="FBX_SCALE_UNITS",
        path_mode="STRIP",
    )
    # The source rig and both meshes are exported. Hide the secondary LOD
    # in the review file to avoid drawing two overlapping meshes.
    for mesh in meshes:
        if LOW_DETAIL in mesh.name:
            mesh.hide_viewport = True
            mesh.hide_render = True
    for name in ("Contact ground", "Animation review"):
        previous = bpy.data.objects.get(name)
        if previous:
            bpy.data.objects.remove(previous, do_unlink=True)
    bpy.ops.mesh.primitive_plane_add(size=8.0, location=(0.0, 0.0, 0.0))
    floor = bpy.context.object
    floor.name = "Contact ground"
    floor.color = (0.18, 0.18, 0.18, 1.0)
    bpy.ops.object.camera_add(location=(1.5, -2.5, 1.35))
    camera = bpy.context.object
    camera.name = "Animation review"
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = 1.6
    camera.rotation_euler = (
        (Vector((0, 0, 0.48)) - camera.location)
        .to_track_quat("-Z", "Y")
        .to_euler()
    )
    scene.camera = camera
    world = bpy.data.worlds.new("Review world")
    world.color = (0.11, 0.11, 0.11)
    scene.world = world
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "OBJECT"
    scene.display.shading.show_shadows = True
    scene.display.shading.show_cavity = True
    for mesh in meshes:
        mesh.color = (0.62, 0.64, 0.67, 1.0)
    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    rig.show_in_front = True
    # Save the review file with the simple staging objects, not the FBX.
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(
        filepath=str(output / "MonsterRetargeted.blend")
    )


def main() -> None:
    """Load the generated action library and export the shared bind pose."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1 :])
    bpy.ops.wm.open_mainfile(
        filepath=str(args.output / "MonsterRetargeted.blend")
    )
    export_library(args.output)


if __name__ == "__main__":
    main()
