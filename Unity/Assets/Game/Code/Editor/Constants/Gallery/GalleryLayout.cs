namespace Project.Editor.Constants
{
    using UnityEngine;

    /// <summary>Shared viewer and gallery build parameters.</summary>
    internal static class GalleryLayout
    {
        /// <summary>Viewer path.</summary>
        internal const string ViewerPath =
            ArtAssetPathsConstants.InterfacePrefabs
            + "AnimationGalleryViewer.prefab";

        /// <summary>Hand count.</summary>
        internal const int HandCount = 2;

        /// <summary>Desktop field.</summary>
        internal const float DesktopField = 76f;

        /// <summary>Desktop pitch.</summary>
        internal const float DesktopPitch = 5f;

        /// <summary>Menu.</summary>
        internal const string Menu = "Tohannic/Monster/";

        /// <summary>Output.</summary>
        internal const string Output =
            "../artifacts/motion/quest/Tohannic-Animations.apk";

        /// <summary>Package.</summary>
        internal const string Package = Project
            .Core
            .Constants
            .GameProduct
            .AndroidPackage;

        /// <summary>Product.</summary>
        internal const string Product = "Tohannic - Animations";

        /// <summary>Build menu.</summary>
        internal const string BuildMenu = Menu + "Build Quest Animations";

        /// <summary>Generate menu.</summary>
        internal const string GenerateMenu = Menu + "Generate Animation Scenes";

        /// <summary>Studio.</summary>
        internal static readonly Color32 Studio = new Color32(32, 35, 40, 255);
    }
}
