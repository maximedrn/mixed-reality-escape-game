namespace Project.Interface.Constants
{
    /// <summary>Technical literals owned by GrimoirePageCapture.</summary>
    internal static class GrimoirePageCaptureConstants
    {
        /// <summary>Value used by GrimoirePageCapture.CaptureLayer.</summary>
        internal const int CaptureLayer = 30;

        /// <summary>Value used by GrimoirePageCapture.PageWidth.</summary>
        internal const float PageWidthPageWidth = .345f;

        /// <summary>Value used by GrimoirePageCapture.PageWidth.</summary>
        internal const float PageWidthPageWidth2 = .00076f;

        /// <summary>Value used by GrimoirePageCapture.PageHeight.</summary>
        internal const float PageHeightPageHeight = .535f;

        /// <summary>Value used by GrimoirePageCapture.PageCenter.</summary>
        internal const float PageCenterPageCenter = .1785f;

        /// <summary>
        /// Value used by GrimoirePageCapture.EnsureResources.
        /// </summary>
        internal const string GrimoirePageOverlayCamera =
            "Grimoire Page Overlay Camera";

        /// <summary>
        /// Value used by GrimoirePageCapture.EnsureResources.
        /// </summary>
        internal const string OutgoingPageFace = "Outgoing page face";

        /// <summary>
        /// Value used by GrimoirePageCapture.EnsureResources.
        /// </summary>
        internal const string IncomingPageFace = "Incoming page face";

        /// <summary>Value used by GrimoirePageCapture.Render.</summary>
        internal const string PageFaceCapture = "Page face capture";

        /// <summary>Value used by GrimoirePageCapture.Render.</summary>
        internal const string VellumBackground = "Vellum background";

        /// <summary>Physical width of a captured page in metres.</summary>
        internal const float PageWidth =
            PageWidthPageWidth / PageWidthPageWidth2;

        /// <summary>Physical height of a captured page in metres.</summary>
        internal const float PageHeight =
            PageHeightPageHeight / PageWidthPageWidth2;

        /// <summary>Physical center of a captured page in metres.</summary>
        internal const float PageCenter =
            PageCenterPageCenter / PageWidthPageWidth2;
    }
}
