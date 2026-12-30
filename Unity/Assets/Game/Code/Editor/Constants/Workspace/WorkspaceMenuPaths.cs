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
        internal const string BuildGame = Game + "Build and Start APK";

        /// <summary>Installs and launches the latest recorded build.</summary>
        internal const string RelaunchQuest =
            Game + "Relaunch Last APK on Meta Quest";

        /// <summary>Builds and launches the headset capture.</summary>
        internal const string QuestBenchmark =
            Game + "Start Benchmark on Meta Quest";

        /// <summary>Launches the automated desktop route.</summary>
        internal const string ComputerBenchmark =
            Game + "Start Benchmark on Computer";

        /// <summary>Imports the captured Meta room.</summary>
        internal const string ImportMruk = Game + "Import MRUK Room";

        /// <summary>Validates and registers an iOS room capture.</summary>
        internal const string ImportScanSpace = Game + "Import ScanSpace Room";

        /// <summary>Opens the fit and combination tool.</summary>
        internal const string CombineRooms =
            Game + "Combine MRUK and ScanSpace Rooms";

        /// <summary>Menu prefix for animation scenes.</summary>
        internal const string Animations =
            Development + "Previsualize Animation/";

        /// <summary>Opens the Quest asset inspection room.</summary>
        internal const string AssetWorkshop =
            Development + "Visualize Assets on Meta Quest";

        /// <summary>Menu prefix for mechanical test rooms.</summary>
        internal const string Puzzles = Development + "Play Puzzle/";

        /// <summary>Menu prefix for controlled monster sessions.</summary>
        internal const string Monster = Development + "Observe Monster/";
    }
}
