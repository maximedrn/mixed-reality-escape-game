namespace Project.Interface.Constants
{
    using UnityEngine;

    /// <summary>Dimensions and artwork of the buttons.</summary>
    internal static class WorkshopGalleryControlsConstants
    {
        /// <summary>Radius of a button in metres.</summary>
        internal const float ButtonRadius = .054f;

        /// <summary>Spacing of button centers.</summary>
        internal const float ButtonPitch = .126f;

        /// <summary>Clearance behind the controls in metres.</summary>
        internal const float PanelClearance = .12f;

        /// <summary>Number of triangles around a round button.</summary>
        internal const int DiscSegments = 48;

        /// <summary>Vertex count of one triangle.</summary>
        internal const int TriangleCorners = 3;

        /// <summary>Radians in one turn around the button.</summary>
        internal const float FullTurnRadians = 2f * Mathf.PI;

        /// <summary>Inset of the button face inside its ring.</summary>
        internal const float FaceInset = .91f;

        /// <summary>Mesh separation used to avoid coplanar faces.</summary>
        internal const float SurfaceDepth = .0015f;

        /// <summary>Thickness of the vector strokes.</summary>
        internal const float GlyphStroke = .0022f;

        /// <summary>Maximum hand selection range.</summary>
        internal const float ButtonReach = 5f;

        /// <summary>Width of the visible white hand ray in metres.</summary>
        internal const float LaserWidth = .004f;

        /// <summary>Dimension multiplier for each positive size step.</summary>
        internal const float ScaleFactor = 1.06f;

        /// <summary>Number of size steps allowed in each direction.</summary>
        internal const int ScaleLimit = 16;

        /// <summary>Delay before a held resize button repeats.</summary>
        internal const float ScaleRepeatDelay = .42f;

        /// <summary>Seconds between resize repeats while pinching.</summary>
        internal const float ScaleRepeatInterval = .23f;

        /// <summary>Index opening needed to re-arm a gallery button.</summary>
        internal const float PinchRelease = .041f;

        /// <summary>Degrees turned by a press of the rotate button.</summary>
        internal const float RotationStep = 15f;

        /// <summary>Offset separating an axis letter from its sign.</summary>
        internal const float SignOffset = .31f;

        /// <summary>Length of a plus or minus bar.</summary>
        internal const float SignSpan = .19f;

        /// <summary>Radius of the rotation glyph.</summary>
        internal const float RotateGlyphRadius = .49f;

        /// <summary>Angular start of the rotation arrow.</summary>
        internal const float RotateGlyphStart = 39f;

        /// <summary>Angular sweep of the rotation arrow.</summary>
        internal const float RotateGlyphSweep = 264f;

        /// <summary>Number of strokes in the curved arrow.</summary>
        internal const int RotateGlyphSegments = 16;

        /// <summary>Length of the rotation arrowhead.</summary>
        internal const float RotateHeadLength = .25f;

        /// <summary>Offset from the viewer to the controls in metres.</summary>
        internal static readonly Vector3 PanelOffset = new(.43f, -.44f, 1.12f);

        /// <summary>Normal button face.</summary>
        internal static readonly Color32 Surface = new(32, 36, 49, 255);

        /// <summary>Fine rim around the dark button.</summary>
        internal static readonly Color32 Rim = new(76, 86, 107, 255);

        /// <summary>Face when a hand points at a button.</summary>
        internal static readonly Color32 Hover = new(223, 236, 255, 255);

        /// <summary>Face of an unavailable action.</summary>
        internal static readonly Color32 Inactive = new(26, 29, 39, 255);

        /// <summary>Normal symbol color.</summary>
        internal static readonly Color32 Ink = new(242, 247, 255, 255);

        /// <summary>Symbol color on the light hover face.</summary>
        internal static readonly Color32 DarkInk = new(26, 42, 67, 255);

        /// <summary>Muted symbol on unavailable controls.</summary>
        internal static readonly Color32 MutedInk = new(119, 130, 151, 255);

        /// <summary>Grid positions in columns and rows.</summary>
        internal static readonly (
            AssetGalleryCommand Command,
            float X,
            float Y
        )[] Layout =
        {
            (AssetGalleryCommand.Previous, -.5f, 2f),
            (AssetGalleryCommand.Next, .5f, 2f),
            (AssetGalleryCommand.Narrower, -.5f, 1f),
            (AssetGalleryCommand.Wider, .5f, 1f),
            (AssetGalleryCommand.Shorter, -.5f, 0f),
            (AssetGalleryCommand.Taller, .5f, 0f),
            (AssetGalleryCommand.Shallower, -.5f, -1f),
            (AssetGalleryCommand.Deeper, .5f, -1f),
            (AssetGalleryCommand.Rotate, 0f, -2f),
        };

        /// <summary>Arrow toward the next exhibit.</summary>
        internal static readonly Vector2[] Arrow =
        {
            new(-.46f, 0f),
            new(.43f, 0f),
            new(.43f, 0f),
            new(.12f, .29f),
            new(.43f, 0f),
            new(.12f, -.29f),
        };

        /// <summary>Strokes of the width label.</summary>
        internal static readonly Vector2[] WidthGlyph =
        {
            new(-.62f, .29f),
            new(-.12f, -.29f),
            new(-.62f, -.29f),
            new(-.12f, .29f),
        };

        /// <summary>Strokes of the height label.</summary>
        internal static readonly Vector2[] HeightGlyph =
        {
            new(-.62f, .29f),
            new(-.37f, -.01f),
            new(-.12f, .29f),
            new(-.37f, -.01f),
            new(-.37f, -.01f),
            new(-.37f, -.29f),
        };

        /// <summary>Strokes of the depth label.</summary>
        internal static readonly Vector2[] DepthGlyph =
        {
            new(-.62f, .29f),
            new(-.12f, .29f),
            new(-.12f, .29f),
            new(-.62f, -.29f),
            new(-.62f, -.29f),
            new(-.12f, -.29f),
        };
    }
}
