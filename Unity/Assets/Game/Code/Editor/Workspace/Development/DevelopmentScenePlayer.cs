namespace Project.Editor
{
    using Project.Editor.Constants;
    using UnityEditor;
    using UnityEditor.SceneManagement;

    /// <summary>
    /// Shares the scene transition for Unity development tools.
    /// </summary>
    internal static class DevelopmentScenePlayer
    {
        /// <summary>Checks that the current scene can be left safely.</summary>
        /// <returns>Whether a new preview may open.</returns>
        internal static bool CanOpen() =>
            !EditorApplication.isPlayingOrWillChangePlaymode
            && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

        /// <summary>Opens a preview and focuses the game view.</summary>
        /// <param name="path">Path of the test scene.</param>
        internal static void Play(string path)
        {
            EditorSceneManager.OpenScene(path);
            EditorApplication.ExecuteMenuItem(
                WorkspaceDevelopmentSettings.GameWindow
            );
            EditorApplication.EnterPlaymode();
        }
    }
}
