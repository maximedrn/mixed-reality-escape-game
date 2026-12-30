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

        /// <summary>
        /// Builds and launches one workshop entry on the Quest.
        /// </summary>
        /// <param name="index">The scene index in the workshop APK.</param>
        /// <returns>The preview delivery operation.</returns>
        internal static Task LaunchWorkshop(int index) =>
            RunDelivery(
                async (bridge, serial) =>
                {
                    QuestWorkshopBuild.EnsureBuild();
                    await bridge.LaunchWorkshop(
                        serial,
                        QuestWorkshopLayout.Apk,
                        index
                    );
                },
                save: true
            );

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
        /// Chooses the build or relaunch mode for the main app.
        /// </summary>
        /// <param name="benchmark">Capture mode, or null to relaunch.</param>
        /// <returns>The game delivery operation.</returns>
        private static Task Deliver(bool? benchmark) =>
            RunDelivery(
                async (bridge, serial) =>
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
                },
                save: benchmark.HasValue
            );

        /// <summary>Runs a single USB delivery at a time.</summary>
        /// <param name="deliver">The build and device operation.</param>
        /// <param name="save">Whether the operation will change scenes.</param>
        /// <returns>The asynchronous delivery.</returns>
        private static async Task RunDelivery(
            Func<QuestDeviceBridge, string, Task> deliver,
            bool save
        )
        {
            if (_running || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            if (
                save
                && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()
            )
            {
                return;
            }

            _running = true;
            try
            {
                QuestDeviceBridge bridge = new();
                string serial = await bridge.FindQuest();
                await deliver(bridge, serial);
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
