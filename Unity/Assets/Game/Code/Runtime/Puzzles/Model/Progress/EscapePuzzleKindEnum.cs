namespace Project.Puzzles
{
    /// <summary>
    /// Fixtures that can be installed in a calibrated escape room.
    /// </summary>
    public enum EscapePuzzleKind
    {
        /// <summary>The cabinet with generated combinations.</summary>
        Cabinet,

        /// <summary>The laboratory and its floor sequence.</summary>
        Alchemy,

        /// <summary>The chain and its hidden counterweight.</summary>
        Counterweight,

        /// <summary>The handheld procedural ball maze.</summary>
        Maze = EscapeMechanicConstants.MazeKindIndex,
    }
}
