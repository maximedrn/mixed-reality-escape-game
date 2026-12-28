"""Sample the reopened IK library and render one witness pose per take."""

from __future__ import annotations

import importlib
import json
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

history = importlib.import_module("src.evidence.history")
ARMATURE = "ARMATURE"
MESH = "MESH"
RENDER = "render"
FINAL = "final"
GUARDED = "guarded"


def main() -> None:
    """Trace the deform bones after evaluation of the editable IK controls."""
    root = Path(sys.argv[sys.argv.index("--") + 1]).resolve()
    scene = bpy.context.scene
    rig = next(o for o in scene.objects if o.type == ARMATURE)
    meshes = [o for o in scene.objects if o.type == MESH and not o.hide_render]
    camera = scene.camera
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.render.resolution_percentage = 100
    scene.render.resolution_x = 640
    scene.render.resolution_y = 640
    scene.render.image_settings.file_format = "PNG"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.show_shadows = True
    scene.display.shading.show_cavity = True
    scene.display.shading.show_specular_highlight = True
    scene.display.shading.background_type = "WORLD"
    scene.world.color = (0.055, 0.065, 0.08)
    camera.data.ortho_scale = 1.32
    library = history.digest(Path(bpy.data.filepath))
    fbx = history.digest(root / "retargeted" / "MonsterRetargeted.fbx")
    report = json.loads((root / "retargeted/retarget-report.json").read_text())
    for action in bpy.data.actions:
        name = action.name
        journal = history.History(root / "takes", name)
        if journal.entries[-1]["stage"] == RENDER:
            if journal.entries[-2]["blend"] != library:
                raise ValueError(f"Stale render: {name}")
            continue
        rig.animation_data.action = action
        rig.animation_data.action_slot = action.slots[0]
        start, end = map(round, action.frame_range)
        if end - start + 1 != report[name]["frames"]:
            raise ValueError(f"Duration mismatch: {name}")
        if journal.entries[-1]["stage"] == GUARDED:
            for obj in meshes:
                obj.hide_viewport = True
            journal.sample(
                FINAL,
                rig,
                range(start, end + 1),
                fps=scene.render.fps,
                blend=library,
                fbx=fbx,
            )
            for obj in meshes:
                obj.hide_viewport = False
        if journal.entries[-1]["stage"] != FINAL:
            raise ValueError(f"Missing final stage: {name}")
        # Show a moment with a large correction, never a hand-picked pose.
        swings = report[name]["hand_guard"]
        total = np.sum([arm["swing_deg"] for arm in swings.values()], axis=0)
        maxima = np.flatnonzero(total == total.max())
        frame = start + int(maxima[len(maxima) // 2])
        scene.frame_set(frame)
        center = rig.matrix_world @ rig.pose.bones["mixamorig:Hips"].head
        center.z = 0.48
        camera.location = center + Vector((1.45, -3.2, 0.75))
        camera.rotation_euler = (
            (center - camera.location).to_track_quat("-Z", "Y").to_euler()
        )
        path = journal.folder / "render.png"
        scene.render.filepath = str(path)
        bpy.ops.render.render(write_still=True)
        journal.record(
            RENDER,
            path,
            frame=frame,
            tool=history.digest(Path(__file__)),
            blender=bpy.app.version_string,
        )
        print("WITNESS", name, frame, flush=True)


if __name__ == "__main__":
    main()
