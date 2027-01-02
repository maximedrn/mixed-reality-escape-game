namespace Project.Interface.Constants
{
    using UnityEngine;

    /// <summary>Relative layout of the reference's opening spreads.</summary>
    internal static class GrimoireOpeningLayout
    {
        /// <summary>Maximum game title size.</summary>
        internal const int TitleSize = 103;

        /// <summary>Maximum size of the second title line.</summary>
        internal const int SubtitleSize = 51;

        /// <summary>Maximum preparation heading size.</summary>
        internal const int HeadingSize = 65;

        /// <summary>Maximum tips heading size.</summary>
        internal const int TipsHeadingSize = 55;

        /// <summary>Maximum size for the prose captions.</summary>
        internal const int TipSize = 40;

        /// <summary>Maximum size on the central plaque.</summary>
        internal const int DifficultySize = 56;

        /// <summary>Maximum calibration and preview status size.</summary>
        internal const int StatusSize = 28;

        /// <summary>Horizontal centre offset of either printed leaf.</summary>
        internal const float LeafOffset = .237f;

        /// <summary>Width of a border on one physical leaf.</summary>
        internal const float BorderWidth = .451f;

        /// <summary>Height of a border inset from the torn edges.</summary>
        internal const float BorderHeight = .868f;

        /// <summary>Transparent cover logo on the right leaf.</summary>
        internal static readonly (float, float, float, float) Logo = (
            .234f,
            .184f,
            .407f,
            .404f
        );

        /// <summary>
        /// Crop covering the left half of the spread overlay.
        /// </summary>
        internal static readonly Rect BorderLeft = new(0f, 0f, .5f, 1f);

        /// <summary>
        /// Crop covering the right half of the spread overlay.
        /// </summary>
        internal static readonly Rect BorderRight = new(.5f, 0f, .5f, 1f);

        /// <summary>Name on the upper right leaf.</summary>
        internal static readonly (float, float, float, float) CoverTitle = (
            .234f,
            .22f,
            .414f,
            .177f
        );

        /// <summary>Line below the main name.</summary>
        internal static readonly (float, float, float, float) CoverSubtitle = (
            .234f,
            .092f,
            .39f,
            .082f
        );

        /// <summary>Thorn ornament above the title.</summary>
        internal static readonly (float, float, float, float) CoverCrest = (
            .234f,
            .343f,
            .278f,
            .12f
        );

        /// <summary>Thorn ornament under the subtitle.</summary>
        internal static readonly (float, float, float, float) CoverTail = (
            .234f,
            .034f,
            .205f,
            .08f
        );

        /// <summary>Main action on the right leaf.</summary>
        internal static readonly (float, float, float, float) Primary = (
            .234f,
            -.15f,
            .378f,
            .148f
        );

        /// <summary>Secondary action at the foot of the leaf.</summary>
        internal static readonly (float, float, float, float) Footer = (
            .234f,
            -.35f,
            .291f,
            .103f
        );

        /// <summary>Heading on the preparation spread.</summary>
        internal static readonly (float, float, float, float) PrepareTitle = (
            .234f,
            .255f,
            .382f,
            .123f
        );

        /// <summary>Thorn ornament above preparation.</summary>
        internal static readonly (float, float, float, float) PrepareCrest = (
            .234f,
            .363f,
            .25f,
            .105f
        );

        /// <summary>Thorn ornament below preparation.</summary>
        internal static readonly (float, float, float, float) PrepareTail = (
            .234f,
            .174f,
            .21f,
            .075f
        );

        /// <summary>Status beneath the start button.</summary>
        internal static readonly (float, float, float, float) Status = (
            .234f,
            -.262f,
            .419f,
            .064f
        );

        /// <summary>Current difficulty plaque.</summary>
        internal static readonly (float, float, float, float) Mode = (
            .234f,
            .018f,
            .272f,
            .112f
        );

        /// <summary>Left arrow selector.</summary>
        internal static readonly (float, float, float, float) Previous = (
            .073f,
            .018f,
            .088f,
            .112f
        );

        /// <summary>Right arrow selector.</summary>
        internal static readonly (float, float, float, float) Next = (
            .395f,
            .018f,
            .088f,
            .112f
        );

        /// <summary>Heading on the left leaf.</summary>
        internal static readonly (float, float, float, float) TipsTitle = (
            -.246f,
            .336f,
            .29f,
            .09f
        );

        /// <summary>Ornament beneath the tips heading.</summary>
        internal static readonly (float, float, float, float) TipsCrest = (
            -.246f,
            .287f,
            .197f,
            .063f
        );

        /// <summary>Caption paired with the hand.</summary>
        internal static readonly (float, float, float, float) PinchText = (
            -.158f,
            .147f,
            .209f,
            .174f
        );

        /// <summary>Hand engraving on the first row.</summary>
        internal static readonly (float, float, float, float) PinchArt = (
            -.352f,
            .145f,
            .155f,
            .225f
        );

        /// <summary>Caption for the clue books.</summary>
        internal static readonly (float, float, float, float) BookText = (
            -.313f,
            -.087f,
            .221f,
            .149f
        );

        /// <summary>Clue book engraving on the second row.</summary>
        internal static readonly (float, float, float, float) BookArt = (
            -.125f,
            -.079f,
            .145f,
            .22f
        );

        /// <summary>Caption for collecting keys.</summary>
        internal static readonly (float, float, float, float) KeyText = (
            -.313f,
            -.303f,
            .221f,
            .157f
        );

        /// <summary>Locked door engraving on the final row.</summary>
        internal static readonly (float, float, float, float) KeyArt = (
            -.126f,
            -.301f,
            .168f,
            .231f
        );

        /// <summary>Atlas cell with the hand.</summary>
        internal static readonly Rect PinchCell = new(0f, .5f, .5f, .5f);

        /// <summary>Atlas cell with the small grimoire.</summary>
        internal static readonly Rect BookCell = new(.5f, .5f, .5f, .5f);

        /// <summary>Atlas cell with the door and key.</summary>
        internal static readonly Rect KeyCell = new(0f, 0f, .5f, .5f);

        /// <summary>Tightly cropped thorn ornament in the atlas.</summary>
        internal static readonly Rect CrestCell = new(.5f, .155f, .5f, .18f);
    }
}
