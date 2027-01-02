"""Export the existing monster skeleton with reduced, skinned mesh levels.

Run with Blender in background mode. Arguments after -- are the source FBX
and a staging FBX path. Check the stage against the imported model first.
"""

import sys
import tomllib
from pathlib import Path

import bpy


def apply_before_skin(mesh, modifier):
    bpy.context.view_layer.objects.active = mesh
    mesh.select_set(True)
    while list(mesh.modifiers).index(modifier):
        bpy.ops.object.modifier_move_up(modifier=modifier.name)
    bpy.ops.object.modifier_apply(modifier=modifier.name)


def reduce_mesh(mesh, name, target, settings):
    mesh.name = name
    mesh.data.calc_loop_triangles()
    original = len(mesh.data.loop_triangles)
    reference = mesh.copy()
    reference.data = mesh.data.copy()
    reference.modifiers.clear()
    bpy.context.collection.objects.link(reference)
    group_name = "Decimation area"
    group = mesh.vertex_groups.new(name=group_name)
    detail = {
        part.index
        for part in mesh.vertex_groups
        if any(bone in part.name for bone in settings["detail_bones"])
    }
    # Give the collapses to the torso and legs before the face and fingers.
    protected = {
        vertex.index
        for vertex in mesh.data.vertices
        if sum(
            influence.weight
            for influence in vertex.groups
            if influence.group in detail
        )
        >= 0.4
    }
    group.add(list(protected), 0.05, "REPLACE")
    regular = set(range(len(mesh.data.vertices))) - protected
    group.add(list(regular), 1.0, "REPLACE")

    modifier = mesh.modifiers.new("Mobile geometry", "DECIMATE")
    modifier.ratio = min(1.0, target / original)
    modifier.vertex_group = group.name
    modifier.vertex_group_factor = settings["detail_weight"]
    apply_before_skin(mesh, modifier)
    group = mesh.vertex_groups.get(group_name)
    if group is not None:
        mesh.vertex_groups.remove(group)

    # Keep the original shading where the larger triangles meet.
    for face in mesh.data.polygons:
        face.use_smooth = True
    normals = mesh.modifiers.new("Reference normals", "DATA_TRANSFER")
    normals.object = reference
    normals.use_loop_data = True
    normals.data_types_loops = {"CUSTOM_NORMAL"}
    normals.loop_mapping = "POLYINTERP_NEAREST"
    apply_before_skin(mesh, normals)
    bpy.data.objects.remove(reference, do_unlink=True)
    mesh.data.calc_loop_triangles()
    final = len(mesh.data.loop_triangles)
    if final > target or not mesh.data.uv_layers:
        raise ValueError(f"Invalid output for {name}: {final} triangles")
    print(f"{name}: {original:,} to {final:,} triangles")


def export(source, output, settings):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(source))
    rig = next(
        obj for obj in bpy.context.scene.objects if obj.type == "ARMATURE"
    )
    near = next(obj for obj in rig.children if obj.name.endswith("_LOD0"))
    far = next(obj for obj in rig.children if obj.name.endswith("_LOD1"))
    reduce_mesh(near, "Monster_Body_LOD0", settings["near_triangles"], settings)
    reduce_mesh(far, "Monster_Body_LOD1", settings["far_triangles"], settings)
    bpy.ops.object.select_all(action="DESELECT")
    for obj in (rig, near, far):
        obj.animation_data_clear()
        obj.select_set(True)
    bpy.ops.export_scene.fbx(
        filepath=str(output),
        use_selection=True,
        object_types={"ARMATURE", "MESH"},
        add_leaf_bones=False,
        bake_anim=False,
        apply_scale_options="FBX_SCALE_UNITS",
        path_mode="STRIP",
    )
    print(f"{len(rig.data.bones)} bones in {output.name}")


if __name__ == "__main__":
    arguments = sys.argv[sys.argv.index("--") + 1 :]
    options = tomllib.loads(
        Path(__file__).with_name("appearance.toml").read_text()
    )
    export(*(Path(arg).resolve() for arg in arguments), options["geometry"])
