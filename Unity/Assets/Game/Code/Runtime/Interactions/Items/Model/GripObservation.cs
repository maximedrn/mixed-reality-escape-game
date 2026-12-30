namespace Project.Interactions
{
    using UnityEngine;

    /// <summary>A classified hand pose and its physical grip anchors.</summary>
    public readonly struct GripObservation
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="GripObservation"/>
        /// struct.
        /// </summary>
        /// <param name="tracked">Whether the tracked pose is valid.</param>
        /// <param name="gesture">The classified hand gesture.</param>
        /// <param name="wrist">The tracked wrist pose.</param>
        /// <param name="tip">The fallback point for near interaction.</param>
        /// <param name="simulated">
        /// Whether the grip comes from PC controls.
        /// </param>
        /// <param name="knuckles">The tracked center of the knuckles.</param>
        /// <param name="fingerWeb">
        /// The space between the thumb and index.
        /// </param>
        public GripObservation(
            bool tracked,
            HandGesture gesture,
            Pose wrist,
            Vector3 tip,
            bool simulated = false,
            Vector3? knuckles = null,
            Vector3? fingerWeb = null
        )
        {
            this.Tracked = tracked;
            this.Gesture = gesture;
            this.Wrist = wrist;
            this.Tip = tip;
            this.Simulated = simulated;
            this.Knuckles = knuckles;
            this.FingerWeb = fingerWeb;
        }

        /// <summary>
        /// Gets a value indicating whether tracking is valid.
        /// </summary>
        public bool Tracked { get; }

        /// <summary>Gets the classified gesture.</summary>
        public HandGesture Gesture { get; }

        /// <summary>Gets the measured wrist pose.</summary>
        public Pose Wrist { get; }

        /// <summary>Gets the point for near interaction.</summary>
        public Vector3 Tip { get; }

        /// <summary>
        /// Gets a value indicating whether the grip is simulated.
        /// </summary>
        public bool Simulated { get; }

        /// <summary>Gets the optional tracked center of the knuckles.</summary>
        public Vector3? Knuckles { get; }

        /// <summary>
        /// Gets the optional gap at the base of thumb and index.
        /// </summary>
        public Vector3? FingerWeb { get; }
    }
}
