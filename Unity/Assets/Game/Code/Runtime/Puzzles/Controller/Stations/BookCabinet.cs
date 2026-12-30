namespace Project.Puzzles
{
    using System;
    using System.Linq;
    using Project.Core.Configuration;
    using Project.Interactions;
    using TMPro;
    using UnityEngine;
    using Random = System.Random;

    /// <summary>
    /// Accepts four numbered books on one shared answer shelf.
    /// </summary>
    public sealed class BookCabinet : EscapeMechanism
    {
        [SerializeField]
        private PuzzlePiece[] _books;

        [SerializeField]
        private PuzzlePiece[] _otherVolumes;

        [SerializeField]
        private Transform[] _slots;

        [SerializeField]
        private PuzzleReveal _drawer;

        private BookChallenge _challenge;
        private PuzzlePiece[] _trial;
        private float _rejectFor;
        private float _recheckFor;
        private bool _awaitingDrawer;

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
                                clue.Trial.Select(i => ReadMark(i))
                            ),
                            clue.Exact,
                            clue.Elsewhere,
                            clue.Absent
                        )
                    )
                );
            }
        }

        /// <summary>
        /// Registers the cabinet shelf and articulated drawer.
        /// </summary>
        /// <param name="books">The pieces in motif index order.</param>
        /// <param name="otherVolumes">Unmarked volumes on the shelves.</param>
        /// <param name="slots">The four positions read left to right.</param>
        /// <param name="drawer">The compartment hiding the key.</param>
        public void Bind(
            PuzzlePiece[] books,
            PuzzlePiece[] otherVolumes,
            Transform[] slots,
            PuzzleReveal drawer
        )
        {
            this._books = books;
            this._otherVolumes = otherVolumes;
            this._slots = slots;
            this._drawer = drawer;
            this._trial = new PuzzlePiece[slots.Length];
        }

        /// <inheritdoc/>
        protected override void ResetMechanism(Random random)
        {
            this._challenge = new BookChallenge(random);
            this._trial = new PuzzlePiece[this._slots.Length];
            this._rejectFor = 0f;
            this._recheckFor = 0f;
            this._awaitingDrawer = false;
            this._drawer.Close();
            foreach (PuzzlePiece book in this._books)
            {
                book.LocateAtHome();
            }

            foreach (PuzzlePiece book in this._otherVolumes)
            {
                book.LocateAtHome();
            }
        }

        /// <inheritdoc/>
        protected override void Advance(Transform player, float delta)
        {
            foreach (PuzzlePiece book in this._otherVolumes)
            {
                book.Recover();
            }

            if (this.Solved)
            {
                return;
            }

            if (this._awaitingDrawer)
            {
                if (this._drawer.IsOpen)
                {
                    this.EarnKey();
                }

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
            }
            else if (this.ReadShelf())
            {
                this.CheckCombination();
            }
        }

        /// <summary>Returns the same mark for the book and its clues.</summary>
        /// <param name="index">The book's stable index.</param>
        /// <returns>The displayed mark.</returns>
        private static string ReadMark(int index) =>
            GameConfiguration.Text(EscapeMechanicConstants.BookMarks[index]);

        /// <summary>
        /// Applies the selected language to the physical spines.
        /// </summary>
        private void Awake()
        {
            if (this._books == null)
            {
                return;
            }

            for (int i = 0; i < this._books.Length; i++)
            {
                TMP_Text spine = this._books[i]
                    .GetComponentInChildren<TMP_Text>(true);
                if (spine)
                {
                    spine.text = ReadMark(i);
                }
            }
        }

        /// <summary>
        /// Samples the physically occupied slots without moving them.
        /// </summary>
        /// <returns>
        /// Whether four distinct released books are on the shelf.
        /// </returns>
        private bool ReadShelf()
        {
            Array.Clear(this._trial, 0, this._trial.Length);
            for (int i = 0; i < this._slots.Length; i++)
            {
                Transform slot = this._slots[i];
                PuzzlePiece closest = null;
                float distance = GameConfiguration.Float(
                    SettingId.Escape_BookSnap
                );
                foreach (PuzzlePiece book in this._books)
                {
                    float gap = Vector3.Distance(
                        book.Body.position,
                        slot.position
                    );
                    if (
                        gap < distance
                        && book.IsSettled
                        && !this._trial.Contains(book)
                    )
                    {
                        closest = book;
                        distance = gap;
                    }
                }

                if (!closest)
                {
                    return false;
                }

                this._trial[i] = closest;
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

            if (correct)
            {
                this._drawer.Open();
                this._awaitingDrawer = true;
            }
            else
            {
                InteractionAudio.Play(WorldCue.Reject, this._slots[0].position);
                this._rejectFor = GameConfiguration.Float(
                    SettingId.Escape_RejectTime
                );
            }
        }

        /// <summary>
        /// Gently ejects red books after the readable feedback.
        /// </summary>
        /// <param name="delta">Elapsed active time.</param>
        private void UpdateRejection(float delta)
        {
            this._rejectFor -= delta;
            if (this._rejectFor <= 0f)
            {
                Vector3 speed =
                    -this.transform.forward
                    * GameConfiguration.Float(SettingId.Escape_BookEject);
                foreach (PuzzlePiece book in this._trial)
                {
                    book.ReleaseFromSocket(speed);
                }

                // Let the ejected books leave the shelf's capture range.
                this._recheckFor = GameConfiguration.Float(
                    SettingId.Escape_BookRecheck
                );
            }
        }
    }
}
