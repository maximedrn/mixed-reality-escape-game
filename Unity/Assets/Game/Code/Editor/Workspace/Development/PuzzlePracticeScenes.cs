namespace Project.Editor
{
    using System;
    using System.IO;
    using Project.Core.Constants;
    using Project.Editor.Constants;
    using Project.Interface;
    using Project.Puzzles;
    using UnityEditor;
    using UnityEditor.SceneManagement;
    using UnityEngine;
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
        /// <returns>The scene asset path.</returns>
        internal static string Generate(EscapePuzzleKind kind)
        {
            string path = string.Format(
                SceneFormat,
                WorkspaceDevelopmentSettings.PuzzleScenes,
                kind
            );
            Project.Persistence.ConfigurationResources.RegisterSource();
            Scene scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene,
                NewSceneMode.Single
            );
            Transform room = new GameObject(
                nameof(PuzzlePracticeSession)
            ).transform;
            SalonPuzzleArt palette = new();
            BuildRoom(room, palette);
            Camera camera = Node(nameof(Camera), room, View)
                .gameObject.AddComponent<Camera>();
            camera.tag = Project
                .Interface
                .Constants
                .PreviewSceneNames
                .MainCamera;
            camera.transform.LookAt(Focus);
            EscapeMechanism puzzle = BuildPuzzle(room, palette, kind);
            room.gameObject.AddComponent<PuzzlePracticeSession>()
                .Configure(camera, room, puzzle);
            ArtAssetPaths.EnsureParent(path);
            if (!EditorSceneManager.SaveScene(scene, path))
            {
                throw new IOException(path);
            }

            return path;
        }

        /// <summary>Runs laboratory in the editor.</summary>
        [MenuItem(LaboratoryMenu)]
        private static void Laboratory() => Play(EscapePuzzleKind.Alchemy);

        /// <summary>Runs library in the editor.</summary>
        [MenuItem(LibraryMenu)]
        private static void Library() => Play(EscapePuzzleKind.Cabinet);

        /// <summary>Runs maze in the editor.</summary>
        [MenuItem(MazeMenu)]
        private static void Maze() => Play(EscapePuzzleKind.Maze);

        /// <summary>Runs chain in the editor.</summary>
        [MenuItem(ChainMenu)]
        private static void Chain() => Play(EscapePuzzleKind.Counterweight);

        /// <summary>Opens a practice scene for the requested puzzle.</summary>
        /// <param name="kind">The production puzzle to rebuild.</param>
        private static void Play(EscapePuzzleKind kind)
        {
            if (DevelopmentScenePlayer.CanOpen())
            {
                DevelopmentScenePlayer.Play(Generate(kind));
            }
        }

        /// <summary>
        /// Creates the small lit room and its walkable floor.
        /// </summary>
        /// <param name="room">The root of the practice scene.</param>
        /// <param name="palette">The production materials.</param>
        private static void BuildRoom(Transform room, SalonPuzzleArt palette)
        {
            Transform floor = GameObject
                .CreatePrimitive(PrimitiveType.Plane)
                .transform;
            floor.name = DesktopRoomInput.PracticeFloorName;
            floor.SetParent(room, false);
            floor.localScale = Vector3.one * FloorScale;
            floor.GetComponent<MeshRenderer>().sharedMaterial = palette.Oak;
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
        }

        /// <summary>
        /// Fits a real mechanism to the necessary test supports.
        /// </summary>
        /// <param name="room">The root of the practice scene.</param>
        /// <param name="palette">The production materials.</param>
        /// <param name="kind">The selected mechanism.</param>
        /// <returns>The playable puzzle instance.</returns>
        private static EscapeMechanism BuildPuzzle(
            Transform room,
            SalonPuzzleArt palette,
            EscapePuzzleKind kind
        )
        {
            EscapeFixtureBuilder builder = new(palette);
            Transform station = Node(kind.ToString(), room, Vector3.zero);
            switch (kind)
            {
                case EscapePuzzleKind.Alchemy:
                    return builder.BuildLab(station, LaboratorySize);
                case EscapePuzzleKind.Cabinet:
                    BoxCollider cabinet = Shape(
                            station,
                            PrimitiveType.Cube,
                            CaseOffset,
                            Case,
                            palette.Oak,
                            true
                        )
                        .GetComponent<BoxCollider>();
                    cabinet.transform.localScale = Vector3.one;
                    cabinet.size = Case;
                    cabinet.GetComponent<MeshRenderer>().enabled = false;
                    return builder.BuildCabinet(station, cabinet, ShelfHeights);
                case EscapePuzzleKind.Maze:
                    Vector3 surface = Vector3.up * TableHeight;
                    Shape(
                        room,
                        PrimitiveType.Cube,
                        surface - (Vector3.up * Table.y * UnitConstants.Half),
                        Table,
                        palette.Oak,
                        true
                    );
                    station.localPosition = surface;
                    return builder.BuildMaze(station);
                case EscapePuzzleKind.Counterweight:
                    return builder.BuildCounterweight(station, ChainStops);
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }
    }
}
