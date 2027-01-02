namespace Project.Spatial.Infrastructure
{
    using System.Collections.Generic;
    using System.Linq;
    using Meta.XR.MRUtilityKit;
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using Project.Spatial.Constants;
    using UnityEngine;
    using UnityEngine.Rendering;
    using static Project.Core.Configuration.SettingId;
    using static Project.Spatial.Constants.RoomVaultBuilderConstants;

    /// <summary>
    /// Builds a ribbed Gothic vault over the scanned floor polygon, including
    /// irregular rooms.
    /// </summary>
    public sealed class RoomVaultBuilder : MonoBehaviour
    {
        private readonly List<Mesh> _ownedMeshes = new();

        /// <summary>
        /// Builds the room vault builder from the supplied inputs.
        /// </summary>
        /// <param name="room">
        /// The room whose geometry or state is being processed.
        /// </param>
        /// <param name="wall">The wall.</param>
        /// <param name="ceiling">The ceiling.</param>
        /// <param name="moulding">The moulding.</param>
        /// <param name="masonry">The masonry.</param>
        /// <param name="mortar">The mortar.</param>
        /// <returns>Whether the stated condition holds.</returns>
        public bool Build(
            MRUKRoom room,
            Material wall,
            Material ceiling,
            Material moulding,
            Material masonry = null,
            Material mortar = null
        )
        {
            Bounds bounds = room.GetRoomBounds();
            float spring = bounds.max.y;
            float rise = Mathf.Clamp(
                Mathf.Min(bounds.size.x, bounds.size.z)
                    * GameConfiguration.Float(Room_Vault_Build_Rise),
                GameConfiguration.Float(Room_Vault_Build_Rise2),
                GameConfiguration.Float(Room_Vault_Build_Rise3)
            );
            Geometry shell = new Geometry();
            Geometry lunettes = new Geometry();
            Geometry ribs = new Geometry();
            int bayCount = 0;

            BuildFloorVaults(
                room,
                spring,
                rise,
                shell,
                lunettes,
                ribs,
                ref bayCount
            );

            if (shell.TriangleCount == 0)
            {
                return false;
            }

            this.FinishVault(
                shell,
                lunettes,
                ribs,
                wall,
                ceiling,
                moulding,
                masonry,
                mortar
            );

            object formatInput =
                shell.TriangleCount
                + ribs.TriangleCount
                + lunettes.TriangleCount;
            Debug.Log(
                GameConfiguration.Format(
                    TextId.Room_Vault_Summary,
                    bayCount,
                    spring,
                    rise,
                    formatInput
                )
            );
            return true;
        }

        internal void BuildWorkshopBay(
            Vector3[] corners,
            float floorHeight,
            Material stone,
            Material ceiling,
            Material timber,
            Material masonry,
            Material mortar
        )
        {
            Geometry shell = new();
            Geometry lunettes = new();
            Geometry ribs = new();
            Vector3 center =
                corners.Aggregate(Vector3.zero, (sum, point) => sum + point)
                / corners.Length;
            Vector3[] ordered = Ordered(new[] { 0, 1, 2, 3 }, corners)
                .Select(index => corners[index])
                .ToArray();
            float rise = Mathf.Clamp(
                Vector3.Distance(ordered[0], ordered[1])
                    * GameConfiguration.Float(Room_Vault_Build_Rise),
                GameConfiguration.Float(Room_Vault_Build_Rise2),
                GameConfiguration.Float(Room_Vault_Build_Rise3)
            );
            BuildBay(shell, ribs, ordered, center, rise);
            Dictionary<(int, int), (int, Vector3)> edges = new();
            for (int i = 0; i < ordered.Length; i++)
            {
                edges.Add((i, (i + 1) % ordered.Length), (1, center));
            }

            BuildBayEdges(
                center.y,
                rise,
                lunettes,
                ribs,
                ordered,
                edges,
                floorHeight
            );
            this.FinishVault(
                shell,
                lunettes,
                ribs,
                stone,
                ceiling,
                timber,
                masonry,
                mortar,
                fullWalls: true
            );
        }

        private void FinishVault(
            Geometry shell,
            Geometry lunettes,
            Geometry ribs,
            Material wall,
            Material ceiling,
            Material timber,
            Material masonry,
            Material mortar,
            bool fullWalls = false
        )
        {
            MeshRenderer vault = this.Spawn(
                VaultedStoneCeiling,
                shell,
                ceiling
            );
            if (fullWalls)
            {
                // Use the fitted ceiling for room-height indicators.
                vault.gameObject.AddComponent<MeshCollider>().sharedMesh = vault
                    .GetComponent<MeshFilter>()
                    .sharedMesh;
            }
            this.Spawn(GroovedGothicTimberArchesAndCornices, ribs, timber);
            MeshRenderer infill = this.Spawn(UpperWallInfill, lunettes, wall);
            if (!masonry || !mortar)
            {
                return;
            }

            this.AddMasonry(
                vault,
                masonry,
                mortar,
                Vector3.down,
                GameConfiguration.Float(Room_Vault_Build_AddMasonryArg5),
                GameConfiguration.Float(Room_Vault_Build_AddMasonryArg6)
            );
            this.AddMasonry(
                infill,
                masonry,
                mortar,
                Vector3.zero,
                GameConfiguration.Float(
                    fullWalls
                        ? Room_Appearance_AddMasonry_Blocks2
                        : Room_Vault_Build_AddMasonryArg52
                ),
                GameConfiguration.Float(
                    fullWalls
                        ? Room_Appearance_AddMasonry_Blocks4
                        : Room_Vault_Build_AddMasonryArg62
                )
            );
        }

        /// <summary>Builds bay.</summary>
        /// <param name="shell">The shell.</param>
        /// <param name="ribs">The ribs.</param>
        /// <param name="corners">The corners.</param>
        /// <param name="center">The center.</param>
        /// <param name="rise">The rise.</param>
        private static void BuildBay(
            Geometry shell,
            Geometry ribs,
            Vector3[] corners,
            Vector3 center,
            float rise
        )
        {
            if (
                corners.Length
                == GameConfiguration.Integer(Room_Vault_Build_Value2)
            )
            {
                QuadVault(shell, corners, rise);
                Rib(
                    ribs,
                    ArchPath(
                        corners[0],
                        corners[RoomVaultBuilderConstants.BuildArchPath],
                        rise
                    ),
                    GameConfiguration.Float(Room_Vault_Build_RibArg3),
                    GameConfiguration.Float(Room_Vault_Build_RibArg4)
                );
                Rib(
                    ribs,
                    ArchPath(
                        corners[1],
                        corners[RoomVaultBuilderConstants.BuildArchPath2],
                        rise
                    ),
                    GameConfiguration.Float(Room_Vault_Build_RibArg32),
                    GameConfiguration.Float(Room_Vault_Build_RibArg42)
                );
            }
            else
            {
                TriangleVault(shell, corners, rise);
                foreach (Vector3 corner in corners)
                {
                    Rib(
                        ribs,
                        RadialPath(corner, center, rise),
                        GameConfiguration.Float(Room_Vault_Build_RibArg33),
                        GameConfiguration.Float(Room_Vault_Build_RibArg43)
                    );
                }
            }
        }

        // Greedily merge adjacent ear-clipping triangles into convex
        // quadrilateral bays.

        /// <summary>Computes partition.</summary>
        /// <param name="points">The points.</param>
        /// <param name="triangles">
        /// The indices defining the geometry&apos;s triangles.
        /// </param>
        /// <returns>The resulting list&lt;int array&gt;.</returns>
        private static List<int[]> Partition(Vector3[] points, int[] triangles)
        {
            List<int[]> bays = new List<int[]>();
            for (
                int i = 0;
                i + RoomVaultBuilderConstants.BuildArchPath < triangles.Length;
                i += RoomVaultBuilderConstants.BuildArchPath2
            )
            {
                bays.Add(
                    Ordered(
                        new[]
                        {
                            triangles[i],
                            triangles[i + 1],
                            triangles[
                                i + RoomVaultBuilderConstants.BuildArchPath
                            ],
                        },
                        points
                    )
                );
            }

            while (
                TryFindBestPair(
                    bays,
                    points,
                    out int first,
                    out int second,
                    out int[] best
                )
            )
            {
                bays[first] = best;
                bays.RemoveAt(second);
            }

            return bays;
        }

        /// <summary>Attempts to find best pair.</summary>
        /// <param name="bays">The bays.</param>
        /// <param name="points">The points.</param>
        /// <param name="first">Receives the first.</param>
        /// <param name="second">Receives the second.</param>
        /// <param name="best">Receives the best.</param>
        /// <returns>Whether the operation succeeded.</returns>
        private static bool TryFindBestPair(
            List<int[]> bays,
            Vector3[] points,
            out int first,
            out int second,
            out int[] best
        )
        {
            first = -1;
            second = -1;
            best = null;
            float bestScore = float.PositiveInfinity;
            for (int a = 0; a < bays.Count; a++)
            {
                for (int b = a + 1; b < bays.Count; b++)
                {
                    if (
                        bays[a].Length
                            != RoomVaultBuilderConstants.BuildArchPath2
                        || bays[b].Length
                            != RoomVaultBuilderConstants.BuildArchPath2
                    )
                    {
                        continue;
                    }

                    int[] union = bays[a].Union(bays[b]).ToArray();
                    if (
                        union.Length
                        != GameConfiguration.Integer(Room_Vault_Partition_Value)
                    )
                    {
                        continue;
                    }

                    int[] ordered = Ordered(union, points);
                    float score = QuadScore(ordered, points);
                    if (score >= bestScore)
                    {
                        continue;
                    }

                    bestScore = score;
                    best = ordered;
                    first = a;
                    second = b;
                }
            }

            return first >= 0;
        }

        /// <summary>Computes ordered.</summary>
        /// <param name="indices">
        /// The indices defining the geometry&apos;s triangles.
        /// </param>
        /// <param name="points">The points.</param>
        /// <returns>The resulting int array.</returns>
        private static int[] Ordered(int[] indices, Vector3[] points)
        {
            Vector3 center =
                indices.Aggregate(
                    Vector3.zero,
                    (sum, index) => sum + points[index]
                ) / indices.Length;
            return indices
                .OrderBy(index =>
                    Mathf.Atan2(
                        points[index].z - center.z,
                        points[index].x - center.x
                    )
                )
                .ToArray();
        }

        /// <summary>Computes quad score.</summary>
        /// <param name="bay">The bay.</param>
        /// <param name="points">The points.</param>
        /// <returns>The resulting float.</returns>
        private static float QuadScore(int[] bay, Vector3[] points)
        {
            float score = 0f;
            for (int i = 0; i < RoomVaultBuilderConstants.QuadScoreValue; i++)
            {
                Vector3 a =
                    points[
                        bay[
                            (i + RoomVaultBuilderConstants.BuildArchPath2)
                                % RoomVaultBuilderConstants.QuadScoreValue
                        ]
                    ] - points[bay[i]];
                Vector3 b =
                    points[
                        bay[(i + 1) % RoomVaultBuilderConstants.QuadScoreValue]
                    ] - points[bay[i]];
                if (
                    Vector3.Cross(a, b).y
                    <= GameConfiguration.Float(Room_Vault_QuadScore_Value)
                )
                {
                    return float.PositiveInfinity;
                }

                score += Mathf.Abs(Vector3.Dot(a.normalized, b.normalized));
            }

            return score;
        }

        // Pointed-arch profile for the rectangular Gothic vault.

        /// <summary>Computes arch.</summary>
        /// <param name="distance">The distance.</param>
        /// <returns>The resulting float.</returns>
        private static float Arch(float distance)
        {
            float maxInput =
                (1f - distance)
                * (GameConfiguration.Float(Room_Vault_Arch_MaxArg2) + distance)
                / GameConfiguration.Float(Room_Vault_Arch_MaxArg22);
            return Mathf.Sqrt(Mathf.Max(0f, maxInput));
        }

        /// <summary>Computes quad vault.</summary>
        /// <param name="mesh">The mesh to inspect or modify.</param>
        /// <param name="corners">The corners.</param>
        /// <param name="rise">The rise.</param>
        private static void QuadVault(
            Geometry mesh,
            Vector3[] corners,
            float rise
        )
        {
            Vector3[,] grid = new Vector3[Divisions + 1, Divisions + 1];
            int[,] indices = new int[Divisions + 1, Divisions + 1];
            Vector2[,] distances = new Vector2[Divisions + 1, Divisions + 1];
            for (int z = 0; z <= Divisions; z++)
            {
                for (int x = 0; x <= Divisions; x++)
                {
                    float u = (float)x / Divisions;
                    float v = (float)z / Divisions;
                    Vector3 p = Vector3.Lerp(
                        Vector3.Lerp(corners[0], corners[1], u),
                        Vector3.Lerp(
                            corners[RoomVaultBuilderConstants.BuildArchPath2],
                            corners[RoomVaultBuilderConstants.BuildArchPath],
                            u
                        ),
                        v
                    );
                    p.y +=
                        rise
                        * Mathf.Max(
                            Arch(
                                Mathf.Abs(
                                    (
                                        GameConfiguration.Float(
                                            Room_Vault_QuadVault_Y
                                        ) * u
                                    ) - 1f
                                )
                            ),
                            Arch(
                                Mathf.Abs(
                                    (
                                        GameConfiguration.Float(
                                            Room_Vault_QuadVault_Y2
                                        ) * v
                                    ) - 1f
                                )
                            )
                        );
                    grid[x, z] = p;
                    float uDistance =
                        x > 0
                            ? distances[x - 1, z].x
                                + Vector3.Distance(grid[x - 1, z], p)
                            : 0f;
                    float vDistance =
                        z > 0
                            ? distances[x, z - 1].y
                                + Vector3.Distance(grid[x, z - 1], p)
                            : 0f;
                    distances[x, z] = new Vector2(uDistance, vDistance);
                    indices[x, z] = mesh.Vertex(p, distances[x, z]);
                }
            }

            for (int z = 0; z < Divisions; z++)
            {
                for (int x = 0; x < Divisions; x++)
                {
                    mesh.Triangle(
                        indices[x, z],
                        indices[x + 1, z],
                        indices[x + 1, z + 1],
                        Vector3.down
                    );
                    mesh.Triangle(
                        indices[x, z],
                        indices[x + 1, z + 1],
                        indices[x, z + 1],
                        Vector3.down
                    );
                }
            }
        }

        /// <summary>Computes triangle vault.</summary>
        /// <param name="mesh">The mesh to inspect or modify.</param>
        /// <param name="corners">The corners.</param>
        /// <param name="rise">The rise.</param>
        private static void TriangleVault(
            Geometry mesh,
            Vector3[] corners,
            float rise
        )
        {
            int[,] indices = new int[Divisions + 1, Divisions + 1];
            Vector3 basis = (corners[1] - corners[0]).normalized;
            Vector3 across = Vector3.Cross(Vector3.up, basis);
            for (int row = 0; row <= Divisions; row++)
            {
                for (int col = 0; col <= Divisions - row; col++)
                {
                    float u = (float)col / Divisions;
                    float v = (float)row / Divisions;
                    float w = 1f - u - v;
                    Vector3 p =
                        (corners[0] * w)
                        + (corners[1] * u)
                        + (
                            corners[RoomVaultBuilderConstants.BuildArchPath] * v
                        );
                    p.y +=
                        rise
                        * Arch(
                            Mathf.Clamp01(
                                (
                                    GameConfiguration.Float(
                                        Room_Vault_TriangleVault_Y
                                    ) * Mathf.Max(u, v, w)
                                ) - 1f
                            )
                        );
                    Vector3 delta = p - corners[0];
                    indices[col, row] = mesh.Vertex(
                        p,
                        new Vector2(
                            Vector3.Dot(delta, basis),
                            Vector3.Dot(delta, across)
                        )
                    );
                }
            }

            for (int row = 0; row < Divisions; row++)
            {
                for (int col = 0; col < Divisions - row; col++)
                {
                    mesh.Triangle(
                        indices[col, row],
                        indices[col + 1, row],
                        indices[col, row + 1],
                        Vector3.down
                    );
                    if (col + row < Divisions - 1)
                    {
                        mesh.Triangle(
                            indices[col + 1, row],
                            indices[col + 1, row + 1],
                            indices[col, row + 1],
                            Vector3.down
                        );
                    }
                }
            }
        }

        /// <summary>Computes arch path.</summary>
        /// <param name="a">The A input.</param>
        /// <param name="b">The B input.</param>
        /// <param name="rise">The rise.</param>
        /// <returns>The resulting list&lt;vector 3&gt;.</returns>
        private static List<Vector3> ArchPath(Vector3 a, Vector3 b, float rise)
        {
            List<Vector3> path = new List<Vector3>(Divisions + 1);
            for (int i = 0; i <= Divisions; i++)
            {
                float t = (float)i / Divisions;
                path.Add(
                    Vector3.Lerp(a, b, t)
                        + (
                            Vector3.up
                            * (
                                rise
                                * Arch(
                                    Mathf.Abs(
                                        (
                                            GameConfiguration.Float(
                                                Room_Vault_ArchPath_AbsArg1
                                            ) * t
                                        ) - 1f
                                    )
                                )
                            )
                        )
                );
            }

            return path;
        }

        /// <summary>Computes radial path.</summary>
        /// <param name="a">The A input.</param>
        /// <param name="center">The center.</param>
        /// <param name="rise">The rise.</param>
        /// <returns>The resulting list&lt;vector 3&gt;.</returns>
        private static List<Vector3> RadialPath(
            Vector3 a,
            Vector3 center,
            float rise
        )
        {
            float radialEnd = GameConfiguration.Float(
                Room_Vault_RadialPath_Clamp01Arg12
            );
            float radialStart = GameConfiguration.Float(
                Room_Vault_RadialPath_Clamp01Arg1
            );
            List<Vector3> path = new List<Vector3>(Divisions + 1);
            for (int i = 0; i <= Divisions; i++)
            {
                float t = (float)i / Divisions;
                path.Add(
                    Vector3.Lerp(a, center, t)
                        + (
                            Vector3.up
                            * (
                                rise
                                * Arch(
                                    Mathf.Clamp01(
                                        1f - (radialStart * t / radialEnd)
                                    )
                                )
                            )
                        )
                );
            }

            return path;
        }

        /// <summary>Computes lunette.</summary>
        /// <param name="mesh">The mesh to inspect or modify.</param>
        /// <param name="arch">The arch.</param>
        /// <param name="spring">The spring.</param>
        /// <param name="inward">The inward.</param>
        private static void Lunette(
            Geometry mesh,
            List<Vector3> arch,
            float spring,
            Vector3 inward,
            float? floorHeight
        )
        {
            float distance = 0f;
            float bottomY =
                floorHeight
                ?? spring + GameConfiguration.Float(Room_Vault_Lunette_Bottom);
            float vOrigin = floorHeight ?? spring;
            int previousBottom = -1,
                previousTop = -1;
            for (int i = 0; i < arch.Count; i++)
            {
                Vector3 top = arch[i];
                Vector3 bottom = new(top.x, bottomY, top.z);
                if (i > 0)
                {
                    distance += Vector3.Distance(
                        new Vector3(arch[i - 1].x, spring, arch[i - 1].z),
                        new Vector3(top.x, spring, top.z)
                    );
                }

                int bi = mesh.Vertex(bottom, new Vector2(distance, 0f));
                int ti = mesh.Vertex(
                    top,
                    new Vector2(distance, top.y - vOrigin)
                );
                if (i > 0)
                {
                    mesh.Triangle(previousBottom, bi, ti, inward);
                    mesh.Triangle(previousBottom, ti, previousTop, inward);
                }

                previousBottom = bi;
                previousTop = ti;
            }
        }

        /// <summary>Computes cornice.</summary>
        /// <param name="mesh">The mesh to inspect or modify.</param>
        /// <param name="floor">The floor.</param>
        /// <param name="spring">The spring.</param>
        private static void Cornice(
            Geometry mesh,
            MRUKAnchor floor,
            float spring
        )
        {
            List<Vector3> corners = new List<Vector3>();
            foreach (Vector2 point in floor.PlaneBoundary2D)
            {
                Vector3 world = floor.transform.TransformPoint(point);
                world.y = spring;
                if (
                    corners.Count == 0
                    || Vector3.Distance(corners[^1], world)
                        > GameConfiguration.Float(Room_Vault_Cornice_Value)
                )
                {
                    corners.Add(world);
                }
            }

            if (
                corners.Count > RoomVaultBuilderConstants.BuildArchPath
                && Vector3.Distance(corners[0], corners[^1])
                    < GameConfiguration.Float(Room_Vault_Cornice_Value2)
            )
            {
                corners.RemoveAt(corners.Count - 1);
            }

            if (
                corners.Count
                < GameConfiguration.Integer(Room_Vault_Cornice_Value3)
            )
            {
                return;
            }

            float area = 0f;
            for (int i = 0; i < corners.Count; i++)
            {
                Vector3 a = corners[i],
                    b = corners[(i + 1) % corners.Count];
                area += (a.x * b.z) - (a.z * b.x);
            }

            float winding = Mathf.Sign(area);
            List<Vector3> upper = new List<Vector3>(corners.Count);
            List<Vector3> lower = new List<Vector3>(corners.Count);
            for (int i = 0; i < corners.Count; i++)
            {
                Vector3 point = corners[i];
                Vector3 before = (
                    point - corners[(i + corners.Count - 1) % corners.Count]
                ).normalized;
                Vector3 after = (
                    corners[(i + 1) % corners.Count] - point
                ).normalized;
                Vector3 inwardA = Vector3.Cross(before, Vector3.up) * winding;
                Vector3 inwardB = Vector3.Cross(after, Vector3.up) * winding;
                Vector3 bisector = (inwardA + inwardB).normalized;
                if (
                    bisector.sqrMagnitude
                    < GameConfiguration.Float(Room_Vault_Cornice_Value4)
                )
                {
                    bisector = inwardB;
                }

                float miter =
                    1f
                    / Mathf.Max(
                        GameConfiguration.Float(Room_Vault_Cornice_Miter),
                        Vector3.Dot(bisector, inwardA)
                    );
                Vector3 inset =
                    point
                    + (
                        bisector
                        * (
                            GameConfiguration.Float(Room_Vault_Cornice_Inset)
                            * miter
                        )
                    )
                    - (
                        Vector3.up
                        * GameConfiguration.Float(Room_Vault_Cornice_Inset2)
                    );
                upper.Add(inset);
                lower.Add(
                    inset
                        - (
                            Vector3.up
                            * GameConfiguration.Float(
                                Room_Vault_Cornice_AddArg1
                            )
                        )
                );
            }

            // A single closed sweep gives both boards proper mitred joins at
            // concave and convex corners.
            Rib(
                mesh,
                upper,
                GameConfiguration.Float(Room_Vault_Cornice_RibArg3),
                GameConfiguration.Float(Room_Vault_Cornice_RibArg4),
                true
            );
            Rib(
                mesh,
                lower,
                GameConfiguration.Float(Room_Vault_Cornice_RibArg32),
                GameConfiguration.Float(Room_Vault_Cornice_RibArg42),
                true
            );
        }

        /// <summary>Computes rib.</summary>
        /// <param name="mesh">The mesh to inspect or modify.</param>
        /// <param name="path">The file or asset path.</param>
        /// <param name="width">The width.</param>
        /// <param name="depth">The depth.</param>
        /// <param name="closed">Whether to use closed.</param>
        private static void Rib(
            Geometry mesh,
            List<Vector3> path,
            float width,
            float depth,
            bool closed = false
        )
        {
            List<Vector2> profile = TimberProfile(width, depth);
            int count = profile.Count;
            float[] perimeter = new float[count];
            for (int j = 1; j < count; j++)
            {
                perimeter[j] =
                    perimeter[j - 1]
                    + Vector2.Distance(profile[j - 1], profile[j]);
            }

            int ringCount = path.Count + (closed ? 1 : 0);
            int[,] rings = new int[ringCount, count];
            float distance = 0f;
            for (int i = 0; i < ringCount; i++)
            {
                int index = i % path.Count;
                (Vector3 side, Vector3 down, float miter) = RibFrame(
                    path,
                    index,
                    closed
                );
                if (i > 0)
                {
                    distance += Vector3.Distance(
                        path[(i - 1) % path.Count],
                        path[index]
                    );
                }

                for (int j = 0; j < count; j++)
                {
                    rings[i, j] = mesh.Vertex(
                        path[index]
                            + (side * (profile[j].x * miter))
                            + (down * profile[j].y),
                        new Vector2(perimeter[j], distance)
                    );
                }

                if (i == 0)
                {
                    continue;
                }

                for (int j = 0; j < count; j++)
                {
                    int next = (j + 1) % count;
                    Vector3 outward =
                        (
                            (
                                mesh.Position(rings[i, j])
                                + mesh.Position(rings[i, next])
                            ) * GameConfiguration.Float(Room_Vault_Rib_Outward)
                        )
                        - (
                            path[index]
                            + (
                                down
                                * depth
                                * GameConfiguration.Float(
                                    Room_Vault_Rib_Outward2
                                )
                            )
                        );
                    mesh.Triangle(
                        rings[i - 1, j],
                        rings[i, j],
                        rings[i, next],
                        outward
                    );
                    mesh.Triangle(
                        rings[i - 1, j],
                        rings[i, next],
                        rings[i - 1, next],
                        outward
                    );
                }
            }

            if (!closed)
            {
                CapRib(mesh, rings, count, 0, -(path[1] - path[0]).normalized);
                Vector3 outward2 = (
                    path[^1] - path[^RoomVaultBuilderConstants.BuildArchPath]
                ).normalized;
                CapRib(mesh, rings, count, ringCount - 1, outward2);
            }
        }

        /// <summary>
        /// Computes the local side, downward direction and miter correction
        /// along the rib.
        /// </summary>
        /// <param name="path">The path.</param>
        /// <param name="index">The index.</param>
        /// <param name="closed">The closed.</param>
        /// <returns>The frame of the timber cross section.</returns>
        private static (Vector3 Side, Vector3 Down, float Miter) RibFrame(
            List<Vector3> path,
            int index,
            bool closed
        )
        {
            int prev = closed
                ? (index + path.Count - 1) % path.Count
                : Mathf.Max(0, index - 1);
            int nextIndex = closed
                ? (index + 1) % path.Count
                : Mathf.Min(path.Count - 1, index + 1);
            Vector3 before = (path[index] - path[prev]).normalized;
            Vector3 after = (path[nextIndex] - path[index]).normalized;
            Vector3 direction = (before + after).normalized;
            if (
                direction.sqrMagnitude
                < GameConfiguration.Float(Room_Vault_Rib_Value)
            )
            {
                direction = (path[nextIndex] - path[prev]).normalized;
            }

            Vector3 side = Vector3.Cross(Vector3.up, direction).normalized;
            if (
                side.sqrMagnitude
                < GameConfiguration.Float(Room_Vault_Rib_Value2)
            )
            {
                side = Vector3.right;
            }

            Vector3 down = Vector3.Cross(direction, side).normalized;
            if (Vector3.Dot(down, Vector3.down) < 0f)
            {
                down = -down;
            }

            float miter = closed
                ? 1f
                    / Mathf.Max(
                        GameConfiguration.Float(Room_Vault_Rib_Miter),
                        Vector3.Dot(
                            side,
                            Vector3.Cross(Vector3.up, before).normalized
                        )
                    )
                : 1f;
            return (side, down, miter);
        }

        /// <summary>
        /// Closes one end of the rib with a triangulated cap.
        /// </summary>
        /// <param name="mesh">The mesh.</param>
        /// <param name="rings">The rings.</param>
        /// <param name="count">The count.</param>
        /// <param name="ring">The ring.</param>
        /// <param name="outward">The outward.</param>
        private static void CapRib(
            Geometry mesh,
            int[,] rings,
            int count,
            int ring,
            Vector3 outward
        )
        {
            Vector3 center = Vector3.zero;
            for (int j = 0; j < count; j++)
            {
                center += mesh.Position(rings[ring, j]);
            }

            center /= count;
            int middle = mesh.Vertex(center, Vector2.zero);
            for (int j = 0; j < count; j++)
            {
                mesh.Triangle(
                    middle,
                    rings[ring, j],
                    rings[ring, (j + 1) % count],
                    outward
                );
            }
        }

        // The small V-notches in the cross section run continuously along the
        // timber's grain.

        /// <summary>Computes timber profile.</summary>
        /// <param name="width">The width.</param>
        /// <param name="depth">The depth.</param>
        /// <returns>The resulting list&lt;vector 2&gt;.</returns>
        private static List<Vector2> TimberProfile(float width, float depth)
        {
            Vector2[] outline = new Vector2[]
            {
                new(
                    -GameConfiguration.Float(Room_Vault_TimberProfile_Outline),
                    0f
                ),
                new(
                    -GameConfiguration.Float(Room_Vault_TimberProfile_Outline2),
                    GameConfiguration.Float(Room_Vault_TimberProfile_Outline3)
                ),
                new(
                    -GameConfiguration.Float(Room_Vault_TimberProfile_Outline4),
                    GameConfiguration.Float(Room_Vault_TimberProfile_Outline5)
                ),
                new(0f, 1f),
                new(
                    GameConfiguration.Float(Room_Vault_TimberProfile_Outline6),
                    GameConfiguration.Float(Room_Vault_TimberProfile_Outline7)
                ),
                new(
                    GameConfiguration.Float(Room_Vault_TimberProfile_Outline8),
                    GameConfiguration.Float(Room_Vault_TimberProfile_Outline9)
                ),
                new(
                    GameConfiguration.Float(Room_Vault_TimberProfile_Outline10),
                    0f
                ),
            };
            for (int i = 0; i < outline.Length; i++)
            {
                outline[i] = Vector2.Scale(
                    outline[i],
                    new Vector2(width, depth)
                );
            }

            List<Vector2> profile = new List<Vector2>();
            for (int i = 0; i < outline.Length - 1; i++)
            {
                Vector2 a = outline[i],
                    b = outline[i + 1];
                Vector2 edge = b - a;
                float length = edge.magnitude;
                float normalX = edge.y;
                float normalY = -edge.x;
                Vector2 inward = new(normalX, normalY);
                inward.Normalize();
                profile.Add(a);
                int grooves = Mathf.FloorToInt(
                    length
                        / GameConfiguration.Float(
                            Room_Vault_TimberProfile_Grooves
                        )
                );
                for (int j = 0; j < grooves; j++)
                {
                    float t =
                        (
                            j
                            + GameConfiguration.Float(
                                Room_Vault_TimberProfile_T
                            )
                        ) / grooves;
                    float halfWidthInput =
                        GameConfiguration.Float(
                            Room_Vault_TimberProfile_HalfWidth2
                        ) / grooves;
                    float halfWidth = Mathf.Min(
                        GameConfiguration.Float(
                            Room_Vault_TimberProfile_HalfWidth
                        ) / length,
                        halfWidthInput
                    );
                    float notch =
                        GameConfiguration.Float(Room_Vault_TimberProfile_Notch)
                        + (
                            (
                                (i + j)
                                % GameConfiguration.Integer(
                                    Room_Vault_TimberProfile_Notch2
                                )
                            )
                            * GameConfiguration.Float(
                                Room_Vault_TimberProfile_Notch3
                            )
                        );
                    profile.Add(Vector2.Lerp(a, b, t - halfWidth));
                    profile.Add(Vector2.Lerp(a, b, t) + (inward * notch));
                    profile.Add(Vector2.Lerp(a, b, t + halfWidth));
                }
            }

            profile.Add(outline[^1]);
            return profile;
        }

        /// <summary>
        /// Builds the vault ribs and lunettes along the measured bay edges.
        /// </summary>
        /// <param name="spring">The spring.</param>
        /// <param name="rise">The rise.</param>
        /// <param name="lunettes">The lunettes.</param>
        /// <param name="ribs">The ribs.</param>
        /// <param name="points">The points.</param>
        /// <param name="edges">The edges.</param>
        private static void BuildBayEdges(
            float spring,
            float rise,
            Geometry lunettes,
            Geometry ribs,
            Vector3[] points,
            Dictionary<(int Start, int End), (int Count, Vector3 Center)> edges,
            float? floorHeight = null
        )
        {
            foreach (
                KeyValuePair<
                    (int, int),
                    (int Count, Vector3 Center)
                > edge in edges
            )
            {
                Vector3 a = points[edge.Key.Item1];
                Vector3 b = points[edge.Key.Item2];
                if (
                    Vector3.Distance(a, b)
                    < GameConfiguration.Float(Room_Vault_Build_Value3)
                )
                {
                    continue;
                }

                List<Vector3> arch = ArchPath(a, b, rise);
                float width2 =
                    edge.Value.Count == 1
                        ? GameConfiguration.Float(Room_Vault_Build_RibArg34)
                        : GameConfiguration.Float(Room_Vault_Build_RibArg35);
                Rib(
                    ribs,
                    arch,
                    width2,
                    GameConfiguration.Float(Room_Vault_Build_RibArg44)
                );
                if (edge.Value.Count != 1)
                {
                    continue;
                }

                Vector3 inward = Vector3.Cross(Vector3.up, (b - a).normalized);
                if (Vector3.Dot(inward, edge.Value.Center - a) < 0f)
                {
                    inward = -inward;
                }

                Lunette(lunettes, arch, spring, inward, floorHeight);
            }
        }

        /// <summary>
        /// Builds vault bays, ribs and lunettes from the measured floor
        /// polygons.
        /// </summary>
        /// <param name="room">The room.</param>
        /// <param name="spring">The spring.</param>
        /// <param name="rise">The rise.</param>
        /// <param name="shell">The shell.</param>
        /// <param name="lunettes">The lunettes.</param>
        /// <param name="ribs">The ribs.</param>
        /// <param name="bayCount">
        /// The bay count updated by this operation.
        /// </param>
        private static void BuildFloorVaults(
            MRUKRoom room,
            float spring,
            float rise,
            Geometry shell,
            Geometry lunettes,
            Geometry ribs,
            ref int bayCount
        )
        {
            foreach (MRUKAnchor floor in room.FloorAnchors)
            {
                if (
                    floor.PlaneBoundary2D.Count
                    < GameConfiguration.Integer(Room_Vault_Build_Value)
                )
                {
                    continue;
                }

                Triangulator.TriangulatePoints(
                    floor.PlaneBoundary2D,
                    null,
                    out Vector2[] outline,
                    out int[] triangles
                );
                Vector3[] points = new Vector3[outline.Length];
                for (int i = 0; i < points.Length; i++)
                {
                    Vector3 p = floor.transform.TransformPoint(outline[i]);
                    points[i] = new Vector3(p.x, spring, p.z);
                }

                List<int[]> bays = Partition(points, triangles);
                bayCount += bays.Count;
                Dictionary<
                    (int Start, int End),
                    (int Count, Vector3 Center)
                > edges =
                    new Dictionary<(int, int), (int Count, Vector3 Center)>();
                foreach (int[] bay in bays)
                {
                    Vector3[] corners = bay.Select(index => points[index])
                        .ToArray();
                    Vector3 center =
                        corners.Aggregate(Vector3.zero, (sum, p) => sum + p)
                        / corners.Length;
                    BuildBay(shell, ribs, corners, center, rise);

                    for (int i = 0; i < bay.Length; i++)
                    {
                        int a = bay[i];
                        int b = bay[(i + 1) % bay.Length];
                        (int, int) key = (Mathf.Min(a, b), Mathf.Max(a, b));
                        edges.TryGetValue(
                            key,
                            out (int Count, Vector3 Center) value
                        );
                        edges[key] = (value.Count + 1, center);
                    }
                }

                BuildBayEdges(spring, rise, lunettes, ribs, points, edges);

                Cornice(ribs, floor, spring);
            }
        }

        /// <summary>Computes spawn.</summary>
        /// <param name="name">The name associated with the entry.</param>
        /// <param name="geometry">The geometry.</param>
        /// <param name="material">
        /// The material applied to the generated surface.
        /// </param>
        /// <returns>The resulting mesh renderer.</returns>
        private MeshRenderer Spawn(
            string name,
            Geometry geometry,
            Material material
        )
        {
            if (geometry.TriangleCount == 0)
            {
                return null;
            }

            GameObject piece = new GameObject(name);
            piece.transform.SetParent(this.transform, false);
            piece.transform.SetPositionAndRotation(
                Vector3.zero,
                Quaternion.identity
            );
            Mesh mesh = geometry.ToMesh(name);
            this._ownedMeshes.Add(mesh);
            piece.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = piece.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
            return renderer;
        }

        /// <summary>Adds masonry.</summary>
        /// <param name="backing">The backing.</param>
        /// <param name="stone">The stone.</param>
        /// <param name="mortar">The mortar.</param>
        /// <param name="inward">The inward.</param>
        /// <param name="spacing">The spacing.</param>
        /// <param name="depth">The depth.</param>
        private void AddMasonry(
            MeshRenderer backing,
            Material stone,
            Material mortar,
            Vector3 inward,
            float spacing,
            float depth
        )
        {
            if (!backing)
            {
                return;
            }

            MeshRenderer blocks = MasonryRelief.Attach(
                backing,
                backing.GetComponent<MeshFilter>().sharedMesh,
                stone,
                mortar,
                inward,
                (spacing, depth)
            );
            if (!blocks)
            {
                return;
            }

            Mesh mesh = blocks.GetComponent<MeshFilter>().sharedMesh;
            this._ownedMeshes.Add(mesh);
            Debug.Log(
                GameConfiguration.Format(
                    TextId.Room_Masonry_ReliefTriangles,
                    backing.name,
                    mesh.GetIndexCount(0) / UnitConstants.IndicesPerTriangle
                )
            );
        }

        /// <summary>Releases resources owned by the component.</summary>
        private void OnDestroy()
        {
            foreach (Mesh mesh in this._ownedMeshes)
            {
                if (mesh)
                {
                    Destroy(mesh);
                }
            }
        }

        /// <summary>Manages geometry data and behavior.</summary>
        private sealed class Geometry
        {
            private readonly List<Vector3> _vertices = new();
            private readonly List<Vector2> _uv = new();
            private readonly List<int> _triangles = new();

            /// <summary>Gets the triangle count.</summary>
            public int TriangleCount =>
                this._triangles.Count / UnitConstants.IndicesPerTriangle;

            /// <summary>Computes position.</summary>
            /// <param name="index">The index.</param>
            /// <returns>The resulting vector 3.</returns>
            public Vector3 Position(int index) => this._vertices[index];

            /// <summary>Computes vertex.</summary>
            /// <param name="point">The point being evaluated.</param>
            /// <param name="coordinates">The coordinates.</param>
            /// <returns>The resulting int.</returns>
            public int Vertex(Vector3 point, Vector2 coordinates)
            {
                int index = this._vertices.Count;
                this._vertices.Add(point);
                this._uv.Add(coordinates);
                return index;
            }

            /// <summary>Computes triangle.</summary>
            /// <param name="a">The A input.</param>
            /// <param name="b">The B input.</param>
            /// <param name="c">The C input.</param>
            /// <param name="desiredNormal">The desired normal.</param>
            public void Triangle(int a, int b, int c, Vector3 desiredNormal)
            {
                Vector3 normal = Vector3.Cross(
                    this._vertices[b] - this._vertices[a],
                    this._vertices[c] - this._vertices[a]
                );
                if (
                    normal.sqrMagnitude
                    < GameConfiguration.Float(Room_Vault_Triangle_Value)
                )
                {
                    return;
                }

                if (Vector3.Dot(normal, desiredNormal) < 0f)
                {
                    (b, c) = (c, b);
                }

                this._triangles.Add(a);
                this._triangles.Add(b);
                this._triangles.Add(c);
            }

            /// <summary>Computes to mesh.</summary>
            /// <param name="name">The name associated with the entry.</param>
            /// <returns>The resulting mesh.</returns>
            public Mesh ToMesh(string name)
            {
                Mesh mesh = new Mesh
                {
                    name = name,
                    indexFormat =
                        this._vertices.Count > ushort.MaxValue
                            ? IndexFormat.UInt32
                            : IndexFormat.UInt16,
                };
                mesh.SetVertices(this._vertices);
                mesh.SetUVs(0, this._uv);
                mesh.SetTriangles(this._triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
