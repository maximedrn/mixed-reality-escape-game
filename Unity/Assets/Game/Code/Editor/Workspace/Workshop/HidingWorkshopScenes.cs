namespace Project.Editor
{
    using System.IO;
    using Project.Editor.Constants;
    using Project.Interface;
    using Project.Monster;
    using Project.Persistence;
    using Project.Spatial.Infrastructure;
    using TMPro;
    using UnityEditor;
    using UnityEditor.SceneManagement;
    using UnityEngine;
    using UnityEngine.SceneManagement;

    /// <summary>Authors the Quest exercises and their shared fixture assets.</summary>
    public static class HidingWorkshopScenes
    {
        private const string Curtain = "Curtain";
        private const string Barrel = "Barrel";
        private const string DeadZone = "Dead Zone";
        private const string PracticeWall = "Stone partition";
        private const string ResourcesFolder =
            "Assets/Game/Content/Resources/Hiding";
        private const string Cloth =
            "Assets/Game/Art/Environment/Materials/Surfaces/Curtain/FadedCurtain.mat";
        private const string CurtainRail =
            "Assets/Game/Art/Environment/Materials/Surfaces/Curtain/ForgedCurtainRail.mat";
        private const string Wood =
            "Assets/Game/Art/Environment/Materials/Surfaces/Timber/WeatheredGothicTimber.mat";
        private const string Iron =
            "Assets/Game/Art/Environment/Materials/Architecture/OxidizedWroughtIron.mat";
        private const string StoneMaterials =
            "Assets/Game/Art/Environment/Materials/Surfaces/Stone/";
        private const string Flame =
            "Assets/Game/Art/Environment/Materials/Lighting/EmberFlame.mat";
        private const string Floor = "FLOOR_EffectMesh";
        private const string Extension = ".unity";
        private const string PrefabExtension = ".prefab";
        private const string Command =
            WorkspaceMenuPaths.Development + "Test Feature on Meta Quest/";
        private const float EyeHeight = 1.62f;
        private const float CurtainDistance = 1.50f;
        private const float BarrelDistance = 1.23f;
        private const float PracticeWallDistance = .355f;
        private static readonly Vector3 Partition = new(.82f, 1.86f, .16f);
        private const string AtmosphereMaterials =
            "Assets/Game/Art/Environment/Materials/Atmosphere/";

        /// <summary>Builds and launches the isolated curtain on the Quest.</summary>
        [MenuItem(Command + Curtain)]
        public static void LaunchCurtain() =>
            _ = QuestGameCommands.LaunchWorkshop(Curtain, () => Generate(true));

        /// <summary>Builds and launches the isolated barrel on the Quest.</summary>
        [MenuItem(Command + Barrel)]
        public static void LaunchBarrel() =>
            _ = QuestGameCommands.LaunchWorkshop(Barrel, () => Generate(false));

        /// <summary>Builds and launches the recovery exercise without a monster.</summary>
        [MenuItem(Command + DeadZone)]
        public static void LaunchDeadZone() =>
            _ = QuestGameCommands.LaunchWorkshop(
                DeadZone,
                () => GenerateWorkshop(DeadZone, false, true)
            );

        /// <summary>Generates the two standalone scenes and preserves the editor scene.</summary>
        public static string[] GenerateBoth()
        {
            SceneSetup[] setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                return new[] { Generate(true), Generate(false) };
            }
            finally
            {
                EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }

        internal static string Generate(bool curtain) =>
            GenerateWorkshop(curtain ? Curtain : Barrel, curtain, false);

        private static string GenerateWorkshop(
            string name,
            bool curtain,
            bool crossing
        )
        {
            ConfigurationResources.RegisterSource();
            bool cryptStyle = curtain || crossing;
            string path =
                QuestWorkshopLayout.SceneFolder + "/" + name + Extension;
            ArtAssetPaths.EnsureParent(path);
            Scene scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene,
                NewSceneMode.Single
            );
            Transform root = new GameObject(name).transform;
            Transform room = new GameObject(nameof(Scene)).transform;
            room.SetParent(root, false);
            MeshCollider floor = PuzzlePracticeScenes.BuildRoom(
                room,
                new SalonPuzzleArt(),
                dark: true
            );
            if (cryptStyle)
            {
                RenderSettings.ambientIntensity = 1f;
                SalonHdri.Apply(room);
            }

            floor.name = Floor;
            RoomSoundInstaller.ConfigureFoley(root.gameObject, floor);

            HidingWorkshopFixture station = new GameObject(
                nameof(HidingWorkshopFixture)
            ).AddComponent<HidingWorkshopFixture>();
            station.transform.SetParent(room, false);
            GameObject fixture = crossing
                ? CreatePracticeWall(station.transform)
                : (GameObject)
                    PrefabUtility.InstantiatePrefab(
                        EnsureFixture(curtain),
                        station.transform
                    );
            fixture.transform.SetLocalPositionAndRotation(
                Vector3.forward
                    * (
                        crossing ? PracticeWallDistance
                        : curtain ? CurtainDistance
                        : BarrelDistance
                    ),
                Quaternion.LookRotation(Vector3.back)
            );
            WorkshopCrypt crypt = cryptStyle
                ? CreateCrypt(station.transform)
                : null;
            Transform[] candles = cryptStyle
                ? System.Array.Empty<Transform>()
                : CreateBarrelLights(room, fixture.transform);
            station.Configure(
                fixture.GetComponent<HidingSpot>(),
                floor,
                candles,
                crypt,
                cryptStyle
                    ? PlayerShadowArt.Place(station.transform, floor)
                    : null,
                crossing ? fixture.transform : null
            );

            Camera camera = new GameObject(
                nameof(Camera)
            ).AddComponent<Camera>();
            camera.transform.SetParent(root, false);
            camera.transform.localPosition = Vector3.up * EyeHeight;
            camera.tag = Project
                .Interface
                .Constants
                .PreviewSceneNames
                .MainCamera;
            QuestWorkshopRig rig = QuestWorkshopViewerBuilder.Create(
                root,
                camera,
                Color.black
            );
            WorkshopRoomScan scan =
                root.gameObject.AddComponent<WorkshopRoomScan>();
            scan.Configure(RoomAppearanceScene.CreateDeviceRoomTracker());
            MonsterSessionBridge combat = null;
            if (!crossing)
            {
                MonsterBrain monster = AssetDatabase
                    .LoadAssetAtPath<GameObject>(QuestWorkshopLayout.Monster)
                    .GetComponentInChildren<MonsterBrain>(true);
                combat = root.gameObject.AddComponent<MonsterSessionBridge>();
                combat.ConfigureWorkshop(monster);
                MonsterSceneInstaller.InstallFeedback(combat);
            }
            TMP_FontAsset heading = GrimoireSceneInstaller.FontAsset(
                GrimoireSceneInstallerConstants.Cinzel
            );
            TMP_FontAsset body = GrimoireSceneInstaller.FontAsset(
                GrimoireSceneInstallerConstants.SourceSans
            );
            GrimoireDeathOverlay death =
                GrimoireSceneInstaller.CreateDeathOverlay(
                    root,
                    camera,
                    heading
                );
            root.gameObject.AddComponent<HidingWorkshopSession>()
                .Configure(rig, room, combat, death, body, station, scan);
            if (!EditorSceneManager.SaveScene(scene, path))
            {
                throw new IOException(path);
            }

            return path;
        }

        private static GameObject CreatePracticeWall(Transform parent)
        {
            GameObject pivot = new(PracticeWall);
            pivot.transform.SetParent(parent, false);
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = PracticeWall;
            wall.transform.SetParent(pivot.transform, false);
            wall.transform.localPosition = Vector3.up * (Partition.y * .5f);
            wall.transform.localScale = Partition;
            wall.GetComponent<MeshRenderer>().sharedMaterial =
                AssetDatabase.LoadAssetAtPath<Material>(
                    StoneMaterials + "StoneWalls.mat"
                );
            return pivot;
        }

        private static WorkshopCrypt CreateCrypt(Transform parent)
        {
            WorkshopCrypt crypt = new GameObject(
                nameof(WorkshopCrypt)
            ).AddComponent<WorkshopCrypt>();
            crypt.transform.SetParent(parent, false);
            crypt.Configure(
                AssetDatabase.LoadAssetAtPath<Material>(
                    StoneMaterials + "MasonryStoneFaces.mat"
                ),
                AssetDatabase.LoadAssetAtPath<Material>(
                    StoneMaterials + "RecessedMortar.mat"
                ),
                AssetDatabase.LoadAssetAtPath<Material>(
                    StoneMaterials + "StoneWalls.mat"
                ),
                AssetDatabase.LoadAssetAtPath<Material>(
                    StoneMaterials + "FlagstoneFloor.mat"
                ),
                AssetDatabase.LoadAssetAtPath<Material>(
                    StoneMaterials + "StoneCeiling.mat"
                ),
                AssetDatabase.LoadAssetAtPath<Material>(Wood),
                AssetDatabase.LoadAssetAtPath<Material>(Iron),
                AssetDatabase.LoadAssetAtPath<Material>(Flame),
                AssetDatabase.LoadAssetAtPath<Material>(
                    AtmosphereMaterials + "DirtyDriftingMist.mat"
                ),
                AssetDatabase.LoadAssetAtPath<Material>(
                    AtmosphereMaterials + "SuspendedDustAndAsh.mat"
                ),
                FittedCabinetFinish.Oak(),
                DoorWorkshop.Iron()
            );
            return crypt;
        }

        private static Transform[] CreateBarrelLights(
            Transform room,
            Transform fixture
        )
        {
            Light fill = PuzzlePracticeScenes.LightQuestFixture(room, fixture);
            fill.transform.SetParent(fixture, true);
            Vector3 GroundOffset(float side) =>
                fixture.localPosition
                + fixture.localRotation
                    * RoomHidingPlacement.CandleOffset(side);
            return new[]
            {
                AlchemyWorkshopArt.Candle(fixture.parent, GroundOffset(-1f)),
                AlchemyWorkshopArt.Candle(fixture.parent, GroundOffset(1f)),
            };
        }

        private static GameObject EnsureFixture(bool curtain)
        {
            string name = curtain ? Curtain : Barrel;
            string path = ResourcesFolder + "/" + name + PrefabExtension;
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab)
            {
                return prefab;
            }

            ArtAssetPaths.EnsureParent(path);
            GameObject template = new(name);
            Material iron = AssetDatabase.LoadAssetAtPath<Material>(Iron);
            if (curtain)
            {
                template
                    .AddComponent<CurtainHidingSpot>()
                    .ConfigureArt(
                        AssetDatabase.LoadAssetAtPath<Material>(Cloth),
                        AssetDatabase.LoadAssetAtPath<Material>(CurtainRail)
                    );
            }
            else
            {
                template
                    .AddComponent<BarrelHidingSpot>()
                    .ConfigureArt(
                        AssetDatabase.LoadAssetAtPath<Material>(Wood),
                        iron
                    );
            }

            prefab = PrefabUtility.SaveAsPrefabAsset(template, path);
            Object.DestroyImmediate(template);
            return prefab;
        }
    }
}
