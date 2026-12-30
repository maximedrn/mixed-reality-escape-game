namespace Project.Puzzles
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using static Project.Puzzles.EscapeMechanicConstants;

    /// <summary>Generates unique, replayable cabinet deductions.</summary>
    public sealed class BookChallenge
    {
        private static readonly int[][] _options = AllArrangements().ToArray();

        /// <summary>
        /// Initializes a new instance of the <see cref="BookChallenge"/> class.
        /// </summary>
        /// <param name="random">The random state of the current run.</param>
        public BookChallenge(Random random)
        {
            this.Answer = _options[random.Next(_options.Length)];
            List<int[]> remaining = new(_options);
            List<BookClue> clues = new();
            while (remaining.Count > 1 || clues.Count < MinClues)
            {
                BookClue clue = this.ChooseClue(remaining, clues, random);
                clues.Add(clue);
                remaining.RemoveAll(option => !Matches(option, clue));
            }

            this.Clues = clues;
        }

        /// <summary>Gets the four book indices selected this run.</summary>
        public IReadOnlyList<int> Answer { get; }

        /// <summary>Gets the history of unsuccessful attempts.</summary>
        public IReadOnlyList<BookClue> Clues { get; }

        /// <summary>Checks an arrangement against the public clue.</summary>
        /// <param name="option">The candidate solution to check.</param>
        /// <param name="clue">The printed counts.</param>
        /// <returns>Whether the counts agree.</returns>
        public static bool Matches(IReadOnlyList<int> option, BookClue clue)
        {
            BookClue observed = Compare(clue.Trial, option);
            return observed.Exact == clue.Exact
                && observed.Elsewhere == clue.Elsewhere;
        }

        /// <summary>Lists all distinct four-book arrangements.</summary>
        /// <returns>The complete set of feasible codes.</returns>
        public static IEnumerable<int[]> AllArrangements()
        {
            IEnumerable<int> values = Enumerable.Range(0, Books);
            return from a in values
                from b in values
                where b != a
                from c in values
                where c != a && c != b
                from d in values
                where d != a && d != b && d != c
                select new[] { a, b, c, d };
        }

        /// <summary>Scores a trial without double-counting books.</summary>
        /// <param name="trial">The previous attempt.</param>
        /// <param name="answer">The code used as reference.</param>
        /// <returns>The Mastermind counts.</returns>
        private static BookClue Compare(int[] trial, IReadOnlyList<int> answer)
        {
            int exact = 0;
            int present = 0;
            for (int i = 0; i < trial.Length; i++)
            {
                exact += trial[i] == answer[i] ? 1 : 0;
                present += answer.Contains(trial[i]) ? 1 : 0;
            }

            return new BookClue(trial, exact, present - exact);
        }

        /// <summary>
        /// Picks an incorrect trial that reduces the candidates.
        /// </summary>
        /// <param name="remaining">Candidates still consistent.</param>
        /// <param name="clues">Trials already present in the journal.</param>
        /// <param name="random">The run's generator.</param>
        /// <returns>The clue to print.</returns>
        private BookClue ChooseClue(
            List<int[]> remaining,
            List<BookClue> clues,
            Random random
        )
        {
            int first = random.Next(_options.Length);
            BookClue best = default;
            int count = int.MaxValue;
            for (int i = 0; i < _options.Length; i++)
            {
                int[] trial = _options[(first + i) % _options.Length];
                if (
                    ReferenceEquals(trial, this.Answer)
                    || clues.Any(clue => ReferenceEquals(clue.Trial, trial))
                )
                {
                    continue;
                }

                BookClue result = Compare(trial, this.Answer);
                int candidates = remaining.Count(option =>
                    Matches(option, result)
                );
                if (candidates < count)
                {
                    best = result;
                    count = candidates;
                }

                if (
                    count == 1
                    || (i >= ClueGreedySamples && count < remaining.Count)
                )
                {
                    break;
                }
            }

            return best;
        }
    }
}
