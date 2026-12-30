namespace Project.Editor
{
    using System.IO;
    using Project.Core.Configuration;

    /// <summary>
    /// Selects from the workspace's known Quest build outputs.
    /// </summary>
    internal static class QuestApkSelection
    {
        /// <summary>Finds the latest completed APK on disk.</summary>
        /// <param name="game">The production APK path.</param>
        /// <param name="benchmark">The benchmark APK path.</param>
        /// <returns>
        /// The APK path and whether to enable performance capture.
        /// </returns>
        internal static (string Path, bool Benchmark) Latest(
            string game,
            string benchmark
        )
        {
            bool gameExists = File.Exists(game);
            bool benchmarkExists = File.Exists(benchmark);
            if (!gameExists && !benchmarkExists)
            {
                throw new FileNotFoundException(
                    GameConfiguration.Text(TextId.Workspace_NoQuestApk)
                );
            }

            bool capture =
                benchmarkExists
                && (
                    !gameExists
                    || File.GetLastWriteTimeUtc(benchmark)
                        > File.GetLastWriteTimeUtc(game)
                );
            return capture ? (benchmark, true) : (game, false);
        }
    }
}
