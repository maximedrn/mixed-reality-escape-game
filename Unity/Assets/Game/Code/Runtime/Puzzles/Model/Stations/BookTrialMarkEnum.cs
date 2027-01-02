namespace Project.Puzzles
{
    /// <summary>A paint mark over one book in a recorded attempt.</summary>
    public enum BookTrialMark
    {
        /// <summary>The book is absent from the answer.</summary>
        Absent,

        /// <summary>The book belongs in a different position.</summary>
        Misplaced,

        /// <summary>The book is already in its correct position.</summary>
        Correct,
    }
}
