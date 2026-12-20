using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RoomGeneration
{
    internal sealed class PlaneMesh
    {
        private readonly List<Vector3> _vertices = new();
        private readonly List<int> _triangles = new();
        private readonly List<Color32> _colors;

        public PlaneMesh(bool vertexColors = false)
        {
            if (vertexColors)
            {
                _colors = new List<Color32>();
            }
        }

        public void AddFace(IReadOnlyList<Vector3> face, bool reverse = false, Color32 color = default)
        {
            if (face.Count < 3)
            {
                return;
            }

            int start = _vertices.Count;
            _vertices.AddRange(face);
            if (_colors != null)
            {
                for (int i = 0; i < face.Count; i++)
                {
                    _colors.Add(color);
                }
            }

            for (int i = 1; i + 1 < face.Count; i++)
            {
                if (Vector3.Cross(face[i] - face[0], face[i + 1] - face[0]).sqrMagnitude < 1e-14f)
                {
                    continue;
                }

                _triangles.Add(start);
                _triangles.Add(start + (reverse ? i + 1 : i));
                _triangles.Add(start + (reverse ? i : i + 1));
            }
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name };
            if (_vertices.Count > ushort.MaxValue)
            {
                mesh.indexFormat = IndexFormat.UInt32;
            }

            mesh.SetVertices(_vertices);
            if (_colors != null)
            {
                mesh.SetColors(_colors);
            }

            mesh.SetTriangles(_triangles, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        public static List<List<Vector3>> Panels(PlaneGeometry plane, IReadOnlyList<PlaneGeometry> doors = null)
        {
            var outline = new List<Vector3>();
            foreach (Vector2 point in plane.Boundary)
            {
                outline.Add(point);
            }

            List<List<Vector3>> panels = ConvexPieces(outline);
            if (doors == null)
            {
                return panels;
            }

            foreach (PlaneGeometry door in doors)
            {
                var opening = new List<Vector3>();
                foreach (Vector2 point in door.Boundary)
                {
                    Vector2 local = plane.ToLocal(door.ToRoom(point));
                    opening.Add(local);
                }

                foreach (List<Vector3> hole in ConvexPieces(opening))
                {
                    var remainingPanels = new List<List<Vector3>>();
                    foreach (List<Vector3> panel in panels)
                    {
                        List<Vector3> inside = panel;
                        for (int i = 0; i < hole.Count && inside.Count >= 3; i++)
                        {
                            Vector3 a = hole[i];
                            Vector3 normal = Polygon.Outward(a, hole[(i + 1) % hole.Count]);
                            float limit = Vector3.Dot(a, normal);
                            List<Vector3> outside = Polygon.Clip(inside, -normal, -limit);
                            if (Polygon.Area(outside) > Polygon.Epsilon)
                            {
                                remainingPanels.Add(outside);
                            }

                            inside = Polygon.Clip(inside, normal, limit);
                        }
                    }
                    panels = remainingPanels;
                }
            }
            return panels;
        }

        private static List<List<Vector3>> ConvexPieces(List<Vector3> outline)
        {
            if (Polygon.Area(outline) < 0f)
            {
                outline.Reverse();
            }

            // Strip closing duplicates and straight runs before looking for ears.
            for (int i = outline.Count - 1; i >= 0 && outline.Count >= 3; i--)
            {
                Vector3 a = outline[(i + outline.Count - 1) % outline.Count];
                Vector3 b = outline[i];
                Vector3 c = outline[(i + 1) % outline.Count];
                if (Mathf.Abs(Vector3.Cross(b - a, c - b).z) <= Polygon.Epsilon)
                {
                    outline.RemoveAt(i);
                }
            }

            var pieces = new List<List<Vector3>>();
            while (outline.Count >= 3)
            {
                int ear = -1;
                bool convex = true;
                for (int i = 0; i < outline.Count; i++)
                {
                    int previous = (i + outline.Count - 1) % outline.Count;
                    int next = (i + 1) % outline.Count;
                    Vector3 a = outline[previous],
                        b = outline[i],
                        c = outline[next];
                    if (Vector3.Cross(b - a, c - b).z <= 0f)
                    {
                        convex = false;
                        continue;
                    }
                    if (ear >= 0)
                    {
                        continue;
                    }

                    bool containsVertex = false;
                    for (int j = 0; j < outline.Count; j++)
                    {
                        if (j == previous || j == i || j == next)
                        {
                            continue;
                        }

                        Vector3 point = outline[j];
                        if (
                            Vector3.Cross(b - a, point - a).z >= 0f
                            && Vector3.Cross(c - b, point - b).z >= 0f
                            && Vector3.Cross(a - c, point - c).z >= 0f
                        )
                        {
                            containsVertex = true;
                            break;
                        }
                    }
                    if (!containsVertex)
                    {
                        ear = i;
                    }
                }

                if (convex)
                {
                    pieces.Add(outline);
                    break;
                }
                if (ear < 0)
                {
                    throw new InvalidOperationException("Invalid room plane contour.");
                }

                pieces.Add(
                    new List<Vector3>
                    {
                        outline[(ear + outline.Count - 1) % outline.Count],
                        outline[ear],
                        outline[(ear + 1) % outline.Count],
                    }
                );
                outline.RemoveAt(ear);
            }

            return pieces;
        }
    }
}
