namespace Project.Puzzles
{
    /// <summary>One incorrect trial and its Mastermind counts.</summary>
    public readonly struct BookClue
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="BookClue"/> struct.
        /// </summary>
        /// <param name="trial">The four book indices in the trial.</param>
        /// <param name="exact">The number of correct positions.</param>
        /// <param name="elsewhere">The number of wrong positions.</param>
        public BookClue(int[] trial, int exact, int elsewhere)
        {
            this.Trial = trial;
            this.Exact = exact;
            this.Elsewhere = elsewhere;
        }

        /// <summary>Gets the displayed book indices.</summary>
        public int[] Trial { get; }

        /// <summary>Gets the number of books already in place.</summary>
        public int Exact { get; }

        /// <summary>Gets the number of books found in another place.</summary>
        public int Elsewhere { get; }

        /// <summary>Gets the number of books outside the combination.</summary>
        public int Absent => this.Trial.Length - this.Exact - this.Elsewhere;
    }
}
