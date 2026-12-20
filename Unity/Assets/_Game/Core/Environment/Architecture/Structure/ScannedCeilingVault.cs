using System.Collections.Generic;
using UnityEngine;
using Settings = RoomGeneration.Database.Vault;

namespace RoomGeneration.Architecture.Structure
{
    internal static class ScannedCeilingVault
    {
        public static (Mesh Shell, Mesh Ribs, Mesh Tympans) Create(
            PlaneGeometry ceiling,
            List<WallGeometry> walls,
            Dictionary<PlaneGeometry, List<List<Vector3>>> wallPanels
        )
        {
            Vector2[] outline = ceiling.Boundary;
            Vector2 axis = Vector2.right;
            float longest = 0f;
            for (int i = 0; i < outline.Length; i++)
            {
                Vector2 edge = outline[(i + 1) % outline.Length] - outline[i];
                if (edge.sqrMagnitude > longest)
                {
                    longest = edge.sqrMagnitude;
                    axis = edge.normalized;
                }
            }

            Vector2 across = new(-axis.y, axis.x);
            var projected = new List<Vector3>();
            var boundary = new List<Vector3>();
            foreach (Vector2 point in outline)
            {
                projected.Add(new Vector2(Vector2.Dot(point, axis), Vector2.Dot(point, across)));
                boundary.Add(point);
            }

            Rect bounds = Polygon.Bounds(projected);
            Vector2 center = (axis * bounds.center.x) + (across * bounds.center.y);
            Vector2 x = axis * (2f / bounds.width);
            Vector2 y = across * (2f / bounds.height);
            Vector2 firstGroin = x + y;
            Vector2 secondGroin = x - y;
            Vector3 up = Quaternion.Inverse(ceiling.Frame.rotation) * Vector3.up;
            float rise = Mathf.Min(
                Settings.MaximumRise,
                Mathf.Min(bounds.width, bounds.height) * Settings.RisePerMeter
            );
            float step = 2f / Settings.Segments;
            float[] heights = new float[Settings.Segments + 1];
            for (int i = 0; i <= Settings.Segments; i++)
            {
                float t = Mathf.Abs((i * step) - 1f);
                const float d = 2f * Settings.Sharpness;
                heights[i] = rise * Mathf.Sqrt((1f - t) * (1f + t + (2f * d)) / (1f + (2f * d)));
            }

            var shell = new PlaneMesh();
            var ribs = new PlaneMesh();
            var tympans = new PlaneMesh();
            List<List<Vector3>> panels = PlaneMesh.Panels(ceiling);
            bool reverse = up.z > 0f;

            // Between the groins, height depends on only one axis.
            // Each interval of the sampled arch is a planar strip.
            foreach (List<Vector3> panel in panels)
            {
                for (int a = -1; a <= 1; a += 2)
                {
                    for (int b = -1; b <= 1; b += 2)
                    {
                        List<Vector3> sector = Polygon.Clip(panel, firstGroin * a, Vector2.Dot(center, firstGroin) * a);
                        sector = Polygon.Clip(sector, secondGroin * b, Vector2.Dot(center, secondGroin) * b);
                        Vector2 coordinate = a == b ? y : x;
                        float origin = Vector2.Dot(center, coordinate) - 1f;
                        for (int i = 0; i < Settings.Segments; i++)
                        {
                            List<Vector3> strip = Polygon.Clip(sector, -coordinate, -(origin + (i * step)));
                            strip = Polygon.Clip(strip, coordinate, origin + ((i + 1) * step));
                            shell.AddFace(strip.ConvertAll(point => Lift(point)), reverse);
                        }
                    }
                }
            }

            if (Polygon.Area(boundary) < 0f)
            {
                boundary.Reverse();
            }

            for (int i = 0; i < boundary.Count; i++)
            {
                Vector2 start = boundary[i],
                    end = boundary[(i + 1) % boundary.Count];
                Vector2 edge = end - start;
                if (edge.sqrMagnitude <= Polygon.Epsilon * Polygon.Epsilon)
                {
                    continue;
                }

                PlaneGeometry wall = FindWall((start + end) * 0.5f);
                List<float> cuts = ProfileCuts(start, end);
                for (int j = 1; j < cuts.Count; j++)
                {
                    Vector2 a = Vector2.Lerp(start, end, cuts[j - 1]);
                    Vector2 b = Vector2.Lerp(start, end, cuts[j]);
                    if ((b - a).sqrMagnitude <= 1e-10f)
                    {
                        continue;
                    }

                    Vector3 roofA = Lift(a),
                        roofB = Lift(b);
                    Vector3[] infill = new[] { WallTop(a, wall), WallTop(b, wall), roofB, roofA };
                    if (wall == null)
                    {
                        shell.AddFace(infill, reverse);
                    }
                    else
                    {
                        tympans.AddFace(infill, reverse);
                        AddWallPanel(wall, roofA, roofB);
                    }
                }
                AddRib(start, end, 0f, Settings.RibWidth);
            }

            AddGroin((axis * bounds.width) + (across * bounds.height));
            AddGroin((axis * bounds.width) - (across * bounds.height));
            return (shell.Build("Gothic vault"), ribs.Build("Vault ribs"), tympans.Build("Tympans"));

            void AddWallPanel(PlaneGeometry wall, Vector3 roofA, Vector3 roofB)
            {
                Vector3 a = wall.ToLocal(ceiling.ToRoom(roofA));
                Vector3 b = wall.ToLocal(ceiling.ToRoom(roofB));
                if (a.x > b.x)
                {
                    (a, b) = (b, a);
                }

                float bottom = wall.Rect.yMax;
                a = new Vector3(Mathf.Clamp(a.x, wall.Rect.xMin, wall.Rect.xMax), Mathf.Max(a.y, bottom), 0f);
                b = new Vector3(Mathf.Clamp(b.x, wall.Rect.xMin, wall.Rect.xMax), Mathf.Max(b.y, bottom), 0f);
                var panel = new List<Vector3> { new(a.x, bottom, 0f), new(b.x, bottom, 0f) };
                if (b.y > bottom + Polygon.Epsilon)
                {
                    panel.Add(b);
                }

                if (a.y > bottom + Polygon.Epsilon)
                {
                    panel.Add(a);
                }

                if (Polygon.Area(panel) > Polygon.Epsilon)
                {
                    wallPanels[wall].Add(panel);
                }
            }

            Vector3 Lift(Vector2 point) => (Vector3)point + (up * Height(point));

            float Height(Vector2 point)
            {
                Vector2 delta = point - center;
                float t = Mathf.Min(Mathf.Abs(Vector2.Dot(delta, x)), Mathf.Abs(Vector2.Dot(delta, y)));
                float index = (1f + Mathf.Clamp01(t)) / step;
                int sample = Mathf.Min((int)index, Settings.Segments - 1);
                return Mathf.Lerp(heights[sample], heights[sample + 1], index - sample);
            }

            List<float> ProfileCuts(Vector2 start, Vector2 end)
            {
                var cuts = new List<float> { 0f, 1f };
                for (int i = 1; i < Settings.Segments; i++)
                {
                    AddCut(x, (i * step) - 1f);
                    AddCut(y, (i * step) - 1f);
                }
                AddCut(firstGroin, 0f);
                AddCut(secondGroin, 0f);
                cuts.Sort();
                return cuts;

                void AddCut(Vector2 normal, float level)
                {
                    float a = Vector2.Dot(start - center, normal) - level;
                    float b = Vector2.Dot(end - center, normal) - level;
                    if (a * b < 0f)
                    {
                        cuts.Add(a / (a - b));
                    }
                }
            }

            PlaneGeometry FindWall(Vector2 point)
            {
                PlaneGeometry match = null;
                float closest = 0.16f;
                foreach (WallGeometry candidate in walls)
                {
                    PlaneGeometry wall = candidate.Surface;
                    Vector3 local = wall.ToLocal(ceiling.ToRoom(point));
                    float distance =
                        Mathf.Abs(local.z) + Mathf.Abs(local.x - Mathf.Clamp(local.x, wall.Rect.xMin, wall.Rect.xMax));
                    if (distance < closest)
                    {
                        closest = distance;
                        match = wall;
                    }
                }
                return match;
            }

            Vector3 WallTop(Vector2 point, PlaneGeometry wall)
            {
                if (wall == null)
                {
                    return point;
                }

                Vector3 local = wall.ToLocal(ceiling.ToRoom(point));
                local = new Vector3(Mathf.Clamp(local.x, wall.Rect.xMin, wall.Rect.xMax), wall.Rect.yMax, 0f);
                Vector3 top = ceiling.ToLocal(wall.ToRoom(local));
                Vector3 roof = Lift(point);
                return Vector3.Dot(roof - top, up) > 0f ? top : roof;
            }

            void AddGroin(Vector2 diagonal)
            {
                // Clip the diagonal against the scanned footprint, including concave outlines.
                var runs = new List<Vector2>();
                foreach (List<Vector3> panel in panels)
                {
                    float start = -0.5f,
                        end = 0.5f;
                    for (int i = 0; i < panel.Count && start < end; i++)
                    {
                        Vector3 point = panel[i];
                        Vector3 normal = Polygon.Outward(point, panel[(i + 1) % panel.Count]);
                        float distance = Vector3.Dot(point - (Vector3)center, normal);
                        float speed = Vector2.Dot(diagonal, normal);
                        if (speed > Polygon.Epsilon)
                        {
                            end = Mathf.Min(end, distance / speed);
                        }
                        else if (speed < -Polygon.Epsilon)
                        {
                            start = Mathf.Max(start, distance / speed);
                        }
                        else if (distance < -Polygon.Epsilon)
                        {
                            end = start;
                        }
                    }
                    if (end > start + Polygon.Epsilon)
                    {
                        runs.Add(new Vector2(start, end));
                    }
                }

                runs.Sort((a, b) => a.x.CompareTo(b.x));
                for (int i = 0; i < runs.Count; i++)
                {
                    Vector2 run = runs[i];
                    while (i + 1 < runs.Count && runs[i + 1].x <= run.y + Polygon.Epsilon)
                    {
                        run.y = Mathf.Max(run.y, runs[++i].y);
                    }

                    AddRib(
                        center + (diagonal * run.x),
                        center + (diagonal * run.y),
                        -Settings.RibWidth / 2f,
                        Settings.RibWidth / 2f
                    );
                }
            }

            void AddRib(Vector2 start, Vector2 end, float right, float left)
            {
                Vector2 edge = end - start;
                Vector2 side = new Vector2(-edge.y, edge.x).normalized;
                List<float> cuts = ProfileCuts(start, end);
                for (int i = 1; i < 2 * Settings.Segments; i++)
                {
                    cuts.Add(i / (2f * Settings.Segments));
                }

                cuts.Sort();

                (Vector3 highRight, Vector3 highLeft, Vector3 lowRight, Vector3 lowLeft) previous = Section(0f);
                for (int i = 1; i < cuts.Count; i++)
                {
                    if (cuts[i] - cuts[i - 1] <= Polygon.Epsilon && i < cuts.Count - 1)
                    {
                        continue;
                    }

                    (Vector3 highRight, Vector3 highLeft, Vector3 lowRight, Vector3 lowLeft) next = Section(cuts[i]);
                    ribs.AddFace(new[] { previous.lowRight, next.lowRight, next.lowLeft, previous.lowLeft }, reverse);
                    ribs.AddFace(
                        new[] { previous.highRight, next.highRight, next.lowRight, previous.lowRight },
                        reverse
                    );
                    ribs.AddFace(new[] { previous.lowLeft, next.lowLeft, next.highLeft, previous.highLeft }, reverse);
                    previous = next;
                }

                (Vector3 highRight, Vector3 highLeft, Vector3 lowRight, Vector3 lowLeft) Section(float t)
                {
                    Vector2 point = start + (t * edge);
                    float taper = Mathf.Clamp01(Mathf.Min(t, 1f - t) * edge.magnitude / Settings.RibWidth);
                    Vector2 rightPoint = point + (side * (right * taper));
                    Vector2 leftPoint = point + (side * (left * taper));
                    Vector3 highRight = Lift(rightPoint);
                    Vector3 highLeft = Lift(leftPoint);
                    float height = Mathf.Min(Height(point), Mathf.Min(Height(rightPoint), Height(leftPoint)));
                    Vector3 drop = up * (height - Settings.RibDepth);
                    return (highRight, highLeft, (Vector3)rightPoint + drop, (Vector3)leftPoint + drop);
                }
            }
        }
    }
}
