namespace Project.Editor.Constants
{
    /// <summary>Identifiers for temporary editor previews.</summary>
    internal static class WorkspaceDevelopmentSettings
    {
        /// <summary>The selected source file for the next combine.</summary>
        internal const string ScanInput = "Tohannic.ScanSpaceSource";

        /// <summary>
        /// Private Unity folder for validated ScanSpace exports.
        /// </summary>
        internal const string ScanImports =
            "Assets/_LocalRoomPreview/Imports/ScanSpace";

        /// <summary>Basename of the capture in its own folder.</summary>
        internal const string ScanCapture = "ScanSpace.json";

        /// <summary>Folder for the four generated rehearsal scenes.</summary>
        internal const string PuzzleScenes =
            "Assets/Game/Content/Scenes/Tests/Puzzles";

        /// <summary>Focuses Unity's game view during playback.</summary>
        internal const string GameWindow = "Window/General/Game";
    }
}
