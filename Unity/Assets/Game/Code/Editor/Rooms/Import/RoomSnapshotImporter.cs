namespace Project.Editor
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.IO.Compression;
    using System.Linq;
    using Meta.XR.MRUtilityKit;
    using Newtonsoft.Json.Linq;
    using Project.Core.Configuration;
    using Project.Spatial.Constants;
    using Project.Spatial.Infrastructure;
    using UnityEditor;
    using UnityEditor.SceneManagement;
    using UnityEngine;
    using UnityEngine.Rendering;
    using UnityEngine.SceneManagement;
    using static Project.Editor.Constants.RoomSnapshotImporterConstants;

    /// <summary>
    /// Reconstructs an editable local Unity scene from the exact meshes
    /// generated on the Quest.
    /// </summary>
    public static class RoomSnapshotImporter
    {
        /// <summary>Imports from file.</summary>
        public static void ImportFromFile()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            string folder = Directory.Exists(RoomContentPaths.Mruk)
                ? RoomContentPaths.Mruk
                : ArtifactsRoomAppearance;
            string path = EditorUtility.OpenFilePanel(
                GameConfiguration.Text(TextId.Editor_RoomImport_SelectSnapshot),
                folder,
                Gz
            );
            if (!string.IsNullOrEmpty(path))
            {
                Import(path);
            }
        }

        /// <summary>Imports latest.</summary>
        public static void ImportLatest()
        {
            Import(
                Path.Combine(
                    ArtifactsRoomAppearance,
                    RoomSnapshotFileConstants.FileName
                )
            );
        }

        /// <summary>Imports latest and build fixed.</summary>
        public static void ImportLatestAndBuildFixed()
        {
            RoomAppearanceScene.Create();
            string path = Import(
                Path.Combine(
                    ArtifactsRoomAppearance,
                    RoomSnapshotFileConstants.FileName
                )
            );
            RoomAppearanceScene.BuildQuestScene(path);
        }

        /// <summary>Builds latest fixed.</summary>
        public static void BuildLatestFixed()
        {
            string scenePath =
                RoomContentPaths.LatestGameScene()
                ?? RoomContentPaths.LatestImportedScene()
                ?? throw new InvalidOperationException(
                    GameConfiguration.Text(
                        TextId.Editor_RoomImport_SceneRequired
                    )
                );
            EditorSceneManager.OpenScene(scenePath);
            RoomAppearanceScene.BuildQuestScene(scenePath);
        }

        /// <summary>Builds fixed scene.</summary>
        public static void BuildFixedScene()
        {
            if (!UnityEngine.Object.FindFirstObjectByType<FixedRoomAlignment>())
            {
                throw new InvalidOperationException(
                    GameConfiguration.Text(
                        TextId.Editor_RoomImport_SceneRequired
                    )
                );
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            RoomAppearanceScene.BuildQuestScene(
                SceneManager.GetActiveScene().path
            );
        }

        /// <summary>Imports.</summary>
        /// <param name="path">The file or asset path.</param>
        /// <returns>The resulting string.</returns>
        internal static string Import(string path)
        {
            string scan = Path.Combine(
                Path.GetDirectoryName(path),
                RoomSnapshotFileConstants.ScanFileName
            );
            if (!File.Exists(scan))
            {
                throw new FileNotFoundException(
                    GameConfiguration.Text(
                        TextId.Editor_RoomImport_ScanRequired
                    ),
                    scan
                );
            }

            ScanDocument document = JObject
                .Parse(File.ReadAllText(scan))
                .ToObject<ScanDocument>();
            ScanEntity scannedRoom = document.SpatialEntities.FirstOrDefault(
                entity =>
                    entity.RoomLayoutMETA != null
                    && !string.IsNullOrEmpty(entity.RoomLayoutMETA.FloorUuid)
            );
            FixedRoomAlignment.AnchorReference[] anchorReferences = document
                .SpatialEntities.Where(entity =>
                    entity.LocatableMETA != null
                    && (
                        entity.SemanticLabelMETA == FLOOR
                        || entity.SemanticLabelMETA == CEILING
                        || entity.SemanticLabelMETA == WALLFACE
                        || entity.SemanticLabelMETA == INNERWALLFACE
                    )
                )
                .Select(entity => new FixedRoomAlignment.AnchorReference(
                    entity.Uuid,
                    new Vector3(
                        entity.LocatableMETA.Position.x,
                        entity.LocatableMETA.Position.y,
                        -entity.LocatableMETA.Position.z
                    )
                ))
                .ToArray();
            if (scannedRoom == null || anchorReferences.Length < ImportValue)
            {
                throw new InvalidDataException(
                    GameConfiguration.Text(
                        TextId.Editor_RoomImport_AnchorsMissing
                    )
                );
            }

            using FileStream file = File.OpenRead(path);
            using GZipStream gzip = new GZipStream(
                file,
                CompressionMode.Decompress
            );
            using BinaryReader reader = new BinaryReader(gzip);
            if (reader.ReadString() != RoomSnapshotFileConstants.Signature)
            {
                throw new InvalidDataException(
                    GameConfiguration.Text(
                        TextId.Editor_RoomImport_UnsupportedSnapshot
                    )
                );
            }

            Bounds bounds = new Bounds(
                ReadVector3(reader),
                ReadVector3(reader)
            );
            Vector3 eyePosition = ReadVector3(reader);
            Quaternion eyeRotation = ReadRotation(reader);
            Color sky = ReadColor(reader),
                equator = ReadColor(reader),
                ground = ReadColor(reader);
            float ambientIntensity = reader.ReadSingle();

            Directory.CreateDirectory(RoomContentPaths.MrukImports);
            string folder = AssetDatabase.GenerateUniqueAssetPath(
                $"{RoomContentPaths.MrukImports}/{RoomContentPaths.Name(DateTime.Now)}"
            );
            Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
            string meshAsset = string.Format(ImportFormat2, folder);
            Dictionary<string, Material> materials = AssetIndex<Material>(
                TMaterial,
                AssetsGameArtMaterials
            );
            Dictionary<string, Texture2D> textures = AssetIndex<Texture2D>(
                TTexture2D,
                AssetsGameArtTextures
            );

            Scene scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene,
                NewSceneMode.Single
            );
            GameObject root = new GameObject(SalonSceneFixe);
            int meshCount = reader.ReadInt32();
            ReadGeometry(reader, meshAsset, materials, root, meshCount);

            int lightCount = reader.ReadInt32();
            for (int i = 0; i < lightCount; i++)
            {
                GameObject piece = new GameObject(reader.ReadString());
                piece.transform.SetParent(root.transform, false);
                ReadTransform(reader, piece.transform);
                Light light = piece.AddComponent<Light>();
                light.type = (LightType)reader.ReadInt32();
                light.color = ReadColor(reader);
                light.intensity = reader.ReadSingle();
                light.range = reader.ReadSingle();
                light.spotAngle = reader.ReadSingle();
                light.innerSpotAngle = reader.ReadSingle();
                light.shadows = (LightShadows)reader.ReadInt32();
                light.shadowStrength = reader.ReadSingle();
                light.shadowBias = reader.ReadSingle();
                light.shadowNormalBias = reader.ReadSingle();
                light.shadowNearPlane = reader.ReadSingle();
                if (
                    textures.TryGetValue(
                        ArtAssetPaths.Name(reader.ReadString()),
                        out Texture2D cookie
                    )
                )
                {
                    light.cookie = cookie;
                }
            }

            RenderSettings.skybox = null;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = equator;
            RenderSettings.ambientGroundColor = ground;
            RenderSettings.ambientIntensity = ambientIntensity;
            root.AddComponent<RoomSnapshotPreview>()
                .Configure(
                    bounds,
                    AssetDatabase.LoadAssetAtPath<Material>(
                        ArtAssetPaths.RoomMaterial(DirtyDriftingMist)
                    ),
                    AssetDatabase.LoadAssetAtPath<Material>(
                        ArtAssetPaths.RoomMaterial(SuspendedDustAndAsh)
                    )
                );

            GameObject cameraObject = new GameObject(QuestCapturedViewpoint);
            cameraObject.tag = MainCamera;
            cameraObject.transform.SetPositionAndRotation(
                eyePosition,
                eyeRotation
            );
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.nearClipPlane = ImportNearClipPlane;
            camera.farClipPlane = ImportFarClipPlane;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;

            UnityEngine.Object targetObject = PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(RigPrefab)
            );
            GameObject rigObject = (GameObject)targetObject;
            OVRCameraRig rig = rigObject.GetComponent<OVRCameraRig>();
            OVRManager manager = rigObject.GetComponent<OVRManager>();
            manager.isInsightPassthroughEnabled = true;
            using SerializedObject managerSettings = new SerializedObject(
                manager
            );
            OVRManager.TrackingOrigin trackingOrigin = OVRManager
                .TrackingOrigin
                .FloorLevel;
            managerSettings.FindProperty(TrackingOriginType).enumValueIndex =
                (int)trackingOrigin;
            managerSettings
                .FindProperty(PassthroughCameraPermission)
                .boolValue = false;
            managerSettings.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(manager);
            rigObject.AddComponent<OVRPassthroughLayer>();
            foreach (
                Camera eyeCamera in rigObject.GetComponentsInChildren<Camera>(
                    true
                )
            )
            {
                eyeCamera.clearFlags = CameraClearFlags.SolidColor;
                eyeCamera.backgroundColor = Color.clear;
                eyeCamera.nearClipPlane = ImportNearClipPlane;
                eyeCamera.farClipPlane = ImportFarClipPlane;
                PrefabUtility.RecordPrefabInstancePropertyModifications(
                    eyeCamera
                );
            }

            UnityEngine.Object targetObject2 = PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(MrukPrefab)
            );
            GameObject mrukObject = (GameObject)targetObject2;
            MRUK mruk = mrukObject.GetComponent<MRUK>();
            mruk.SceneSettings.DataSource = MRUK.SceneDataSource.Device;
            mruk.SceneSettings.LoadSceneOnStartup = true;
            mruk.EnableWorldLock = true;
            PrefabUtility.RecordPrefabInstancePropertyModifications(mruk);
            new GameObject(FixedRoomCalibration)
                .AddComponent<FixedRoomAlignment>()
                .Configure(
                    mruk,
                    rig,
                    root,
                    cameraObject,
                    scannedRoom.Uuid,
                    anchorReferences
                );

            string destination = string.Format(
                ImportFormat5,
                folder,
                RoomSnapshotFileConstants.ScanFileName
            );
            File.Copy(scan, destination);
            if (!RoomContentPaths.IsStoredMrukSnapshot(path))
            {
                File.Copy(
                    path,
                    Path.Combine(folder, RoomSnapshotFileConstants.FileName)
                );
            }
            AssetDatabase.ImportAsset(destination);
            AssetDatabase.SaveAssets();
            string scenePath = string.Format(ImportFormat6, folder);
            FixedRoomSurfaceRepair.Repair(root.transform, scenePath);
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorApplication.delayCall += () =>
            {
                Selection.activeGameObject = root;
                if (SceneView.lastActiveSceneView != null)
                {
                    SceneView.lastActiveSceneView.FrameSelected();
                }
            };
            Debug.Log(
                GameConfiguration.Format(
                    TextId.Editor_RoomImport_Summary,
                    meshCount,
                    lightCount,
                    anchorReferences.Length,
                    scenePath
                )
            );
            return scenePath;
        }

        /// <summary>Computes tint materials.</summary>
        /// <param name="sharedMaterials">The shared materials.</param>
        /// <param name="baseColor">The base color.</param>
        /// <param name="meshAsset">The mesh asset.</param>
        /// <param name="i">The element index.</param>
        /// <param name="pieceName">The piece name.</param>
        private static void TintMaterials(
            Material[] sharedMaterials,
            Color baseColor,
            string meshAsset,
            int i,
            string pieceName
        )
        {
            for (int j = 0; j < sharedMaterials.Length; j++)
            {
                if (
                    !sharedMaterials[j]
                    || !sharedMaterials[j].HasProperty(BaseColor)
                )
                {
                    continue;
                }

                Material material = new Material(sharedMaterials[j])
                {
                    name = string.Format(ImportFormat4, i, pieceName),
                };
                material.SetColor(BaseColor, baseColor);
                AssetDatabase.AddObjectToAsset(material, meshAsset);
                sharedMaterials[j] = material;
            }
        }

        /// <summary>Computes asset index.</summary>
        /// <typeparam name="T">The t type.</typeparam>
        /// <param name="filter">The filter.</param>
        /// <param name="folder">The folder.</param>
        /// <returns>The resulting dictionary&lt;string, t&gt;.</returns>
        private static Dictionary<string, T> AssetIndex<T>(
            string filter,
            string folder
        )
            where T : UnityEngine.Object =>
            AssetDatabase
                .FindAssets(filter, new[] { folder })
                .Select(guid =>
                    AssetDatabase.LoadAssetAtPath<T>(
                        AssetDatabase.GUIDToAssetPath(guid)
                    )
                )
                .Where(asset => asset)
                .GroupBy(asset => ArtAssetPaths.Name(asset.name))
                .ToDictionary(group => group.Key, group => group.First());

        /// <summary>Reads mesh.</summary>
        /// <param name="reader">
        /// The reader positioned at the input data.
        /// </param>
        /// <returns>The decoded mesh.</returns>
        private static Mesh ReadMesh(BinaryReader reader)
        {
            Vector3[] vertices = ReadVector3Array(reader);
            Mesh mesh = new Mesh
            {
                indexFormat =
                    vertices.Length > ushort.MaxValue
                        ? IndexFormat.UInt32
                        : IndexFormat.UInt16,
                vertices = vertices,
            };
            Vector3[] normals = ReadVector3Array(reader);
            if (normals.Length == vertices.Length)
            {
                mesh.normals = normals;
            }

            Vector4[] tangents = new Vector4[reader.ReadInt32()];
            for (int i = 0; i < tangents.Length; i++)
            {
                tangents[i] = new Vector4(
                    reader.ReadSingle(),
                    reader.ReadSingle(),
                    reader.ReadSingle(),
                    reader.ReadSingle()
                );
            }

            if (tangents.Length == vertices.Length)
            {
                mesh.tangents = tangents;
            }

            Vector2[] uv = new Vector2[reader.ReadInt32()];
            for (int i = 0; i < uv.Length; i++)
            {
                uv[i] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
            }

            if (uv.Length == vertices.Length)
            {
                mesh.uv = uv;
            }

            Color32[] colors = new Color32[reader.ReadInt32()];
            for (int i = 0; i < colors.Length; i++)
            {
                colors[i] = new Color32(
                    reader.ReadByte(),
                    reader.ReadByte(),
                    reader.ReadByte(),
                    reader.ReadByte()
                );
            }

            if (colors.Length == vertices.Length)
            {
                mesh.colors32 = colors;
            }

            mesh.subMeshCount = reader.ReadInt32();
            for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
            {
                int[] indices = new int[reader.ReadInt32()];
                for (int i = 0; i < indices.Length; i++)
                {
                    indices[i] = reader.ReadInt32();
                }

                mesh.SetTriangles(indices, submesh, false);
            }

            if (normals.Length != vertices.Length)
            {
                mesh.RecalculateNormals();
            }

            mesh.RecalculateBounds();
            mesh.RecalculateUVDistributionMetrics();
            return mesh;
        }

        /// <summary>Reads transform.</summary>
        /// <param name="reader">
        /// The reader positioned at the input data.
        /// </param>
        /// <param name="transform">The transform.</param>
        private static void ReadTransform(
            BinaryReader reader,
            Transform transform
        )
        {
            transform.SetPositionAndRotation(
                ReadVector3(reader),
                ReadRotation(reader)
            );
            transform.localScale = ReadVector3(reader);
        }

        /// <summary>Reads vector 3 array.</summary>
        /// <param name="reader">
        /// The reader positioned at the input data.
        /// </param>
        /// <returns>The decoded vector 3 array.</returns>
        private static Vector3[] ReadVector3Array(BinaryReader reader)
        {
            Vector3[] result = new Vector3[reader.ReadInt32()];
            for (int i = 0; i < result.Length; i++)
            {
                result[i] = ReadVector3(reader);
            }

            return result;
        }

        /// <summary>Reads vector 3.</summary>
        /// <param name="reader">
        /// The reader positioned at the input data.
        /// </param>
        /// <returns>The decoded vector 3.</returns>
        private static Vector3 ReadVector3(BinaryReader reader) =>
            new(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());

        /// <summary>Reads rotation.</summary>
        /// <param name="reader">
        /// The reader positioned at the input data.
        /// </param>
        /// <returns>The decoded rotation.</returns>
        private static Quaternion ReadRotation(BinaryReader reader) =>
            new(
                reader.ReadSingle(),
                reader.ReadSingle(),
                reader.ReadSingle(),
                reader.ReadSingle()
            );

        /// <summary>Reads color.</summary>
        /// <param name="reader">
        /// The reader positioned at the input data.
        /// </param>
        /// <returns>The decoded color.</returns>
        private static Color ReadColor(BinaryReader reader) =>
            new(
                reader.ReadSingle(),
                reader.ReadSingle(),
                reader.ReadSingle(),
                reader.ReadSingle()
            );

        /// <summary>
        /// Reconstructs the saved mesh pieces and their materials from the
        /// binary capture.
        /// </summary>
        /// <param name="reader">The reader.</param>
        /// <param name="meshAsset">The mesh asset.</param>
        /// <param name="materials">The materials.</param>
        /// <param name="root">The root.</param>
        /// <param name="meshCount">The mesh count.</param>
        private static void ReadGeometry(
            BinaryReader reader,
            string meshAsset,
            Dictionary<string, Material> materials,
            GameObject root,
            int meshCount
        )
        {
            for (int i = 0; i < meshCount; i++)
            {
                ReadMeshPiece(reader, meshAsset, materials, root, i);
            }
        }

        /// <summary>
        /// Reads and reconstructs an individual captured mesh piece.
        /// </summary>
        /// <param name="reader">The reader.</param>
        /// <param name="meshAsset">The mesh asset.</param>
        /// <param name="materials">The materials.</param>
        /// <param name="root">The root.</param>
        /// <param name="i">The i.</param>
        private static void ReadMeshPiece(
            BinaryReader reader,
            string meshAsset,
            Dictionary<string, Material> materials,
            GameObject root,
            int i
        )
        {
            GameObject piece = new GameObject(reader.ReadString());
            piece.transform.SetParent(root.transform, false);
            ReadTransform(reader, piece.transform);
            int int32 = reader.ReadInt32();
            ShadowCastingMode shadowMode = (ShadowCastingMode)int32;
            bool receiveShadows = reader.ReadBoolean();
            int materialCount = reader.ReadInt32();
            Material[] sharedMaterials = new Material[materialCount];
            for (int j = 0; j < materialCount; j++)
            {
                string name = reader
                    .ReadString()
                    .Replace(Instance, string.Empty);
                if (
                    !materials.TryGetValue(
                        ArtAssetPaths.Name(name),
                        out sharedMaterials[j]
                    ) && !string.IsNullOrEmpty(name)
                )
                {
                    Debug.LogWarning(
                        GameConfiguration.Format(
                            TextId.Editor_RoomImport_MaterialMissing,
                            name
                        )
                    );
                }
            }

            bool hasColor = reader.ReadBoolean();
            Color baseColor = hasColor ? ReadColor(reader) : Color.white;
            Mesh mesh = ReadMesh(reader);
            mesh.name = string.Format(ImportFormat3, i, piece.name);
            if (i == 0)
            {
                AssetDatabase.CreateAsset(mesh, meshAsset);
            }
            else
            {
                AssetDatabase.AddObjectToAsset(mesh, meshAsset);
            }

            piece.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = piece.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = shadowMode;
            renderer.receiveShadows = receiveShadows;
            if (hasColor)
            {
                TintMaterials(
                    sharedMaterials,
                    baseColor,
                    meshAsset,
                    i,
                    piece.name
                );
            }

            renderer.sharedMaterials = sharedMaterials;
            if (
                piece.name.StartsWith(FLOOREffectMesh, StringComparison.Ordinal)
                || piece.name.StartsWith(
                    WALLFACEEffectMesh,
                    StringComparison.Ordinal
                )
            )
            {
                piece.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
            else if (piece.name.Contains(PrefabSpawnerClone))
            {
                BoxCollider collider = piece.AddComponent<BoxCollider>();
                collider.center = mesh.bounds.center;
                collider.size = mesh.bounds.size;
            }
        }

        /// <summary>Manages scan document data and behavior.</summary>
        [Serializable]
        private sealed class ScanDocument
        {
            /// <summary>Gets or sets the spatial entities.</summary>
            public ScanEntity[] SpatialEntities { get; set; }
        }

        /// <summary>Manages scan entity data and behavior.</summary>
        [Serializable]
        private sealed class ScanEntity
        {
            /// <summary>Gets or sets the UUID.</summary>
            public string Uuid { get; set; }

            /// <summary>Gets or sets the semantic label meta.</summary>
            public string SemanticLabelMETA { get; set; }

            /// <summary>Gets or sets the locatable meta.</summary>
            public ScanPose LocatableMETA { get; set; }

            /// <summary>Gets or sets the room layout meta.</summary>
            public ScanLayout RoomLayoutMETA { get; set; }
        }

        /// <summary>Manages scan pose data and behavior.</summary>
        [Serializable]
        private sealed class ScanPose
        {
            /// <summary>Gets or sets the position.</summary>
            public Vector3 Position { get; set; }
        }

        /// <summary>Manages scan layout data and behavior.</summary>
        [Serializable]
        private sealed class ScanLayout
        {
            /// <summary>Gets or sets the floor UUID.</summary>
            public string FloorUuid { get; set; }
        }
    }
}
