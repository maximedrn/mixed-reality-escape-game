namespace Project.Interface
{
    using System;
    using Oculus.Interaction.Input;
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using Project.Interactions;
    using Project.Interface.Constants;
    using UnityEngine;

    /// <summary>
    /// Recognizes the menu gesture from the tracked Interaction SDK hand.
    /// </summary>
    public sealed class GrimoireHandInput : MonoBehaviour, IGameHand
    {
        private readonly TrackedHandGesture _recognizer = new();

        [SerializeField]
        private Hand[] _hands;

        private float _pinchSince = -1f;
        private bool _delivered;
        private Hand _trackedHand;
        private HandFinger _trackedFinger;

        /// <summary>Gets a value indicating whether menu pinched.</summary>
        public bool MenuPinched { get; private set; }

        /// <summary>
        /// Gets the finger configuration classified from the tracked joints.
        /// </summary>
        public HandGesture Gesture => this._recognizer.Gesture;

        /// <summary>
        /// Gets the current head-relative motion classification.
        /// </summary>
        public HandMotion Motion => this._recognizer.Motion;

        /// <summary>
        /// Gets a value indicating whether all required joints are tracked.
        /// </summary>
        public bool Tracked => this._recognizer.Tracked;

        /// <summary>Gets the tracked wrist pose.</summary>
        public Pose Wrist => this._recognizer.Wrist;

        /// <summary>Gets the tracked index fingertip.</summary>
        public Vector3 IndexTip => this._recognizer.IndexTip;

        /// <summary>Gets the tracked thumb fingertip.</summary>
        public Vector3 ThumbTip => this._recognizer.ThumbTip;

        /// <inheritdoc/>
        public ReadOnlySpan<Vector3> Fingertips => this._recognizer.Fingertips;

        /// <inheritdoc/>
        public bool SimulatedGrip => false;

        /// <inheritdoc/>
        public Pose? Aim { get; private set; }

        /// <inheritdoc/>
        public Pose? NearAim { get; private set; }

        /// <inheritdoc/>
        public Vector3? ThumbIndexSpace { get; private set; }

        /// <summary>
        /// Assigns the dependencies and settings used by the grimoire hand
        /// input.
        /// </summary>
        /// <param name="trackedHands">The tracked hands.</param>
        public void Configure(Hand[] trackedHands)
        {
            this._hands = trackedHands;
        }

        /// <summary>Computes poll.</summary>
        /// <param name="left">Whether to use left.</param>
        /// <param name="head">The head.</param>
        /// <param name="finger">The finger.</param>
        /// <param name="holdSeconds">The hold seconds.</param>
        /// <param name="holding">Whether our interaction holds an item.</param>
        public void Poll(
            bool left,
            Transform head,
            HandFinger finger = HandFinger.Index,
            float holdSeconds = 0f,
            bool holding = false
        )
        {
            this.MenuPinched = false;
            if (this._hands == null || !head)
            {
                this.Reset();
                return;
            }

            Hand current = null;
            this.FindTrackedHand(left, ref current);

            if (!current || !current.GetRootPose(out Pose wrist))
            {
                this.Reset();
                return;
            }

            bool newHand =
                this._trackedHand != current || this._trackedFinger != finger;
            if (newHand)
            {
                this.Reset();
                this._trackedHand = current;
                this._trackedFinger = finger;
            }

            if (
                !this._recognizer.TrySample(
                    current,
                    wrist,
                    head,
                    Time.unscaledTime
                )
            )
            {
                this.Reset();
                return;
            }

            this.Aim = current.GetPointerPose(out Pose aim) ? aim : null;
            this.NearAim = this.ReadNearAim(current, head);

            // Keep recognizing the held hand for interaction and movement.
            // A grab or uncertain menu finger only suppresses menu activation.
            if (
                holding
                || !current.IsHighConfidence
                || !current.GetFingerIsHighConfidence(finger)
            )
            {
                this.SuppressMenuGesture();
                return;
            }

            // Only our joint-based classifier delivers the menu pinch edge.
            bool pinching =
                finger == HandFinger.Middle
                    ? this.HasMiddleContact()
                    : this.Gesture == PinchFor(finger);
            if (newHand)
            {
                // Starting or reacquiring tracking with a closed pinch must not
                // select a menu.
                this._delivered = pinching;
            }

            if (!pinching)
            {
                this._pinchSince = -1f;
                this._delivered = false;
            }

            this.DeliverPinch(holdSeconds, pinching);
        }

        /// <summary>
        /// Maps the chosen menu finger to its precise pinch gesture.
        /// </summary>
        /// <param name="finger">The menu or hint finger.</param>
        /// <returns>The corresponding classified gesture.</returns>
        private static HandGesture PinchFor(HandFinger finger) =>
            finger switch
            {
                HandFinger.Index => HandGesture.PinchIndex,
                HandFinger.Middle => HandGesture.PinchMiddle,
                HandFinger.Ring => HandGesture.PinchRing,
                HandFinger.Pinky => HandGesture.PinchPinky,
                _ => HandGesture.Unknown,
            };

        /// <summary>
        /// Reads a pointing axis from the wrist toward the knuckles.
        /// </summary>
        /// <param name="hand">The native joint observation provider.</param>
        /// <param name="head">The orientation of the player.</param>
        /// <returns>
        /// Pointing pose originating at the front of the palm.
        /// </returns>
        private Pose? ReadNearAim(Hand hand, Transform head)
        {
            this.ThumbIndexSpace = null;
            if (
                !hand.GetJointPose(HandJointId.HandIndex1, out Pose index)
                || !hand.GetJointPose(HandJointId.HandMiddle1, out Pose middle)
                || !hand.GetJointPose(HandJointId.HandRing1, out Pose ring)
            )
            {
                return null;
            }

            if (hand.GetJointPose(HandJointId.HandThumb2, out Pose thumb))
            {
                this.ThumbIndexSpace = Vector3.Lerp(
                    thumb.position,
                    index.position,
                    UnitConstants.Half
                );
            }

            Vector3 side = Vector3.Lerp(
                index.position,
                ring.position,
                UnitConstants.Half
            );
            Vector3 knuckles = Vector3.Lerp(
                side,
                middle.position,
                UnitConstants.Half
            );
            Vector3 direction = knuckles - this.Wrist.position;
            if (direction.sqrMagnitude <= 0f)
            {
                return null;
            }

            return new Pose(
                knuckles,
                Quaternion.LookRotation(direction, head.up)
            );
        }

        /// <summary>
        /// Clears menu gesture timers without discarding the tracked pose.
        /// </summary>
        private void SuppressMenuGesture()
        {
            this._pinchSince = -1f;
            this._delivered = true;
        }

        /// <summary>
        /// Restores the grimoire hand input to its initial state.
        /// </summary>
        private void Reset()
        {
            this._recognizer.Reset();
            this.Aim = null;
            this.NearAim = null;
            this.ThumbIndexSpace = null;
            this._pinchSince = -1f;
            this._delivered = false;
            this._trackedHand = null;
            this.MenuPinched = false;
        }

        /// <summary>
        /// Releases the component&apos;s active subscriptions or resources.
        /// </summary>
        private void OnDisable() => this.Reset();

        /// <summary>Recognizes the middle finger from opposing pads.</summary>
        /// <returns>Whether the middle finger owns the contact.</returns>
        private bool HasMiddleContact()
        {
            ReadOnlySpan<Vector3> pads = this.Fingertips;
            Span<float> competing =
                stackalloc float[PauseGestureConstants.MenuCompetingPads];
            competing[0] = (pads[0] - pads[1]).sqrMagnitude;
            competing[1] = (
                pads[0] - pads[PauseGestureConstants.RingPad]
            ).sqrMagnitude;
            competing[UnitConstants.DiameterFactor] = (
                pads[0] - pads[PauseGestureConstants.PinkyPad]
            ).sqrMagnitude;
            float radius = GameConfiguration.Float(
                this._delivered
                    ? SettingId.Ui_Hands_MenuPinchRelease
                    : SettingId.Ui_Hands_MenuPinchGap
            );
            return IndexPinchContact.IsClosed(
                (pads[0] - pads[UnitConstants.DiameterFactor]).sqrMagnitude,
                competing,
                radius,
                GameConfiguration.Float(SettingId.Ui_Hands_PinchFingerMargin)
            );
        }

        /// <summary>Delivers one menu action per deliberate pinch.</summary>
        /// <param name="holdSeconds">The stability window.</param>
        /// <param name="pinching">
        /// Whether the contact belongs to the menu.
        /// </param>
        private void DeliverPinch(float holdSeconds, bool pinching)
        {
            if (!pinching || this._delivered)
            {
                return;
            }

            float now = Time.unscaledTime;
            if (this._pinchSince < 0f)
            {
                this._pinchSince = now;
            }

            if (now - this._pinchSince >= holdSeconds)
            {
                this.MenuPinched = true;
                this._delivered = true;
            }
        }

        /// <summary>
        /// Selects the connected tracked hand for the requested side.
        /// </summary>
        /// <param name="left">The left.</param>
        /// <param name="current">The current updated by this operation.</param>
        private void FindTrackedHand(bool left, ref Hand current)
        {
            foreach (Hand hand in this._hands)
            {
                if (
                    !hand
                    || !hand.isActiveAndEnabled
                    || !hand.IsConnected
                    || !hand.IsTrackedDataValid
                )
                {
                    continue;
                }

                if ((hand.Handedness == Handedness.Left) != left)
                {
                    continue;
                }

                if (!current || hand.IsHighConfidence)
                {
                    current = hand;
                }

                if (hand.IsHighConfidence)
                {
                    return;
                }
            }
        }
    }
}
