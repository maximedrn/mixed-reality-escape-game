#if UNITY_EDITOR
namespace Project.Interface.Constants
{
    /// <summary>Editor preview state and probe geometry.</summary>
    internal static class DesktopRoomConstants
    {
        /// <summary>One-use editor session flag for desktop play.</summary>
        internal const string PreviewTicket = "Tohannic.DesktopSalon";

        /// <summary>The editor tab that owns desktop play inputs.</summary>
        internal const string GameViewType = "GameView";

        /// <summary>
        /// Name of the scanned floor mesh in the fixed scene.
        /// </summary>
        internal const string Floor = "FLOOR_EffectMesh";

        /// <summary>Buffer for hand and movement collision queries.</summary>
        internal const int HitCapacity = 32;

        /// <summary>Physical input's usual Windows scroll unit.</summary>
        internal const float ScrollUnit = 120f;

        /// <summary>Caps movement at the edge of a missed frame.</summary>
        internal const float MaxFrame = .05f;

        /// <summary>Start of the hand ray near the camera.</summary>
        internal const float NearHand = .16f;

        /// <summary>Reach required for a useful hand sample.</summary>
        internal const float IdleHand = .50f;

        /// <summary>
        /// Minimum cursor pulse beyond the shared pinch debounce.
        /// </summary>
        internal const float MousePulseMargin = .035f;

        /// <summary>Maximum desktop pitch angle.</summary>
        internal const float MaxPitch = 80f;

        /// <summary>Start height of the camera-relative floor probe.</summary>
        internal const float FloorProbe = 3.5f;

        /// <summary>Capsule radius for wall and furniture collision.</summary>
        internal const float BodyRadius = .16f;

        /// <summary>Extra space left near visible surfaces.</summary>
        internal const float SurfaceMargin = .025f;
    }
}
#endif
