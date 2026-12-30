namespace Project.Puzzles
{
    /// <summary>How a pinched part follows the player's hand.</summary>
    public enum PuzzleMotion
    {
        /// <summary>Moves on one fixed axis.</summary>
        Slide,

        /// <summary>Turns around the authored pivot.</summary>
        Turn,

        /// <summary>Requires continuous ownership by one hand.</summary>
        Hold,
    }
}
