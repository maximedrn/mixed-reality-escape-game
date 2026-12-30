namespace Project.Interface.Constants
{
    using UnityEngine;

    /// <summary>
    /// World-space layout for the gabarits in the viewing bay.
    /// </summary>
    internal static class WorkshopGalleryConstants
    {
        /// <summary>
        /// Authored resting pose of the monster in the catalog.
        /// </summary>
        internal const string IdlePose = "idle";

        /// <summary>Minimum distance in front of the headset.</summary>
        internal const float MinimumDepth = 1.65f;

        /// <summary>Extra distance for large displays.</summary>
        internal const float FramingMargin = .78f;

        /// <summary>Travel in metres before recentering.</summary>
        internal const float RecenterDistance = 1f;

        /// <summary>Height of the exhibit below eye level in metres.</summary>
        internal const float ExhibitDrop = .62f;

        /// <summary>Horizontal gaze change that can move the anchor.</summary>
        internal const float RecenterAngle = 36f;

        /// <summary>Head turn beyond the control aiming allowance.</summary>
        internal const float RecenterWhileAimingAngle = 65f;

        /// <summary>Seconds a head turn must hold to move the anchor.</summary>
        internal const float RecenterDelay = .30f;

        /// <summary>Minimum valid flat component of a look vector.</summary>
        internal const float MinimumHorizontalLook = .20f;

        /// <summary>Allowed error on each fitted dimension in metres.</summary>
        internal const float FitTolerance = .002f;

        /// <summary>Coordinate of the width in the fit volume.</summary>
        internal const int WidthAxis = 0;

        /// <summary>Coordinate of the height in the fit volume.</summary>
        internal const int HeightAxis = 1;

        /// <summary>Coordinate of the depth in the fit volume.</summary>
        internal const int DepthAxis = 2;

        /// <summary>Signed positions of the eight target corners.</summary>
        internal static readonly Vector3[] Corners =
        {
            new(-1f, -1f, -1f),
            new(1f, -1f, -1f),
            new(1f, -1f, 1f),
            new(-1f, -1f, 1f),
            new(-1f, 1f, -1f),
            new(1f, 1f, -1f),
            new(1f, 1f, 1f),
            new(-1f, 1f, 1f),
        };
    }
}
