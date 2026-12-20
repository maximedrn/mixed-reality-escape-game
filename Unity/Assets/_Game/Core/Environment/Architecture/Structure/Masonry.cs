using System.Collections.Generic;
using UnityEngine;
using Settings = RoomGeneration.Database.Walls;

namespace RoomGeneration.Architecture.Structure
{
    internal static class Masonry
    {
        public static Mesh Create(Rect bounds, List<List<Vector3>> panels, int seed)
        {
            var random = new System.Random(seed);
            int columns = Mathf.Max(1, Mathf.RoundToInt(bounds.width / Settings.StoneWidth));
            int rows = Mathf.Max(1, Mathf.RoundToInt(bounds.height / Settings.StoneHeight));
            float width = bounds.width / columns;
            float height = bounds.height / rows;
            float jitter = Mathf.Clamp(Settings.SiteJitter, 0f, 0.49f);
            float spacing = Mathf.Min(width, height) * (1f - (2f * jitter));
            // Bound the tilt of the bisectors so the joint stays open through the full depth.
            float depth = Settings.StoneDepth;
            float depthSpread = Mathf.Min(depth * 0.5f, spacing * Settings.Joint / (2f * depth));
            var sites = new List<Vector3>(columns * rows);
            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    sites.Add(
                        new Vector3(
                            bounds.xMin + ((column + JitteredCenter()) * width),
                            bounds.yMin + ((row + JitteredCenter()) * height),
                            (depth * 0.5f) + (((float)random.NextDouble() - 0.5f) * depthSpread)
                        )
                    );
                }
            }

            List<Vector3> back = Polygon.Rectangle(bounds.xMin, bounds.yMin, bounds.xMax, bounds.yMax);
            List<Vector3> front = back.ConvertAll(point => point + (Vector3.forward * Settings.StoneDepth));
            var box = new List<List<Vector3>> { front };
            for (int i = 0; i < 4; i++)
            {
                int next = (i + 1) % 4;
                box.Add(new List<Vector3> { back[i], back[next], front[next], front[i] });
            }
            back.Reverse();
            box.Add(back);

            var mesh = new PlaneMesh(vertexColors: true);
            Color reference = Settings.StoneColor;
            foreach (Vector3 site in sites)
            {
                float variation = ((float)random.NextDouble() * 2f) - 1f;
                float brightness = 1f + (variation * Settings.StoneColorVariation);
                Color32 color = new Color(
                    reference.r * brightness,
                    reference.g * brightness,
                    reference.b * brightness,
                    reference.a
                );
                var cell = new List<List<Vector3>>(box);
                foreach (Vector3 neighbor in sites)
                {
                    Vector3 normal = (neighbor - site).normalized;
                    if (normal == Vector3.zero)
                    {
                        continue;
                    }

                    // The unshifted plane is equidistant from the two sites in 3D.
                    // Move it inward by half a joint to leave space between stones.
                    float limit = Vector3.Dot((site + neighbor) * 0.5f, normal) - (Settings.Joint * 0.5f);
                    Cut(cell, normal, limit);

                    if (cell.Count == 0)
                    {
                        break;
                    }
                }

                if (Settings.Bevel > 0f)
                {
                    BevelFront(cell);
                }

                foreach (List<Vector3> panel in panels)
                {
                    var piece = new List<List<Vector3>>(cell);
                    for (int i = 0; i < panel.Count && piece.Count > 0; i++)
                    {
                        Vector3 point = panel[i];
                        Vector3 normal = Polygon.Outward(point, panel[(i + 1) % panel.Count]);
                        Cut(piece, normal, Vector3.Dot(point, normal));
                    }
                    foreach (List<Vector3> face in piece)
                    {
                        mesh.AddFace(face, color: color);
                    }
                }
            }
            return mesh.Build("Wall stones");

            float JitteredCenter() => 0.5f + ((((float)random.NextDouble() * 2f) - 1f) * jitter);
        }

        private static void BevelFront(List<List<Vector3>> cell)
        {
            List<Vector3> front = cell.Find(face =>
                face.TrueForAll(point => Mathf.Abs(point.z - Settings.StoneDepth) <= Polygon.Epsilon)
            );
            if (front == null)
            {
                return;
            }

            Vector3 center = Vector3.zero;
            foreach (Vector3 point in front)
            {
                center += point;
            }

            center /= front.Count;

            // Leave room for a flat front even on narrow cells.
            float bevel = Mathf.Min(Settings.Bevel, Settings.StoneDepth * 0.5f);
            for (int i = 0; i < front.Count; i++)
            {
                Vector3 outward = Polygon.Outward(front[i], front[(i + 1) % front.Count]);
                if (outward != Vector3.zero)
                {
                    bevel = Mathf.Min(bevel, Vector3.Dot(front[i] - center, outward) * 0.5f);
                }
            }
            if (bevel <= Polygon.Epsilon)
            {
                return;
            }

            // A fixed angle confines each cut to the front edge, even when the side tilts.
            for (int i = 0; i < front.Count; i++)
            {
                Vector3 outward = Polygon.Outward(front[i], front[(i + 1) % front.Count]);
                if (outward == Vector3.zero)
                {
                    continue;
                }

                Vector3 normal = (outward + Vector3.forward).normalized;
                Vector3 bevelStart = front[i] - (bevel * Vector3.forward);
                Cut(cell, normal, Vector3.Dot(bevelStart, normal));
            }
        }

        private static void Cut(List<List<Vector3>> faces, Vector3 normal, float limit)
        {
            bool cutsCell = false;
            foreach (List<Vector3> face in faces)
            {
                foreach (Vector3 point in face)
                {
                    cutsCell |= Vector3.Dot(point, normal) > limit + Polygon.Epsilon;
                }
            }

            if (!cutsCell)
            {
                return;
            }

            var cap = new List<Vector3>();
            for (int i = faces.Count - 1; i >= 0; i--)
            {
                List<Vector3> clipped = Polygon.Clip(faces[i], normal, limit);
                if (clipped.Count < 3)
                {
                    faces.RemoveAt(i);
                }
                else
                {
                    faces[i] = clipped;
                }

                foreach (Vector3 point in clipped)
                {
                    if (
                        Mathf.Abs(Vector3.Dot(point, normal) - limit) <= Polygon.Epsilon
                        && !cap.Exists(other => (point - other).sqrMagnitude < 1e-10f)
                    )
                    {
                        cap.Add(point);
                    }
                }
            }
            if (cap.Count < 3 || faces.Count == 0)
            {
                return;
            }

            // Order the new face around the cut's outward normal.
            Vector3 center = Vector3.zero;
            foreach (Vector3 point in cap)
            {
                center += point;
            }

            center /= cap.Count;
            Vector3 axis = (cap[0] - center).normalized;
            Vector3 side = Vector3.Cross(normal, axis);
            cap.Sort((a, b) => Angle(a).CompareTo(Angle(b)));
            faces.Add(cap);

            float Angle(Vector3 point) =>
                Mathf.Atan2(Vector3.Dot(point - center, side), Vector3.Dot(point - center, axis));
        }
    }
}
