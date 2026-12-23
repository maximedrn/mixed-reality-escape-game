using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Tohannic.Core.Monster
{
    internal sealed class NavMeshGraph
    {
        private const float WeldDistance = 0.001f;

        private readonly int[] _regions;

        public readonly struct Portal
        {
            public Portal(Vector3 left, Vector3 right)
            {
                Left = left;
                Right = right;
            }

            public Vector3 Left { get; }
            public Vector3 Right { get; }
        }

        public readonly struct Link
        {
            public Link(int neighbor, float cost, Portal portal)
            {
                Neighbor = neighbor;
                Cost = cost;
                Portal = portal;
            }

            public int Neighbor { get; }
            public float Cost { get; }
            public Portal Portal { get; }
        }

        public sealed class Triangle
        {
            public Triangle(Vector3 a, Vector3 b, Vector3 c)
            {
                A = a;
                B = b;
                C = c;
                Center = (a + b + c) / 3f;
            }

            public Vector3 A { get; }
            public Vector3 B { get; }
            public Vector3 C { get; }
            public Vector3 Center { get; }
            public List<Link> Links { get; } = new(3);

            public Vector3 Project(Vector3 point)
            {
                float area = Area(A, B, C);
                float b = Area(A, point, C) / area;
                float c = Area(A, B, point) / area;
                float a = 1f - b - c;
                if (a >= 0f && b >= 0f && c >= 0f)
                {
                    return (a * A) + (b * B) + (c * C);
                }

                Vector3 nearest = OnEdge(point, A, B);
                Vector3 bc = OnEdge(point, B, C);
                Vector3 ca = OnEdge(point, C, A);
                if (HorizontalSquared(bc - point) < HorizontalSquared(nearest - point))
                {
                    nearest = bc;
                }

                return HorizontalSquared(ca - point) < HorizontalSquared(nearest - point) ? ca : nearest;
            }

            private static Vector3 OnEdge(Vector3 point, Vector3 a, Vector3 b)
            {
                Vector3 edge = b - a;
                Vector3 offset = point - a;
                float t = ((edge.x * offset.x) + (edge.z * offset.z)) / HorizontalSquared(edge);
                return Vector3.Lerp(a, b, t);
            }
        }

        public NavMeshGraph(NavMeshTriangulation triangulation)
        {
            var vertices = new List<Vector3>();
            var cells = new Dictionary<Vector3Int, List<int>>();
            var remapped = new int[triangulation.vertices.Length];
            for (int i = 0; i < remapped.Length; i++)
            {
                remapped[i] = Weld(triangulation.vertices[i], vertices, cells);
            }

            var edges = new Dictionary<(int, int), List<(int Triangle, int Opposite)>>();
            var triangles = new List<Triangle>();
            for (int i = 0; i < triangulation.indices.Length; i += 3)
            {
                int a = remapped[triangulation.indices[i]];
                int b = remapped[triangulation.indices[i + 1]];
                int c = remapped[triangulation.indices[i + 2]];
                if (Mathf.Abs(Area(vertices[a], vertices[b], vertices[c])) <= WeldDistance * WeldDistance)
                {
                    continue;
                }

                AddEdge(a, b, c);
                AddEdge(b, c, a);
                AddEdge(c, a, b);
                triangles.Add(new Triangle(vertices[a], vertices[b], vertices[c]));
            }

            foreach (var edge in edges)
            {
                if (edge.Value.Count != 2)
                {
                    continue;
                }

                Vector3 a = vertices[edge.Key.Item1];
                Vector3 b = vertices[edge.Key.Item2];
                var first = edge.Value[0];
                var second = edge.Value[1];
                float side = Area(a, b, vertices[first.Opposite]);
                if (side * Area(a, b, vertices[second.Opposite]) >= 0f)
                {
                    continue;
                }

                Triangle from = triangles[first.Triangle];
                Triangle to = triangles[second.Triangle];
                float cost = Vector3.Distance(from.Center, to.Center);
                // Seen from the first triangle, the endpoint on the left stays on the left of travel.
                Portal forward = side > 0f ? new Portal(b, a) : new Portal(a, b);
                from.Links.Add(new Link(second.Triangle, cost, forward));
                to.Links.Add(new Link(first.Triangle, cost, new Portal(forward.Right, forward.Left)));
            }

            Triangles = triangles;
            _regions = LabelRegions(triangles);

            void AddEdge(int a, int b, int opposite)
            {
                var key = (Mathf.Min(a, b), Mathf.Max(a, b));
                if (!edges.TryGetValue(key, out var adjacent))
                {
                    adjacent = new List<(int, int)>(2);
                    edges.Add(key, adjacent);
                }

                adjacent.Add((triangles.Count, opposite));
            }
        }

        public IReadOnlyList<Triangle> Triangles { get; }

        public bool AreConnected(int from, int to) => _regions[from] == _regions[to];

        private static int[] LabelRegions(List<Triangle> triangles)
        {
            // Fixed geometry makes connectivity reusable for all destination probes.
            var regions = new int[triangles.Count];
            var pending = new Stack<int>();
            for (int i = 0; i < triangles.Count; i++)
            {
                if (regions[i] != 0)
                {
                    continue;
                }

                int region = i + 1;
                regions[i] = region;
                pending.Push(i);
                while (pending.TryPop(out int node))
                {
                    foreach (Link link in triangles[node].Links)
                    {
                        if (regions[link.Neighbor] == 0)
                        {
                            regions[link.Neighbor] = region;
                            pending.Push(link.Neighbor);
                        }
                    }
                }
            }

            return regions;
        }

        public bool TryProject(
            Vector3 point,
            float horizontalLimit,
            float verticalLimit,
            out int index,
            out Vector3 projected
        )
        {
            index = -1;
            projected = default;
            float best = float.PositiveInfinity;
            for (int i = 0; i < Triangles.Count; i++)
            {
                Vector3 candidate = Triangles[i].Project(point);
                Vector3 offset = candidate - point;
                if (
                    Mathf.Abs(offset.y) > verticalLimit
                    || HorizontalSquared(offset) > horizontalLimit * horizontalLimit
                    || offset.sqrMagnitude >= best
                )
                {
                    continue;
                }

                best = offset.sqrMagnitude;
                index = i;
                projected = candidate;
            }

            return index >= 0;
        }

        public static float Area(Vector3 a, Vector3 b, Vector3 c) =>
            ((b.x - a.x) * (c.z - a.z)) - ((b.z - a.z) * (c.x - a.x));

        private static float HorizontalSquared(Vector3 vector) => (vector.x * vector.x) + (vector.z * vector.z);

        private static int Weld(Vector3 vertex, List<Vector3> vertices, Dictionary<Vector3Int, List<int>> cells)
        {
            Vector3Int cell = Vector3Int.FloorToInt(vertex / WeldDistance);
            for (int x = -1; x <= 1; x++)
            {
                for (int y = -1; y <= 1; y++)
                {
                    for (int z = -1; z <= 1; z++)
                    {
                        if (!cells.TryGetValue(cell + new Vector3Int(x, y, z), out List<int> candidates))
                        {
                            continue;
                        }

                        foreach (int candidate in candidates)
                        {
                            if ((vertices[candidate] - vertex).sqrMagnitude <= WeldDistance * WeldDistance)
                            {
                                return candidate;
                            }
                        }
                    }
                }
            }

            if (!cells.TryGetValue(cell, out List<int> bucket))
            {
                bucket = new List<int>();
                cells.Add(cell, bucket);
            }

            int index = vertices.Count;
            vertices.Add(vertex);
            bucket.Add(index);
            return index;
        }
    }
}
