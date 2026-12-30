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

        /// <summary>Font path.</summary>
        internal const string FontPath =
            "Assets/Game/Art/Interface/Fonts/SourceSans/SourceSans.ttf";

        /// <summary>Hand count.</summary>
        internal const int HandCount = 2;

        /// <summary>Tilt.</summary>
        internal const float Tilt = -22f;

        /// <summary>Distance.</summary>
        internal const float Distance = 1.18f;

        /// <summary>Pixel.</summary>
        internal const float Pixel = .00055f;

        /// <summary>Heading.</summary>
        internal const int Heading = 52;

        /// <summary>Instruction.</summary>
        internal const int Instruction = 32;

        /// <summary>Split.</summary>
        internal const float Split = .43f;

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

        /// <summary>Background.</summary>
        internal static readonly Color32 Background = new Color32(
            23,
            19,
            20,
            230
        );

        /// <summary>Title color.</summary>
        internal static readonly Color32 TitleColor = new Color32(
            255,
            215,
            144,
            255
        );

        /// <summary>Hint color.</summary>
        internal static readonly Color32 HintColor = new Color32(
            252,
            244,
            224,
            255
        );

        /// <summary>Strip size.</summary>
        internal static readonly Vector2 StripSize = new Vector2(1140, 144);
    }
}
