namespace Project.Interface.Constants
{
    /// <summary>Technical literals owned by GrimoireView.</summary>
    internal static class GrimoireViewConstants
    {
        /// <summary>Resource holding the six engraved diagrams.</summary>
        internal const string EngravingTexture = "GrimoireEngravings";

        /// <summary>
        /// Resource for ink composited onto the existing paper.
        /// </summary>
        internal const string EngravingInk = "GrimoireEngravingInk";

        /// <summary>Font size for ink controls drawn on the page.</summary>
        internal const int PaperButtonSize = 41;

        /// <summary>Value used by GrimoireView.HudCanvasSize.</summary>
        internal const int HudCanvasSizeHudCanvasSize = 960;

        /// <summary>Value used by GrimoireView.Begin.</summary>
        internal const string CurrentPage = "Current page";

        /// <summary>Value used by GrimoireView.Begin.</summary>
        internal const string HighContrastParchment = "High contrast parchment";

        /// <summary>Value used by GrimoireView.HudPanelAt.</summary>
        internal const string BronzeEdge = "Bronze edge";

        /// <summary>Value used by GrimoireView.HudPanelAt.</summary>
        internal const string SmokedLeather = "Smoked leather";

        /// <summary>Value used by GrimoireView.HudPanelAt.</summary>
        internal const string GiltCorner = "Gilt corner";

        /// <summary>Value used by GrimoireView.MeterAt.</summary>
        internal const int MeterAtValue = 292;

        /// <summary>Value used by GrimoireView.MeterAt.</summary>
        internal const int MeterAtValue2 = 16;

        /// <summary>Value used by GrimoireView.MeterAt.</summary>
        internal const string StatusMeter = "Status meter";

        /// <summary>Value used by GrimoireView.MeterAt.</summary>
        internal const string CurrentValue = "Current value";

        /// <summary>Value used by GrimoireView.HeartAt.</summary>
        internal const string Heart = "Heart";

        /// <summary>Value used by GrimoireView.TextAt.</summary>
        internal const int TextAtValue = 30;

        /// <summary>Value used by GrimoireView.TextAt.</summary>
        internal const string Text = "Text: ";

        /// <summary>Value used by GrimoireView.Rule.</summary>
        internal const string Rule = "Rule";

        /// <summary>Value used by GrimoireView.ButtonAt.</summary>
        internal const int ButtonAtValue = 340;

        /// <summary>Value used by GrimoireView.ButtonAt.</summary>
        internal const int ButtonAtValue2 = 68;

        /// <summary>Value used by GrimoireView.ButtonAt.</summary>
        internal const string Button = "Button: ";

        /// <summary>Value used by GrimoireView.ButtonAt.</summary>
        internal const string SculptedBronzeKey = "Sculpted bronze key";

        /// <summary>Value used by GrimoireView.ButtonAt.</summary>
        internal const string Label = "Label";

        /// <summary>Bounds hand-size compensation for UI pinches.</summary>
        internal static readonly (float Min, float Max) PinchScale = (
            .90f,
            1.18f
        );

        /// <summary>Color multiplier of a hovered ink control.</summary>
        internal static readonly (float R, float G, float B) PaperHover = (
            1f,
            .52f,
            .19f
        );
    }
}
