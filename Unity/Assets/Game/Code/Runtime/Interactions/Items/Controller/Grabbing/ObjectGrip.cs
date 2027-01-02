namespace Project.Interactions
{
    using System;
    using Project.Core.Constants;
    using Project.Interactions.Constants;
    using UnityEngine;

    /// <summary>Recognizes a grip from opposing fingertip pads.</summary>
    public sealed class ObjectGrip : MonoBehaviour
    {
        [SerializeField]
        private Collider _glass;

        [SerializeField]
        private Collider _neck;

        [SerializeField]
        private bool _radialGrip;

        [SerializeField]
        private bool _dropsFromMount;

        [SerializeField]
        private ScrewCapContact _cap;

        [SerializeField]
        private Transform _fingerAnchor;

        [SerializeField]
        private bool _canAimAtSlots;

        [SerializeField]
        private bool _spineGrip;

        [SerializeField]
        private Vector3 _palmContactOffset;

        /// <summary>
        /// Gets a value indicating whether a hand owns this item.
        /// </summary>
        public bool IsHeld { get; internal set; }

        /// <summary>
        /// Gets a value indicating whether the neck is open.
        /// </summary>
        public bool IsOpen => !this._cap || this._cap.IsOpen;

        /// <summary>
        /// Gets a value indicating whether a docked item falls when released.
        /// </summary>
        public bool DropsFromMount => this._dropsFromMount;

        /// <summary>Gets the separately manipulable stopper, if any.</summary>
        internal ScrewCapContact Cap => this._cap;

        /// <summary>Gets a value indicating whether the item can use slots.</summary>
        internal bool CanAimAtSlots => this._canAimAtSlots;

        /// <summary>Gets the pickup cue matching the physical grip.</summary>
        internal WorldCue PickupCue =>
            this._spineGrip ? WorldCue.BookLift : WorldCue.Grip;

        /// <summary>Gets a value indicating whether the hand seats a spine.</summary>
        internal bool SeatsSpine => this._spineGrip;

        /// <summary>Registers the body and its optional cap.</summary>
        /// <param name="glass">The glass contact surface.</param>
        /// <param name="cap">The control on the lid.</param>
        /// <param name="radial">Whether pads wrap a tall handle.</param>
        /// <param name="mounted">
        /// Whether the prop starts in a wall bracket.
        /// </param>
        public void Bind(
            Collider glass,
            ScrewCapContact cap = null,
            bool radial = false,
            bool mounted = false
        )
        {
            this._glass = glass;
            this._radialGrip = radial;
            this._dropsFromMount = mounted;
            this._cap = cap;
        }

        /// <summary>
        /// Replaces coarse bounds with a shaped contact surface.
        /// </summary>
        /// <param name="surface">The primary grip collider.</param>
        /// <param name="neck">An additional narrow surface, if present.</param>
        public void Refine(Collider surface, Collider neck = null)
        {
            this._glass = surface;
            this._neck = neck;
        }

        /// <summary>Tests the virtual pads around this one collider.</summary>
        /// <param name="tips">Contact pads in thumb-first order.</param>
        /// <param name="padRadius">Contact radius in meters.</param>
        /// <param name="expected">The predicted held pose this frame.</param>
        /// <returns>Whether opposing pads secure a grip.</returns>
        public bool CanHold(
            ReadOnlySpan<Vector3> tips,
            float padRadius,
            Pose? expected = null
        )
        {
            if (tips.Length != HandItemConstants.FingertipCount)
            {
                return false;
            }

            return this.Wraps(this._glass, tips, padRadius, expected)
                || this.Wraps(this._neck, tips, padRadius, expected);
        }

        /// <summary>
        /// Tests the two pads against the same physical surface.
        /// </summary>
        /// <param name="tips">Thumb-first array of fingertip positions.</param>
        /// <param name="margin">Largest contact distance in metres.</param>
        /// <returns>Whether both pads physically reach this item.</returns>
        public bool CanPinch(ReadOnlySpan<Vector3> tips, float margin)
        {
            float squared = margin * margin;
            return tips.Length >= UnitConstants.DiameterFactor
                && (
                    Touches(this._glass, tips[0], squared)
                    || Touches(this._neck, tips[0], squared)
                )
                && (
                    Touches(this._glass, tips[1], squared)
                    || Touches(this._neck, tips[1], squared)
                );
        }

        /// <summary>Binds a precise finger contact on the held prop.</summary>
        /// <param name="anchor">The physical point and forward axis.</param>
        public void BindFingerAnchor(Transform anchor) =>
            this._fingerAnchor = anchor;

        /// <summary>Binds a spine so the book sits across the fingertips.</summary>
        /// <param name="anchor">The center of the binding between both covers.</param>
        public void BindSpineGrip(Transform anchor)
        {
            this.BindFingerAnchor(anchor);
            this._spineGrip = true;
        }

        /// <summary>Enables aiming at compatible destinations while held.</summary>
        public void EnableSlotPlacement() => this._canAimAtSlots = true;

        /// <summary>
        /// Allows a resting tabletop item to drop after pickup.
        /// </summary>
        public void ReleaseFromRest() => this._dropsFromMount = true;

        /// <summary>Returns the cap to the closed pose.</summary>
        public void ResetCap()
        {
            if (this._cap)
            {
                this._cap.ResetForSession();
            }
        }

        /// <summary>Gets the authored finger contact in body space.</summary>
        /// <param name="contact">
        /// The contact in the item's rotation frame.
        /// </param>
        /// <returns>Whether this prop uses a finger contact.</returns>
        internal bool TryFingerAnchor(out Pose contact)
        {
            contact = default;
            if (!this._fingerAnchor)
            {
                return false;
            }

            Quaternion inverse = Quaternion.Inverse(this.transform.rotation);
            contact = new Pose(
                inverse
                    * (this._fingerAnchor.position - this.transform.position),
                inverse * this._fingerAnchor.rotation
            );
            return true;
        }

        /// <summary>Finds the center of the main gripping surface.</summary>
        /// <returns>The offset in the item's rotation frame.</returns>
        internal Vector3 GripCenter()
        {
            Vector3 center = this._glass
                ? this._glass.bounds.center
                : this.transform.position;
            Vector3 offset = this.transform.TransformVector(
                this._palmContactOffset
            );
            return Quaternion.Inverse(this.transform.rotation)
                * (center + offset - this.transform.position);
        }

        /// <summary>Finds the axis from the grip center to the cap.</summary>
        /// <param name="center">Grip center relative to the object.</param>
        /// <param name="axis">Direction toward the closed cap position.</param>
        /// <returns>Whether the object has a bottle cap.</returns>
        internal bool TryCapAxis(Vector3 center, out Vector3 axis)
        {
            axis = Vector3.zero;
            if (!this._cap)
            {
                return false;
            }

            // The contact frame stays at the neck when the cork is removed.
            axis =
                (
                    Quaternion.Inverse(this.transform.rotation)
                    * (this._cap.transform.position - this.transform.position)
                ) - center;
            return axis.sqrMagnitude > 0f;
        }

        /// <summary>Tests one finger against a specific collider.</summary>
        /// <param name="surface">The item contact surface.</param>
        /// <param name="tip">The finger-pad center in world space.</param>
        /// <param name="radiusSquared">Squared finger-pad radius.</param>
        /// <returns>Whether the finger reaches the shape.</returns>
        private static bool Touches(
            Collider surface,
            Vector3 tip,
            float radiusSquared
        ) =>
            surface
            && float.IsFinite(tip.sqrMagnitude)
            && (surface.ClosestPoint(tip) - tip).sqrMagnitude <= radiusSquared;

        /// <summary>
        /// Tests a wrap against the selected piece of geometry.
        /// </summary>
        /// <param name="surface">Primary body or narrow neck.</param>
        /// <param name="tips">Finger pads in world space.</param>
        /// <param name="padRadius">
        /// Tolerance of the physical finger pads.
        /// </param>
        /// <param name="expected">Pose predicted for a held object.</param>
        /// <returns>Whether opposing pads grip this collider.</returns>
        private bool Wraps(
            Collider surface,
            ReadOnlySpan<Vector3> tips,
            float padRadius,
            Pose? expected
        )
        {
            if (!surface)
            {
                return false;
            }

            Transform frame = this.transform;
            Vector3 reference = expected?.position ?? frame.position;
            Quaternion correction = expected.HasValue
                ? frame.rotation * Quaternion.Inverse(expected.Value.rotation)
                : Quaternion.identity;
            Vector3 axis = frame.up;
            Vector3 center = surface.bounds.center;
            Vector3 thumb =
                frame.position + (correction * (tips[0] - reference));
            float radiusSquared = padRadius * padRadius;
            if (!Touches(surface, thumb, radiusSquared))
            {
                return false;
            }

            // A cylinder is wrapped across its width. Flat objects can
            // also be picked up by opposing pads across their top and bottom.
            Vector3 side = this.ContactSide(thumb - center, axis);
            for (int i = 1; i < tips.Length; i++)
            {
                Vector3 tip =
                    frame.position + (correction * (tips[i] - reference));
                if (
                    Touches(surface, tip, radiusSquared)
                    && Vector3.Dot(side, this.ContactSide(tip - center, axis))
                        < 0f
                )
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Measures the direction of a pad from the center.</summary>
        /// <param name="offset">Pad position relative to the body.</param>
        /// <param name="axis">The long axis of the body.</param>
        /// <returns>The direction used to test opposition.</returns>
        private Vector3 ContactSide(Vector3 offset, Vector3 axis) =>
            this._radialGrip ? Vector3.ProjectOnPlane(offset, axis) : offset;
    }
}
