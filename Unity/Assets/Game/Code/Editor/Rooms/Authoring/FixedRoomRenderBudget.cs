namespace Project.Editor
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using Meta.XR;
    using Project.Core.Configuration;
    using Project.Editor.Constants;
    using Project.Spatial.Infrastructure;
    using UnityEditor;
    using UnityEngine;
    using UnityEngine.Rendering;
    using UnityEngine.Rendering.Universal;
    using UnityEngine.XR.OpenXR;
    using UnityEngine.XR.OpenXR.Features;
    using static Project.Editor.Constants.FixedRoomRenderBudgetConstants;

    /// <summary>
    /// Mobile render budget and distance-dependent furniture geometry for the
    /// fixed room.
    /// </summary>
    internal static class FixedRoomRenderBudget
    {
        /// <summary>
        /// Assigns the dependencies and settings used by the fixed room render
        /// budget.
        /// </summary>
        /// <param name="room">
        /// The room whose geometry or state is being processed.
        /// </param>
        /// <param name="scenePath">The scene path.</param>
        public static void Configure(Transform room, string scenePath)
        {
            UniversalRenderPipelineAsset pipeline =
                AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(
                    AssetsSettingsMobileRPAssetAsset
                );
            if (pipeline)
            {
                using SerializedObject settings = new SerializedObject(
                    pipeline
                );
                settings.FindProperty(MMSAA).intValue = ConfigureIntValue;
                settings.FindProperty(MRoomAdditionalShadows).boolValue = true;
                settings.FindProperty(MRenderScale).floatValue =
                    ConfigureFloatValue;
                settings.FindProperty(MEnableLODCrossFade).boolValue = true;
                settings
                    .FindProperty(MAdditionalLightsPerObjectLimit)
                    .intValue = ConfigureIntValue2;
                settings
                    .FindProperty(MAdditionalLightsShadowmapResolution)
                    .intValue = ConfigureIntValue3;
                settings.FindProperty(MShadowDistance).floatValue =
                    ConfigureFloatValue2;
                settings.FindProperty(MSoftShadowQuality).intValue = 1;
                settings.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(pipeline);
            }

            UniversalRendererData renderer =
                AssetDatabase.LoadAssetAtPath<UniversalRendererData>(
                    AssetsSettingsMobileRendererAsset
                );
            if (renderer)
            {
                using SerializedObject settings = new SerializedObject(
                    renderer
                );
                RenderingMode renderingMode = RenderingMode.Forward;
                settings.FindProperty(MRenderingMode).intValue =
                    (int)renderingMode;
                settings.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(renderer);
            }

            OpenXRSettings xr = OpenXRSettings.GetSettingsForBuildTargetGroup(
                BuildTargetGroup.Android
            );
            MetaXRFoveationFeature foveation =
                xr?.GetFeature<MetaXRFoveationFeature>();
            if (foveation)
            {
                foveation.enabled = true;
                EditorUtility.SetDirty(foveation);
            }

            SpaceWarpFeature spaceWarp = xr?.GetFeature<SpaceWarpFeature>();
            if (spaceWarp)
            {
                spaceWarp.enabled = false;
                EditorUtility.SetDirty(spaceWarp);
            }

            foreach (Light light in room.GetComponentsInChildren<Light>(true))
            {
                if (
                    light.name.StartsWith(
                        ColdMoonlight,
                        StringComparison.Ordinal
                    )
                )
                {
                    light.shadows = LightShadows.None;
                }

                if (
                    light.shadows != LightShadows.None
                    && light.TryGetComponent(
                        out UniversalAdditionalLightData additional
                    )
                )
                {
                    using SerializedObject lightSettings = new SerializedObject(
                        additional
                    );
                    lightSettings
                        .FindProperty(MAdditionalLightsShadowResolutionTier)
                        .intValue = SalonShadowTier;
                    lightSettings.ApplyModifiedPropertiesWithoutUndo();
                }

                light.useViewFrustumForShadowCasterCull =
                    light.type != LightType.Directional;
                EditorUtility.SetDirty(light);
            }

            ApplyQuest3Scale();
            CreateFurnitureLods(room, scenePath);
            ConfigureTextureStreaming(room);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Caps Quest startup supersampling.</summary>
        internal static void ApplyQuest3Scale()
        {
            OVRManager manager =
                UnityEngine.Object.FindFirstObjectByType<OVRManager>(
                    FindObjectsInactive.Include
                );
            if (!manager || !manager.enableDynamicResolution)
            {
                return;
            }

            UniversalRenderPipelineAsset pipeline =
                AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(
                    AssetsSettingsMobileRPAssetAsset
                );
            if (!pipeline)
            {
                return;
            }

            manager.UpdateDynamicResolutionVersion();
            float maximum = Mathf.Min(
                pipeline.renderScale,
                manager.quest3MaxDynamicResolutionScale
            );

            // OVRManager assigns both the eye texture and URP scale at boot.
            manager.quest3MaxDynamicResolutionScale = maximum;
            manager.quest3MinDynamicResolutionScale = Mathf.Min(
                maximum,
                manager.quest3MinDynamicResolutionScale
            );
            PrefabUtility.RecordPrefabInstancePropertyModifications(manager);
            EditorUtility.SetDirty(manager);
        }

        /// <summary>Computes store mesh.</summary>
        /// <param name="mesh">The mesh to inspect or modify.</param>
        /// <param name="name">The name associated with the entry.</param>
        /// <param name="assetPath">The asset path.</param>
        /// <returns>The resulting mesh.</returns>
        internal static Mesh StoreMesh(Mesh mesh, string name, string assetPath)
        {
            mesh.name = name;
            Mesh existing = AssetDatabase
                .LoadAllAssetsAtPath(assetPath)
                .OfType<Mesh>()
                .FirstOrDefault(candidate => candidate.name == name);
            if (existing)
            {
                EditorUtility.CopySerialized(mesh, existing);
                EditorUtility.SetDirty(existing);
                UnityEngine.Object.DestroyImmediate(mesh);
                return existing;
            }

            if (!File.Exists(assetPath))
            {
                ArtAssetPaths.EnsureParent(assetPath);
                AssetDatabase.CreateAsset(mesh, assetPath);
            }
            else
            {
                AssetDatabase.AddObjectToAsset(mesh, assetPath);
            }

            return mesh;
        }

        /// <summary>Creates furniture lods.</summary>
        /// <param name="room">
        /// The room whose geometry or state is being processed.
        /// </param>
        /// <param name="scenePath">The scene path.</param>
        private static void CreateFurnitureLods(
            Transform room,
            string scenePath
        )
        {
            Transform group = room.Find(ScanSpaceFurniture);
            if (!group)
            {
                return;
            }

            if (!group.GetComponent<FixedRoomFurnitureLod>())
            {
                group.gameObject.AddComponent<FixedRoomFurnitureLod>();
            }

            ScanSpaceSceneBuilder.RestoreFirstFurnitureName(group, scenePath);
            string assetPath =
                Path.GetDirectoryName(scenePath)
                    .Replace(
                        ConfigurationProtocol.WindowsPathSeparator,
                        ConfigurationProtocol.AssetPathSeparator
                    ) + FurnitureFittedLodsAsset;
            long closeTriangles = 0,
                mediumTriangles = 0,
                farTriangles = 0;
            long originalVertices = 0,
                optimizedVertices = 0;
            BuildFurnitureLodMeshes(
                group,
                assetPath,
                ref closeTriangles,
                ref mediumTriangles,
                ref farTriangles,
                ref originalVertices,
                ref optimizedVertices
            );

            Debug.Log(
                GameConfiguration.Format(
                    TextId.Editor_RoomBudget_LodSummary,
                    closeTriangles,
                    mediumTriangles,
                    farTriangles,
                    originalVertices,
                    optimizedVertices
                )
            );
        }

        /// <summary>Validates fitted mesh.</summary>
        /// <param name="source">The input to read or transform.</param>
        /// <param name="fitted">The fitted.</param>
        /// <param name="name">The name associated with the entry.</param>
        private static void ValidateFittedMesh(
            Mesh source,
            Mesh fitted,
            string name
        )
        {
            if (
                (source.bounds.size - fitted.bounds.size).magnitude
                    > ValidateFittedMeshValue
                || (source.bounds.center - fitted.bounds.center).magnitude
                    > ValidateFittedMeshValue
                || source.subMeshCount != fitted.subMeshCount
            )
            {
                throw new InvalidOperationException(
                    GameConfiguration.Format(
                        TextId.Editor_RoomBudget_BoundsChanged,
                        name
                    )
                );
            }

            for (int sub = 0; sub < source.subMeshCount; sub++)
            {
                if (
                    source.GetIndexCount(sub) > 0
                    && fitted.GetIndexCount(sub) == 0
                )
                {
                    throw new InvalidOperationException(
                        GameConfiguration.Format(
                            TextId.Editor_RoomBudget_MaterialLost,
                            sub,
                            name
                        )
                    );
                }
            }
        }

        /// <summary>Creates LOD renderer.</summary>
        /// <param name="piece">The piece.</param>
        /// <param name="original">The original.</param>
        /// <param name="name">The name associated with the entry.</param>
        /// <param name="mesh">The mesh to inspect or modify.</param>
        /// <returns>The resulting mesh renderer.</returns>
        private static MeshRenderer CreateLodRenderer(
            Transform piece,
            MeshRenderer original,
            string name,
            Mesh mesh
        )
        {
            GameObject child = new GameObject(name);
            child.transform.SetParent(piece, false);
            child.layer = piece.gameObject.layer;
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = child.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = original.sharedMaterials;
            renderer.shadowCastingMode = original.shadowCastingMode;
            renderer.receiveShadows = original.receiveShadows;
            renderer.lightProbeUsage = original.lightProbeUsage;
            renderer.reflectionProbeUsage = original.reflectionProbeUsage;
            renderer.renderingLayerMask = original.renderingLayerMask;
            return renderer;
        }

        /// <summary>Computes triangle count.</summary>
        /// <param name="mesh">The mesh to inspect or modify.</param>
        /// <returns>The resulting int.</returns>
        private static int TriangleCount(Mesh mesh)
        {
            int count = 0;
            for (int sub = 0; sub < mesh.subMeshCount; sub++)
            {
                count += (int)mesh.GetIndexCount(sub) / TriangleCountCount;
            }

            return count;
        }

        // The procedural fitter emits separate vertices for every triangle.
        // Reuse only
        // vertices whose complete rendering attributes are identical, keeping
        // all faces.

        /// <summary>Computes compact.</summary>
        /// <param name="source">The input to read or transform.</param>
        /// <returns>The resulting mesh.</returns>
        private static Mesh Compact(Mesh source)
        {
            Vector3[] sourcePositions = source.vertices,
                sourceNormals = source.normals;
            Vector2[] sourceUv = source.uv;
            Vector4[] sourceTangents = source.tangents;
            Color32[] sourceColors = source.colors32;
            if (
                sourceNormals.Length != source.vertexCount
                || sourceUv.Length != source.vertexCount
                || sourceTangents.Length != source.vertexCount
                || sourceColors.Length != source.vertexCount
            )
            {
                return UnityEngine.Object.Instantiate(source);
            }

            List<Vector3> positions = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<Vector4> tangents = new List<Vector4>();
            List<Color32> colors = new List<Color32>();
            List<int[]> submeshes = new List<int[]>();
            Dictionary<(Vector3, Vector3, Vector2, Vector4, Color32), int> map =
                new Dictionary<
                    (Vector3, Vector3, Vector2, Vector4, Color32),
                    int
                >();
            for (int sub = 0; sub < source.subMeshCount; sub++)
            {
                int[] indices = source.GetTriangles(sub);
                for (int i = 0; i < indices.Length; i++)
                {
                    int index = indices[i];
                    (Vector3, Vector3, Vector2, Vector4, Color32) key = (
                        sourcePositions[index],
                        sourceNormals[index],
                        sourceUv[index],
                        sourceTangents[index],
                        sourceColors[index]
                    );
                    if (!map.TryGetValue(key, out int id))
                    {
                        id = positions.Count;
                        map.Add(key, id);
                        positions.Add(key.Item1);
                        normals.Add(key.Item2);
                        uv.Add(key.Item3);
                        tangents.Add(key.Item4);
                        colors.Add(key.Item5);
                    }

                    indices[i] = id;
                }

                submeshes.Add(indices);
            }

            Mesh mesh = new Mesh
            {
                indexFormat =
                    positions.Count > ushort.MaxValue
                        ? IndexFormat.UInt32
                        : IndexFormat.UInt16,
            };
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uv);
            mesh.SetTangents(tangents);
            mesh.SetColors(colors);
            mesh.subMeshCount = submeshes.Count;
            for (int i = 0; i < submeshes.Count; i++)
            {
                mesh.SetTriangles(submeshes[i], i, false);
            }

            mesh.bounds = source.bounds;
            mesh.RecalculateUVDistributionMetrics();
            mesh.Optimize();
            return mesh;
        }

        /// <summary>Configures texture streaming.</summary>
        /// <param name="room">
        /// The room whose geometry or state is being processed.
        /// </param>
        private static void ConfigureTextureStreaming(Transform room)
        {
            HashSet<Mesh> meshes = new HashSet<Mesh>();
            foreach (
                MeshFilter filter in room.GetComponentsInChildren<MeshFilter>(
                    true
                )
            )
            {
                Mesh mesh = filter.sharedMesh;
                if (mesh && mesh.isReadable && meshes.Add(mesh))
                {
                    mesh.RecalculateUVDistributionMetrics();
                    EditorUtility.SetDirty(mesh);
                }
            }

            int count = 0;
            EnableTextureStreaming(ref count);

            Debug.Log(
                GameConfiguration.Format(
                    TextId.Editor_RoomBudget_StreamingSummary,
                    count,
                    meshes.Count
                )
            );
        }

        /// <summary>
        /// Generates and installs the furniture LOD meshes, accumulating
        /// geometry statistics.
        /// </summary>
        /// <param name="group">The group.</param>
        /// <param name="assetPath">The asset path.</param>
        /// <param name="closeTriangles">
        /// The close triangles updated by this operation.
        /// </param>
        /// <param name="mediumTriangles">
        /// The medium triangles updated by this operation.
        /// </param>
        /// <param name="farTriangles">
        /// The far triangles updated by this operation.
        /// </param>
        /// <param name="originalVertices">
        /// The original vertices updated by this operation.
        /// </param>
        /// <param name="optimizedVertices">
        /// The optimized vertices updated by this operation.
        /// </param>
        private static void BuildFurnitureLodMeshes(
            Transform group,
            string assetPath,
            ref long closeTriangles,
            ref long mediumTriangles,
            ref long farTriangles,
            ref long originalVertices,
            ref long optimizedVertices
        )
        {
            foreach (Transform piece in group)
            {
                BuildPieceLods(
                    assetPath,
                    ref closeTriangles,
                    ref mediumTriangles,
                    ref farTriangles,
                    ref originalVertices,
                    ref optimizedVertices,
                    piece
                );
            }
        }

        /// <summary>
        /// Enables mip streaming for eligible furniture and room textures.
        /// </summary>
        /// <param name="count">The count updated by this operation.</param>
        private static void EnableTextureStreaming(ref int count)
        {
            foreach (
                string folder in new[]
                {
                    AssetsGameArtTexturesFurniture,
                    AssetsGameArtTexturesRoom,
                }
            )
            {
                foreach (
                    string guid in AssetDatabase.FindAssets(
                        TTexture2D,
                        new[] { folder }
                    )
                )
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    string name = Path.GetFileNameWithoutExtension(path);
                    if (
                        !name.EndsWith(
                            FixedRoomRenderBudgetConstants.Color,
                            StringComparison.Ordinal
                        )
                        && !name.EndsWith(Normal, StringComparison.Ordinal)
                        && !name.EndsWith(Occlusion, StringComparison.Ordinal)
                        && !name.EndsWith(UnityMask, StringComparison.Ordinal)
                        && !name.EndsWith(Height, StringComparison.Ordinal)
                    )
                    {
                        continue;
                    }

                    if (
                        AssetImporter.GetAtPath(path)
                            is not TextureImporter importer
                        || !importer.mipmapEnabled
                    )
                    {
                        continue;
                    }

                    count++;
                    if (!importer.streamingMipmaps)
                    {
                        importer.streamingMipmaps = true;
                        importer.SaveAndReimport();
                    }
                }
            }
        }

        /// <summary>
        /// Creates the close, medium and far meshes for an individual furniture
        /// piece.
        /// </summary>
        /// <param name="assetPath">The asset path.</param>
        /// <param name="closeTriangles">
        /// The close triangles updated by this operation.
        /// </param>
        /// <param name="mediumTriangles">
        /// The medium triangles updated by this operation.
        /// </param>
        /// <param name="farTriangles">
        /// The far triangles updated by this operation.
        /// </param>
        /// <param name="originalVertices">
        /// The original vertices updated by this operation.
        /// </param>
        /// <param name="optimizedVertices">
        /// The optimized vertices updated by this operation.
        /// </param>
        /// <param name="piece">The piece.</param>
        private static void BuildPieceLods(
            string assetPath,
            ref long closeTriangles,
            ref long mediumTriangles,
            ref long farTriangles,
            ref long originalVertices,
            ref long optimizedVertices,
            Transform piece
        )
        {
            if (
                !piece.TryGetComponent(out MeshFilter filter)
                || !piece.TryGetComponent(out MeshRenderer original)
                || !filter.sharedMesh
            )
            {
                return;
            }

            Mesh source = filter.sharedMesh;
            foreach (
                string childName in new[] { DistanceLOD, MediumLOD, FarLOD }
            )
            {
                Transform previous = piece.Find(childName);
                if (previous)
                {
                    UnityEngine.Object.DestroyImmediate(previous.gameObject);
                }
            }

            LODGroup lod = piece.GetComponent<LODGroup>();
            if (!lod)
            {
                lod = piece.gameObject.AddComponent<LODGroup>();
            }

            original.enabled = true;
            lod.fadeMode = LODFadeMode.None;
            lod.SetLODs(new[] { new LOD(0f, new Renderer[] { original }) });
            lod.RecalculateBounds();
            int modelStart = piece.name.LastIndexOf(ModelNameStart);
            if (
                modelStart < 0
                || !piece.name.EndsWith(Value, StringComparison.Ordinal)
            )
            {
                return;
            }

            string prefabName = piece.name.Substring(
                modelStart + 1,
                piece.name.Length - modelStart - ConfigureIntValue2
            );
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                ArtAssetPaths.FurniturePrefab(prefabName)
            );
            if (!prefab || !prefab.GetComponent<ParametricFurniture>())
            {
                return;
            }

            // Each LOD uses the same fitted furniture. Only the small grooves
            // change, so the complete tabletop, legs, panels and fittings
            // remain.
            Vector3 dimensions = piece.TryGetComponent(out BoxCollider collider)
                ? collider.size
                : source.bounds.size;
            UnityEngine.Object targetObject = PrefabUtility.InstantiatePrefab(
                prefab
            );
            GameObject temporary = (GameObject)targetObject;
            try
            {
                ParametricFurniture furniture =
                    temporary.GetComponent<ParametricFurniture>();
                furniture.Resize(
                    dimensions,
                    true,
                    CreateFurnitureLodsResizeArgument3
                );
                Mesh medium = Compact(
                    temporary.GetComponent<MeshFilter>().sharedMesh
                );
                furniture.Resize(dimensions, false);
                Mesh far = Compact(
                    temporary.GetComponent<MeshFilter>().sharedMesh
                );
                ValidateFittedMesh(source, medium, piece.name);
                ValidateFittedMesh(source, far, piece.name);
                originalVertices += source.vertexCount;
                Mesh close = Compact(source);
                optimizedVertices += close.vertexCount;
                closeTriangles += TriangleCount(close);
                mediumTriangles += TriangleCount(medium);
                farTriangles += TriangleCount(far);
                filter.sharedMesh = StoreMesh(
                    close,
                    Close + piece.name,
                    assetPath
                );
                MeshRenderer middleRenderer = CreateLodRenderer(
                    piece,
                    original,
                    MediumLOD,
                    StoreMesh(medium, Medium + piece.name, assetPath)
                );
                MeshRenderer farRenderer = CreateLodRenderer(
                    piece,
                    original,
                    FarLOD,
                    StoreMesh(far, Far + piece.name, assetPath)
                );
                lod.SetLODs(
                    new[]
                    {
                        new LOD(
                            CreateFurnitureLodsSetLODsArgument1,
                            new Renderer[] { original }
                        ),
                        new LOD(
                            CreateFurnitureLodsSetLODsArgument12,
                            new Renderer[] { middleRenderer }
                        ),
                        new LOD(0f, new Renderer[] { farRenderer }),
                    }
                );
                lod.fadeMode = LODFadeMode.None;
                lod.animateCrossFading = false;
                lod.RecalculateBounds();
                EditorUtility.SetDirty(lod);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(temporary);
            }
        }
    }
}
