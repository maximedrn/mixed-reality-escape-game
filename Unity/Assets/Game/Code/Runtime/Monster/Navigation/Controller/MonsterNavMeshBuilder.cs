namespace Project.Monster
{
    using System;
    using System.Collections.Generic;
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using UnityEngine;
    using UnityEngine.AI;
    using static Project.Monster.Constants.MonsterNavigationConstants;

    /// <summary>Manages monster nav mesh builder data and behavior.</summary>
    public static class MonsterNavMeshBuilder
    {
        /// <summary>Gets the radius.</summary>
        public static float Radius =>
            GameConfiguration.Float(SettingId.Monster_Navigation_Radius);

        /// <summary>Gets the height.</summary>
        public static float Height =>
            GameConfiguration.Float(SettingId.Monster_Navigation_Height);

        /// <summary>
        /// Bakes only floor and physical room colliders. Furniture cannot
        /// become walkable.
        /// </summary>
        /// <param name="room">
        /// The transform containing the calibrated room geometry.
        /// </param>
        /// <returns>
        /// The triangular navigation graph constructed from the room colliders.
        /// </returns>
        public static MonsterNavigation Build(Transform room)
        {
            List<NavMeshBuildSource> sources = new List<NavMeshBuildSource>();
            Bounds bounds = default;
            bool floorFound = false;
            CollectNavigationSources(room, sources, ref bounds, ref floorFound);

            if (!floorFound)
            {
                return null;
            }

            bounds.Expand(
                new Vector3(
                    1f,
                    GameConfiguration.Float(
                        SettingId.Monster_Navigation_Build_ExpandArgument2_Y
                    ),
                    1f
                )
            );
            NavMeshBuildSettings settings = NavMesh.GetSettingsByIndex(0);
            settings.agentRadius = Radius;

            // Preserve narrow openings in the graph for rooms with a
            // measured doorway. The full-height cast still guards all
            // ordinary steps outside the crouched passage.
            settings.agentHeight = Height;
            if (room.GetComponentInChildren<MonsterDoorway>())
            {
                settings.agentHeight = GameConfiguration.Float(
                    SettingId.Monster_Animation_Contact_DoorHeight
                );
            }

            settings.agentClimb = GameConfiguration.Float(
                SettingId.Monster_Navigation_Build_AgentClimb
            );
            settings.agentSlope = GameConfiguration.Float(
                SettingId.Monster_Navigation_Build_AgentSlope
            );
            settings.overrideVoxelSize = true;
            settings.voxelSize = GameConfiguration.Float(
                SettingId.Monster_Navigation_Build_VoxelSize
            );
            settings.overrideTileSize = true;
            settings.tileSize = GameConfiguration.Integer(
                SettingId.Monster_Navigation_Build_TileSize
            );
            settings.minRegionArea = GameConfiguration.Float(
                SettingId.Monster_Navigation_Build_MinRegionArea
            );
            NavMeshData data = NavMeshBuilder.BuildNavMeshData(
                settings,
                sources,
                bounds,
                Vector3.zero,
                Quaternion.identity
            );
            if (!data)
            {
                return null;
            }

            // Extract the dedicated mesh in isolation; all gameplay waypoints
            // remain room-local.
            Vector3 offset = new(
                GameConfiguration.Float(
                    SettingId.Monster_Navigation_Build_Offset
                ),
                0f,
                GameConfiguration.Float(
                    SettingId.Monster_Navigation_Build_Offset2
                )
            );
            NavMeshDataInstance instance = NavMesh.AddNavMeshData(
                data,
                offset,
                Quaternion.identity
            );
            try
            {
                NavMeshTriangulation triangulation =
                    NavMesh.CalculateTriangulation();
                List<Vector3> vertices = new List<Vector3>();
                List<int> indices = new List<int>();
                for (
                    int i = 0;
                    i + MonsterNavigationValue < triangulation.indices.Length;
                    i += LinksLinks
                )
                {
                    Vector3 a =
                        triangulation.vertices[triangulation.indices[i]]
                        - offset;
                    Vector3 b =
                        triangulation.vertices[triangulation.indices[i + 1]]
                        - offset;
                    Vector3 c =
                        triangulation.vertices[
                            triangulation.indices[i + MonsterNavigationValue]
                        ] - offset;
                    if (
                        !bounds.Contains(
                            (a + b + c) / UnitConstants.IndicesPerTriangle
                        )
                        || triangulation.areas[i / LinksLinks] != 0
                    )
                    {
                        continue;
                    }

                    indices.Add(vertices.Count);
                    indices.Add(vertices.Count + 1);
                    indices.Add(vertices.Count + LastTriangleVertexOffset);
                    vertices.Add(a);
                    vertices.Add(b);
                    vertices.Add(c);
                }

                MonsterNavigation graph = new MonsterNavigation(
                    vertices.ToArray(),
                    indices.ToArray()
                );
                Debug.Log(
                    GameConfiguration.Format(
                        TextId.Monster_NavigationBuilt,
                        graph.Count,
                        sources.Count
                    )
                );
                return graph.Count > 0 ? graph : null;
            }
            finally
            {
                instance.Remove();
                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(data);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(data);
                }
            }
        }

        /// <summary>Computes encapsulate floor.</summary>
        /// <param name="local">The local.</param>
        /// <param name="matrix">The matrix.</param>
        /// <param name="bounds">The bounds updated by the operation.</param>
        /// <param name="floorFound">Whether to use floor found.</param>
        private static void EncapsulateFloor(
            Bounds local,
            Matrix4x4 matrix,
            ref Bounds bounds,
            ref bool floorFound
        )
        {
            for (int x = -1; x <= 1; x += MonsterNavigationValue)
            {
                for (int y = -1; y <= 1; y += MonsterNavigationValue)
                {
                    for (int z = -1; z <= 1; z += MonsterNavigationValue)
                    {
                        Vector3 point = matrix.MultiplyPoint3x4(
                            local.center
                                + Vector3.Scale(
                                    local.extents,
                                    new Vector3(x, y, z)
                                )
                        );
                        EncapsulateFloorPoint(
                            point,
                            ref bounds,
                            ref floorFound
                        );
                    }
                }
            }
        }

        /// <summary>Computes encapsulate floor point.</summary>
        /// <param name="point">The point being evaluated.</param>
        /// <param name="bounds">The bounds updated by the operation.</param>
        /// <param name="floorFound">Whether to use floor found.</param>
        private static void EncapsulateFloorPoint(
            Vector3 point,
            ref Bounds bounds,
            ref bool floorFound
        )
        {
            if (!floorFound)
            {
                bounds = new Bounds(point, Vector3.zero);
                floorFound = true;
            }
            else
            {
                bounds.Encapsulate(point);
            }
        }

        /// <summary>
        /// Collects non-trigger room colliders and calculates floor bounds.
        /// </summary>
        /// <param name="room">The room.</param>
        /// <param name="sources">The sources.</param>
        /// <param name="bounds">The bounds updated by this operation.</param>
        /// <param name="floorFound">
        /// The floor found updated by this operation.
        /// </param>
        private static void CollectNavigationSources(
            Transform room,
            List<NavMeshBuildSource> sources,
            ref Bounds bounds,
            ref bool floorFound
        )
        {
            foreach (
                Collider collider in room.GetComponentsInChildren<Collider>()
            )
            {
                Rigidbody item = collider.attachedRigidbody;
                if (
                    !collider.enabled
                    || collider.isTrigger
                    || (item && !item.isKinematic)
                )
                {
                    // A movable prop can leave this position after baking.
                    continue;
                }

                Matrix4x4 matrix =
                    room.worldToLocalMatrix
                    * collider.transform.localToWorldMatrix;
                bool floor = collider.name.StartsWith(
                    FLOOREffectMesh,
                    StringComparison.Ordinal
                );
                if (collider is MeshCollider mesh && mesh.sharedMesh)
                {
                    sources.Add(
                        new NavMeshBuildSource
                        {
                            shape = NavMeshBuildSourceShape.Mesh,
                            sourceObject = mesh.sharedMesh,
                            transform = matrix,
                            area = floor ? 0 : 1,
                        }
                    );
                    if (floor)
                    {
                        EncapsulateFloor(
                            mesh.sharedMesh.bounds,
                            matrix,
                            ref bounds,
                            ref floorFound
                        );
                    }
                }
                else if (collider is BoxCollider box)
                {
                    sources.Add(
                        new NavMeshBuildSource
                        {
                            shape = NavMeshBuildSourceShape.Box,
                            size = box.size,
                            transform =
                                matrix * Matrix4x4.Translate(box.center),
                            area = 1,
                        }
                    );
                }
            }
        }
    }
}
