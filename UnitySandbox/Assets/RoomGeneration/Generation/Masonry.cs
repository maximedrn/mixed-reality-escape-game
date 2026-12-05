using System;
using System.Collections.Generic;
using UnityEngine;

namespace RoomGeneration
{
    internal static class Masonry
    {
        public static void Walls(RoomLayout room, WallSurface[] surfaces, int seed, List<GeneratedMeshData> output)
        {
            var random = new System.Random(unchecked(seed + Database.Generation.WallStream));
            var grid = new VoronoiGrid(room.Perimeter, Highest(surfaces),
                Database.Walls.StoneWidth, Database.Walls.StoneHeight, true, random);
            var meshes = new MeshBuilder[surfaces.Length];
            for (int i = 0; i < meshes.Length; i++) meshes[i] = new MeshBuilder();

            foreach (List<Vector3> cell in grid.Cells())
            {
                float relief = Database.Walls.Relief + Signed(random) * Database.Walls.ReliefVariation;
                Color color = Color.Lerp(Database.Materials.StoneShadow, Database.Materials.StoneWarm,
                    (float)random.NextDouble());
                foreach (StoneFace face in Stone(cell, Database.Walls.Joint, Database.Walls.Bevel, relief, color))
                {
                    Rect bounds = Polygon.Bounds(face.Points);
                    // Reuse the same stone at the end of the periodic strip, including its profile and color.
                    for (int wrap = -1; wrap <= 1; wrap++)
                    {
                        float shift = wrap * room.Perimeter;
                        if (bounds.xMax + shift < 0 || bounds.xMin + shift > room.Perimeter) continue;
                        for (int i = 0; i < surfaces.Length; i++)
                        {
                            RoomLayout.Wall wall = room.Walls[i];
                            float offset = shift - wall.Offset;
                            if (bounds.xMax + offset < 0 || bounds.xMin + offset > wall.Length) continue;
                            var local = new List<Vector3>(face.Points.Count);
                            foreach (Vector3 point in face.Points)
                                local.Add(point + Vector3.right * offset);

                            foreach (WallSurface.Panel panel in surfaces[i].Panels)
                            {
                                if (bounds.xMax + offset < panel.Bounds.xMin ||
                                    bounds.xMin + offset > panel.Bounds.xMax ||
                                    bounds.yMax < panel.Bounds.yMin || bounds.yMin > panel.Bounds.yMax)
                                    continue;
                                // Clip each relief face against solid panels, including the edges of every aperture.
                                List<Vector3> part = Polygon.Intersect(local, panel.Points);
                                meshes[i].Face(part, wall.Miter, face.Color, wall.Reverse);
                                if (face.IsFace && part.Count >= 3 && wall.Openings.Count > 0)
                                    CloseOpeningCuts(meshes[i], wall, part, face.Color);
                            }
                        }
                    }
                }
            }

            for (int i = 0; i < meshes.Length; i++)
                meshes[i].AddTo(output, "Walls/Masonry", $"Wall {i + 1}");
        }

        private static void CloseOpeningCuts(MeshBuilder mesh, RoomLayout.Wall wall, List<Vector3> face, Color color)
        {
            for (int i = 0; i < face.Count; i++)
            {
                Vector3 a = face[i];
                Vector3 b = face[(i + 1) % face.Count];
                Vector2 normal = -Polygon.LeftNormal(a, b);
                Vector2 midpoint = (a + b) * 0.5f;
                Vector2 across = normal * Database.Geometry.RoomTolerance;
                bool outsideOpen = false;
                bool insideOpen = false;
                foreach (Rect opening in wall.Openings)
                {
                    outsideOpen |= opening.Contains(midpoint + across);
                    insideOpen |= opening.Contains(midpoint - across);
                }
                if (!outsideOpen || insideOpen) continue;
                // The cut exposes the depth of the existing stone along the actual aperture edge.
                List<Vector3> cap = new() { AtDepth(a, 0), AtDepth(b, 0), b, a };
                mesh.Face(cap, wall.Miter, color, wall.Reverse);
            }
        }

        private static float Highest(WallSurface[] surfaces)
        {
            float height = 0;
            foreach (WallSurface surface in surfaces)
                foreach (WallSurface.Panel panel in surface.Panels)
                    height = Mathf.Max(height, panel.Bounds.yMax);
            return Mathf.Max(height, Database.Geometry.RoomTolerance);
        }

        public static void Ceiling(RoomLayout room, Vault vault, int seed, float stoneSize, List<GeneratedMeshData> output)
        {
            var random = new System.Random(unchecked(seed + Database.Generation.CeilingStream));
            var grid = new VoronoiGrid(room.Width, room.Length, stoneSize, stoneSize, false, random);
            float step = Mathf.Min(grid.StepX, grid.StepY);
            float joint = step * Database.Ceiling.JointFraction;
            float bevel = step * Database.Ceiling.BevelFraction;
            float maxRelief = Mathf.Min(Database.Ceiling.Relief, step * Database.Ceiling.ReliefFraction);
            var mesh = new MeshBuilder();
            foreach (List<Vector3> cell in grid.Cells())
            {
                float relief = maxRelief * Mathf.Lerp(Database.Ceiling.MinimumReliefFraction, 1f, (float)random.NextDouble());
                float shade = Mathf.Lerp(Database.Ceiling.MinimumColor, Database.Ceiling.MaximumColor, (float)random.NextDouble());
                Color stone = Tint(Database.Materials.VaultStone, shade);
                List<StoneFace> faces = Stone(cell, joint, bevel, relief, stone);
                if (faces.Count == 0) continue;
                vault.VisitTriangles(Polygon.Bounds(cell), Project);

                void Project(Vault.VaultTriangle triangle)
                {
                    List<Vector3> boundary = triangle.Boundary();
                    // Clip every region to the triangle so the stone bends at vault creases.
                    foreach (StoneFace face in faces)
                    {
                        List<Vector3> part = Polygon.Intersect(face.Points, boundary);
                        mesh.Face(part, p => vault.Project(p, triangle), face.Color, vault.Reverse);
                    }
                }
            }
            mesh.AddTo(output, "Ceiling", "Masonry");
        }

        private static List<StoneFace> Stone(List<Vector3> cell, float joint, float bevel, float relief, Color color)
        {
            var result = new List<StoneFace>();
            // Intersect offset edge half-planes for a joint of constant metric width.
            List<Vector3> outer = cell;
            for (int i = 0; i < cell.Count && outer.Count >= 3; i++)
            {
                Vector2 normal = -Polygon.LeftNormal(cell[i], cell[(i + 1) % cell.Count]);
                outer = Polygon.Clip(outer, normal, Vector2.Dot(cell[i], normal) - joint * 0.5f);
            }
            if (Polygon.Area(outer) <= Database.Geometry.Epsilon * Database.Geometry.Epsilon) return result;

            var normals = new Vector2[outer.Count];
            var limits = new float[outer.Count];
            Vector3 center = Vector3.zero;
            foreach (Vector3 point in outer) center += point;
            center /= outer.Count;
            for (int i = 0; i < outer.Count; i++)
            {
                normals[i] = Polygon.LeftNormal(outer[i], outer[(i + 1) % outer.Count]);
                limits[i] = Vector2.Dot(outer[i], normals[i]);
                bevel = Mathf.Min(bevel, (Vector2.Dot(center, normals[i]) - limits[i]) * Database.Masonry.BevelWidthLimit);
            }
            if (bevel <= Database.Geometry.Epsilon) return result;

            List<Vector3> front = outer;
            float shoulder = relief * (1f - Database.Masonry.BevelReliefFraction);
            Color bevelColor = Tint(color, Database.Masonry.BevelColor);
            for (int i = 0; i < outer.Count; i++)
            {
                Vector3 a = outer[i];
                Vector3 b = outer[(i + 1) % outer.Count];
                result.Add(new StoneFace(new List<Vector3>
                    { a, b, AtDepth(b, shoulder), AtDepth(a, shoulder) }, color, false));
                front = Polygon.Clip(front, -normals[i], -limits[i] - bevel);

                // Each chamfer owns the points closest to its edge. This also handles disappearing inset edges.
                List<Vector3> band = Polygon.Clip(outer, normals[i], limits[i] + bevel);
                for (int j = 0; j < outer.Count && band.Count >= 3; j++)
                {
                    if (i == j) continue;
                    Vector2 difference = normals[i] - normals[j];
                    float length = difference.magnitude;
                    if (length <= Database.Geometry.Epsilon)
                    {
                        if (limits[j] > limits[i] || (limits[i] == limits[j] && j < i)) band.Clear();
                        continue;
                    }
                    band = Polygon.Clip(band, difference / length, (limits[i] - limits[j]) / length);
                }
                for (int j = 0; j < band.Count; j++)
                {
                    float distance = Vector2.Dot(band[j], normals[i]) - limits[i];
                    band[j] = AtDepth(band[j], Mathf.Lerp(shoulder, relief, distance / bevel));
                }
                if (band.Count >= 3) result.Add(new StoneFace(band, bevelColor));
            }
            for (int i = 0; i < front.Count; i++) front[i] = AtDepth(front[i], relief);
            if (front.Count >= 3) result.Add(new StoneFace(front, color));
            return result;
        }

        private static Vector3 AtDepth(Vector3 p, float depth) => new(p.x, p.y, depth);
        private static float Signed(System.Random random) => (float)random.NextDouble() * 2f - 1f;
        private static Color Tint(Color c, float f) => new(c.r * f, c.g * f, c.b * f, c.a);
        private readonly struct StoneFace
        {
            public readonly List<Vector3> Points;
            public readonly Color Color;
            public readonly bool IsFace;
            public StoneFace(List<Vector3> points, Color color, bool isFace = true)
            {
                Points = points;
                Color = color;
                IsFace = isFace;
            }
        }
    }

    internal sealed class VoronoiGrid
    {
        private readonly Vector2[,] sites;
        private readonly int columns;
        private readonly int rows;
        private readonly bool periodic;
        private const int Guard = Database.Masonry.Guard;
        public readonly float StepX;
        public readonly float StepY;

        public VoronoiGrid(float width, float height, float stoneWidth, float stoneHeight,
            bool periodic, System.Random random)
        {
            if (!(stoneWidth > Database.Geometry.Epsilon && stoneHeight > Database.Geometry.Epsilon) ||
                !float.IsFinite(stoneWidth) || !float.IsFinite(stoneHeight))
                throw new ArgumentOutOfRangeException(nameof(stoneWidth), "Stone sizes must be finite and positive.");
            columns = Mathf.Max(1, Mathf.RoundToInt(width / stoneWidth));
            rows = Mathf.Max(1, Mathf.RoundToInt(height / stoneHeight));
            if ((long)(columns + 2 * Guard) * (rows + 2 * Guard) > Database.Masonry.MaximumSites)
                throw new RoomValidationException("Voronoi grid exceeds the site budget.");
            this.periodic = periodic;
            StepX = width / columns;
            StepY = height / rows;
            int edge = periodic ? 0 : Guard;
            sites = new Vector2[columns + 2 * edge, rows + 2 * Guard];
            for (int y = -Guard; y < rows + Guard; y++)
            for (int x = -edge; x < columns + edge; x++)
            {
                float jitter = Database.Masonry.SiteJitter;
                sites[x + edge, y + Guard] = new Vector2(
                    x + 0.5f + ((float)random.NextDouble() * 2f - 1f) * jitter,
                    y + 0.5f + ((float)random.NextDouble() * 2f - 1f) * jitter);
            }
        }

        public IEnumerable<List<Vector3>> Cells()
        {
            int edge = periodic ? 0 : Guard;
            int radius = Database.Masonry.Neighborhood;
            for (int y = -Guard; y < rows + Guard; y++)
            for (int x = -edge; x < columns + edge; x++)
            {
                Vector2 p = Site(x, y);
                float half = Database.Masonry.InitialHalfSize;
                List<Vector3> polygon = Polygon.Rectangle(p.x - half, p.y - half, p.x + half, p.y + half);
                // Only nearby grid cells can cut the bounded polygon. Wrapped sites keep their translated position.
                for (int j = Mathf.Max(-Guard, y - radius); j < Mathf.Min(rows + Guard, y + radius + 1); j++)
                for (int i = x - radius; i <= x + radius; i++)
                {
                    if ((i == x && j == y) || (!periodic && (i < -edge || i >= columns + edge))) continue;
                    Vector2 q = Site(i, j);
                    Vector2 normal = (q - p).normalized;
                    polygon = Polygon.Clip(polygon, normal, Vector2.Dot((p + q) * 0.5f, normal));
                }

                // Keep guard fragments crossing the domain. The later panel cuts leave a flush border.
                if (Polygon.Area(polygon) < Database.Masonry.MinimumCellFraction) continue;
                Rect bounds = Polygon.Bounds(polygon);
                if (bounds.yMax <= 0 || bounds.yMin >= rows ||
                    (!periodic && (bounds.xMax <= 0 || bounds.xMin >= columns))) continue;
                for (int i = 0; i < polygon.Count; i++)
                    polygon[i] = new Vector3(polygon[i].x * StepX, polygon[i].y * StepY);
                yield return polygon;
            }
        }

        private Vector2 Site(int x, int y)
        {
            if (!periodic) return sites[x + Guard, y + Guard];
            int wrapped = (x % columns + columns) % columns;
            return sites[wrapped, y + Guard] + Vector2.right * (x - wrapped);
        }
    }
}
