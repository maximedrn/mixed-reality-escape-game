namespace Project.Interactions
{
    using System;
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using Project.Interactions.Constants;
    using UnityEngine;

    /// <summary>Owns the physical grab and release of one game hand.</summary>
    public sealed class HandItemController
    {
        private readonly HandPressState _press = new();
        private readonly HandPressState _contactPress = new();
        private readonly ItemReachRay _reach = new();
        private readonly HandPushContacts _pusher = new();
        private readonly HandPairPose _pair = new();
        private readonly RemotePickupTransit _transit = new();
        private readonly HeldPlacementAim _placementAim = new();
        private readonly Vector3[] _pads = new Vector3[
            HandItemConstants.FingertipCount
        ];

        private readonly Collider[] _nearby = new Collider[
            Constants.HandItemConstants.OverlapCapacity
        ];

        private HandItemController _peer;
        private HandItemController _assisting;
        private bool _tracked;
        private float _lastTrackingAt = float.NegativeInfinity;
        private HandGesture _gesture;
        private Pose _contactFrame;
        private bool _simulated;
        private bool _requiresRelease;
        private int _padCount;
        private Quaternion _smoothedRotation;

        private Rigidbody _held;
        private GrabBoundary _boundary;
        private ObjectGrip _objectGrip;
        private Vector3 _offset;
        private Quaternion _rotation;
        private Pose _target;
        private bool _kinematic;
        private CollisionDetectionMode _detection;
        private Vector3 _linear;
        private Vector3 _spin;
        private bool _left;
        private Vector3 _seatOffset;
        private Vector3 _palm;
        private Vector3? _thumbIndexSpace;
        private float _sampleTime;
        private float _gripLostAt = -1f;
        private float _openingAt = -1f;
        private HandContact _contact;
        private bool _contactPinch;
        private bool _contactRemote;
        private bool _seatingGrip;
        private float _contactLostAt = -1f;
        private Pose? _aim;
        private Pose? _alternateAim;
        private RaycastHit _rayHit;
        private Pose _wrist;
        private bool _pinchIntent;
        private Vector3 _contactOffset;
        private GameObject _outlined;
        private ItemGrabOutline _outline;

        /// <summary>Gets the currently held body, if any.</summary>
        public Rigidbody Held => this._held;

        /// <summary>
        /// Gets a value indicating whether this hand owns a body or handle.
        /// </summary>
        public bool Busy =>
            this._held || this._contact || this._assisting != null;

        /// <summary>
        /// Reads deliberate index contact from observed pads.
        /// </summary>
        /// <param name="pads">The tracked pads in thumb-first order.</param>
        /// <param name="gap">Maximum thumb-to-index distance in meters.</param>
        /// <param name="margin">
        /// Extra separation from competing fingers.
        /// </param>
        /// <returns>Whether the index owns the pinch.</returns>
        public static bool IsIndexContact(
            ReadOnlySpan<Vector3> pads,
            float gap,
            float margin
        )
        {
            if (pads.Length != HandItemConstants.FingertipCount)
            {
                return false;
            }

            Span<float> others =
                stackalloc float[
                    HandItemConstants.FingertipCount
                        - UnitConstants.DiameterFactor
                ];
            for (int i = 0; i < others.Length; i++)
            {
                others[i] = (
                    pads[i + UnitConstants.DiameterFactor] - pads[0]
                ).sqrMagnitude;
            }

            return IndexPinchContact.IsClosed(
                (pads[1] - pads[0]).sqrMagnitude,
                others,
                gap,
                margin
            );
        }

        /// <summary>
        /// Links the two independent controllers of one player.
        /// </summary>
        /// <param name="peer">The controller for the opposite hand.</param>
        public void PairWith(HandItemController peer)
        {
            this._peer = peer;
            peer._peer = this;
        }

        /// <summary>
        /// Updates the shared grip after both hands were sampled.
        /// </summary>
        public void UpdateSupport()
        {
            if (
                !this._held
                || this._peer == null
                || !this._objectGrip.IsOpen
                || this._transit.Active
            )
            {
                return;
            }

            if (this._pair.Active)
            {
                if (
                    !this._peer.SupportStillClosed(this._objectGrip, this._held)
                )
                {
                    this.EndSupport();
                    this.Rebase(this._target);
                }

                return;
            }

            if (
                !this._tracked
                || this._peer.Busy
                || this._contact
                || this._peer._gesture != HandGesture.ClosedHand
                || !this._peer.MaintainsSupport(this._objectGrip, this._held)
            )
            {
                return;
            }

            Pose item = new(this._held.position, this._held.rotation);
            if (
                this._pair.Bind(
                    this._contactFrame,
                    this._peer._contactFrame,
                    item
                )
            )
            {
                this._peer._assisting = this;
                this._peer._pusher.Clear();
                this._seatingGrip = false;
            }
        }

        /// <summary>
        /// Sets the world-space pointing pose of this sample.
        /// </summary>
        /// <param name="aim">
        /// Valid native pointing pose, when available.
        /// </param>
        /// <param name="alternate">A second short pointing pose.</param>
        public void SetAim(Pose? aim, Pose? alternate = null)
        {
            this._aim = aim;
            this._alternateAim = alternate;
        }

        /// <summary>Assigns the tracked side for precision grips.</summary>
        /// <param name="left">Whether this is the left hand.</param>
        public void SetSide(bool left) => this._left = left;

        /// <summary>Uses the shared laser for a grimoire action.</summary>
        /// <param name="aim">The pointing pose.</param>
        /// <param name="point">The current target, if visible.</param>
        /// <param name="open">Whether the fingers released the pinch.</param>
        public void ShowInterfaceBeam(
            Pose? aim,
            Vector3? point,
            bool open = false
        )
        {
            this.Highlight(null);
            this._reach.ShowInterface(aim, point);
            this._pusher.Clear();
            this._press.Advance(false, false, 0, 0f, 0f);
            if (open)
            {
                this._contactPress.Advance(true, false, 0, 0f, 0f);
            }
        }

        /// <summary>Associates a scene-owned laser with this hand.</summary>
        /// <param name="beam">The reusable two-point renderer.</param>
        public void BindReach(LineRenderer beam) => this._reach.Bind(beam);

        /// <summary>Prioritizes a stopper held by the other hand.</summary>
        /// <param name="pads">The tracked fingertip samples.</param>
        /// <returns>Whether the fingers can pinch the physical cap.</returns>
        public bool TargetsHeldCap(ReadOnlySpan<Vector3> pads) =>
            this.FindHeldCap(pads) != null;

        /// <summary>Updates grab intent from a classified hand.</summary>
        /// <param name="tracked">Whether tracking is valid.</param>
        /// <param name="gesture">The classified pose.</param>
        /// <param name="wrist">The current wrist pose.</param>
        /// <param name="tip">The point where a grab begins.</param>
        /// <param name="other">The body owned by the other hand.</param>
        /// <param name="tips">Contact pads in thumb-first order.</param>
        /// <param name="simulatedGrip">Whether the grip is simulated.</param>
        public void Poll(
            bool tracked,
            HandGesture gesture,
            Pose wrist,
            Vector3 tip,
            Rigidbody other,
            ReadOnlySpan<Vector3> tips = default,
            bool simulatedGrip = false
        ) =>
            this.Poll(
                new GripObservation(
                    tracked,
                    gesture,
                    wrist,
                    tip,
                    simulatedGrip
                ),
                other,
                tips
            );

        /// <summary>
        /// Updates an observed hand's contact and grip state.
        /// </summary>
        /// <param name="sample">The current classified pose.</param>
        /// <param name="other">The body owned by the other hand.</param>
        /// <param name="tips">Contact pads in thumb-first order.</param>
        public void Poll(
            GripObservation sample,
            Rigidbody other,
            ReadOnlySpan<Vector3> tips
        )
        {
            this.ForgetResetBody();

            ScrewCapContact heldCap = sample.Tracked
                ? this.FindHeldCap(tips)
                : null;
            bool posePinch = tips.IsEmpty
                ? sample.Gesture == HandGesture.PinchIndex
                : IsPinch(tips, this._pinchIntent);
            bool pinch = sample.Tracked && (heldCap || posePinch);
            this._pinchIntent = pinch;
            this._palm = PalmCenter(sample.Wrist, sample.Knuckles);
            this._thumbIndexSpace = sample.FingerWeb;
            this.RecordContact(
                sample.Tracked,
                sample.Gesture,
                sample.Wrist,
                tips,
                sample.Simulated
            );
            if (
                this._assisting != null
                || this.WaitForRelease(sample.Gesture, pinch)
            )
            {
                this._pusher.Clear();
                this.Highlight(null);
                this._placementAim.Reset();
                this._reach.Reset();
                return;
            }

            if (this._held)
            {
                this.Highlight(null);
                this._reach.Reset();
                if (this.TryPlaceHeld(this, sample.Tracked, pinch))
                {
                    return;
                }

                this.PollHeld(
                    sample.Tracked,
                    sample.Wrist,
                    tips,
                    sample.Simulated
                );
                return;
            }

            if (
                !this._contact
                && !heldCap
                && this.TryPlaceHeld(this._peer, sample.Tracked, pinch)
            )
            {
                this._pusher.Clear();
                this.Highlight(null);
                return;
            }

            this.PollFreeHand(sample, other, tips, heldCap, pinch);
        }

        /// <summary>
        /// Moves hand volumes and held items on the physics step.
        /// </summary>
        public void Move()
        {
            this.ForgetResetBody();
            if (!this._held)
            {
                this._pusher.Move();
                return;
            }

            Pose goal = this.DesiredPose();
            float time = GameConfiguration.Float(
                SettingId.Ui_Hands_HeldRotationTime
            );
            float blend = 1f - Mathf.Exp(-Time.fixedDeltaTime / time);
            this._smoothedRotation = Quaternion.Slerp(
                this._smoothedRotation,
                goal.rotation,
                blend
            );
            Vector3 position = goal.position;
            if (!this._pair.Active)
            {
                position =
                    this._target.position
                    + (this._target.rotation * this._offset);
            }

            if (
                !this._transit.Move(
                    position,
                    this._smoothedRotation,
                    this._seatingGrip
                )
            )
            {
                HeldItemContacts.Follow(
                    this._held,
                    position,
                    this._smoothedRotation
                );
            }
        }

        /// <summary>Releases safely on pause, death or tracking loss.</summary>
        public void Cancel()
        {
            this.Highlight(null);
            this._reach.Reset();
            this._pusher.Clear();
            this._tracked = false;
            this._assisting?.EndSupport();
            this.Release(false);
            this._press.Advance(false, false, 0, 0f, 0f);
            this.ClearContact();
            this._contactPress.Advance(false, false, 0, 0f, 0f);
        }

        /// <summary>Recognizes sustained thumb and index-pad contact.</summary>
        /// <param name="tips">
        /// Tracked finger pads, starting with the thumb.
        /// </param>
        /// <param name="held">Whether pinch retention applies.</param>
        /// <returns>
        /// Whether the two pads are close enough for a pinch.
        /// </returns>
        private static bool IsPinch(
            ReadOnlySpan<Vector3> tips,
            bool held = false
        )
        {
            if (tips.Length != Constants.HandItemConstants.FingertipCount)
            {
                return false;
            }

            float span = GameConfiguration.Float(
                held
                    ? SettingId.Ui_Hands_PinchReleaseGap
                    : SettingId.Ui_Hands_IndexPinchGap
            );
            return (tips[0] - tips[1]).sqrMagnitude <= span * span;
        }

        /// <summary>Tests a full-hand grasp on a fixed handle.</summary>
        /// <param name="contact">The nearby or held control.</param>
        /// <param name="tips">The observed fingertip pads.</param>
        /// <param name="held">Whether to use the retention tolerance.</param>
        /// <returns>Whether the hand wraps the handle.</returns>
        private static bool Wraps(
            HandContact contact,
            ReadOnlySpan<Vector3> tips,
            bool held
        ) =>
            contact.TryGetComponent(out ObjectGrip pads)
            && pads.CanHold(
                tips,
                GameConfiguration.Float(
                    held
                        ? SettingId.Ui_Hands_GripHoldRadius
                        : SettingId.Ui_Hands_GripPadRadius
                )
            );

        /// <summary>Resolves a movable item at the visible contact.</summary>
        /// <param name="collider">The first intersected surface.</param>
        /// <param name="other">The body already held by the other hand.</param>
        /// <returns>The available body under the ray, if any.</returns>
        private static Rigidbody RayBody(Collider collider, Rigidbody other)
        {
            Rigidbody body = collider ? collider.attachedRigidbody : null;
            bool available =
                body
                && body != other
                && body.GetComponent<ObjectGrip>()
                && body.GetComponent<ItemImpactEmitter>();
            return available ? body : null;
        }

        /// <summary>
        /// Applies the shared grip intent to a physical control.
        /// </summary>
        /// <param name="part">The control found under the fingertips.</param>
        /// <param name="pinch">Whether the thumb and index are closed.</param>
        /// <param name="press">Whether the index points at a control.</param>
        /// <param name="tips">Observed contact pads.</param>
        /// <param name="mockGrip">Desktop full-hand grip.</param>
        /// <param name="point">World-space grip point.</param>
        /// <returns>Whether the hand actually reaches the control.</returns>
        private static bool AllowsContact(
            HandContact part,
            bool pinch,
            bool press,
            ReadOnlySpan<Vector3> tips,
            bool mockGrip,
            Vector3 point
        )
        {
            if (part is ScrewCapContact cap)
            {
                return cap.Accepts(pinch) && cap.CanTouch(tips, point);
            }

            if (!part.TryGetComponent(out ObjectGrip pads))
            {
                return (pinch || press) && part.Accepts(pinch);
            }

            float reach = GameConfiguration.Float(
                SettingId.Ui_Hands_GripPinchReach
            );
            bool contact =
                pinch && (tips.IsEmpty || pads.CanPinch(tips, reach));
            return part.Accepts(true)
                && (contact || mockGrip || Wraps(part, tips, false));
        }

        /// <summary>Locates the palm independently of finger curl.</summary>
        /// <param name="wrist">The observed wrist frame.</param>
        /// <param name="knuckles">Tracked center of the knuckles.</param>
        /// <returns>The palm center in world space.</returns>
        private static Vector3 PalmCenter(Pose wrist, Vector3? knuckles)
        {
            if (knuckles is Vector3 observed)
            {
                return Vector3.Lerp(
                    wrist.position,
                    observed,
                    UnitConstants.Half
                );
            }

            float reach = GameConfiguration.Float(
                SettingId.Ui_Hands_LaserCarry
            );
            Vector3 local = Vector3.forward * (reach * UnitConstants.Half);
            return wrist.position + (wrist.rotation * local);
        }

        /// <summary>Buffers pushes from a tracked open hand.</summary>
        /// <param name="tracked">Whether the palm pose is valid.</param>
        /// <param name="gesture">Current finger configuration.</param>
        private void SamplePush(bool tracked, HandGesture gesture)
        {
            if (
                tracked
                && gesture == HandGesture.OpenHand
                && !this._pinchIntent
                && !this._simulated
                && !this._held
            )
            {
                this._pusher.Sample(this._palm, Time.unscaledTime);
            }
            else
            {
                this._pusher.Clear();
            }
        }

        /// <summary>
        /// Buffers input for both-hand and open-hand physics.
        /// </summary>
        /// <param name="tracked">Whether the measured pose is reliable.</param>
        /// <param name="gesture">The current classified pose.</param>
        /// <param name="wrist">The tracked wrist frame.</param>
        /// <param name="tips">The latest fingertip positions.</param>
        /// <param name="simulated">Whether PC is supplying grab input.</param>
        private void RecordContact(
            bool tracked,
            HandGesture gesture,
            Pose wrist,
            ReadOnlySpan<Vector3> tips,
            bool simulated
        )
        {
            this._tracked = tracked;
            this._gesture = gesture;
            this._simulated = simulated;
            if (!tracked)
            {
                this._pusher.Clear();
                return;
            }

            this._lastTrackingAt = Time.unscaledTime;
            this._wrist = wrist;
            this._padCount = Mathf.Min(tips.Length, this._pads.Length);
            tips[..this._padCount].CopyTo(this._pads);
            Vector3 center =
                this._pinchIntent && this._padCount > 1
                    ? (this._pads[0] + this._pads[1]) * UnitConstants.Half
                    : wrist.position;
            this._contactFrame = new Pose(center, wrist.rotation);
        }

        /// <summary>
        /// Requires a new grip after a puzzle recalled the item.
        /// </summary>
        /// <param name="gesture">The current classified pose.</param>
        /// <param name="pinch">Whether the precision contact is closed.</param>
        /// <returns>Whether a new grab must wait.</returns>
        private bool WaitForRelease(HandGesture gesture, bool pinch)
        {
            if (
                this._requiresRelease
                && this._tracked
                && !pinch
                && !this._simulated
                && gesture != HandGesture.ClosedHand
            )
            {
                this._requiresRelease = false;
            }

            return this._requiresRelease;
        }

        /// <summary>
        /// Checks a second hand against the real item geometry.
        /// </summary>
        /// <param name="grip">The current owner's contact geometry.</param>
        /// <param name="body">The shared rigidbody.</param>
        /// <returns>Whether the hand holds the current item.</returns>
        private bool MaintainsSupport(ObjectGrip grip, Rigidbody body)
        {
            if (!this._tracked || !grip || this._requiresRelease)
            {
                return false;
            }

            if (this._simulated)
            {
                float reach = GameConfiguration.Float(
                    SettingId.Ui_Hands_GrabRadius
                );
                return (this._wrist.position - body.position).sqrMagnitude
                    <= reach * reach;
            }

            ReadOnlySpan<Vector3> pads = this._pads.AsSpan(0, this._padCount);
            return (
                    this._pinchIntent
                    && grip.CanPinch(
                        pads,
                        GameConfiguration.Float(
                            SettingId.Ui_Hands_GripPinchReach
                        )
                    )
                )
                || grip.CanHold(
                    pads,
                    GameConfiguration.Float(SettingId.Ui_Hands_GripHoldRadius)
                );
        }

        /// <summary>
        /// Keeps the second grip stable during brief occlusion.
        /// </summary>
        /// <param name="grip">The current owner's contact geometry.</param>
        /// <param name="body">The shared rigidbody.</param>
        /// <returns>
        /// Whether a previously captured grip should continue.
        /// </returns>
        private bool SupportStillClosed(ObjectGrip grip, Rigidbody body)
        {
            if (!this._tracked)
            {
                float grace = GameConfiguration.Float(
                    SettingId.Ui_Hands_GripTrackingGrace
                );
                return Time.unscaledTime - this._lastTrackingAt <= grace;
            }

            return this._gesture != HandGesture.OpenHand
                || this.MaintainsSupport(grip, body);
        }

        /// <summary>
        /// Resolves the body pose before applying collision limits.
        /// </summary>
        /// <returns>The target from the active one- or two-hand grip.</returns>
        private Pose DesiredPose()
        {
            if (this._pair.Active)
            {
                return this._pair.TryPose(
                    this._contactFrame,
                    this._peer._contactFrame,
                    out Pose paired
                )
                    ? paired
                    : new Pose(this._held.position, this._held.rotation);
            }

            this.PlaceGrip();
            return new Pose(
                this._target.position,
                this._target.rotation * this._rotation
            );
        }

        /// <summary>Ends support while preserving the original owner.</summary>
        private void EndSupport()
        {
            this._pair.Clear();
            if (this._peer != null && this._peer._assisting == this)
            {
                this._peer._assisting = null;
            }
        }

        /// <summary>
        /// Continues from the current body pose after a grip change.
        /// </summary>
        /// <param name="wrist">The remaining hand's wrist frame.</param>
        private void Rebase(Pose wrist)
        {
            this._target = wrist;
            Quaternion inverse = Quaternion.Inverse(wrist.rotation);
            this._offset = inverse * (this._held.position - wrist.position);
            this._rotation = inverse * this._held.rotation;
            this._smoothedRotation = this._held.rotation;
            this._sampleTime = Time.unscaledTime;
            this._gripLostAt = -1f;
            this._openingAt = -1f;
            this._linear = Vector3.zero;
            this._spin = Vector3.zero;
        }

        /// <summary>
        /// Hands off the same body without giving it to gravity.
        /// </summary>
        /// <returns>
        /// Whether the supporting hand became the main owner.
        /// </returns>
        private bool TryPassToSupport()
        {
            if (
                !this._pair.Active
                || this._peer._assisting != this
                || !this._peer._tracked
                || !this._peer.SupportStillClosed(this._objectGrip, this._held)
            )
            {
                return false;
            }

            HandItemController peer = this._peer;
            peer._held = this._held;
            peer._objectGrip = this._objectGrip;
            peer._boundary = this._boundary;
            peer._kinematic = this._kinematic;
            peer._detection = this._detection;
            peer._seatingGrip = false;
            peer.Rebase(peer._wrist);
            return true;
        }

        /// <summary>Prefers direct contact before the short hand ray.</summary>
        /// <param name="tracked">Whether the input pose is valid.</param>
        /// <param name="wrist">The tracked wrist pose.</param>
        /// <param name="center">Center of direct contact.</param>
        /// <param name="other">Item reserved by the other hand.</param>
        /// <param name="tips">Observed hand contact pads.</param>
        /// <param name="simulatedGrip">Desktop grip flag.</param>
        /// <param name="pinch">Whether the thumb touches the index.</param>
        private void PollBody(
            bool tracked,
            Pose wrist,
            Vector3 center,
            Rigidbody other,
            ReadOnlySpan<Vector3> tips,
            bool simulatedGrip,
            bool pinch
        )
        {
            Rigidbody body = null;
            Rigidbody nearby = null;
            if (tracked)
            {
                body = this.FindBody(
                    center,
                    other,
                    tips,
                    pinch,
                    simulatedGrip,
                    out nearby
                );
            }

            Rigidbody aimed = RayBody(this._rayHit.collider, other);
            bool remote = !body && aimed && pinch;
            Rigidbody preferred = aimed ? aimed : nearby;
            Rigidbody highlighted = remote || !body ? preferred : body;
            this._reach.Show(
                (remote || !body) && aimed ? this._rayHit : default
            );
            this.Highlight(highlighted ? highlighted.gameObject : null);
            this.TryLatch(remote ? aimed : body, tracked, wrist, remote);
        }

        /// <summary>
        /// Settles the locked end onto the fingertip without teleporting.
        /// </summary>
        private void PlaceGrip()
        {
            float speed = GameConfiguration.Float(
                SettingId.Ui_Hands_LaserReelSpeed
            );
            if (this._seatingGrip)
            {
                this._offset = Vector3.MoveTowards(
                    this._offset,
                    this._seatOffset,
                    speed * Time.fixedDeltaTime
                );
                this._seatingGrip = this._offset != this._seatOffset;
            }
        }

        /// <summary>Seats a new grip in its wrist-relative pose.</summary>
        /// <param name="wrist">The tracked wrist frame at pickup.</param>
        private void SeatGrip(Pose wrist)
        {
            Vector3? pinch =
                this._padCount >= UnitConstants.DiameterFactor
                    ? (this._pads[0] + this._pads[1]) * UnitConstants.Half
                    : null;
            if (pinch is Vector3 point && !float.IsFinite(point.sqrMagnitude))
            {
                pinch = null;
            }

            Pose grip = HandGripPlacement.InWrist(
                this._objectGrip,
                wrist,
                this._palm,
                this._thumbIndexSpace,
                pinch,
                this._left
            );
            this._rotation = grip.rotation;
            this._seatOffset = grip.position;
            this._seatingGrip = true;
        }

        /// <summary>
        /// Confirms a stable contact before picking up a body.
        /// </summary>
        /// <param name="body">The candidate item.</param>
        /// <param name="tracked">Whether the input is valid.</param>
        /// <param name="wrist">The grabbed frame.</param>
        /// <param name="remote">Whether the laser selected the item.</param>
        private void TryLatch(
            Rigidbody body,
            bool tracked,
            Pose wrist,
            bool remote
        )
        {
            int identity = body ? body.GetInstanceID() : 0;
            float now = Time.unscaledTime;
            float dwell = GameConfiguration.Float(SettingId.Ui_Hands_PressHold);
            if (this._press.Advance(tracked, body, identity, now, dwell))
            {
                this.Highlight(null);
                this._held = body;
                body.TryGetComponent(out this._boundary);
                body.TryGetComponent(out this._objectGrip);
                this._objectGrip.IsHeld = true;
                this._kinematic =
                    body.isKinematic && !this._objectGrip.DropsFromMount;
                this._detection = body.collisionDetectionMode;
                body.collisionDetectionMode =
                    CollisionDetectionMode.ContinuousSpeculative;
                body.isKinematic = true;
                this.Rebase(wrist);
                this.SeatGrip(wrist);
                if (remote)
                {
                    this._transit.Begin(body);
                }

                InteractionAudio.Play(
                    this._objectGrip.PickupCue,
                    body.position
                );
            }
        }

        /// <summary>Changes the one object highlighted by this hand.</summary>
        /// <param name="target">The nearest eligible item or cap.</param>
        private void Highlight(GameObject target)
        {
            if (target == this._outlined)
            {
                return;
            }

            if (this._outline)
            {
                this._outline.Hide();
            }

            this._outlined = target;
            this._outline = target ? ItemGrabOutline.For(target) : null;
            if (this._outline)
            {
                this._outline.Show();
            }
        }

        /// <summary>Updates the grip on a held object.</summary>
        /// <param name="tracked">Whether the hand is still observed.</param>
        /// <param name="wrist">Current wrist pose.</param>
        /// <param name="tips">Observed contact pads.</param>
        /// <param name="simulatedGrip">Whether PC holds the grip.</param>
        private void PollHeld(
            bool tracked,
            Pose wrist,
            ReadOnlySpan<Vector3> tips,
            bool simulatedGrip
        )
        {
            if (!tracked)
            {
                this._openingAt = -1f;
                if (this.GripExpired(SettingId.Ui_Hands_GripTrackingGrace))
                {
                    this.Release(false, transfer: true);
                }

                return;
            }

            if (this._gripLostAt >= 0f)
            {
                this._target = wrist;
                this._sampleTime = Time.unscaledTime;
                this._linear = this._spin = Vector3.zero;
                this._gripLostAt = -1f;
            }

            if (
                !this._placementAim.HasTarget
                && this.IsOpeningGrip(wrist, tips, simulatedGrip)
            )
            {
                this.ConfirmRelease();
                return;
            }

            this._openingAt = -1f;
            this.RecordMove(wrist);
        }

        /// <summary>Hands a carried item over to its selected slot.</summary>
        /// <param name="owner">The hand currently holding the book.</param>
        /// <param name="tracked">Whether the pointing hand is observed.</param>
        /// <param name="pinch">Whether the pointing hand confirms placement.</param>
        /// <returns>Whether placement takes priority for this hand.</returns>
        private bool TryPlaceHeld(
            HandItemController owner,
            bool tracked,
            bool pinch
        )
        {
            if (
                !tracked
                || owner == null
                || !owner._held
                || !owner._objectGrip.CanAimAtSlots
                || owner._transit.Active
            )
            {
                this._placementAim.Reset();
                return false;
            }

            HandPlacementTarget slot = this._placementAim.Poll(
                owner._held,
                this._gesture == HandGesture.Point || this.PointingWithPads(),
                pinch,
                this._aim,
                this._reach
            );
            if (!slot)
            {
                return owner != this && this._placementAim.HasTarget;
            }

            Rigidbody body = owner._held;
            owner.Release(false);
            this._requiresRelease = true;
            this._pinchIntent = false;
            slot.Place(body);
            return true;
        }

        /// <summary>Recognizes an extended index during a loose book grip.</summary>
        /// <returns>Whether the index extends past the other fingertips.</returns>
        private bool PointingWithPads()
        {
            if (this._padCount != HandItemConstants.FingertipCount)
            {
                return false;
            }

            Vector3 forward = (this._palm - this._wrist.position).normalized;
            float index = Vector3.Dot(this._pads[1] - this._palm, forward);
            for (int i = UnitConstants.DiameterFactor; i < this._padCount; i++)
            {
                float extension = Vector3.Dot(
                    this._pads[i] - this._palm,
                    forward
                );
                if (extension + HandItemConstants.PlacementPointLead >= index)
                {
                    return false;
                }
            }

            return index >= HandItemConstants.PlacementPointLead;
        }

        /// <summary>Distinguishes an open hand from a loose grip.</summary>
        /// <param name="wrist">Current tracked wrist.</param>
        /// <param name="tips">Observed contact pads.</param>
        /// <param name="simulatedGrip">Whether PC is holding the grip.</param>
        /// <returns>Whether the hand is deliberately open.</returns>
        private bool IsOpeningGrip(
            Pose wrist,
            ReadOnlySpan<Vector3> tips,
            bool simulatedGrip
        ) =>
            this._gesture == HandGesture.OpenHand
            && !simulatedGrip
            && !IsPinch(tips, true)
            && !this.KeepGrip(wrist, tips);

        /// <summary>Confirms a sustained opening before releasing.</summary>
        private void ConfirmRelease()
        {
            float now = Time.unscaledTime;
            if (this._openingAt < 0f)
            {
                this._openingAt = now;
            }

            float grace = GameConfiguration.Float(SettingId.Ui_Hands_GripGrace);
            if (now - this._openingAt >= grace)
            {
                this.Release(true, transfer: true);
            }
        }

        /// <summary>Times a gap in an object grip.</summary>
        /// <param name="setting">
        /// Tolerance for the current tracking state.
        /// </param>
        /// <returns>Whether contact was lost for longer than allowed.</returns>
        private bool GripExpired(SettingId setting)
        {
            if (this._gripLostAt < 0f)
            {
                this._gripLostAt = Time.unscaledTime;
            }

            return Time.unscaledTime - this._gripLostAt
                >= GameConfiguration.Float(setting);
        }

        /// <summary>Tests contact at the predicted pose.</summary>
        /// <param name="wrist">Current wrist pose.</param>
        /// <param name="tips">Observed fingertip pads.</param>
        /// <returns>Whether the pads still oppose across the object.</returns>
        private bool KeepGrip(Pose wrist, ReadOnlySpan<Vector3> tips)
        {
            Vector3 center = wrist.position + (wrist.rotation * this._offset);
            Quaternion orientation = wrist.rotation * this._rotation;
            return this._objectGrip.CanHold(
                tips,
                GameConfiguration.Float(SettingId.Ui_Hands_GripPadRadius),
                new Pose(center, orientation)
            );
        }

        /// <summary>Filters motion for natural releases.</summary>
        /// <param name="wrist">The tracked wrist pose.</param>
        private void RecordMove(Pose wrist)
        {
            float now = Time.unscaledTime;
            float delta = now - this._sampleTime;
            if (delta <= 0f)
            {
                return;
            }

            Vector3 displacement = wrist.position - this._target.position;
            float distance = displacement.magnitude;
            float maxGap = GameConfiguration.Float(
                SettingId.Ui_Hands_ThrowSampleGap
            );
            float maxMove = GameConfiguration.Float(
                SettingId.Ui_Hands_ThrowSampleDistance
            );
            if (delta > maxGap || distance > maxMove)
            {
                // Relocalization and dropped frames must never launch a prop.
                this._target = wrist;
                this._sampleTime = now;
                this._linear = this._spin = Vector3.zero;
                return;
            }

            float period = GameConfiguration.Float(
                SettingId.Ui_Hands_ReleaseFilter
            );
            float weight = 1f - Mathf.Exp(-delta / period);
            Quaternion rotation =
                wrist.rotation * Quaternion.Inverse(this._target.rotation);
            rotation.ToAngleAxis(out float degrees, out Vector3 axis);
            float radians = Mathf.DeltaAngle(0f, degrees) * Mathf.Deg2Rad;
            float limit = GameConfiguration.Float(
                SettingId.Ui_Hands_ReleaseSpin
            );
            Vector3 spin = Vector3.ClampMagnitude(
                axis * (radians / delta),
                limit
            );
            this._spin = Vector3.Lerp(this._spin, spin, weight);
            Vector3 tangent = Vector3.Cross(
                spin,
                wrist.rotation * this._offset
            );
            float max = GameConfiguration.Float(SettingId.Ui_Hands_ThrowSpeed);
            Vector3 velocity = displacement / delta;
            Vector3 motion = Vector3.ClampMagnitude(velocity + tangent, max);
            this._linear = Vector3.Lerp(this._linear, motion, weight);

            this._target = wrist;
            this._sampleTime = now;
        }

        /// <summary>Finds the cap without acquiring the held bottle.</summary>
        /// <param name="pads">The tracked thumb and index samples.</param>
        /// <returns>The other hand's reachable stopper.</returns>
        private ScrewCapContact FindHeldCap(ReadOnlySpan<Vector3> pads)
        {
            if (
                this._peer == null
                || !this._peer._held
                || pads.Length < UnitConstants.DiameterFactor
            )
            {
                return null;
            }

            ScrewCapContact cap = this._peer._objectGrip.Cap;
            if (!cap || !cap.Accepts(true))
            {
                return null;
            }

            float gap = GameConfiguration.Float(SettingId.Ui_Hands_CapPinchGap);
            Vector3 center = (pads[0] + pads[1]) * UnitConstants.Half;
            bool gripping =
                (pads[0] - pads[1]).sqrMagnitude <= gap * gap
                && cap.CanTouch(pads, center);
            return gripping ? cap : null;
        }

        /// <summary>Routes a free hand to a control or movable item.</summary>
        /// <param name="sample">The current classified pose.</param>
        /// <param name="other">The body owned by the other hand.</param>
        /// <param name="tips">Contact pads in thumb-first order.</param>
        /// <param name="heldCap">A stopper on the other hand's bottle.</param>
        /// <param name="pinch">
        /// Whether the current pose is closing a pinch.
        /// </param>
        private void PollFreeHand(
            GripObservation sample,
            Rigidbody other,
            ReadOnlySpan<Vector3> tips,
            ScrewCapContact heldCap,
            bool pinch
        )
        {
            bool point = sample.Gesture == HandGesture.Point && !pinch;
            Vector3 center =
                (pinch || this._contact is ScrewCapContact) && !tips.IsEmpty
                    ? (tips[0] + tips[1]) * UnitConstants.Half
                    : sample.Tip;
            bool aiming = sample.Tracked && !this._contact;
            if (!sample.Tracked)
            {
                this._reach.Reset();
            }

            this._rayHit = aiming
                ? this._reach.Sample(this._aim, this._alternateAim, pinch)
                : default;
            if (
                this.PollContact(
                    sample.Tracked,
                    pinch,
                    point,
                    center,
                    tips,
                    sample.Simulated,
                    heldCap
                )
            )
            {
                this._press.Advance(false, false, 0, 0f, 0f);
                this._pusher.Clear();
                return;
            }

            this.PollBody(
                sample.Tracked,
                sample.Wrist,
                center,
                other,
                tips,
                sample.Simulated,
                pinch
            );
            this.SamplePush(
                sample.Tracked && sample.Knuckles.HasValue,
                sample.Gesture
            );
            if (
                sample.Tracked
                && point
                && !this._held
                && !this._rayHit.collider
            )
            {
                this._reach.Preview(this._aim);
            }
        }

        /// <summary>
        /// Give a nearby control priority over the body grab.
        /// </summary>
        /// <param name="tracked">Whether the sample is reliable.</param>
        /// <param name="slide">Whether the fingers form a pinch.</param>
        /// <param name="press">Whether a finger points at a control.</param>
        /// <param name="point">Fingertip or pinch center.</param>
        /// <param name="tips">The tracked fingertip pads.</param>
        /// <param name="simulatedGrip">Whether the desktop hand grips.</param>
        /// <param name="heldCap">A stopper on the held bottle.</param>
        /// <returns>Whether the gesture belongs to the contact point.</returns>
        private bool PollContact(
            bool tracked,
            bool slide,
            bool press,
            Vector3 point,
            ReadOnlySpan<Vector3> tips,
            bool simulatedGrip,
            ScrewCapContact heldCap
        )
        {
            if (this.UpdateContact(tracked, slide, point, tips, simulatedGrip))
            {
                this._reach.Show(default);
                return true;
            }

            HandContact contact = heldCap;
            if (!contact && tracked)
            {
                contact = this.FindContact(
                    point,
                    slide,
                    press,
                    tips,
                    simulatedGrip
                );
            }

            bool remote = !contact;
            if (remote)
            {
                contact = this.RayContact();
                this._reach.Show(contact ? this._rayHit : default);
            }
            else
            {
                this._reach.Show(default);
            }

            if (!contact)
            {
                this._contactPress.Advance(tracked, false, 0, 0f, 0f);
                return false;
            }

            this.Highlight(contact.GrabHighlight);
            bool wrapped =
                !remote
                && !slide
                && (simulatedGrip || Wraps(contact, tips, false));
            bool active = slide || wrapped || (press && !remote);
            this.StartContact(contact, point, slide || wrapped, remote, active);
            this._contactPinch = slide;
            return true;
        }

        /// <summary>Waits for a stable gesture on the control.</summary>
        /// <param name="contact">The selected mechanism or handle.</param>
        /// <param name="point">Direct grip position in world space.</param>
        /// <param name="hold">Whether the hand holds the control.</param>
        /// <param name="remote">Whether the laser hit this handle.</param>
        /// <param name="active">Whether an action was requested.</param>
        private void StartContact(
            HandContact contact,
            Vector3 point,
            bool hold,
            bool remote,
            bool active
        )
        {
            if (
                !this._contactPress.Advance(
                    true,
                    active,
                    contact.GetInstanceID(),
                    Time.unscaledTime,
                    GameConfiguration.Float(SettingId.Ui_Hands_PressHold)
                )
            )
            {
                return;
            }

            Vector3 grip = remote ? this._rayHit.point : point;
            this.ApplyContact(contact, hold, grip);
            this._contactRemote = remote;
            this._contactOffset =
                Quaternion.Inverse(this._wrist.rotation)
                * (grip - this._wrist.position);
        }

        /// <summary>Finds a constrained handle under the line.</summary>
        /// <returns>The remote handle if it is available.</returns>
        private HandContact RayContact()
        {
            if (
                !this._rayHit.collider
                || !this._rayHit.collider.TryGetComponent(out HandContact part)
                || part is ScrewCapContact
                || !part.Accepts(true)
            )
            {
                return null;
            }

            return part;
        }

        /// <summary>
        /// Retains the same grip on bodies and constrained parts.
        /// </summary>
        /// <param name="tracked">Whether the current pose is valid.</param>
        /// <param name="pinch">Whether the fingers have just closed.</param>
        /// <param name="point">Direct grip center in world space.</param>
        /// <param name="tips">Tracked fingertip pads.</param>
        /// <param name="simulated">
        /// Whether a desktop sample wraps a grip.
        /// </param>
        /// <returns>Whether this part still owns the hand.</returns>
        private bool UpdateContact(
            bool tracked,
            bool pinch,
            Vector3 point,
            ReadOnlySpan<Vector3> tips,
            bool simulated
        )
        {
            if (!this._contact || !this._contact.isActiveAndEnabled)
            {
                this.ClearContact();
                return false;
            }

            this._contactPinch |= pinch;
            if (this._contactRemote)
            {
                point =
                    this._wrist.position
                    + (this._wrist.rotation * this._contactOffset);
            }

            if (this._contact is ScrewCapContact cap && !cap.WithinReach(point))
            {
                this.ClearContact();
                return false;
            }

            bool pinchHeld = tips.IsEmpty ? pinch : IsPinch(tips, true);
            bool closed = this._contactPinch
                ? pinchHeld
                : simulated || Wraps(this._contact, tips, true);
            bool wrappedHandle =
                this._contact is not ScrewCapContact
                && this._contact.TryGetComponent(out ObjectGrip _)
                && this._gesture != HandGesture.OpenHand;
            if (tracked && (closed || wrappedHandle))
            {
                this._contactLostAt = -1f;
                this._contact.Track(point, this._wrist.rotation);
                this.Highlight(this._contact.GrabHighlight);
                return true;
            }

            if (this._contactLostAt < 0f)
            {
                this._contactLostAt = Time.unscaledTime;
            }

            float grace = GameConfiguration.Float(
                tracked
                    ? SettingId.Ui_Hands_GripGrace
                    : SettingId.Ui_Hands_GripTrackingGrace
            );
            if (Time.unscaledTime - this._contactLostAt < grace)
            {
                return true;
            }

            this.ClearContact();
            return false;
        }

        /// <summary>
        /// Release a slide on input loss without moving the part.
        /// </summary>
        private void ClearContact()
        {
            if (this._contact)
            {
                this._contact.Release(this);
            }

            this._contact = null;
            this._contactLostAt = -1f;
        }

        /// <summary>Start a slide or press the selected point.</summary>
        /// <param name="contact">Selected point.</param>
        /// <param name="slide">Whether a pinch controls the part.</param>
        /// <param name="point">World position of the pinch.</param>
        private void ApplyContact(
            HandContact contact,
            bool slide,
            Vector3 point
        )
        {
            if (!slide)
            {
                contact.Press();
                InteractionAudio.Play(WorldCue.Latch, point);
            }
            else if (contact.Begin(this, point))
            {
                this._contact = contact;
                InteractionAudio.Play(WorldCue.Grip, point);
            }
        }

        /// <summary>
        /// Find the closest compatible item point within reach.
        /// </summary>
        /// <param name="point">Fingertip or pinch position.</param>
        /// <param name="slide">Whether the hand is pinching.</param>
        /// <param name="press">Whether the index is pointing.</param>
        /// <param name="tips">The tracked fingertip pads.</param>
        /// <param name="simulatedGrip">Whether the desktop hand grips.</param>
        /// <returns>Closest compatible point.</returns>
        private HandContact FindContact(
            Vector3 point,
            bool slide,
            bool press,
            ReadOnlySpan<Vector3> tips,
            bool simulatedGrip
        )
        {
            float radius = GameConfiguration.Float(
                SettingId.Ui_Hands_GrabRadius
            );
            int count = Physics.OverlapSphereNonAlloc(
                point,
                radius,
                this._nearby,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Collide
            );
            HandContact nearest = null;
            float closest = radius;
            for (int i = 0; i < count; ++i)
            {
                Collider shape = this._nearby[i];
                if (!shape.TryGetComponent(out HandContact contact))
                {
                    continue;
                }

                if (
                    !AllowsContact(
                        contact,
                        slide,
                        press,
                        tips,
                        simulatedGrip,
                        point
                    )
                )
                {
                    continue;
                }

                float gap = Vector3.Distance(point, shape.ClosestPoint(point));
                if (gap < closest)
                {
                    closest = gap;
                    nearest = contact;
                }
            }

            return nearest;
        }

        /// <summary>
        /// Drops ownership if a puzzle has already reset the prop.
        /// </summary>
        private void ForgetResetBody()
        {
            if (
                this._held
                && (
                    !this._held.isKinematic
                    || !this._held.gameObject.activeInHierarchy
                    || !this._objectGrip.IsHeld
                )
            )
            {
                if (this._pair.Active)
                {
                    this._peer._requiresRelease = true;
                }

                this.EndSupport();
                this._transit.End();
                this._requiresRelease = true;
                this._held = null;
                this._boundary = null;
                this._objectGrip.IsHeld = false;
                this._objectGrip = null;
                this._press.Advance(false, false, 0, 0f, 0f);
            }
        }

        /// <summary>Restores the original physics state.</summary>
        /// <param name="intentional">Whether release was deliberate.</param>
        /// <param name="transfer">Whether the other hand can take over.</param>
        private void Release(bool intentional, bool transfer = false)
        {
            this._placementAim.Reset();
            this._transit.End();
            if (
                this._held
                && this._objectGrip.IsHeld
                && !(transfer && this.TryPassToSupport())
            )
            {
                this._objectGrip.IsHeld = false;
                this._held.isKinematic = this._kinematic;
                this._held.collisionDetectionMode = this._detection;
                if (!this._kinematic)
                {
                    this.ApplyDrop(this._held, intentional);
                }
            }

            this.EndSupport();
            this._held = null;
            this._boundary = null;
            this._objectGrip = null;
            this._seatingGrip = false;
        }

        /// <summary>Applies momentum to a body returned to gravity.</summary>
        /// <param name="body">The released body.</param>
        /// <param name="intentional">Whether the grip was opened.</param>
        private void ApplyDrop(Rigidbody body, bool intentional)
        {
            float minimum = GameConfiguration.Float(
                SettingId.Ui_Hands_DropSpeed
            );
            Vector3 velocity =
                intentional && this._linear.sqrMagnitude > minimum * minimum
                    ? this._linear
                    : Vector3.zero;
            if (this._boundary)
            {
                velocity = this._boundary.ClampVelocity(velocity);
            }

            body.linearVelocity = velocity;
            body.angularVelocity = intentional ? this._spin : Vector3.zero;
            body.WakeUp();
            if (body.TryGetComponent(out ItemImpactEmitter item))
            {
                item.MarkRelease(velocity);
            }
        }

        /// <summary>Finds the closest playable item.</summary>
        /// <param name="tip">The grab center.</param>
        /// <param name="other">An item held by the opposite hand.</param>
        /// <param name="tips">Tracked fingertip pads.</param>
        /// <param name="pinch">Whether the two pads form a pinch.</param>
        /// <param name="simulatedGrip">Whether PC simulates a grip.</param>
        /// <param name="nearby">
        /// The closest target to show before grabbing.
        /// </param>
        /// <returns>The closest eligible body.</returns>
        private Rigidbody FindBody(
            Vector3 tip,
            Rigidbody other,
            ReadOnlySpan<Vector3> tips,
            bool pinch,
            bool simulatedGrip,
            out Rigidbody nearby
        )
        {
            float radius = GameConfiguration.Float(
                SettingId.Ui_Hands_GrabRadius
            );
            Vector3 center = tip;
            int count = Physics.OverlapSphereNonAlloc(
                center,
                radius,
                this._nearby,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore
            );
            float distance = radius;
            float closest = radius;
            nearby = null;
            Rigidbody result = null;
            for (int i = 0; i < count; i++)
            {
                Collider collider = this._nearby[i];
                Rigidbody body = collider.attachedRigidbody;
                if (
                    !body
                    || body == other
                    || !body.GetComponent<ItemImpactEmitter>()
                )
                {
                    continue;
                }

                if (!body.TryGetComponent(out ObjectGrip grip))
                {
                    continue;
                }

                bool closePinch =
                    pinch
                    && grip.CanPinch(
                        tips,
                        GameConfiguration.Float(
                            SettingId.Ui_Hands_GripPinchReach
                        )
                    );
                bool palm =
                    simulatedGrip
                    || grip.CanHold(
                        tips,
                        GameConfiguration.Float(
                            SettingId.Ui_Hands_GripPadRadius
                        )
                    );
                float gap = Vector3.Distance(
                    center,
                    collider.ClosestPoint(center)
                );
                if (gap <= closest)
                {
                    nearby = body;
                    closest = gap;
                }

                if ((palm || closePinch) && gap <= distance)
                {
                    result = body;
                    distance = gap;
                }
            }

            return result;
        }
    }
}
