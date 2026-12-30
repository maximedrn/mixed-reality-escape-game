namespace Project.Interface.Constants
{
    using UnityEngine;

    /// <summary>Geometry and rendering values for the injury view.</summary>
    internal static class PlayerConditionConstants
    {
        /// <summary>Remaining hearts at the blood-only stage.</summary>
        internal const int BloodHearts = 2;

        /// <summary>Remaining hearts at the grayscale stage.</summary>
        internal const int CriticalHearts = 1;

        /// <summary>Priority over the room's shared grading profile.</summary>
        internal const float VolumePriority = 100f;

        /// <summary>Depth used for camera culling.</summary>
        internal const float CullingDepth = 1f;

        /// <summary>Material property for the blood intensity.</summary>
        internal const string Opacity = "_Opacity";

        /// <summary>Material property for the last heart's spread.</summary>
        internal const string Critical = "_Critical";

        /// <summary>Normalized corners used by the stereo overlay.</summary>
        internal static readonly Vector3[] ScreenCorners =
        {
            new(-1f, -1f, 0f),
            new(-1f, 1f, 0f),
            new(1f, 1f, 0f),
            new(1f, -1f, 0f),
        };

        /// <summary>Indices for the two screen-space triangles.</summary>
        internal static readonly int[] ScreenTriangles = { 0, 1, 2, 0, 2, 3 };
    }
}
