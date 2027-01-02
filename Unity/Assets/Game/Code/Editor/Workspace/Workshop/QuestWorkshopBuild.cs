namespace Project.Editor
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using Project.Core.Constants;
    using Project.Editor.Constants;
    using Project.Persistence;
    using Project.Puzzles;
    using UnityEditor;
    using UnityEditor.SceneManagement;

    /// <summary>
    /// Packages the inspection bay and real puzzles for Quest.
    /// </summary>
    public static class QuestWorkshopBuild
    {
        private static readonly EscapePuzzleKind[] _puzzles =
        {
            EscapePuzzleKind.Alchemy,
            EscapePuzzleKind.Cabinet,
            EscapePuzzleKind.Maze,
            EscapePuzzleKind.Counterweight,
        };

        /// <summary>Gets the current editor asset revision.</summary>
        private static string ArtifactVersion =>
            AssetDatabase.GlobalArtifactDependencyVersion.ToString(
                CultureInfo.InvariantCulture
            );

        /// <summary>Builds the standalone asset gallery APK.</summary>
        public static void Build() =>
            BuildEntry(
                QuestWorkshopLayout.AssetsName,
                AssetGallerySceneBuilder.Generate
            );

        /// <summary>Builds a player that opens directly on its workshop.</summary>
        /// <param name="name">Name of the selected workshop.</param>
        /// <param name="generate">Builder for that workshop scene.</param>
        private static void BuildEntry(string name, Func<string> generate)
        {
            string[] scenes = GenerateScenes(() => new[] { generate() });
            RoomAppearanceScene.BuildQuestScene(
                scenes[0],
                Apk(name),
                Package(name),
                GameProduct.Name + QuestWorkshopLayout.SceneSeparator + name
            );
            SessionState.SetString(
                QuestWorkshopLayout.BuiltVersion + name,
                ArtifactVersion
            );
        }

        /// <summary>Rebuilds the authored workshop scenes.</summary>
        /// <returns>Paths to the generated scene assets.</returns>
        public static string[] Generate() =>
            GenerateScenes(() =>
            {
                List<string> scenes = new()
                {
                    AssetGallerySceneBuilder.Generate(),
                };
                scenes.AddRange(
                    _puzzles.Select(kind =>
                        PuzzlePracticeScenes.Generate(kind, quest: true)
                    )
                );
                scenes.Add(MenuWorkshopSceneBuilder.Generate());
                return scenes.ToArray();
            });

        /// <summary>Runs a scene generator and restores the editor scene.</summary>
        /// <param name="generate">Generator for the requested scenes.</param>
        /// <returns>Paths to the generated scene assets.</returns>
        private static string[] GenerateScenes(Func<string[]> generate)
        {
            SceneSetup[] setup = EditorSceneManager.GetSceneManagerSetup();
            ConfigurationResources.RegisterSource();
            Directory.CreateDirectory(QuestWorkshopLayout.SceneFolder);
            AssetDatabase.Refresh();
            try
            {
                return generate();
            }
            finally
            {
                if (
                    setup.Length > 0
                    && setup.All(s => !string.IsNullOrEmpty(s.path))
                )
                {
                    EditorSceneManager.RestoreSceneManagerSetup(setup);
                }
            }
        }

        /// <summary>Builds again when editor assets have changed.</summary>
        /// <param name="name">Name of the requested workshop.</param>
        /// <param name="generate">Builder for that workshop scene.</param>
        /// <returns>The APK path and its Android application ID.</returns>
        internal static (string Apk, string Package) EnsureBuild(
            string name,
            Func<string> generate
        )
        {
            AssetDatabase.Refresh();
            string apk = Apk(name);
            if (
                !File.Exists(apk)
                || SessionState.GetString(
                    QuestWorkshopLayout.BuiltVersion + name,
                    string.Empty
                ) != ArtifactVersion
            )
            {
                BuildEntry(name, generate);
            }

            return (apk, Package(name));
        }

        /// <summary>Gets the artifact path of a named workshop.</summary>
        /// <param name="name">Name shown after the game title.</param>
        /// <returns>A Windows-compatible relative APK path.</returns>
        private static string Apk(string name) =>
            QuestWorkshopLayout.ApkPrefix
            + QuestWorkshopLayout.SceneSeparator
            + name
            + QuestWorkshopLayout.ApkExtension;

        /// <summary>Gets the install identity of a named workshop.</summary>
        /// <param name="name">Name shown after the game title.</param>
        /// <returns>An Android ID independent of the other workshops.</returns>
        private static string Package(string name) =>
            QuestWorkshopLayout.PackagePrefix
            + name.Replace(' ', '_').ToLowerInvariant();

        /// <summary>
        /// Builds and launches one puzzle selected from Unity.
        /// </summary>
        /// <param name="kind">The requested real escape mechanism.</param>
        internal static void LaunchPuzzle(EscapePuzzleKind kind) =>
            _ = QuestGameCommands.LaunchWorkshop(
                kind switch
                {
                    EscapePuzzleKind.Alchemy => PuzzleRoomLayout.LaboratoryName,
                    EscapePuzzleKind.Cabinet => PuzzleRoomLayout.LibraryName,
                    EscapePuzzleKind.Maze => PuzzleRoomLayout.MazeName,
                    EscapePuzzleKind.Counterweight =>
                        PuzzleRoomLayout.ChainName,
                    _ => throw new ArgumentOutOfRangeException(nameof(kind)),
                },
                () => PuzzlePracticeScenes.Generate(kind, quest: true)
            );

        /// <summary>
        /// Opens the asset catalog on the authorized headset.
        /// </summary>
        [MenuItem(WorkspaceMenuPaths.AssetWorkshop)]
        private static void LaunchGallery() =>
            _ = QuestGameCommands.LaunchWorkshop(
                QuestWorkshopLayout.AssetsName,
                AssetGallerySceneBuilder.Generate
            );

        /// <summary>Opens the grimoire in the menu preview.</summary>
        [MenuItem(WorkspaceMenuPaths.ViewMenus)]
        private static void LaunchMenus() =>
            _ = QuestGameCommands.LaunchWorkshop(
                QuestWorkshopLayout.MenusName,
                MenuWorkshopSceneBuilder.Generate
            );
    }
}
