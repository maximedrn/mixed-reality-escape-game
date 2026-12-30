namespace Project.Editor.Constants
{
    using UnityEngine;

    /// <summary>Art data for room-scale hand and shadow feedback.</summary>
    internal static class RoomFeedbackArt
    {
        /// <summary>Material location for the shared hand ray.</summary>
        internal const string ReachMaterial =
            ArtAssetPathsConstants.RoomSurfaceMaterials
            + "Accents/HandReach.mat";

        /// <summary>The opaque receiver-independent laser shader.</summary>
        internal const string UnlitShader = "Universal Render Pipeline/Unlit";

        /// <summary>Hierarchy name of each hand ray.</summary>
        internal const string ReachName = "Hand reach";

        /// <summary>Asset of the combined capsule body.</summary>
        internal const string ShadowMesh =
            "Assets/Game/Art/Props/Models/Decoration/Room/PlayerShadow.asset";

        /// <summary>Opaque material with a standard shadow pass.</summary>
        internal const string ShadowSurface = EscapeSetLayout.WeatheredStone;

        /// <summary>Subtle gold against the dim room.</summary>
        internal static readonly Color ReachTint = new(.92f, .77f, .5f);

        /// <summary>
        /// Profile pieces with heights normalized to the headset.
        /// </summary>
        internal static readonly (
            Vector3 Center,
            Vector3 Size
        )[] SilhouetteParts =
        {
            (new(0f, .921f, 0f), new(.202f, .079f, .21f)),
            (new(0f, .67f, 0f), new(.39f, .208f, .245f)),
            (new(-.107f, .265f, 0f), new(.178f, .265f, .178f)),
            (new(.107f, .265f, 0f), new(.178f, .265f, .178f)),
            (new(-.223f, .608f, .017f), new(.107f, .171f, .105f)),
            (new(.223f, .608f, .017f), new(.107f, .171f, .105f)),
        };
    }
}
