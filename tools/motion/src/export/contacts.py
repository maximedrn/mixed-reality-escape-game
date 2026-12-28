"""Bake the interaction clips on the original gameplay skeleton."""

from __future__ import annotations

from hashlib import sha256
from json import dumps, loads
from pathlib import Path
from sys import argv

from bpy import context, data, ops
from bpy import types as bt

FRAMES: str = "frames"
RATE: str = "fps"
ARMATURE: str = "ARMATURE"
MESH: str = "MESH"
DEFORM_COUNT: int = 52
CONTROL: str = "IK.Head"


def export(
    destination: str,
    *,
    attacks: bool = False,
) -> None:
    """Keep the original keys in the blend and export only deform joints.

    :param destination: Unity animation-only output path.
    :type destination: str
    :param attacks: Export strikes instead of prop interactions.
    :type attacks: bool
    :return: None.
    :rtype: None
    """
    source: Path = Path(data.filepath)
    output: Path = Path(destination).resolve()
    scene: bt.Scene = context.scene
    rig: bt.Object = next(o for o in scene.objects if o.type == ARMATURE)
    assert CONTROL in rig.data.bones
    context.view_layer.objects.active = rig
    ops.object.mode_set(mode="OBJECT")
    ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    rig.animation_data.action = None
    for obj in scene.objects:
        if obj.type == MESH:
            obj.hide_viewport = True
    takes: dict = {}
    # Use the same selection that produced this .blend. Derived gestures
    # keep the raw take name, even when the Unity action has another name.
    selection = source.parent / "selection.json"
    sources = {
        entry["name"]: entry["input"]
        .removeprefix("captures-")
        .removesuffix(".bin")
        for entry in loads(selection.read_text(encoding="utf-8"))
        if entry["input"].startswith("captures-")
        and entry["name"].startswith("attack_") == attacks
    }
    for action in list(data.actions):
        if action.name not in sources:
            data.actions.remove(action)
            continue
        takes[action.name] = {
            "source": sources[action.name],
            FRAMES: int(action.frame_range[1] - action.frame_range[0]) + 1,
        }
    assert len(takes) == len(sources)
    ops.export_scene.fbx(
        filepath=str(output),
        use_selection=True,
        object_types={ARMATURE},
        add_leaf_bones=False,
        use_armature_deform_only=True,
        bake_anim=True,
        bake_anim_use_all_actions=True,
        bake_anim_use_nla_strips=False,
        bake_anim_step=1.0,
        bake_anim_simplify_factor=0.0,
        apply_scale_options="FBX_SCALE_UNITS",
        path_mode="STRIP",
    )
    report: dict = {
        "actions": takes,
        "armature": rig.name,
        RATE: scene.render.fps / scene.render.fps_base,
        "source_sha256": sha256(source.read_bytes()).hexdigest(),
        "result_sha256": sha256(output.read_bytes()).hexdigest(),
    }
    ops.wm.read_factory_settings(use_empty=True)
    context.scene.render.fps = round(report[RATE])
    ops.import_scene.fbx(
        filepath=str(output), anim_offset=0, use_image_search=False
    )
    rig: bt.Object = next(
        o for o in context.scene.objects if o.type == ARMATURE
    )
    assert len(rig.data.bones) == DEFORM_COUNT
    assert len(data.actions) == len(sources)
    for action in data.actions:
        key: str = action.name.rsplit("|", 1)[-1]
        assert (
            round(action.frame_range[1] - action.frame_range[0]) + 1
            == takes[key][FRAMES]
        )
    manifest = source.parent / ("attacks.json" if attacks else "openings.json")
    manifest.write_text(dumps(report, indent=2) + "\n")
    print(report)


if __name__ == "__main__":
    export(argv[argv.index("--") + 1])
