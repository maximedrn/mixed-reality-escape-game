namespace Project.Interactions.Constants
{
    /// <summary>Budgets and tolerances for held compound colliders.</summary>
    internal static class HeldCollisionConstants
    {
        /// <summary>Reusable candidate buffer per hand.</summary>
        internal const int NearbyCapacity = 64;

        /// <summary>Minimum translational step worth sweeping.</summary>
        internal const float MinTravel = .00025f;

        /// <summary>Surface clearance in meters.</summary>
        internal const float SurfaceGap = .0015f;

        /// <summary>
        /// Maximum hand-driven rotation in degrees per second.
        /// </summary>
        internal const float TurnSpeed = 440f;

        /// <summary>Limits the energy of a push from noisy tracking.</summary>
        internal const float PushSpeed = 2.4f;

        /// <summary>Minimum rotation in degrees to run a shape check.</summary>
        internal const float RotationStep = .16f;
    }
}
