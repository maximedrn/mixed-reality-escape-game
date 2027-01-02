namespace Project.Puzzles
{
    using System;
    using System.Collections.Generic;

    /// <summary>An unsuccessful attempt with one mark per position.</summary>
    public readonly struct BookClue
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="BookClue"/> struct.
        /// </summary>
        /// <param name="trial">The color indices of the books shown.</param>
        /// <param name="answer">The secret order of the books.</param>
        internal BookClue(int[] trial, IReadOnlyList<int> answer)
        {
            this.Trial = Array.AsReadOnly(trial);
            BookTrialMark[] marks = new BookTrialMark[trial.Length];
            int membership = BookChallenge.Membership(answer);
            for (int position = 0; position < marks.Length; position++)
            {
                marks[position] = BookChallenge.Mark(
                    trial[position],
                    answer[position],
                    membership
                );
            }

            this.Marks = Array.AsReadOnly(marks);
        }

        /// <summary>Gets the displayed book indices.</summary>
        public IReadOnlyList<int> Trial { get; }

        /// <summary>Gets the marks in the same order as the six books.</summary>
        public IReadOnlyList<BookTrialMark> Marks { get; }
    }
}
