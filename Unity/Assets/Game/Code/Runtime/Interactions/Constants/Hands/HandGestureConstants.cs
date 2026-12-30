namespace Project.Interactions.Constants
{
    /// <summary>
    /// Feature dimensions and labeled examples for the embedded hand KNN.
    /// </summary>
    public static class HandGestureConstants
    {
        /// <summary>
        /// Four reach features followed by four thumb-tip distances.
        /// </summary>
        public const int PoseFeatureCount = 8;

        /// <summary>Three normalized velocity components.</summary>
        public const int MotionFeatureCount = 3;

        /// <summary>
        /// Maximum neighbors retained in the allocation-free classifier.
        /// </summary>
        public const int MaxNeighbors = 5;

        /// <summary>
        /// Index reach feature and first thumb-distance feature indices.
        /// </summary>
        public const int IndexExtension = 0;

        /// <summary>Middle reach feature index.</summary>
        public const int MiddleExtension = 1;

        /// <summary>Ring reach feature index.</summary>
        public const int RingExtension = 2;

        /// <summary>Little finger reach feature index.</summary>
        public const int PinkyExtension = 3;

        /// <summary>Thumb to index distance feature index.</summary>
        public const int IndexDistance = 4;

        /// <summary>Thumb to middle distance feature index.</summary>
        public const int MiddleDistance = 5;

        /// <summary>Thumb to ring distance feature index.</summary>
        public const int RingDistance = 6;

        /// <summary>Thumb to little finger distance feature index.</summary>
        public const int PinkyDistance = 7;

        /// <summary>Velocity X feature index.</summary>
        public const int MotionX = 0;

        /// <summary>Velocity Y feature index.</summary>
        public const int MotionY = 1;

        /// <summary>Velocity Z feature index.</summary>
        public const int MotionZ = 2;

        /// <summary>Normalization divisor for wrist-to-tip reach.</summary>
        public const float ReachScale = 8.5f;

        /// <summary>Normalization divisor for thumb-to-tip contact.</summary>
        public const float ContactScale = 4f;

        /// <summary>Number of fingers used to estimate hand size.</summary>
        public const int FingerCount = 4;

        /// <summary>Separation needed to infer a webcam pinch digit.</summary>
        internal const float WebcamPinchMargin = .05f;
    }
}
