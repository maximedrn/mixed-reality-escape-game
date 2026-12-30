namespace Project.Interactions.Constants
{
    /// <summary>Technical parameters of the vial visuals.</summary>
    internal static class VialVisualConstants
    {
        /// <summary>Pigment channel of the liquid material.</summary>
        internal const string PigmentProperty = "_BaseColor";

        /// <summary>World plane for clipping the dyed volume.</summary>
        internal const string PlaneProperty = "_LiquidPlane";

        /// <summary>Material mode for the surface and stream.</summary>
        internal const string Style = "_Style";

        /// <summary>Length of the small ballistic strip.</summary>
        internal const int StreamSegments = 13;

        /// <summary>Fill fraction of a fresh bottle.</summary>
        internal const float FullAmount = .63f;

        /// <summary>Smallest visible remaining fill.</summary>
        internal const float EmptyVolumeEpsilon = .00001f;

        /// <summary>Seconds for a unit of fill to drain.</summary>
        internal const float EmptySeconds = 6.8f;

        /// <summary>Fill regenerated per second by a puzzle vial.</summary>
        internal const float RefillRate = .83f;

        /// <summary>Minimum upright dot for refilling.</summary>
        internal const float RefillAngle = .91f;

        /// <summary>Overlap between the meniscus and the volume.</summary>
        internal const float SurfaceInset = .002f;

        /// <summary>Exit speed of the liquid in metres per second.</summary>
        internal const float StreamSpeed = .52f;

        /// <summary>Time sampled in the falling arc.</summary>
        internal const float StreamLifetime = .45f;

        /// <summary>Collision probe gap above the opening.</summary>
        internal const float ProbeOffset = .0019f;

        /// <summary>Maximum contacts per liquid collision segment.</summary>
        internal const int StreamProbeCapacity = 8;

        /// <summary>
        /// Samples fixed to the glass before the falling arc.
        /// </summary>
        internal const int RimSamples = 3;

        /// <summary>
        /// Start of the strand relative to the outside of the rim.
        /// </summary>
        internal const float RimAttachment = .74f;

        /// <summary>
        /// Tangential drift as the liquid slides around the rim.
        /// </summary>
        internal const float StreamSlide = .15f;

        /// <summary>Style index for the uncut stream.</summary>
        internal const float StreamStyle = 2f;

        /// <summary>Iterations to locate a horizontal surface.</summary>
        internal const int SolveIterations = 7;

        /// <summary>
        /// Color shader matrix converting world to cavity coordinates.
        /// </summary>
        internal const string CavityFrame = "_CavityFrame";

        /// <summary>
        /// Piecewise radial profile used by the surface shader.
        /// </summary>
        internal const string CavityProfile = "_CavityProfile";

        /// <summary>Number of sides around each measured ring.</summary>
        internal const int CavitySides = 20;

        /// <summary>
        /// Number of depth bins used to estimate liquid volume.
        /// </summary>
        internal const int CavityBins = 40;

        /// <summary>
        /// Largest extent of the clipping quad in cavity space.
        /// </summary>
        internal const float SliceSpan = 2.4f;

        /// <summary>Radial strata used to integrate the volume.</summary>
        internal const int CavityStrata = 3;

        /// <summary>
        /// Surface height and inner radius from the measured bottle.
        /// </summary>
        internal static readonly (float Y, float Radius)[] Rings =
        {
            (.017f, .20f),
            (.053f, .25f),
            (.126f, .366f),
            (.229f, .439f),
            (.246f, .453f),
            (.323f, .465f),
            (.373f, .445f),
            (.387f, .413f),
            (.405f, .370f),
            (.444f, .279f),
            (.484f, .196f),
            (.517f, .137f),
            (.836f, .106f),
            (.882f, .112f),
            (.969f, .120f),
            (.993f, .113f),
        };
    }
}
