namespace Project.Interface
{
    using System;
    using Project.Interactions;
    using UnityEngine;

    /// <summary>
    /// A hand observation used by grimoire and item interactions.
    /// </summary>
    internal interface IGameHand
    {
        /// <summary>
        /// Gets a value indicating whether the hand is tracked.
        /// </summary>
        bool Tracked { get; }

        /// <summary>Gets the gesture delivered to gameplay.</summary>
        HandGesture Gesture { get; }

        /// <summary>
        /// Gets a value indicating whether a menu gesture fired.
        /// </summary>
        bool MenuPinched { get; }

        /// <summary>
        /// Gets the valid native aim pose for remote selection.
        /// </summary>
        Pose? Aim { get; }

        /// <summary>
        /// Gets the aiming axis along the physical index finger.
        /// </summary>
        Pose? NearAim { get; }

        /// <summary>Gets the gap between thumb and index bases.</summary>
        Vector3? ThumbIndexSpace { get; }

        /// <summary>Gets the world-space wrist pose.</summary>
        Pose Wrist { get; }

        /// <summary>Gets the world-space index position.</summary>
        Vector3 IndexTip { get; }

        /// <summary>Gets the world-space thumb position.</summary>
        Vector3 ThumbTip { get; }

        /// <summary>Gets the contact pads in thumb-first order.</summary>
        ReadOnlySpan<Vector3> Fingertips { get; }

        /// <summary>
        /// Gets a value indicating whether PC simulates a grip.
        /// </summary>
        bool SimulatedGrip { get; }
    }
}
