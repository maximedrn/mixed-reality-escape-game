namespace Project.Puzzles
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using static Project.Puzzles.EscapeMechanicConstants;

    /// <summary>Generates a deducible sequence of six distinct colors.</summary>
    public sealed class BookChallenge
    {
        /// <summary>Number of positions shown by a green check.</summary>
        public const int RevealedPositionCount = 2;

        /// <summary>Number of attempts painted on the right page.</summary>
        public const int TrialCount = 8;

        private const int DisplacementsPerTrial = 2;

        private static readonly int[][] _options = AllArrangements().ToArray();
        private static readonly int[] _memberships = _options
            .Select(Membership)
            .ToArray();

        private readonly int _secret;

        /// <summary>
        /// Initializes a new instance of the <see cref="BookChallenge"/> class.
        /// </summary>
        /// <param name="random">The current session's generator.</param>
        /// <param name="previous">An answer to avoid after a failure.</param>
        public BookChallenge(Random random, BookChallenge previous = null)
        {
            int secret = random.Next(_options.Length);
            if (previous != null && previous._secret == secret)
            {
                secret = (secret + 1) % _options.Length;
            }

            this._secret = secret;
            this.Answer = Array.AsReadOnly(_options[secret]);
            this.Clues = BuildClues(this.Answer, random);
            VerifyUniqueAnswer(secret, this.Clues);
        }

        /// <summary>Gets the selected color indices in order.</summary>
        public IReadOnlyList<int> Answer { get; }

        /// <summary>Gets the unsuccessful attempts painted in the folio.</summary>
        public IReadOnlyList<BookClue> Clues { get; }

        /// <summary>Checks an arrangement against a painted attempt.</summary>
        /// <param name="option">A possible answer.</param>
        /// <param name="clue">The displayed trial and marks.</param>
        /// <returns>Whether every individual mark agrees.</returns>
        public static bool Matches(IReadOnlyList<int> option, BookClue clue) =>
            option.Count == clue.Trial.Count
            && Matches(option, clue, Membership(option));

        private static bool Matches(
            IReadOnlyList<int> option,
            BookClue clue,
            int membership
        )
        {
            for (int i = 0; i < clue.Trial.Count; i++)
            {
                if (Mark(clue.Trial[i], option[i], membership) != clue.Marks[i])
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Enumerates the distinct ordered candidate sequences.</summary>
        /// <returns>Independent copies of each sequence.</returns>
        public static IEnumerable<int[]> AllArrangements() =>
            Enumerate(new int[BookSlots], 0, 0);

        /// <summary>Encodes which colors are present in an arrangement.</summary>
        /// <param name="sequence">The books in any order.</param>
        /// <returns>A bit for each included color.</returns>
        internal static int Membership(IReadOnlyList<int> sequence)
        {
            int result = 0;
            for (int i = 0; i < sequence.Count; i++)
            {
                result |= 1 << sequence[i];
            }

            return result;
        }

        /// <summary>Grades one trial position against a possible answer.</summary>
        /// <param name="trial">The color being tested.</param>
        /// <param name="answer">The correct color for this position.</param>
        /// <param name="membership">All colors appearing in the answer.</param>
        /// <returns>The paint mark for this book.</returns>
        internal static BookTrialMark Mark(
            int trial,
            int answer,
            int membership
        )
        {
            if (trial == answer)
            {
                return BookTrialMark.Correct;
            }

            return (membership & (1 << trial)) != 0
                ? BookTrialMark.Misplaced
                : BookTrialMark.Absent;
        }

        /// <summary>Builds the sequence by adding unused colors.</summary>
        /// <param name="sequence">The working sequence.</param>
        /// <param name="position">The next place to assign.</param>
        /// <param name="used">The colors already assigned.</param>
        /// <returns>Independent candidate sequences.</returns>
        private static IEnumerable<int[]> Enumerate(
            int[] sequence,
            int position,
            int used
        )
        {
            if (position == sequence.Length)
            {
                yield return (int[])sequence.Clone();
                yield break;
            }

            for (int color = 0; color < Books; color++)
            {
                int bit = 1 << color;
                if ((used & bit) == 0)
                {
                    sequence[position] = color;
                    foreach (
                        int[] option in Enumerate(
                            sequence,
                            position + 1,
                            used | bit
                        )
                    )
                    {
                        yield return option;
                    }
                }
            }
        }

        private static IReadOnlyList<BookClue> BuildClues(
            IReadOnlyList<int> answer,
            Random random
        )
        {
            int[] anchors = Enumerable.Range(0, BookSlots).ToArray();
            Shuffle(anchors, random);
            int[] hidden = anchors[RevealedPositionCount..];
            anchors = anchors[..RevealedPositionCount];
            int[] absent = Enumerable.Range(0, Books).Except(answer).ToArray();
            Shuffle(absent, random);

            List<BookClue> clues = new(TrialCount);
            for (int anchor = 0; anchor < anchors.Length; anchor++)
            {
                int[] trial = ShiftHidden(answer, anchors, hidden, absent, 1);
                trial[anchors[anchor]] = answer[anchors[anchor]];
                clues.Add(new BookClue(trial, answer));
            }

            // Each pair of rows rules out one wrong position for each of the
            // four hidden books. The two crosses identify the excluded colors.
            for (int shift = 1; shift < hidden.Length; shift++)
            {
                for (
                    int start = 0;
                    start < hidden.Length;
                    start += DisplacementsPerTrial
                )
                {
                    int[] trial = ShiftHidden(
                        answer,
                        anchors,
                        hidden,
                        absent,
                        shift
                    );

                    // Test the anchor colors in the other two columns. Move
                    // the crosses off their anchor columns without adding
                    // another green check.
                    for (int i = 0; i < DisplacementsPerTrial; i++)
                    {
                        int column = hidden[start + i];
                        int otherAnchor = anchors[anchors.Length - 1 - i];
                        trial[column] = trial[otherAnchor];
                        trial[otherAnchor] = answer[anchors[i]];
                    }

                    clues.Add(new BookClue(trial, answer));
                }
            }

            return clues.AsReadOnly();
        }

        private static int[] ShiftHidden(
            IReadOnlyList<int> answer,
            int[] anchors,
            int[] hidden,
            int[] absent,
            int shift
        )
        {
            int[] trial = new int[BookSlots];
            for (int i = 0; i < anchors.Length; i++)
            {
                trial[anchors[i]] = absent[i];
            }

            for (int i = 0; i < hidden.Length; i++)
            {
                trial[hidden[i]] = answer[hidden[(i + shift) % hidden.Length]];
            }

            return trial;
        }

        // Check the exact per-book marks consumed by the folio, once per
        // challenge. With eight colors, there are only 20,160 candidate orders.
        private static void VerifyUniqueAnswer(
            int secret,
            IReadOnlyList<BookClue> clues
        )
        {
            for (int i = 0; i < _options.Length; i++)
            {
                bool compatible = true;
                for (int row = 0; row < clues.Count; row++)
                {
                    if (!Matches(_options[i], clues[row], _memberships[i]))
                    {
                        compatible = false;
                        break;
                    }
                }

                if (compatible != (i == secret))
                {
                    throw new InvalidOperationException();
                }
            }
        }

        /// <summary>Randomizes the order without changing its entries.</summary>
        /// <typeparam name="T">The type of entry to shuffle.</typeparam>
        /// <param name="items">The entries in their current order.</param>
        /// <param name="random">The session generator.</param>
        private static void Shuffle<T>(T[] items, Random random)
        {
            for (int i = items.Length - 1; i > 0; i--)
            {
                int swap = random.Next(i + 1);
                (items[i], items[swap]) = (items[swap], items[i]);
            }
        }
    }
}
