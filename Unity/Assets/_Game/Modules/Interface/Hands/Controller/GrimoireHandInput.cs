namespace Project.Interface
{
    using Oculus.Interaction.Input;
    using Project.Core.Configuration;
    using Project.Interactions;
    using UnityEngine;

    /// <summary>
    /// Recognizes the menu gesture from the tracked Interaction SDK hand.
    /// </summary>
    public sealed class GrimoireHandInput : MonoBehaviour
    {
        private readonly TrackedHandGesture _recognizer = new();

        [SerializeField]
        private Hand[] _hands;

        private float _palmSince = -1f;
        private float _pinchSince = -1f;
        private bool _delivered;
        private Hand _trackedHand;
        private HandFinger _trackedFinger;

        /// <summary>Gets a value indicating whether palm open.</summary>
        public bool PalmOpen { get; private set; }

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
        /// Gets the world-space wrist velocity for physical interactions.
        /// </summary>
        public Vector3 Velocity => this._recognizer.Velocity;

        /// <summary>Gets the world-space index pointing direction.</summary>
        public Vector3 IndexDirection => this._recognizer.IndexDirection;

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

            Vector3 palm = wrist.rotation * (left ? Vector3.up : Vector3.down);
            Vector3 direction = wrist.position - head.position;
            bool facingUp =
                Vector3.Dot(palm, Vector3.up)
                    >= GameConfiguration.Float(SettingId.Ui_Hands_Poll_FacingUp)
                && direction.sqrMagnitude
                    < GameConfiguration.Float(SettingId.Ui_Hands_Poll_FacingUp2)
                && Vector3.Dot(head.forward, direction.normalized)
                    > GameConfiguration.Float(
                        SettingId.Ui_Hands_Poll_FacingUp3
                    );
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

            // Keep recognizing the held hand for interaction and movement.
            // A grab or uncertain menu finger only suppresses menu activation.
            if (
                holding
                || this.Gesture == HandGesture.Unknown
                || !current.GetFingerIsHighConfidence(finger)
            )
            {
                this.SuppressMenuGesture();
                return;
            }

            // Only our joint-based classifier delivers the menu pinch edge.
            bool pinching =
                this.Gesture != HandGesture.Unknown
                && this.Gesture == PinchFor(finger);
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

            this.UpdatePalmGesture(holdSeconds, facingUp, pinching);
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
        /// Clears menu gesture timers without discarding the tracked pose.
        /// </summary>
        private void SuppressMenuGesture()
        {
            this._palmSince = -1f;
            this._pinchSince = -1f;
            this.PalmOpen = false;
            this._delivered = true;
        }

        /// <summary>
        /// Restores the grimoire hand input to its initial state.
        /// </summary>
        private void Reset()
        {
            this._recognizer.Reset();
            this._palmSince = -1f;
            this.PalmOpen = false;
            this._pinchSince = -1f;
            this._delivered = false;
            this._trackedHand = null;
            this.MenuPinched = false;
        }

        /// <summary>
        /// Releases the component&apos;s active subscriptions or resources.
        /// </summary>
        private void OnDisable() => this.Reset();

        /// <summary>
        /// Tracks palm orientation and the held pinch gesture.
        /// </summary>
        /// <param name="holdSeconds">The hold seconds.</param>
        /// <param name="facingUp">The facing up.</param>
        /// <param name="pinching">The pinching.</param>
        private void UpdatePalmGesture(
            float holdSeconds,
            bool facingUp,
            bool pinching
        )
        {
            if (!facingUp)
            {
                this._palmSince = -1f;
                this.PalmOpen = false;
                this._pinchSince = -1f;
            }
            else
            {
                if (this._palmSince < 0f)
                {
                    this._palmSince = Time.unscaledTime;
                }

                this.PalmOpen =
                    Time.unscaledTime - this._palmSince
                    >= GameConfiguration.Float(
                        SettingId.Ui_Hands_Poll_PalmOpen
                    );
                if (!pinching)
                {
                    this._pinchSince = -1f;
                    this._delivered = false;
                }
                else if (this.PalmOpen && !this._delivered)
                {
                    if (this._pinchSince < 0f)
                    {
                        this._pinchSince = Time.unscaledTime;
                    }

                    if (Time.unscaledTime - this._pinchSince >= holdSeconds)
                    {
                        this.MenuPinched = true;
                        this._delivered = true;
                    }
                }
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
                    || !hand.IsHighConfidence
                )
                {
                    continue;
                }

                if ((hand.Handedness == Handedness.Left) != left)
                {
                    continue;
                }

                current = hand;
                break;
            }
        }
    }
}
