namespace Project.Editor.Constants
{
    using Project.Puzzles;
    using UnityEngine;

    /// <summary>Clearances for the bookcase candle and side mount.</summary>
    internal static class BookcaseDisplayLayout
    {
        /// <summary>Scene anchor for the cabinet's clue book.</summary>
        internal const string FolioMount = "Cabinet folio mount";

        /// <summary>Minimum space under the next supporting board.</summary>
        internal const float CandleOpening = .23f;

        /// <summary>Inset of a candle from the shelf trim.</summary>
        internal const float CandleEdgeMargin = .12f;

        /// <summary>Clear shelf space between a tray and a book.</summary>
        internal const float CandleBookGap = .055f;

        /// <summary>Intensity scale for the bookcase candle.</summary>
        internal const float CandlePower = .28f;

        /// <summary>Lateral distance from the side panel to the book.</summary>
        internal const float FolioLateralOffset = .165f;

        /// <summary>Book center above the shelf of marked books.</summary>
        internal const float FolioRise = .29f;

        /// <summary>Bracket offset in front of the cabinet.</summary>
        internal const float FolioDepth = -.11f;

        /// <summary>Depth at which the arm bolts into the side panel.</summary>
        internal const float SidePlateDepth = .095f;

        /// <summary>Fallback inset from the trim to the side panel.</summary>
        internal const float SideTrimInset = .08f;

        /// <summary>Distance behind the pages for the book cradle.</summary>
        internal const float FolioBackOffset = .067f;

        /// <summary>Angle of the book toward the cabinet's approach.</summary>
        internal const float FolioYaw = 16f;

        /// <summary>Slight upward tilt for reading the hanging book.</summary>
        internal const float FolioPitch = 15f;

        /// <summary>Vertical offset of the two retaining arms.</summary>
        internal const float ArmSpacing = .065f;

        /// <summary>Width and height of a forged mounting arm.</summary>
        internal const float ArmThickness = .028f;

        /// <summary>Gap left above a book so it can be pulled out.</summary>
        internal const float BookExtractionGap = .021f;

        /// <summary>Thickness assumed where a board has no probe surface.</summary>
        internal const float BoardTopAllowance = .031f;

        /// <summary>Minimum modeled height of a shelf book.</summary>
        internal const float MinBookHeight = .024f;

        /// <summary>Neutral charcoal tint for decorative volumes.</summary>
        internal const int CabinetDecorTint = EscapeMechanicConstants.Books;

        /// <summary>Minimum pigment response under the shaded crown.</summary>
        internal const float CabinetPigmentBounce = .44f;

        /// <summary>Albedo channel of the original book atlas.</summary>
        internal const string CabinetImportedAtlas = "baseColorTexture";

        /// <summary>Grain normal map of the original book atlas.</summary>
        internal const string CabinetImportedNormal = "normalTexture";

        /// <summary>Shared pore map sampled by both leather finishes.</summary>
        internal const string CabinetLeatherPores = "_LeatherPores";

        /// <summary>Shader for the color-coded leather bindings.</summary>
        internal const string CabinetLeatherShader =
            "Tohannic/Props/Leather Binding";

        /// <summary>Color of the leather dye in the cabinet shader.</summary>
        internal const string CabinetPigment = "_Pigment";

        /// <summary>Distinguishes a dyed binding from decorative leather.</summary>
        internal const string CabinetDye = "_Dye";

        /// <summary>Object-space reference for the two spine bands.</summary>
        internal const string CabinetBindingFrame = "_BindingFrame";

        /// <summary>Minimum reflected light in the cabinet shader.</summary>
        internal const string CabinetBounce = "_Bounce";

        /// <summary>Upper limit for tall books under open shelves.</summary>
        internal const float MaxBookHeight = .205f;

        /// <summary>Candidate openings on each lower shelf.</summary>
        internal const int AnswerColumns = 4;

        /// <summary>Maximum particles reused for the entire cabinet.</summary>
        internal const int BookMagicBudget = 288;

        /// <summary>Compact spread to cover the book binding.</summary>
        internal const float BookMagicRadius = .042f;

        /// <summary>Lifetime in seconds of each colored speck.</summary>
        internal const float BookMagicLife = .47f;

        /// <summary>Length in meters of the visible specks.</summary>
        internal const float BookMagicSize = .015f;

        /// <summary>Initial speed of outward-moving specks.</summary>
        internal const float BookMagicSpeed = .30f;

        /// <summary>Height of the placement volume above an answer plate.</summary>
        internal const float SlotTargetHeight = .145f;

        /// <summary>Extends the aim target just past the physical plate.</summary>
        internal const float SlotReachDepth = 1.32f;

        /// <summary>Widens the pointing volume without changing its plate.</summary>
        internal const float SlotReachWidth = 1.5f;

        /// <summary>Pinch position set back inside the book's spine.</summary>
        internal const float BookPinchInset = .005f;

        /// <summary>Pinch position above the middle of a book's binding.</summary>
        internal const float BookPinchRise = .12f;

        /// <summary>Clearance check half-size beside the case.</summary>
        internal static readonly Vector3 FolioClearance = new(.15f, .14f, .05f);

        /// <summary>Plate fixed to the front of the side panel.</summary>
        internal static readonly Vector3 PlateSize = new(.026f, .19f, .084f);
    }
}
