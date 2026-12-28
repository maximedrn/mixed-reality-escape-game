namespace Project.Interactions
{
    /// <summary>
    /// Recognized finger configurations from tracked hand joints.
    /// </summary>
    public enum HandGesture
    {
        /// <summary>The sample is unavailable or ambiguous.</summary>
        Unknown,

        /// <summary>All four fingers are extended.</summary>
        OpenHand,

        /// <summary>All four fingers are curled.</summary>
        ClosedHand,

        /// <summary>
        /// The index finger is extended while the others are curled.
        /// </summary>
        Point,

        /// <summary>The thumb touches the index fingertip.</summary>
        PinchIndex,

        /// <summary>The thumb touches the middle fingertip.</summary>
        PinchMiddle,

        /// <summary>The thumb touches the ring fingertip.</summary>
        PinchRing,

        /// <summary>The thumb touches the little fingertip.</summary>
        PinchPinky,
    }
}
