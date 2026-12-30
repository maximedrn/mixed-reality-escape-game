namespace Project.Puzzles
{
    /// <summary>Fixed solver budgets for the room scale chain.</summary>
    internal static class SpringChainConstants
    {
        /// <summary>Number of masses including the anchored top.</summary>
        internal const int MassCount = 8;

        /// <summary>
        /// Thickness of the collision shell along each chain segment.
        /// </summary>
        internal const float ChainRadius = .019f;

        /// <summary>Fixed timestep of the spring integrator.</summary>
        internal const float StepTime = 1f / 120f;

        /// <summary>
        /// Maximum substeps to recover from one rendered frame.
        /// </summary>
        internal const int MaxSteps = 5;

        /// <summary>
        /// Spring stiffness between the rendered control masses.
        /// </summary>
        internal const float Stiffness = 3400f;

        /// <summary>Velocity difference damped by each spring.</summary>
        internal const float Damping = 24f;

        /// <summary>Acceleration applied by the hand at the hook.</summary>
        internal const float HandSpring = 120f;

        /// <summary>
        /// Air and hand damping applied to the moving masses.
        /// </summary>
        internal const float Drag = 3.5f;

        /// <summary>Maximum per-spring elongation before projection.</summary>
        internal const float MaxStrain = 1.07f;

        /// <summary>
        /// Offset of the alternating links around the chain axis.
        /// </summary>
        internal const float LinkTwist = 90f;

        /// <summary>Chain payout speed during an unloaded tug.</summary>
        internal const float TugSpeed = .30f;

        /// <summary>Squared speed of a resting spring.</summary>
        internal const float RestSpeedSquared = .000009f;
    }
}
