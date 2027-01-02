namespace Project.Puzzles
{
    using Project.Core.Configuration;
    using Project.Interactions;
    using UnityEngine;

    /// <summary>A grab-ready piece with a recoverable authored home.</summary>
    public sealed class PuzzlePiece : MonoBehaviour
    {
        [SerializeField]
        private Rigidbody _body;

        [SerializeField]
        private Collider _shape;

        [SerializeField]
        private Vector3 _home;

        [SerializeField]
        private Quaternion _rotation;

        [SerializeField]
        private Transform _frame;

        [SerializeField]
        private GameObject _accepted;

        [SerializeField]
        private GameObject _rejected;

        [SerializeField]
        private Collider _supportEnvelope;

        [SerializeField]
        private bool _restOnShelf;

        private GrabBoundary _boundary;
        private Transform _recovery;

        /// <summary>
        /// Gets the body moved by the common hand controller.
        /// </summary>
        public Rigidbody Body => this._body;

        /// <summary>
        /// Gets a value indicating whether the piece can dock.
        /// </summary>
        public bool IsSettled =>
            this.gameObject.activeInHierarchy
            && !this._body.isKinematic
            && this._body.linearVelocity.magnitude
                <= GameConfiguration.Float(SettingId.Puzzle_SnapSpeed);

        /// <summary>
        /// Assigns the authoring pose and optional outline geometry.
        /// </summary>
        /// <param name="body">The physical grab body.</param>
        /// <param name="shape">The main grabbing collider.</param>
        /// <param name="accepted">The successful outline.</param>
        /// <param name="rejected">The failed outline.</param>
        public void Bind(
            Rigidbody body,
            Collider shape,
            GameObject accepted = null,
            GameObject rejected = null
        )
        {
            this._body = body;
            this._shape = shape;
            this._accepted = accepted;
            this._rejected = rejected;
            this._home = this.transform.localPosition;
            this._rotation = this.transform.localRotation;
            this._frame = this.transform.parent;
        }

        /// <summary>
        /// Allows the piece to occupy a scanned shelf interior.
        /// </summary>
        /// <param name="envelope">
        /// The outer collider used for navigation.
        /// </param>
        public void IgnoreSupport(Collider envelope) =>
            this._supportEnvelope = envelope;

        /// <summary>
        /// Keeps the starting book still until a hand picks it up.
        /// </summary>
        public void RestOnShelf()
        {
            this._restOnShelf = true;
            this._body.isKinematic = true;
        }

        /// <summary>Checks the released part against a socket center.</summary>
        /// <param name="socket">The target world-space pose.</param>
        /// <returns>Whether the piece fits.</returns>
        public bool Fits(Transform socket) =>
            this.IsSettled
            && Vector3.Distance(this._body.position, socket.position)
                <= GameConfiguration.Float(SettingId.Puzzle_SnapDistance);

        /// <summary>Positions and locks the part in its socket.</summary>
        /// <param name="socket">The final socket pose.</param>
        public void Dock(Transform socket) =>
            this.Dock(socket.position, socket.rotation);

        /// <summary>
        /// Returns a docked object to the physics simulation.
        /// </summary>
        /// <param name="velocity">Gentle release away from the slot.</param>
        public void ReleaseFromSocket(Vector3 velocity)
        {
            this.SetOutlines(false, false);
            this._shape.enabled = true;
            this.ApplyShelfClearance();
            this._body.isKinematic = false;
            this._body.linearVelocity = velocity;
            this._body.angularVelocity = Vector3.zero;
        }

        /// <summary>Displays the authored success or failure outline.</summary>
        /// <param name="correct">Whether placement was accepted.</param>
        public void ShowResult(bool correct) =>
            this.SetOutlines(correct, !correct);

        /// <summary>
        /// Restores the authored position and clears all feedback.
        /// </summary>
        public void LocateAtHome()
        {
            this.transform.SetParent(this._frame, true);
            this._recovery = null;
            this.LocateAt(
                this._frame.TransformPoint(this._home),
                this._frame.rotation * this._rotation
            );
            if (this._restOnShelf)
            {
                this._body.isKinematic = true;
            }

            if (this.TryGetComponent(out VialLiquid liquid))
            {
                liquid.Refill();
            }

            if (this.TryGetComponent(out ObjectGrip vial))
            {
                vial.ResetCap();
            }
        }

        /// <summary>
        /// Assigns a randomized recovery location for this run.
        /// </summary>
        /// <param name="marker">
        /// The authored location selected by the puzzle.
        /// </param>
        public void LocateAtMarker(Transform marker)
        {
            this.LocateAtHome();
            this._recovery = marker;
            this.LocateAt(marker.position, marker.rotation);
        }

        /// <summary>Restores the piece at a new position in the room.</summary>
        /// <param name="point">The position in world space.</param>
        /// <param name="orientation">The orientation in world space.</param>
        public void LocateAt(Vector3 point, Quaternion orientation)
        {
            this.ReleaseFromSocket(Vector3.zero);
            this.transform.SetPositionAndRotation(point, orientation);
            this._body.position = point;
            this._body.rotation = orientation;
        }

        /// <summary>
        /// Returns props that fell or left their physical allowance.
        /// </summary>
        public void Recover()
        {
            if (this._body.isKinematic || !this.gameObject.activeInHierarchy)
            {
                return;
            }

            Vector3 home = this._recovery
                ? this._recovery.position
                : this._frame.TransformPoint(this._home);
            float drop = GameConfiguration.Float(SettingId.Puzzle_RecoveryDrop);
            float radius = this._boundary
                ? this._boundary.Radius
                : GameConfiguration.Float(SettingId.Puzzle_RecoveryRadius);
            Vector3 center = this._boundary ? this._boundary.Center : home;
            Vector3 offset = this._body.position - center;
            if (this._boundary)
            {
                offset.y = 0f;
                drop += this._boundary.Radius;
            }

            if (
                this._body.position.y < home.y - drop
                || offset.sqrMagnitude > radius * radius
            )
            {
                if (this._recovery)
                {
                    this.LocateAt(
                        this._recovery.position,
                        this._recovery.rotation
                    );
                }
                else
                {
                    this.LocateAtHome();
                }
            }
        }

        /// <summary>
        /// Keeps a piece fixed while a docking motion moves it.
        /// </summary>
        /// <param name="position">
        /// The current world position of the piece.
        /// </param>
        /// <param name="rotation">
        /// The current world orientation of the piece.
        /// </param>
        internal void Dock(Vector3 position, Quaternion rotation)
        {
            if (!this._body.isKinematic)
            {
                this._body.linearVelocity = Vector3.zero;
                this._body.angularVelocity = Vector3.zero;
                this._body.isKinematic = true;
            }

            this._body.position = position;
            this._body.rotation = rotation;
            this._shape.enabled = false;
        }

        /// <summary>Captures the restricted grab policy if present.</summary>
        private void Awake() => this.TryGetComponent(out this._boundary);

        /// <summary>
        /// Reapplies clearance when a stored item becomes active.
        /// </summary>
        private void OnEnable() => this.ApplyShelfClearance();

        /// <summary>
        /// Keeps the navigation box out of the book's physics.
        /// </summary>
        private void ApplyShelfClearance()
        {
            if (
                this._supportEnvelope
                && this._shape
                && this.gameObject.activeInHierarchy
                && this._shape.enabled
            )
            {
                Physics.IgnoreCollision(this._shape, this._supportEnvelope);
            }
        }

        /// <summary>
        /// Shows or hides the two independent outline layers.
        /// </summary>
        /// <param name="accepted">Whether to display the green layer.</param>
        /// <param name="rejected">Whether to display the red layer.</param>
        private void SetOutlines(bool accepted, bool rejected)
        {
            if (this._accepted)
            {
                this._accepted.SetActive(accepted);
            }

            if (this._rejected)
            {
                this._rejected.SetActive(rejected);
            }
        }
    }
}
