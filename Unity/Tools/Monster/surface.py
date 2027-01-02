"""Bake the monster's paint, fine relief and eye gloss onto its existing UVs.

Run with Blender in background mode. Arguments after -- are the reference
FBX, its original base color, and a staging directory for the three atlases.
"""

import struct
import sys
import tomllib
import zlib
from itertools import pairwise
from pathlib import Path

import bpy
import numpy as np


def smooth(low, high, value):
    t = np.clip((value - low) / (high - low), 0, 1)
    return t * t * (3 - 2 * t)


def uv_positions(body, width, size):
    mesh = body.data
    mesh.calc_loop_triangles()
    posed = body.evaluated_get(bpy.context.evaluated_depsgraph_get())
    coords = np.array([posed.matrix_world @ v.co for v in posed.data.vertices])
    atlas = np.zeros((size, width, 3), dtype=np.float32)
    mask = np.zeros((size, width), dtype=bool)
    uv = np.empty(len(mesh.loops) * 2, dtype=np.float32)
    mesh.uv_layers.active.data.foreach_get("uv", uv)
    uv = uv.reshape((-1, 2)) * [width, size] - 0.5

    for tri in mesh.loop_triangles:
        a, b, c = uv[list(tri.loops)]
        s, t = b - a, c - a
        det = s[0] * t[1] - s[1] * t[0]
        if abs(det) < 1e-8:
            continue
        low = np.maximum(0, np.floor(np.min([a, b, c], axis=0))).astype(int)
        high = np.minimum(
            [width, size], np.ceil(np.max([a, b, c], axis=0)) + 1
        ).astype(int)
        y, x = np.mgrid[low[1] : high[1], low[0] : high[0]]
        dx, dy = x - a[0], y - a[1]
        p = (dx * t[1] - dy * t[0]) / det
        q = (s[0] * dy - s[1] * dx) / det
        interior = (p >= 0) & (q >= 0) & (p + q <= 1)
        row, col = y[interior], x[interior]
        aa, bb, cc = coords[list(tri.vertices)]
        atlas[row, col] = (
            aa + p[interior, None] * (bb - aa) + q[interior, None] * (cc - aa)
        )
        mask[row, col] = True

    return atlas, mask


def noise(position, frequency):
    grid = position * frequency
    origin = np.floor(grid)
    frac = smooth(0, 1, grid - origin)
    value = np.zeros(len(position))
    coefficients = np.array([197.323, 269.113, 127.211])
    for corner in np.ndindex(2, 2, 2):
        weight = np.prod(np.where(corner, frac, 1 - frac), axis=1)
        key = (origin + corner) @ coefficients
        value += weight * np.mod(np.sin(key) * 43758.5453, 1)
    return value


def trail_distance(planar, points):
    distance = np.full(len(planar), np.inf)
    for a, b in pairwise(points):
        segment = np.subtract(b, a)
        from_a = planar - a
        along = np.clip((from_a @ segment) / (segment @ segment), 0, 1)
        distance = np.minimum(
            distance, np.linalg.norm(from_a - along[:, None] * segment, axis=1)
        )
    return distance


def paint(original, position, palette):
    x, y, z = position.T
    grain = noise(position, 970)
    specks = noise(position, 310)
    patches = noise(position, 23)
    crease = np.mean(original, axis=1)
    color = (
        np.array(palette["skin"])
        * (
            0.67
            + 0.36 * crease
            + 0.12 * (patches - 0.5)
            + 0.12 * (specks - 0.5)
            + 0.08 * (grain - 0.5)
        )[:, None]
    )
    feet = 1 - smooth(0.06, 0.19, z)
    fingers = smooth(0.085, 0.135, abs(x)) * (1 - smooth(0.32, 0.47, z))
    dirt = np.clip((patches + 0.35 * specks - 0.57) * 1.25, 0, 0.55)
    dirt = np.minimum(0.87, dirt + feet * 0.35 + fingers * 0.29)
    color += (palette["grime"] - color) * dirt[:, None]
    height = 0.18 * grain + 0.24 * specks + 0.14 * crease
    smoothness = 0.27 - 0.13 * dirt + 0.08 * (1 - specks)
    front = 1 - smooth(-0.06, -0.024, y)
    planar = position[:, (0, 2)]

    for scar in palette["scars"]:
        shape = trail_distance(planar, scar["points"]) / scar["width"]
        shape += (specks - 0.5) * 0.32
        surround = (1 - smooth(0.45, 2.7, shape)) * front * 0.55
        ridge = (1 - smooth(0.14, 1.05, shape)) * front
        color += (palette["scar_shadow"] - color) * surround[:, None]
        color += (palette["scar"] - color) * (ridge * 0.78)[:, None]
        height += ridge * 0.67

    for eye in palette["eyes"]:
        eye_x, eye_z = ((planar - eye) / [0.0084, 0.0040]).T
        shadow = (1 - smooth(0.7, 1.75, np.hypot(eye_x, eye_z))) * front * 0.80
        color += ([0.18, 0.125, 0.107] - color) * shadow[:, None]

    return color, height, smoothness


def paint_detail_strip(atlas, settings):
    size = settings["size"]
    width = settings["detail_texels"]
    strip = atlas[:, -width:]
    yy, xx = np.mgrid[0:size, 0:width]
    x = (xx + 0.5 - width / 2) / (width * 0.38)
    y = (yy + 0.5 - size * 0.72) / (width * 0.38)
    radius = np.hypot(x, y)
    iris = 1 - smooth(0.46, 0.52, radius)
    pupil = 1 - smooth(0.20, 0.24, radius)
    angle = np.arctan2(y, x)
    flecks = 0.94 + 0.11 * np.sin(angle * 31 + 9 * radius) * np.cos(radius * 28)
    strip[:, :, :3] = [0.52, 0.47, 0.39]
    strip[:, :, :3] += (
        np.array(settings["eye_iris"]) * flecks[:, :, None] - strip[:, :, :3]
    ) * iris[:, :, None]
    strip[:, :, :3] += ([0.055, 0.044, 0.038] - strip[:, :, :3]) * pupil[
        :, :, None
    ]
    strip[:, :, 4] = 0.74

    scar = (yy >= size * 0.13) & (yy <= size * 0.41)
    center = (1 - smooth(0.04, 0.56, abs(x))) * scar
    tone = np.array(settings["scar_shadow"])
    raised = tone + (np.array(settings["scar"]) - tone) * center[:, :, None]
    strip[scar, :3] = raised[scar]
    strip[scar, 3] = 0.2 * center[scar]
    strip[scar, 4] = 0.32


def pad(atlas, valid, rounds):
    for _ in range(rounds):
        previous = valid.copy()
        for axis in (0, 1):
            for offset in (-1, 1):
                candidate = np.roll(previous, offset, axis=axis)
                edge = [slice(None), slice(None)]
                edge[axis] = 0 if offset == 1 else -1
                candidate[tuple(edge)] = False
                selected = ~valid & candidate
                atlas[selected] = np.roll(atlas, offset, axis=axis)[selected]
                valid |= selected


def png(path, pixels):
    height, width, _ = pixels.shape
    raw = np.rint(np.clip(pixels[::-1], 0, 1) * 255).astype(np.uint8)

    def chunk(tag, data):
        return (
            struct.pack(">I", len(data))
            + tag
            + data
            + struct.pack(">I", zlib.crc32(tag + data))
        )

    rows = b"".join(b"\0" + row.tobytes() for row in raw)
    path.write_bytes(
        b"\x89PNG\r\n\x1a\n"
        + chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0))
        + chunk(b"IDAT", zlib.compress(rows, 6))
        + chunk(b"IEND", b"")
    )


def bake(fbx, source, output, settings):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(fbx))
    body = next(
        obj for obj in bpy.context.scene.objects if obj.name.endswith("_LOD0")
    )
    for obj in bpy.context.scene.objects:
        obj.animation_data_clear()
    bpy.context.view_layer.update()
    size = settings["size"]
    width = size - settings["detail_texels"]
    model, mask = uv_positions(body, width, size)
    image = bpy.data.images.load(str(source))
    image.colorspace_settings.name = "Non-Color"
    image.scale(width, size)
    original = np.empty(size * width * 4, dtype=np.float32)
    image.pixels.foreach_get(original)
    atlas = np.zeros((size, width, 5), dtype=np.float32)
    painted, relief, gloss = paint(
        original.reshape((size, width, 4))[mask, :3], model[mask], settings
    )
    atlas[mask] = np.column_stack((painted, relief, gloss))
    pad(atlas, mask.copy(), settings["padding"])
    atlas = np.pad(atlas, ((0, 0), (0, size - width), (0, 0)))
    paint_detail_strip(atlas, settings)

    output.mkdir(parents=True, exist_ok=True)
    rgba = np.ones((size, size, 4), dtype=np.float32)
    rgba[:, :, :3] = atlas[:, :, :3]
    png(output / "MonsterSkin.png", rgba)
    rgba[:, :, :3] = 0
    rgba[:, :, 3] = atlas[:, :, 4]
    png(output / "MonsterSurface.png", rgba)
    dy, dx = np.gradient(atlas[:, :, 3])
    normal = np.stack((-dx, -dy, np.full_like(dx, 0.55)), axis=2)
    rgba[:, :, :3] = (
        normal / np.linalg.norm(normal, axis=2)[:, :, None] * 0.5 + 0.5
    )
    rgba[:, :, 3] = 1
    png(output / "MonsterNormal.png", rgba)
    print(f"Painted {np.count_nonzero(mask):,} UV texels in a {size}² atlas")


if __name__ == "__main__":
    arguments = sys.argv[sys.argv.index("--") + 1 :]
    options = tomllib.loads(
        Path(__file__).with_name("appearance.toml").read_text()
    )
    bake(*(Path(arg).resolve() for arg in arguments), options["atlas"])
