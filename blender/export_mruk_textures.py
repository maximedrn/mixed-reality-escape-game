"""Project the materials and relief of room.blend onto textures for MRUK surfaces."""

import argparse
import struct
import sys
import zlib
from pathlib import Path

import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree


UP = Vector((0, 0, 1))
EAST = Vector((0.7767103, 0.6298580, 0)).normalized()
NORTH = UP.cross(EAST)
STONE_PATCH_METERS = 2.4


def bounds_center(obj):
    return sum((obj.matrix_world @ Vector(corner) for corner in obj.bound_box), Vector()) / 8


def display_component(linear):
    linear = max(0, min(linear, 1))
    srgb = 12.92 * linear if linear <= 0.0031308 else 1.055 * linear ** (1 / 2.4) - 0.055
    return round(srgb * 255)


def base_color(material):
    shader = next(node for node in material.node_tree.nodes if node.type == "BSDF_PRINCIPLED")
    return shader.inputs["Base Color"].default_value[:3]


def project(path, objects, center, horizontal, vertical, width, height, resolution, mortar):
    normal = horizontal.cross(vertical).normalized()
    light = (normal + 0.35 * vertical - 0.25 * horizontal).normalized()
    depsgraph = bpy.context.evaluated_depsgraph_get()
    surfaces = []
    for obj in objects:
        evaluated = obj.evaluated_get(depsgraph)
        inverse = evaluated.matrix_world.inverted()
        surfaces.append((
            BVHTree.FromObject(obj, depsgraph),
            inverse,
            inverse.to_3x3() @ -normal,
            inverse.to_3x3().transposed(),
            [base_color(slot.material) for slot in evaluated.material_slots],
            [face.material_index for face in evaluated.data.polygons],
        ))

    pixels = bytearray()
    columns, rows = resolution
    for y in range(rows):
        row_center = center + normal * 12 + vertical * (0.5 - (y + 0.5) / rows) * height
        pixels.append(0)
        for x in range(columns):
            origin = row_center + horizontal * ((x + 0.5) / columns - 0.5) * width
            nearest = float("inf")
            color = mortar
            for tree, inverse, direction, normal_matrix, colors, faces in surfaces:
                hit, face_normal, face_index, distance = tree.ray_cast(inverse @ origin, direction)
                if hit is None or distance >= nearest:
                    continue
                nearest = distance
                facing = abs((normal_matrix @ face_normal).normalized().dot(light))
                shade = 0.64 + 0.36 * facing
                color = tuple(component * shade for component in colors[faces[face_index]])
            pixels.extend(display_component(component) for component in color)

    def png_chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))

    header = struct.pack(">IIBBBBB", columns, rows, 8, 2, 0, 0, 0)
    path.write_bytes(
        b"\x89PNG\r\n\x1a\n" + png_chunk(b"IHDR", header)
        + png_chunk(b"sRGB", b"\0") + png_chunk(b"IDAT", zlib.compress(pixels))
        + png_chunk(b"IEND", b"")
    )
    print(f"Projected {path.name} from {', '.join(obj.name for obj in objects)}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True)
    output = parser.parse_args(sys.argv[sys.argv.index("--") + 1:]).output
    output.mkdir(parents=True, exist_ok=True)
    objects = bpy.data.objects
    floor = bounds_center(objects["Floor_Original"])
    mortar = base_color(bpy.data.materials["Mortar_Irregular_Deep_Blue"])
    wall = objects["Wall_Stone_E"]
    wall_center = bounds_center(wall)
    wall_center.z = floor.z + 1.4
    stone_patches = (
        ("Wall", [wall], wall_center, -NORTH, UP),
        ("Floor", [objects[name] for name in (
            "Floor_Large_Irregular_Flagstones", "Floor_Shallow_Stone_Wear", "Floor_Dark_Stone_Joints",
        )], floor + 2.25 * EAST - 2.35 * NORTH, EAST, NORTH),
        ("Ceiling", [objects[name] for name in (
            "Ceiling_Stone", "Ceiling_Stone_Gap_Patches", "Vault_Ceiling",
            "Vault_Rib_Diagonal_A", "Vault_Rib_Diagonal_B",
        )], floor + UP * 3, EAST, -NORTH),
    )
    for name, sources, center, horizontal, vertical in stone_patches:
        project(output / (name + ".png"), sources, center, horizontal, vertical,
                STONE_PATCH_METERS, STONE_PATCH_METERS, (768, 768), mortar)

    door = objects["Door_1"]
    horizontal = NORTH
    corners = [door.matrix_world @ Vector(corner) for corner in door.bound_box]
    points = [door.matrix_world @ vertex.co for vertex in door.data.vertices]
    left = min(point.dot(horizontal) for point in points)
    right = max(point.dot(horizontal) for point in points)
    center = sum(corners, Vector()) / len(corners)
    center += horizontal * ((left + right) / 2 - center.dot(horizontal))
    height = max(point.z for point in corners) - min(point.z for point in corners)
    project(output / "Door.png", [door], center, horizontal, UP, right - left, height,
            (384, 960), base_color(bpy.data.materials["Door_Wood_Dark_Walnut"]))


if __name__ == "__main__":
    main()
