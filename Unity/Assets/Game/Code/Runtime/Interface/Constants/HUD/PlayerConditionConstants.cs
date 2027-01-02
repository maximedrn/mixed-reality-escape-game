namespace Project.Interface.Constants
{
    using UnityEngine;

    /// <summary>Life thresholds and technical values for injury feedback.</summary>
    internal static class PlayerConditionConstants
    {
        /// <summary>Remaining hearts at the blood-only stage.</summary>
        internal const int BloodHearts = 2;

        /// <summary>Remaining hearts at the grayscale stage.</summary>
        internal const int CriticalHearts = 1;

        /// <summary>Resource holding the effects and heartbeat voices.</summary>
        internal const string PrefabResource = "Effects/PlayerInjuryFeedback";

        /// <summary>Shader pass that only draws the blood film.</summary>
        internal const int BloodPass = 0;

        /// <summary>Shader pass that grades the scene and draws the film.</summary>
        internal const int CriticalPass = 1;

        /// <summary>Seconds in a minute.</summary>
        internal const float SecondsPerMinute = 60f;

        /// <summary>Units in the authored saturation range.</summary>
        internal const float Percent = 100f;

        /// <summary>Time reserved to hand the next beat to the audio thread.</summary>
        internal const double AudioLead = .10;

        /// <summary>Peak of the first pulse in the trimmed beat sample.</summary>
        internal const float FirstPulse = .038f;

        /// <summary>Peak of the second pulse in the trimmed beat sample.</summary>
        internal const float SecondPulse = .183f;

        /// <summary>Half duration of one visual pulse.</summary>
        internal const float PulseHalfWidth = .073f;

        /// <summary>Relative intensity of the second visual pulse.</summary>
        internal const float SecondPulseWeight = .48f;

        /// <summary>Opacity of the blood texture.</summary>
        internal static readonly int BloodOpacity = Shader.PropertyToID(
            "_BloodOpacity"
        );

        /// <summary>Inward spread of the peripheral blood texture.</summary>
        internal static readonly int BloodCoverage = Shader.PropertyToID(
            "_BloodCoverage"
        );

        /// <summary>Opacity change at the peak of one beat.</summary>
        internal static readonly int BloodPulse = Shader.PropertyToID(
            "_BloodPulse"
        );

        /// <summary>Colour saturation of the room in critical condition.</summary>
        internal static readonly int SceneSaturation = Shader.PropertyToID(
            "_SceneSaturation"
        );

        /// <summary>Exposure multiplier of the critical room.</summary>
        internal static readonly int SceneExposure = Shader.PropertyToID(
            "_SceneExposure"
        );

        /// <summary>Peripheral darkening of the critical room.</summary>
        internal static readonly int Vignette = Shader.PropertyToID(
            "_Vignette"
        );
    }
}
