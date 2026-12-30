namespace Project.Monster
{
    using UnityEngine;

    /// <summary>
    /// Represents a timestamped visual or auditory observation in the
    /// calibrated room.
    /// </summary>
    public readonly struct MonsterObservation
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="MonsterObservation"/>
        /// struct.
        /// </summary>
        /// <param name="kind">The kind.</param>
        /// <param name="origin">The origin.</param>
        /// <param name="direction">The direction.</param>
        /// <param name="timestamp">The timestamp.</param>
        /// <param name="band">The band.</param>
        /// <param name="intensity">The intensity.</param>
        public MonsterObservation(
            ObservationKind kind,
            Vector3 origin,
            Vector3 direction,
            float timestamp,
            VisualBand band = VisualBand.Investigate,
            float intensity = 0f
        )
        {
            this.Kind = kind;
            this.Origin = origin;
            this.Direction = direction;
            this.Timestamp = timestamp;
            this.Band = band;
            this.Intensity = intensity;
        }

        /// <summary>Gets the source of the observation.</summary>
        public ObservationKind Kind { get; }

        /// <summary>
        /// Gets the observation origin in room-local coordinates.
        /// </summary>
        public Vector3 Origin { get; }

        /// <summary>Gets the observed bearing.</summary>
        public Vector3 Direction { get; }

        /// <summary>
        /// Gets the time at which the observation was recorded.
        /// </summary>
        public float Timestamp { get; }

        /// <summary>Gets the visual detection band.</summary>
        public VisualBand Band { get; }

        /// <summary>Gets the observed noise intensity.</summary>
        public float Intensity { get; }
    }
}
