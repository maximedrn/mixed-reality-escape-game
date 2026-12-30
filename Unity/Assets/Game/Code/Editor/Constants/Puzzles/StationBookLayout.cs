namespace Project.Editor.Constants
{
    using UnityEngine;

    /// <summary>
    /// Scale, fittings and authored positions for puzzle books.
    /// </summary>
    internal static class StationBookLayout
    {
        /// <summary>
        /// Original grimoire prop field on the session controller.
        /// </summary>
        internal const string MenuBookField = "_prop";

        /// <summary>Open geometry on the book prop.</summary>
        internal const string BookVolumeField = "_book";

        /// <summary>Open folio model viewed at reading distance.</summary>
        internal const float Scale = .39f;

        /// <summary>
        /// Height of the rotated binding above the book base.
        /// </summary>
        internal const float VolumeRise = .28f;

        /// <summary>
        /// Maximum vertical difference when locating a tabletop.
        /// </summary>
        internal const float TableTolerance = .065f;

        /// <summary>
        /// Horizontal footprint kept inside the actual tabletop.
        /// </summary>
        internal const float EdgeClearance = .12f;

        /// <summary>Local height of the book obstruction check.</summary>
        internal const float ProbeRise = .085f;

        /// <summary>Persistent cut timber and cover fittings.</summary>
        internal const string LecternAsset =
            ArtAssetPathsConstants.DecorationModels
            + "Books/StationLectern.asset";

        /// <summary>Yaw toward the cauldron, seen from the left.</summary>
        internal const float AlchemyYaw = -30f;

        /// <summary>Turns the page plane up onto the tabletop.</summary>
        internal const float FlatBookPitch = 90f;

        /// <summary>Distance to a trestle from the center.</summary>
        internal const float LegSpacing = .368f;

        /// <summary>Square section of a trestle beam.</summary>
        internal const float BeamWidth = .064f;

        /// <summary>Center of the fore-edge retaining lip.</summary>
        internal static readonly Vector3 BookLip = new(0f, .075f, -.205f);

        /// <summary>Wide retaining lip for both open leaves.</summary>
        internal static readonly Vector3 LipSize = new(.965f, .085f, .10f);

        /// <summary>Point where both trestle braces meet.</summary>
        internal static readonly Vector3 LegApex = new(0f, .442f, .151f);

        /// <summary>Forward brace foot.</summary>
        internal static readonly Vector3 LegFoot = new(0f, .04f, -.205f);

        /// <summary>Back brace foot.</summary>
        internal static readonly Vector3 BraceFoot = new(0f, .04f, .283f);

        /// <summary>Leading end of the carved sled runner.</summary>
        internal static readonly Vector3 BaseFront = new(0f, .042f, -.278f);

        /// <summary>Trailing end of the carved sled runner.</summary>
        internal static readonly Vector3 BaseBack = new(0f, .042f, .314f);

        /// <summary>Position of the support behind the open leaves.</summary>
        internal static readonly Vector3 RestCenter = new(0f, .235f, .026f);

        /// <summary>Board section beneath each open leaf.</summary>
        internal static readonly Vector3 ReadingRail = new(.13f, .59f, .052f);

        /// <summary>The cross member joining the rear legs.</summary>
        internal static readonly Vector3 RearCrossbar = new(0f, .195f, .216f);

        /// <summary>Section of the rear cross member.</summary>
        internal static readonly Vector3 CrossbarSize = new(.82f, .07f, .054f);

        /// <summary>
        /// The alchemy book rests in front of the pot, on the left.
        /// </summary>
        internal static readonly Vector3 AlchemyAt = new(-.263f, 0f, .035f);

        /// <summary>Cabinet notebook stays next to the game shelf.</summary>
        internal static readonly Vector3 CabinetAt = new(.31f, -.06f, -.12f);

        /// <summary>Chain instructions stand to the side of the hook.</summary>
        internal static readonly Vector3 ChainAt = new(.27f, .06f, -.09f);

        /// <summary>
        /// Positions tried in order next to the working area.
        /// </summary>
        internal static readonly Vector3[] TableOptions =
        {
            new(.30f, 0f, -.08f),
            new(-.30f, 0f, -.08f),
            new(.24f, 0f, .13f),
            new(-.24f, 0f, .13f),
        };

        /// <summary>Conservative occupied space over the support.</summary>
        internal static readonly Vector3 Probe = new(.14f, .047f, .105f);
    }
}
