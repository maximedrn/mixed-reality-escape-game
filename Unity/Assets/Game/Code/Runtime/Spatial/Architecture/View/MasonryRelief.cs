namespace Project.Spatial.Infrastructure
{
    using System.Collections.Generic;
    using Project.Core.Configuration;
    using Project.Spatial.Constants;
    using UnityEngine;
    using UnityEngine.Rendering;

    /// <summary>
    /// Clips metric, beveled stone blocks to the actual surface mesh, including
    /// its holes.
    /// </summary>
    internal static class MasonryRelief
    {
        /// <summary>Attaches.</summary>
        /// <param name="backing">The backing.</param>
        /// <param name="source">The input to read or transform.</param>
        /// <param name="stone">The stone.</param>
        /// <param name="mortar">The mortar.</param>
        /// <param name="inward">The inward.</param>
        /// <param name="dimensions">
        /// The stone spacing and relief depth in meters.
        /// </param>
        /// <param name="flagstones">Whether to use flagstones.</param>
        /// <returns>The resulting mesh renderer.</returns>
        internal static MeshRenderer Attach(
            MeshRenderer backing,
            Mesh source,
            Material stone,
            Material mortar,
            Vector3 inward,
            (float Spacing, float Depth) dimensions,
            bool flagstones = false
        )
        {
            if (!stone || !mortar)
            {
                return null;
            }

            Vector3 direction = backing.transform.InverseTransformDirection(
                inward
            );
            Mesh relief = Build(
                source,
                direction,
                dimensions.Spacing,
                dimensions.Depth,
                flagstones
            );
            if (!relief)
            {
                return null;
            }

            GameObject blocks = new GameObject(
                MasonryReliefConstants.BeveledStoneBlocks
            );
            blocks.transform.SetParent(backing.transform, false);
            blocks.AddComponent<MeshFilter>().sharedMesh = relief;
            MeshRenderer renderer = blocks.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = stone;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
            backing.sharedMaterial = mortar;

            // The mortar stays as a continuous backing and receives shadows
            // from the raised stones.
            backing.shadowCastingMode = ShadowCastingMode.On;
            backing.receiveShadows = true;
            return renderer;
        }

        /// <summary>
        /// Builds the masonry relief from the supplied inputs.
        /// </summary>
        /// <param name="source">The input to read or transform.</param>
        /// <param name="inward">The inward.</param>
        /// <param name="spacing">The spacing.</param>
        /// <param name="depth">The depth.</param>
        /// <param name="flagstones">Whether to use flagstones.</param>
        /// <returns>The resulting mesh.</returns>
        internal static Mesh Build(
            Mesh source,
            Vector3 inward,
            float spacing,
            float depth,
            bool flagstones
        )
        {
            Vector3[] positions = source.vertices;
            Vector3[] normals = source.normals;
            Vector2[] uv = source.uv;
            int[] indices = source.triangles;
            if (
                uv.Length != positions.Length
                || normals.Length != positions.Length
            )
            {
                return null;
            }

            ReliefGeometry geometry = new ReliefGeometry();
            Dictionary<(int X, int Y), Stone> tiles =
                new Dictionary<(int, int), Stone>();
            for (
                int i = 0;
                i + MasonryReliefConstants.BuildValue < indices.Length;
                i += MasonryReliefConstants.BuildI
            )
            {
                int a = indices[i];
                int b = indices[i + 1];
                int c = indices[i + MasonryReliefConstants.BuildValue];
                SurfaceTriangle triangle = new SurfaceTriangle(
                    (uv[a] / spacing, positions[a], normals[a]),
                    (uv[b] / spacing, positions[b], normals[b]),
                    (uv[c] / spacing, positions[c], normals[c]),
                    inward
                );
                if (!triangle.Valid)
                {
                    continue;
                }

                // The Voronoi generating point can be one cell outside the
                // triangle's bounds.
                int minX = Mathf.FloorToInt(triangle.Min.x) - 1;
                int maxX = Mathf.FloorToInt(triangle.Max.x) + 1;
                int minY = Mathf.FloorToInt(triangle.Min.y) - 1;
                int maxY = Mathf.FloorToInt(triangle.Max.y) + 1;
                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        AddTile(
                            x,
                            y,
                            depth,
                            flagstones,
                            tiles,
                            triangle,
                            geometry
                        );
                    }
                }
            }

            return geometry.ToMesh();
        }

        /// <summary>
        /// Reuses or creates a stone tile and adds its clipped geometry when it
        /// intersects the triangle.
        /// </summary>
        /// <param name="x">The x.</param>
        /// <param name="y">The y.</param>
        /// <param name="depth">The depth.</param>
        /// <param name="flagstones">The flagstones.</param>
        /// <param name="tiles">The tiles.</param>
        /// <param name="triangle">The triangle.</param>
        /// <param name="geometry">The geometry.</param>
        private static void AddTile(
            int x,
            int y,
            float depth,
            bool flagstones,
            Dictionary<(int X, int Y), Stone> tiles,
            SurfaceTriangle triangle,
            ReliefGeometry geometry
        )
        {
            if (!tiles.TryGetValue((x, y), out Stone tile))
            {
                tile = new Stone(x, y, depth, flagstones);
                tiles.Add((x, y), tile);
            }

            if (
                tile.Max.x < triangle.Min.x
                || tile.Min.x > triangle.Max.x
                || tile.Max.y < triangle.Min.y
                || tile.Min.y > triangle.Max.y
            )
            {
                return;
            }

            geometry.Add(tile, triangle);
        }

        /// <summary>Computes cross.</summary>
        /// <param name="a">The A input.</param>
        /// <param name="b">The B input.</param>
        /// <returns>The resulting float.</returns>
        private static float Cross(Vector2 a, Vector2 b) =>
            (a.x * b.y) - (a.y * b.x);

        /// <summary>Represents sample data.</summary>
        private readonly struct Sample
        {
            /// <summary>
            /// Initializes a new instance of the <see cref="Sample"/> struct.
            /// </summary>
            /// <param name="point">The point being evaluated.</param>
            /// <param name="height">The height.</param>
            public Sample(Vector2 point, float height)
            {
                this.Point = point;
                this.Height = height;
            }

            /// <summary>Gets the point.</summary>
            public Vector2 Point { get; }

            /// <summary>Gets the height.</summary>
            public float Height { get; }

            /// <summary>Computes lerp.</summary>
            /// <param name="a">The A input.</param>
            /// <param name="b">The B input.</param>
            /// <param name="t">The interpolation parameter.</param>
            /// <returns>The resulting sample.</returns>
            public static Sample Lerp(Sample a, Sample b, float t) =>
                new(
                    Vector2.LerpUnclamped(a.Point, b.Point, t),
                    Mathf.LerpUnclamped(a.Height, b.Height, t)
                );
        }

        /// <summary>Represents surface triangle data.</summary>
        private readonly struct SurfaceTriangle
        {
            private readonly Vector3 _p0;
            private readonly Vector3 _p1;
            private readonly Vector3 _p2;
            private readonly Vector3 _n0;
            private readonly Vector3 _n1;
            private readonly Vector3 _n2;
            private readonly float _determinant;

            /// <summary>
            /// Initializes a new instance of the <see cref="SurfaceTriangle"/>
            /// struct.
            /// </summary>
            /// <param name="first">
            /// The first vertex with UV, position and normal.
            /// </param>
            /// <param name="second">
            /// The second vertex with UV, position and normal.
            /// </param>
            /// <param name="third">
            /// The third vertex with UV, position and normal.
            /// </param>
            /// <param name="inward">
            /// The direction toward the room interior.
            /// </param>
            public SurfaceTriangle(
                (Vector2 Uv, Vector3 Position, Vector3 Normal) first,
                (Vector2 Uv, Vector3 Position, Vector3 Normal) second,
                (Vector2 Uv, Vector3 Position, Vector3 Normal) third,
                Vector3 inward
            )
            {
                (Vector2 a, Vector3 p0, Vector3 n0) = first;
                (Vector2 b, Vector3 p1, Vector3 n1) = second;
                (Vector2 c, Vector3 p2, Vector3 n2) = third;
                this.A = a;
                this.B = b;
                this.C = c;
                this.Min = Vector2.Min(a, Vector2.Min(b, c));
                this.Max = Vector2.Max(a, Vector2.Max(b, c));
                this._p0 = p0;
                this._p1 = p1;
                this._p2 = p2;
                Vector3 faceNormal = Vector3.Cross(p1 - p0, p2 - p0).normalized;
                float sign = Vector3.Dot(faceNormal, inward) < 0f ? -1f : 1f;
                this.Inward = faceNormal * sign;
                this._n0 = n0 * (Vector3.Dot(n0, this.Inward) < 0f ? -1f : 1f);
                this._n1 = n1 * (Vector3.Dot(n1, this.Inward) < 0f ? -1f : 1f);
                this._n2 = n2 * (Vector3.Dot(n2, this.Inward) < 0f ? -1f : 1f);
                this._determinant = Cross(b - a, c - a);
            }

            /// <summary>Gets the a.</summary>
            public Vector2 A { get; }

            /// <summary>Gets the b.</summary>
            public Vector2 B { get; }

            /// <summary>Gets the c.</summary>
            public Vector2 C { get; }

            /// <summary>Gets the min.</summary>
            public Vector2 Min { get; }

            /// <summary>Gets the max.</summary>
            public Vector2 Max { get; }

            /// <summary>Gets the inward.</summary>
            public Vector3 Inward { get; }

            /// <summary>Gets a value indicating whether valid.</summary>
            public bool Valid =>
                Mathf.Abs(this._determinant)
                > GameConfiguration.Float(SettingId.Room_Masonry_Valid_Value);

            /// <summary>Gets the winding.</summary>
            public float Winding => Mathf.Sign(this._determinant);

            /// <summary>Computes position.</summary>
            /// <param name="sample">The sample.</param>
            /// <returns>The resulting vector 3.</returns>
            public Vector3 Position(Sample sample)
            {
                Vector2 delta = sample.Point - this.A;
                float v = Cross(delta, this.C - this.A) / this._determinant;
                float w = Cross(this.B - this.A, delta) / this._determinant;
                float u = 1f - v - w;
                Vector3 normal = (
                    (this._n0 * u) + (this._n1 * v) + (this._n2 * w)
                ).normalized;
                return (this._p0 * u)
                    + (this._p1 * v)
                    + (this._p2 * w)
                    + (normal * sample.Height);
            }
        }

        /// <summary>Manages stone data and behavior.</summary>
        private sealed class Stone
        {
            private readonly Vector2 _swatch;

            /// <summary>
            /// Initializes a new instance of the <see cref="Stone"/> class.
            /// </summary>
            /// <param name="x">The X coordinate.</param>
            /// <param name="y">The Y coordinate.</param>
            /// <param name="depth">The depth.</param>
            /// <param name="flagstone">Whether to use flagstone.</param>
            public Stone(int x, int y, float depth, bool flagstone)
            {
                List<Vector2> outline = flagstone
                    ? Flagstone(x, y)
                    : Fieldstone(x, y);
                foreach (Vector2 p in outline)
                {
                    this.Center += p;
                }

                this.Center /= outline.Count;
                this.Min = this.Max = outline[0];
                int paletteInput = (int)(
                    Hash(
                        x,
                        y,
                        GameConfiguration.Integer(
                            SettingId.Room_Masonry_Stone_Palette2
                        )
                    )
                    * GameConfiguration.Float(
                        SettingId.Room_Masonry_Stone_Palette3
                    )
                );
                int palette = Mathf.Min(
                    GameConfiguration.Integer(
                        SettingId.Room_Masonry_Stone_Palette
                    ),
                    paletteInput
                );
                int pointY3 =
                    palette
                    / GameConfiguration.Integer(
                        SettingId.Room_Masonry_Stone_Swatch_Y
                    );
                this._swatch = new Vector2(
                    palette
                        % GameConfiguration.Integer(
                            SettingId.Room_Masonry_Stone_Swatch_X
                        ),
                    pointY3
                );
                this.Base = new Sample[outline.Count];
                this.Top = new Sample[outline.Count];
                float height =
                    depth
                    * Mathf.Lerp(
                        GameConfiguration.Float(
                            SettingId.Room_Masonry_Stone_Height
                        ),
                        GameConfiguration.Float(
                            SettingId.Room_Masonry_Stone_Height2
                        ),
                        Hash(
                            x,
                            y,
                            GameConfiguration.Integer(
                                SettingId.Room_Masonry_Stone_Height3
                            )
                        )
                    );
                float tilt =
                    (
                        Hash(
                            x,
                            y,
                            GameConfiguration.Integer(
                                SettingId.Room_Masonry_Stone_Tilt
                            )
                        )
                        - GameConfiguration.Float(
                            SettingId.Room_Masonry_Stone_Tilt2
                        )
                    )
                    * depth
                    * GameConfiguration.Float(
                        SettingId.Room_Masonry_Stone_Tilt3
                    );
                for (int i = 0; i < outline.Count; i++)
                {
                    Vector2 p = outline[i];
                    this.Min = Vector2.Min(this.Min, p);
                    this.Max = Vector2.Max(this.Max, p);
                    Vector2 offset = p - this.Center;
                    this.Base[i] = new Sample(
                        this.Center
                            + (
                                offset
                                * GameConfiguration.Float(
                                    SettingId.Room_Masonry_Stone_BaseI
                                )
                            ),
                        GameConfiguration.Float(
                            SettingId.Room_Masonry_Stone_BaseI2
                        )
                    );
                    this.Top[i] = new Sample(
                        this.Center
                            + (
                                offset
                                * flagstone switch
                                {
                                    true => GameConfiguration.Float(
                                        SettingId.Room_Masonry_Stone_TopI
                                    ),
                                    false => GameConfiguration.Float(
                                        SettingId.Room_Masonry_Stone_TopI2
                                    ),
                                }
                            ),
                        height + (offset.x * tilt)
                    );
                }
            }

            /// <summary>Gets the base.</summary>
            public Sample[] Base { get; }

            /// <summary>Gets the top.</summary>
            public Sample[] Top { get; }

            /// <summary>Gets the center.</summary>
            public Vector2 Center { get; }

            /// <summary>Gets the min.</summary>
            public Vector2 Min { get; }

            /// <summary>Gets the max.</summary>
            public Vector2 Max { get; }

            /// <summary>Computes texture UV.</summary>
            /// <param name="point">The point being evaluated.</param>
            /// <returns>The resulting vector 2.</returns>
            public Vector2 TextureUV(Vector2 point)
            {
                Vector2 local =
                    (
                        Vector2.one
                        * GameConfiguration.Float(
                            SettingId.Room_Masonry_TextureUv_Local
                        )
                    )
                    + (
                        (point - this.Center)
                        * GameConfiguration.Float(
                            SettingId.Room_Masonry_TextureUv_Local2
                        )
                    );
                local.x = Mathf.Clamp(
                    local.x,
                    GameConfiguration.Float(SettingId.Room_Masonry_TextureUv_X),
                    GameConfiguration.Float(SettingId.Room_Masonry_TextureUv_X2)
                );
                local.y = Mathf.Clamp(
                    local.y,
                    GameConfiguration.Float(SettingId.Room_Masonry_TextureUv_Y),
                    GameConfiguration.Float(SettingId.Room_Masonry_TextureUv_Y2)
                );
                return (this._swatch + local)
                    * GameConfiguration.Float(
                        SettingId.Room_Masonry_TextureUv_Value
                    );
            }

            /// <summary>Computes flagstone.</summary>
            /// <param name="x">The X coordinate.</param>
            /// <param name="y">The Y coordinate.</param>
            /// <returns>The resulting list&lt;vector 2&gt;.</returns>
            private static List<Vector2> Flagstone(int x, int y) =>
                new()
                {
                    Corner(x, y),
                    Corner(x + 1, y),
                    Corner(x + 1, y + 1),
                    Corner(x, y + 1),
                };

            /// <summary>Computes corner.</summary>
            /// <param name="x">The X coordinate.</param>
            /// <param name="y">The Y coordinate.</param>
            /// <returns>The resulting vector 2.</returns>
            private static Vector2 Corner(int x, int y)
            {
                float pointY2 =
                    y
                    + (
                        (
                            Hash(
                                x,
                                y,
                                GameConfiguration.Integer(
                                    SettingId.Room_Masonry_Corner_HashArg32
                                )
                            )
                            - GameConfiguration.Float(
                                SettingId.Room_Masonry_Corner_Value3
                            )
                        )
                        * GameConfiguration.Float(
                            SettingId.Room_Masonry_Corner_Value4
                        )
                    );
                return new(
                    x
                        + (
                            (
                                Hash(
                                    x,
                                    y,
                                    GameConfiguration.Integer(
                                        SettingId.Room_Masonry_Corner_HashArg3
                                    )
                                )
                                - GameConfiguration.Float(
                                    SettingId.Room_Masonry_Corner_Value
                                )
                            )
                            * GameConfiguration.Float(
                                SettingId.Room_Masonry_Corner_Value2
                            )
                        ),
                    pointY2
                );
            }

            /// <summary>Computes site.</summary>
            /// <param name="x">The X coordinate.</param>
            /// <param name="y">The Y coordinate.</param>
            /// <returns>The resulting vector 2.</returns>
            private static Vector2 Site(int x, int y)
            {
                float pointY =
                    y
                    + GameConfiguration.Float(
                        SettingId.Room_Masonry_Site_Value4
                    )
                    + (
                        (
                            Hash(
                                x,
                                y,
                                GameConfiguration.Integer(
                                    SettingId.Room_Masonry_Site_HashArg32
                                )
                            )
                            - GameConfiguration.Float(
                                SettingId.Room_Masonry_Site_Value5
                            )
                        )
                        * GameConfiguration.Float(
                            SettingId.Room_Masonry_Site_Value6
                        )
                    );
                return new(
                    x
                        + GameConfiguration.Float(
                            SettingId.Room_Masonry_Site_Value
                        )
                        + (
                            (
                                Hash(
                                    x,
                                    y,
                                    GameConfiguration.Integer(
                                        SettingId.Room_Masonry_Site_HashArg3
                                    )
                                )
                                - GameConfiguration.Float(
                                    SettingId.Room_Masonry_Site_Value2
                                )
                            )
                            * GameConfiguration.Float(
                                SettingId.Room_Masonry_Site_Value3
                            )
                        ),
                    pointY
                );
            }

            /// <summary>Computes fieldstone.</summary>
            /// <param name="x">The X coordinate.</param>
            /// <param name="y">The Y coordinate.</param>
            /// <returns>The resulting list&lt;vector 2&gt;.</returns>
            private static List<Vector2> Fieldstone(int x, int y)
            {
                Vector2 site = Site(x, y);
                float polygonY = -GameConfiguration.Float(
                    SettingId.Room_Masonry_Fieldstone_PolygonY
                );
                float polygonY2 = -GameConfiguration.Float(
                    SettingId.Room_Masonry_Fieldstone_PolygonY2
                );
                List<Vector2> polygon = new List<Vector2>(
                    GameConfiguration.Integer(
                        SettingId.Room_Masonry_Fieldstone_Polygon
                    )
                )
                {
                    site
                        + new Vector2(
                            -GameConfiguration.Float(
                                SettingId.Room_Masonry_Fieldstone_PolygonX
                            ),
                            polygonY
                        ),
                    site
                        + new Vector2(
                            GameConfiguration.Float(
                                SettingId.Room_Masonry_Fieldstone_PolygonX2
                            ),
                            polygonY2
                        ),
                    site
                        + new Vector2(
                            GameConfiguration.Float(
                                SettingId.Room_Masonry_Fieldstone_PolygonX3
                            ),
                            GameConfiguration.Float(
                                SettingId.Room_Masonry_Fieldstone_PolygonY3
                            )
                        ),
                    site
                        + new Vector2(
                            -GameConfiguration.Float(
                                SettingId.Room_Masonry_Fieldstone_PolygonX4
                            ),
                            GameConfiguration.Float(
                                SettingId.Room_Masonry_Fieldstone_PolygonY4
                            )
                        ),
                };
                List<Vector2> clipped = new List<Vector2>(
                    GameConfiguration.Integer(
                        SettingId.Room_Masonry_Fieldstone_Clipped
                    )
                );
                ClipNeighboringCells(x, y, site, ref polygon, clipped);

                return polygon;
            }

            /// <summary>Computes a hash.</summary>
            /// <param name="x">The X coordinate.</param>
            /// <param name="y">The Y coordinate.</param>
            /// <param name="seed">The seed.</param>
            /// <returns>The resulting float.</returns>
            private static float Hash(int x, int y, int seed)
            {
                uint hash = unchecked(
                    (uint)(
                        (x * MasonryReliefConstants.HashHash)
                        + (y * MasonryReliefConstants.HashHash2)
                        + (seed * MasonryReliefConstants.HashHash3)
                    )
                );
                hash = unchecked(
                    (hash ^ (hash >> MasonryReliefConstants.HashHash4))
                    * MasonryReliefConstants.HashHash5
                );
                return (
                        (hash ^ (hash >> MasonryReliefConstants.HashValue))
                        & MasonryReliefConstants.HashValue2
                    )
                    / GameConfiguration.Float(
                        SettingId.Room_Masonry_Hash_Value
                    );
            }

            /// <summary>
            /// Clips the stone polygon against neighboring Voronoi generating
            /// points.
            /// </summary>
            /// <param name="x">The x.</param>
            /// <param name="y">The y.</param>
            /// <param name="site">The site.</param>
            /// <param name="polygon">
            /// The polygon updated by this operation.
            /// </param>
            /// <param name="clipped">The clipped.</param>
            private static void ClipNeighboringCells(
                int x,
                int y,
                Vector2 site,
                ref List<Vector2> polygon,
                List<Vector2> clipped
            )
            {
                for (
                    int dy = -MasonryReliefConstants.BuildValue;
                    dy <= MasonryReliefConstants.BuildValue;
                    dy++
                )
                {
                    ClipCellRow(x, y, site, ref polygon, ref clipped, dy);
                }
            }

            /// <summary>
            /// Clips the current polygon against the cells in a neighboring
            /// row.
            /// </summary>
            /// <param name="x">The x.</param>
            /// <param name="y">The y.</param>
            /// <param name="site">The site.</param>
            /// <param name="polygon">
            /// The polygon updated by this operation.
            /// </param>
            /// <param name="clipped">
            /// The clipped updated by this operation.
            /// </param>
            /// <param name="dy">The dy.</param>
            private static void ClipCellRow(
                int x,
                int y,
                Vector2 site,
                ref List<Vector2> polygon,
                ref List<Vector2> clipped,
                int dy
            )
            {
                for (
                    int dx = -MasonryReliefConstants.BuildValue;
                    dx <= MasonryReliefConstants.BuildValue;
                    dx++
                )
                {
                    if (dx == 0 && dy == 0)
                    {
                        continue;
                    }

                    Vector2 other = Site(x + dx, y + dy);
                    Vector2 delta = other - site;
                    Vector2 middle =
                        (site + other)
                        * GameConfiguration.Float(
                            SettingId.Room_Masonry_Fieldstone_Middle
                        );
                    clipped.Clear();
                    ClipPolygon(polygon, clipped, middle, delta);
                    (polygon, clipped) = (clipped, polygon);
                }
            }

            /// <summary>
            /// Clips a polygon against a single Voronoi bisector.
            /// </summary>
            /// <param name="polygon">The polygon to clip.</param>
            /// <param name="clipped">The output polygon.</param>
            /// <param name="middle">A point on the clipping line.</param>
            /// <param name="delta">
            /// The direction normal to the clipping line.
            /// </param>
            private static void ClipPolygon(
                List<Vector2> polygon,
                List<Vector2> clipped,
                Vector2 middle,
                Vector2 delta
            )
            {
                Vector2 previous = polygon[polygon.Count - 1];
                float previousDistance = Vector2.Dot(middle - previous, delta);
                foreach (Vector2 point in polygon)
                {
                    float distance = Vector2.Dot(middle - point, delta);
                    if ((previousDistance >= 0f) != (distance >= 0f))
                    {
                        clipped.Add(
                            Vector2.LerpUnclamped(
                                previous,
                                point,
                                previousDistance / (previousDistance - distance)
                            )
                        );
                    }

                    if (distance >= 0f)
                    {
                        clipped.Add(point);
                    }

                    previous = point;
                    previousDistance = distance;
                }
            }
        }

        /// <summary>Manages relief geometry data and behavior.</summary>
        private sealed class ReliefGeometry
        {
            private readonly List<Vector3> _positions = new();
            private readonly List<Vector2> _uv = new();
            private readonly List<int> _triangles = new();
            private List<Sample> _working = new(
                MasonryReliefConstants.WorkingWorking
            );

            private List<Sample> _clipped = new(
                MasonryReliefConstants.WorkingWorking
            );

            /// <summary>Adds.</summary>
            /// <param name="stone">The stone.</param>
            /// <param name="triangle">The triangle.</param>
            public void Add(Stone stone, SurfaceTriangle triangle)
            {
                this._working.Clear();
                this._working.AddRange(stone.Top);
                this.Emit(stone, triangle);
                for (int i = 0; i < stone.Top.Length; i++)
                {
                    int next = (i + 1) % stone.Top.Length;
                    this._working.Clear();
                    this._working.Add(stone.Base[i]);
                    this._working.Add(stone.Base[next]);
                    this._working.Add(stone.Top[next]);
                    this._working.Add(stone.Top[i]);
                    this.Emit(stone, triangle);
                }
            }

            /// <summary>Computes to mesh.</summary>
            /// <returns>The resulting mesh.</returns>
            public Mesh ToMesh()
            {
                if (this._triangles.Count == 0)
                {
                    return null;
                }

                Mesh mesh = new Mesh
                {
                    name = MasonryReliefConstants.MetricMasonryRelief,
                    indexFormat =
                        this._positions.Count > ushort.MaxValue
                            ? IndexFormat.UInt32
                            : IndexFormat.UInt16,
                };
                mesh.SetVertices(this._positions);
                mesh.SetUVs(0, this._uv);
                mesh.SetTriangles(this._triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }

            /// <summary>Emits.</summary>
            /// <param name="stone">The stone.</param>
            /// <param name="triangle">The triangle.</param>
            private void Emit(Stone stone, SurfaceTriangle triangle)
            {
                this.Clip(triangle.A, triangle.B, triangle.Winding);
                this.Clip(triangle.B, triangle.C, triangle.Winding);
                this.Clip(triangle.C, triangle.A, triangle.Winding);
                if (
                    this._working.Count
                    < GameConfiguration.Integer(
                        SettingId.Room_Masonry_Emit_Value
                    )
                )
                {
                    return;
                }

                int start = this._positions.Count;
                foreach (Sample sample in this._working)
                {
                    this._positions.Add(triangle.Position(sample));
                    this._uv.Add(stone.TextureUV(sample.Point));
                }

                for (int i = 1; i + 1 < this._working.Count; i++)
                {
                    int b = start + i;
                    int c = b + 1;
                    Vector3 normal = Vector3.Cross(
                        this._positions[b] - this._positions[start],
                        this._positions[c] - this._positions[start]
                    );
                    if (
                        normal.sqrMagnitude
                        < GameConfiguration.Float(
                            SettingId.Room_Masonry_Emit_Value2
                        )
                    )
                    {
                        continue;
                    }

                    if (Vector3.Dot(normal, triangle.Inward) < 0f)
                    {
                        (b, c) = (c, b);
                    }

                    this._triangles.Add(start);
                    this._triangles.Add(b);
                    this._triangles.Add(c);
                }
            }

            /// <summary>Clips.</summary>
            /// <param name="a">The A input.</param>
            /// <param name="b">The B input.</param>
            /// <param name="sign">The sign.</param>
            private void Clip(Vector2 a, Vector2 b, float sign)
            {
                if (this._working.Count == 0)
                {
                    return;
                }

                this._clipped.Clear();
                Sample previous = this._working[this._working.Count - 1];
                Vector2 edge = b - a;
                float previousDistance = Cross(edge, previous.Point - a) * sign;
                foreach (Sample point in this._working)
                {
                    float distance = Cross(edge, point.Point - a) * sign;
                    if ((previousDistance >= 0f) != (distance >= 0f))
                    {
                        this._clipped.Add(
                            Sample.Lerp(
                                previous,
                                point,
                                previousDistance / (previousDistance - distance)
                            )
                        );
                    }

                    if (distance >= 0f)
                    {
                        this._clipped.Add(point);
                    }

                    previous = point;
                    previousDistance = distance;
                }

                (this._working, this._clipped) = (this._clipped, this._working);
            }
        }
    }
}
