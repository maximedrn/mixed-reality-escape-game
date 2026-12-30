namespace Project.Interface.Constants
{
    /// <summary>Editor-only settings for the simulated player.</summary>
    internal static class MonsterObservationConstants
    {
        /// <summary>Session key for a pending difficulty observation.</summary>
        internal const string ObservationTicket = "Tohannic.MonsterObservation";

        /// <summary>Marker for an ordinary desktop launch.</summary>
        internal const int NoObservation = -1;

        /// <summary>
        /// Horizontal camera offset from the dummy in metres.
        /// </summary>
        internal const float SpectatorOffset = .62f;

        /// <summary>
        /// Extra elevation over the dummy viewpoint in metres.
        /// </summary>
        internal const float SpectatorRise = .30f;

        /// <summary>Diameter of the visible dummy in metres.</summary>
        internal const float AvatarWidth = .40f;

        /// <summary>Height of the visible dummy in metres.</summary>
        internal const float AvatarHeight = 1.60f;

        /// <summary>Maximum dummy rotation in degrees per second.</summary>
        internal const float TurnRate = 112f;

        /// <summary>
        /// Duration of a walking and waiting phase in seconds.
        /// </summary>
        internal const float Segment = 3.25f;

        /// <summary>Fraction of the production walking speed.</summary>
        internal const float Stride = .72f;

        /// <summary>Fraction of each phase spent walking.</summary>
        internal const float Rest = .48f;

        /// <summary>Yaw change between two phases in degrees.</summary>
        internal const float Corner = 90f;

        /// <summary>Response of the spectator camera to the dummy.</summary>
        internal const float ViewSmoothing = 5f;
    }
}
