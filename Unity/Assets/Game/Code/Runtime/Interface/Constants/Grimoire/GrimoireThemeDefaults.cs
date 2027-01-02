namespace Project.Interface.Constants
{
    using UnityEngine;

    /// <summary>Initial settings of the editable grimoire theme.</summary>
    internal static class GrimoireThemeDefaults
    {
        /// <summary>Asset creation menu for a new theme.</summary>
        internal const string AssetMenu = "Tohannic/Grimoire Theme";

        /// <summary>Default filename for a new theme.</summary>
        internal const string AssetName = "GrimoireTheme";

        /// <summary>Standard title size in page units.</summary>
        internal const int TitleSize = 65;

        /// <summary>Standard subtitle size in page units.</summary>
        internal const int SubtitleSize = 58;

        /// <summary>Legible size for captions and status text.</summary>
        internal const int BodySize = 42;

        /// <summary>Standard physical button label size.</summary>
        internal const int ButtonSize = 47;

        /// <summary>Minimum size after fitting a translation.</summary>
        internal const int MinimumSize = 29;

        /// <summary>Label outline width in SDF units.</summary>
        internal const float OutlineWidth = .075f;

        /// <summary>World-space canvas density for non-SDF graphics.</summary>
        internal const float CanvasDensity = 2f;

        /// <summary>Visual scale when a hand points at a button.</summary>
        internal const float HoverScale = 1.04f;

        /// <summary>Visual scale when a button is held.</summary>
        internal const float PressedScale = 1.02f;

        /// <summary>Duration of the brief physical hover transition.</summary>
        internal const float FeedbackSeconds = .075f;

        /// <summary>Dark ink used on parchment.</summary>
        internal static readonly Color Ink = new Color32(31, 23, 17, 255);

        /// <summary>Light ink on dark controls.</summary>
        internal static readonly Color Ivory = new Color32(232, 217, 184, 255);

        /// <summary>Warm brass tint when aiming.</summary>
        internal static readonly Color Amber = new Color32(200, 155, 84, 255);

        /// <summary>Amber highlight during a press.</summary>
        internal static readonly Color Pressed = new Color32(255, 174, 66, 255);

        /// <summary>Dark iron finish on menu controls.</summary>
        internal static readonly Color Iron = new Color32(58, 45, 36, 255);

        /// <summary>Muted caption for an unavailable action.</summary>
        internal static readonly Color Disabled = new Color32(
            163,
            145,
            118,
            255
        );

        /// <summary>Muted parchment tint on the physical leaves.</summary>
        internal static readonly Color Parchment = new Color32(
            250,
            232,
            197,
            255
        );
    }
}
