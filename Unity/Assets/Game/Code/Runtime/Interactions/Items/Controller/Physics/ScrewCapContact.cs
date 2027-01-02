namespace Project.Interactions
{
    using System;
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using UnityEngine;

    /// <summary>A threaded cap that releases when opened.</summary>
    public sealed class ScrewCapContact : HandContact
    {
        [SerializeField]
        private Transform _cap;

        [SerializeField]
        private Rigidbody _vial;

        [SerializeField]
        private Transform _releaseFrame;

        private Transform _neck;
        private Bounds _shape;
        private Vector3 _rest;
        private Vector3 _scale;
        private Quaternion _rotation;
        private Rigidbody _loose;
        private object _hand;
        private Quaternion? _wrist;
        private float _angle;
        private float _steadyAngle;
        private float _assistAt;
        private bool _assisting;
        private float _pullStart;
        private Vector3 _detachedOffset;
        private Vector3 _pinch;

        /// <summary>
        /// Gets a value indicating whether the thread is clear.
        /// </summary>
        public bool IsOpen { get; private set; }

        /// <inheritdoc/>
        public override GameObject GrabHighlight => this._cap.gameObject;

        /// <summary>Assigns the cap and the glass it is screwed onto.</summary>
        /// <param name="cap">The model of the moving stopper.</param>
        /// <param name="vial">The supported bottle body.</param>
        public void Bind(Transform cap, Rigidbody vial)
        {
            this._cap = cap;
            this._vial = vial;
        }

        /// <summary>Keeps loose caps with a movable fixture.</summary>
        /// <param name="frame">The fixture's unscaled physics frame.</param>
        public void BindReleaseFrame(Transform frame) =>
            this._releaseFrame = frame;

        /// <inheritdoc/>
        public override bool Accepts(bool pinch) =>
            pinch
            && this.isActiveAndEnabled
            && this._hand == null
            && !this._assisting
            && !this.IsOpen
            && this.VialIsSupported();

        /// <summary>
        /// Requires both fingertip pads on the stopper itself.
        /// </summary>
        /// <param name="pads">The tracked fingertip positions.</param>
        /// <param name="point">Fallback contact for a desktop sample.</param>
        /// <returns>Whether contact can start rotating the thread.</returns>
        public bool CanTouch(ReadOnlySpan<Vector3> pads, Vector3 point)
        {
            float margin = GameConfiguration.Float(
                SettingId.Ui_Hands_CapContactRadius
            );
            return pads.Length >= UnitConstants.DiameterFactor
                ? this.Gap(pads[0]) <= margin && this.Gap(pads[1]) <= margin
                : this.Gap(point) <= margin;
        }

        /// <summary>
        /// Prevents continued rotation away from the closed cap.
        /// </summary>
        /// <param name="point">The observed pinch position.</param>
        /// <returns>Whether the hand is still at the thread.</returns>
        public bool WithinReach(Vector3 point)
        {
            if (this.IsOpen)
            {
                return this._hand != null;
            }

            float margin = GameConfiguration.Float(
                SettingId.Ui_Hands_CapRetention
            );
            if (this.Gap(point) <= margin)
            {
                return true;
            }

            // An owned cap can travel up its thread between hand samples.
            Vector3 offset = point - this._cap.position;
            Vector3 side = Vector3.ProjectOnPlane(offset, this._neck.up);
            float travel = GameConfiguration.Float(SettingId.Escape_CapPull);
            float lift = this.Height(point) - this._pullStart;
            return this._hand != null
                && Vector3.Dot(offset, this._neck.up) > 0f
                && lift <= travel + margin
                && side.sqrMagnitude <= margin * margin;
        }

        /// <inheritdoc/>
        public override void Press()
        {
            // Only a sustained pinch drives the thread.
        }

        /// <inheritdoc/>
        public override bool Begin(object owner, Vector3 point)
        {
            if (!this.Accepts(true) || !this.CanTouch(default, point))
            {
                return false;
            }

            this._hand = owner;
            this._wrist = null;
            this._pullStart = this.Height(point);
            this.DeferAssist();
            return true;
        }

        /// <inheritdoc/>
        public override void Slide(Vector3 point)
        {
            if (this._hand == null || !this.WithinReach(point))
            {
                return;
            }

            if (this.IsOpen)
            {
                this.FollowPinch(point);
                return;
            }

            if (!this._assisting)
            {
                this.Turn(Quaternion.identity, point);
            }
        }

        /// <inheritdoc/>
        public override void Track(Vector3 point, Quaternion rotation)
        {
            if (this._hand == null || !this.WithinReach(point))
            {
                return;
            }

            if (this.IsOpen)
            {
                this.FollowPinch(point);
                return;
            }

            Quaternion relative =
                Quaternion.Inverse(this._neck.rotation) * rotation;
            Quaternion? previous = this._wrist;
            this._wrist = relative;
            if (previous.HasValue && !this._assisting)
            {
                this.Turn(relative * Quaternion.Inverse(previous.Value), point);
            }
        }

        /// <inheritdoc/>
        public override void Release(object owner)
        {
            if (!ReferenceEquals(this._hand, owner))
            {
                return;
            }

            this._hand = null;
            this._wrist = null;
            if (this.IsOpen)
            {
                this.DropCap(this._pinch);
            }
        }

        /// <summary>Closes the bottle and retrieves its cap.</summary>
        public void ResetForSession()
        {
            this._hand = null;
            this._wrist = null;
            this._angle = 0f;
            this._steadyAngle = 0f;
            this._assistAt = 0f;
            this._assisting = false;
            this.IsOpen = false;
            if (!this._neck)
            {
                // Inactive vials may not have run Awake yet.
                return;
            }

            if (this._loose)
            {
                this._loose.gameObject.SetActive(false);
            }

            this._cap.SetParent(this._neck, false);
            this._cap.SetLocalPositionAndRotation(this._rest, this._rotation);
            this._cap.localScale = this._scale;
        }

        /// <summary>Captures the original lid transform for retries.</summary>
        private void Awake()
        {
            this._neck = this._cap.parent;
            this._shape = this._cap.GetComponent<Renderer>().localBounds;
            this._rest = this._cap.localPosition;
            this._scale = this._cap.localScale;
            this._rotation = this._cap.localRotation;
        }

        /// <summary>Cleans up the loose cap.</summary>
        private void OnDestroy()
        {
            if (this._cap && !this._cap.parent)
            {
                Destroy(this._cap.gameObject);
            }

            if (this._loose)
            {
                Destroy(this._loose.gameObject);
            }
        }

        /// <summary>
        /// Finishes unscrewing after the player's hand stops.
        /// </summary>
        private void Update()
        {
            if (
                this.IsOpen
                || this._angle
                    < GameConfiguration.Float(SettingId.Escape_CapAssistStart)
                || Time.time < this._assistAt
                || !this.VialIsSupported()
            )
            {
                return;
            }

            this._assisting = true;
            float travel = GameConfiguration.Float(SettingId.Escape_CapTurn);
            float speed = GameConfiguration.Float(
                SettingId.Escape_CapAssistSpeed
            );
            this._angle = Mathf.MoveTowards(
                this._angle,
                travel,
                speed * Time.deltaTime
            );
            this.PoseThread(travel);
            if (this._angle >= travel)
            {
                this.IsOpen = true;
                this._hand = null;
                this._wrist = null;
                this._cap.position +=
                    this._neck.up
                    * GameConfiguration.Float(SettingId.Escape_CapRadius);
                this.DropCap(this._cap.position);
                InteractionAudio.Play(WorldCue.Latch, this._cap.position);
            }
        }

        /// <summary>
        /// Lets a continuing wrist turn complete the opening.
        /// </summary>
        private void DeferAssist()
        {
            this._steadyAngle = this._angle;
            this._assistAt =
                Time.time
                + GameConfiguration.Float(SettingId.Escape_CapAssistDelay);
        }

        /// <summary>Applies wrist twist along the cap's thread.</summary>
        /// <param name="delta">Wrist twist in neck space.</param>
        /// <param name="point">The controlled pinch position.</param>
        private void Turn(Quaternion delta, Vector3 point)
        {
            // The thread only responds to twist about the neck axis.
            float degrees =
                Mathf.Atan2(delta.y, delta.w)
                * Mathf.Rad2Deg
                * UnitConstants.DiameterFactor;
            float drift = GameConfiguration.Float(SettingId.Escape_CapStep);
            float travel = GameConfiguration.Float(SettingId.Escape_CapTurn);
            float frame = Mathf.Clamp(
                Mathf.DeltaAngle(0f, degrees),
                -drift,
                drift
            );
            this._angle = Mathf.Clamp(this._angle - frame, 0f, travel);
            float lift = Mathf.Max(0f, this.Height(point) - this._pullStart);
            float distance = GameConfiguration.Float(SettingId.Escape_CapPull);
            float assisted = lift * travel / distance;
            this._angle = Mathf.Min(travel, Mathf.Max(this._angle, assisted));
            if (
                Mathf.Abs(this._angle - this._steadyAngle)
                >= GameConfiguration.Float(SettingId.Escape_CapAssistStart)
            )
            {
                this.DeferAssist();
            }

            this.PoseThread(travel);
            if (this._angle >= travel)
            {
                this.IsOpen = true;
                this._detachedOffset = this._cap.position - point;
                this._cap.SetParent(null, true);
                this.FollowPinch(point);
                InteractionAudio.Play(WorldCue.Latch, this._cap.position);
            }
        }

        /// <summary>Positions the lid along its physical thread.</summary>
        /// <param name="travel">
        /// Full rotation of the thread, in degrees.
        /// </param>
        private void PoseThread(float travel)
        {
            float rise = GameConfiguration.Float(SettingId.Decor_CorkTravel);
            Vector3 thread = this._neck.InverseTransformVector(
                this._neck.up * (rise * this._angle / travel)
            );
            this._cap.SetLocalPositionAndRotation(
                this._rest + thread,
                Quaternion.AngleAxis(-this._angle, Vector3.up) * this._rotation
            );
        }

        /// <summary>Follows the pinch after detachment.</summary>
        /// <param name="point">The controlled pinch position.</param>
        private void FollowPinch(Vector3 point)
        {
            this._pinch = point;
            this._cap.position = point + this._detachedOffset;
        }

        /// <summary>
        /// Measures distance to the cork in its current pose.
        /// </summary>
        /// <param name="point">A fingertip position in world space.</param>
        /// <returns>Distance to the stopper surface in metres.</returns>
        private float Gap(Vector3 point)
        {
            Vector3 local = this._cap.InverseTransformPoint(point);
            Vector3 surface = this._cap.TransformPoint(
                this._shape.ClosestPoint(local)
            );
            return Vector3.Distance(point, surface);
        }

        /// <summary>
        /// Measures the pinch along the bottle neck in meters.
        /// </summary>
        /// <param name="point">The tracked pinch in world space.</param>
        /// <returns>Height relative to the neck.</returns>
        private float Height(Vector3 point) =>
            Vector3.Dot(point - this._neck.position, this._neck.up);

        /// <summary>Accepts a held vial or one at rest on a surface.</summary>
        /// <returns>Whether the vial can support a twist or pull.</returns>
        private bool VialIsSupported()
        {
            float speed = GameConfiguration.Float(
                SettingId.Escape_CapSupportSpeed
            );
            return this._vial.isKinematic
                || this._vial.linearVelocity.sqrMagnitude <= speed * speed;
        }

        /// <summary>Drops the loose cap under gravity.</summary>
        /// <param name="pinch">The hand's position at detachment.</param>
        private void DropCap(Vector3 pinch)
        {
            Vector3 position = this._cap.position;
            Quaternion rotation = this._cap.rotation;
            if (!this._loose)
            {
                GameObject proxy = new(this._cap.name);
                proxy.transform.SetParent(this._releaseFrame, false);
                proxy.transform.SetPositionAndRotation(position, rotation);
                SphereCollider volume = proxy.AddComponent<SphereCollider>();
                volume.radius = GameConfiguration.Float(
                    SettingId.Escape_CapRadius
                );
                this._loose = proxy.AddComponent<Rigidbody>();
                this._loose.mass = GameConfiguration.Float(
                    SettingId.Escape_CapMass
                );
                this._loose.interpolation = RigidbodyInterpolation.Interpolate;
                proxy.AddComponent<ObjectGrip>().Bind(volume);
                ItemImpactEmitter impact =
                    proxy.AddComponent<ItemImpactEmitter>();
                impact.SetImpactCue(WorldCue.Wood, ownerResets: true);
            }

            // Only the detached proxy participates in physics. The lid can
            // snap back to the glass even if a hand was holding the proxy.
            this._loose.transform.SetPositionAndRotation(position, rotation);
            this._cap.SetParent(this._loose.transform, true);
            this._loose.isKinematic = false;
            this._loose.detectCollisions = true;
            this._loose.position = position;
            this._loose.rotation = rotation;
            this._loose.gameObject.SetActive(true);
            float releaseSpeed = GameConfiguration.Float(
                SettingId.Escape_CapReleaseSpeed
            );
            Vector3 sideways = Vector3.ProjectOnPlane(
                pinch - position,
                this._neck.up
            );
            Vector3 direction = sideways.normalized;
            if (direction == Vector3.zero)
            {
                direction = this._neck.right;
            }

            this._loose.linearVelocity = direction * releaseSpeed;
            this._loose.angularVelocity = Vector3.zero;
        }
    }
}
