#if UNITY_EDITOR
namespace Project.Interface.Constants
{
    using UnityEngine;

    /// <summary>
    /// Rendering parameters for the editor's monster overlay.
    /// </summary>
    internal static class ObservationDrawConstants
    {
        /// <summary>The unlit vertex-color shader for debug lines.</summary>
        internal const string LineShader = "Sprites/Default";

        /// <summary>Name of the path renderer.</summary>
        internal const string RouteName = "Observation Route";

        /// <summary>Name of the vision renderer.</summary>
        internal const string VisionName = "Observation Vision";

        /// <summary>Name of each sound marker.</summary>
        internal const string SoundName = "Observation Sound";

        /// <summary>Number of sides in the cone and sound rings.</summary>
        internal const int Segments = 24;

        /// <summary>Consecutive perimeter steps between cone spokes.</summary>
        internal const int SpokeSpacing = 6;

        /// <summary>Extra endpoints for each trip to the cone apex.</summary>
        internal const int SpokeVertices = 2;

        /// <summary>Number of vertices to connect and close the cone.</summary>
        internal const int ConeVertices =
            Segments + 1 + (Segments / SpokeSpacing * SpokeVertices);

        /// <summary>Number of recent audible locations retained.</summary>
        internal const int SoundCapacity = 5;

        /// <summary>Angle of a full turn in radians.</summary>
        internal const float FullTurn = Mathf.PI * 2f;

        /// <summary>Line width in metres.</summary>
        internal const float LineWidth = .018f;

        /// <summary>Lift above the walkable surface in metres.</summary>
        internal const float PathLift = .065f;

        /// <summary>Radius of a sound marker in metres.</summary>
        internal const float SoundRadius = .24f;

        /// <summary>Visibility window measured in simulation seconds.</summary>
        internal const float SoundSeconds = 4f;

        /// <summary>Insets of the desktop legend in pixels.</summary>
        internal const float LegendMargin = 12f;

        /// <summary>Width of the desktop legend in pixels.</summary>
        internal const float LegendWidth = 250f;

        /// <summary>Height of a legend row in pixels.</summary>
        internal const float LegendRow = 22f;

        /// <summary>Padding around the text in the legend.</summary>
        internal const float LegendPadding = 7f;

        /// <summary>Number of colored rows in the legend.</summary>
        internal const int LegendRows = 3;

        /// <summary>
        /// Azure waypoints from the current navigation route.
        /// </summary>
        internal static readonly Color RouteColor = new(.31f, .86f, 1f);

        /// <summary>Amber geometric field of vision.</summary>
        internal static readonly Color VisionColor = new(1f, .72f, .27f);

        /// <summary>Magenta markers for recent accepted sounds.</summary>
        internal static readonly Color HearingColor = new(1f, .45f, .85f);
    }
}
#endif
