namespace Project.Interface.Constants
{
    /// <summary>Technical literals owned by GrimoireController.</summary>
    internal static class GrimoireControllerConstants
    {
        /// <summary>Value used by GrimoireController.Head.</summary>
        internal const string QuestCapturedViewpoint =
            "Quest captured viewpoint";

        /// <summary>Reading distance in the menu preview, in metres.</summary>
        internal const float PreviewDepth = 1.15f;

        /// <summary>Height of the preview pages below eye level.</summary>
        internal const float PreviewDrop = .62f;

        /// <summary>Value used by GrimoireController.B.</summary>
        internal const int BValue = 68;

        /// <summary>Value used by GrimoireController.B.</summary>
        internal const int BValue2 = 340;

        /// <summary>Maximum seal and title size in page units.</summary>
        internal const int JournalHeadingFont = 47;

        /// <summary>Maximum notes size in page units.</summary>
        internal const int JournalNotesFont = 30;

        /// <summary>Title above the engraved figure.</summary>
        internal static readonly (
            float X,
            float Y,
            float W,
            float H
        ) JournalHeading = (-.23f, .29f, .37f, .17f);

        /// <summary>Engraving area on the left leaf.</summary>
        internal static readonly (
            float X,
            float Y,
            float W,
            float H
        ) JournalArt = (-.23f, -.01f, .345f, .43f);

        /// <summary>Folio mark beneath the figure.</summary>
        internal static readonly (
            float X,
            float Y,
            float W,
            float H
        ) JournalNumber = (-.23f, -.255f, .28f, .05f);

        /// <summary>
        /// Current escape objective written below the engraving.
        /// </summary>
        internal static readonly (
            float X,
            float Y,
            float W,
            float H
        ) JournalObjective = (-.23f, -.325f, .36f, .075f);

        /// <summary>Method heading at the top of the right leaf.</summary>
        internal static readonly (
            float X,
            float Y,
            float W,
            float H
        ) JournalMethod = (.23f, .335f, .39f, .09f);

        /// <summary>
        /// Instructions on a right leaf shared with live clues.
        /// </summary>
        internal static readonly (
            float X,
            float Y,
            float W,
            float H
        ) JournalInstructions = (.23f, .133f, .38f, .33f);

        /// <summary>
        /// Instructions for a mechanism without live clue rows.
        /// </summary>
        internal static readonly (
            float X,
            float Y,
            float W,
            float H
        ) JournalFullInstructions = (.23f, .035f, .38f, .57f);

        /// <summary>Live clue rows beneath the steps.</summary>
        internal static readonly (
            float X,
            float Y,
            float W,
            float H
        ) JournalNotes = (.23f, -.177f, .38f, .26f);

        /// <summary>Right turn ink tab on the outer page margin.</summary>
        internal static readonly (
            float X,
            float Y,
            float W,
            float H
        ) JournalButtons = (.355f, -.36f, .12f, .08f);

        /// <summary>Previous spread on the right leaf's footer.</summary>
        internal static readonly (float, float, float, float) JournalPrevious =
            (.08f, -.36f, .12f, .08f);

        /// <summary>Restart on the journal's left leaf.</summary>
        internal static readonly (float, float, float, float) JournalRestart = (
            -.145f,
            -.415f,
            .18f,
            .075f
        );

        /// <summary>Text button to close the book.</summary>
        internal static readonly (
            float X,
            float Y,
            float W,
            float H
        ) JournalClose = (.218f, -.36f, .136f, .08f);

        /// <summary>Atlas bounds for the cabinet figure.</summary>
        internal static readonly (
            float X,
            float Y,
            float W,
            float H
        ) CabinetEngraving = new(.013f, .516f, .306f, .468f);

        /// <summary>Atlas bounds for the alchemy figure.</summary>
        internal static readonly (
            float X,
            float Y,
            float W,
            float H
        ) AlchemyEngraving = new(.347f, .516f, .306f, .468f);

        /// <summary>Atlas bounds for the chain figure.</summary>
        internal static readonly (
            float X,
            float Y,
            float W,
            float H
        ) ChainEngraving = new(.680f, .516f, .306f, .468f);

        /// <summary>Atlas bounds for the crystals figure.</summary>
        internal static readonly (
            float X,
            float Y,
            float W,
            float H
        ) CrystalsEngraving = new(.013f, .016f, .306f, .468f);

        /// <summary>Atlas bounds for the shadows figure.</summary>
        internal static readonly (
            float X,
            float Y,
            float W,
            float H
        ) ShadowsEngraving = new(.347f, .016f, .306f, .468f);

        /// <summary>Atlas bounds for the maze figure.</summary>
        internal static readonly (
            float X,
            float Y,
            float W,
            float H
        ) MazeEngraving = new(.680f, .016f, .306f, .468f);
    }
}
