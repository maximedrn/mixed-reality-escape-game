namespace Project.Interface.Constants
{
    using Oculus.Interaction.Input;
    using Project.Interactions.Constants;

    /// <summary>
    /// Maps the Quest skeleton joints to the classifier feature order.
    /// </summary>
    internal static class HandTrackingConstants
    {
        /// <summary>
        /// The four tracked finger chains and their feature indices.
        /// </summary>
        internal static readonly (
            HandJointId End,
            HandJointId Tip,
            int Extension,
            int Distance
        )[] Fingers =
        {
            (
                HandJointId.HandIndex3,
                HandJointId.HandIndexTip,
                HandGestureConstants.IndexExtension,
                HandGestureConstants.IndexDistance
            ),
            (
                HandJointId.HandMiddle3,
                HandJointId.HandMiddleTip,
                HandGestureConstants.MiddleExtension,
                HandGestureConstants.MiddleDistance
            ),
            (
                HandJointId.HandRing3,
                HandJointId.HandRingTip,
                HandGestureConstants.RingExtension,
                HandGestureConstants.RingDistance
            ),
            (
                HandJointId.HandPinky3,
                HandJointId.HandPinkyTip,
                HandGestureConstants.PinkyExtension,
                HandGestureConstants.PinkyDistance
            ),
        };
    }
}
