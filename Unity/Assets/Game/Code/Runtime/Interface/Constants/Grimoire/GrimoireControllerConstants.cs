namespace Project.Interface.Constants
{
    /// <summary>Technical literals owned by GrimoireController.</summary>
    internal static class GrimoireControllerConstants
    {
        /// <summary>Value used by GrimoireController.Head.</summary>
        internal const string QuestCapturedViewpoint =
            "Quest captured viewpoint";

        /// <summary>Value used by GrimoireController.B.</summary>
        internal const int BValue = 68;

        /// <summary>Value used by GrimoireController.B.</summary>
        internal const int BValue2 = 340;

        /// <summary>Value used by GrimoireController.ReadPreferences.</summary>
        internal const string TohannicUIVolume = "Tohannic.UI.Volume";

        /// <summary>Marks migration of stale audio preferences.</summary>
        internal const string AudioOutputMigration = "Tohannic.UI.AudioOutput";

        /// <summary>Value used by GrimoireController.ReadPreferences.</summary>
        internal const string TohannicUIScale = "Tohannic.UI.Scale";

        /// <summary>Value used by GrimoireController.ReadPreferences.</summary>
        internal const string TohannicUILeftHand = "Tohannic.UI.LeftHand";

        /// <summary>Value used by GrimoireController.ReadPreferences.</summary>
        internal const string TohannicUIContrast = "Tohannic.UI.Contrast";

        /// <summary>Value used by GrimoireController.ReadPreferences.</summary>
        internal const string TohannicUIReduceMotion =
            "Tohannic.UI.ReduceMotion";

        /// <summary>Maximum seal and title size in page units.</summary>
        internal const int JournalHeadingFont = 47;

        /// <summary>Maximum notes size in page units.</summary>
        internal const int JournalNotesFont = 30;

        /// <summary>Legible manuscript scale for the opening spread.</summary>
        internal const int MenuTitleFont = 51;

        /// <summary>Reading size for tips and preparation status.</summary>
        internal const int MenuBodyFont = 40;

        /// <summary>Space between selectable difficulties.</summary>
        internal const float DifficultySpacing = .111f;

        /// <summary>Heading on the left leaf of the opening spreads.</summary>
        internal static readonly (float, float, float, float) MenuTipsTitle = (
            -.232f,
            .29f,
            .355f,
            .13f
        );

        /// <summary>Brief gameplay advice on the left leaf.</summary>
        internal static readonly (float, float, float, float) MenuTips = (
            -.227f,
            -.032f,
            .345f,
            .50f
        );

        /// <summary>Title on the right leaf of the opening spreads.</summary>
        internal static readonly (float, float, float, float) MenuRightTitle = (
            .235f,
            .31f,
            .375f,
            .105f
        );

        /// <summary>Main action on the right leaf.</summary>
        internal static readonly (float, float, float, float) MenuAction = (
            .235f,
            .068f,
            .348f,
            .124f
        );

        /// <summary>
        /// Position of the first of five difficulty controls.
        /// </summary>
        internal static readonly (float, float, float, float) MenuDifficulty = (
            .235f,
            .182f,
            .342f,
            .094f
        );

        /// <summary>Selected difficulty on the start spread.</summary>
        internal static readonly (float, float, float, float) MenuSelection = (
            .235f,
            .195f,
            .34f,
            .087f
        );

        /// <summary>Calibrated room status below the start action.</summary>
        internal static readonly (float, float, float, float) MenuStatus = (
            .235f,
            -.089f,
            .35f,
            .13f
        );

        /// <summary>Settings on the home spread.</summary>
        internal static readonly (float, float, float, float) MenuOptions = (
            .235f,
            -.113f,
            .313f,
            .084f
        );

        /// <summary>Secondary action at the foot of the right leaf.</summary>
        internal static readonly (float, float, float, float) MenuFooter = (
            .235f,
            -.362f,
            .30f,
            .079f
        );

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

        /// <summary>Settings on the journal's left leaf.</summary>
        internal static readonly (float, float, float, float) JournalSettings =
            (-.335f, -.415f, .16f, .075f);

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
