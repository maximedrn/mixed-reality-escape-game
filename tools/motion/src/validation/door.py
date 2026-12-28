"""Mesurer le gabarit devant la porte scannée, sans modifier les poses."""

from __future__ import annotations

import hashlib
import json
import re
import sys
from pathlib import Path

import bpy
import numpy as np

from src.utils import animation as motion

LOD_COUNT: int = 2
SIDE_ALIGNMENT: float = 0.95
SCALE_AXES: int = 3

ROOT = Path(sys.argv[-1]).resolve()
MODEL = Path("Assets/_Game/Art/Models/Monster/Monster.fbx")
PREFAB = Path("Assets/_Game/Prefabs/Monster/Monster.prefab")
SETTINGS = Path(
    "Assets/_Game/Modules/Persistence/Resources/Configuration/game-settings.jsonc"
)
BUILD = Path("ProjectSettings/EditorBuildSettings.asset")
SALON = Path(re.search(r"path: (.+Salon\.unity)", BUILD.read_text())[1]).parent
ROOM = SALON / "ScanSpace.json"
ANCHORS = SALON / "RoomAppearance.mruk.json"
LIBRARY = ROOT.parent / "retargeted/MonsterRetargeted.blend"
BATCH = sys.argv[sys.argv.index("--") + 1]
GAME = BATCH == motion.GAME_BATCH
SOURCE = MODEL if GAME else LIBRARY
SIDE = ("Left", "Right")
SUBDIVISIONS = 2


def sha(path: Path) -> str:
    """Identify the room or source rig used for this measurement."""
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def read(path: Path) -> dict:
    """Read scanned room data with an optional UTF-8 byte marker."""
    return json.loads(path.read_text(encoding="utf-8-sig"))


def scale() -> float:
    """Lire les trois axes de l'instance graphique du prefab du jeu."""
    values = re.findall(
        r"propertyPath: m_LocalScale\.[xyz]\s+value: (.+)", PREFAB.read_text()
    )
    assert len(values) == SCALE_AXES and len(set(values)) == 1
    return float(values[0])


class Skin:
    """Suivre le crâne et les pieds sur les deux maillages."""

    def __init__(self, obj: bpy.types.Object) -> None:
        """Keep the vertex groups used to classify head and foot geometry."""
        obj.hide_viewport = False
        obj.hide_set(False)
        self.obj = obj
        names = [
            obj.vertex_groups[max(v.groups, key=lambda g: g.weight).group].name
            if v.groups
            else ""
            for v in obj.data.vertices
        ]
        self.head = np.array([motion.HEAD in n for n in names])
        self.foot = np.array(
            [motion.FOOT in n or motion.TOE in n for n in names]
        )
        assert self.head.any() and self.foot.any()
        self.buffer = np.empty((len(names), 3), dtype=np.float32)

    def sample(self, graph: bpy.types.Depsgraph) -> np.ndarray:
        """Mesurer la peau déformée dans les axes du monde Blender."""
        obj = self.obj.evaluated_get(graph)
        obj.data.vertices.foreach_get("co", self.buffer.ravel())
        matrix = np.array(obj.matrix_world, dtype=np.float32)
        world = self.buffer @ matrix[:3, :3].T + matrix[:3, 3]
        z = world[:, 2]
        floor = z[self.foot].min()
        return np.array(
            [z[self.head].max() - floor, z.max() - floor, np.ptp(world[:, 0])]
        )


def sample_action(
    scene: bpy.types.Scene,
    rig: bpy.types.Object,
    skins: list[Skin],
    action: bpy.types.Action,
) -> dict:
    """Measure clearance across the entire doorway action."""
    rig.animation_data.action = action
    rig.animation_data.action_slot = action.slots[0]
    start, end = map(round, action.frame_range)
    samples = []
    for i in range((end - start) * SUBDIVISIONS + 1):
        frame, fract = divmod(i, SUBDIVISIONS)
        scene.frame_set(start + frame, subframe=fract / SUBDIVISIONS)
        graph = bpy.context.evaluated_depsgraph_get()
        values = np.stack([skin.sample(graph) for skin in skins])
        samples.append(values)
    mm = np.array(samples, dtype=float) * scale() * 1000
    worst = mm.max(axis=1)
    summary = {}
    for col, name in enumerate(("head", "body", "width")):
        curve = worst[:, col]
        summary[name] = {
            "min_mm": float(curve.min()),
            "max_mm": float(curve.max()),
            "peak_frame": 1 + float(curve.argmax()) / SUBDIVISIONS,
        }
    print(action.name, len(mm), summary, flush=True)
    return {
        "frames": end - start + 1,
        "start": start,
        "summary": summary,
        "samples_mm": mm.round(3).tolist(),
    }


def main() -> None:
    """Compare the animated envelope with the measured opening."""
    if GAME:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(
            filepath=str(MODEL.resolve()),
            anim_offset=0,
            use_image_search=False,
        )
    else:
        assert (
            BATCH == motion.CURRENT_BATCH
            and Path(bpy.data.filepath).resolve() == LIBRARY.resolve()
        )
    scene = bpy.context.scene
    rig = next(o for o in scene.objects if o.type == motion.ARMATURE)
    left, right = [
        rig.data.bones["mixamorig:" + side + "Arm"] for side in SIDE
    ]
    line = rig.matrix_world.to_3x3() @ (left.head_local - right.head_local)
    assert abs(line.normalized().x) > SIDE_ALIGNMENT
    skins = [
        Skin(o)
        for o in scene.objects
        if o.type == motion.MESH and o.vertex_groups
    ]
    assert len(skins) == LOD_COUNT
    metrics = (
        read(ROOT / "foot-measurements.json")[BATCH]
        if GAME
        else read(LIBRARY.parent / "retarget-report.json")
    )
    expected = {k for k in metrics if k.startswith("door_")}
    clips = {}
    for action in bpy.data.actions:
        name = action.name.rsplit("|", 1)[-1]
        if name in expected:
            clips[name] = sample_action(scene, rig, skins, action)
            assert clips[name]["frames"] == metrics[name]["frames"]
    assert set(clips) == expected
    (door,) = read(ROOM)["doors"]
    labels = [
        e.get("semanticLabelMETA", "")
        for e in read(ANCHORS)["spatialEntities"]
    ]
    nav = re.search(
        r'"navigation"\s*:\s*\{.*?"height"\s*:\s*([0-9.]+)',
        SETTINGS.read_text(),
        re.DOTALL,
    )
    assert nav
    result = {
        "batch": BATCH,
        "scale": scale(),
        "blender": bpy.app.version_string,
        "hashes": {
            p.name: sha(p)
            for p in (SOURCE, PREFAB, ROOM, ANCHORS, SETTINGS, Path(__file__))
        },
        "door": {
            "width_mm": door["dimensions"][0] * 1000,
            "height_mm": door["dimensions"][1] * 1000,
            "open": door["category"]["door"]["isOpen"],
            "mruk_doors": sum(motion.DOOR in label for label in labels),
        },
        "navigation_height_mm": 1000 * float(nav[1]),
        "subdivisions": SUBDIVISIONS,
        "meshes": [s.obj.name for s in skins],
        "columns": [
            "head_above_lowest_foot",
            "body_above_lowest_foot",
            "full_x_span",
        ],
        "clips": clips,
    }
    (ROOT / f"door-{BATCH}.json").write_text(
        json.dumps(result, ensure_ascii=False) + "\n", encoding="utf-8"
    )


if __name__ == "__main__":
    main()
