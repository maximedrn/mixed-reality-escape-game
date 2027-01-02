namespace Project.Puzzles
{
    using Project.Core.Configuration;
    using Project.Interactions;
    using UnityEngine;

    /// <summary>A marked book parking place on the answer shelf.</summary>
    public sealed class BookPlacementSlot : HandPlacementTarget
    {
        [SerializeField]
        private BookCabinet _cabinet;

        [SerializeField]
        private Transform _socket;

        [SerializeField]
        private GameObject _backfill;

        private PuzzlePiece _book;
        private ObjectGrip _grip;
        private ItemGrabOutline _outline;
        private Vector3 _from;
        private Quaternion _rotation;
        private float _duration;
        private float _elapsed;

        /// <summary>Gets a value indicating whether a book is arriving.</summary>
        internal bool Moving => this._book && this._elapsed < this._duration;

        /// <summary>Gets the book parked here and still available to grab.</summary>
        internal PuzzlePiece Parked =>
            this._book
            && !this.Moving
            && !this._grip.IsHeld
            && this._book.Body.isKinematic
                ? this._book
                : null;

        /// <summary>Gets the physical book pose in the opening.</summary>
        internal Transform Socket => this._socket;

        /// <summary>Binds the aimed plate to its physical book pose.</summary>
        /// <param name="cabinet">The puzzle that validates the placement.</param>
        /// <param name="socket">The final position and rotation of the book.</param>
        /// <param name="backfill">The decorative book closing this opening.</param>
        public void Bind(
            BookCabinet cabinet,
            Transform socket,
            GameObject backfill
        )
        {
            this._cabinet = cabinet;
            this._socket = socket;
            this._backfill = backfill;
            this.SetOpening(false);
        }

        /// <inheritdoc/>
        public override bool CanAccept(Rigidbody body) =>
            this.isActiveAndEnabled
            && !this.Moving
            && !this.Parked
            && this._cabinet.CanPlaceBook(body, this._socket.position);

        /// <inheritdoc/>
        public override void Place(Rigidbody body)
        {
            if (!this.CanAccept(body))
            {
                return;
            }

            this._book = body.GetComponent<PuzzlePiece>();
            this._grip = body.GetComponent<ObjectGrip>();
            this._from = this._socket.InverseTransformPoint(body.position);
            this._rotation =
                Quaternion.Inverse(this._socket.rotation) * body.rotation;
            float speed = GameConfiguration.Float(
                SettingId.Ui_Hands_LaserReelSpeed
            );
            this._duration = this._from.magnitude / speed;
            this._elapsed = 0f;
            if (this.Moving)
            {
                this._book.Dock(body.position, body.rotation);
            }
            else
            {
                this.Seat();
            }
        }

        /// <inheritdoc/>
        public override void SetAimed(bool aimed)
        {
            if (aimed)
            {
                this._outline = ItemGrabOutline.For(this.gameObject);
                this._outline.Show();
            }
            else if (this._outline)
            {
                this._outline.Hide();
            }
        }

        /// <summary>Shows either a free opening or its shelf volume.</summary>
        /// <param name="open">Whether this opening is part of the trial.</param>
        internal void SetOpening(bool open)
        {
            this.Clear();
            this.SetAimed(false);
            this._backfill.SetActive(!open);
            this.gameObject.SetActive(open);
        }

        /// <summary>Moves the book along the shelf's local frame.</summary>
        /// <param name="delta">Time in the active game.</param>
        internal void Tick(float delta)
        {
            if (!this.Moving)
            {
                if (!this.Parked)
                {
                    this.Clear();
                }

                return;
            }

            this._elapsed += delta;
            if (this._elapsed >= this._duration)
            {
                this.Seat();
                return;
            }

            float t = Mathf.SmoothStep(0f, 1f, this._elapsed / this._duration);
            Vector3 local = Vector3.Lerp(this._from, Vector3.zero, t);
            Quaternion rotation = Quaternion.Slerp(
                this._rotation,
                Quaternion.identity,
                t
            );
            this._book.Dock(
                this._socket.TransformPoint(local),
                this._socket.rotation * rotation
            );
        }

        /// <summary>Seats a book the player physically placed by hand.</summary>
        /// <param name="book">The settled volume inside this opening.</param>
        internal void SeatReleased(PuzzlePiece book)
        {
            this._book = book;
            this._grip = book.GetComponent<ObjectGrip>();
            this._duration = this._elapsed = 0f;
            this.Seat();
        }

        /// <summary>Forgets the book when the cabinet resets or locks.</summary>
        internal void Clear()
        {
            this._book = null;
            this._grip = null;
        }

        /// <summary>Leaves the book stable and available for correction.</summary>
        private void Seat()
        {
            this._book.LocateAt(this._socket.position, this._socket.rotation);
            this._book.Body.isKinematic = true;
            InteractionAudio.Play(WorldCue.BookSeat, this._socket.position);
        }
    }
}
