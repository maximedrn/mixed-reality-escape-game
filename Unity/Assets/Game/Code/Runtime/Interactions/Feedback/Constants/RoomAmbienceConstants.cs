namespace Project.Interactions.Constants
{
    /// <summary>
    /// Technical defaults shared by environmental sound voices.
    /// </summary>
    internal static class RoomAmbienceConstants
    {
        /// <summary>Object name assigned to the score voice.</summary>
        internal const string Score = "Room score";

        /// <summary>Object name assigned to the distant sound voice.</summary>
        internal const string Background = "Distant room sounds";

        /// <summary>
        /// Drop from ear height to the surrounding sound source.
        /// </summary>
        internal const float SoundDrop = .55f;

        /// <summary>Degrees corresponding to a full turn.</summary>
        internal const float FullTurn = 360f;

        /// <summary>Transition volume per second when play is paused.</summary>
        internal const float FadeRate = .30f;

        /// <summary>Choices needed to avoid repeating a sound.</summary>
        internal const int MinimumChoices = 2;

        /// <summary>
        /// Short block of mixed audio to measure after resume.
        /// </summary>
        internal const int MeterSamples = 256;

        /// <summary>Allows the audio device and fade to settle.</summary>
        internal const float MeterDelay = 3.2f;
    }
}
