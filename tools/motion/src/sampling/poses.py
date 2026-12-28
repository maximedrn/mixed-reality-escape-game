"""Extract evaluated joint poses and the original high-detail skinned mesh."""

from __future__ import annotations

import hashlib
import json
import sys
from pathlib import Path

import bpy
import numpy as np

from src.utils import animation as motion

DEFORM_JOINTS: int = 52

RESULT = []
BONES = []
REST = None
CORNERS = None
SKIN = None
EPSILON = 0.0001


def read(path: Path) -> dict:
    """Load a rig or clip manifest."""
    return json.loads(path.read_text(encoding="utf-8"))


def digest(path: Path) -> str:
    """Identify the exact input used to evaluate a take."""
    with path.open("rb") as f:
        return hashlib.file_digest(f, "sha256").hexdigest()


def array(
    collection: bpy.types.bpy_prop_collection,
    field: str,
    dims: int,
    dtype: type = np.float32,
) -> np.ndarray:
    """Read a contiguous mesh attribute without a Python vertex loop."""
    result = np.empty((len(collection), dims), dtype=dtype)
    collection.foreach_get(field, result.ravel())
    return result


def mesh_data(obj: bpy.types.Object, output: Path) -> dict[str, list[int]]:
    """Deduplicate corners only where normal, UV and skin references agree."""
    global CORNERS, SKIN
    mesh = obj.data
    loops = array(mesh.loop_triangles, "loops", 3, np.int32).ravel()
    refs = array(mesh.loops, "vertex_index", 1, np.int32).ravel()
    uv = array(mesh.uv_layers.active.data, "uv", 2)
    normals = array(mesh.corner_normals, "vector", 3)
    attrs = np.column_stack([refs, uv, normals])
    _, unique, inverse = np.unique(
        attrs, axis=0, return_index=True, return_inverse=True
    )
    corners = refs[unique]
    CORNERS = corners
    triangles = inverse.reshape(-1)[loops].astype("<u4")
    weights = np.zeros((len(mesh.vertices), 12), dtype="<f4")
    joints = np.zeros_like(weights, dtype="u1")
    for v in mesh.vertices:
        for i, g in enumerate(v.groups):
            name = obj.vertex_groups[g.group].name
            joints[v.index, i] = BONES.index(name)
            weights[v.index, i] = g.weight
    sums = weights.sum(axis=1, keepdims=True)
    assert np.min(sums) > 0
    weights /= sums
    matrix = np.asarray(obj.matrix_world)
    pos = array(mesh.vertices, "co", 3) @ matrix[:3, :3].T + matrix[:3, 3]
    normal = normals[unique] @ np.linalg.inv(matrix[:3, :3])
    normal /= np.linalg.norm(normal, axis=1, keepdims=True)
    SKIN = (pos, weights, joints)
    info = {}
    with (output / "skin.bin").open("wb") as stream:
        for key, data in {
            "xyz": pos[corners].astype("<f4"),
            "normals": normal.astype("<f4"),
            "uv": uv[unique].astype("<f4"),
            "indices": triangles,
            "weights": weights[corners],
            "joints": joints[corners],
        }.items():
            info[key] = [stream.tell(), data.size]
            stream.write(data.tobytes())
    return info


def sample(rig: bpy.types.Object, action: bpy.types.Action) -> np.ndarray:
    """Keep local timing and sample every source frame exactly once."""
    scene = bpy.context.scene
    rig.animation_data.action = action
    rig.animation_data.action_slot = action.slots[0]
    bones = [rig.pose.bones[name] for name in BONES]
    start, end = map(round, action.frame_range)
    out = np.empty((end - start + 1, len(bones), 7), dtype="<f4")
    for i, frame in enumerate(range(start, end + 1)):
        scene.frame_set(frame)
        m = rig.matrix_world
        for j, bone in enumerate(bones):
            x = m @ bone.matrix
            r = x.to_quaternion()
            out[i, j] = (x[0][3], x[1][3], x[2][3], r.x, r.y, r.z, r.w)
    return out


def validate(rig: bpy.types.Object, obj: bpy.types.Object) -> float:
    """Check matrix skinning against Blender on the complete LOD0 mesh."""
    deform = np.array(
        [(rig.matrix_world @ rig.pose.bones[n].matrix) for n in BONES]
    ) @ np.linalg.inv(REST)
    pos, weights, ids = SKIN
    got = np.zeros_like(pos)
    for i in range(ids.shape[1]):
        active = weights[:, i] > 0
        m = deform[ids[active, i]]
        got[active] += weights[active, i, None] * (
            np.einsum("ijk,ik->ij", m[:, :3, :3], pos[active]) + m[:, :3, 3]
        )
    obj.hide_viewport = False
    obj.hide_set(False)
    skin = obj.evaluated_get(bpy.context.evaluated_depsgraph_get())
    m = np.asarray(skin.matrix_world)
    expected = array(skin.data.vertices, "co", 3) @ m[:3, :3].T + m[:3, 3]
    err = float(np.linalg.norm(expected - got, axis=1).max())
    print("SKIN", err, flush=True)
    obj.hide_viewport = True
    assert err < EPSILON
    return err


def load(path: Path, fps: int) -> bpy.types.Object:
    """Read a Blender library or import an FBX at its native rate."""
    if path.suffix == motion.BLENDER_SUFFIX:
        bpy.ops.wm.open_mainfile(filepath=str(path), load_ui=False)
    else:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.context.scene.render.fps = fps
        bpy.ops.import_scene.fbx(
            filepath=str(path), anim_offset=0, use_image_search=False
        )
    scene = bpy.context.scene
    rig = next(o for o in scene.objects if o.type == motion.ARMATURE)
    for obj in scene.objects:
        if obj.type == motion.MESH:
            obj.hide_viewport = True
    return rig


def open_source(
    manifest: dict, group: str, path: Path, fps: int, output: Path
) -> tuple[bpy.types.Object, bpy.types.Object | None, dict]:
    """Keep the original bind matrices and one skin for the entire library."""
    global REST
    rig = load(path, fps)
    scene = bpy.context.scene
    assert abs(scene.render.fps / scene.render.fps_base - fps) < EPSILON
    mesh = next(
        (
            o
            for o in scene.objects
            if o.type == motion.MESH and motion.LOD0 in o.name
        ),
        None,
    )
    if not BONES:
        BONES.extend(b.name for b in rig.data.bones if b.use_deform)
        assert len(BONES) == DEFORM_JOINTS
        manifest["bones"] = [n.split(":")[-1] for n in BONES]
        manifest["parents"] = [
            BONES.index(rig.data.bones[n].parent.name)
            if rig.data.bones[n].parent
            else -1
            for n in BONES
        ]
        manifest["skin"] = mesh_data(mesh, output)
    rest = np.array(
        [rig.matrix_world @ rig.data.bones[n].matrix_local for n in BONES]
    )
    if REST is None:
        REST = rest
        manifest["inverse"] = np.linalg.inv(REST).round(9).tolist()
    binderr = float(np.max(np.abs(REST - rest)))
    print(group, binderr, len(bpy.data.actions), flush=True)
    if group == motion.CAPTURES:
        assert binderr < EPSILON
    source = {"sha256": digest(path), "bind_error": binderr, "fps": fps}
    manifest["sources"][group] = source
    return rig, mesh, source


def main() -> None:
    """Compare final game clips with their directed Blender actions."""
    base, output = (Path(value).resolve() for value in sys.argv[-2:])
    props = base / "MonsterOpenings.fbx"
    output.mkdir(exist_ok=True, parents=True)
    sources = [
        ("captures", base / "MonsterContacts.blend", 48),
        ("performance", props.with_name("MonsterPerformance.fbx"), 24),
        ("attaques", props.with_name("MonsterAttacks.fbx"), 48),
        ("ouvertures", props, 48),
    ]
    manifest = {"sources": {}, "clips": RESULT}
    for group, path, fps in sources:
        rig, mesh, source = open_source(manifest, group, path, fps, output)
        for idx, a in enumerate(bpy.data.actions):
            key = a.name.rsplit("|", 1)[-1]
            data = sample(rig, a)
            if group == motion.PERFORMANCE and key in (
                "turn_left",
                "turn_right",
            ):
                # Reconstruct the navigation transform before comparing
                # the in-place Unity take against the world-space rig.
                data.tofile(output / f"local-{key}.bin")
                t = np.clip((np.linspace(0, 1, len(data)) - 0.08) / 0.84, 0, 1)
                yaw = (
                    (1 if key == motion.TURN_LEFT else -1)
                    * np.pi
                    / 2
                    * t
                    * t
                    * (3 - 2 * t)
                )
                c, s = np.cos(yaw)[:, None], np.sin(yaw)[:, None]
                x, y = data[:, :, 0].copy(), data[:, :, 1].copy()
                data[:, :, 0], data[:, :, 1] = c * x - s * y, s * x + c * y
                c, s = np.cos(yaw / 2)[:, None], np.sin(yaw / 2)[:, None]
                x, y, z, w = data[:, :, 3:].copy().transpose(2, 0, 1)
                data[:, :, 3], data[:, :, 4] = c * x - s * y, s * x + c * y
                data[:, :, 5], data[:, :, 6] = c * z + s * w, c * w - s * z
            if group != motion.CAPTURES:
                src = key
                if group in ("ouvertures", "attaques"):
                    kind = (
                        "openings" if group == motion.OPENINGS else "attacks"
                    )
                    src = read(base / f"{kind}.json")["actions"][key]["source"]
                ref = np.fromfile(
                    output / f"captures-{key}.bin", "<f4"
                ).reshape(-1, len(BONES), 7)[:: 48 // fps]
                assert ref.shape == data.shape, (key, ref.shape, data.shape)
                error = float(
                    np.max(
                        np.linalg.norm(ref[:, :, :3] - data[:, :, :3], axis=2)
                    )
                )
                angle = float(
                    np.max(
                        1 - abs((ref[:, :, 3:] * data[:, :, 3:]).sum(axis=2))
                    )
                )
                # The openings FBX has its own bind axes. Only accept its
                # poses if every frame matches the source in world space.
                assert max(error, angle) < EPSILON, (key, error, angle)
                source[key] = {
                    "reference": src,
                    "position_error_m": error,
                    "rotation_error": angle,
                }
            if idx == 0 and mesh:
                source["skin_error_m"] = validate(rig, mesh)
            frames = len(data)
            file = f"{group}-{key}.bin"
            data.tofile(output / file)
            if group == motion.CAPTURES:
                continue
            RESULT.append(
                {
                    "set": group,
                    "name": key,
                    "frames": frames,
                    "fps": fps,
                    "file": file,
                }
            )
            print(key, frames, flush=True)
    assert (
        len(RESULT) == motion.ACTION_COUNT
        and len({c["name"] for c in RESULT}) == motion.ACTION_COUNT
    )
    (output / "layout.json").write_text(json.dumps(manifest), encoding="utf-8")


if __name__ == "__main__":
    main()
