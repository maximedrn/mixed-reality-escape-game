"""Add bone-bound eye spheres and raised scar geometry to each visual LOD."""

import math
import sys
import tomllib
from collections import defaultdict
from itertools import pairwise
from pathlib import Path

import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree


class Surface:
    def __init__(self, mesh, rig):
        self.mesh = mesh
        self.world_to_mesh = mesh.matrix_world.inverted()
        posed = mesh.evaluated_get(bpy.context.evaluated_depsgraph_get())
        self.points = [posed.matrix_world @ v.co for v in posed.data.vertices]
        posed.data.calc_loop_triangles()
        self.triangles = [tuple(t.vertices) for t in posed.data.loop_triangles]
        self.tree = BVHTree.FromPolygons(
            self.points, self.triangles, all_triangles=True
        )
        self.pose = {
            group.index: (
                rig.matrix_world
                @ rig.pose.bones[group.name].matrix
                @ rig.data.bones[group.name].matrix_local.inverted()
                @ rig.matrix_world.inverted()
            )
            for group in mesh.vertex_groups
            if group.name in rig.pose.bones
        }

    def project(self, point):
        origin = Vector((point[0], -2.0, point[1]))
        hit, normal, face, _ = self.tree.ray_cast(origin, Vector((0, 1, 0)))
        if hit is None:
            return None
        triangle = self.triangles[face]
        a, b, c = [self.points[i] for i in triangle]
        v, w, p = b - a, c - a, hit - a
        vv, vw, ww = v.dot(v), v.dot(w), w.dot(w)
        det = vv * ww - vw * vw
        if abs(det) < 1e-19:
            return None
        s = (ww * p.dot(v) - vw * p.dot(w)) / det
        t = (vv * p.dot(w) - vw * p.dot(v)) / det
        weights = defaultdict(float)
        for i, weight in zip(triangle, (1 - s - t, s, t), strict=True):
            for group in self.mesh.data.vertices[i].groups:
                weights[group.group] += max(0, weight) * group.weight
        strongest = sorted(weights.items(), key=lambda item: -item[1])[:4]
        total = sum(weight for _, weight in strongest)
        if total <= 0:
            return None
        return (
            hit,
            normal,
            [(index, weight / total) for index, weight in strongest],
        )

    def bind(self, position, weights):
        terms = [self.pose[index] * weight for index, weight in weights]
        transform = terms[0]
        for term in terms[1:]:
            transform = transform + term
        return self.world_to_mesh @ transform.inverted() @ position


class Details:
    def __init__(self, surface, settings):
        self.surface = surface
        self.settings = settings
        atlas = settings["atlas"]
        self.strip = atlas["detail_texels"] / atlas["size"]
        self.center = 1 - self.strip / 2
        self.points, self.normals, self.weights = [], [], []
        self.uv, self.faces = [], []

    def add_vertex(self, position, direction, weights, uv):
        index = len(self.points)
        self.points.append(position)
        self.normals.append(direction)
        self.weights.append(weights)
        self.uv.append(uv)
        return index

    def add_face(self, indices):
        a, b, c = [self.points[i] for i in indices[:3]]
        outward = sum((self.normals[i] for i in indices), Vector((0, 0, 0)))
        if (b - a).cross(c - a).dot(outward) < 0:
            indices = tuple(reversed(indices))
        self.faces.append(indices)

    def eye(self, coordinate, sides, rings):
        sample = self.surface.project(coordinate)
        if not sample:
            raise ValueError(f"Missing eye socket at {coordinate}")
        hit, _, _ = sample
        config = self.settings["sculpt"]
        center = hit + Vector((0, config["eye_inset"], 0))
        head = self.surface.mesh.vertex_groups["mixamorig:Head"].index
        radius = config["eye_radius"]
        uv_radius = self.strip * 0.38

        def sphere(direction):
            direction = Vector(direction)
            position = center + Vector(
                (
                    radius * direction.x,
                    config["eye_depth"] * direction.y,
                    radius * direction.z,
                )
            )
            uv = (
                self.center + uv_radius * direction.x,
                0.72 + uv_radius * direction.z,
            )
            return self.add_vertex(position, direction, [(head, 1.0)], uv)

        north = sphere((0, 0, 1))
        south = sphere((0, 0, -1))
        circles = []
        for ring in range(1, rings):
            angle = math.pi * ring / rings
            circles.append(
                [
                    sphere(
                        (
                            math.sin(angle) * math.cos(math.tau * i / sides),
                            math.sin(angle) * math.sin(math.tau * i / sides),
                            math.cos(angle),
                        )
                    )
                    for i in range(sides)
                ]
            )
        for i in range(sides):
            j = (i + 1) % sides
            self.add_face((north, circles[0][i], circles[0][j]))
            for upper, lower in pairwise(circles):
                self.add_face((upper[i], lower[i], lower[j], upper[j]))
            self.add_face((south, circles[-1][j], circles[-1][i]))

    def scar(self, spec, across):
        config = self.settings["sculpt"]
        controls = [Vector(v) for v in spec["points"]]
        length = sum((b - a).length for a, b in pairwise(controls))
        samples = []
        traveled = 0.0
        for a, b in pairwise(controls):
            delta = b - a
            steps = max(2, math.ceil(delta.length / config["scar_spacing"]))
            side = Vector((-delta.y, delta.x)).normalized()
            for i in range(steps):
                t = i / steps
                samples.append(
                    (a.lerp(b, t), side, (traveled + t * delta.length) / length)
                )
            traveled += delta.length
        samples.append((controls[-1], samples[-1][1], 1.0))
        previous = None
        rows = 0
        for center, side, progress in samples:
            width = spec["width"]
            taper = 0.12 + 0.88 * min(1.0, progress * 7, (1 - progress) * 7)
            columns = [i / (across - 1) * 2 - 1 for i in range(across)]
            hits = [
                self.surface.project(
                    center + side * width * taper * lateral * 1.4
                )
                for lateral in columns
            ]
            if (
                not all(hits)
                or max((item[0] - hits[across // 2][0]).length for item in hits)
                > width * 4
            ):
                previous = None
                continue
            row = []
            for lateral, (hit, normal, weights) in zip(
                columns, hits, strict=True
            ):
                height = (1 - lateral * lateral) * config[
                    "scar_height_factor"
                ] - 0.16
                uv = (
                    self.center + self.strip * 0.31 * lateral,
                    0.17 + progress * 0.18,
                )
                raised = hit + normal * width * height * taper
                row.append(self.add_vertex(raised, normal, weights, uv))
            if previous is not None:
                for i in range(across - 1):
                    self.add_face(
                        (previous[i], row[i], row[i + 1], previous[i + 1])
                    )
                rows += 1
            previous = row
        if not rows:
            raise ValueError(
                f"Scar did not reach the creature: {spec['points']}"
            )

    def attach(self):
        body = self.surface.mesh
        source_uv = body.data.uv_layers.active
        for loop in source_uv.data:
            loop.uv.x *= 1 - self.strip
        data = bpy.data.meshes.new("Sculpted details")
        vertices = [
            self.surface.bind(p, w)
            for p, w in zip(self.points, self.weights, strict=True)
        ]
        data.from_pydata(vertices, [], self.faces, shade_flat=False)
        if body.data.materials:
            data.materials.append(body.data.materials[0])
        layer = data.uv_layers.new(name=source_uv.name)
        for loop in data.loops:
            layer.data[loop.index].uv = self.uv[loop.vertex_index]
        added = bpy.data.objects.new("Sculpted details", data)
        bpy.context.collection.objects.link(added)
        added.matrix_world = body.matrix_world.copy()
        groups = [
            added.vertex_groups.new(name=group.name)
            for group in body.vertex_groups
        ]
        for vertex, weights in enumerate(self.weights):
            for index, weight in weights:
                groups[index].add([vertex], weight, "REPLACE")
        bpy.ops.object.select_all(action="DESELECT")
        body.select_set(True)
        added.select_set(True)
        bpy.context.view_layer.objects.active = body
        bpy.ops.object.join()
        body.data.calc_loop_triangles()
        print(
            f"{body.name}: {len(body.data.loop_triangles):,} triangles with details"
        )


def export(source, output, settings):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(source))
    rig = next(
        obj for obj in bpy.context.scene.objects if obj.type == "ARMATURE"
    )
    bodies = sorted(
        [obj for obj in rig.children if obj.type == "MESH"],
        key=lambda obj: obj.name,
    )
    for obj in (rig, *bodies):
        obj.animation_data_clear()
    bpy.context.view_layer.update()

    for body, sides, rings, width_samples in zip(
        bodies, (16, 10), (10, 6), (5, 3), strict=True
    ):
        details = Details(Surface(body, rig), settings)
        for eye in settings["atlas"]["eyes"]:
            details.eye(eye, sides, rings)
        for scar in settings["atlas"]["scars"]:
            details.scar(scar, width_samples)
        details.attach()

    bpy.ops.object.select_all(action="DESELECT")
    for obj in (rig, *bodies):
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


if __name__ == "__main__":
    arguments = sys.argv[sys.argv.index("--") + 1 :]
    options = tomllib.loads(
        Path(__file__).with_name("appearance.toml").read_text()
    )
    export(*(Path(arg).resolve() for arg in arguments), options)
