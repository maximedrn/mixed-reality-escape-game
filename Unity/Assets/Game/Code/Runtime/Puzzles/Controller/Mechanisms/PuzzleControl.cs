namespace Project.Puzzles
{
    using Project.Core.Configuration;
    using Project.Interactions;
    using UnityEngine;

    /// <summary>Tracks one pinched slider, wheel or sprung latch.</summary>
    public sealed class PuzzleControl : HandContact
    {
        [SerializeField]
        private Transform _part;

        [SerializeField]
        private PuzzleMotion _motion;

        [SerializeField]
        private Vector3 _axis;

        [SerializeField]
        private float _travel;

        [SerializeField]
        private PuzzleControl _interlock;

        [SerializeField]
        private GameObject _gripVisual;

        private object _hand;
        private Vector3 _origin;
        private Quaternion _rotation;
        private Vector3 _previous;
        private float _amount;

        /// <summary>Gets the fraction of travel completed.</summary>
        public float Value => this._amount / this._travel;

        /// <summary>Gets a value indicating whether the part is held.</summary>
        public bool Held => this._hand != null;

        /// <inheritdoc/>
        public override GameObject GrabHighlight => this._gripVisual;

        /// <summary>
        /// Gets the latest world position of the pinching hand.
        /// </summary>
        public Vector3 Grip { get; private set; }

        /// <summary>Gets the wrist pose when the grip has tracked it.</summary>
        public Quaternion? Wrist { get; private set; }

        /// <summary>
        /// Gets the rotation used for the visible projection.
        /// </summary>
        public float Degrees => this._amount;

        /// <summary>Registers the visible part of a hold control.</summary>
        /// <param name="visual">The mesh to outline before acquisition.</param>
        public void SetGripVisual(GameObject visual) =>
            this._gripVisual = visual;

        /// <summary>Defines how the part moves in its parent's frame.</summary>
        /// <param name="part">The visible part and contact pivot.</param>
        /// <param name="motion">The constraint on the part.</param>
        /// <param name="axis">The local direction or rotation axis.</param>
        /// <param name="travel">The available meters or degrees.</param>
        /// <param name="interlock">
        /// Optional latch to hold with the other hand.
        /// </param>
        public void Bind(
            Transform part,
            PuzzleMotion motion,
            Vector3 axis,
            float travel,
            PuzzleControl interlock = null
        )
        {
            this._part = part;
            this._motion = motion;
            this._axis = axis.normalized;
            this._travel = travel;
            this._interlock = interlock;
            this.RememberPose();
        }

        /// <inheritdoc/>
        public override bool Accepts(bool pinch) =>
            pinch
            && this.isActiveAndEnabled
            && !this.Held
            && (!this._interlock || this._interlock.Held);

        /// <inheritdoc/>
        public override void Press()
        {
            // This contact is acquired by a sustained pinch.
        }

        /// <inheritdoc/>
        public override bool Begin(object owner, Vector3 point)
        {
            if (!this.Accepts(true))
            {
                return false;
            }

            this._hand = owner;
            this.Grip = point;
            this.Wrist = null;
            this._previous = this.Local(point);
            return true;
        }

        /// <inheritdoc/>
        public override void Track(Vector3 point, Quaternion rotation)
        {
            this.Wrist = rotation;
            this.Slide(point);
        }

        /// <inheritdoc/>
        public override void Slide(Vector3 point)
        {
            if (!this.Held)
            {
                return;
            }

            this.Grip = point;
            if (this._motion == PuzzleMotion.Hold)
            {
                return;
            }

            if (this._interlock && !this._interlock.Held)
            {
                // A failed two-hand attempt cannot be resumed mid-slide.
                this._hand = null;
                this._amount = 0f;
                this.Apply();
                return;
            }

            Vector3 next = this.Local(point);
            float delta =
                this._motion == PuzzleMotion.Turn
                    ? this.Angle(next)
                    : Vector3.Dot(next - this._previous, this._axis);
            this._previous = next;
            this._amount = Mathf.Clamp(this._amount + delta, 0f, this._travel);
            this.Apply();
        }

        /// <inheritdoc/>
        public override void Release(object owner)
        {
            if (ReferenceEquals(this._hand, owner))
            {
                this._hand = null;
                if (this._interlock && this.Value < Goal())
                {
                    this._amount = 0f;
                    this.Apply();
                }
            }
        }

        /// <summary>Tests the travel needed for a pull or slide.</summary>
        /// <returns>Whether the hand reached the end of the action.</returns>
        public bool ReachedEnd() => this.Value >= Goal();

        /// <summary>Tests the actual angle against a selected rune.</summary>
        /// <param name="rune">The target quarter-turn index.</param>
        /// <returns>Whether the dial is aligned.</returns>
        public bool MatchesRune(int rune) =>
            this.MatchesAngle(rune * PuzzleConstants.QuarterTurn);

        /// <summary>Tests the actual angle against the target angle.</summary>
        /// <param name="angle">The authored target in degrees.</param>
        /// <returns>Whether it is within the configured tolerance.</returns>
        public bool MatchesAngle(float angle) =>
            Mathf.Abs(this._amount - angle)
            <= GameConfiguration.Float(SettingId.Puzzle_AngleTolerance);

        /// <summary>
        /// Restores the authored pose and clears the reservation.
        /// </summary>
        public void ResetControl()
        {
            this._hand = null;
            this.Wrist = null;
            this._amount = 0f;
            if (this._motion != PuzzleMotion.Hold)
            {
                this.Apply();
            }
        }

        /// <summary>Retracts an unweighted mechanism over time.</summary>
        /// <param name="distance">Travel allowed in this frame.</param>
        public void ReturnToRest(float distance)
        {
            if (this._amount > 0f)
            {
                this._amount = Mathf.MoveTowards(this._amount, 0f, distance);
                this.Apply();
            }
        }

        /// <summary>Reads the configured end-of-travel tolerance.</summary>
        /// <returns>The fraction of travel required.</returns>
        private static float Goal() =>
            GameConfiguration.Float(SettingId.Puzzle_PullFraction);

        /// <summary>
        /// Captures the authored pose before a hand moves it.
        /// </summary>
        private void Awake()
        {
            if (this._part)
            {
                this.RememberPose();
            }
        }

        /// <summary>
        /// Captures the unmanipulated pose of the moving part.
        /// </summary>
        private void RememberPose()
        {
            this._origin = this._part.localPosition;
            this._rotation = this._part.localRotation;
        }

        /// <summary>
        /// Applies travel in the same frame used by the hand.
        /// </summary>
        private void Apply()
        {
            if (this._motion == PuzzleMotion.Turn)
            {
                this._part.localRotation =
                    Quaternion.AngleAxis(this._amount, this._axis)
                    * this._rotation;
            }
            else
            {
                this._part.localPosition =
                    this._origin + (this._axis * this._amount);
            }
        }

        /// <summary>
        /// Converts a world hand position to the fixed pivot frame.
        /// </summary>
        /// <param name="point">The observed pinch position.</param>
        /// <returns>The pinch position in the part's parent.</returns>
        private Vector3 Local(Vector3 point) =>
            this._part.parent.InverseTransformPoint(point);

        /// <summary>
        /// Measures angle without amplifying motion at the pivot.
        /// </summary>
        /// <param name="next">
        /// The next pinch position in the pivot frame.
        /// </param>
        /// <returns>The signed increment in degrees.</returns>
        private float Angle(Vector3 next)
        {
            Vector3 previousRay = Vector3.ProjectOnPlane(
                this._previous - this._origin,
                this._axis
            );
            Vector3 nextRay = Vector3.ProjectOnPlane(
                next - this._origin,
                this._axis
            );
            float radius = GameConfiguration.Float(SettingId.Puzzle_DialRadius);
            return previousRay.magnitude < radius || nextRay.magnitude < radius
                ? 0f
                : Vector3.SignedAngle(previousRay, nextRay, this._axis);
        }
    }
}
