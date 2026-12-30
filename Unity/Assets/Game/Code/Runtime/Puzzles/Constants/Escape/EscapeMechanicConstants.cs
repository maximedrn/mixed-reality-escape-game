namespace Project.Puzzles
{
    using Project.Core.Configuration;

    /// <summary>Geometry and fixed rules of the six mechanisms.</summary>
    public static class EscapeMechanicConstants
    {
        /// <summary>Seconds to align a released key with its keyhole.</summary>
        public const float KeyAlignDuration = .11f;

        /// <summary>Previously serialized identifier of the maze.</summary>
        public const int MazeKindIndex = 5;

        /// <summary>Seconds to slide the aligned shaft into the lock.</summary>
        public const float KeyGlideDuration = .14f;

        /// <summary>
        /// The staging distance before translation into the lock.
        /// </summary>
        public const float KeyApproach = .048f;

        /// <summary>Books printed with distinct indices.</summary>
        public const int Books = 6;

        /// <summary>Positions in a Mastermind combination.</summary>
        public const int BookSlots = 4;

        /// <summary>Number of symbols on the alchemy wall.</summary>
        public const int SequenceLength = 10;

        /// <summary>Number of ingredients and floor-tile types.</summary>
        public const int Symbols = 3;

        /// <summary>Width and height of the procedural maze.</summary>
        public const int MazeSide = 9;

        /// <summary>Number of fixed pit traps in the maze.</summary>
        public const int MazePits = 10;

        /// <summary>World units per maze cell.</summary>
        public const float MazeCell = .024f;

        /// <summary>Half the world-space extent of the board.</summary>
        public const float MazeHalf = MazeCell * MazeSide / 2f;

        /// <summary>Viewport edge for the shadow stage.</summary>
        public const float ShadowSize = .43f;

        /// <summary>Source depth for the geometric shadow projection.</summary>
        public const float ShadowDepth = .34f;

        /// <summary>The lit hatch material's feedback channel.</summary>
        public const string HatchEmission = "_EmissionColor";

        /// <summary>Downward travel of the stone in metres.</summary>
        public const float HatchTravel = .025f;

        /// <summary>Fixed half-width of the walking trigger.</summary>
        public const float HatchFootprint = .17f;

        /// <summary>Stone travel rate in metres per second.</summary>
        public const float HatchSpeed = .21f;

        /// <summary>Maximum particles emitted on a step.</summary>
        public const int HatchDustPuff = 15;

        /// <summary>Recovery rate of the floor plate.</summary>
        public const float HatchRecovery = 6.5f;

        /// <summary>Mix of the transient light over the route result.</summary>
        public const float HatchWeightMix = .32f;

        /// <summary>Standalone marks used by all alchemy visuals.</summary>
        public static readonly string[] Marks = { "O", "+", "X" };

        /// <summary>Warm light caught by the engraving after contact.</summary>
        public static readonly (float R, float G, float B) HatchWeightGlow = (
            1f,
            .54f,
            .16f
        );

        /// <summary>Readable marks on the book spines and journal.</summary>
        public static readonly TextId[] BookMarks =
        {
            TextId.BookMarks_One,
            TextId.BookMarks_Two,
            TextId.BookMarks_Three,
            TextId.BookMarks_Four,
            TextId.BookMarks_Five,
            TextId.BookMarks_Six,
        };

        /// <summary>
        /// Maximum clue lines before the complete fallback set.
        /// </summary>
        internal const int ClueGreedySamples = 42;

        /// <summary>Minimum number of printed previous attempts.</summary>
        internal const int MinClues = 3;

        /// <summary>Interval between notes in the victory replay.</summary>
        internal const float NoteSpacing = .21f;

        /// <summary>
        /// Separator for a printed sequence of individual marks.
        /// </summary>
        internal const string MarkSeparator = "  ";

        /// <summary>Size in samples of the orthogonal shadow mask.</summary>
        internal const int ShadowSamples = 24;

        /// <summary>Minimal overlap of the two shadow masks.</summary>
        internal const float ShadowOverlap = .94f;

        /// <summary>Moment of stillness before a shadow confirms.</summary>
        internal const float ShadowHold = .30f;

        /// <summary>
        /// Maximum distance traversed by a reflected ray segment.
        /// </summary>
        internal const float BeamReach = 1.6f;

        /// <summary>Minimum stable alignment time of the mirrors.</summary>
        internal const float BeamHold = .27f;

        /// <summary>Distance ignored near the reflecting surface.</summary>
        internal const float MirrorEpsilon = .008f;

        /// <summary>Three individual pitches for the alchemy cues.</summary>
        internal static readonly float[] Notes = { .88f, 1.15f, 1.49f };
    }
}
