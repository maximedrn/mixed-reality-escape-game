namespace Project.Puzzles
{
    using Project.Core.Configuration;

    /// <summary>Shared units used by the four-rune dials.</summary>
    internal static class PuzzleConstants
    {
        /// <summary>Angular separation of two consecutive runes.</summary>
        internal const float QuarterTurn = 90f;

        /// <summary>Visible height of the rising alambic condensate.</summary>
        internal const float VaporRise = .085f;

        /// <summary>Length of a small condensate pulse in seconds.</summary>
        internal const float VaporPeriod = 1.15f;

        /// <summary>Names engraved beside the four detents.</summary>
        internal static readonly TextId[] Runes =
        {
            TextId.Puzzle_RuneOne,
            TextId.Puzzle_RuneTwo,
            TextId.Puzzle_RuneThree,
            TextId.Puzzle_RuneFour,
        };
    }
}
