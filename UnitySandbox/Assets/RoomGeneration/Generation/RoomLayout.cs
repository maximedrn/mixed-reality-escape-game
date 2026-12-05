using System.Collections.Generic;
using UnityEngine;

namespace RoomGeneration
{
    internal sealed class RoomLayout
    {
        public readonly Vector3 Origin;
        public readonly Vector3 AxisX;
        public readonly Vector3 AxisZ;
        public readonly float Width;
        public readonly float Length;
        public readonly float Height;
        public readonly float Perimeter;
        public readonly Wall[] Walls = new Wall[4];

        public RoomLayout(RoomData room)
        {
            RoomValidator.Validate(room);
            Vector3[] corners = room.Floor.Contour;
            if (corners.Length != 4 || room.Walls.Length != 4)
                throw new RoomValidationException("Procedural generation requires four rectangular sides.");
            Origin = corners[0];
            AxisX = (corners[1] - Origin).normalized;
            AxisZ = (corners[3] - Origin).normalized;
            Width = Vector3.Distance(corners[1], Origin);
            Length = Vector3.Distance(corners[3], Origin);
            Height = room.Walls[0].Height;
            float tolerance = Database.Geometry.RoomTolerance;
            if (Mathf.Abs(Origin.y) > tolerance || Mathf.Abs(Vector3.Dot(AxisX, AxisZ)) > tolerance ||
                Vector3.Distance(corners[2], corners[1] + corners[3] - Origin) > tolerance)
                throw new RoomValidationException("Floor corners must form a rectangle at Y = 0.");
            if (Mathf.Max(Width, Length, Height) > Database.Generation.MaximumSpan ||
                Mathf.Min(Width, Length, Height) <= tolerance ||
                room.Openings.Length > Database.Generation.MaximumOpenings)
                throw new RoomValidationException("Room dimensions or opening count exceed generation limits.");

            Vector3 center = Point(Width * 0.5f, 0, Length * 0.5f);
            for (int i = 0; i < Walls.Length; i++)
            {
                Vector3 start = corners[i];
                Vector3 end = corners[(i + 1) % Walls.Length];
                var wall = new Wall(start, end, center, Perimeter);
                Walls[i] = wall;
                Perimeter += wall.Length;
                bool wallMatched = false;
                // Opening offsets refer to the supplied wall direction, which may be reversed.
                for (int j = 0; j < room.Walls.Length; j++)
                {
                    WallData input = room.Walls[j];
                    bool forward = Near(start, input.Start) && Near(end, input.End);
                    bool backward = Near(start, input.End) && Near(end, input.Start);
                    if (!forward && !backward) continue;
                    if (wallMatched || Mathf.Abs(Height - input.Height) > tolerance)
                        throw new RoomValidationException("Each side requires a unique wall at the common spring height.");
                    wallMatched = true;
                    foreach (OpeningData opening in room.Openings)
                    {
                        if (opening.WallIndex != j) continue;
                        float x = forward ? opening.Offset : wall.Length - opening.Offset - opening.Width;
                        Rect bounds = Rect.MinMaxRect(Mathf.Max(0, x), opening.Bottom,
                            Mathf.Min(wall.Length, x + opening.Width), Mathf.Min(Height, opening.Bottom + opening.Height));
                        wall.Openings.Add(bounds);
                        if (opening.Kind == OpeningKind.Door) wall.DoorOpenings.Add(bounds);
                    }
                }
                if (!wallMatched)
                    throw new RoomValidationException("Walls must match the successive edges of the rectangle.");
                wall.SetMiterReach();
            }

            bool Near(Vector3 a, Vector3 b) => (a - b).sqrMagnitude <= tolerance * tolerance;
        }

        public Vector3 Point(float x, float y, float z) => Origin + AxisX * x + Vector3.up * y + AxisZ * z;

        internal sealed class Wall
        {
            public readonly Vector3 Start;
            public readonly Vector3 Tangent;
            public readonly Vector3 Inside;
            public readonly float Length;
            public readonly float Offset;
            public readonly List<Rect> Openings = new();
            public readonly List<Rect> DoorOpenings = new();
            private float leftReach;
            private float rightReach;
            public bool Reverse => Vector3.Dot(Vector3.Cross(Tangent, Vector3.up), Inside) < 0;

            public Wall(Vector3 start, Vector3 end, Vector3 center, float offset)
            {
                Start = start;
                Tangent = (end - start).normalized;
                Length = Vector3.Distance(start, end);
                Offset = offset;
                Vector3 normal = Vector3.Cross(Tangent, Vector3.up);
                Inside = Vector3.Dot(normal, center - start) < 0 ? -normal : normal;
            }

            public Vector3 Point(float x, float y, float depth = 0) =>
                Start + Tangent * x + Vector3.up * y + Inside * depth;

            public void SetMiterReach()
            {
                leftReach = Mathf.Min(Database.Walls.MiterReach, Length * 0.5f);
                rightReach = leftReach;
                foreach (Rect opening in Openings)
                {
                    float leftEdge = opening.xMin > Database.Geometry.Epsilon ? opening.xMin : opening.xMax;
                    float rightEdge = Length - opening.xMax;
                    if (rightEdge <= Database.Geometry.Epsilon) rightEdge = Length - opening.xMin;
                    if (leftEdge > Database.Geometry.Epsilon) leftReach = Mathf.Min(leftReach, leftEdge);
                    if (rightEdge > Database.Geometry.Epsilon) rightReach = Mathf.Min(rightReach, rightEdge);
                }
            }

            public Vector3 Miter(Vector3 point)
            {
                // Both walls map their common cut to the bisector. Fade the shift before apertures.
                float shift = Mathf.Clamp01(1f - point.x / leftReach)
                    - Mathf.Clamp01(1f - (Length - point.x) / rightReach);
                return Point(point.x + shift * point.z, point.y, point.z);
            }
        }
    }

    // One triangulation serves the shell, height sampling, tympans and relief projection.
    internal sealed class Vault
    {
        private readonly RoomLayout room;
        private readonly float[,] heights;
        public readonly int Divisions;
        public readonly float StepX;
        public readonly float StepZ;
        public readonly CeilingType Type;
        public bool HasRise => Type != CeilingType.Flat && Database.Ceiling.MaximumHeight > room.Height;
        public bool SpanX => room.Width <= room.Length;
        public bool Reverse => Vector3.Dot(Vector3.Cross(room.AxisX, room.AxisZ), Vector3.down) < 0;

        public Vault(RoomLayout room, CeilingType type)
        {
            this.room = room;
            Type = type;
            Divisions = type == CeilingType.Flat ? 2 : Database.Ceiling.Subdivisions + Database.Ceiling.Subdivisions % 2;
            StepX = room.Width / Divisions;
            StepZ = room.Length / Divisions;
            heights = new float[Divisions + 1, Divisions + 1];
            float rise = Mathf.Max(0, Database.Ceiling.MaximumHeight - room.Height);
            for (int z = 0; z <= Divisions; z++)
            for (int x = 0; x <= Divisions; x++)
            {
                float acrossX = Arch(Mathf.Abs(2f * x / Divisions - 1f));
                float acrossZ = Arch(Mathf.Abs(2f * z / Divisions - 1f));
                // The maximum of the two barrels switches on the normalized diagonals.
                float height = type switch
                {
                    CeilingType.GothicVault => Mathf.Max(acrossX, acrossZ),
                    CeilingType.BarrelVault => SpanX ? acrossX : acrossZ,
                    _ => 0
                };
                heights[x, z] = room.Height + rise * height;
            }
        }

        private static float Arch(float t)
        {
            float d = 2f * Database.Ceiling.Sharpness;
            return Mathf.Sqrt(Mathf.Max(0f, (1f - t) * (1f + t + 2f * d) / (1f + 2f * d)));
        }

        private bool RisingDiagonal(int x, int z) => Type != CeilingType.GothicVault || x + z != Divisions - 1;

        public void Cell(int x, int z, out VaultTriangle first, out VaultTriangle second)
        {
            Vector3 a = Vertex(x, z);
            Vector3 b = Vertex(x + 1, z);
            Vector3 c = Vertex(x + 1, z + 1);
            Vector3 d = Vertex(x, z + 1);
            if (RisingDiagonal(x, z))
            {
                first = new VaultTriangle(a, b, c);
                second = new VaultTriangle(a, c, d);
            }
            else
            {
                first = new VaultTriangle(a, b, d);
                second = new VaultTriangle(b, c, d);
            }
        }

        private Vector3 Vertex(int x, int z) => new(x * StepX, z * StepZ, heights[x, z]);

        public float EdgeHeight(int wall, int sample) => wall switch
        {
            0 => heights[sample, 0],
            1 => heights[Divisions, sample],
            2 => heights[Divisions - sample, Divisions],
            _ => heights[0, Divisions - sample]
        };

        private int CellIndex(float value, float step) => Mathf.Clamp(Mathf.FloorToInt(value / step), 0, Divisions - 1);

        public Vector3 Project(Vector3 point, VaultTriangle triangle) =>
            room.Point(point.x, triangle.HeightAt(point) - point.z, point.y);

        public void AddProjected(MeshBuilder mesh, List<Vector3> face, Color color)
        {
            VisitTriangles(Polygon.Bounds(face), triangle =>
                mesh.Face(Polygon.Intersect(face, triangle.Boundary()), point => Project(point, triangle), color, Reverse));
        }

        public void VisitTriangles(Rect bounds, System.Action<VaultTriangle> visit)
        {
            int x0 = CellIndex(bounds.xMin, StepX);
            int x1 = CellIndex(bounds.xMax, StepX);
            int z0 = CellIndex(bounds.yMin, StepZ);
            int z1 = CellIndex(bounds.yMax, StepZ);
            for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
            {
                Cell(x, z, out VaultTriangle first, out VaultTriangle second);
                visit(first);
                visit(second);
            }
        }

        public readonly struct VaultTriangle
        {
            public readonly Vector3 A;
            public readonly Vector3 B;
            public readonly Vector3 C;
            public VaultTriangle(Vector3 a, Vector3 b, Vector3 c)
            {
                A = a;
                B = b;
                C = c;
            }

            public List<Vector3> Boundary() => new() { A, B, C };

            public float HeightAt(Vector2 point)
            {
                // Interpolate on the emitted triangle so relief follows the actual vault.
                Vector3 plane = Vector3.Cross(B - A, C - A);
                return A.z - (plane.x * (point.x - A.x) + plane.y * (point.y - A.y)) / plane.z;
            }
        }
    }
}
