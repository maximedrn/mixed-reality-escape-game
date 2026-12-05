using System;
using System.Collections.Generic;
using UnityEngine;

namespace RoomGeneration
{
    internal static class Polygon
    {
        public static List<Vector3> Rectangle(float x0, float y0, float x1, float y1) =>
            new() { new(x0, y0), new(x1, y0), new(x1, y1), new(x0, y1) };

        public static Vector2 LeftNormal(Vector3 a, Vector3 b) =>
            new Vector2(a.y - b.y, b.x - a.x).normalized;

        // Keep the full vertex at intersections, including depth on sloped bevels.
        public static List<Vector3> Clip(List<Vector3> polygon, Vector3 normal, float limit)
        {
            var result = new List<Vector3>(polygon.Count + 1);
            if (polygon.Count == 0) return result;

            Vector3 previous = polygon[^1];
            float previousDistance = Distance(previous);
            foreach (Vector3 current in polygon)
            {
                float distance = Distance(current);
                if ((distance <= 0f) != (previousDistance <= 0f))
                {
                    float t = previousDistance / (previousDistance - distance);
                    Add(Vector3.LerpUnclamped(previous, current, t));
                }
                if (distance <= 0f) Add(current);
                previous = current;
                previousDistance = distance;
            }
            if (result.Count > 1 && (result[0] - result[^1]).sqrMagnitude <= EpsilonSquared)
                result.RemoveAt(result.Count - 1);
            return result;

            float Distance(Vector3 point)
            {
                float distance = Vector3.Dot(point, normal) - limit;
                return Mathf.Abs(distance) < Database.Geometry.Epsilon ? 0f : distance;
            }

            void Add(Vector3 point)
            {
                if (result.Count == 0 || (result[^1] - point).sqrMagnitude > EpsilonSquared)
                    result.Add(point);
            }
        }

        public static List<Vector3> Intersect(List<Vector3> subject, List<Vector3> boundary)
        {
            for (int i = 0; i < boundary.Count && subject.Count >= 3; i++)
            {
                Vector3 a = boundary[i];
                Vector3 b = boundary[(i + 1) % boundary.Count];
                Vector2 outward = -LeftNormal(a, b);
                subject = Clip(subject, outward, Vector2.Dot(a, outward));
            }
            return subject;
        }

        public static float Area(List<Vector3> points)
        {
            if (points.Count < 3) return 0f;
            float twiceArea = 0f;
            for (int i = 1; i < points.Count - 1; i++)
                twiceArea += Vector3.Cross(points[i] - points[0], points[i + 1] - points[0]).z;
            return twiceArea * 0.5f;
        }

        public static Rect Bounds(List<Vector3> points)
        {
            Vector2 min = points[0];
            Vector2 max = min;
            foreach (Vector3 point in points)
            {
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private const float EpsilonSquared = Database.Geometry.Epsilon * Database.Geometry.Epsilon;
    }

    internal sealed class MeshBuilder
    {
        private readonly List<Vector3> vertices = new();
        private readonly List<int> triangles = new();
        private readonly List<Color> colors = new();

        public void Face(List<Vector3> polygon, Func<Vector3, Vector3> map, Color color, bool reverse = false)
        {
            if (polygon.Count < 3) return;
            Vector3 a = map(polygon[0]);
            for (int i = 1; i < polygon.Count - 1; i++)
            {
                Vector3 b = map(polygon[i]);
                Vector3 c = map(polygon[i + 1]);
                if (reverse) Triangle(a, c, b, color);
                else Triangle(a, b, c, color);
            }
        }

        public void Triangle(Vector3 a, Vector3 b, Vector3 c, Color color)
        {
            if (Vector3.Cross(b - a, c - a).sqrMagnitude <= Database.Geometry.Epsilon * Database.Geometry.Epsilon
                * Database.Geometry.Epsilon * Database.Geometry.Epsilon)
                return;
            if (vertices.Count + 3 > Database.Geometry.MaximumVerticesPerMesh)
                throw new RoomValidationException("Generated mesh exceeds the vertex budget.");
            for (int i = 0; i < 3; i++)
            {
                triangles.Add(vertices.Count);
                vertices.Add(i == 0 ? a : i == 1 ? b : c);
                colors.Add(color);
            }
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        {
            Triangle(a, b, c, color);
            Triangle(a, c, d, color);
        }

        public void Box(Vector3 center, Vector3 size, Color color, bool includeTop = true)
        {
            Vector3 h = size * 0.5f;
            Vector3 a = center + new Vector3(-h.x, -h.y, -h.z);
            Vector3 b = center + new Vector3(h.x, -h.y, -h.z);
            Vector3 c = center + new Vector3(h.x, -h.y, h.z);
            Vector3 d = center + new Vector3(-h.x, -h.y, h.z);
            Vector3 up = Vector3.up * size.y;
            Quad(a, b, c, d, color);
            if (includeTop) Quad(d + up, c + up, b + up, a + up, color);
            Quad(b, a, a + up, b + up, color);
            Quad(c, b, b + up, c + up, color);
            Quad(d, c, c + up, d + up, color);
            Quad(a, d, d + up, a + up, color);
        }

        public void AddTo(List<GeneratedMeshData> output, string group, string name,
            MeshCollision collision = MeshCollision.None, string finish = null)
        {
            if (triangles.Count == 0) return;
            output.Add(new GeneratedMeshData
            {
                Group = group,
                Finish = finish,
                Name = name,
                Vertices = vertices.ToArray(),
                Triangles = triangles.ToArray(),
                Colors = colors.ToArray(),
                Collision = collision
            });
        }

    }
}
