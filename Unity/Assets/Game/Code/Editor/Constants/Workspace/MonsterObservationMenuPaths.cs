namespace Project.Editor.Constants
{
    /// <summary>
    /// Difficulty selections exposed by the observation menu.
    /// </summary>
    internal static class MonsterObservationMenuPaths
    {
        /// <summary>Menu order for Peaceful difficulty.</summary>
        internal const int PeacefulPriority = 300;

        /// <summary>Opens a Peaceful observation.</summary>
        internal const string Peaceful =
            WorkspaceMenuPaths.Monster + "Peaceful";

        /// <summary>Menu order for Easy difficulty.</summary>
        internal const int EasyPriority = 301;

        /// <summary>Opens a Easy observation.</summary>
        internal const string Easy = WorkspaceMenuPaths.Monster + "Easy";

        /// <summary>Menu order for Normal difficulty.</summary>
        internal const int NormalPriority = 302;

        /// <summary>Opens a Normal observation.</summary>
        internal const string Normal = WorkspaceMenuPaths.Monster + "Normal";

        /// <summary>Menu order for Hard difficulty.</summary>
        internal const int HardPriority = 303;

        /// <summary>Opens a Hard observation.</summary>
        internal const string Hard = WorkspaceMenuPaths.Monster + "Hard";

        /// <summary>Menu order for Hardcore difficulty.</summary>
        internal const int HardcorePriority = 304;

        /// <summary>Opens a Hardcore observation.</summary>
        internal const string Hardcore =
            WorkspaceMenuPaths.Monster + "Hardcore";
    }
}
