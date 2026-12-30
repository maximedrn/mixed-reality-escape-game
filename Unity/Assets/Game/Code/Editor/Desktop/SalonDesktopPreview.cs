namespace Project.Editor
{
    using Project.Interface;
    using UnityEditor;
    using UnityEditor.SceneManagement;
    using static Project.Editor.Constants.SalonDesktopConstants;

    /// <summary>
    /// Launches the aligned Salon with PC controls in Play mode.
    /// </summary>
    [InitializeOnLoad]
    public static class SalonDesktopPreview
    {
        /// <summary>
        /// Initializes static members of the <see cref="SalonDesktopPreview"/>
        /// class.
        /// </summary>
        static SalonDesktopPreview() =>
            EditorApplication.playModeStateChanged += ClearUnusedLaunch;

        /// <summary>
        /// Opens the latest calibrated Salon and enters Play mode.
        /// </summary>
        public static void Play() => PlayRoom(false);

        /// <summary>Replays the calibrated Salon from the PC.</summary>
        [MenuItem(Constants.WorkspaceMenuPaths.ComputerBenchmark)]
        public static void Benchmark() => PlayRoom(true);

        /// <summary>Opens the room with the selected desktop input.</summary>
        /// <param name="benchmark">Whether to use the automated route.</param>
        private static void PlayRoom(bool benchmark)
        {
            if (
                EditorApplication.isPlayingOrWillChangePlaymode
                || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()
            )
            {
                return;
            }

            EditorSceneManager.OpenScene(
                GrimoireSceneInstaller.LatestScenePath()
            );
            EditorApplication.ExecuteMenuItem(GameWindow);
            if (benchmark)
            {
                DesktopRoomInput.RequestBenchmark();
            }
            else
            {
                DesktopRoomInput.RequestLaunch();
            }

            EditorApplication.EnterPlaymode();
        }

        /// <summary>
        /// Discards a pending launch if Play mode was cancelled.
        /// </summary>
        /// <param name="state">
        /// The editor's current play mode transition.
        /// </param>
        private static void ClearUnusedLaunch(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                DesktopRoomInput.ClearLaunch();
            }
        }
    }
}
