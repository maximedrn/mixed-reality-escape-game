"""Count real hand/body triangle intersections on evaluated Blender skins."""

from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils.bvhtree import BVHTree

LABELS = ("Left", "Right")
MESH = "MESH"
ARMATURE = "ARMATURE"


def tree(points: np.ndarray, triangles: np.ndarray) -> BVHTree:
    """Build a compact tree only after the bounding-box rejection."""
    indices, remap = np.unique(triangles.ravel(), return_inverse=True)
    return BVHTree.FromPolygons(
        points[indices].tolist(),
        remap.reshape(-1, 3).tolist(),
        all_triangles=True,
    )


class Hand:
    """Partition triangles once by the dominant joint of each vertex."""

    def __init__(
        self, names: np.ndarray, triangles: np.ndarray, side: str
    ) -> None:
        """Exclude only the attached forearm from the test body."""
        hand = np.array([side + "Hand" in name for name in names])
        attached = np.array([side + "ForeArm" in name for name in names])
        selected = hand[triangles].any(axis=1)
        self.faces = triangles[selected]
        self.indices = np.unique(self.faces)
        self.body = triangles[~selected & ~attached[triangles].any(axis=1)]
        if not len(self.faces) or not len(self.body):
            raise ValueError(f"Missing hand/body groups: {side}")

    def check(self, points: np.ndarray) -> int:
        """Reject triangles entirely beyond one of the six hand box planes."""
        sample = points[self.indices]
        low, high = sample.min(axis=0), sample.max(axis=0)
        code = np.zeros(len(points), dtype=np.uint8)
        for axis, column in enumerate(points.T):
            code |= (column < low[axis]).astype(np.uint8) << (axis * 2)
            code |= (column > high[axis]).astype(np.uint8) << (axis * 2 + 1)
        a, b, c = self.body.T
        nearby = self.body[(code[a] & code[b] & code[c]) == 0]
        if not len(nearby):
            return 0
        return len(tree(points, self.faces).overlap(tree(points, nearby)))


class Skin:
    """Read the mesh after skinning and constraints, including fingertips."""

    def __init__(self, obj: bpy.types.Object) -> None:
        """Cache the bind-mesh topology and weight partitions."""
        self.obj = obj
        names = np.array(
            [
                obj.vertex_groups[
                    max(v.groups, key=lambda g: g.weight).group
                ].name
                if v.groups
                else ""
                for v in obj.data.vertices
            ]
        )
        triangles = np.empty((len(obj.data.loop_triangles), 3), dtype=np.int32)
        obj.data.loop_triangles.foreach_get("vertices", triangles.ravel())
        self.hands = [Hand(names, triangles, side) for side in LABELS]
        self.points = np.empty((len(names), 3), dtype=np.float32)

    def check(self, graph: bpy.types.Depsgraph) -> list[int]:
        """Return the number of intersecting face pairs for each hand."""
        self.obj.evaluated_get(graph).data.vertices.foreach_get(
            "co", self.points.ravel()
        )
        return [hand.check(self.points) for hand in self.hands]


def main() -> None:
    """Audit the currently loaded library and persist every failing frame."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("report", type=Path)
    parser.add_argument("--take", nargs="*")
    parser.add_argument("--stride", type=int, default=1)
    parser.add_argument("--halfway", action="store_true")
    parser.add_argument("--fbx", type=Path)
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1 :])
    if args.fbx:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(
            filepath=str(args.fbx.resolve()),
            anim_offset=0,
            use_image_search=False,
        )
    scene = bpy.context.scene
    rig = next(o for o in scene.objects if o.type == ARMATURE)
    skins = []
    for obj in scene.objects:
        if obj.type == MESH and obj.vertex_groups:
            obj.hide_viewport = False
            obj.hide_set(False)
            skins.append(Skin(obj))
    if len(skins) != len(LABELS):
        raise ValueError("Both detail levels are required")
    results = {}
    for action in bpy.data.actions:
        name = action.name.rsplit("|", 1)[-1]
        if args.take and name not in args.take:
            continue
        rig.animation_data.action = action
        rig.animation_data.action_slot = action.slots[0]
        start, end = map(round, action.frame_range)
        offset = 0.5 if args.halfway else 0.0
        frames = range(start, end + int(not args.halfway), args.stride)
        failures = {}
        for frame in frames:
            scene.frame_set(frame, subframe=offset)
            graph = bpy.context.evaluated_depsgraph_get()
            for skin in skins:
                pairs = skin.check(graph)
                if any(pairs):
                    failures.setdefault(frame + offset, {})[skin.obj.name] = (
                        pairs
                    )
        results[name] = {
            "subframe": offset,
            "frames": len(frames),
            "stride": args.stride,
            "skins": [skin.obj.name for skin in skins],
            "intersecting_frames": len(failures),
            "pairs_left_right": failures,
        }
        print("SKIN", action.name, len(frames), len(failures), flush=True)
        args.report.write_text(json.dumps(results, indent=2) + "\n")
    if any(v["intersecting_frames"] for v in results.values()):
        raise RuntimeError("Hand/body intersections detected")


if __name__ == "__main__":
    main()
