namespace Project.Interface.Constants
{
    /// <summary>
    /// Page-relative typography and hit areas for a station book.
    /// </summary>
    internal static class PuzzleFolioLayout
    {
        /// <summary>Reach in meters from the player to a local book.</summary>
        internal const float ReadingDistance = 1.65f;

        /// <summary>Maximum distance for picking a book by contact.</summary>
        internal const float TouchRadius = .21f;

        /// <summary>
        /// Width of the page corner controls as a page fraction.
        /// </summary>
        internal const float TabWidth = .23f;

        /// <summary>
        /// Height of a page corner control as a page fraction.
        /// </summary>
        internal const float TabHeight = .13f;

        /// <summary>
        /// Distance from center to an outside corner control.
        /// </summary>
        internal const float TabSide = .29f;

        /// <summary>Baseline of controls on the reading page.</summary>
        internal const float LowerPage = -.30f;

        /// <summary>Size of the text on the open note.</summary>
        internal const int BodyFont = 61;

        /// <summary>Resource holding the illustrated books and brush marks.</summary>
        internal const string BookTrialArt = "BookTrialEngravings";

        /// <summary>Shared material for book dye and painted feedback.</summary>
        internal const string BookTrialPigment = "BookTrialPigment";

        /// <summary>Rows for three marks and an unmarked inventory.</summary>
        internal const int BookArtRows = 4;

        /// <summary>Top baseline of the trials on the right page.</summary>
        internal const float TrialTop = .301f;

        /// <summary>Separation between current trial rows.</summary>
        internal const float TrialRowStep = .082f;

        /// <summary>Horizontal position of the first book in a trial.</summary>
        internal const float TrialFirstBook = .088f;

        /// <summary>Horizontal separation between two illustrations.</summary>
        internal const float TrialBookStep = .063f;

        /// <summary>Width of a trial illustration.</summary>
        internal const float TrialBookWidth = .063f;

        /// <summary>Height of a trial illustration.</summary>
        internal const float TrialBookHeight = .085f;

        /// <summary>Illustration on the first, left-hand leaf.</summary>
        internal static readonly (float, float, float, float) Illustration = (
            -.23f,
            -.02f,
            .34f,
            .37f
        );

        /// <summary>Heading at the top of the left-hand leaf.</summary>
        internal static readonly (float, float, float, float) Heading = (
            -.23f,
            .245f,
            .37f,
            .17f
        );

        /// <summary>
        /// Single column for large text on the right-hand leaf.
        /// </summary>
        internal static readonly (float, float, float, float) Notes = (
            .235f,
            .05f,
            .37f,
            .53f
        );
    }
}
