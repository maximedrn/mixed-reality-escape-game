namespace Project.Editor
{
    using System.IO;
    using System.Linq;
    using Meta.XR.MRUtilityKit;
    using Project.Core.Configuration;
    using Project.Editor.Constants;
    using Project.Spatial.Infrastructure;
    using UnityEditor;
    using UnityEditor.Build;
    using UnityEditor.Build.Reporting;
    using UnityEditor.SceneManagement;
    using UnityEngine;
    using UnityEngine.Rendering;
    using UnityEngine.Rendering.Universal;
    using UnityEngine.SceneManagement;
    using static Project.Editor.Constants.RoomAppearanceSceneConstants;

    /// <summary>Manages room appearance scene data and behavior.</summary>
    public static class RoomAppearanceScene
    {
        /// <summary>Creates.</summary>
        public static void Create()
        {
            ConfigureRenderPipeline();
            OVRProjectConfig config = OVRProjectConfig.CachedProjectConfig;
            if (config.isPassthroughCameraAccessEnabled)
            {
                config.isPassthroughCameraAccessEnabled = false;
                OVRProjectConfig.CommitProjectConfig(config);
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            {
                Scene existing = EditorSceneManager.OpenScene(ScenePath);
                RoomAppearance existingAppearance =
                    Object.FindFirstObjectByType<RoomAppearance>();
                using SerializedObject existingSettings = new SerializedObject(
                    existingAppearance
                );
                bool changed = DisableCameraPermission(
                    Object.FindFirstObjectByType<OVRManager>()
                );
                if (
                    !HasParametricModels(
                        existingSettings.FindProperty(TableModels),
                        CreateHasParametricModelsArgument2
                    )
                    || !HasParametricModels(
                        existingSettings.FindProperty(StorageModels),
                        CreateHasParametricModelsArgument22
                    )
                    || !HasParametricModels(
                        existingSettings.FindProperty(CouchModels),
                        1
                    )
                )
                {
                    AssignFurniture(existingSettings);
                    changed = true;
                }

                if (
                    !existingSettings
                        .FindProperty(Moulding)
                        .objectReferenceValue
                    || !existingSettings
                        .FindProperty(Masonry)
                        .objectReferenceValue
                    || !existingSettings
                        .FindProperty(Mortar)
                        .objectReferenceValue
                    || !existingSettings.FindProperty(Iron).objectReferenceValue
                    || !existingSettings
                        .FindProperty(Flame)
                        .objectReferenceValue
                    || !existingSettings
                        .FindProperty(MistMaterial)
                        .objectReferenceValue
                    || !existingSettings
                        .FindProperty(DustMaterial)
                        .objectReferenceValue
                    || !RoomSurfaceTextures.DetailMaps(Stone).Height
                )
                {
                    AssignRoomMaterials(existingSettings);
                    changed = true;
                }

                if (RenderSettings.fog)
                {
                    ConfigureFog();
                    changed = true;
                }

                if (changed)
                {
                    EditorSceneManager.SaveScene(existing, ScenePath);
                }

                AssetDatabase.SaveAssets();
                return;
            }

            Directory.CreateDirectory(MaterialsPath);
            Directory.CreateDirectory(AssetsGameArtTexturesRoom);
            AssetDatabase.Refresh();

            Scene scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene,
                NewSceneMode.Single
            );
            Object targetObject = PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(RigPrefab)
            );
            GameObject rig = (GameObject)targetObject;
            OVRManager manager = rig.GetComponent<OVRManager>();
            manager.isInsightPassthroughEnabled = true;
            using SerializedObject serializedManager = new SerializedObject(
                manager
            );
            OVRManager.TrackingOrigin trackingOrigin = OVRManager
                .TrackingOrigin
                .FloorLevel;
            serializedManager.FindProperty(TrackingOriginType).enumValueIndex =
                (int)trackingOrigin;
            serializedManager.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(manager);
            DisableCameraPermission(manager);
            rig.AddComponent<OVRPassthroughLayer>();
            foreach (Camera camera in rig.GetComponentsInChildren<Camera>(true))
            {
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.clear;
                camera.nearClipPlane = CreateNearClipPlane;
                camera.farClipPlane = CreateFarClipPlane;
                PrefabUtility.RecordPrefabInstancePropertyModifications(camera);
            }

            MRUK mruk = CreateDeviceRoomTracker();

            RoomAppearance appearance = new GameObject(
                RoomAppearanceSceneConstants.RoomAppearance
            ).AddComponent<RoomAppearance>();
            using SerializedObject settings = new SerializedObject(appearance);
            settings.FindProperty(Mruk).objectReferenceValue = mruk;
            settings.ApplyModifiedPropertiesWithoutUndo();
            AssignRoomMaterials(settings);
            AssignFurniture(settings);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(
                CreateAmbientLight,
                CreateAmbientLight2,
                CreateAmbientLight3
            );
            RenderSettings.skybox = null;
            ConfigureFog();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true),
            }
                .Concat(
                    EditorBuildSettings.scenes.Where(entry =>
                        entry.path != ScenePath
                    )
                )
                .ToArray();

            config.sceneSupport = OVRProjectConfig.FeatureSupport.Required;
            config.anchorSupport = OVRProjectConfig.AnchorSupport.Enabled;
            config.insightPassthroughSupport = OVRProjectConfig
                .FeatureSupport
                .Required;
            OVRProjectConfig.CommitProjectConfig(config);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Builds Quest preview.</summary>
        public static void BuildQuestPreview()
        {
            Create();
            BuildQuestScene(ScenePath);
        }

        /// <summary>Builds only the table scene under its own app ID.</summary>
        public static void BuildTablePreview() =>
            BuildQuestScene(TableScene, TableApk, TablePackage, TableProduct);

        /// <summary>Preserves the scene list during Quest builds.</summary>
        /// <param name="scenePath">The scene path.</param>
        /// <param name="output">Destination of the signed APK.</param>
        /// <param name="identifier">Android application identifier.</param>
        /// <param name="product">Name in the Quest library.</param>
        /// <param name="options">Player options for this preview.</param>
        internal static void BuildQuestScene(
            string scenePath,
            string output = ArtifactsRoomAppearanceTohannicRoomApk,
            string identifier = ComMaximedrnTohannicRoompreview,
            string product = TohannicRoomPreview,
            BuildOptions options = BuildOptions.Development
        ) =>
            BuildQuestScenes(
                new[] { scenePath },
                output,
                identifier,
                product,
                options
            );

        /// <summary>Builds only the requested scenes, in order.</summary>
        /// <param name="scenes">First scene is the entry point.</param>
        /// <param name="output">Destination of the signed APK.</param>
        /// <param name="identifier">Android application identifier.</param>
        /// <param name="product">Name in the Quest library.</param>
        /// <param name="options">Player options for this preview.</param>
        internal static void BuildQuestScenes(
            string[] scenes,
            string output,
            string identifier,
            string product,
            BuildOptions options = BuildOptions.Development
        )
        {
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            string oldIdentifier = PlayerSettings.GetApplicationIdentifier(
                NamedBuildTarget.Android
            );
            string oldProductName = PlayerSettings.productName;
            bool oldBundle = EditorUserBuildSettings.buildAppBundle;
            RenderPipelineAsset previousPipeline =
                GraphicsSettings.defaultRenderPipeline;
            string previousPipelinePath = AssetDatabase.GetAssetPath(
                previousPipeline
            );
            RenderPipelineAsset mobilePipeline =
                AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(
                    AssetsSettingsMobileRPAssetAsset
                );
            bool useMobileFallback =
                mobilePipeline && mobilePipeline != previousPipeline;
            try
            {
                PlayerSettings.SetApplicationIdentifier(
                    NamedBuildTarget.Android,
                    identifier
                );
                PlayerSettings.productName = product;
                EditorUserBuildSettings.buildAppBundle = false;
                if (useMobileFallback)
                {
                    // Validation and shader collection also inspect the
                    // fallback pipeline, even when quality selects Mobile.
                    GraphicsSettings.defaultRenderPipeline = mobilePipeline;
                }

                BuildReport report = BuildPipeline.BuildPlayer(
                    new BuildPlayerOptions
                    {
                        scenes = scenes,
                        locationPathName = output,
                        target = BuildTarget.Android,
                        options = options,
                    }
                );
                if (report.summary.result == BuildResult.Cancelled)
                {
                    throw new System.OperationCanceledException();
                }

                if (report.summary.result != BuildResult.Succeeded)
                {
                    throw new System.InvalidOperationException(
                        GameConfiguration.Format(
                            TextId.Editor_RoomBuild_Failed,
                            report.summary.result
                        )
                    );
                }
            }
            finally
            {
                PlayerSettings.SetApplicationIdentifier(
                    NamedBuildTarget.Android,
                    oldIdentifier
                );
                PlayerSettings.productName = oldProductName;
                EditorUserBuildSettings.buildAppBundle = oldBundle;
                if (useMobileFallback)
                {
                    if (
                        !previousPipeline
                        && !string.IsNullOrEmpty(previousPipelinePath)
                    )
                    {
                        previousPipeline =
                            AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(
                                previousPipelinePath
                            );
                    }

                    GraphicsSettings.defaultRenderPipeline = previousPipeline;
                    AssetDatabase.SaveAssets();
                }
            }
        }

        /// <summary>Installs the shared Quest scene loader and world lock.</summary>
        /// <returns>The scene's configured room tracker.</returns>
        internal static MRUK CreateDeviceRoomTracker()
        {
            GameObject tracker = (GameObject)
                PrefabUtility.InstantiatePrefab(
                    AssetDatabase.LoadAssetAtPath<GameObject>(MrukPrefab)
                );
            MRUK mruk = tracker.GetComponent<MRUK>();
            mruk.SceneSettings.DataSource = MRUK.SceneDataSource.Device;
            mruk.SceneSettings.LoadSceneOnStartup = true;
            mruk.EnableWorldLock = true;
            PrefabUtility.RecordPrefabInstancePropertyModifications(mruk);
            return mruk;
        }

        /// <summary>Disables camera permission.</summary>
        /// <param name="manager">The manager.</param>
        /// <returns>Whether the stated condition holds.</returns>
        private static bool DisableCameraPermission(OVRManager manager)
        {
            using SerializedObject settings = new SerializedObject(manager);
            SerializedProperty permission = settings.FindProperty(
                PassthroughCameraPermission
            );
            if (!permission.boolValue)
            {
                return false;
            }

            permission.boolValue = false;
            settings.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(manager);
            return true;
        }

        /// <summary>Computes lit.</summary>
        /// <param name="name">The name associated with the entry.</param>
        /// <param name="textures">The textures.</param>
        /// <param name="period">The period.</param>
        /// <param name="tint">The tint.</param>
        /// <param name="detail">The detail.</param>
        /// <returns>The resulting material.</returns>
        private static Material Lit(
            string name,
            (Texture2D Color, Texture2D Normal) textures,
            float period,
            Color tint,
            string detail = null
        )
        {
            Material material = CreateMaterial(
                name,
                UniversalRenderPipelineLit
            );
            material.SetTexture(BaseMap, textures.Color);
            SetSurfaceScale(material, period);
            material.SetColor(BaseColor, tint);
            material.SetTexture(BumpMap, textures.Normal);
            material.EnableKeyword(NORMALMAP);
            material.SetFloat(BumpScale, LitSetFloatArgument2);
            material.SetFloat(Smoothness, LitSetFloatArgument22);
            material.SetFloat(Metallic, 0f);
            material.SetFloat(Cull, (float)CullMode.Off);
            if (detail != null)
            {
                (Texture2D height, Texture2D occlusion) =
                    RoomSurfaceTextures.DetailMaps(detail);
                material.SetTexture(ParallaxMap, height);
                material.SetTexture(OcclusionMap, occlusion);
                material.SetFloat(Parallax, LitSetFloatArgument23);
                material.SetFloat(BumpScale, LitSetFloatArgument24);
                material.SetFloat(OcclusionStrength, LitSetFloatArgument25);
                material.EnableKeyword(PARALLAXMAP);
                material.EnableKeyword(OCCLUSIONMAP);
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Sets surface scale.</summary>
        /// <param name="material">
        /// The material applied to the generated surface.
        /// </param>
        /// <param name="period">The period.</param>
        private static void SetSurfaceScale(Material material, float period)
        {
            Vector2 scale = Vector2.one * (SurfaceTiling / period);
            material.SetTextureScale(BaseMap, scale);
            material.SetTextureScale(BumpMap, scale);
            EditorUtility.SetDirty(material);
        }

        /// <summary>Computes assign room materials.</summary>
        /// <param name="settings">The settings to apply.</param>
        private static void AssignRoomMaterials(SerializedObject settings)
        {
            Material wall = Lit(
                StoneWalls,
                RoomSurfaceTextures.Stone(),
                AssignRoomMaterialsWall,
                Color.white,
                Stone
            );
            Material floor = Lit(
                FlagstoneFloor,
                RoomSurfaceTextures.Flagstones(),
                AssignRoomMaterialsFloor,
                Color.white,
                Flagstones
            );
            Material ceiling = Lit(
                StoneCeiling,
                RoomSurfaceTextures.Stone(),
                AssignRoomMaterialsWall,
                new Color(
                    AssignRoomMaterialsCeiling,
                    AssignRoomMaterialsCeiling2,
                    AssignRoomMaterialsCeiling3
                ),
                Stone
            );
            Material wood = Lit(
                CarvedWood,
                RoomSurfaceTextures.Wood(),
                AssignRoomMaterialsWood,
                Color.white
            );
            Material fabric = Lit(
                WovenFabric,
                RoomSurfaceTextures.Fabric(),
                AssignRoomMaterialsFabric,
                Color.white
            );
            Material trim = CarvedStone(
                StoneWindowTrim,
                new Color(
                    AssignRoomMaterialsTrim,
                    AssignRoomMaterialsTrim2,
                    AssignRoomMaterialsTrim3
                )
            );
            Material moulding = Lit(
                WeatheredGothicTimber,
                RoomSurfaceTextures.Timber(),
                AssignRoomMaterialsWall,
                Color.white
            );
            Material masonry = Lit(
                MasonryStoneFaces,
                RoomSurfaceTextures.Masonry(),
                SurfaceTiling,
                Color.white
            );
            masonry.SetFloat(BumpScale, AssignRoomMaterialsSetFloatArgument2);
            masonry.SetFloat(Cull, (float)CullMode.Back);
            EditorUtility.SetDirty(masonry);
            Material mortar = CarvedStone(
                RecessedMortar,
                new Color(
                    AssignRoomMaterialsMortar,
                    AssignRoomMaterialsMortar2,
                    AssignRoomMaterialsMortar3
                )
            );
            Material glass = CreateMaterial(
                BlackenedGothicOpening,
                UniversalRenderPipelineUnlit
            );
            glass.SetTexture(BaseMap, RoomSurfaceTextures.DarkOpening());
            glass.SetColor(BaseColor, Color.white);
            EditorUtility.SetDirty(glass);
            Material iron = CarvedStone(
                OxidizedWroughtIron,
                new Color(
                    AssignRoomMaterialsIron,
                    AssignRoomMaterialsIron2,
                    AssignRoomMaterialsIron3
                )
            );
            iron.SetFloat(Metallic, AssignRoomMaterialsSetFloatArgument22);
            iron.SetFloat(Smoothness, AssignRoomMaterialsSetFloatArgument23);
            EditorUtility.SetDirty(iron);
            Material flame = CreateMaterial(EmberFlame, FirelightFlameShader);
            flame.SetColor(
                BaseColor,
                new Color(
                    1f,
                    AssignRoomMaterialsSetColorArgument2,
                    AssignRoomMaterialsSetColorArgument3
                )
            );
            EditorUtility.SetDirty(flame);
            Material mist = ParticleMaterial(
                DirtyDriftingMist,
                RoomSurfaceTextures.DirtyFog(),
                new Color(
                    AssignRoomMaterialsMist,
                    CreateAmbientLight3,
                    AssignRoomMaterialsMist
                ),
                true
            );
            Material dust = ParticleMaterial(
                SuspendedDustAndAsh,
                RoomSurfaceTextures.DustMote(),
                new Color(
                    AssignRoomMaterialsDust,
                    AssignRoomMaterialsDust2,
                    AssignRoomMaterialsDust3
                ),
                false
            );

            settings.FindProperty(Stone2).objectReferenceValue = wall;
            settings.FindProperty(Floor).objectReferenceValue = floor;
            settings.FindProperty(Ceiling).objectReferenceValue = ceiling;
            settings.FindProperty(Wood).objectReferenceValue = wood;
            settings.FindProperty(Fabric).objectReferenceValue = fabric;
            settings.FindProperty(Trim).objectReferenceValue = trim;
            settings.FindProperty(Moulding).objectReferenceValue = moulding;
            settings.FindProperty(Masonry).objectReferenceValue = masonry;
            settings.FindProperty(Mortar).objectReferenceValue = mortar;
            settings.FindProperty(Glass).objectReferenceValue = glass;
            settings.FindProperty(Iron).objectReferenceValue = iron;
            settings.FindProperty(Flame).objectReferenceValue = flame;
            settings.FindProperty(MistMaterial).objectReferenceValue = mist;
            settings.FindProperty(DustMaterial).objectReferenceValue = dust;
            settings.FindProperty(WindowCookie).objectReferenceValue =
                RoomSurfaceTextures.GrilleCookie();
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Computes particle material.</summary>
        /// <param name="name">The name associated with the entry.</param>
        /// <param name="texture">The texture.</param>
        /// <param name="tint">The tint.</param>
        /// <param name="haze">Whether to use haze.</param>
        /// <returns>The resulting material.</returns>
        private static Material ParticleMaterial(
            string name,
            Texture2D texture,
            Color tint,
            bool haze
        )
        {
            Material material = CreateMaterial(
                name,
                UniversalRenderPipelineParticlesUnlit
            );
            material.SetTexture(BaseMap, texture);
            material.SetColor(BaseColor, tint);
            material.SetFloat(Surface, 1f);
            material.SetFloat(Blend, 0f);
            material.SetFloat(SrcBlend, (float)BlendMode.SrcAlpha);
            material.SetFloat(DstBlend, (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat(SrcBlendAlpha, (float)BlendMode.One);
            material.SetFloat(DstBlendAlpha, (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat(ZWrite, 0f);
            material.SetFloat(Cull, (float)CullMode.Off);
            material.SetOverrideTag(RenderType, Transparent);
            material.renderQueue = (int)RenderQueue.Transparent;
            material.EnableKeyword(SURFACETYPETRANSPARENT);
            material.DisableKeyword(ALPHATESTON);

            float softDistance = haze
                ? ParticleMaterialSoftDistance
                : ParticleMaterialSoftDistance2;
            material.SetFloat(SoftParticlesEnabled, 1f);
            material.SetFloat(SoftParticlesNearFadeDistance, 0f);
            material.SetFloat(SoftParticlesFarFadeDistance, softDistance);
            material.SetVector(
                SoftParticleFadeParams,
                new Vector4(0f, 1f / softDistance, 0f, 0f)
            );
            material.EnableKeyword(SOFTPARTICLESON);

            float near = haze
                ? ParticleMaterialNear
                : AssignRoomMaterialsSetColorArgument3;
            float far = haze ? ParticleMaterialFar : ParticleMaterialFar2;
            material.SetFloat(CameraFadingEnabled, 1f);
            material.SetFloat(CameraNearFadeDistance, near);
            material.SetFloat(CameraFarFadeDistance, far);
            material.SetVector(
                CameraFadeParams,
                new Vector4(near, 1f / (far - near), 0f, 0f)
            );
            material.EnableKeyword(FADINGON);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Configures fog.</summary>
        private static void ConfigureFog()
        {
            RenderSettings.fog = false;
        }

        /// <summary>Computes carved stone.</summary>
        /// <param name="name">The name associated with the entry.</param>
        /// <param name="tint">The tint.</param>
        /// <returns>The resulting material.</returns>
        private static Material CarvedStone(string name, Color tint)
        {
            Material material = CreateMaterial(
                name,
                UniversalRenderPipelineLit
            );
            material.SetTexture(BaseMap, null);
            material.SetTexture(BumpMap, null);
            material.SetTexture(ParallaxMap, null);
            material.SetTexture(OcclusionMap, null);
            material.SetColor(BaseColor, tint);
            material.SetFloat(Metallic, 0f);
            material.SetFloat(Smoothness, ParticleMaterialNear);
            material.SetFloat(Cull, (float)CullMode.Off);
            material.DisableKeyword(NORMALMAP);
            material.DisableKeyword(PARALLAXMAP);
            material.DisableKeyword(OCCLUSIONMAP);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Configures render pipeline.</summary>
        private static void ConfigureRenderPipeline()
        {
            RenderPipelineAsset asset =
                AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(
                    AssetsSettingsMobileRPAssetAsset
                );
            using SerializedObject settings = new SerializedObject(asset);
            settings.FindProperty(MAdditionalLightShadowsSupported).boolValue =
                true;
            settings.FindProperty(MSoftShadowsSupported).boolValue = true;
            settings.FindProperty(MShadowDistance).floatValue =
                ConfigureRenderPipelineFloatValue;
            settings.FindProperty(MRequireDepthTexture).boolValue = true;
            settings.ApplyModifiedPropertiesWithoutUndo();
            ConfigureFogRenderer(AssetsSettingsMobileRendererAsset);
            ConfigureFogRenderer(AssetsSettingsPCRendererAsset);
        }

        /// <summary>Configures fog renderer.</summary>
        /// <param name="path">The file or asset path.</param>
        private static void ConfigureFogRenderer(string path)
        {
            if (!Directory.Exists(MaterialsPath))
            {
                Directory.CreateDirectory(MaterialsPath);
                AssetDatabase.Refresh();
            }

            UniversalRendererData renderer =
                AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
            RoomFogRendererFeature feature = renderer
                .rendererFeatures.OfType<RoomFogRendererFeature>()
                .FirstOrDefault();
            if (!feature)
            {
                feature =
                    ScriptableObject.CreateInstance<RoomFogRendererFeature>();
                feature.name = LightAwareRoomFog;
                AssetDatabase.AddObjectToAsset(feature, renderer);
                renderer.rendererFeatures.Add(feature);

                using SerializedObject serializedRenderer =
                    new SerializedObject(renderer);
                SerializedProperty map = serializedRenderer.FindProperty(
                    MRendererFeatureMap
                );
                map.arraySize = renderer.rendererFeatures.Count;
                for (int i = 0; i < renderer.rendererFeatures.Count; i++)
                {
                    AssetDatabase.TryGetGUIDAndLocalFileIdentifier(
                        renderer.rendererFeatures[i],
                        out string _,
                        out long id
                    );
                    map.GetArrayElementAtIndex(i).longValue = id;
                }

                serializedRenderer.ApplyModifiedPropertiesWithoutUndo();
            }

            feature.passMaterial = CreateMaterial(
                LightAwareRoomFog2,
                HiddenTohannicRoomLightFog
            );
            feature.injectionPoint = FullScreenPassRendererFeature
                .InjectionPoint
                .BeforeRenderingTransparents;
            feature.requirements = ScriptableRenderPassInput.Depth;
            feature.fetchColorBuffer = false;
            feature.bindDepthStencilAttachment = false;
            feature.SetActive(true);
            EditorUtility.SetDirty(feature);
            EditorUtility.SetDirty(renderer);
            renderer.SetDirty();
        }

        /// <summary>Computes assign furniture.</summary>
        /// <param name="settings">The settings to apply.</param>
        private static void AssignFurniture(SerializedObject settings)
        {
            (GameObject[] tables, GameObject[] storage) =
                FurnitureAssets.Prepare();
            AssignPrefabArray(settings.FindProperty(TableModels), tables);
            AssignPrefabArray(settings.FindProperty(StorageModels), storage);
            System.Collections.Generic.Dictionary<string, GameObject> models =
                FurnitureAssets.PrepareRoomFurniture(new[] { Bench, Chair1 });
            AssignPrefabArray(
                settings.FindProperty(CouchModels),
                new[] { models[Bench] }
            );
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Computes assign prefab array.</summary>
        /// <param name="property">The property.</param>
        /// <param name="prefabs">The prefabs.</param>
        private static void AssignPrefabArray(
            SerializedProperty property,
            GameObject[] prefabs
        )
        {
            property.arraySize = prefabs.Length;
            for (int index = 0; index < prefabs.Length; index++)
            {
                property.GetArrayElementAtIndex(index).objectReferenceValue =
                    prefabs[index];
            }
        }

        /// <summary>Determines whether there is parametric models.</summary>
        /// <param name="property">The property.</param>
        /// <param name="minimumCount">The minimum count.</param>
        /// <returns>Whether the stated condition holds.</returns>
        private static bool HasParametricModels(
            SerializedProperty property,
            int minimumCount
        )
        {
            if (property.arraySize < minimumCount)
            {
                return false;
            }

            for (int index = 0; index < property.arraySize; index++)
            {
                GameObject prefab =
                    property.GetArrayElementAtIndex(index).objectReferenceValue
                    as GameObject;
                if (!prefab || !prefab.GetComponent<ParametricFurniture>())
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Creates material.</summary>
        /// <param name="name">The name associated with the entry.</param>
        /// <param name="shaderName">The shader name.</param>
        /// <returns>The resulting material.</returns>
        private static Material CreateMaterial(string name, string shaderName)
        {
            string path = ArtAssetPaths.RoomMaterial(name);
            ArtAssetPaths.EnsureParent(path);
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material)
            {
                return material;
            }

            material = new Material(Shader.Find(shaderName)) { name = name };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
