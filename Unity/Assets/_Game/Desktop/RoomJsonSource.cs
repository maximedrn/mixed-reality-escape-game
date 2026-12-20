using System;
using System.IO;
using Newtonsoft.Json;
using RoomGeneration;
using UnityEngine;

namespace Tohannic.Desktop
{
    // Reads the rectangular room format described in docs/environment/procedural/input.md.
    public static class RoomJsonSource
    {
        public static RoomGeometry Load(string path)
        {
            RoomFile file = JsonConvert.DeserializeObject<RoomFile>(File.ReadAllText(path));
            if (file == null || file.Floor == null || file.Floor.Length != 4 || !(file.Height > 0f))
            {
                throw new FormatException("Room JSON requires four floor corners and a positive height.");
            }

            var corners = new Vector3[4];
            for (int i = 0; i < corners.Length; i++)
            {
                corners[i] = FloorPoint(file.Floor[i]);
            }

            Vector3 x = corners[1] - corners[0];
            Vector3 z = corners[3] - corners[0];
            if (
                x.sqrMagnitude < 0.0001f
                || z.sqrMagnitude < 0.0001f
                || Mathf.Abs(Vector3.Dot(x.normalized, z.normalized)) > 0.001f
                || Vector3.Distance(corners[2], corners[1] + z) > 0.001f
                || Vector3.Cross(x, z).y >= 0f
            )
            {
                throw new FormatException("Room floor must be a rectangle in the documented contour order.");
            }

            var room = new RoomGeometry { Spawn = FloorPoint(file.Spawn) };
            room.Floors.Add(HorizontalPlane("Floor", corners, 0f, Quaternion.Euler(-90f, 0f, 0f)));
            room.Ceilings.Add(HorizontalPlane("Cross vault", corners, file.Height, Quaternion.Euler(90f, 0f, 0f)));
            for (int i = 0; i < corners.Length; i++)
            {
                Vector3 edge = corners[(i + 1) % corners.Length] - corners[i];
                Vector3 inward = Vector3.Cross(edge.normalized, Vector3.up);
                Pose frame = new Pose(corners[i], Quaternion.LookRotation(inward, Vector3.up));
                var wall = new WallGeometry(
                    PlaneGeometry.Rectangle($"Wall {i}", frame, new Rect(0f, 0f, edge.magnitude, file.Height))
                );
                room.Walls.Add(wall);
            }

            foreach (Opening opening in file.Openings ?? Array.Empty<Opening>())
            {
                if (opening.Type != "door")
                {
                    throw new FormatException("Room generation supports door openings.");
                }

                if (opening.Wall < 0 || opening.Wall >= room.Walls.Count)
                {
                    throw new FormatException("Door references an unknown wall.");
                }

                WallGeometry wall = room.Walls[opening.Wall];
                if (
                    !(opening.Width > 0f && opening.Height > 0f)
                    || opening.Offset < 0f
                    || opening.Bottom != 0f
                    || opening.Offset + opening.Width > wall.Surface.Rect.width
                    || opening.Height > file.Height
                )
                {
                    throw new FormatException("Door must fit its wall and start at floor level.");
                }

                Pose frame = new Pose(
                    wall.Surface.ToRoom(new Vector3(opening.Offset, opening.Bottom, 0f)),
                    wall.Surface.Frame.rotation
                );
                wall.Doors.Add(PlaneGeometry.Rectangle("Door", frame, new Rect(0f, 0f, opening.Width, opening.Height)));
            }

            return room;
        }

        private static Vector3 FloorPoint(float[] point)
        {
            if (point == null || point.Length != 2 || !float.IsFinite(point[0]) || !float.IsFinite(point[1]))
            {
                throw new FormatException("A floor point requires finite [x, z] coordinates.");
            }

            return new Vector3(point[0], 0f, point[1]);
        }

        private static PlaneGeometry HorizontalPlane(string name, Vector3[] corners, float height, Quaternion rotation)
        {
            Pose frame = new Pose(Vector3.up * height, rotation);
            var boundary = new Vector2[corners.Length];
            Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            for (int i = 0; i < corners.Length; i++)
            {
                boundary[i] = Quaternion.Inverse(rotation) * corners[i];
                min = Vector2.Min(min, boundary[i]);
                max = Vector2.Max(max, boundary[i]);
            }
            return new PlaneGeometry(name, frame, Rect.MinMaxRect(min.x, min.y, max.x, max.y), boundary);
        }

        private sealed class RoomFile
        {
            public float[][] Floor { get; set; }
            public float Height { get; set; }
            public float[] Spawn { get; set; }
            public Opening[] Openings { get; set; }
        }

        private sealed class Opening
        {
            public string Type { get; set; }
            public int Wall { get; set; }
            public float Offset { get; set; }
            public float Bottom { get; set; }
            public float Width { get; set; }
            public float Height { get; set; }
        }
    }
}
