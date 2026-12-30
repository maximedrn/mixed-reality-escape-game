namespace Project.Editor.Constants
{
    using UnityEngine;

    /// <summary>Dimensions and shared surfaces of the forged exit.</summary>
    internal static class DoorWorkshopArt
    {
        /// <summary>Folder of the authored room hardware.</summary>
        internal const string Models = "Assets/Game/Art/Props/Models/Lockwork/";

        /// <summary>Folder of the imported surface maps.</summary>
        internal const string Textures =
            "Assets/Game/Art/Environment/Textures/Surfaces/Lockwork/";

        /// <summary>Solid, arched wooden door leaf.</summary>
        internal const string ArchedDoor = Models + "SolidOakDoor.obj";

        /// <summary>The hand-forged, warded key model.</summary>
        internal const string KeyModel = Models + "GothicWardKey.obj";

        /// <summary>Authoring name of the finger contact.</summary>
        internal const string KeyRingGrip = "Key ring grip";

        /// <summary>The iron plate with a cut-through key profile.</summary>
        internal const string Escutcheon = Models + "ForgedKeyEscutcheon.obj";

        /// <summary>Shared iron color texture.</summary>
        internal const string Albedo = Textures + "ForgedIronAlbedo.jpg";

        /// <summary>Shared iron relief texture.</summary>
        internal const string Relief = Textures + "ForgedIronNormal.jpg";

        /// <summary>Reusable material for the complete lockwork set.</summary>
        internal const string IronSurface =
            ArtAssetPathsConstants.GrimoireMaterials
            + "Hardware/AntiqueForgedIron.mat";

        /// <summary>The baseline surface color slot.</summary>
        internal const string BaseMap = "_BaseMap";

        /// <summary>The color multiplier for aged iron.</summary>
        internal const string BaseColor = "_BaseColor";

        /// <summary>The material's surface reflectance property.</summary>
        internal const string Metallic = "_Metallic";

        /// <summary>The material's micro-surface property.</summary>
        internal const string Smoothness = "_Smoothness";

        /// <summary>Quest normal texture resolution.</summary>
        internal const int TextureLimit = 512;

        /// <summary>Subdued reflected light from rough iron.</summary>
        internal const float IronMetallic = .45f;

        /// <summary>Limited gloss on the worn, oxidized surface.</summary>
        internal const float IronSmoothness = .33f;

        /// <summary>Subtle dings and scratches in the iron.</summary>
        internal const float IronRelief = .72f;

        /// <summary>Count of visible boards over the solid panel.</summary>
        internal const int PanelBoards = 7;

        /// <summary>The height of the sliding keyhole opening.</summary>
        internal const float KeyholeDepth = .043f;

        /// <summary>Vertical offset of the lower part of the bore.</summary>
        internal const float BoreDrop = .013f;

        /// <summary>
        /// Generated meshes live beside the private fitted scene.
        /// </summary>
        internal const string CabinetMeshes =
            "/Geometry/Furniture/CabinetSurface.asset";

        /// <summary>Names the baked replacement UV mesh.</summary>
        internal const string SurfaceSuffix = " grain";

        /// <summary>
        /// The albedo paired with the carved wood normal map.
        /// </summary>
        internal const string WoodMap =
            ArtAssetPathsConstants.RoomWoodTextures + "Wood_BaseColor.png";

        /// <summary>Material shared by the fitted cabinet styles.</summary>
        internal const string CabinetWood =
            ArtAssetPathsConstants.GrimoireMaterials
            + "Wood/FittedCabinetOak.mat";

        /// <summary>World-scale repeats per meter of wood.</summary>
        internal const float CabinetGrain = 1.8f;

        /// <summary>
        /// The ring centre in the sculpt's metre coordinates.
        /// </summary>
        internal static readonly Vector3 KeyRingCenter = new(0f, 0f, -.033f);

        /// <summary>Cold tint of the forged iron.</summary>
        internal static readonly Color IronTint = new(.58f, .52f, .47f);

        /// <summary>
        /// Exposed grain and narrow joints of the vertical boards.
        /// </summary>
        internal static readonly Vector3 PanelBoard = new(.114f, .018f, .014f);

        /// <summary>Dark metal visible at the back of the bore.</summary>
        internal static readonly Vector3 Bore = new(.023f, .048f, .005f);

        /// <summary>Sizes of hammered fastener heads.</summary>
        internal static readonly Vector3 Bolt = new(.009f, .009f, .006f);

        /// <summary>Spacing of the fasteners on the plate.</summary>
        internal static readonly Vector2 BoltSpacing = new(.019f, .029f);

        /// <summary>
        /// Horizontal iron hinge straps on the front of the door.
        /// </summary>
        internal static readonly Vector3 Strap = new(.185f, .032f, .012f);

        /// <summary>Anchors of the two hinge straps on the door.</summary>
        internal static readonly float[] StrapHeights = { .29f, 1.39f };

        /// <summary>Color of the stained cabinet planks.</summary>
        internal static readonly Color CabinetTint = new(.53f, .43f, .34f);
    }
}
