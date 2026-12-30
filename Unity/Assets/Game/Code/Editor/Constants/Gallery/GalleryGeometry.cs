namespace Project.Editor.Constants
{
    using UnityEngine;

    /// <summary>Authoring dimensions in metres and degrees.</summary>
    internal static class GalleryGeometry
    {
        /// <summary>Materials.</summary>
        internal const string Materials = "Assets/Game/Art/";

        /// <summary>Oak.</summary>
        internal const string Oak =
            Materials + "Interface/Materials/Grimoire/Wood/DarkCarvedOak.mat";

        /// <summary>Metal.</summary>
        internal const string Metal =
            Materials
            + "Interface/Materials/Grimoire/Hardware/TarnishedBrass.mat";

        /// <summary>Iron.</summary>
        internal const string Iron =
            Materials
            + "Environment/Materials/Architecture/OxidizedWroughtIron.mat";

        /// <summary>CurtainCloth.</summary>
        internal const string CurtainCloth =
            Materials + "Furniture/Materials/Panel/ClothPanel.mat";

        /// <summary>Leather.</summary>
        internal const string Leather =
            Materials + "Interface/Materials/Grimoire/Binding/OxLeather.mat";

        /// <summary>Half.</summary>
        internal const float Half = .5f;

        /// <summary>Front.</summary>
        internal const float Front = 154f;

        /// <summary>Hands.</summary>
        internal const float Hands = 119f;

        /// <summary>Profile.</summary>
        internal const float Profile = 106f;

        /// <summary>Right.</summary>
        internal const float Right = .21f;

        /// <summary>Depth.</summary>
        internal const float Depth = .64f;

        /// <summary>Grip.</summary>
        internal const float Grip = .025f;

        /// <summary>Quarter turn.</summary>
        internal const float QuarterTurn = 90f;

        /// <summary>Neck half height.</summary>
        internal const float NeckHalfHeight = .12f;

        /// <summary>Diameter factor.</summary>
        internal const float DiameterFactor = 2f;

        /// <summary>Door width.</summary>
        internal const float DoorWidth = 1.03f;

        /// <summary>Door height.</summary>
        internal const float DoorHeight = 1.97f;

        /// <summary>Door post.</summary>
        internal const float DoorPost = .095f;

        /// <summary>Door depth.</summary>
        internal const float DoorDepth = .135f;

        /// <summary>Door band overhang.</summary>
        internal const float DoorBandOverhang = .01f;

        /// <summary>Post count.</summary>
        internal const float PostCount = 2f;

        /// <summary>Stud offset.</summary>
        internal const float StudOffset = .077f;

        /// <summary>Barrel height.</summary>
        internal const float BarrelHeight = .89f;

        /// <summary>Barrel diameter.</summary>
        internal const float BarrelDiameter = .45f;

        /// <summary>Barrel lid.</summary>
        internal const float BarrelLid = .046f;

        /// <summary>Ring overhang.</summary>
        internal const float RingOverhang = .012f;

        /// <summary>Ring half height.</summary>
        internal const float RingHalfHeight = .026f;

        /// <summary>Ring inset.</summary>
        internal const float RingInset = .06f;

        /// <summary>Chest height.</summary>
        internal const float ChestHeight = .78f;

        /// <summary>Chest depth.</summary>
        internal const float ChestDepth = .34f;

        /// <summary>Chest width.</summary>
        internal const float ChestWidth = .77f;

        /// <summary>Strap offset.</summary>
        internal const float StrapOffset = .265f;

        /// <summary>Strap height.</summary>
        internal const float StrapHeight = .084f;

        /// <summary>Strap overlap.</summary>
        internal const float StrapOverlap = .044f;

        /// <summary>Strap offset z.</summary>
        internal const float StrapOffsetZ = .002f;

        /// <summary>Lid half height.</summary>
        internal const float LidHalfHeight = .04f;

        /// <summary>Lid thickness.</summary>
        internal const float LidThickness = .08f;

        /// <summary>Strap depth.</summary>
        internal const float StrapDepth = .01f;

        /// <summary>Lid lip.</summary>
        internal const float LidLip = .02f;

        /// <summary>Locker height.</summary>
        internal const float LockerHeight = 1.78f;

        /// <summary>Locker width.</summary>
        internal const float LockerWidth = .47f;

        /// <summary>Locker depth.</summary>
        internal const float LockerDepth = .31f;

        /// <summary>Door setback.</summary>
        internal const float DoorSetback = .155f;

        /// <summary>Wall thickness.</summary>
        internal const float WallThickness = .042f;

        /// <summary>Shelf inset.</summary>
        internal const float ShelfInset = .025f;

        /// <summary>Hinge depth.</summary>
        internal const float HingeDepth = .021f;

        /// <summary>Handle inset.</summary>
        internal const float HandleInset = .055f;

        /// <summary>Handle depth.</summary>
        internal const float HandleDepth = .064f;

        /// <summary>Panel thickness.</summary>
        internal const float PanelThickness = .04f;

        /// <summary>Shelf thickness.</summary>
        internal const float ShelfThickness = .05f;

        /// <summary>Hinge offset.</summary>
        internal const float HingeOffset = .08f;

        /// <summary>Curtain height.</summary>
        internal const float CurtainHeight = 1.90f;

        /// <summary>Curtain width.</summary>
        internal const float CurtainWidth = .88f;

        /// <summary>Curtain folds.</summary>
        internal const int CurtainFolds = 12;

        /// <summary>Curtain pitch.</summary>
        internal const float CurtainPitch = CurtainWidth / CurtainFolds;

        /// <summary>Rail width.</summary>
        internal const float RailWidth = .045f;

        /// <summary>Fold ratio.</summary>
        internal const float FoldRatio = 1.23f;

        /// <summary>Fabric thickness.</summary>
        internal const float FabricThickness = .018f;

        /// <summary>Hem gap.</summary>
        internal const float HemGap = .04f;

        /// <summary>Fold angle.</summary>
        internal const float FoldAngle = 34f;

        /// <summary>Fold period.</summary>
        internal const int FoldPeriod = 2;

        /// <summary>Strap width.</summary>
        internal const float StrapWidth = .04f;

        /// <summary>Head band.</summary>
        internal static readonly Vector3 HeadBand = new Vector3(
            .165f,
            .012f,
            .177f
        );

        /// <summary>Head size.</summary>
        internal static readonly Vector3 HeadSize = new Vector3(
            .16f,
            .20f,
            .17f
        );

        /// <summary>Handle stud.</summary>
        internal static readonly Vector3 HandleStud = new Vector3(
            .022f,
            .06f,
            .022f
        );

        /// <summary>Handle bar.</summary>
        internal static readonly Vector3 HandleBar = new Vector3(
            .04f,
            .092f,
            .04f
        );

        /// <summary>Lid handle.</summary>
        internal static readonly Vector3 LidHandle = new Vector3(
            0f,
            .07f,
            -.15f
        );

        /// <summary>Hinge size.</summary>
        internal static readonly Vector3 HingeSize = new Vector3(
            .16f,
            .032f,
            .012f
        );
    }
}
