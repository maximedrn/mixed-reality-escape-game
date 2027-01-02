namespace Project.Editor
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Project.Core.Configuration;
    using Project.Editor.Constants;
    using Project.Interface;
    using Project.Persistence;
    using Project.Puzzles;
    using Project.Spatial;
    using Project.Spatial.Infrastructure;
    using TMPro;
    using UnityEditor;
    using UnityEditor.SceneManagement;
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using static Project.Editor.Constants.SalonEscapeLayout;
    using static Project.Editor.SalonPuzzleArt;
    using Object = UnityEngine.Object;

    /// <summary>
    /// Fits the four supported puzzles to measured room supports.
    /// </summary>
    public static class SalonEscapeInstaller
    {
        /// <summary>
        /// Bakes the latest calibrated Salon and saves its scene.
        /// </summary>
        public static void InstallLatest()
        {
            Prepare(GrimoireSceneInstaller.LatestScenePath());
        }

        /// <summary>
        /// Opens a combined room and prepares its playable fixtures.
        /// </summary>
        /// <param name="path">The imported room scene.</param>
        /// <returns>The saved game scene.</returns>
        internal static Scene Prepare(string path)
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != path)
            {
                scene = EditorSceneManager.OpenScene(path);
            }

            if (!Object.FindFirstObjectByType<GrimoireController>())
            {
                GrimoireSceneInstaller.Install(path);
            }

            Configure();
            if (!EditorSceneManager.SaveScene(scene))
            {
                throw new InvalidOperationException(
                    GameConfiguration.Text(TextId.Editor_Grimoire_SetupMissing)
                );
            }

            return scene;
        }

        /// <summary>
        /// Replaces all former fixtures after the new layout succeeds.
        /// </summary>
        internal static void Configure()
        {
            ConfigurationResources.RegisterSource();
            FixedRoomAlignment alignment =
                Object.FindFirstObjectByType<FixedRoomAlignment>();
            GrimoireController grimoire =
                Object.FindFirstObjectByType<GrimoireController>();
            if (!alignment || !alignment.ContentTransform || !grimoire)
            {
                throw new InvalidOperationException(
                    GameConfiguration.Text(
                        TextId.Editor_RoomImport_SceneRequired
                    )
                );
            }

            if (grimoire.BookView)
            {
                GrimoirePaperArt.ApplyInk(grimoire.BookView);
            }

            MonsterSceneInstaller.InstallFeedback(grimoire);
            Transform room = alignment.ContentTransform;
            if (!room.GetComponentInChildren<RoomLightFog>(true))
            {
                GameObject fog = Resources.Load<GameObject>(
                    RoomLightFog.PrefabResource
                );
                if (fog)
                {
                    PrefabUtility.InstantiatePrefab(fog, room);
                }
            }

            Transform previous = room.Find(Group);
            Transform root = Node(Group, room, Vector3.zero);
            if (previous)
            {
                previous.gameObject.SetActive(false);
            }

            try
            {
                RoomPhysicalFloor.Apply(room);
                RoomDecorationInstaller.RetireRoomProps(room);
                RoomFurnitureContacts.Apply(room);
                SalonEscape escape = Build(root, room);
                RoomDecorationInstaller.StageRoomProps(room, root);
                RoomDecorationInstaller.UpgradeVials(room);
                RoomDecorationInstaller.UpgradeFirelight(room);
                AlchemyLab lab = root.GetComponentInChildren<AlchemyLab>();
                ParticleSystem shards = lab
                    ? lab.GlassShards
                    : AlchemyFailureArt.CreateGlassBurst(root);
                RoomDecorationInstaller.SetTableItems(room, shards);
                RoomFurnitureContacts.Apply(room);
                PlayerShadow shadow = SalonLighting.Apply(room, root);
                SalonHdri.Apply(root);
                RoomHandLasers.Bind(grimoire, root, shadow);
                RoomSoundInstaller.Configure(grimoire.gameObject, room);
                grimoire.BindEscape(escape);
                grimoire.BindFolios(
                    StationBookArt.Install(grimoire, root, room)
                );
                EditorUtility.SetDirty(grimoire);
                if (previous)
                {
                    Object.DestroyImmediate(previous.gameObject);
                }
            }
            catch
            {
                Object.DestroyImmediate(root.gameObject);
                if (previous)
                {
                    previous.gameObject.SetActive(true);
                }

                throw;
            }
        }

        /// <summary>
        /// Builds only the stations that their supports permit.
        /// </summary>
        /// <param name="root">The generated fixture group.</param>
        /// <param name="room">The calibrated architecture.</param>
        /// <returns>The controller for the room's selected keys.</returns>
        private static SalonEscape Build(Transform root, Transform room)
        {
            SalonPlacement placement = new(room);
            Pose exit = placement.Door();
            SalonPuzzleArt art = new();
            EscapeFixtureBuilder builder = new(art);
            List<EscapeMechanism> stations = new();
            int capacity = Capacity(placement.FloorArea());
            BuildLargeFixtures(
                root,
                room,
                placement,
                builder,
                stations,
                capacity
            );
            BuildCompactFixtures(root, placement, builder, stations, capacity);
            if (stations.Count == 0)
            {
                throw new InvalidOperationException(
                    GameConfiguration.Text(TextId.Puzzle_InstallFailed)
                );
            }

            SalonEscape escape = BuildExit(root, exit, stations.ToArray(), art);
            Debug.Log(
                GameConfiguration.Format(
                    TextId.Puzzle_InstallResult,
                    stations.Count
                )
            );
            return escape;
        }

        /// <summary>
        /// Reserves the cabinet, alchemy route and ceiling mechanism.
        /// </summary>
        /// <param name="root">The generated fixture group.</param>
        /// <param name="room">The room whose ceiling was measured.</param>
        /// <param name="placement">Free support selector.</param>
        /// <param name="builder">The textured fixture builder.</param>
        /// <param name="stations">
        /// The required puzzles installed so far.
        /// </param>
        /// <param name="capacity">The floor area capacity.</param>
        private static void BuildLargeFixtures(
            Transform root,
            Transform room,
            SalonPlacement placement,
            EscapeFixtureBuilder builder,
            List<EscapeMechanism> stations,
            int capacity
        )
        {
            if (
                placement.Cabinet(
                    out Pose cabinet,
                    out BoxCollider volume,
                    out float[] boards
                )
            )
            {
                stations.Add(
                    builder.BuildCabinet(
                        Fixture(root, EscapePuzzleKind.Cabinet, cabinet),
                        volume,
                        boards
                    )
                );
            }

            if (
                stations.Count < capacity
                && placement.AlchemyTable(out Pose table, out Vector2 size)
            )
            {
                stations.Add(
                    builder.BuildLab(
                        Fixture(root, EscapePuzzleKind.Alchemy, table),
                        size
                    )
                );
            }

            if (
                stations.Count >= capacity
                || !HasCeiling(room)
                || !placement.Shelf(out Pose chain)
            )
            {
                return;
            }

            Vector3[] locations = placement.RemotePoints(
                chain.position,
                EscapeSetLayout.StageVariants
            );
            if (locations.Length == EscapeSetLayout.StageVariants)
            {
                stations.Add(
                    builder.BuildCounterweight(
                        Fixture(root, EscapePuzzleKind.Counterweight, chain),
                        locations
                    )
                );
            }
        }

        /// <summary>
        /// Reserves the accessible table for the labyrinth.
        /// </summary>
        /// <param name="root">The generated fixture group.</param>
        /// <param name="placement">Free support selector.</param>
        /// <param name="builder">The textured fixture builder.</param>
        /// <param name="stations">
        /// The required puzzles installed so far.
        /// </param>
        /// <param name="capacity">The floor area capacity.</param>
        private static void BuildCompactFixtures(
            Transform root,
            SalonPlacement placement,
            EscapeFixtureBuilder builder,
            List<EscapeMechanism> stations,
            int capacity
        )
        {
            if (stations.Count < capacity && placement.MazeTable(out Pose tray))
            {
                stations.Add(
                    builder.BuildMaze(
                        Fixture(root, EscapePuzzleKind.Maze, tray)
                    )
                );
            }
        }

        /// <summary>
        /// Checks for a measured ceiling before hanging the pulley.
        /// </summary>
        /// <param name="room">The aligned physical architectural root.</param>
        /// <returns>Whether a ceiling was present in the scan.</returns>
        private static bool HasCeiling(Transform room) =>
            room.GetComponentsInChildren<Transform>()
                .Any(part =>
                    part.name == EscapeSetLayout.VaultedCeiling
                    || part.name.StartsWith(
                        EscapeSetLayout.Ceiling,
                        StringComparison.Ordinal
                    )
                );

        /// <summary>
        /// Sets the target mix according to measured floor area.
        /// </summary>
        /// <param name="area">Captured floor area in square meters.</param>
        /// <returns>The maximum number of keys for the room.</returns>
        private static int Capacity(float area)
        {
            if (area < EscapeSetLayout.SmallRoom)
            {
                return EscapeSetLayout.SmallStations;
            }

            if (area < EscapeSetLayout.MediumRoom)
            {
                return EscapeSetLayout.MediumStations;
            }

            return EscapeSetLayout.FocusedStations;
        }

        /// <summary>
        /// Anchors one virtual fixture in the selected room pose.
        /// </summary>
        /// <param name="root">The generated fixture group.</param>
        /// <param name="kind">The gameplay catalog entry.</param>
        /// <param name="pose">The selected measured support.</param>
        /// <returns>A new fixture with stable local children.</returns>
        private static Transform Fixture(
            Transform root,
            EscapePuzzleKind kind,
            Pose pose
        )
        {
            Transform fixture = Node(kind.ToString(), root, Vector3.zero);
            fixture.SetPositionAndRotation(pose.position, pose.rotation);
            return fixture;
        }

        /// <summary>
        /// Builds the exit and binds its required keys.
        /// </summary>
        /// <param name="root">The calibrated escape group.</param>
        /// <param name="pose">The measured wall support.</param>
        /// <param name="stations">
        /// Relations between puzzles and physical keys.
        /// </param>
        /// <param name="art">The textured material set.</param>
        /// <returns>The live room's progression owner.</returns>
        private static SalonEscape BuildExit(
            Transform root,
            Pose pose,
            EscapeMechanism[] stations,
            SalonPuzzleArt art
        )
        {
            Transform exit = Node(nameof(SalonEscape), root, Vector3.zero);
            exit.SetPositionAndRotation(pose.position, pose.rotation);
            Frame(exit);
            Transform pivot = Node(nameof(PuzzleReveal), exit, DoorPivot);
            DoorWorkshop.Clad(pivot, art);
            DoorWorkshop.CloseArch(pivot, art.Oak);

            Transform grip = Node(nameof(PuzzleControl), pivot, DoorHandleAt);
            Shape(grip, PrimitiveType.Sphere, Vector3.zero, KnobSize, art.Edge);
            PuzzleControl handle = Contact(
                grip,
                Vector3.zero,
                PuzzleMotion.Slide,
                Vector3.back,
                DoorTravel
            );
            handle.SetGripVisual(grip.gameObject);
            PuzzleReveal door = pivot.gameObject.AddComponent<PuzzleReveal>();
            door.Bind(Vector3.up, DoorAngle, HingeSpeed);
            TMP_Text label = art.Text(pivot, ExitTextAt, LabelSize);
            SalonEscape escape = root.gameObject.AddComponent<SalonEscape>();
            Transform[] slots = Keyholes(pivot, stations.Length, art, escape);
            escape.Bind(stations, handle, door, label, slots);
            return escape;
        }

        /// <summary>
        /// Relates the swinging panel to the existing masonry.
        /// </summary>
        /// <param name="exit">The fixed frame.</param>
        private static void Frame(Transform exit)
        {
            Material masonry = Load<Material>(EscapeSetLayout.WeatheredStone);
            foreach (float side in EscapeSetLayout.Sides)
            {
                Vector3 center = new(ArchRadius * side, ArchHeight * Half, 0f);
                Shape(exit, PrimitiveType.Cube, center, DoorPillar, masonry);
            }

            for (int i = 0; i < ArcSampleCount; ++i)
            {
                float angle = Mathf.PI * i / (ArcSampleCount - 1);
                Vector3 center = new(
                    Mathf.Cos(angle) * ArchRadius,
                    ArchHeight + (Mathf.Sin(angle) * ArchRadius),
                    0f
                );
                Transform stone = Shape(
                    exit,
                    PrimitiveType.Cube,
                    center,
                    Stone,
                    masonry
                );
                stone.localRotation = Quaternion.AngleAxis(
                    (angle * Mathf.Rad2Deg) - DialTick,
                    Vector3.forward
                );
            }
        }

        /// <summary>Engraves only the required keyholes on the exit.</summary>
        /// <param name="door">The swinging panel.</param>
        /// <param name="count">The number of selected puzzles.</param>
        /// <param name="art">The shared worn surfaces.</param>
        /// <param name="exit">The owner of the locks and keys.</param>
        /// <returns>Key positions across the panel.</returns>
        private static Transform[] Keyholes(
            Transform door,
            int count,
            SalonPuzzleArt art,
            SalonEscape exit
        )
        {
            Transform[] slots = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                Vector3 position =
                    EscapeSetLayout.KeyDoorStart
                    + (Vector3.right * (EscapeSetLayout.KeySlotGap * i));
                slots[i] = DoorWorkshop.Lock(door, position, art, exit, i);
            }

            return slots;
        }
    }
}
