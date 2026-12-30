namespace Project.Editor
{
    using Project.Interface;
    using UnityEditor;
    using static Project.Editor.Constants.MonsterObservationMenuPaths;

    /// <summary>Runs a difficulty profile in the production room.</summary>
    internal static class MonsterObservationCommands
    {
        /// <summary>Runs observe peaceful in the editor.</summary>
        [MenuItem(Peaceful, false, PeacefulPriority)]
        private static void ObservePeaceful() => Observe(Difficulty.Peaceful);

        /// <summary>Runs observe easy in the editor.</summary>
        [MenuItem(Easy, false, EasyPriority)]
        private static void ObserveEasy() => Observe(Difficulty.Easy);

        /// <summary>Runs observe normal in the editor.</summary>
        [MenuItem(Normal, false, NormalPriority)]
        private static void ObserveNormal() => Observe(Difficulty.Normal);

        /// <summary>Runs observe hard in the editor.</summary>
        [MenuItem(Hard, false, HardPriority)]
        private static void ObserveHard() => Observe(Difficulty.Hard);

        /// <summary>Runs observe hardcore in the editor.</summary>
        [MenuItem(Hardcore, false, HardcorePriority)]
        private static void ObserveHardcore() => Observe(Difficulty.Hardcore);

        /// <summary>
        /// Loads the latest combined room for the scripted observer.
        /// </summary>
        /// <param name="difficulty">The difficulty profile to simulate.</param>
        private static void Observe(Difficulty difficulty)
        {
            if (DevelopmentScenePlayer.CanOpen())
            {
                string scene = GrimoireSceneInstaller.LatestScenePath();
                DesktopRoomInput.RequestObservation(difficulty);
                DevelopmentScenePlayer.Play(scene);
            }
        }
    }
}
