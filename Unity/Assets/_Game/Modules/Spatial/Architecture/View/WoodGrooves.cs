namespace Project.Spatial.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using Project.Core.Configuration;
    using UnityEngine;

    /// <summary>
    /// Carves separate beveled boards, grain and weathered cuts into fitted
    /// timber faces.
    /// </summary>
    internal static class WoodGrooves
    {
        /// <summary>
        /// Carves a triangle into beveled boards and weathered grain while
        /// preserving curved or unsuitable faces.
        /// </summary>
        /// <param name="a">The A input.</param>
        /// <param name="b">The B input.</param>
        /// <param name="c">The C input.</param>
        /// <param name="part">The part.</param>
        /// <param name="segment">The segment.</param>
        /// <param name="emit">The emit.</param>
        /// <returns>Whether the stated condition holds.</returns>
        internal static bool Carve(
            Vertex a,
            Vertex b,
            Vertex c,
            Bounds part,
            float segment,
            Action<Vertex, Vertex, Vertex> emit
        )
        {
            Vector3 face = Vector3.Cross(
                b.Position - a.Position,
                c.Position - a.Position
            );
            if (
                face.sqrMagnitude
                < GameConfiguration.Float(SettingId.Room_Wood_Carve_Value)
            )
            {
                return false;
            }

            Vector3 normal = face.normalized;
            Vector3 abs = new(
                Mathf.Abs(normal.x),
                Mathf.Abs(normal.y),
                Mathf.Abs(normal.z)
            );
            int perpendicular = (abs.x >= abs.y && abs.x >= abs.z) switch
            {
                true => 0,
                false when abs.y >= abs.z => 1,
                false => GameConfiguration.Integer(
                    SettingId.Room_Wood_Carve_Perpendicular
                ),
            };
            if (
                abs[perpendicular]
                < GameConfiguration.Float(SettingId.Room_Wood_Carve_Value2)
            )
            {
                // Preserve the model's chamfers and curved details.
                return false;
            }

            int longitudinal =
                (perpendicular + 1)
                % GameConfiguration.Integer(
                    SettingId.Room_Wood_Carve_Longitudinal
                );
            int across =
                (
                    perpendicular
                    + GameConfiguration.Integer(
                        SettingId.Room_Wood_Carve_Across
                    )
                )
                % GameConfiguration.Integer(SettingId.Room_Wood_Carve_Across2);
            if (part.size[across] > part.size[longitudinal])
            {
                (longitudinal, across) = (across, longitudinal);
            }

            if (
                part.size[longitudinal]
                    < GameConfiguration.Float(SettingId.Room_Wood_Carve_Value3)
                || part.size[across]
                    < GameConfiguration.Float(SettingId.Room_Wood_Carve_Value4)
            )
            {
                return false;
            }

            bool panel =
                part.size[across]
                    >= GameConfiguration.Float(SettingId.Room_Wood_Carve_Panel)
                && part.size[longitudinal]
                    >= GameConfiguration.Float(
                        SettingId.Room_Wood_Carve_Panel2
                    );
            float depthInput =
                part.size[perpendicular]
                * GameConfiguration.Float(SettingId.Room_Wood_Carve_Depth3);
            float depth = Mathf.Min(
                panel
                    ? GameConfiguration.Float(SettingId.Room_Wood_Carve_Depth)
                    : GameConfiguration.Float(SettingId.Room_Wood_Carve_Depth2),
                depthInput
            );
            if (
                depth
                < GameConfiguration.Float(SettingId.Room_Wood_Carve_Value5)
            )
            {
                return false;
            }

            float spacing = panel
                ? GameConfiguration.Float(SettingId.Room_Wood_Carve_Spacing)
                : GameConfiguration.Float(SettingId.Room_Wood_Carve_Spacing2);
            Vector3 min = Vector3.Min(
                a.Position,
                Vector3.Min(b.Position, c.Position)
            );
            Vector3 max = Vector3.Max(
                a.Position,
                Vector3.Max(b.Position, c.Position)
            );
            float origin = part.min[across];
            int first = Mathf.FloorToInt((min[across] - origin) / spacing);
            int last = Mathf.FloorToInt((max[across] - origin) / spacing);
            List<Vertex> band = new List<Vertex>(
                GameConfiguration.Integer(SettingId.Room_Wood_Carve_Band)
            );
            List<Vertex> polygon = new List<Vertex>(
                GameConfiguration.Integer(SettingId.Room_Wood_Carve_Polygon)
            );
            List<Vertex> buffer = new List<Vertex>(
                GameConfiguration.Integer(SettingId.Room_Wood_Carve_Buffer)
            );

            CarveBands(
                (a, b, c),
                (part, normal, longitudinal, across, panel, depth, segment),
                (origin, spacing, first, last),
                (band, polygon, buffer),
                emit
            );
            return true;
        }

        /// <summary>
        /// Builds the repeating board profile and carves each strip
        /// intersecting the source triangle.
        /// </summary>
        /// <param name="triangle">The triangle.</param>
        /// <param name="carving">The carving.</param>
        /// <param name="range">The range.</param>
        /// <param name="buffers">The buffers.</param>
        /// <param name="emit">The emit.</param>
        private static void CarveBands(
            (Vertex A, Vertex B, Vertex C) triangle,
            (
                Bounds Part,
                Vector3 Normal,
                int Longitudinal,
                int Across,
                bool Panel,
                float Depth,
                float Segment
            ) carving,
            (float Origin, float Spacing, int First, int Last) range,
            (
                List<Vertex> Band,
                List<Vertex> Polygon,
                List<Vertex> Buffer
            ) buffers,
            Action<Vertex, Vertex, Vertex> emit
        )
        {
            (float origin, float spacing, int first, int last) = range;
            for (int cell = first; cell <= last; cell++)
            {
                (float[] Edges, float[] Levels) profile = CreateBoardProfile(
                    cell,
                    origin,
                    spacing,
                    carving
                );
                for (int strip = 0; strip < profile.Edges.Length - 1; strip++)
                {
                    CarveStrip(
                        triangle,
                        carving,
                        buffers,
                        profile,
                        strip,
                        emit
                    );
                }
            }
        }

        /// <summary>
        /// Computes the alternating board joints, bevels and narrow grain cuts.
        /// </summary>
        /// <param name="cell">The cell.</param>
        /// <param name="origin">The origin.</param>
        /// <param name="spacing">The spacing.</param>
        /// <param name="carving">The carving.</param>
        /// <returns>The cross-section edge positions and depths.</returns>
        private static (float[] Edges, float[] Levels) CreateBoardProfile(
            int cell,
            float origin,
            float spacing,
            (
                Bounds Part,
                Vector3 Normal,
                int Longitudinal,
                int Across,
                bool Panel,
                float Depth,
                float Segment
            ) carving
        )
        {
            bool panel = carving.Panel;
            float depth = carving.Depth;
            int across = carving.Across;
            float begin = origin + (cell * spacing);
            float variation = Mathf.Repeat(
                Mathf.Sin(
                    (
                        cell
                        * GameConfiguration.Float(
                            SettingId.Room_Wood_Carve_Variation
                        )
                    )
                        + (
                            across
                            * GameConfiguration.Float(
                                SettingId.Room_Wood_Carve_Variation2
                            )
                        )
                )
                    * GameConfiguration.Float(
                        SettingId.Room_Wood_Carve_Variation3
                    ),
                1f
            );
            float center =
                begin
                + (
                    spacing
                    * (
                        GameConfiguration.Float(
                            SettingId.Room_Wood_Carve_Center
                        )
                        + (
                            variation
                            * GameConfiguration.Float(
                                SettingId.Room_Wood_Carve_Center2
                            )
                        )
                    )
                );
            float halfWidth = Mathf.Lerp(
                GameConfiguration.Float(SettingId.Room_Wood_Carve_HalfWidth),
                GameConfiguration.Float(SettingId.Room_Wood_Carve_HalfWidth2),
                variation
            );
            float grainDepth = panel switch
            {
                true => Mathf.Min(
                    depth
                        * GameConfiguration.Float(
                            SettingId.Room_Wood_Carve_GrainDepth
                        ),
                    GameConfiguration.Float(
                        SettingId.Room_Wood_Carve_GrainDepth2
                    )
                ),
                false => depth,
            };
            float joint = panel
                ? GameConfiguration.Float(SettingId.Room_Wood_Carve_Joint)
                : 0f;
            float bevel = panel
                ? GameConfiguration.Float(SettingId.Room_Wood_Carve_Bevel)
                : 0f;

            // The deep, flat-bottomed seam separates boards; narrower cuts
            // expose the grain.
            // Every profile station is an actual edge in the mesh.
            float[] edges = panel
                ? new[]
                {
                    begin,
                    begin + joint,
                    begin + bevel,
                    center - halfWidth,
                    center,
                    center + halfWidth,
                    begin + spacing - bevel,
                    begin + spacing - joint,
                    begin + spacing,
                }
                : new[]
                {
                    begin,
                    center - halfWidth,
                    center,
                    center + halfWidth,
                    begin + spacing,
                };
            float[] levels = panel
                ? new[]
                {
                    depth,
                    depth,
                    0f,
                    GameConfiguration.Float(SettingId.Room_Wood_Carve_Levels)
                        * depth,
                    grainDepth,
                    GameConfiguration.Float(SettingId.Room_Wood_Carve_Levels2)
                        * depth,
                    0f,
                    depth,
                    depth,
                }
                : new[] { 0f, 0f, grainDepth, 0f, 0f };

            return (edges, levels);
        }

        /// <summary>
        /// Clips the source triangle to the current grain strip and processes
        /// its lengthwise spans.
        /// </summary>
        /// <param name="triangle">The triangle.</param>
        /// <param name="carving">The carving.</param>
        /// <param name="buffers">The buffers.</param>
        /// <param name="profile">The profile.</param>
        /// <param name="strip">The strip.</param>
        /// <param name="emit">The emit.</param>
        private static void CarveStrip(
            (Vertex A, Vertex B, Vertex C) triangle,
            (
                Bounds Part,
                Vector3 Normal,
                int Longitudinal,
                int Across,
                bool Panel,
                float Depth,
                float Segment
            ) carving,
            (
                List<Vertex> Band,
                List<Vertex> Polygon,
                List<Vertex> Buffer
            ) buffers,
            (float[] Edges, float[] Levels) profile,
            int strip,
            Action<Vertex, Vertex, Vertex> emit
        )
        {
            (Vertex a, Vertex b, Vertex c) = triangle;
            Bounds part = carving.Part;
            int across = carving.Across;
            int longitudinal = carving.Longitudinal;
            float segment = carving.Segment;
            (List<Vertex> band, List<Vertex> _, List<Vertex> buffer) = buffers;
            float[] edges = profile.Edges;
            band.Clear();
            band.Add(a);
            band.Add(b);
            band.Add(c);
            Clip(band, buffer, across, edges[strip], true);
            Clip(buffer, band, across, edges[strip + 1], false);
            if (
                band.Count
                < GameConfiguration.Integer(SettingId.Room_Wood_Carve_Value6)
            )
            {
                return;
            }

            float low = float.PositiveInfinity,
                high = float.NegativeInfinity;
            foreach (Vertex v in band)
            {
                low = Mathf.Min(low, v.Position[longitudinal]);
                high = Mathf.Max(high, v.Position[longitudinal]);
            }

            float lengthOrigin = part.min[longitudinal];
            int firstSegment = Mathf.FloorToInt((low - lengthOrigin) / segment);
            int lastSegment = Mathf.FloorToInt((high - lengthOrigin) / segment);
            for (int span = firstSegment; span <= lastSegment; span++)
            {
                CarveSpan(
                    carving,
                    buffers,
                    profile,
                    strip,
                    lengthOrigin + (span * segment),
                    emit
                );
            }
        }

        /// <summary>
        /// Displaces the clipped span vertices by the weathered grain relief
        /// and emits its triangles.
        /// </summary>
        /// <param name="carving">The carving.</param>
        /// <param name="buffers">The buffers.</param>
        /// <param name="profile">The profile.</param>
        /// <param name="strip">The strip.</param>
        /// <param name="from">The from.</param>
        /// <param name="emit">The emit.</param>
        private static void CarveSpan(
            (
                Bounds Part,
                Vector3 Normal,
                int Longitudinal,
                int Across,
                bool Panel,
                float Depth,
                float Segment
            ) carving,
            (
                List<Vertex> Band,
                List<Vertex> Polygon,
                List<Vertex> Buffer
            ) buffers,
            (float[] Edges, float[] Levels) profile,
            int strip,
            float from,
            Action<Vertex, Vertex, Vertex> emit
        )
        {
            (
                Bounds part,
                Vector3 normal,
                int longitudinal,
                int across,
                bool panel,
                float depth,
                float segment
            ) = carving;
            (List<Vertex> band, List<Vertex> polygon, List<Vertex> buffer) =
                buffers;
            (float[] edges, float[] levels) = profile;
            Clip(band, buffer, longitudinal, from, true);
            Clip(buffer, polygon, longitudinal, from + segment, false);
            if (
                polygon.Count
                < GameConfiguration.Integer(SettingId.Room_Wood_Carve_Value7)
            )
            {
                return;
            }

            for (int i = 0; i < polygon.Count; i++)
            {
                Vertex vertex = polygon[i];
                Vector3 p = vertex.Position;
                float cross = Mathf.InverseLerp(
                    edges[strip],
                    edges[strip + 1],
                    p[across]
                );
                float groove = Mathf.Lerp(
                    levels[strip],
                    levels[strip + 1],
                    cross
                );
                float edgeDistance = Mathf.Min(
                    p[across] - part.min[across],
                    part.max[across] - p[across],
                    p[longitudinal] - part.min[longitudinal],
                    part.max[longitudinal] - p[longitudinal]
                );
                float taper = Mathf.Clamp01(
                    edgeDistance
                        / GameConfiguration.Float(
                            SettingId.Room_Wood_Carve_Taper
                        )
                );
                float fibreInput =
                    p[across]
                    * GameConfiguration.Float(SettingId.Room_Wood_Carve_Fibre2);
                float fibre = Mathf.PerlinNoise(
                    p[longitudinal]
                        * GameConfiguration.Float(
                            SettingId.Room_Wood_Carve_Fibre
                        ),
                    fibreInput
                );
                float chipInput =
                    (
                        fibre
                        - GameConfiguration.Float(
                            SettingId.Room_Wood_Carve_Chip
                        )
                    )
                    / GameConfiguration.Float(SettingId.Room_Wood_Carve_Chip2);
                float chip = Mathf.Pow(
                    Mathf.Max(0f, chipInput),
                    GameConfiguration.Float(SettingId.Room_Wood_Carve_Chip3)
                );
                float weathering = panel switch
                {
                    true => GameConfiguration.Float(
                        SettingId.Room_Wood_Carve_Weathering
                    )
                        + (
                            GameConfiguration.Float(
                                SettingId.Room_Wood_Carve_Weathering2
                            ) * fibre
                        ),
                    false => GameConfiguration.Float(
                        SettingId.Room_Wood_Carve_Weathering3
                    )
                        + (
                            GameConfiguration.Float(
                                SettingId.Room_Wood_Carve_Weathering4
                            ) * fibre
                        ),
                };

                // Uneven board faces and localized gouges stay within the
                // measured volume.
                float wear = panel switch
                {
                    true => (
                        GameConfiguration.Float(SettingId.Room_Wood_Carve_Wear)
                        + (
                            chip
                            * GameConfiguration.Float(
                                SettingId.Room_Wood_Carve_Wear2
                            )
                        )
                    ) * depth,
                    false => 0f,
                };
                polygon[i] = vertex.WithPosition(
                    p
                        - (
                            normal
                            * (
                                Mathf.Min(depth, (groove * weathering) + wear)
                                * taper
                            )
                        )
                );
            }

            EmitPolygon(polygon, emit);
        }

        /// <summary>
        /// Triangulates the clipped relief polygon with its geometric face
        /// normals.
        /// </summary>
        /// <param name="polygon">The polygon.</param>
        /// <param name="emit">The emit.</param>
        private static void EmitPolygon(
            List<Vertex> polygon,
            Action<Vertex, Vertex, Vertex> emit
        )
        {
            for (int i = 1; i + 1 < polygon.Count; i++)
            {
                Vertex p = polygon[0],
                    q = polygon[i],
                    r = polygon[i + 1];
                Vector3 reliefNormal = Vector3.Cross(
                    q.Position - p.Position,
                    r.Position - p.Position
                );
                if (
                    reliefNormal.sqrMagnitude
                    < GameConfiguration.Float(SettingId.Room_Wood_Carve_Value8)
                )
                {
                    continue;
                }

                reliefNormal.Normalize();
                emit(
                    p.WithNormal(reliefNormal),
                    q.WithNormal(reliefNormal),
                    r.WithNormal(reliefNormal)
                );
            }
        }

        /// <summary>Clips.</summary>
        /// <param name="input">The input.</param>
        /// <param name="output">The output.</param>
        /// <param name="axis">The axis.</param>
        /// <param name="boundary">The boundary.</param>
        /// <param name="above">Whether to use above.</param>
        private static void Clip(
            List<Vertex> input,
            List<Vertex> output,
            int axis,
            float boundary,
            bool above
        )
        {
            output.Clear();
            if (input.Count == 0)
            {
                return;
            }

            float sign = above ? 1f : -1f;
            Vertex previous = input[input.Count - 1];
            float previousDistance =
                (previous.Position[axis] - boundary) * sign;
            foreach (Vertex point in input)
            {
                float distance = (point.Position[axis] - boundary) * sign;
                if ((previousDistance >= 0f) != (distance >= 0f))
                {
                    output.Add(
                        Vertex.Lerp(
                            previous,
                            point,
                            previousDistance / (previousDistance - distance)
                        )
                    );
                }

                if (distance >= 0f)
                {
                    output.Add(point);
                }

                previous = point;
                previousDistance = distance;
            }
        }

        /// <summary>Represents vertex data.</summary>
        internal readonly struct Vertex
        {
            /// <summary>Stores the position.</summary>
            public readonly Vector3 Position;

            /// <summary>Stores the normal.</summary>
            public readonly Vector3 Normal;

            /// <summary>Stores the UV.</summary>
            public readonly Vector2 UV;

            /// <summary>Stores the color.</summary>
            public readonly Color32 Color;

            /// <summary>
            /// Initializes a new instance of the <see cref="Vertex"/> struct.
            /// </summary>
            /// <param name="position">
            /// The position used by the operation.
            /// </param>
            /// <param name="normal">The surface normal.</param>
            /// <param name="uv">The UV.</param>
            /// <param name="color">The color.</param>
            public Vertex(
                Vector3 position,
                Vector3 normal,
                Vector2 uv,
                Color32 color
            )
            {
                this.Position = position;
                this.Normal = normal;
                this.UV = uv;
                this.Color = color;
            }

            /// <summary>Computes lerp.</summary>
            /// <param name="a">The A input.</param>
            /// <param name="b">The B input.</param>
            /// <param name="t">The interpolation parameter.</param>
            /// <returns>The resulting vertex.</returns>
            public static Vertex Lerp(Vertex a, Vertex b, float t) =>
                new(
                    Vector3.LerpUnclamped(a.Position, b.Position, t),
                    Vector3.LerpUnclamped(a.Normal, b.Normal, t).normalized,
                    Vector2.LerpUnclamped(a.UV, b.UV, t),
                    Color32.Lerp(a.Color, b.Color, t)
                );

            /// <summary>Computes with position.</summary>
            /// <param name="position">
            /// The position used by the operation.
            /// </param>
            /// <returns>The resulting vertex.</returns>
            public Vertex WithPosition(Vector3 position) =>
                new(position, this.Normal, this.UV, this.Color);

            /// <summary>Computes with normal.</summary>
            /// <param name="normal">The surface normal.</param>
            /// <returns>The resulting vertex.</returns>
            public Vertex WithNormal(Vector3 normal) =>
                new(this.Position, normal, this.UV, this.Color);
        }
    }
}
