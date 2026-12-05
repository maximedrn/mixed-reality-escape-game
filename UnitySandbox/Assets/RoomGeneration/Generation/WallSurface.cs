using System.Collections.Generic;
using UnityEngine;

namespace RoomGeneration
{
    internal sealed class WallSurface
    {
        public readonly List<Panel> Panels = new();
        private readonly RoomLayout.Wall wall;
        private readonly MeshBuilder mesh = new();

        public WallSurface(RoomLayout room, Vault vault, int index, List<GeneratedMeshData> output)
        {
            wall = room.Walls[index];
            var xs = new List<float> { 0, wall.Length };
            var ys = new List<float> { 0, room.Height };
            foreach (Rect opening in wall.Openings)
            {
                xs.Add(opening.xMin);
                xs.Add(opening.xMax);
                ys.Add(opening.yMin);
                ys.Add(opening.yMax);
            }
            SortUnique(xs);
            SortUnique(ys);
            var solid = new bool[xs.Count - 1, ys.Count - 1];
            for (int x = 0; x < xs.Count - 1; x++)
            for (int y = 0; y < ys.Count - 1; y++)
            {
                Vector2 center = new((xs[x] + xs[x + 1]) * 0.5f, (ys[y] + ys[y + 1]) * 0.5f);
                solid[x, y] = !InOpening(center);
            }

            // The interval grid subtracts the union of apertures, even when they touch or overlap.
            for (int x = 0; x < xs.Count - 1; x++)
            for (int y = 0; y < ys.Count - 1; y++)
            {
                if (!solid[x, y]) continue;
                List<Vector3> panel = Polygon.Rectangle(xs[x], ys[y], xs[x + 1], ys[y + 1]);
                AddPanel(panel);
                if (x == 0 || !solid[x - 1, y]) Reveal(panel[3], panel[0]);
                if (x == xs.Count - 2 || !solid[x + 1, y]) Reveal(panel[1], panel[2]);
                if (y == 0 || !solid[x, y - 1]) Reveal(panel[0], panel[1]);
                if (y < ys.Count - 2 && !solid[x, y + 1]) Reveal(panel[2], panel[3]);
            }

            for (int i = 0; i < vault.Divisions; i++)
            {
                float a = vault.EdgeHeight(index, i);
                float b = vault.EdgeHeight(index, i + 1);
                float x0 = wall.Length * i / vault.Divisions;
                float x1 = wall.Length * (i + 1) / vault.Divisions;
                List<Vector3> panel = Polygon.Rectangle(x0, room.Height, x1, room.Height);
                panel[2] = new Vector3(x1, b);
                panel[3] = new Vector3(x0, a);
                if (a == room.Height) panel.RemoveAt(3);
                if (b == room.Height) panel.RemoveAt(2);
                if (panel.Count < 3) continue;
                AddPanel(panel);
                Reveal(new Vector3(x1, b), new Vector3(x0, a));
                int upperBand = ys.Count - 2;
                for (int x = 0; x < xs.Count - 1; x++)
                {
                    if (solid[x, upperBand]) continue;
                    float left = Mathf.Max(x0, xs[x]);
                    float right = Mathf.Min(x1, xs[x + 1]);
                    if (right - left > Database.Geometry.Epsilon)
                        Reveal(new Vector3(left, room.Height), new Vector3(right, room.Height));
                }
            }

            // Close the heads of flat walls and of barrel walls along the spring lines.
            if (vault.EdgeHeight(index, vault.Divisions / 2) <= room.Height)
            {
                int top = ys.Count - 2;
                for (int x = 0; x < xs.Count - 1; x++)
                    if (solid[x, top])
                        Reveal(new Vector3(xs[x + 1], room.Height), new Vector3(xs[x], room.Height));
            }
            mesh.AddTo(output, "Walls/Structure", $"Wall {index + 1}", MeshCollision.Surface);
        }

        private bool InOpening(Vector2 point)
        {
            foreach (Rect rect in wall.Openings)
                if (rect.Contains(point)) return true;
            return false;
        }

        private void AddPanel(List<Vector3> points)
        {
            Panels.Add(new Panel(points));
            Color color = Database.Materials.Mortar;
            mesh.Face(points, p => wall.Point(p.x, p.y), color, wall.Reverse);
            mesh.Face(points, p => wall.Miter(new Vector3(p.x, p.y, -Database.Walls.Thickness)), color, !wall.Reverse);
        }

        private void Reveal(Vector3 a, Vector3 b)
        {
            Vector3 nearA = wall.Point(a.x, a.y);
            Vector3 nearB = wall.Point(b.x, b.y);
            Vector3 farA = wall.Miter(new Vector3(a.x, a.y, -Database.Walls.Thickness));
            Vector3 farB = wall.Miter(new Vector3(b.x, b.y, -Database.Walls.Thickness));
            if (wall.Reverse) mesh.Quad(nearB, farB, farA, nearA, Database.Materials.Mortar);
            else mesh.Quad(nearA, farA, farB, nearB, Database.Materials.Mortar);
        }

        private static void SortUnique(List<float> boundaries)
        {
            boundaries.Sort();
            for (int i = boundaries.Count - 1; i > 0; i--)
                if (boundaries[i] - boundaries[i - 1] <= Database.Geometry.Epsilon) boundaries.RemoveAt(i);
        }

        public readonly struct Panel
        {
            public readonly List<Vector3> Points;
            public readonly Rect Bounds;
            public Panel(List<Vector3> points)
            {
                Points = points;
                Bounds = Polygon.Bounds(points);
            }
        }
    }
}
