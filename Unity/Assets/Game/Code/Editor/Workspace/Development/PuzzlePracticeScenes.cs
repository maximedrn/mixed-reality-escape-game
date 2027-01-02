namespace Project.Editor
{
    using System;
    using System.IO;
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using Project.Editor.Constants;
    using Project.Interface;
    using Project.Puzzles;
    using Project.Spatial.Infrastructure;
    using UnityEditor;
    using UnityEditor.SceneManagement;
    using UnityEngine;
    using UnityEngine.Rendering;
    using UnityEngine.SceneManagement;
    using static Project.Editor.Constants.PuzzleRoomLayout;
    using static Project.Editor.SalonPuzzleArt;

    /// <summary>Builds one real mechanism in a small standalone room.</summary>
    internal static class PuzzlePracticeScenes
    {
        /// <summary>
        /// Saves an isolated test scene with the selected puzzle.
        /// </summary>
        /// <param name="kind">The requested mechanism.</param>
        /// <param name="quest">
        /// Whether to include the tracked Quest viewer.
        /// </param>
        /// <returns>The scene asset path.</returns>
        internal static string Generate(
            EscapePuzzleKind kind,
            bool quest = false
        )
        {
            string folder = quest
                ? QuestWorkshopLayout.SceneFolder
                : WorkspaceDevelopmentSettings.PuzzleScenes;
            string path = string.Format(SceneFormat, folder, kind);
            Project.Persistence.ConfigurationResources.RegisterSource();
            Scene scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene,
                NewSceneMode.Single
            );
            Transform root = new GameObject(
                nameof(PuzzlePracticeSession)
            ).transform;
            Transform room = Node(nameof(Scene), root, Vector3.zero);
            SalonPuzzleArt palette = new();
            MeshCollider floor = BuildRoom(room, palette, quest);
            RoomSoundInstaller.ConfigureFoley(root.gameObject, floor);
            Camera camera = Node(nameof(Camera), root, View)
                .gameObject.AddComponent<Camera>();
            camera.tag = Project
                .Interface
                .Constants
                .PreviewSceneNames
                .MainCamera;
            camera.transform.LookAt(Focus);
            EscapeMechanism puzzle = BuildPuzzle(
                room,
                palette,
                kind,
                quest,
                folder
            );
            PuzzlePracticeSession session =
                root.gameObject.AddComponent<PuzzlePracticeSession>();
            session.Configure(camera, room, puzzle);
            if (quest)
            {
                LightQuestFixture(room, puzzle.transform);
                QuestWorkshopRig rig = QuestWorkshopViewerBuilder.Create(
                    root,
                    camera,
                    Color.black
                );
                GrimoireProp master = AssetDatabase
                    .LoadAssetAtPath<GameObject>(
                        ArtAssetPathsConstants.GrimoirePrefab
                    )
                    .GetComponentInChildren<GrimoireProp>(true);
                GrimoireProp template = UnityEngine.Object.Instantiate(master);
                GrimoireSceneInstaller.CreateBookPage(
                    template,
                    root.GetComponentInChildren<OVRCameraRig>(true)
                );
                PuzzleFolio book = StationBookArt.Fit(
                    puzzle,
                    template,
                    room.GetComponentsInChildren<BoxCollider>()
                );
                UnityEngine.Object.DestroyImmediate(template.gameObject);
                GrimoirePaperArt.Apply(
                    book.GetComponentInChildren<GrimoireView>(true)
                );
                (LineRenderer left, LineRenderer right) = RoomHandLasers.Create(
                    root
                );
                PuzzlePracticePlacement placement = ConfigurePlacement(
                    room,
                    puzzle
                );
                session.BindQuest(rig, placement, book, left, right);
            }

            ArtAssetPaths.EnsureParent(path);
            if (!EditorSceneManager.SaveScene(scene, path))
            {
                throw new IOException(path);
            }

            return path;
        }

        /// <summary>Links movable props to their height reference.</summary>
        /// <param name="fixture">Root of the movable puzzle props.</param>
        /// <param name="puzzle">The authored mechanism and its clues.</param>
        /// <returns>The placement component for the Quest session.</returns>
        private static PuzzlePracticePlacement ConfigurePlacement(
            Transform fixture,
            EscapeMechanism puzzle
        )
        {
            ParametricFurniture bench = puzzle is AlchemyLab or TiltMaze
                ? fixture.GetComponentInChildren<ParametricFurniture>()
                : null;
            PuzzlePracticePlacement placement =
                fixture.gameObject.AddComponent<PuzzlePracticePlacement>();
            placement.Configure(
                puzzle.transform,
                bench ? bench.GetComponent<MeshFilter>() : null,
                puzzle.GetComponentInChildren<SpringChainMotion>()
            );
            return placement;
        }

        /// <summary>Launches the laboratory on the Quest.</summary>
        [MenuItem(LaboratoryMenu)]
        private static void Laboratory() =>
            QuestWorkshopBuild.LaunchPuzzle(EscapePuzzleKind.Alchemy);

        /// <summary>Launches the library on the Quest.</summary>
        [MenuItem(LibraryMenu)]
        private static void Library() =>
            QuestWorkshopBuild.LaunchPuzzle(EscapePuzzleKind.Cabinet);

        /// <summary>Launches the maze on the Quest.</summary>
        [MenuItem(MazeMenu)]
        private static void Maze() =>
            QuestWorkshopBuild.LaunchPuzzle(EscapePuzzleKind.Maze);

        /// <summary>Launches the chain and hatch on the Quest.</summary>
        [MenuItem(ChainMenu)]
        private static void Chain() =>
            QuestWorkshopBuild.LaunchPuzzle(EscapePuzzleKind.Counterweight);

        /// <summary>
        /// Creates the small lit room and its walkable floor.
        /// </summary>
        /// <param name="room">The root of the practice scene.</param>
        /// <param name="palette">The production materials.</param>
        /// <param name="dark">Use a black backdrop for the Quest.</param>
        /// <returns>The walkable collider used for movement and sound.</returns>
        internal static MeshCollider BuildRoom(
            Transform room,
            SalonPuzzleArt palette,
            bool dark
        )
        {
            Transform floor = GameObject
                .CreatePrimitive(PrimitiveType.Plane)
                .transform;
            floor.name = DesktopRoomInput.PracticeFloorName;
            floor.SetParent(room, false);
            floor.localScale = Vector3.one * FloorScale;
            MeshCollider floorCollider = floor.GetComponent<MeshCollider>();
            MeshRenderer floorSurface = floor.GetComponent<MeshRenderer>();
            floorSurface.sharedMaterial = palette.Oak;
            if (dark)
            {
                // Keep the collision floor outside the lighting of the bench.
                floorSurface.enabled = false;
                RenderSettings.skybox = null;
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = Color.black;
                RenderSettings.ambientIntensity = 0f;
                RenderSettings.reflectionIntensity = 0f;
                RenderSettings.fog = false;
                return floorCollider;
            }

            Vector3 back = Vector3.forward * (Wall.x * UnitConstants.Half);
            back.y = Wall.y * UnitConstants.Half;
            Shape(room, PrimitiveType.Cube, back, Wall, palette.Ink, true);
            Quaternion across = Quaternion.FromToRotation(
                Vector3.forward,
                Vector3.right
            );
            Vector3 width = across * (Vector3.forward * back.z);
            width.y = back.y;
            Shape(
                room,
                PrimitiveType.Cube,
                width,
                Wall,
                palette.Ink,
                true
            ).localRotation = across;
            width.x = -width.x;
            Shape(
                room,
                PrimitiveType.Cube,
                width,
                Wall,
                palette.Ink,
                true
            ).localRotation = across;
            Light light = Node(nameof(Light), room, PointLight)
                .gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.intensity = LightIntensity;
            light.range = LightRange;
            return floorCollider;
        }

        /// <summary>Keeps the candlelit fixture readable from the viewer.</summary>
        /// <param name="fixture">Root that follows the player's heading.</param>
        /// <param name="station">Target of the warm spotlight.</param>
        /// <returns>The shared fill light.</returns>
        internal static Light LightQuestFixture(
            Transform fixture,
            Transform station
        )
        {
            Light light = Node(nameof(Light), fixture, QuestLampPosition)
                .gameObject.AddComponent<Light>();
            light.type = LightType.Spot;
            light.lightmapBakeType = LightmapBakeType.Realtime;
            light.shadows = LightShadows.None;
            light.color = QuestLampColor;
            light.intensity = QuestLampIntensity;
            light.range = QuestLampRange;
            light.spotAngle = QuestLampAngle;
            light.transform.LookAt(station.position);
            return light;
        }

        /// <summary>
        /// Fits a real mechanism to the necessary test supports.
        /// </summary>
        /// <param name="room">The root of the practice scene.</param>
        /// <param name="palette">The production materials.</param>
        /// <param name="kind">The selected mechanism.</param>
        /// <param name="quest">
        /// Whether the viewer starts at the room origin.
        /// </param>
        /// <param name="geometryFolder">Folder for fitted meshes.</param>
        /// <returns>The playable puzzle instance.</returns>
        private static EscapeMechanism BuildPuzzle(
            Transform room,
            SalonPuzzleArt palette,
            EscapePuzzleKind kind,
            bool quest,
            string geometryFolder
        )
        {
            EscapeFixtureBuilder builder = new(palette);
            Vector3 at = quest
                ? Vector3.forward * QuestWorkshopLayout.QuestStationDepth
                : Vector3.zero;
            Transform station = Node(kind.ToString(), room, at);
            switch (kind)
            {
                case EscapePuzzleKind.Alchemy:
                    PlaceTable(
                        room,
                        station,
                        palette,
                        LaboratorySize,
                        kind,
                        quest
                    );
                    return builder.BuildLab(station, LaboratorySize);
                case EscapePuzzleKind.Cabinet:
                    return PlaceBookcase(station, builder, geometryFolder);
                case EscapePuzzleKind.Maze:
                    Vector2 mazeTop = new(Table.x, Table.z);
                    PlaceTable(room, station, palette, mazeTop, kind, quest);
                    if (quest)
                    {
                        AlchemyWorkshopArt.Candle(
                            station,
                            QuestWorkshopLayout.MazeCandle
                        );
                    }

                    return builder.BuildMaze(station);
                case EscapePuzzleKind.Counterweight:
                    if (quest)
                    {
                        foreach (
                            Vector3 candle in QuestWorkshopLayout.ChainCandles
                        )
                        {
                            AlchemyWorkshopArt.Candle(station, candle);
                        }
                    }

                    return builder.BuildCounterweight(station, ChainStops);
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        /// <summary>Fits the Salon bookcase to the practice floor.</summary>
        /// <param name="station">Origin at the front of the bookcase.</param>
        /// <param name="builder">The production fixture builder.</param>
        /// <param name="geometryFolder">Folder for the fitted mesh.</param>
        /// <returns>The playable cabinet assembled on its own boards.</returns>
        private static BookCabinet PlaceBookcase(
            Transform station,
            EscapeFixtureBuilder builder,
            string geometryFolder
        )
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                ArtAssetPaths.FurniturePrefab(
                    ArtAssetPathsConstants.TallBookcase
                )
            );
            GameObject shell =
                PrefabUtility.InstantiatePrefab(prefab, station) as GameObject;
            shell
                .GetComponent<ParametricFurniture>()
                .Resize(Case, exactBounds: true);
            Bounds bounds = shell.GetComponent<MeshFilter>().sharedMesh.bounds;
            station.localPosition += Vector3.up * bounds.extents.y;
            shell.transform.SetLocalPositionAndRotation(
                -new Vector3(bounds.center.x, bounds.center.y, bounds.min.z),
                Quaternion.identity
            );
            BoxCollider envelope = shell.AddComponent<BoxCollider>();
            envelope.center = bounds.center;
            envelope.size = bounds.size;
            float[] boards = BookcaseShelves.Read(
                envelope,
                new Pose(station.position, station.rotation)
            );
            if (boards.Length == 0)
            {
                throw new InvalidOperationException(
                    GameConfiguration.Text(TextId.Puzzle_InstallFailed)
                );
            }

            return builder.BuildCabinet(
                station,
                envelope,
                boards,
                geometryFolder
            );
        }

        /// <summary>Supports a test station on a fitted workbench.</summary>
        /// <param name="room">Root of the room geometry.</param>
        /// <param name="station">The tabletop coordinates.</param>
        /// <param name="palette">Desktop table material.</param>
        /// <param name="topSize">Width and depth of the tabletop.</param>
        /// <param name="kind">Identity of the generated workbench mesh.</param>
        /// <param name="quest">Whether to use the production furniture.</param>
        private static void PlaceTable(
            Transform room,
            Transform station,
            SalonPuzzleArt palette,
            Vector2 topSize,
            EscapePuzzleKind kind,
            bool quest
        )
        {
            float height = TableHeight;
            station.localPosition += Vector3.up * height;
            if (quest)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    ArtAssetPaths.FurniturePrefab(QuestWorkshopLayout.Workbench)
                );
                GameObject table =
                    PrefabUtility.InstantiatePrefab(prefab, room) as GameObject;
                Vector3 size = new(topSize.x, height, topSize.y);
                table.GetComponent<ParametricFurniture>().Resize(size);
                MeshFilter filter = table.GetComponent<MeshFilter>();
                Mesh mesh = filter.sharedMesh;
                Bounds bounds = mesh.bounds;
                table.transform.localPosition =
                    station.localPosition
                    - new Vector3(
                        bounds.center.x,
                        bounds.max.y,
                        bounds.center.z
                    );

                // The furniture component owns its generated mesh.
                filter.sharedMesh = FixedRoomRenderBudget.StoreMesh(
                    UnityEngine.Object.Instantiate(mesh),
                    kind.ToString(),
                    QuestWorkshopLayout.TableMesh
                );
                BoxCollider collider = table.AddComponent<BoxCollider>();
                collider.size = new Vector3(topSize.x, Table.y, topSize.y);
                collider.center =
                    new Vector3(bounds.center.x, bounds.max.y, bounds.center.z)
                    - (Vector3.up * Table.y * UnitConstants.Half);
                return;
            }

            Vector3 top = new(topSize.x, Table.y, topSize.y);
            Vector3 at =
                station.localPosition
                - (Vector3.up * top.y * UnitConstants.Half);
            Shape(room, PrimitiveType.Cube, at, top, palette.Oak, true);
        }
    }
}
