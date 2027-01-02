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
        /// <param name="name">Name of the selected workshop.</param>
        /// <param name="generate">Builder for that workshop scene.</param>
        /// <returns>The preview delivery operation.</returns>
        internal static Task LaunchWorkshop(
            string name,
            Func<string> generate
        ) =>
            RunDelivery(
                async (bridge, serial) =>
                {
                    (string apk, string package) =
                        QuestWorkshopBuild.EnsureBuild(name, generate);
                    await bridge.LaunchWorkshop(serial, apk, package);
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
        internal static async Task RunDelivery(
            Func<QuestDeviceBridge, string, Task> deliver,
            bool save,
            TextId finished = TextId.Workspace_QuestStarted
        )
        {
            if (_running)
            {
                Notify(TextId.Workspace_QuestBusy);
                return;
            }

            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Notify(TextId.Workspace_QuestStopPlay);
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
            int progress = Progress.Start(
                GameConfiguration.Text(TextId.Workspace_QuestStarting)
            );
            try
            {
                Notify(TextId.Workspace_QuestStarting);
                QuestDeviceBridge bridge = new();
                string serial = await bridge.FindQuest();
                if (await DeliverFromEditor(() => deliver(bridge, serial)))
                {
                    Progress.Finish(progress, Progress.Status.Succeeded);
                    Notify(finished);
                }
                else
                {
                    Progress.Finish(progress, Progress.Status.Canceled);
                    Notify(TextId.Workspace_QuestStopPlay);
                }
            }
            catch (OperationCanceledException)
            {
                Progress.Finish(progress, Progress.Status.Canceled);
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
                Progress.Finish(progress, Progress.Status.Failed);
                string message = GameConfiguration.Format(
                    TextId.Workspace_QuestDeliveryFailed,
                    exception.Message
                );
                Debug.LogError(message);
                EditorWindow.focusedWindow?.ShowNotification(
                    new GUIContent(
                        GameConfiguration.Text(TextId.Workspace_QuestSeeConsole)
                    )
                );
            }
            finally
            {
                _running = false;
            }
        }

        /// <summary>Shows launch feedback in the editor and Console.</summary>
        /// <param name="id">Localized state of the operation.</param>
        private static void Notify(TextId id)
        {
            string message = GameConfiguration.Text(id);
            Debug.Log(message);
            EditorWindow.focusedWindow?.ShowNotification(
                new GUIContent(message)
            );
        }

        /// <summary>Starts the build from an editor callback.</summary>
        /// <param name="deliver">The build and install operation.</param>
        /// <returns>Whether the device operation completed.</returns>
        private static Task<bool> DeliverFromEditor(Func<Task> deliver)
        {
            TaskCompletionSource<Task<bool>> completion = new(
                TaskCreationOptions.RunContinuationsAsynchronously
            );

            // ADB resumes inside Unity's player loop, where building fails.
            EditorApplication.update += StartDelivery;
            return completion.Task.Unwrap();

            void StartDelivery()
            {
                if (EditorApplication.isCompiling)
                {
                    return;
                }

                EditorApplication.update -= StartDelivery;
                completion.SetResult(Run());
            }

            async Task<bool> Run()
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    return false;
                }

                await deliver();
                return true;
            }
        }
    }
}
