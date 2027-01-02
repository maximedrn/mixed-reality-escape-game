namespace Project.Editor.Constants
{
    using UnityEngine;

    /// <summary>
    /// Project locations and atlas regions of the default theme.
    /// </summary>
    internal static class GrimoireThemePaths
    {
        /// <summary>Theme used by the edited workshop and game.</summary>
        internal const string Theme =
            "Assets/Game/Data/Interface/Grimoire/GrimoireTheme.asset";

        /// <summary>Reusable illustrated advice spread.</summary>
        internal const string Advice =
            "Assets/Game/Content/Prefabs/Interface/"
            + "Grimoire/GrimoireAdvice.prefab";

        /// <summary>Transparent cover wordmark.</summary>
        internal const string Logo = Illustrations + "TohannicWordmark.png";

        /// <summary>Transparent ornament overlay.</summary>
        internal const string Border = Illustrations + "ThornPageBorder.png";

        /// <summary>
        /// Font material subasset for readable button captions.
        /// </summary>
        internal const string ButtonInk = "GrimoireButtonInk";

        /// <summary>Titles printed in roman small capitals.</summary>
        internal const string SubtitleFont = "Cinzel";

        /// <summary>
        /// Shader property controlling the SDF outline width.
        /// </summary>
        internal const string OutlineWidth = "_OutlineWidth";

        /// <summary>
        /// Shader property controlling the SDF outline color.
        /// </summary>
        internal const string OutlineColor = "_OutlineColor";

        /// <summary>
        /// Coordinates of the pinching hand in the art atlas.
        /// </summary>
        internal static readonly Rect Pinch = new(0f, .5f, .5f, .5f);

        /// <summary>Coordinates of the little book in the art atlas.</summary>
        internal static readonly Rect Book = new(.5f, .5f, .5f, .5f);

        /// <summary>Coordinates of the key and door in the art atlas.</summary>
        internal static readonly Rect Key = new(0f, 0f, .5f, .5f);

        private const string Illustrations =
            "Assets/Game/Art/Interface/Textures/Illustrations/";
    }
}
