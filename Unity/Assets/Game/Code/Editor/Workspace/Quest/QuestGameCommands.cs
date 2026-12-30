namespace Project.Editor
{
    using System;
    using System.ComponentModel;
    using System.IO;
    using System.Threading.Tasks;
    using Project.Core.Configuration;
    using Project.Editor.Constants;
    using UnityEditor;
    using UnityEditor.SceneManagement;
    using UnityEngine;

    /// <summary>Build and deliver the game to an authorized headset.</summary>
    internal static class QuestGameCommands
    {
        private static bool _running;

        /// <summary>Builds and launches the production player.</summary>
        [MenuItem(WorkspaceMenuPaths.BuildGame)]
        private static void Game() => _ = Deliver(false);

        /// <summary>Builds and launches the instrumented player.</summary>
        [MenuItem(WorkspaceMenuPaths.QuestBenchmark)]
        private static void Benchmark() => _ = Deliver(true);

        /// <summary>Installs and launches the latest available APK.</summary>
        [MenuItem(WorkspaceMenuPaths.RelaunchQuest)]
        private static void Relaunch() => _ = Deliver(null);

        /// <summary>
        /// Runs a single delivery while preserving user scene edits.
        /// </summary>
        /// <param name="benchmark">
        /// Whether to build the benchmark, or null to reuse the latest APK.
        /// </param>
        /// <returns>The asynchronous build and USB delivery.</returns>
        private static async Task Deliver(bool? benchmark)
        {
            if (_running || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            if (
                benchmark.HasValue
                && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()
            )
            {
                return;
            }

            _running = true;
            try
            {
                (string apk, bool capture) = benchmark switch
                {
                    true => (QuestBenchmarkBuild.Apk, true),
                    false => (RoomDecorationConstants.PlaytestApk, false),
                    null => QuestApkSelection.Latest(
                        RoomDecorationConstants.PlaytestApk,
                        QuestBenchmarkBuild.Apk
                    ),
                };
                QuestDeviceBridge bridge = new();
                string serial = await bridge.FindQuest();
                switch (benchmark)
                {
                    case true:
                        RoomDecorationInstaller.BuildBenchmark();
                        break;
                    case false:
                        RoomDecorationInstaller.BuildPlaytest();
                        break;
                }

                await bridge.InstallAndStart(serial, apk, capture);
                Debug.Log(
                    GameConfiguration.Text(TextId.Workspace_QuestStarted)
                );
            }
            catch (Exception exception)
                when (exception
                        is InvalidOperationException
                            or IOException
                            or UnauthorizedAccessException
                            or TimeoutException
                            or Win32Exception
                            or UnityEditor.Build.BuildFailedException
                )
            {
                Debug.LogError(
                    GameConfiguration.Format(
                        TextId.Workspace_QuestDeliveryFailed,
                        exception.Message
                    )
                );
            }
            finally
            {
                _running = false;
            }
        }
    }
}
