"""Export the rig and its animations to one mobile FBX.

Pass the source and output folders to Blender in background mode.
An optional third argument specifies the texture output folder. The source GLBs
are left untouched.
"""

from __future__ import annotations

import copy
import json
import struct
import sys
import tempfile
import zlib
from pathlib import Path

import bpy
import numpy as np

from src.utils import animation as motion


def read_glb(path: Path) -> tuple[dict, bytes]:
    """Split a binary glTF into its JSON and buffer chunks."""
    raw = path.read_bytes()
    json_size = struct.unpack_from("<I", raw, 12)[0]
    return json.loads(raw[20 : 20 + json_size]), raw[28 + json_size :]


def write_glb(path: Path, document: dict, buffer: bytes | bytearray) -> None:
    """Align both chunks before computing the GLB header."""
    document["buffers"][0]["byteLength"] = len(buffer)
    encoded = json.dumps(document, separators=(",", ":")).encode()
    encoded += b" " * (-len(encoded) % 4)
    buffer += b"\x00" * (-len(buffer) % 4)
    header = struct.pack("<4sII", b"glTF", 2, 28 + len(encoded) + len(buffer))
    path.write_bytes(
        header
        + struct.pack("<I4s", len(encoded), b"JSON")
        + encoded
        + struct.pack("<I4s", len(buffer), b"BIN\x00")
        + buffer
    )


def merge_animations(folder: Path, target: Path) -> tuple[dict, bytes]:
    """Map every animation to the common node and buffer layout."""
    document, initial = read_glb(folder / "idle.glb")
    buffer = bytearray(initial)
    nodes = [node.get("name") for node in document["nodes"]]
    for path in sorted(folder.glob("*.glb")):
        if path.stem == motion.IDLE:
            continue
        source, binary = read_glb(path)
        if [node.get("name") for node in source["nodes"]] != nodes:
            raise ValueError(f"Incompatible rig in {path.name}")
        remapped = {}
        for animation in copy.deepcopy(source["animations"]):
            for sampler in animation["samplers"]:
                for key in ("input", "output"):
                    index = sampler[key]
                    if index not in remapped:
                        accessor = copy.deepcopy(source["accessors"][index])
                        view = copy.deepcopy(
                            source["bufferViews"][accessor["bufferView"]]
                        )
                        offset = view.get("byteOffset", 0)
                        buffer += b"\x00" * (-len(buffer) % 4)
                        view["byteOffset"] = len(buffer)
                        buffer.extend(
                            binary[offset : offset + view["byteLength"]]
                        )
                        accessor["bufferView"] = len(document["bufferViews"])
                        document["bufferViews"].append(view)
                        remapped[index] = len(document["accessors"])
                        document["accessors"].append(accessor)
                    sampler[key] = remapped[index]
            document["animations"].append(animation)
    write_glb(target, document, buffer)
    return document, initial


def extract_image(
    document: dict, binary: bytes, index: int, path: Path
) -> None:
    """Save a texture embedded in the binary buffer."""
    view = document["bufferViews"][document["images"][index]["bufferView"]]
    start = view.get("byteOffset", 0)
    path.write_bytes(binary[start : start + view["byteLength"]])


def write_rgba_png(path: Path, pixels: np.ndarray) -> None:
    """Encode the texture rows with an explicit alpha channel."""
    height, width, _ = pixels.shape

    def chunk(tag: bytes, data: bytes) -> bytes:
        """Prefix a PNG chunk with its length and add the checksum."""
        return (
            struct.pack(">I", len(data))
            + tag
            + data
            + struct.pack(">I", zlib.crc32(tag + data))
        )

    rows = b"".join(b"\x00" + row.tobytes() for row in pixels)
    path.write_bytes(
        b"\x89PNG\r\n\x1a\n"
        + chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0))
        + chunk(b"IDAT", zlib.compress(rows, 6))
        + chunk(b"IEND", b"")
    )


def decimate(mesh: bpy.types.Object, name: str, triangles: int) -> None:
    """Reduce a mesh to the requested triangle budget."""
    mesh.name = name
    bpy.context.view_layer.objects.active = mesh
    mesh.select_set(True)
    mesh.data.calc_loop_triangles()
    modifier = mesh.modifiers.new("Mobile geometry", "DECIMATE")
    modifier.ratio = min(1.0, triangles / len(mesh.data.loop_triangles))
    while list(mesh.modifiers).index(modifier) > 0:
        bpy.ops.object.modifier_move_up(modifier=modifier.name)
    bpy.ops.object.modifier_apply(modifier=modifier.name)
    mesh.data.calc_loop_triangles()
    print(f"[MonsterExport] {name}: {len(mesh.data.loop_triangles)} triangles")


def export(
    source: Path, output: Path, texture_output: Path | None = None
) -> None:
    """Write the gameplay rig, mesh levels and textures."""
    output.mkdir(parents=True, exist_ok=True)
    texture_output = output if texture_output is None else texture_output
    texture_output.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory() as temp_dir:
        temp = Path(temp_dir)
        combined = temp / "monster.glb"
        document, binary = merge_animations(source, combined)
        extract_image(
            document, binary, 0, texture_output / "Monster_BaseColor.png"
        )
        packed = temp / "metallic_roughness.png"
        extract_image(document, binary, 1, packed)
        bpy.ops.wm.read_factory_settings(use_empty=True)
        image = bpy.data.images.load(str(packed))
        image.colorspace_settings.name = "Non-Color"
        width, height = image.size
        values = np.empty(width * height * 4, dtype=np.float32)
        image.pixels.foreach_get(values)
        values = values.reshape((height, width, 4))[::-1]
        mask = np.empty_like(values)
        mask[:, :, :3] = values[:, :, 2:3]
        mask[:, :, 3] = 1.0 - values[:, :, 1]
        write_rgba_png(
            texture_output / "Monster_MetallicSmoothness.png",
            np.rint(np.clip(mask, 0, 1) * 255).astype(np.uint8),
        )
        bpy.data.images.remove(image)
        bpy.ops.import_scene.gltf(filepath=str(combined))
        armature = next(
            obj
            for obj in bpy.context.scene.objects
            if obj.type == motion.ARMATURE
        )
        body = next(
            obj for obj in bpy.context.scene.objects if obj.type == motion.MESH
        )
        far = body.copy()
        far.data = body.data.copy()
        bpy.context.collection.objects.link(far)
        decimate(body, "Monster_Body_LOD0", 48_000)
        decimate(far, "Monster_Body_LOD1", 16_000)
        print(
            "[MonsterExport] rig",
            armature.name,
            len(armature.data.bones),
            "bones",
        )
        print(
            "[MonsterExport] actions",
            [(a.name, tuple(a.frame_range)) for a in bpy.data.actions],
        )
        for obj in list(bpy.context.scene.objects):
            if obj.type == motion.EMPTY and not obj.children:
                bpy.data.objects.remove(obj, do_unlink=True)
        bpy.ops.object.select_all(action="SELECT")
        bpy.ops.export_scene.fbx(
            filepath=str(output / "Monster.fbx"),
            use_selection=True,
            object_types={"ARMATURE", "MESH", "EMPTY"},
            add_leaf_bones=False,
            bake_anim=True,
            bake_anim_use_all_actions=True,
            bake_anim_use_nla_strips=False,
            bake_anim_step=1.0,
            bake_anim_simplify_factor=0.5,
            apply_scale_options="FBX_SCALE_UNITS",
            path_mode="STRIP",
            embed_textures=False,
        )


if __name__ == "__main__":
    paths = [
        Path(argument).resolve()
        for argument in sys.argv[sys.argv.index("--") + 1 :]
    ]
    export(*paths)
