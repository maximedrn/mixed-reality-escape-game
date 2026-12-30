namespace Project.Puzzles
{
    /// <summary>Material property used by the textured mixing vessel.</summary>
    internal static class AlchemyConstants
    {
        /// <summary>Amount of new pigment blended per accepted dose.</summary>
        internal const float DyeBlend = .38f;

        /// <summary>Rounding margin for the measured volume.</summary>
        internal const float VolumeEpsilon = .00001f;

        /// <summary>Local height of the pool when it starts filling.</summary>
        internal const float PoolBottom = .083f;

        /// <summary>Width fraction inside the narrow base of the pot.</summary>
        internal const float PoolBaseWidth = .63f;

        /// <summary>Dense but short-lived drops in the failed mix.</summary>
        internal const int SplashCount = 18;

        /// <summary>Count of expanding black smoke billboards.</summary>
        internal const int SmokeCount = 12;

        /// <summary>The URP lit shader's base tint.</summary>
        internal const string BaseColor = "_BaseColor";

        /// <summary>Shader draw mode for the fixed cauldron surface.</summary>
        internal const float PoolStyle = 3f;

        /// <summary>Material property selecting fill, cap or pool.</summary>
        internal const string Style = "_Style";

        /// <summary>Small burst when the last dose settles.</summary>
        internal const int ReadyPuffs = 3;

        /// <summary>Ring of bubbles confirming a reached quantity.</summary>
        internal const int DosePuffs = 7;

        /// <summary>Minimum upward orientation while filling.</summary>
        internal const float FillTilt = 0f;

        /// <summary>Sample rate of the shared short chime.</summary>
        internal const int ToneSampleRate = 22050;

        /// <summary>Short envelope duration in seconds.</summary>
        internal const float ToneLength = .19f;

        /// <summary>Peak amplitude of an individual chime.</summary>
        internal const float ToneVolume = .34f;
    }
}
