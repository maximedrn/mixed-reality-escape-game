namespace Project.Editor.Constants
{
    /// <summary>Authored dimensions of the physical floor shell.</summary>
    internal static class RoomPhysicsArt
    {
        /// <summary>
        /// Private scene asset containing the fitted floor volume.
        /// </summary>
        internal const string FloorAssetSuffix =
            "/Geometry/Architecture/FloorContactShell.asset";

        /// <summary>Name of the closed static collision mesh.</summary>
        internal const string FloorShellName = "Fitted floor volume";

        /// <summary>Contact plane rise including the stone relief.</summary>
        internal const float FloorContactRise = .012f;

        /// <summary>Physical thickness below the calibrated scan.</summary>
        internal const float FloorDepth = .10f;
    }
}
