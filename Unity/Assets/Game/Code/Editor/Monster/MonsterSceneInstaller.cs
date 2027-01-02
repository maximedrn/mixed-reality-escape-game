namespace Project.Editor
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Project.Core.Configuration;
    using Project.Editor.Constants;
    using Project.Interface;
    using Project.Monster;
    using Project.Spatial.Infrastructure;
    using UnityEditor;
    using UnityEditor.Animations;
    using UnityEditor.SceneManagement;
    using UnityEngine;
    using UnityEngine.Rendering;
    using UnityEngine.SceneManagement;
    using static Project.Editor.Constants.MonsterSceneInstallerConstants;
    using Object = UnityEngine.Object;

    /// <summary>Manages monster scene installer data and behavior.</summary>
    public static class MonsterSceneInstaller
    {
        /// <summary>Installs current.</summary>
        public static void InstallCurrent()
        {
            FixedRoomAlignment alignment =
                Object.FindFirstObjectByType<FixedRoomAlignment>();
            GrimoireController grimoire =
                Object.FindFirstObjectByType<GrimoireController>();
            OVRCameraRig rig = Object.FindFirstObjectByType<OVRCameraRig>(
                FindObjectsInactive.Include
            );
            Install(alignment, grimoire, rig);
            ValidateNavigation(alignment.ContentTransform);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
        }

        /// <summary>Installs latest and build.</summary>
        public static void InstallLatestAndBuild()
        {
            string scenePath = EditorBuildSettings
                .scenes.First(scene => scene.enabled)
                .path;
            EditorSceneManager.OpenScene(scenePath);
            InstallCurrent();
            RoomAppearanceScene.BuildQuestScene(scenePath);
        }

        /// <summary>Installs.</summary>
        /// <param name="alignment">The alignment.</param>
        /// <param name="grimoire">The grimoire.</param>
        /// <param name="rig">The rig.</param>
        internal static void Install(
            FixedRoomAlignment alignment,
            GrimoireController grimoire,
            OVRCameraRig rig
        )
        {
            if (!alignment || !grimoire || !rig)
            {
                throw new InvalidOperationException(
                    GameConfiguration.Text(TextId.Editor_Monster_RoomRequired)
                );
            }

            MonsterBrain prefab = PreparePrefab();
            MonsterSessionBridge bridge =
                grimoire.GetComponent<MonsterSessionBridge>()
                ?? grimoire.gameObject.AddComponent<MonsterSessionBridge>();
            bridge.Configure(grimoire, alignment, rig, prefab);
            InstallFeedback(grimoire);
            EditorUtility.SetDirty(bridge);
        }

        /// <summary>Adds player feedback to the room.</summary>
        /// <param name="owner">The component that owns the encounter.</param>
        internal static void InstallFeedback(Component owner)
        {
            if (!owner.GetComponent<PlayerConditionView>())
            {
                owner.gameObject.AddComponent<PlayerConditionView>();
            }

            if (!owner.TryGetComponent(out MonsterProximityAudio proximity))
            {
                proximity =
                    owner.gameObject.AddComponent<MonsterProximityAudio>();
            }
            proximity.Configure(LoadAudioClip(ProximityCueAsset));
            EditorUtility.SetDirty(proximity);
            if (!owner.TryGetComponent(out PlayerCombatAudio combat))
            {
                combat = owner.gameObject.AddComponent<PlayerCombatAudio>();
            }

            combat.Configure(
                LoadSounds(PlayerHitClips),
                LoadSound(BoneFracture)
            );
            EditorUtility.SetDirty(combat);
        }

        /// <summary>Loads audio clip.</summary>
        /// <param name="path">The file or asset path.</param>
        /// <returns>The resulting audio clip.</returns>
        internal static AudioClip LoadAudioClip(string path)
        {
            if (AssetImporter.GetAtPath(path) is not AudioImporter importer)
            {
                throw new InvalidOperationException(
                    GameConfiguration.Format(
                        TextId.Editor_Monster_AudioMissing,
                        path
                    )
                );
            }

            AudioImporterSampleSettings settings =
                importer.defaultSampleSettings;
            if (
                settings.quality < LoadAudioClipValue
                || settings.compressionFormat != AudioCompressionFormat.Vorbis
            )
            {
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = LoadAudioClipValue;
                settings.sampleRateSetting =
                    AudioSampleRateSetting.PreserveSampleRate;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        /// <summary>
        /// Updates only the clip bindings in the existing controller.
        /// Rebuilding the room or replacing the prefab is unnecessary.
        /// </summary>
        internal static void RefreshMotion()
        {
            AnimatorController controller =
                AssetDatabase.LoadAssetAtPath<AnimatorController>(
                    ArtAssetPathsConstants.Art
                        + AnimationsMonsterMonsterAnimatorController
                );
            BindDirectedClips(controller);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Binds clips and retires embedded motion.</summary>
        /// <param name="controller">The gameplay animator controller.</param>
        private static void BindDirectedClips(AnimatorController controller)
        {
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            HashSet<string> live = new HashSet<string>();
            foreach (string file in new[] { Performance, Attacks, Openings })
            {
                string path = ArtAssetPathsConstants.Art + file;
                AssetImporter source = AssetImporter.GetAtPath(path);
                ModelImporter importer = (ModelImporter)source;
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.avatarSetup =
                    ModelImporterAvatarSetup.CreateFromThisModel;
                importer.preserveHierarchy = true;
                importer.importAnimation = true;
                importer.materialImportMode =
                    ModelImporterMaterialImportMode.None;
                importer.animationCompression =
                    ModelImporterAnimationCompression.Off;
                ModelImporterClipAnimation[] clips =
                    importer.defaultClipAnimations;
                foreach (ModelImporterClipAnimation clip in clips)
                {
                    int separator = clip.takeName.LastIndexOf(
                        Value,
                        StringComparison.Ordinal
                    );
                    clip.name = clip.takeName.Substring(
                        separator + Value.Length
                    );
                    clip.loopTime =
                        clip.name is Idle or LimpWalk or Stunned or DoorWalk;
                    clip.loopPose = clip.name is Idle or LimpWalk;
                    clip.lockRootRotation = true;
                    clip.lockRootPositionXZ = true;
                    clip.lockRootHeightY = true;
                }

                importer.clipAnimations = clips;
                importer.SaveAndReimport();
                Dictionary<string, AnimationClip> assets = AssetDatabase
                    .LoadAllAssetsAtPath(path)
                    .OfType<AnimationClip>()
                    .Where(c => clips.Any(t => t.name == c.name))
                    .ToDictionary(c => c.name);
                foreach (ModelImporterClipAnimation clip in clips)
                {
                    AnimatorState state =
                        machine
                            .states.Select(child => child.state)
                            .FirstOrDefault(candidate =>
                                candidate.name == clip.name
                            )
                        ?? machine.AddState(clip.name);
                    live.Add(clip.name);
                    state.motion = assets[clip.name];
                    if (clip.name == Idle)
                    {
                        machine.defaultState = state;
                    }

                    EditorUtility.SetDirty(state);
                }
            }

            RetireUnusedStates(machine, live);
            ModelImporter model = (ModelImporter)AssetImporter.GetAtPath(Model);
            if (model.importAnimation)
            {
                model.importAnimation = false;
                model.clipAnimations =
                    Array.Empty<ModelImporterClipAnimation>();
                model.SaveAndReimport();
            }

            EditorUtility.SetDirty(controller);
        }

        /// <summary>Removes stale bindings from earlier imports.</summary>
        /// <param name="machine">The motion library's state machine.</param>
        /// <param name="live">Names found in the current exports.</param>
        private static void RetireUnusedStates(
            AnimatorStateMachine machine,
            HashSet<string> live
        )
        {
            foreach (ChildAnimatorState child in machine.states)
            {
                if (live.Contains(child.state.name))
                {
                    continue;
                }

                string source = AssetDatabase.GetAssetPath(child.state.motion);
                if (
                    !child.state.motion
                    || source == Model
                    || source == ArtAssetPathsConstants.Art + Performance
                )
                {
                    machine.RemoveState(child.state);
                }
            }
        }

        /// <summary>Prepares prefab.</summary>
        /// <returns>The resulting monster brain.</returns>
        private static MonsterBrain PreparePrefab()
        {
            if (AssetImporter.GetAtPath(Model) is not ModelImporter importer)
            {
                throw new InvalidOperationException(
                    GameConfiguration.Text(TextId.Editor_Monster_ExportRequired)
                );
            }

            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = false;
            importer.preserveHierarchy = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;
            importer.animationCompression =
                ModelImporterAnimationCompression.Optimal;
            importer.SaveAndReimport();

            const string controllerPath =
                ArtAssetPathsConstants.Art
                + AnimationsMonsterMonsterAnimatorController;
            ArtAssetPaths.EnsureParent(controllerPath);
            AnimatorController controller =
                AssetDatabase.LoadAssetAtPath<AnimatorController>(
                    controllerPath
                )
                ?? AnimatorController.CreateAnimatorControllerAtPath(
                    controllerPath
                );
            BindDirectedClips(controller);
            Material material = PrepareMaterial();
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
            GameObject root = new GameObject(Monster);
            try
            {
                Object targetObject = PrefabUtility.InstantiatePrefab(model);
                GameObject sample = (GameObject)targetObject;
                sample.transform.SetParent(root.transform, false);
                Bounds rendered = BoundsOf(sample);
                Bounds rest = PosedBounds(sample);
                Animator sampleAnimator =
                    sample.GetComponent<Animator>()
                    ?? sample.AddComponent<Animator>();
                sampleAnimator.runtimeAnimatorController = controller;
                sampleAnimator.applyRootMotion = false;
                sampleAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                sampleAnimator.Rebind();
                sampleAnimator.Play(BaseLayerIdle, 0, 0f);
                sampleAnimator.Update(0f);
                Bounds idle = PosedBounds(sample);
                Debug.Log(
                    GameConfiguration.Format(
                        TextId.Editor_Monster_RenderBounds,
                        rendered.size.y,
                        rest.size.y,
                        idle.size.y
                    )
                );
                if (
                    idle.size.y < rest.size.y * PreparePrefabValue
                    || idle.size.y > rest.size.y * PreparePrefabValue2
                    || rest.size.y > rendered.size.y * PreparePrefabValue3
                )
                {
                    throw new InvalidOperationException(
                        GameConfiguration.Text(TextId.Editor_Monster_RigScale)
                    );
                }

                float scaleInput =
                    PreparePrefabScale3
                    / Mathf.Max(PreparePrefabScale2, idle.size.y);
                float scale = Mathf.Min(
                    PreparePrefabScale
                        / Mathf.Max(PreparePrefabScale2, rest.size.y),
                    scaleInput
                );
                Transform toe = sample
                    .GetComponentsInChildren<Transform>()
                    .FirstOrDefault(t =>
                        t.name.EndsWith(LeftToeBase, StringComparison.Ordinal)
                    );
                Transform foot = sample
                    .GetComponentsInChildren<Transform>()
                    .FirstOrDefault(t =>
                        t.name.EndsWith(LeftFoot, StringComparison.Ordinal)
                    );
                bool reverse =
                    toe
                    && foot
                    && Vector3.Dot(
                        toe.position - foot.position,
                        Vector3.forward
                    ) < 0f;
                Object.DestroyImmediate(sample);

                Object targetObject2 = PrefabUtility.InstantiatePrefab(model);
                GameObject visual = (GameObject)targetObject2;
                visual.transform.SetParent(root.transform, false);
                visual.transform.localScale = Vector3.one * scale;
                visual.transform.localPosition =
                    Vector3.up * (-idle.min.y * scale);
                if (reverse)
                {
                    visual.transform.localRotation = Quaternion.Euler(
                        0,
                        PreparePrefabLocalRotation,
                        0
                    );
                }

                Animator animator =
                    visual.GetComponent<Animator>()
                    ?? visual.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                SkinnedMeshRenderer[] skins =
                    visual.GetComponentsInChildren<SkinnedMeshRenderer>();
                if (skins.Length != PreparePrefabValue4)
                {
                    throw new InvalidOperationException(
                        GameConfiguration.Text(TextId.Editor_Monster_LodMissing)
                    );
                }

                foreach (SkinnedMeshRenderer skin in skins)
                {
                    skin.sharedMaterial = material;
                    skin.quality = SkinQuality.Bone4;
                    skin.updateWhenOffscreen = false;
                    skin.shadowCastingMode = ShadowCastingMode.On;
                    skin.receiveShadows = true;
                }

                SkinnedMeshRenderer[] ordered = skins
                    .OrderByDescending(s => s.sharedMesh.vertexCount)
                    .ToArray();

                // Unity also generates a group from the FBX mesh names.
                // Only the root group should drive these two renderers.
                if (visual.TryGetComponent(out LODGroup imported))
                {
                    Object.DestroyImmediate(imported);
                }

                LODGroup lod = root.AddComponent<LODGroup>();
                lod.fadeMode = LODFadeMode.CrossFade;
                lod.animateCrossFading = false;
                lod.SetLODs(
                    new[]
                    {
                        new LOD(
                            PreparePrefabSetLODsArgument1,
                            new Renderer[] { ordered[0] }
                        )
                        {
                            fadeTransitionWidth =
                                PreparePrefabFadeTransitionWidth,
                        },
                        new LOD(0f, new Renderer[] { ordered[1] }),
                    }
                );
                lod.RecalculateBounds();

                Transform eyes = new GameObject(PerceptionEyes).transform;
                eyes.SetParent(root.transform, false);
                eyes.localPosition = new Vector3(
                    0,
                    Mathf.Min(
                        PreparePrefabLocalPosition,
                        idle.size.y * scale * PreparePrefabLocalPosition2
                    ),
                    PreparePrefabLocalPosition3
                );
                CapsuleCollider capsule = root.AddComponent<CapsuleCollider>();
                capsule.radius = MonsterNavMeshBuilder.Radius;
                capsule.height = MonsterNavMeshBuilder.Height;
                capsule.center =
                    Vector3.up * (capsule.height * PreparePrefabValue);
                Rigidbody body = root.AddComponent<Rigidbody>();
                body.isKinematic = true;
                body.useGravity = false;
                body.collisionDetectionMode =
                    CollisionDetectionMode.ContinuousSpeculative;
                MonsterSounds sounds = ConfigureSounds(root, eyes);
                MonsterAnimation animations =
                    root.AddComponent<MonsterAnimation>();
                animations.Configure(animator, sounds);
                MonsterBrain brain = root.AddComponent<MonsterBrain>();
                brain.Configure(eyes, animations);
                ArtAssetPaths.EnsureParent(Prefab);
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(
                    root,
                    Prefab
                );
                Debug.Log(
                    GameConfiguration.Format(
                        TextId.Editor_Monster_AssetSummary,
                        controller.animationClips.Length,
                        skins.Length,
                        rest.size.y,
                        idle.size.y,
                        idle.size.y * scale,
                        scale,
                        reverse
                    )
                );
                AssetDatabase.SaveAssets();
                return saved.GetComponent<MonsterBrain>();
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>Loads sound.</summary>
        /// <param name="name">The name associated with the entry.</param>
        /// <returns>The resulting audio clip.</returns>
        private static AudioClip LoadSound(string name)
        {
            return LoadAudioClip(string.Format(LoadSoundFormat, name));
        }

        /// <summary>
        /// Loads the named sound variations in their configured order.
        /// </summary>
        /// <param name="names">The names of the audio assets.</param>
        /// <returns>The audio clips for the monster.</returns>
        private static AudioClip[] LoadSounds(string[] names) =>
            names.Select(LoadSound).ToArray();

        /// <summary>Computes bounds of.</summary>
        /// <param name="model">The model.</param>
        /// <returns>The resulting bounds.</returns>
        private static Bounds BoundsOf(GameObject model)
        {
            SkinnedMeshRenderer[] renderer =
                model.GetComponentsInChildren<SkinnedMeshRenderer>();
            Bounds bounds = renderer[0].bounds;
            foreach (SkinnedMeshRenderer skin in renderer)
            {
                bounds.Encapsulate(skin.bounds);
            }

            return bounds;
        }

        /// <summary>Computes posed bounds.</summary>
        /// <param name="model">The model.</param>
        /// <returns>The resulting bounds.</returns>
        private static Bounds PosedBounds(GameObject model)
        {
            SkinnedMeshRenderer skin = model
                .GetComponentsInChildren<SkinnedMeshRenderer>()
                .OrderByDescending(s => s.sharedMesh.vertexCount)
                .First();
            Mesh mesh = new Mesh();
            skin.BakeMesh(mesh);
            Vector3[] vertices = mesh.vertices;
            Bounds bounds = new Bounds(
                skin.transform.TransformPoint(vertices[0]),
                Vector3.zero
            );
            foreach (Vector3 vertex in vertices)
            {
                bounds.Encapsulate(skin.transform.TransformPoint(vertex));
            }

            Object.DestroyImmediate(mesh);
            return bounds;
        }

        /// <summary>Configures the three positional channels on the prefab.</summary>
        /// <param name="root">The monster prefab root.</param>
        /// <param name="eyes">The head-level source location.</param>
        /// <returns>The audio component connected to the monster animation.</returns>
        internal static MonsterSounds ConfigureSounds(
            GameObject root,
            Transform eyes
        )
        {
            if (!root.TryGetComponent(out AudioSource audio))
            {
                audio = root.AddComponent<AudioSource>();
            }
            AudioSource[] channels = eyes.GetComponents<AudioSource>();
            AudioSource voice =
                channels.FirstOrDefault()
                ?? eyes.gameObject.AddComponent<AudioSource>();
            AudioSource breath =
                channels.Skip(1).FirstOrDefault()
                ?? eyes.gameObject.AddComponent<AudioSource>();
            AudioSource furniture = ContactAudio(root.transform);
            PositionAudio(audio, PreparePrefabMaxDistance, PreparePrefabVolume);
            PositionAudio(
                voice,
                PreparePrefabMaxDistance2,
                PreparePrefabVolume2
            );
            PositionAudio(
                breath,
                PreparePrefabMaxDistance2,
                BreathSourceVolume
            );
            if (!root.TryGetComponent(out MonsterSounds sounds))
            {
                sounds = root.AddComponent<MonsterSounds>();
            }

            sounds.BindFootsteps(
                audio,
                LoadSounds(FootstepClips),
                LoadSounds(HeavyFootstepClips)
            );
            sounds.BindBreathing(breath, LoadSounds(BreathClips));
            sounds.BindActions(
                voice,
                LoadSound(VocalsMonsterAlert),
                LoadSounds(AttackClips),
                LoadSounds(StrikeImpactClips),
                LoadSound(ChargeEffort)
            );
            sounds.BindContactSounds(
                furniture,
                LoadSounds(PivotClips),
                LoadSound(PalmOnWood),
                LoadSound(LockerLatch)
            );
            sounds.BindBreathResponses(
                LoadSound(BreathCutoff),
                LoadSound(StunBreath),
                LoadSound(ListeningBreath)
            );
            return sounds;
        }

        /// <summary>Prepares the reusable furniture audio source.</summary>
        /// <param name="root">The monster prefab root.</param>
        /// <returns>The spatial one-shot source.</returns>
        private static AudioSource ContactAudio(Transform root)
        {
            Transform contact = root.Find(ContactAudioObject);
            if (!contact)
            {
                contact = new GameObject(ContactAudioObject).transform;
                contact.SetParent(root, false);
            }

            if (!contact.TryGetComponent(out AudioSource source))
            {
                source = contact.gameObject.AddComponent<AudioSource>();
            }

            PositionAudio(source, PreparePrefabMaxDistance, ContactAudioVolume);
            return source;
        }

        /// <summary>Applies consistent settings to a positional one-shot source.</summary>
        /// <param name="source">The prefab's audio channel.</param>
        /// <param name="distance">The furthest audible distance in meters.</param>
        /// <param name="volume">The channel's base volume.</param>
        private static void PositionAudio(
            AudioSource source,
            float distance,
            float volume
        )
        {
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 1f;
            source.minDistance = 1f;
            source.maxDistance = distance;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.volume = volume;
            source.dopplerLevel = 0f;
        }

        /// <summary>Prepares the shared material for both mesh levels.</summary>
        /// <returns>The resulting material.</returns>
        internal static Material PrepareMaterial()
        {
            Texture2D color = ImportTexture(MonsterBaseColorPng, true);
            Texture2D mask = ImportTexture(MonsterMetallicSmoothnessPng, false);
            Texture2D normal = ImportTexture(
                MonsterNormalPng,
                false,
                TextureImporterType.NormalMap
            );
            string path =
                ArtAssetPathsConstants.Art + MaterialsMonsterMonsterBodyMat;
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                ArtAssetPaths.EnsureParent(path);
                material = new Material(
                    Shader.Find(UniversalRenderPipelineLit)
                );
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetTexture(BaseMap, color);
            material.SetTexture(MetallicGlossMap, mask);
            material.SetTexture(BumpMap, normal);
            material.SetFloat(Metallic, 1f);
            material.SetFloat(Smoothness, 1f);
            material.EnableKeyword(METALLICSPECGLOSSMAP);
            material.EnableKeyword(NormalMapKeyword);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Imports texture.</summary>
        /// <param name="name">The name associated with the entry.</param>
        /// <param name="sRgb">Whether to use s RGB.</param>
        /// <param name="type">How Unity decodes the atlas.</param>
        /// <returns>The resulting texture 2 d.</returns>
        private static Texture2D ImportTexture(
            string name,
            bool sRgb,
            TextureImporterType type = TextureImporterType.Default
        )
        {
            string path = ArtAssetPathsConstants.Art + TexturesMonster + name;
            AssetImporter assetImporter = AssetImporter.GetAtPath(path);
            TextureImporter importer = (TextureImporter)assetImporter;
            importer.textureType = type;
            importer.sRGBTexture = sRgb;
            importer.mipmapEnabled = true;
            importer.streamingMipmaps = true;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = TextureAnisotropy;
            importer.maxTextureSize = ImportTextureMaxTextureSize;
            importer.SetPlatformTextureSettings(
                new TextureImporterPlatformSettings
                {
                    name = Android,
                    overridden = true,
                    maxTextureSize = ImportTextureMaxTextureSize,
                    format = TextureImporterFormat.ASTC_5x5,
                    compressionQuality = ImportTextureCompressionQuality,
                }
            );
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Validates navigation.</summary>
        /// <param name="room">
        /// The room whose geometry or state is being processed.
        /// </param>
        private static void ValidateNavigation(Transform room)
        {
            ValidateAStarCorridor();
            MonsterNavigation nav = MonsterNavMeshBuilder.Build(room);
            if (nav == null || nav.MainRegion.Count < PreparePrefabValue4)
            {
                throw new InvalidOperationException(
                    GameConfiguration.Text(
                        TextId.Editor_Monster_NavigationMissing
                    )
                );
            }

            Vector3 from = nav.MainRegion[0];
            Vector3 to = nav
                .MainRegion.OrderByDescending(p => Vector3.Distance(from, p))
                .First();
            List<Vector3> points = new List<Vector3>();
            if (!nav.TryPath(from, to, points))
            {
                throw new InvalidOperationException(
                    GameConfiguration.Text(
                        TextId.Editor_Monster_AstarDisconnected
                    )
                );
            }

            ValidateSegments(nav, from, points);
            Debug.Log(
                GameConfiguration.Format(
                    TextId.Editor_Monster_NavigationPassed,
                    nav.Count,
                    nav.MainRegion.Count,
                    points.Count,
                    Vector3.Distance(from, to)
                )
            );
        }

        /// <summary>Validates a star corridor.</summary>
        private static void ValidateAStarCorridor()
        {
            // An L-shaped mesh has no direct route across the missing tile.
            static Vector3 V(float x, float z) => new(x, 0, z);
            MonsterNavigation graph = new MonsterNavigation(
                new[]
                {
                    V(0, 0),
                    V(1, 0),
                    V(1, 1),
                    V(0, 1),
                    V(1, 0),
                    V(PreparePrefabValue4, 0),
                    V(PreparePrefabValue4, 1),
                    V(1, 1),
                    V(1, 1),
                    V(PreparePrefabValue4, 1),
                    V(PreparePrefabValue4, PreparePrefabValue4),
                    V(1, PreparePrefabValue4),
                    V(ValidationRemoteCoordinate, ValidationRemoteCoordinate),
                    V(ValidateAStarCorridorGraph, ValidationRemoteCoordinate),
                    V(ValidationRemoteCoordinate, ValidateAStarCorridorGraph),
                },
                new[]
                {
                    0,
                    1,
                    PreparePrefabValue4,
                    0,
                    PreparePrefabValue4,
                    ValidateAStarCorridorGraph2,
                    ValidationFourthVertex,
                    ValidateAStarCorridorGraph,
                    ValidationSixthVertex,
                    ValidationFourthVertex,
                    ValidationSixthVertex,
                    ValidateAStarCorridorGraph3,
                    ValidateAStarCorridorGraph4,
                    ValidateAStarCorridorGraph5,
                    ValidateAStarCorridorGraph6,
                    ValidateAStarCorridorGraph4,
                    ValidateAStarCorridorGraph6,
                    ValidateAStarCorridorGraph7,
                    ValidateAStarCorridorGraph8,
                    ValidateAStarCorridorGraph9,
                    ValidateAStarCorridorGraph10,
                }
            );
            List<Vector3> path = new List<Vector3>();
            Vector3 from = V(
                ValidateAStarCorridorFrom,
                ValidateAStarCorridorFrom2
            );
            if (
                !graph.TryPath(
                    from,
                    V(
                        ValidateAStarCorridorVArgument1,
                        ValidateAStarCorridorVArgument2
                    ),
                    path,
                    PreparePrefabScale2
                )
                || path.Count < PreparePrefabValue4
            )
            {
                throw new InvalidOperationException(
                    GameConfiguration.Text(TextId.Editor_Monster_CorridorFailed)
                );
            }

            ValidateSegments(graph, from, path);
            if (
                graph.TryPath(
                    from,
                    V(
                        ValidateAStarCorridorVArgument12,
                        ValidateAStarCorridorVArgument12
                    ),
                    path,
                    PreparePrefabScale2
                )
            )
            {
                throw new InvalidOperationException(
                    GameConfiguration.Text(
                        TextId.Editor_Monster_DisconnectedRegions
                    )
                );
            }

            Debug.Log(
                GameConfiguration.Text(TextId.Editor_Monster_CorridorPassed)
            );
        }

        /// <summary>Validates segments.</summary>
        /// <param name="graph">The graph.</param>
        /// <param name="start">The start.</param>
        /// <param name="waypoints">The waypoints.</param>
        private static void ValidateSegments(
            MonsterNavigation graph,
            Vector3 start,
            List<Vector3> waypoints
        )
        {
            foreach (Vector3 target in waypoints)
            {
                int samples = Mathf.Max(
                    1,
                    Mathf.CeilToInt(
                        Vector3.Distance(start, target)
                            / ValidateSegmentsSamples
                    )
                );
                for (int i = 0; i <= samples; i++)
                {
                    if (
                        !graph.TryProject(
                            Vector3.Lerp(start, target, (float)i / samples),
                            ValidateSegmentsTryProjectArgument2,
                            out _
                        )
                    )
                    {
                        throw new InvalidOperationException(
                            GameConfiguration.Text(
                                TextId.Editor_Monster_FunnelOutside
                            )
                        );
                    }
                }

                start = target;
            }
        }
    }
}
