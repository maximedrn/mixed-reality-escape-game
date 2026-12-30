namespace Project.Editor.Constants
{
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

        /// <summary>App label visible in the headset library.</summary>
        internal const string Product = "Tohannic Workshop";

        /// <summary>
        /// Workshop identity independent of the installed game.
        /// </summary>
        internal const string Package = "com.tohannic.no_way_out.workshop";

        /// <summary>Session key of the cached workshop build.</summary>
        internal const string BuiltVersion = "Tohannic.WorkshopBuildVersion";

        /// <summary>Location of the preview APK.</summary>
        internal const string Apk = "Builds/Quest/Tohannic-Workshop.apk";

        /// <summary>First scene and fallback for a direct launch.</summary>
        internal const string Gallery = SceneFolder + "/Assets.unity";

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

        /// <summary>Thickness of the dark test room's ceiling.</summary>
        internal const float CeilingDepth = .10f;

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

        /// <summary>Point beside the book puzzle for its candle.</summary>
        internal static readonly Vector3 CabinetCandle = new(.93f, 0f, -.06f);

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
