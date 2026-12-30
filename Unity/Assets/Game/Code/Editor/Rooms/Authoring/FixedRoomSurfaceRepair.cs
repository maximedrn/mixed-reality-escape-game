namespace Project.Editor
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using Project.Core.Configuration;
    using Project.Spatial.Infrastructure;
    using UnityEditor;
    using UnityEngine;
    using static Project.Editor.Constants.FixedRoomSurfaceRepairConstants;
    using Object = UnityEngine.Object;

    /// <summary>
    /// Keeps the collision shell calibrated while separating the visible mortar
    /// and relief.
    /// </summary>
    internal static class FixedRoomSurfaceRepair
    {
        /// <summary>Computes repair.</summary>
        /// <param name="room">
        /// The room whose geometry or state is being processed.
        /// </param>
        /// <param name="scenePath">The scene path.</param>
        public static void Repair(Transform room, string scenePath)
        {
            MeshFilter[] filters = room.GetComponentsInChildren<MeshFilter>(
                true
            );
            string folder = Path.GetDirectoryName(scenePath)
                .Replace(
                    ConfigurationProtocol.WindowsPathSeparator,
                    ConfigurationProtocol.AssetPathSeparator
                );
            string meshPath = folder + SeparatedSurfaceBackingsAsset;
            int backingCount = 0;
            int duplicateCount = 0;
            long triangles = 0;
            long furnitureTriangles = 0;
            Dictionary<
                (
                    Mesh Mesh,
                    Vector3 Position,
                    Quaternion Rotation,
                    Vector3 LossyScale
                ),
                MeshRenderer
            > seen =
                new Dictionary<
                    (Mesh, Vector3, Quaternion, Vector3),
                    MeshRenderer
                >();
            RepairSurfaceMeshes(
                filters,
                meshPath,
                ref backingCount,
                ref duplicateCount,
                ref triangles,
                ref furnitureTriangles,
                seen
            );

            // The vault's collar covers the junction; keep infill outside the
            // original wall's height.
            TrimVaultJunctions(room, filters, meshPath);

            OVRCameraRig rig = Object.FindFirstObjectByType<OVRCameraRig>(
                FindObjectsInactive.Include
            );
            if (rig)
            {
                foreach (
                    Camera camera in rig.GetComponentsInChildren<Camera>(true)
                )
                {
                    camera.nearClipPlane = RepairNearClipPlane;
                    camera.farClipPlane = RepairFarClipPlane;
                    EditorUtility.SetDirty(camera);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(
                        camera
                    );
                }
            }

            object formatInput = Object
                .FindObjectsByType<OVRCameraRig>(
                    FindObjectsInactive.Include,
                    FindObjectsSortMode.None
                )
                .Length;
            Debug.Log(
                GameConfiguration.Format(
                    TextId.Editor_SurfaceRepair_Summary,
                    filters.Length,
                    triangles,
                    furnitureTriangles,
                    backingCount,
                    duplicateCount,
                    formatInput
                )
            );
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Repairs duplicate renderers and creates separated surface backings.
        /// </summary>
        /// <param name="filters">The filters.</param>
        /// <param name="meshPath">The mesh path.</param>
        /// <param name="backingCount">
        /// The backing count updated by this operation.
        /// </param>
        /// <param name="duplicateCount">
        /// The duplicate count updated by this operation.
        /// </param>
        /// <param name="triangles">
        /// The triangles updated by this operation.
        /// </param>
        /// <param name="furnitureTriangles">
        /// The furniture triangles updated by this operation.
        /// </param>
        /// <param name="seen">The seen.</param>
        private static void RepairSurfaceMeshes(
            MeshFilter[] filters,
            string meshPath,
            ref int backingCount,
            ref int duplicateCount,
            ref long triangles,
            ref long furnitureTriangles,
            Dictionary<
                (
                    Mesh Mesh,
                    Vector3 Position,
                    Quaternion Rotation,
                    Vector3 LossyScale
                ),
                MeshRenderer
            > seen
        )
        {
            foreach (MeshFilter filter in filters)
            {
                if (filter.name is DistanceLOD or MediumLOD or FarLOD)
                {
                    continue;
                }

                if (
                    !filter.gameObject.activeInHierarchy
                    || !filter.sharedMesh
                    || !filter.TryGetComponent(out MeshRenderer renderer)
                    || !renderer.enabled
                )
                {
                    continue;
                }

                Mesh mesh = filter.sharedMesh;
                long count = 0;
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    count += mesh.GetIndexCount(sub) / RepairCount;
                }

                triangles += count;
                if (
                    filter.transform.parent
                    && filter.transform.parent.name == ScanSpaceFurniture
                )
                {
                    furnitureTriangles += count;
                }

                (
                    Mesh Mesh,
                    Vector3 Position,
                    Quaternion Rotation,
                    Vector3 LossyScale
                ) key = (
                    mesh,
                    filter.transform.position,
                    filter.transform.rotation,
                    filter.transform.lossyScale
                );
                if (
                    seen.TryGetValue(key, out MeshRenderer existing)
                    && existing.sharedMaterials.SequenceEqual(
                        renderer.sharedMaterials
                    )
                )
                {
                    renderer.enabled = false;
                    duplicateCount++;
                    continue;
                }

                seen[key] = renderer;
                RepairBacking(filter, filters, meshPath, ref backingCount);
            }
        }

        /// <summary>
        /// Finds the matching relief and creates its continuous, separated
        /// backing.
        /// </summary>
        /// <param name="filter">The filter.</param>
        /// <param name="filters">The filters.</param>
        /// <param name="meshPath">The mesh path.</param>
        /// <param name="backingCount">The backing count.</param>
        private static void RepairBacking(
            MeshFilter filter,
            MeshFilter[] filters,
            string meshPath,
            ref int backingCount
        )
        {
            if (
                !filter.name.StartsWith(
                    WALLFACEEffectMesh,
                    StringComparison.Ordinal
                )
                && !filter.name.StartsWith(
                    FLOOREffectMesh,
                    StringComparison.Ordinal
                )
            )
            {
                return;
            }

            if (
                !filter.TryGetComponent(out MeshCollider collider)
                || !collider.sharedMesh
            )
            {
                return;
            }

            Mesh source = collider.sharedMesh;
            MeshFilter relief = filters.FirstOrDefault(candidate =>
                candidate.name == BeveledStoneBlocks
                && candidate.sharedMesh
                && Vector3.Distance(
                    candidate.transform.position,
                    filter.transform.position
                ) < RepairRelief
                && Quaternion.Angle(
                    candidate.transform.rotation,
                    filter.transform.rotation
                ) < RepairRelief2
            );
            if (!relief)
            {
                return;
            }

            Vector3 normal =
                Vector3.forward
                * Mathf.Sign(
                    relief.sharedMesh.bounds.center.z - source.bounds.center.z
                );
            if (normal.sqrMagnitude < RepairValue)
            {
                return;
            }

            string name = Separated + source.name;
            Mesh copy = AssetDatabase
                .LoadAllAssetsAtPath(meshPath)
                .OfType<Mesh>()
                .FirstOrDefault(candidate => candidate.name == name);
            CreateSurfaceBacking(meshPath, source, normal, name, ref copy);

            filter.sharedMesh = copy;
            EditorUtility.SetDirty(filter);
            backingCount++;
        }

        /// <summary>
        /// Trims upper wall backings at the vault spring line.
        /// </summary>
        /// <param name="room">The room.</param>
        /// <param name="filters">The filters.</param>
        /// <param name="meshPath">The mesh path.</param>
        private static void TrimVaultJunctions(
            Transform room,
            MeshFilter[] filters,
            string meshPath
        )
        {
            if (
                room.TryGetComponent<RoomSnapshotPreview>(
                    out RoomSnapshotPreview snapshot
                )
            )
            {
                float spring = snapshot.RoomBounds.max.y;
                TrimUpperWallMeshes(room, filters, meshPath, spring);
            }
        }

        /// <summary>
        /// Creates a separated mesh backing when it is missing.
        /// </summary>
        /// <param name="meshPath">The mesh path.</param>
        /// <param name="source">The source.</param>
        /// <param name="normal">The normal.</param>
        /// <param name="name">The name.</param>
        /// <param name="copy">The copy updated by this operation.</param>
        private static void CreateSurfaceBacking(
            string meshPath,
            Mesh source,
            Vector3 normal,
            string name,
            ref Mesh copy
        )
        {
            if (!copy)
            {
                copy = Object.Instantiate(source);
                copy.name = name;
                Vector3[] vertices = copy.vertices;
                for (int i = 0; i < vertices.Length; i++)
                {
                    vertices[i] -= normal * RepairVerticesI;
                }

                copy.vertices = vertices;
                copy.RecalculateBounds();
                if (!File.Exists(meshPath))
                {
                    ArtAssetPaths.EnsureParent(meshPath);
                    AssetDatabase.CreateAsset(copy, meshPath);
                }
                else
                {
                    AssetDatabase.AddObjectToAsset(copy, meshPath);
                }
            }
        }

        /// <summary>
        /// Trims the upper wall meshes against the measured room boundary.
        /// </summary>
        /// <param name="room">The room.</param>
        /// <param name="filters">The filters.</param>
        /// <param name="meshPath">The mesh path.</param>
        /// <param name="spring">The spring.</param>
        private static void TrimUpperWallMeshes(
            Transform room,
            MeshFilter[] filters,
            string meshPath,
            float spring
        )
        {
            foreach (
                MeshFilter filter in filters.Where(candidate =>
                    candidate.name == UpperWallInfill
                    || (
                        candidate.name == BeveledStoneBlocks
                        && candidate.sharedMesh
                        && candidate.transform.position.sqrMagnitude
                            < RepairWhereArgument1
                        && candidate.sharedMesh.bounds.min.y
                            > spring - RepairRelief2
                        && candidate.sharedMesh.bounds.min.y
                            < spring + RepairWhereArgument12
                    )
                )
            )
            {
                if (
                    !filter.sharedMesh
                    || filter.sharedMesh.name.StartsWith(
                        TrimmedJunction,
                        StringComparison.Ordinal
                    )
                )
                {
                    continue;
                }

                Mesh copy = Object.Instantiate(filter.sharedMesh);
                copy.name = TrimmedJunction + filter.sharedMesh.name;
                Vector3[] vertices = copy.vertices;
                for (int i = 0; i < vertices.Length; i++)
                {
                    Vector3 world = filter.transform.TransformPoint(
                        vertices[i]
                    );
                    float maxInput = room.TransformPoint(
                        new Vector3(0, spring + RepairY, 0)
                    ).y;
                    world.y = Mathf.Max(world.y, maxInput);
                    vertices[i] = filter.transform.InverseTransformPoint(world);
                }

                copy.vertices = vertices;
                copy.RecalculateBounds();
                copy.RecalculateNormals();
                copy.RecalculateTangents();
                if (!File.Exists(meshPath))
                {
                    ArtAssetPaths.EnsureParent(meshPath);
                    AssetDatabase.CreateAsset(copy, meshPath);
                }
                else
                {
                    AssetDatabase.AddObjectToAsset(copy, meshPath);
                }

                filter.sharedMesh = copy;
                EditorUtility.SetDirty(filter);
            }
        }
    }
}
