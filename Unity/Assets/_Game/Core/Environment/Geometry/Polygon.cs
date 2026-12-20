using System.Collections.Generic;
using UnityEngine;

namespace RoomGeneration
{
    internal static class Polygon
    {
        public static List<Vector3> Rectangle(float x0, float y0, float x1, float y1) =>
            new() { new(x0, y0), new(x1, y0), new(x1, y1), new(x0, y1) };

        public const float Epsilon = 0.00001f;

        public static Vector3 Outward(Vector3 a, Vector3 b) => new Vector3(b.y - a.y, a.x - b.x, 0f).normalized;

        // Keep the side where dot(point, normal) is below the limit.
        public static List<Vector3> Clip(List<Vector3> polygon, Vector3 normal, float limit)
        {
            var result = new List<Vector3>(polygon.Count + 1);
            if (polygon.Count == 0)
            {
                return result;
            }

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
                if (distance <= 0f)
                {
                    Add(current);
                }

                previous = current;
                previousDistance = distance;
            }
            if (result.Count > 1 && (result[0] - result[^1]).sqrMagnitude <= EpsilonSquared)
            {
                result.RemoveAt(result.Count - 1);
            }

            return result;

            float Distance(Vector3 point)
            {
                float distance = Vector3.Dot(point, normal) - limit;
                return Mathf.Abs(distance) < Epsilon ? 0f : distance;
            }

            void Add(Vector3 point)
            {
                if (result.Count == 0 || (result[^1] - point).sqrMagnitude > EpsilonSquared)
                {
                    result.Add(point);
                }
            }
        }

        public static List<Vector3> Intersect(List<Vector3> subject, List<Vector3> boundary)
        {
            for (int i = 0; i < boundary.Count && subject.Count >= 3; i++)
            {
                Vector3 a = boundary[i];
                Vector3 b = boundary[(i + 1) % boundary.Count];
                Vector3 outward = Outward(a, b);
                subject = Clip(subject, outward, Vector3.Dot(a, outward));
            }
            return subject;
        }

        public static float Area(List<Vector3> points)
        {
            if (points.Count < 3)
            {
                return 0f;
            }

            float twiceArea = 0f;
            for (int i = 1; i < points.Count - 1; i++)
            {
                twiceArea += Vector3.Cross(points[i] - points[0], points[i + 1] - points[0]).z;
            }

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

        private const float EpsilonSquared = Epsilon * Epsilon;
    }
}
