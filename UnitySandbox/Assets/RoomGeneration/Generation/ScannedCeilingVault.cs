using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RoomGeneration
{
    public static class ScannedCeilingVault
    {
        private const int Segments = 16;
        private const float MaximumRise = 2.5f;
        private const float RisePerMeter = 0.35f;

        public static Mesh Create(Mesh plane, IReadOnlyList<Vector2> outline, Vector3 up,
            Func<Vector2, Vector2, (Vector3 position, Vector2 uv)> wallTop = null)
        {
            if (outline.Count < 3)
                return null;

            Vector2 length = LongestEdge(outline);
            Vector2 across = new(-length.y, length.x);
            Vector2 minimum = new(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 maximum = new(float.NegativeInfinity, float.NegativeInfinity);
            foreach (Vector2 point in outline)
            {
                var projected = new Vector2(Vector2.Dot(point, across), Vector2.Dot(point, length));
                minimum = Vector2.Min(minimum, projected);
                maximum = Vector2.Max(maximum, projected);
            }

            Vector2 size = maximum - minimum;
            if (Mathf.Min(size.x, size.y) < 0.01f)
                return null;

            Vector2 midpoint = (minimum + maximum) * 0.5f;
            Vector2 center = across * midpoint.x + length * midpoint.y;
            Vector2 firstGroin = (across / size.x - length / size.y).normalized;
            Vector2 secondGroin = (across / size.x + length / size.y).normalized;
            float rise = Mathf.Min(MaximumRise, Mathf.Min(size.x, size.y) * RisePerMeter);
            var vertices = new List<Vector3>();
            var coordinates = new List<Vector2>();
            var roofNormals = new List<Vector3>();
            var shell = new List<int>();
            var infill = new List<int>();
            var ribs = new List<int>();
            float halfWidth = Database.Architecture.RibWidth * 0.5f;
            Vector3 drop = up * Database.Architecture.RibDepth;

            Vector3[] source = plane.vertices;
            int[] triangles = plane.triangles;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                var face = new List<Vector3> { source[triangles[i]], source[triangles[i + 1]], source[triangles[i + 2]] };
                // Split at the groins so the stone panels meet on the actual creases.
                for (int a = -1; a <= 1; a += 2)
                for (int b = -1; b <= 1; b += 2)
                {
                    var panel = Polygon.Clip(face, firstGroin * a, Vector2.Dot(center, firstGroin) * a);
                    panel = Polygon.Clip(panel, secondGroin * b, Vector2.Dot(center, secondGroin) * b);
                    for (int corner = 1; corner + 1 < panel.Count; corner++)
                        AddRoofTriangle(panel[0], panel[corner], panel[corner + 1]);
                }
            }

            for (int i = 0; i < outline.Count; i++)
                AddInfill(outline[i], outline[(i + 1) % outline.Count]);
            Vector2 aa = Joint(-halfWidth, -halfWidth);
            Vector2 ab = Joint(-halfWidth, halfWidth);
            Vector2 ba = Joint(halfWidth, -halfWidth);
            Vector2 bb = Joint(halfWidth, halfWidth);
            bool joinRibs = Contains(aa) && Contains(ab) && Contains(ba) && Contains(bb);
            AddRib(firstGroin, (aa, ba), (ab, bb), secondGroin, joinRibs);
            AddRib(secondGroin, (aa, ab), (ba, bb), firstGroin, joinRibs);
            if (joinRibs)
                AddQuad(ribs, Lift(aa) - drop, Lift(ba) - drop, Lift(bb) - drop, Lift(ab) - drop,
                    aa, ba, bb, ab);

            Mesh vault = new()
            {
                name = "Scanned cross vault",
                indexFormat = vertices.Count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16,
                subMeshCount = 3,
            };
            vault.SetVertices(vertices);
            vault.SetUVs(0, coordinates);
            vault.SetTriangles(shell, 0);
            vault.SetTriangles(infill, 1);
            vault.SetTriangles(ribs, 2);
            vault.RecalculateNormals();
            Vector3[] normals = vault.normals;
            roofNormals.CopyTo(normals);
            vault.normals = normals;
            return vault;

            float Arch(float position, float span) =>
                rise * Database.Ceiling.ArchHeight(Mathf.Abs(2f * position / span));

            float Height(Vector2 point) =>
                Mathf.Max(Arch(Vector2.Dot(point - center, across), size.x),
                    Arch(Vector2.Dot(point - center, length), size.y));

            Vector3 Lift(Vector2 point) => (Vector3)point + up * Height(point);

            Vector2 Joint(float a, float b)
            {
                Vector2 along = new(-firstGroin.y, firstGroin.x);
                Vector2 offset = firstGroin * a;
                return center + offset + along *
                    ((b - Vector2.Dot(offset, secondGroin)) / Vector2.Dot(along, secondGroin));
            }

            bool Contains(Vector2 point)
            {
                bool inside = false;
                for (int i = 0; i < outline.Count; i++)
                {
                    Vector2 a = outline[i];
                    Vector2 b = outline[(i + 1) % outline.Count];
                    if ((a.y > point.y) != (b.y > point.y) &&
                        point.x < Mathf.LerpUnclamped(a.x, b.x, (point.y - a.y) / (b.y - a.y)))
                        inside = !inside;
                }
                return inside;
            }

            void AddRoofTriangle(Vector3 start, Vector3 second, Vector3 third)
            {
                Vector3 firstEdge = second - start;
                Vector3 secondEdge = third - start;
                Vector3 winding = Vector3.Cross(firstEdge, secondEdge);
                if (winding.sqrMagnitude < 0.00000001f)
                    return;

                Vector2 sample = (start + second + third) / 3f - (Vector3)center;
                bool acrossPanel = Mathf.Abs(Vector2.Dot(sample, across) / size.x) <
                    Mathf.Abs(Vector2.Dot(sample, length) / size.y);
                Vector2 axis = acrossPanel ? across : length;
                float span = acrossPanel ? size.x : size.y;
                bool reverse = Vector3.Dot(winding, up) > 0;
                int rowStart = vertices.Count;
                for (int row = 0; row <= Segments; row++)
                {
                    int rowLength = Segments - row + 1;
                    for (int column = 0; column < rowLength; column++)
                    {
                        Vector3 point = start + (firstEdge * column + secondEdge * row) / Segments;
                        vertices.Add(Lift(point));
                        coordinates.Add(new Vector2(Vector2.Dot(point - (Vector3)center, across),
                            Vector2.Dot(point - (Vector3)center, length)));
                        float position = Vector2.Dot((Vector2)point - center, axis);
                        const float normalStep = 0.002f;
                        float slope = (Arch(position + normalStep, span) - Arch(position - normalStep, span)) /
                            (2f * normalStep);
                        roofNormals.Add(((Vector3)axis * slope - up).normalized);
                        if (column + 1 >= rowLength)
                            continue;

                        int corner = rowStart + column;
                        int next = corner + rowLength;
                        AddTriangle(shell, corner, corner + 1, next, reverse);
                        if (column + 2 < rowLength)
                            AddTriangle(shell, corner + 1, next + 1, next, reverse);
                    }
                    rowStart += rowLength;
                }
            }

            void AddInfill(Vector2 start, Vector2 end)
            {
                Vector2 midpoint = (start + end) * 0.5f;
                var cuts = new List<float> { 0f, 1f };
                CutAt(firstGroin);
                CutAt(secondGroin);
                cuts.Sort();
                for (int i = 0; i + 1 < cuts.Count; i++)
                {
                    if (cuts[i + 1] - cuts[i] < 0.00001f)
                        continue;
                    Vector2 left = Vector2.Lerp(start, end, cuts[i]);
                    Vector2 right = Vector2.Lerp(start, end, cuts[i + 1]);
                    Vector2 previous = left;
                    for (int step = 1; step <= Segments; step++)
                    {
                        Vector2 next = Vector2.Lerp(left, right, (float)step / Segments);
                        var leftTop = wallTop?.Invoke(midpoint, previous) ??
                            ((Vector3)previous, new Vector2(Vector2.Distance(start, previous), 0f));
                        var rightTop = wallTop?.Invoke(midpoint, next) ??
                            ((Vector3)next, new Vector2(Vector2.Distance(start, next), 0f));
                        Vector3 roofLeft = Lift(previous);
                        Vector3 roofRight = Lift(next);
                        float liftLeft = Vector3.Dot(roofLeft - leftTop.Item1, up);
                        float liftRight = Vector3.Dot(roofRight - rightTop.Item1, up);
                        if (liftLeft > 0.0001f || liftRight > 0.0001f)
                        {
                            AddQuad(infill, liftLeft > 0f ? leftTop.Item1 : roofLeft,
                                liftRight > 0f ? rightTop.Item1 : roofRight, roofRight, roofLeft,
                                leftTop.Item2, rightTop.Item2,
                                rightTop.Item2 + Vector2.up * Mathf.Max(0f, liftRight),
                                leftTop.Item2 + Vector2.up * Mathf.Max(0f, liftLeft));
                        }
                        previous = next;
                    }
                }

                void CutAt(Vector2 normal)
                {
                    float a = Vector2.Dot(start - center, normal);
                    float b = Vector2.Dot(end - center, normal);
                    if (a * b < 0f)
                        cuts.Add(a / (a - b));
                }
            }

            void AddRib(Vector2 normal, (Vector2 a, Vector2 b) negativeJoint,
                (Vector2 a, Vector2 b) positiveJoint, Vector2 otherNormal, bool join)
            {
                Vector2 direction = new(-normal.y, normal.x);
                if (Vector2.Dot(direction, otherNormal) < 0f)
                    (negativeJoint, positiveJoint) = (positiveJoint, negativeJoint);
                var crossings = new List<float>();
                for (int i = 0; i < outline.Count; i++)
                {
                    Vector2 start = outline[i];
                    Vector2 end = outline[(i + 1) % outline.Count];
                    float a = Vector2.Dot(start - center, normal);
                    float b = Vector2.Dot(end - center, normal);
                    if ((a <= 0f) == (b <= 0f))
                        continue;
                    Vector2 point = Vector2.LerpUnclamped(start, end, a / (a - b));
                    crossings.Add(Vector2.Dot(point - center, direction));
                }
                crossings.Sort();
                for (int i = 0; i + 1 < crossings.Count; i += 2)
                {
                    float start = crossings[i];
                    float end = crossings[i + 1];
                    if (end - start < 0.01f)
                        continue;
                    Vector2 left = center + direction * start;
                    Vector2 right = center + direction * end;
                    if (join && start < 0f && end > 0f)
                    {
                        AddRun(normal, (left, left), negativeJoint);
                        AddRun(normal, positiveJoint, (right, right));
                    }
                    else
                        AddRun(normal, (left, left), (right, right));
                }
            }

            void AddRun(Vector2 normal, (Vector2 a, Vector2 b) start, (Vector2 a, Vector2 b) end)
            {
                Vector2 begin = (start.a + start.b) * 0.5f;
                Vector2 finish = (end.a + end.b) * 0.5f;
                float span = Vector2.Distance(begin, finish);
                if (span < 0.001f)
                    return;
                int segments = Database.Architecture.RibSubdivisions;
                float taper = Mathf.Min(halfWidth, span * 0.5f);
                (Vector3 a, Vector3 b) previous = Rail(0f);
                for (int i = 1; i <= segments; i++)
                {
                    (Vector3 a, Vector3 b) next = Rail((float)i / segments);
                    float u0 = span * (i - 1) / segments;
                    float u1 = span * i / segments;
                    float depth = Database.Architecture.RibDepth;
                    AddQuad(ribs, previous.a - drop, next.a - drop, next.b - drop, previous.b - drop,
                        new(u0, 0f), new(u1, 0f), new(u1, Vector3.Distance(next.a, next.b)),
                        new(u0, Vector3.Distance(previous.a, previous.b)));
                    AddQuad(ribs, previous.a, next.a, next.a - drop, previous.a - drop,
                        new(u0, depth), new(u1, depth), new(u1, 0f), new(u0, 0f));
                    AddQuad(ribs, next.b, previous.b, previous.b - drop, next.b - drop,
                        new(u1, depth), new(u0, depth), new(u0, 0f), new(u1, 0f));
                    previous = next;
                }

                (Vector3, Vector3) Rail(float t)
                {
                    Vector2 point = Vector2.Lerp(begin, finish, t);
                    Vector2 baseOffset = normal * halfWidth;
                    Vector2 width = baseOffset;
                    width += ((start.b - start.a) * 0.5f - baseOffset) * Mathf.Clamp01(1f - span * t / taper);
                    width += ((end.b - end.a) * 0.5f - baseOffset) * Mathf.Clamp01(1f - span * (1f - t) / taper);
                    return (Lift(point - width), Lift(point + width));
                }
            }

            void AddQuad(List<int> indices, Vector3 a, Vector3 b, Vector3 c, Vector3 d,
                Vector2 uvA, Vector2 uvB, Vector2 uvC, Vector2 uvD)
            {
                int first = vertices.Count;
                vertices.Add(a);
                vertices.Add(b);
                vertices.Add(c);
                vertices.Add(d);
                coordinates.Add(uvA);
                coordinates.Add(uvB);
                coordinates.Add(uvC);
                coordinates.Add(uvD);
                AddTriangle(indices, first, first + 1, first + 2);
                AddTriangle(indices, first, first + 2, first + 3);
            }
        }

        private static Vector2 LongestEdge(IReadOnlyList<Vector2> outline)
        {
            Vector2 longest = Vector2.zero;
            for (int i = 0; i < outline.Count; i++)
            {
                Vector2 edge = outline[(i + 1) % outline.Count] - outline[i];
                if (edge.sqrMagnitude > longest.sqrMagnitude)
                    longest = edge;
            }
            return longest.normalized;
        }

        private static void AddTriangle(List<int> triangles, int first, int second, int third, bool reverse = false)
        {
            triangles.Add(first);
            triangles.Add(reverse ? third : second);
            triangles.Add(reverse ? second : third);
        }
    }
}
