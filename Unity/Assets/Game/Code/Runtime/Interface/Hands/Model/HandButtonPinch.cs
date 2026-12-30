namespace Project.Interface
{
    using Project.Core.Configuration;
    using Project.Interactions;
    using UnityEngine;

    /// <summary>Recognizes index contact for world-space buttons.</summary>
    internal static class HandButtonPinch
    {
        /// <summary>Checks pinch directly on the tracked finger pads.</summary>
        /// <param name="hand">The current tracked sample.</param>
        /// <returns>Whether thumb and index are pinching.</returns>
        /// <param name="held">Whether a pinch is already locked.</param>
        /// <param name="release">Optional opening distance in metres.</param>
        internal static bool IsPinching(
            IGameHand hand,
            bool held,
            float? release = null
        )
        {
            if (hand.Fingertips.IsEmpty)
            {
                return hand.Gesture == HandGesture.PinchIndex;
            }

            float gap = GameConfiguration.Float(
                held
                    ? SettingId.Ui_Hands_BookPinchRelease
                    : SettingId.Ui_Hands_BookPinchGap
            );
            if (held && release.HasValue)
            {
                gap = release.Value;
            }

            float margin = held
                ? 0f
                : GameConfiguration.Float(SettingId.Ui_Hands_PinchFingerMargin);
            if (hand.NearAim is Pose palm)
            {
                // A fixed gap feels different on small and large hands.
                float length = Vector3.Distance(
                    palm.position,
                    hand.Wrist.position
                );
                float unit = GameConfiguration.Float(
                    SettingId.Ui_Hands_PinchPalmLength
                );
                (float min, float max) = Constants
                    .GrimoireViewConstants
                    .PinchScale;
                gap *= Mathf.Clamp(length / unit, min, max);
            }

            return HandItemController.IsIndexContact(
                hand.Fingertips,
                gap,
                margin
            );
        }
    }
}
