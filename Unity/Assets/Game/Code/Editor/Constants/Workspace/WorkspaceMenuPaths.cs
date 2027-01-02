namespace Project.Editor.Constants
{
    /// <summary>Stable paths in the project's Unity menu.</summary>
    internal static class WorkspaceMenuPaths
    {
        /// <summary>The product menu.</summary>
        internal const string Root = "Tohannic: No Way Out/";

        /// <summary>Commands for playing and authoring rooms.</summary>
        internal const string Game = Root + "Game/";

        /// <summary>Commands for isolated development previews.</summary>
        internal const string Development = Root + "Development/";

        /// <summary>Builds and launches the player on the headset.</summary>
        internal const string BuildGame =
            Game + "Build and Start APK on Meta Quest";

        /// <summary>Installs and launches the latest recorded build.</summary>
        internal const string RelaunchQuest =
            Game + "Relaunch Last APK on Meta Quest";

        /// <summary>Builds and launches the headset capture.</summary>
        internal const string QuestBenchmark =
            Game + "Start Benchmark on Meta Quest";

        /// <summary>Launches the automated desktop route.</summary>
        internal const string ComputerBenchmark =
            Game + "Start Benchmark on Computer";

        /// <summary>Shows the Quest captures and exports a selected pair.</summary>
        internal const string ExportMruk =
            Game + "Export MRUK Room from Meta Quest";

        /// <summary>Launches Meta's room scanning flow.</summary>
        internal const string ScanMruk =
            Game + "Scan Room with MRUK on Meta Quest";

        /// <summary>Builds a playable room from two matching surveys.</summary>
        internal const string CreateGameRoom = Game + "Create Game Room";

        /// <summary>Menu prefix for animation scenes.</summary>
        internal const string Animations =
            Development + "Previsualize Animation in Unity/";

        /// <summary>Opens the Quest asset inspection room.</summary>
        internal const string AssetWorkshop =
            Development + "View Assets on Meta Quest";

        /// <summary>Opens the grimoire menu preview on the Quest.</summary>
        internal const string ViewMenus =
            Development + "View the Menus on Meta Quest";

        /// <summary>Menu prefix for mechanical test rooms.</summary>
        internal const string Puzzles =
            Development + "Play Puzzle on Meta Quest/";

        /// <summary>Menu prefix for controlled monster sessions.</summary>
        internal const string Monster =
            Development + "Observe Monster in Unity/";
    }
}
