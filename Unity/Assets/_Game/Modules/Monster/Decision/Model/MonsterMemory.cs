namespace Project.Monster
{
    using UnityEngine;

    /// <summary>Manages monster memory data and behavior.</summary>
    internal sealed class MonsterMemory
    {
        private readonly DifficultyProfile _profile;

        /// <summary>
        /// Initializes a new instance of the <see cref="MonsterMemory"/> class.
        /// </summary>
        /// <param name="profile">
        /// The difficulty or configuration profile in effect.
        /// </param>
        public MonsterMemory(DifficultyProfile profile) =>
            this._profile = profile;

        /// <summary>Gets the visual.</summary>
        public Track Visual { get; private set; }

        /// <summary>Gets the noise.</summary>
        public Track Noise { get; private set; }

        /// <summary>Gets the best.</summary>
        public Track Best =>
            (this.Visual != null && this.Visual.HasEstimate) switch
            {
                true => this.Visual,
                false when this.Noise != null && this.Noise.HasEstimate =>
                    this.Noise,
                false => null,
            };

        /// <summary>Stores.</summary>
        /// <param name="observation">The observation.</param>
        /// <returns>The resulting track.</returns>
        public Track Remember(MonsterObservation observation)
        {
            Track track =
                observation.Kind == ObservationKind.Vision
                    ? this.Visual
                    : this.Noise;
            track ??= new Track();
            track.Observation = observation;
            if (observation.Kind == ObservationKind.Vision)
            {
                this.Visual = track;
            }
            else
            {
                this.Noise = track;
            }

            return track;
        }

        /// <summary>Expires.</summary>
        /// <param name="now">The current time in seconds.</param>
        public void Expire(float now)
        {
            if (
                this.Visual != null
                && now - this.Visual.Observation.Timestamp
                    > this._profile.VisualMemoryDuration
            )
            {
                this.Visual = null;
            }

            if (
                this.Noise != null
                && now - this.Noise.Observation.Timestamp
                    > this._profile.NoiseMemoryDuration
            )
            {
                this.Noise = null;
            }
        }

        /// <summary>Checks for.</summary>
        /// <param name="track">The track.</param>
        /// <returns>Whether the stated condition holds.</returns>
        public bool Contains(Track track) =>
            track != null && (track == this.Visual || track == this.Noise);

        /// <summary>Discards.</summary>
        /// <param name="track">The track.</param>
        public void Forget(Track track)
        {
            if (track == this.Visual)
            {
                this.Visual = null;
            }

            if (track == this.Noise)
            {
                this.Noise = null;
            }
        }

        /// <summary>Manages track data and behavior.</summary>
        public sealed class Track
        {
            /// <summary>Gets or sets the observation.</summary>
            public MonsterObservation Observation { get; set; }

            /// <summary>Gets or sets the estimated.</summary>
            public Vector3 Estimated { get; set; }

            /// <summary>
            /// Gets or sets a value indicating whether has estimate.
            /// </summary>
            public bool HasEstimate { get; set; }
        }
    }
}
