namespace Project.Interactions.Constants
{
    /// <summary>Technical defaults for audio feedback voices.</summary>
    internal static class InteractionAudioConstants
    {
        /// <summary>Object name before the voice receives a clip.</summary>
        internal const string Voice = "Room sound voice";

        /// <summary>Gain of a slowly dropped prop.</summary>
        internal const float QuietImpact = .27f;

        /// <summary>Gain of a hard impact.</summary>
        internal const float LoudImpact = .85f;

        /// <summary>Impact speed corresponding to the loudest sample.</summary>
        internal const float LoudSpeed = 4f;

        /// <summary>
        /// Net stride necessary to reject stationary head sway.
        /// </summary>
        internal const float SwayRatio = .54f;

        /// <summary>Minimum spacing of physical contacts in seconds.</summary>
        internal const float ContactWindow = .095f;

        /// <summary>
        /// Small impacts stay audible below the AI threshold.
        /// </summary>
        internal const float AudibleSpeed = .23f;
    }
}
