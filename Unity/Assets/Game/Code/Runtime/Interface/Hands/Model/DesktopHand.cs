#if UNITY_EDITOR
namespace Project.Interface
{
    using System;
    using Project.Interactions;
    using UnityEngine;

    /// <summary>
    /// A desktop sample with the same contract as a tracked hand.
    /// </summary>
    internal sealed class DesktopHand : IGameHand
    {
        /// <inheritdoc/>
        public bool Tracked { get; private set; }

        /// <inheritdoc/>
        public HandGesture Gesture { get; private set; }

        /// <inheritdoc/>
        public bool MenuPinched { get; private set; }

        /// <inheritdoc/>
        public Pose Wrist { get; private set; }

        /// <inheritdoc/>
        public Pose? Aim => null;

        /// <inheritdoc/>
        public Pose? NearAim => null;

        /// <inheritdoc/>
        public Vector3? ThumbIndexSpace => null;

        /// <inheritdoc/>
        public Vector3 IndexTip => this.Wrist.position;

        /// <inheritdoc/>
        public Vector3 ThumbTip => this.Wrist.position;

        /// <inheritdoc/>
        public ReadOnlySpan<Vector3> Fingertips => default;

        /// <inheritdoc/>
        public bool SimulatedGrip => this.Gesture == HandGesture.ClosedHand;

        /// <summary>
        /// Delivers the synthetic hand sample for this frame.
        /// </summary>
        /// <param name="pose">The sampled pose in world space.</param>
        /// <param name="gesture">The translated PC control.</param>
        /// <param name="menu">Whether a menu gesture started.</param>
        internal void Sample(Pose pose, HandGesture gesture, bool menu)
        {
            this.Wrist = pose;
            this.Gesture = gesture;
            this.MenuPinched = menu;
            this.Tracked = true;
        }

        /// <summary>Cancels a hand without generating throw velocity.</summary>
        internal void LoseTracking()
        {
            this.Tracked = false;
            this.Gesture = HandGesture.Unknown;
            this.MenuPinched = false;
        }
    }
}
#endif
