namespace Project.Puzzles
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Project.Core.Configuration;
    using Project.Interactions;
    using UnityEngine;
    using Random = System.Random;

    /// <summary>
    /// Accepts six colored books in a changing set of shelf openings.
    /// </summary>
    public sealed class BookCabinet : EscapeMechanism
    {
        private readonly Transform[] _slots = new Transform[
            EscapeMechanicConstants.BookSlots
        ];

        private readonly BookPlacementSlot[] _placements =
            new BookPlacementSlot[EscapeMechanicConstants.BookSlots];

        [SerializeField]
        private PuzzlePiece[] _books;

        [SerializeField]
        private PuzzlePiece[] _otherVolumes;

        [SerializeField]
        private BookPlacementSlot[] _openings;

        [SerializeField]
        private Color[] _pigments;

        [SerializeField]
        private ParticleSystem _magic;

        private BookChallenge _challenge;
        private PuzzlePiece[] _trial;
        private float _rejectFor;
        private float _recheckFor;
        private Random _random;
        private int[] _chosen;

        private bool _playing;

        /// <summary>Occurs when a new set of printed trials is ready.</summary>
        public event Action CluesChanged;

        /// <summary>Gets the trials currently printed in the grimoire.</summary>
        public IReadOnlyList<BookClue> Clues => this._challenge?.Clues;

        /// <summary>Gets the shared palette of covers and printed swatches.</summary>
        public IReadOnlyList<Color> Pigments => this._pigments;

        /// <inheritdoc/>
        public override string JournalClues
        {
            get
            {
                if (this._challenge == null)
                {
                    return string.Empty;
                }

                return string.Join(
                    System.Environment.NewLine,
                    this._challenge.Clues.Select(clue =>
                        GameConfiguration.Format(
                            TextId.Escape_BookClue,
                            string.Join(
                                EscapeMechanicConstants.MarkSeparator,
                                clue.Trial.Select(i => ReadColor(i))
                            ),
                            clue.Marks.Count(mark =>
                                mark == BookTrialMark.Correct
                            ),
                            clue.Marks.Count(mark =>
                                mark == BookTrialMark.Misplaced
                            ),
                            clue.Marks.Count(mark =>
                                mark == BookTrialMark.Absent
                            )
                        )
                    )
                );
            }
        }

        /// <summary>Registers the cabinet books and potential openings.</summary>
        /// <param name="books">The eight movable colored books.</param>
        /// <param name="otherVolumes">Decorative volumes on the shelves.</param>
        /// <param name="openings">Possible openings in reading order.</param>
        /// <param name="pigments">Colors used by the physical covers.</param>
        /// <param name="magic">Shared effect for disappearing books.</param>
        public void Bind(
            PuzzlePiece[] books,
            PuzzlePiece[] otherVolumes,
            BookPlacementSlot[] openings,
            Color[] pigments,
            ParticleSystem magic
        )
        {
            this._books = books;
            this._otherVolumes = otherVolumes;
            this._openings = openings;
            this._pigments = pigments;
            this._magic = magic;
        }

        /// <inheritdoc/>
        public override void SetPlaying(bool playing) =>
            this._playing = playing;

        /// <summary>Checks book identity and physical shelf occupancy.</summary>
        /// <param name="body">The candidate held book.</param>
        /// <param name="slot">The final authored position.</param>
        /// <returns>Whether the hand can use this answer slot.</returns>
        internal bool CanPlaceBook(Rigidbody body, Vector3 slot)
        {
            if (
                !this._playing
                || this.Solved
                || this._rejectFor > 0f
                || this._recheckFor > 0f
                || !body
                || !body.TryGetComponent(out PuzzlePiece piece)
                || Array.IndexOf(this._books, piece) < 0
            )
            {
                return false;
            }

            float range = GameConfiguration.Float(SettingId.Escape_BookSnap);
            return !Occupied(this._books, piece, slot, range * range)
                && !Occupied(this._otherVolumes, piece, slot, range * range);
        }

        /// <inheritdoc/>
        protected override void ResetMechanism(Random random)
        {
            this._random = random;
            this._challenge = null;
            this._chosen = null;
            this._trial = new PuzzlePiece[this._slots.Length];
            this._rejectFor = 0f;
            this._recheckFor = 0f;
            this._magic.Clear();
            this.RefreshChallenge();
            this.RestoreBooks();
            foreach (PuzzlePiece book in this._otherVolumes)
            {
                book.LocateAtHome();
            }
        }

        /// <inheritdoc/>
        protected override void Advance(Transform player, float delta)
        {
            foreach (BookPlacementSlot placement in this._placements)
            {
                placement.Tick(delta);
            }

            foreach (PuzzlePiece book in this._otherVolumes)
            {
                book.Recover();
            }

            if (this.Solved)
            {
                return;
            }

            foreach (PuzzlePiece book in this._books)
            {
                book.Recover();
            }

            if (this._rejectFor > 0f)
            {
                this.UpdateRejection(delta);
            }
            else if (this._recheckFor > 0f)
            {
                this._recheckFor -= delta;
                if (this._recheckFor <= 0f)
                {
                    this.RestoreBooks();
                    CabinetReset.Emit(this._magic, this._books, this._pigments);
                }
            }
            else if (this.ReadShelf())
            {
                this.CheckCombination();
            }
        }

        /// <summary>Checks for a manually deposited prop in the slot.</summary>
        /// <param name="books">The authored row of books to check.</param>
        /// <param name="except">The book currently being aimed.</param>
        /// <param name="slot">The target position.</param>
        /// <param name="rangeSquared">The squared placement tolerance.</param>
        /// <returns>Whether another book is already resting there.</returns>
        private static bool Occupied(
            PuzzlePiece[] books,
            PuzzlePiece except,
            Vector3 slot,
            float rangeSquared
        )
        {
            foreach (PuzzlePiece book in books)
            {
                if (
                    book != except
                    && book.IsSettled
                    && (book.Body.position - slot).sqrMagnitude <= rangeSquared
                )
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Returns a localized name for the printed color.</summary>
        /// <param name="index">The book's stable index.</param>
        /// <returns>The name of its cover pigment.</returns>
        private static string ReadColor(int index) =>
            GameConfiguration.Text(EscapeMechanicConstants.BookColors[index]);

        /// <summary>Starts a new unique challenge and opens its six sockets.</summary>
        private void RefreshChallenge()
        {
            this._challenge = new BookChallenge(this._random, this._challenge);
            this._chosen = CabinetReset.Choose(
                this._openings.Length,
                this._random,
                this._chosen
            );
            for (int i = 0; i < this._openings.Length; i++)
            {
                this._openings[i]
                    .SetOpening(Array.BinarySearch(this._chosen, i) >= 0);
            }

            for (int i = 0; i < this._chosen.Length; i++)
            {
                BookPlacementSlot opening = this._openings[this._chosen[i]];
                this._placements[i] = opening;
                this._slots[i] = opening.Socket;
            }

            this.CluesChanged?.Invoke();
        }

        /// <summary>Seats every colored book back in its upper row.</summary>
        private void RestoreBooks()
        {
            foreach (PuzzlePiece book in this._books)
            {
                book.LocateAtHome();
                book.gameObject.SetActive(true);
            }
        }

        /// <summary>
        /// Samples the physically occupied slots without moving them.
        /// </summary>
        /// <returns>
        /// Whether six distinct released books occupy the openings.
        /// </returns>
        private bool ReadShelf()
        {
            Array.Clear(this._trial, 0, this._trial.Length);
            bool complete = true;
            float radius = GameConfiguration.Float(SettingId.Escape_BookSnap);
            for (int i = 0; i < this._slots.Length; i++)
            {
                BookPlacementSlot placement = this._placements[i];
                if (placement.Moving)
                {
                    complete = false;
                    continue;
                }

                PuzzlePiece book = placement.Parked;
                if (!book)
                {
                    book = this.FindReleasedBook(i, radius * radius);
                    if (book)
                    {
                        placement.SeatReleased(book);
                    }
                }

                this._trial[i] = book;
                complete &= book != null;
            }

            return complete;
        }

        /// <summary>Finds a resting book close to one free opening.</summary>
        /// <param name="opening">The index of the required placement.</param>
        /// <param name="rangeSquared">The squared placement tolerance.</param>
        /// <returns>The closest book still available for the trial.</returns>
        private PuzzlePiece FindReleasedBook(int opening, float rangeSquared)
        {
            PuzzlePiece closest = null;
            float distance = rangeSquared;
            Vector3 slot = this._slots[opening].position;
            foreach (PuzzlePiece book in this._books)
            {
                Vector3 position = book.Body.position;
                float gap = (position - slot).sqrMagnitude;
                if (
                    gap < distance
                    && book.IsSettled
                    && !this._trial.Contains(book)
                    && this.IsNearestOpening(opening, position, gap)
                )
                {
                    closest = book;
                    distance = gap;
                }
            }

            return closest;
        }

        private bool IsNearestOpening(int opening, Vector3 position, float gap)
        {
            // The snap circles can overlap. A released book belongs to the
            // nearest socket even if an earlier socket is still empty.
            for (int i = 0; i < this._slots.Length; i++)
            {
                if (i == opening)
                {
                    continue;
                }

                float distance = (
                    position - this._slots[i].position
                ).sqrMagnitude;
                if (distance < gap || (distance == gap && i < opening))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Locks accepted books or briefly marks a failed attempt.
        /// </summary>
        private void CheckCombination()
        {
            bool correct = this
                ._trial.Select(book => Array.IndexOf(this._books, book))
                .SequenceEqual(this._challenge.Answer);
            for (int i = 0; i < this._trial.Length; i++)
            {
                this._trial[i].Dock(this._slots[i]);
                this._trial[i].ShowResult(correct);
            }

            this.ClearPlacements();
            if (correct)
            {
                this.EarnKey();
                InteractionAudio.Play(
                    WorldCue.BookSolved,
                    this.Key.Body.position
                );
            }
            else
            {
                InteractionAudio.Play(WorldCue.Reject, this._slots[0].position);
                this._rejectFor = GameConfiguration.Float(
                    SettingId.Escape_RejectTime
                );
            }
        }

        /// <summary>Clears the parked books before a state transition.</summary>
        private void ClearPlacements()
        {
            foreach (BookPlacementSlot slot in this._placements)
            {
                slot.Clear();
            }
        }

        /// <summary>Vanishes the books before drawing new openings.</summary>
        /// <param name="delta">Elapsed active time.</param>
        private void UpdateRejection(float delta)
        {
            this._rejectFor -= delta;
            if (this._rejectFor > 0f)
            {
                return;
            }

            CabinetReset.Emit(this._magic, this._books, this._pigments);
            InteractionAudio.Play(
                WorldCue.BookMagic,
                this._magic.transform.position
            );
            foreach (PuzzlePiece book in this._books)
            {
                book.gameObject.SetActive(false);
            }

            this.RefreshChallenge();
            this._recheckFor = GameConfiguration.Float(
                SettingId.Escape_BookRecheck
            );
        }
    }
}
