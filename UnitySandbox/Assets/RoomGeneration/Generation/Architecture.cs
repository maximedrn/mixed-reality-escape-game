using System.Collections.Generic;
using UnityEngine;

namespace RoomGeneration
{
    internal static class Architecture
    {
        public static void Build(RoomLayout room, Vault vault, WallSurface[] walls,
            List<GeneratedMeshData> output)
        {
            if (Database.Ceiling.Ribs && vault.HasRise) Ribs(room, vault, output);
            if (Database.Architecture.Frames) Frames(room, walls, output);
            if (Database.Architecture.Entablature) Entablature(room, output);
            Doors(room, output);
        }

        private static void Ribs(RoomLayout room, Vault vault, List<GeneratedMeshData> output)
        {
            var ribs = new MeshBuilder();
            if (vault.Type == CeilingType.GothicVault)
            {
                Vector2 a = Vector2.zero;
                Vector2 b = new(room.Width, 0);
                Vector2 c = new(room.Width, room.Length);
                Vector2 d = new(0, room.Length);
                Rib(a, c);
                Rib(b, d);
                Rib(a, b, alongWall: true);
                Rib(b, c, alongWall: true);
                Rib(c, d, alongWall: true);
                Rib(d, a, alongWall: true);
            }
            else if (vault.Type == CeilingType.BarrelVault)
            {
                float run = vault.SpanX ? room.Length : room.Width;
                int bays = Mathf.Max(1, Mathf.CeilToInt(run / Database.Architecture.BarrelSpacing));
                for (int i = 1; i < bays; i++)
                {
                    float distance = run * i / bays;
                    if (vault.SpanX) Rib(new Vector2(0, distance), new Vector2(room.Width, distance));
                    else Rib(new Vector2(distance, 0), new Vector2(distance, room.Length));
                }
            }
            ribs.AddTo(output, "Architecture", "Ribs", finish: Database.Materials.MouldingFinish);

            void Rib(Vector2 start, Vector2 end, bool alongWall = false)
            {
                Vector2 line = end - start;
                Vector2 left = new Vector2(-line.y, line.x).normalized;
                float width = Database.Architecture.RibWidth;
                float depth = Database.Architecture.RibDepth;
                float leftOffset = alongWall ? 0f : -width * 0.5f;
                float rightOffset = alongWall ? width : width * 0.5f;
                for (int i = 0; i < Database.Architecture.RibSubdivisions; i++)
                {
                    float t0 = (float)i / Database.Architecture.RibSubdivisions;
                    float t1 = (float)(i + 1) / Database.Architecture.RibSubdivisions;
                    Vector2 a = start + line * t0;
                    Vector2 b = start + line * t1;
                    Vector3 p = Rail(a, leftOffset, depth);
                    Vector3 q = Rail(b, leftOffset, depth);
                    Vector3 r = Rail(b, rightOffset, depth);
                    Vector3 s = Rail(a, rightOffset, depth);
                    // Project the whole swept profile onto the same triangle planes as the stones.
                    vault.AddProjected(ribs, new List<Vector3> { p, q, r, s }, Database.Materials.Rib);
                    Flank(q, p);
                    Flank(s, r);
                    if (i == 0) Flank(p, s);
                    if (i == Database.Architecture.RibSubdivisions - 1) Flank(r, q);
                }

                Vector3 Rail(Vector2 point, float offset, float relief)
                {
                    point += left * offset;
                    return new Vector3(Mathf.Clamp(point.x, 0, room.Width), Mathf.Clamp(point.y, 0, room.Length), relief);
                }

                void Flank(Vector3 a, Vector3 b) =>
                    vault.AddProjected(ribs, new List<Vector3> { a, b, new(b.x, b.y), new(a.x, a.y) },
                        Database.Materials.Rib);
            }
        }

        private static void Entablature(RoomLayout room, List<GeneratedMeshData> output)
        {
            var mesh = new MeshBuilder();
            float height = Mathf.Min(Database.Architecture.EntablatureHeight, room.Height);
            float maxDepth = Mathf.Min(Database.Architecture.EntablatureDepth,
                Mathf.Min(room.Width, room.Length) * Database.Architecture.EntablatureDepthLimit);
            float bottom = room.Height - height;
            Color color = Database.Materials.Rib;
            Vector2[] profile = Database.Architecture.EntablatureProfile;

            for (int i = 0; i < room.Walls.Length; i++)
            {
                RoomLayout.Wall wall = room.Walls[i];
                RoomLayout.Wall previous = room.Walls[(i + room.Walls.Length - 1) % room.Walls.Length];
                RoomLayout.Wall next = room.Walls[(i + 1) % room.Walls.Length];
                var cuts = new List<Vector2>();
                foreach (Rect opening in wall.Openings)
                {
                    if (!CrossesBand(opening)) continue;
                    float left = opening.xMin < maxDepth ? 0f : opening.xMin;
                    float right = wall.Length - opening.xMax < maxDepth ? wall.Length : opening.xMax;
                    cuts.Add(new Vector2(left, right));
                }

                // A perpendicular wall can also project into a bay next to the corner.
                foreach (Rect opening in previous.Openings)
                    if (CrossesBand(opening) && previous.Length - opening.xMax < maxDepth)
                        cuts.Add(new Vector2(0, maxDepth));
                foreach (Rect opening in next.Openings)
                    if (CrossesBand(opening) && opening.xMin < maxDepth)
                        cuts.Add(new Vector2(wall.Length - maxDepth, wall.Length));

                cuts.Sort((a, b) => a.x.CompareTo(b.x));
                float start = 0;
                foreach (Vector2 cut in cuts)
                {
                    Sweep(start, cut.x);
                    start = Mathf.Max(start, cut.y);
                }
                Sweep(start, wall.Length);

                void Sweep(float from, float to)
                {
                    if (to - from <= Database.Geometry.Epsilon) return;
                    Vector2 a = Vector2.zero;
                    foreach (Vector2 b in profile)
                    {
                        Emit(new List<Vector3> { Point(from, a), Point(to, a), Point(to, b), Point(from, b) });
                        a = b;
                    }
                    Vector2 top = new(1, 0);
                    Emit(new List<Vector3> { Point(from, a), Point(to, a), Point(to, top), Point(from, top) });

                    if (from > 0) Cap(from, reverse: false);
                    if (to < wall.Length) Cap(to, reverse: true);
                }

                void Cap(float offset, bool reverse)
                {
                    // Fill the end in strips so the shaped cross-section need not be convex.
                    for (int j = 1; j < profile.Length; j++)
                    {
                        Vector2 a = profile[j - 1];
                        Vector2 b = profile[j];
                        Emit(new List<Vector3>
                        {
                            Point(offset, new Vector2(a.x, 0)), Point(offset, a),
                            Point(offset, b), Point(offset, new Vector2(b.x, 0))
                        }, reverse);
                    }
                }

                void Emit(List<Vector3> face, bool reverse = false)
                {
                    // Clip at the bisectors in wall coordinates. Both walls share the same 3D seam.
                    face = Polygon.Clip(face, new Vector3(-1, 0, 1), 0);
                    face = Polygon.Clip(face, new Vector3(1, 0, 1), wall.Length);
                    mesh.Face(face, p => wall.Point(p.x, p.y, p.z), color, wall.Reverse ^ reverse);
                }

                Vector3 Point(float u, Vector2 section) =>
                    new(u, bottom + section.x * height, section.y * maxDepth);
            }

            mesh.AddTo(output, "Architecture", "Entablature", finish: Database.Materials.MouldingFinish);

            bool CrossesBand(Rect opening) => opening.yMax > bottom && opening.yMin < room.Height;
        }

        private static void Frames(RoomLayout room, WallSurface[] surfaces, List<GeneratedMeshData> output)
        {
            var frames = new MeshBuilder();
            float width = Database.Architecture.FrameWidth;
            float depth = Database.Architecture.FrameDepth;
            if (Database.Generation.WallMasonry)
                depth += Database.Walls.Relief + Database.Walls.ReliefVariation;
            for (int i = 0; i < room.Walls.Length; i++)
            {
                RoomLayout.Wall wall = room.Walls[i];
                foreach (Rect opening in wall.Openings)
                {
                    float a = opening.xMin;
                    float b = opening.xMax;
                    float bottom = opening.yMin;
                    float top = opening.yMax;
                    Trim(a - width, bottom, a, top);
                    Trim(b, bottom, b + width, top);
                    Trim(a - width, top, b + width, top + width);
                    if (bottom > Database.Geometry.Epsilon)
                        Trim(a - width, bottom - width, b + width, bottom);
                }

                void Trim(float x0, float y0, float x1, float y1)
                {
                    var rect = Rect.MinMaxRect(x0, y0, x1, y1);
                    List<Vector3> trim = Polygon.Rectangle(x0, y0, x1, y1);
                    foreach (WallSurface.Panel panel in surfaces[i].Panels)
                    {
                        if (!rect.Overlaps(panel.Bounds)) continue;
                        List<Vector3> part = Polygon.Intersect(trim, panel.Points);
                        if (Polygon.Area(part) <= Database.Geometry.Epsilon * Database.Geometry.Epsilon) continue;
                        Color color = Database.Materials.Frame;
                        frames.Face(part, p => wall.Point(p.x, p.y, depth), color, wall.Reverse);
                        for (int edge = 0; edge < part.Count; edge++)
                        {
                            Vector3 p = part[edge];
                            Vector3 q = part[(edge + 1) % part.Count];
                            var flank = new List<Vector3> { p, q, new(q.x, q.y, depth), new(p.x, p.y, depth) };
                            frames.Face(flank, p3 => wall.Point(p3.x, p3.y, p3.z), color, wall.Reverse);
                        }
                    }
                }
            }
            frames.AddTo(output, "Architecture", "Frames", finish: Database.Materials.FrameFinish);
        }

        private static void Doors(RoomLayout room, List<GeneratedMeshData> output)
        {
            float depth = Mathf.Min(Database.Architecture.DoorThickness, Database.Walls.Thickness);
            float recess = Mathf.Clamp(Database.Architecture.DoorRecess, 0f, Database.Walls.Thickness - depth);
            Color wood = Database.Materials.DoorWood;
            foreach (RoomLayout.Wall wall in room.Walls)
            foreach (Rect opening in wall.DoorOpenings)
            {
                if (opening.width <= Database.Geometry.Epsilon || opening.height <= Database.Geometry.Epsilon) continue;
                float clearance = Mathf.Min(Database.Architecture.DoorClearance, Mathf.Min(opening.width, opening.height) * 0.1f);
                float width = opening.width - 2f * clearance;
                float height = opening.height - 2f * clearance;
                int boards = Mathf.Max(1, Mathf.RoundToInt(width / Database.Architecture.DoorPlankWidth));
                float pitch = width / boards;
                float joint = Mathf.Min(Database.Architecture.DoorJoint, Mathf.Min(pitch, depth) * 0.25f);
                var leaf = new MeshBuilder();
                float left = -width * 0.5f;
                for (int i = 0; i < boards; i++)
                {
                    float end = (i + 1) * pitch - width * 0.5f;
                    float seam = i + 1 < boards ? joint * 0.5f : 0f;
                    Color board = i % 2 == 0 ? wood : wood * (1f - Database.Materials.DoorPlankVariation);
                    Strip(left, end - seam, depth, board);
                    if (seam > 0) Strip(end - seam, end + seam, depth - 2f * joint, wood * Database.Materials.DoorJointTint);
                    left = end + seam;
                }

                // The leaf sits inside the reveal. It is visual only, so the physical passage stays clear.
                leaf.AddTo(output, "Architecture", "Wooden door");
                output[^1].Position = wall.Point(opening.center.x, opening.center.y, -recess - depth * 0.5f);
                output[^1].Rotation = Quaternion.LookRotation(Vector3.Cross(wall.Tangent, Vector3.up));

                void Strip(float from, float to, float thickness, Color color) =>
                    leaf.Box(Vector3.right * ((from + to) * 0.5f), new Vector3(to - from, height, thickness), color);
            }
        }
    }
}
