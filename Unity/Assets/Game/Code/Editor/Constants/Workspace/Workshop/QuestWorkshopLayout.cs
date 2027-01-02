namespace Project.Editor.Constants
{
    using Project.Core.Constants;
    using UnityEngine;

    /// <summary>
    /// Authoring paths and room dimensions for Quest previews.
    /// </summary>
    internal static class QuestWorkshopLayout
    {
        /// <summary>
        /// Generated scenes excluded from the game's normal build.
        /// </summary>
        internal const string SceneFolder =
            "Assets/_LocalRoomPreview/QuestWorkshop";

        /// <summary>
        /// Namespace for individually installable preview scenes.
        /// </summary>
        internal const string PackagePrefix =
            GameProduct.AndroidPackage + ".workshop.";

        /// <summary>Session key of the cached workshop build.</summary>
        internal const string BuiltVersion = "Tohannic.WorkshopBuildVersion.";

        /// <summary>Folder and Windows-compatible prefix of preview APKs.</summary>
        internal const string ApkPrefix = "Builds/Quest/Tohannic No Way Out";

        /// <summary>Separator between the game and the scene name.</summary>
        internal const string SceneSeparator = " - ";

        /// <summary>Extension of an installable Quest player.</summary>
        internal const string ApkExtension = ".apk";

        /// <summary>Application suffix for the asset gallery.</summary>
        internal const string AssetsName = "Assets";

        /// <summary>Application suffix for the grimoire preview.</summary>
        internal const string MenusName = "Menus";

        /// <summary>Asset gallery scene opened directly by its APK.</summary>
        internal const string Gallery = SceneFolder + "/Assets.unity";

        /// <summary>Scene containing only the grimoire menu preview.</summary>
        internal const string Menus = SceneFolder + "/Menus.unity";

        /// <summary>Serialized workshop rig on a preview controller.</summary>
        internal const string MenuViewerField = "_menuPreview";

        /// <summary>Intensity of the grimoire preview's key light.</summary>
        internal const float MenuBookLight = .65f;

        /// <summary>Folder containing the fitted furniture prefabs.</summary>
        internal const string Furniture =
            ArtAssetPathsConstants.Prefabs + "/Furniture";

        /// <summary>Path of the static creature's normal game prefab.</summary>
        internal const string Monster =
            ArtAssetPathsConstants.Prefabs + "/Monster/Monster.prefab";

        /// <summary>Frame of the laboratory's production furniture.</summary>
        internal const string Workbench = "Workbench";

        /// <summary>
        /// Position of a puzzle relative to the viewer's floor.
        /// </summary>
        internal const float QuestStationDepth = 1.12f;

        /// <summary>Repeatable seed of the displayed maze specimen.</summary>
        internal const int MazeSampleSeed = 17;

        /// <summary>Stores the generated test workbench mesh.</summary>
        internal const string TableMesh = SceneFolder + "/Furniture.asset";

        /// <summary>Asset search for furniture prefabs.</summary>
        internal const string FurnitureFilter = "t:Prefab";

        /// <summary>Material shared by the controls and hand rays.</summary>
        internal const string ControlsMaterial = SceneFolder + "/Controls.mat";

        /// <summary>Clear color of the asset inspection background.</summary>
        internal static readonly Color Studio = new(.10f, .105f, .12f);

        /// <summary>White ambient fill reserved for mesh inspection.</summary>
        internal static readonly Color Fill = new(.32f, .32f, .32f);

        /// <summary>Point beside the maze for its candle.</summary>
        internal static readonly Vector3 MazeCandle = new(.54f, 0f, .18f);

        /// <summary>Two floor candles flanking the hanging chain.</summary>
        internal static readonly Vector3[] ChainCandles =
        {
            new(-.78f, 0f, .16f),
            new(.78f, 0f, .16f),
        };

        /// <summary>
        /// Scene and UI picking distance of the desktop camera.
        /// </summary>
        internal static readonly Vector3 GalleryView = new(0f, 1.65f, -2.25f);

        /// <summary>
        /// Color-neutral light orientation for material inspection.
        /// </summary>
        internal static readonly Vector3 LightAngle = new(42f, -34f, 0f);
    }
}
