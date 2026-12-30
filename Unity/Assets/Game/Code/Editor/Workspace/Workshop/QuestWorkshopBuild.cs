namespace Project.Editor
{
    using System;
    using System.Globalization;
    using System.IO;
    using System.Linq;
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

        /// <summary>
        /// Builds the workshop APK with the gallery as its entry.
        /// </summary>
        public static void Build()
        {
            string[] scenes = Generate();
            RoomAppearanceScene.BuildQuestScenes(
                scenes,
                QuestWorkshopLayout.Apk,
                QuestWorkshopLayout.Package,
                QuestWorkshopLayout.Product
            );
            SessionState.SetString(
                QuestWorkshopLayout.BuiltVersion,
                ArtifactVersion
            );
        }

        /// <summary>Rebuilds the authored workshop scenes.</summary>
        /// <returns>Scene paths in Android launch order.</returns>
        public static string[] Generate()
        {
            SceneSetup[] setup = EditorSceneManager.GetSceneManagerSetup();
            ConfigurationResources.RegisterSource();
            Directory.CreateDirectory(QuestWorkshopLayout.SceneFolder);
            AssetDatabase.Refresh();
            try
            {
                string gallery = AssetGallerySceneBuilder.Generate();
                return new[] { gallery }
                    .Concat(
                        _puzzles.Select(kind =>
                            PuzzlePracticeScenes.Generate(kind, quest: true)
                        )
                    )
                    .ToArray();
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
        internal static void EnsureBuild()
        {
            AssetDatabase.Refresh();
            if (
                !File.Exists(QuestWorkshopLayout.Apk)
                || SessionState.GetString(
                    QuestWorkshopLayout.BuiltVersion,
                    string.Empty
                ) != ArtifactVersion
            )
            {
                Build();
            }
        }

        /// <summary>
        /// Builds and launches one puzzle selected from Unity.
        /// </summary>
        /// <param name="kind">The requested real escape mechanism.</param>
        internal static void LaunchPuzzle(EscapePuzzleKind kind) =>
            _ = QuestGameCommands.LaunchWorkshop(
                Array.IndexOf(_puzzles, kind) + 1
            );

        /// <summary>
        /// Opens the asset catalog on the authorized headset.
        /// </summary>
        [MenuItem(WorkspaceMenuPaths.AssetWorkshop)]
        private static void LaunchGallery() =>
            _ = QuestGameCommands.LaunchWorkshop(0);
    }
}
