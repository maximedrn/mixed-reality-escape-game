namespace Project.Editor
{
    using System;
    using System.IO;
    using System.Linq;
    using Newtonsoft.Json.Linq;
    using Oculus.Interaction.Input;
    using Oculus.Interaction.OVR.Editor.QuickActions;
    using Project.Core;
    using Project.Core.Configuration;
    using Project.Editor.Constants;
    using Project.Interface;
    using Project.Spatial.Constants;
    using Project.Spatial.Infrastructure;
    using TMPro;
    using UnityEditor;
    using UnityEditor.SceneManagement;
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using UnityEngine.TextCore.LowLevel;
    using UnityEngine.UI;
    using static Project.Editor.Constants.GrimoireSceneInstallerConstants;
    using Object = UnityEngine.Object;

    /// <summary>Manages grimoire scene installer data and behavior.</summary>
    public static class GrimoireSceneInstaller
    {
        /// <summary>Installs current.</summary>
        [MenuItem(MenuItemTohannicRoomsInstallGrimoireInterface)]
        public static void InstallCurrent()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Install(SceneManager.GetActiveScene().path);
            }
        }

        /// <summary>Installs latest and build.</summary>
        public static void InstallLatestAndBuild()
        {
            InstallLatest();
            RoomSnapshotImporter.BuildLatestFixed();
        }

        /// <summary>Installs latest.</summary>
        public static void InstallLatest()
        {
            string path = LatestScenePath();
            EditorSceneManager.OpenScene(path);
            Install(path);
            Validate(path);
        }

        /// <summary>
        /// Updates hand interaction bindings in the existing calibrated room.
        /// </summary>
        public static void ConfigureLatestHandInteractions()
        {
            string path = LatestScenePath();
            Scene scene = EditorSceneManager.OpenScene(path);
            ConfigureHandInteractions();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
            {
                throw new InvalidOperationException(
                    GameConfiguration.Text(TextId.Editor_Grimoire_SetupMissing)
                );
            }

            ValidateLatestScene();
        }

        /// <summary>
        /// Validates the existing combined room and its interface without
        /// rebuilding its assets.
        /// </summary>
        public static void ValidateLatestScene()
        {
            string path = LatestScenePath();
            string folder = Path.GetDirectoryName(path);
            ScanSpaceRoom.ReadQuest(
                Path.Combine(folder, RoomSnapshotFileConstants.ScanFileName)
            );
            string reportPath = Path.Combine(
                folder,
                ScanSpaceSceneBuilderConstants.ScanSpaceAlignmentJson
            );
            JObject report = JObject.Parse(File.ReadAllText(reportPath));
            string sourceFile = report.Value<string>(
                ScanSpaceSceneBuilderConstants.RecordSourceFile
            );
            ScanSpaceRoom.Read(Path.Combine(folder, sourceFile));
            Validate(path);
        }

        /// <summary>
        /// Finds the latest combined ScanSpace and MRUK room scene.
        /// </summary>
        /// <returns>The Unity scene asset path.</returns>
        internal static string LatestScenePath()
        {
            string folder = Directory
                .GetDirectories(AssetsLocalRoomPreview, ScanSpace)
                .OrderByDescending(path => path, StringComparer.Ordinal)
                .First();
            return Path.Combine(folder, SalonUnity)
                .Replace(
                    ConfigurationProtocol.WindowsPathSeparator,
                    ConfigurationProtocol.AssetPathSeparator
                );
        }

        /// <summary>Persists disabled SDK drivers as scene overrides.</summary>
        private static void ConfigureHandInteractions()
        {
            MonoBehaviour[] behaviours =
                Object.FindObjectsByType<MonoBehaviour>(
                    FindObjectsInactive.Include,
                    FindObjectsSortMode.None
                );
            foreach (MonoBehaviour behaviour in behaviours)
            {
                if (QuestInteractionSource.IsGameInteraction(behaviour))
                {
                    behaviour.enabled = false;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(
                        behaviour
                    );
                    EditorUtility.SetDirty(behaviour);
                }
            }
        }

        /// <summary>Installs.</summary>
        /// <param name="path">The file or asset path.</param>
        private static void Install(string path)
        {
            FixedRoomAlignment alignment =
                Object.FindFirstObjectByType<FixedRoomAlignment>();
            OVRCameraRig rig = Object.FindFirstObjectByType<OVRCameraRig>(
                FindObjectsInactive.Include
            );
            if (!alignment || !rig || string.IsNullOrEmpty(path))
            {
                throw new InvalidOperationException(
                    GameConfiguration.Text(TextId.Editor_Grimoire_RoomRequired)
                );
            }

            alignment.SetControllerPreviewEnabled(false);
            ScanSpaceSceneBuilder.ReconcileExistingFurniture(
                alignment.ContentTransform
            );
            FixedRoomSurfaceRepair.Repair(alignment.ContentTransform, path);
            FixedRoomRenderBudget.Configure(alignment.ContentTransform, path);
            EditorUtility.SetDirty(alignment);
            OVRProjectConfig config = OVRProjectConfig.CachedProjectConfig;
            config.handTrackingSupport = OVRProjectConfig
                .HandTrackingSupport
                .HandsOnly;
            OVRProjectConfig.CommitProjectConfig(config);
            GrimoireController controller =
                Object.FindFirstObjectByType<GrimoireController>(
                    FindObjectsInactive.Include
                );
            GrimoireView bookView = Object
                .FindObjectsByType<GrimoireView>(
                    FindObjectsInactive.Include,
                    FindObjectsSortMode.None
                )
                .FirstOrDefault(candidate => candidate.name == Grimoire);
            if (!controller)
            {
                OVRQuickActionsAPI.AddOVRInteractionRig(false);
                controller = new GameObject(
                    GrimoireGameInterface
                ).AddComponent<GrimoireController>();
            }

            ConfigureHandInteractions();
            Hand[] hands = rig.GetComponentsInChildren<Hand>(true);
            if (hands.Length < InstallValue)
            {
                throw new InvalidOperationException(
                    GameConfiguration.Text(TextId.Editor_Grimoire_HandsMissing)
                );
            }

            GrimoireHandInput[] handInputs =
                controller.GetComponents<GrimoireHandInput>();
            GrimoireHandInput menuHand =
                handInputs.FirstOrDefault()
                ?? controller.gameObject.AddComponent<GrimoireHandInput>();
            GrimoireHandInput hintHand =
                handInputs.Skip(1).FirstOrDefault()
                ?? controller.gameObject.AddComponent<GrimoireHandInput>();
            menuHand.Configure(hands);
            hintHand.Configure(hands);

            EnsureTextResources();
            TMP_FontAsset heading = FontAsset(Cinzel);
            TMP_FontAsset body = FontAsset(SourceSans3);
            GrimoireProp oldProp = Object.FindFirstObjectByType<GrimoireProp>(
                FindObjectsInactive.Include
            );
            if (bookView)
            {
                bookView.transform.SetParent(controller.transform, false);
            }

            if (oldProp)
            {
                Object.DestroyImmediate(oldProp.gameObject);
            }

            GrimoireView oldHud = Object
                .FindObjectsByType<GrimoireView>(
                    FindObjectsInactive.Include,
                    FindObjectsSortMode.None
                )
                .FirstOrDefault(candidate => candidate.name == HeadLockedATH);
            if (oldHud)
            {
                Object.DestroyImmediate(oldHud.gameObject);
            }

            controller.transform.SetPositionAndRotation(
                Vector3.zero,
                Quaternion.identity
            );
            controller.transform.localScale = Vector3.one;
            GrimoireProp prop = GrimoireModelBuilder.Create();
            prop.transform.SetParent(controller.transform, false);
            PlaceLectern(prop, alignment);
            if (!bookView)
            {
                bookView = CreateCanvas(Grimoire, rig);
            }

            bookView.transform.SetParent(prop.PageAnchor, false);
            bookView.transform.localPosition = Vector3.zero;
            bookView.transform.localRotation = Quaternion.identity;
            bookView.transform.localScale = Vector3.one * InstallLocalScale;
            bookView.Configure(
                heading,
                body,
                GrimoireModelBuilder.ButtonMesh,
                GrimoireModelBuilder.ButtonMetal,
                GrimoireModelBuilder.ButtonPrimary
            );
            bookView.Canvas.sortingOrder = InstallSortingOrder;

            GrimoireView hud = CreateCanvas(HeadLockedATH, rig);
            hud.transform.SetParent(controller.transform, false);
            ((RectTransform)hud.transform).sizeDelta =
                GrimoireView.HudCanvasSize;
            hud.Configure(heading, body, null, null, null);
            OVROverlayCanvas overlay =
                hud.gameObject.AddComponent<OVROverlayCanvas>();
            overlay.rectTransform = (RectTransform)hud.transform;
            overlay.maxTextureSize = InstallMaxTextureSize;
            overlay.opacity = OVROverlayCanvas.DrawMode.Transparent;
            overlay.compositionMode = OVROverlayCanvas
                .CompositionMode
                .DepthTested;
            overlay.manualRedraw = true;
            overlay.enabled = false;
            hud.gameObject.SetActive(false);
            controller.Configure(
                bookView,
                menuHand,
                alignment,
                rig,
                hud,
                prop,
                hintHand
            );
            controller.ConfigureDeathOverlay(
                CreateDeathOverlay(controller.transform, rig, heading)
            );
            RoomDecorationInstaller.Configure(alignment.ContentTransform);
            MonsterSceneInstaller.Install(alignment, controller, rig);
            controller.PreviewHome();
            foreach (
                Component component in new Component[]
                {
                    bookView,
                    hud,
                    prop,
                    controller,
                    menuHand,
                    hintHand,
                }
            )
            {
                EditorUtility.SetDirty(component);
            }

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            if (!EditorSceneManager.SaveScene(SceneManager.GetActiveScene()))
            {
                throw new IOException(
                    GameConfiguration.Text(TextId.Editor_Grimoire_SaveFailed)
                );
            }

            AssetDatabase.SaveAssets();
            Selection.activeGameObject = prop.gameObject;
        }

        /// <summary>Creates canvas.</summary>
        /// <param name="name">The name associated with the entry.</param>
        /// <param name="rig">The rig.</param>
        /// <returns>The resulting grimoire view.</returns>
        private static GrimoireView CreateCanvas(string name, OVRCameraRig rig)
        {
            GameObject panel = new GameObject(
                name,
                typeof(RectTransform),
                typeof(Canvas),
                typeof(GraphicRaycaster)
            );
            Canvas canvas = panel.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = rig.centerEyeAnchor.GetComponent<Camera>();
            ((RectTransform)panel.transform).sizeDelta = new Vector2(
                CreateCanvasSizeDelta,
                CreateCanvasSizeDelta2
            );
            return panel.AddComponent<GrimoireView>();
        }

        /// <summary>Creates death overlay.</summary>
        /// <param name="owner">The owner.</param>
        /// <param name="rig">The rig.</param>
        /// <param name="font">The font.</param>
        /// <returns>The resulting grimoire death overlay.</returns>
        private static GrimoireDeathOverlay CreateDeathOverlay(
            Transform owner,
            OVRCameraRig rig,
            TMP_FontAsset font
        )
        {
            GrimoireDeathOverlay old =
                Object.FindFirstObjectByType<GrimoireDeathOverlay>(
                    FindObjectsInactive.Include
                );
            if (old)
            {
                Object.DestroyImmediate(old.gameObject);
            }

            GameObject panel = new GameObject(
                DeathSequence,
                typeof(RectTransform),
                typeof(Canvas)
            );
            panel.transform.SetParent(owner, false);
            panel.SetActive(false);
            RectTransform root = (RectTransform)panel.transform;
            root.sizeDelta = new Vector2(
                CreateDeathOverlaySizeDelta,
                CreateDeathOverlaySizeDelta
            );
            Canvas canvas = panel.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = rig.centerEyeAnchor.GetComponent<Camera>();
            canvas.sortingOrder = CreateDeathOverlaySortingOrder;

            GameObject background = new GameObject(
                DarkVeil,
                typeof(RectTransform),
                typeof(Image),
                typeof(CanvasGroup)
            );
            RectTransform backgroundRect = (RectTransform)background.transform;
            backgroundRect.SetParent(root, false);
            backgroundRect.anchorMin = Vector2.zero;
            backgroundRect.anchorMax = Vector2.one;
            backgroundRect.offsetMin = backgroundRect.offsetMax = Vector2.zero;
            Image image = background.GetComponent<Image>();
            image.color = new Color(
                CreateDeathOverlayColor,
                CreateDeathOverlayColor2,
                CreateDeathOverlayColor,
                1f
            );
            image.raycastTarget = false;
            CanvasGroup veil = background.GetComponent<CanvasGroup>();
            veil.alpha = 0f;
            veil.blocksRaycasts = false;
            veil.interactable = false;

            GameObject caption = new GameObject(
                DeathTitle,
                typeof(RectTransform),
                typeof(TextMeshProUGUI),
                typeof(CanvasGroup)
            );
            RectTransform captionRect = (RectTransform)caption.transform;
            captionRect.SetParent(root, false);
            captionRect.anchorMin = captionRect.anchorMax = new Vector2(
                CreateDeathOverlayAnchorMax,
                CreateDeathOverlayAnchorMax
            );
            captionRect.anchoredPosition = Vector2.zero;
            captionRect.sizeDelta = new Vector2(
                CreateDeathOverlaySizeDelta2,
                CreateDeathOverlaySizeDelta3
            );
            font.TryAddCharacters(Value);
            TextMeshProUGUI text = caption.GetComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = GameConfiguration.Text(TextId.Death_Title);
            text.fontSize = CreateDeathOverlayFontSize;
            text.characterSpacing = CreateDeathOverlayCharacterSpacing;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(
                CreateDeathOverlayColor3,
                CreateDeathOverlayColor4,
                CreateDeathOverlayColor5
            );
            text.raycastTarget = false;
            CanvasGroup title = caption.GetComponent<CanvasGroup>();
            title.alpha = 0f;
            title.blocksRaycasts = false;
            title.interactable = false;

            OVROverlayCanvas compositor =
                panel.AddComponent<OVROverlayCanvas>();
            compositor.rectTransform = root;
            compositor.maxTextureSize = InstallMaxTextureSize;
            compositor.opacity = OVROverlayCanvas.DrawMode.Transparent;
            compositor.compositionMode = OVROverlayCanvas
                .CompositionMode
                .DepthTested;
            compositor.manualRedraw = true;
            compositor.enabled = false;
            AudioSource audio = panel.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;
            audio.ignoreListenerPause = true;
            audio.volume = CreateDeathOverlayVolume;
            audio.clip = MonsterSceneInstaller.LoadAudioClip(
                AssetsGameArtAudioUIDeathStingerWav
            );
            GrimoireDeathOverlay sequence =
                panel.AddComponent<GrimoireDeathOverlay>();
            sequence.Configure(
                canvas,
                veil,
                title,
                captionRect,
                compositor,
                audio
            );
            EditorUtility.SetDirty(sequence);
            EditorUtility.SetDirty(font);
            return sequence;
        }

        /// <summary>Ensures text resources.</summary>
        private static void EnsureTextResources()
        {
            if (Resources.Load<TMP_Settings>(TMPSettings))
            {
                return;
            }

            UnityEditor.PackageManager.PackageInfo package =
                UnityEditor.PackageManager.PackageInfo.FindForAssembly(
                    typeof(TMP_Text).Assembly
                );
            string resources = Path.Combine(
                package.resolvedPath,
                PackageResources,
                TMPEssentialResourcesUnitypackage
            );
            AssetDatabase.ImportPackage(resources, false);
        }

        /// <summary>Computes font asset.</summary>
        /// <param name="name">The name associated with the entry.</param>
        /// <returns>The resulting TMP font asset.</returns>
        private static TMP_FontAsset FontAsset(string name)
        {
            string fontFolder = string.Format(
                FontAssetFormat,
                ArtAssetPathsConstants.Art,
                name
            );
            string assetPath = string.Format(
                FontAssetFormat2,
                fontFolder,
                name
            );
            ArtAssetPaths.EnsureParent(assetPath);
            TMP_FontAsset asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                assetPath
            );
            if (asset)
            {
                return asset;
            }

            Font font = AssetDatabase.LoadAssetAtPath<Font>(
                string.Format(FontAssetFormat3, fontFolder, name)
            );
            asset = TMP_FontAsset.CreateFontAsset(
                font,
                FontAssetAsset,
                FontAssetAsset2,
                GlyphRenderMode.SDFAA,
                InstallMaxTextureSize,
                InstallMaxTextureSize,
                AtlasPopulationMode.Dynamic,
                true
            );
            asset.name = name + SDF;
            AssetDatabase.CreateAsset(asset, assetPath);
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            foreach (Texture2D atlas in asset.atlasTextures)
            {
                AssetDatabase.AddObjectToAsset(atlas, asset);
            }

            asset.TryAddCharacters(FontCharacterSet);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            return asset;
        }

        /// <summary>Computes place lectern.</summary>
        /// <param name="prop">The prop.</param>
        /// <param name="alignment">The alignment.</param>
        private static void PlaceLectern(
            GrimoireProp prop,
            FixedRoomAlignment alignment
        )
        {
            Transform room = alignment.ContentTransform;
            Transform camera = GameObject
                .Find(QuestCapturedViewpoint)
                ?.transform;
            Vector3 eye = camera
                ? camera.position
                : room.position + (Vector3.up * PlaceLecternEye);
            Vector3 forward = camera
                ? Vector3.ProjectOnPlane(camera.forward, Vector3.up).normalized
                : Vector3.forward;
            float floor = room.position.y;
            if (
                room.TryGetComponent<RoomSnapshotPreview>(
                    out RoomSnapshotPreview snapshot
                )
            )
            {
                floor = snapshot.RoomBounds.min.y + room.position.y;
            }

            Physics.SyncTransforms();
            Vector3 chosen = eye + (forward * PlaceLecternChosen);
            chosen.y = floor;
            (
                Vector3 Position,
                Quaternion Rotation,
                float Score,
                bool Found
            ) choice = (
                chosen,
                Quaternion.LookRotation(forward),
                float.PositiveInfinity,
                false
            );
            (
                Transform Room,
                RoomSnapshotPreview Snapshot,
                Vector3 Eye,
                Vector3 Forward,
                float Floor
            ) context = (room, snapshot, eye, forward, floor);
            string scanPath = Path.Combine(
                Path.GetDirectoryName(SceneManager.GetActiveScene().path),
                RoomSnapshotFileConstants.ScanFileName
            );
            if (File.Exists(scanPath) && snapshot)
            {
                FindWallLocation(
                    context,
                    ScanSpaceRoom.ReadQuest(scanPath),
                    ref choice
                );
            }

            if (!choice.Found)
            {
                Debug.LogWarning(
                    GameConfiguration.Text(
                        TextId.Editor_Grimoire_WallUnavailable
                    )
                );
                TryFallbackLocations(context, ref choice);
            }

            prop.SetAnchor(
                alignment,
                room.InverseTransformPoint(choice.Position),
                Quaternion.Inverse(room.rotation) * choice.Rotation
            );
            Debug.Log(
                GameConfiguration.Format(
                    TextId.Editor_Grimoire_LecternPlaced,
                    choice.Position,
                    choice.Found
                )
            );
        }

        /// <summary>
        /// Evaluates the candidate lectern locations along the measured walls.
        /// </summary>
        /// <param name="context">The context.</param>
        /// <param name="plan">The plan.</param>
        /// <param name="choice">The choice.</param>
        private static void FindWallLocation(
            (
                Transform Room,
                RoomSnapshotPreview Snapshot,
                Vector3 Eye,
                Vector3 Forward,
                float Floor
            ) context,
            ScanSpaceRoom.Plan plan,
            ref (
                Vector3 Position,
                Quaternion Rotation,
                float Score,
                bool Found
            ) choice
        )
        {
            Vector2 center = new Vector2(
                context.Snapshot.RoomBounds.center.x,
                context.Snapshot.RoomBounds.center.z
            );
            foreach (ScanSpaceRoom.Wall wall in plan.Walls)
            {
                float normalX = -wall.Direction.y;
                float normalY = wall.Direction.x;
                Vector2 inward = new Vector2(normalX, normalY);
                if (Vector2.Dot(inward, center - wall.Center) < 0)
                {
                    inward = -inward;
                }

                for (
                    float along = PlaceLecternAlong;
                    along < wall.Length - PlaceLecternAlong;
                    along += PlaceLecternAlong2
                )
                {
                    TryWallOffsets(context, wall, inward, along, ref choice);
                }
            }
        }

        /// <summary>
        /// Scores the valid lectern offsets for a wall position.
        /// </summary>
        /// <param name="context">The context.</param>
        /// <param name="wall">The wall.</param>
        /// <param name="inward">The inward.</param>
        /// <param name="along">The along.</param>
        /// <param name="choice">The choice.</param>
        private static void TryWallOffsets(
            (
                Transform Room,
                RoomSnapshotPreview Snapshot,
                Vector3 Eye,
                Vector3 Forward,
                float Floor
            ) context,
            ScanSpaceRoom.Wall wall,
            Vector2 inward,
            float along,
            ref (
                Vector3 Position,
                Quaternion Rotation,
                float Score,
                bool Found
            ) choice
        )
        {
            foreach (
                float offset in new[]
                {
                    PlaceLecternAlong,
                    PlaceLecternValue,
                    PlaceLecternValue2,
                }
            )
            {
                Vector2 point =
                    wall.Start + (wall.Direction * along) + (inward * offset);
                Vector3 p = context.Room.TransformPoint(
                    new Vector3(
                        point.x,
                        context.Snapshot.RoomBounds.min.y,
                        point.y
                    )
                );
                Vector3 facing = context.Room.TransformDirection(
                    new Vector3(-inward.x, 0, -inward.y)
                );
                Quaternion facingWall = Quaternion.LookRotation(facing);
                if (
                    !context.Snapshot.RoomBounds.Contains(
                        context.Room.InverseTransformPoint(
                            p + (Vector3.up * LecternClearanceHeight)
                        )
                    )
                )
                {
                    continue;
                }

                Collider[] hits = Physics.OverlapBox(
                    p + (Vector3.up * PlaceLecternHits),
                    new Vector3(
                        PlaceLecternHits2,
                        PlaceLecternHits3,
                        PlaceLecternHits4
                    ),
                    facingWall,
                    Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore
                );
                if (hits.Any(hit => hit.transform.IsChildOf(context.Room)))
                {
                    continue;
                }

                float distance = Vector3.Distance(p, context.Eye);
                float score =
                    distance
                    + (offset * PlaceLecternScore)
                    + (
                        Vector3.Angle(context.Forward, p - context.Eye)
                        * PlaceLecternScore2
                    );
                if (score >= choice.Score)
                {
                    continue;
                }

                choice.Position = p;
                choice.Rotation = facingWall;
                choice.Score = score;
                choice.Found = true;
            }
        }

        /// <summary>
        /// Searches nearby floor positions when no suitable wall position is
        /// found.
        /// </summary>
        /// <param name="context">The context.</param>
        /// <param name="choice">The choice.</param>
        private static void TryFallbackLocations(
            (
                Transform Room,
                RoomSnapshotPreview Snapshot,
                Vector3 Eye,
                Vector3 Forward,
                float Floor
            ) context,
            ref (
                Vector3 Position,
                Quaternion Rotation,
                float Score,
                bool Found
            ) choice
        )
        {
            foreach (
                float distance in new[]
                {
                    PlaceLecternValue3,
                    PlaceLecternValue4,
                    PlaceLecternValue5,
                }
            )
            {
                foreach (
                    float yaw in new[]
                    {
                        0f,
                        -PlaceLecternValue6,
                        PlaceLecternValue6,
                        -PlaceLecternValue7,
                        PlaceLecternValue7,
                        -PlaceLecternValue8,
                        PlaceLecternValue8,
                    }
                )
                {
                    Vector3 direction =
                        Quaternion.Euler(0, yaw, 0) * context.Forward;
                    Vector3 p = context.Eye + (direction * distance);
                    p.y = context.Floor;
                    if (
                        context.Snapshot
                        && !context.Snapshot.RoomBounds.Contains(
                            context.Room.InverseTransformPoint(
                                p + (Vector3.up * LecternClearanceHeight)
                            )
                        )
                    )
                    {
                        continue;
                    }

                    Collider[] hits = Physics.OverlapBox(
                        p + (Vector3.up * PlaceLecternHits),
                        new Vector3(
                            PlaceLecternHits2,
                            PlaceLecternHits3,
                            PlaceLecternHits4
                        ),
                        Quaternion.LookRotation(direction),
                        Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore
                    );
                    if (hits.Any(hit => hit.transform.IsChildOf(context.Room)))
                    {
                        continue;
                    }

                    choice.Position = p;
                    choice.Rotation = Quaternion.LookRotation(direction);
                    choice.Found = true;
                    break;
                }

                if (choice.Found)
                {
                    break;
                }
            }
        }

        /// <summary>Validates.</summary>
        /// <param name="path">The file or asset path.</param>
        private static void Validate(string path)
        {
            EditorSceneManager.OpenScene(path);
            GrimoireController controller =
                Object.FindFirstObjectByType<GrimoireController>();
            GrimoireView[] views = Object.FindObjectsByType<GrimoireView>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );
            GrimoireView view = views.Single(candidate =>
                candidate.name == Grimoire
            );
            GrimoireView hud = views.Single(candidate =>
                candidate.name == HeadLockedATH
            );
            GrimoireProp prop = Object.FindFirstObjectByType<GrimoireProp>();
            ValidateSceneBindings(controller, view, hud, prop);

            float oldScale = Time.timeScale;
            try
            {
                controller.PreviewHome();
                Click(GameConfiguration.Text(TextId.Menu_Play));
                Click(GameConfiguration.Text(TextId.Difficulty_Peaceful_Name));
                Click(GameConfiguration.Text(TextId.Menu_Start));
                ValidatePlayingHud(controller, view, hud, prop);

                ValidateHudPlacement(hud);

                ValidateHeartFill(controller, hud);
                controller.SetObjective(OuvrirLaPorte, ChercherLaClef);
                controller.ToggleHint();
                ValidateHintOverlay(controller, view, hud);

                controller.ToggleHint();
                controller.Pause();
                ValidatePausedHud(controller, view, hud, prop);

                Transform preview = GameObject
                    .Find(QuestCapturedViewpoint)
                    .transform;
                Vector3 pausePosition = preview.position;
                preview.position += Vector3.right * ValidatePosition;
                controller.Resume();
                if (
                    controller.State != GameState.Paused
                    || controller.CanResume
                )
                {
                    throw new InvalidOperationException(
                        GameConfiguration.Text(
                            TextId.Editor_Grimoire_OutsideResume
                        )
                    );
                }

                preview.position = pausePosition;
                if (!controller.CanResume)
                {
                    throw new InvalidOperationException(
                        GameConfiguration.Text(
                            TextId.Editor_Grimoire_ReturningResume
                        )
                    );
                }

                Click(GameConfiguration.Text(TextId.Menu_Settings));
                Click(GameConfiguration.Text(TextId.Menu_Back));
                Click(GameConfiguration.Text(TextId.Menu_Resume));
                ValidateResumedHud(controller, hud, prop, oldScale);

                controller.FinishGame(true, Validation);
                Click(GameConfiguration.Text(TextId.Menu_Replay));
                if (
                    controller.Page != GrimoirePage.Preparation
                    || controller.State != GameState.Ready
                    || !view.IsVisible
                )
                {
                    throw new InvalidOperationException(
                        GameConfiguration.Text(
                            TextId.Editor_Grimoire_ReplayFailed
                        )
                    );
                }

                GrimoireDeathOverlay death =
                    Object.FindFirstObjectByType<GrimoireDeathOverlay>(
                        FindObjectsInactive.Include
                    );
                OVRCameraRig rig = Object.FindFirstObjectByType<OVRCameraRig>(
                    FindObjectsInactive.Include
                );
                if (!death || !rig)
                {
                    throw new InvalidOperationException(
                        GameConfiguration.Text(
                            TextId.Editor_Grimoire_DefeatOverlay
                        )
                    );
                }

                death.Play(rig.centerEyeAnchor, false);
                ValidateDefeatAnimation(death);

                Debug.Log(
                    GameConfiguration.Text(TextId.Editor_Grimoire_DefeatPassed)
                );
                Debug.Log(
                    GameConfiguration.Text(
                        TextId.Editor_Grimoire_ValidationPassed
                    )
                );
            }
            finally
            {
                EditorSceneManager.OpenScene(path);
                Time.timeScale = oldScale;
            }

            void Click(string label)
            {
                Button button = view.GetComponentsInChildren<Button>(true)
                    .FirstOrDefault(candidate =>
                        candidate.name
                            == GrimoireSceneInstallerConstants.Button + label
                        && candidate.gameObject.activeInHierarchy
                    );
                if (!button || !button.interactable)
                {
                    throw new InvalidOperationException(
                        GameConfiguration.Text(
                            TextId.Editor_Grimoire_ButtonMissing
                        ) + label
                    );
                }

                button.onClick.Invoke();
            }
        }

        /// <summary>
        /// Checks the heart layout and fill count across representative health
        /// values.
        /// </summary>
        /// <param name="controller">The controller.</param>
        /// <param name="hud">The hud.</param>
        private static void ValidateHeartFill(
            GrimoireController controller,
            GrimoireView hud
        )
        {
            GrimoireHeartGraphic[] hearts =
                hud.GetComponentsInChildren<GrimoireHeartGraphic>(true);
            if (
                hearts.Length != ValidateValue2
                || hearts.Any(heart =>
                    ResponsiveRectLayout.Center(heart.rectTransform).y
                    >= Project.Core.Constants.UnitConstants.Half
                )
            )
            {
                throw new InvalidOperationException(
                    GameConfiguration.Text(TextId.Editor_Grimoire_HeartPosition)
                );
            }

            foreach (
                (float, int) sample in new[]
                {
                    (1f, ValidateValue2),
                    (ValidateValue3, InstallValue),
                    (ValidateValue4, 1),
                    (0f, 0),
                }
            )
            {
                controller.SetPlayerVitals(sample.Item1, null);
                if (hearts.Count(heart => heart.IsFilled) != sample.Item2)
                {
                    throw new InvalidOperationException(
                        GameConfiguration.Text(
                            TextId.Editor_Grimoire_HeartCount
                        )
                    );
                }
            }

            controller.SetPlayerVitals(1f, null);
        }

        /// <summary>
        /// Verifies that entering gameplay switches visibility from the book to
        /// the HUD.
        /// </summary>
        /// <param name="controller">The controller.</param>
        /// <param name="view">The view.</param>
        /// <param name="hud">The hud.</param>
        /// <param name="prop">The prop.</param>
        private static void ValidatePlayingHud(
            GrimoireController controller,
            GrimoireView view,
            GrimoireView hud,
            GrimoireProp prop
        )
        {
            if (
                controller.State != GameState.Playing
                || controller.Page != GrimoirePage.Hud
                || !hud.IsVisible
                || view.IsVisible
                || prop.BookVisible
                || prop.StandVisible
            )
            {
                throw new InvalidOperationException(
                    GameConfiguration.Text(TextId.Editor_Grimoire_HideBook)
                );
            }
        }

        /// <summary>
        /// Verifies the book placement and visible interface after pausing.
        /// </summary>
        /// <param name="controller">The controller.</param>
        /// <param name="view">The view.</param>
        /// <param name="hud">The hud.</param>
        /// <param name="prop">The prop.</param>
        private static void ValidatePausedHud(
            GrimoireController controller,
            GrimoireView view,
            GrimoireView hud,
            GrimoireProp prop
        )
        {
            if (
                controller.State != GameState.Paused
                || !prop.BookVisible
                || !prop.StandVisible
                || !view.IsVisible
                || hud.IsVisible
                || Time.timeScale != 0f
            )
            {
                throw new InvalidOperationException(
                    GameConfiguration.Text(TextId.Editor_Grimoire_PauseRestore)
                );
            }
        }

        /// <summary>
        /// Verifies that a hint opens while the game remains active.
        /// </summary>
        /// <param name="controller">The controller.</param>
        /// <param name="view">The view.</param>
        /// <param name="hud">The hud.</param>
        private static void ValidateHintOverlay(
            GrimoireController controller,
            GrimoireView view,
            GrimoireView hud
        )
        {
            if (
                controller.State != GameState.Playing
                || controller.Page != GrimoirePage.Hint
                || controller.RevealedHints != 1
                || !hud.IsVisible
                || view.IsVisible
            )
            {
                throw new InvalidOperationException(
                    GameConfiguration.Text(TextId.Editor_Grimoire_HintOverlay)
                );
            }
        }

        /// <summary>Verifies the HUD and time scale after resuming.</summary>
        /// <param name="controller">The controller.</param>
        /// <param name="hud">The hud.</param>
        /// <param name="prop">The prop.</param>
        /// <param name="oldScale">The old scale.</param>
        private static void ValidateResumedHud(
            GrimoireController controller,
            GrimoireView hud,
            GrimoireProp prop,
            float oldScale
        )
        {
            if (
                controller.State != GameState.Playing
                || !hud.IsVisible
                || prop.BookVisible
                || prop.StandVisible
                || !Mathf.Approximately(Time.timeScale, oldScale)
            )
            {
                throw new InvalidOperationException(
                    GameConfiguration.Text(TextId.Editor_Grimoire_ResumeHud)
                );
            }
        }

        /// <summary>
        /// Checks that the room contains the necessary grimoire and HUD
        /// bindings.
        /// </summary>
        /// <param name="controller">The controller.</param>
        /// <param name="view">The view.</param>
        /// <param name="hud">The hud.</param>
        /// <param name="prop">The prop.</param>
        private static void ValidateSceneBindings(
            GrimoireController controller,
            GrimoireView view,
            GrimoireView hud,
            GrimoireProp prop
        )
        {
            if (
                !controller
                || !prop
                || !hud.GetComponent<OVROverlayCanvas>()
                || !view.GetComponent<GraphicRaycaster>()
                || Object
                    .FindObjectsByType<MonoBehaviour>(
                        FindObjectsInactive.Include,
                        FindObjectsSortMode.None
                    )
                    .Any(behaviour =>
                        behaviour.enabled
                        && QuestInteractionSource.IsGameInteraction(behaviour)
                    )
                || !view.GetComponentInChildren<TMP_Text>(true)
            )
            {
                throw new InvalidOperationException(
                    GameConfiguration.Text(TextId.Editor_Grimoire_SetupMissing)
                );
            }
        }

        /// <summary>
        /// Checks that the objective appears above the centered HUD.
        /// </summary>
        /// <param name="hud">The hud.</param>
        private static void ValidateHudPlacement(GrimoireView hud)
        {
            if (
                Mathf.Abs(hud.transform.localPosition.x) > ValidateValue
                || Mathf.Abs(hud.transform.localPosition.y) > ValidateValue
                || !hud.GetComponentsInChildren<TMP_Text>(true)
                    .Any(text =>
                        text.text == ExplorerLaPiece
                        && ResponsiveRectLayout.Center(text.rectTransform).y
                            > Project.Core.Constants.UnitConstants.Half
                    )
            )
            {
                throw new InvalidOperationException(
                    GameConfiguration.Text(TextId.Editor_Grimoire_HudPosition)
                );
            }
        }

        /// <summary>
        /// Checks the unscaled duration of the defeat overlay.
        /// </summary>
        /// <param name="death">The death.</param>
        private static void ValidateDefeatAnimation(GrimoireDeathOverlay death)
        {
            if (
                death.Advance(ValidateAdvanceArgument1)
                || !death.gameObject.activeSelf
                || !death.Advance(ValidateAdvanceArgument12)
                || death.gameObject.activeSelf
            )
            {
                throw new InvalidOperationException(
                    GameConfiguration.Text(TextId.Editor_Grimoire_DefeatTimeout)
                );
            }
        }
    }
}
