namespace Project.Editor.Constants
{
    using UnityEngine;

    /// <summary>
    /// Local dimensions and catalog resources for the Salon set.
    /// </summary>
    internal static class SalonEscapeLayout
    {
        /// <summary>Authored menu.</summary>
        internal const string InstallMenu =
            "Tohannic/Rooms/Install Salon escape";

        /// <summary>Authored group.</summary>
        internal const string Group = "Salon escape";

        /// <summary>Authored wall.</summary>
        internal const string Wall = "WALL_FACE_EffectMesh";

        /// <summary>Authored label.</summary>
        internal const string Label = "Inscription";

        /// <summary>Authored font.</summary>
        internal const string PlaqueFont =
            "Assets/Game/Art/Interface/Fonts/SourceSans/SourceSansSDF.asset";

        /// <summary>Authored wood.</summary>
        internal const string Wood =
            ArtAssetPathsConstants.GrimoireMaterials + "Wood/DarkCarvedOak.mat";

        /// <summary>Authored brass.</summary>
        internal const string Brass =
            ArtAssetPathsConstants.GrimoireMaterials
            + "Hardware/TarnishedBrass.mat";

        /// <summary>Authored gold.</summary>
        internal const string Gold =
            ArtAssetPathsConstants.GrimoireMaterials
            + "Binding/GildedPageEdges.mat";

        /// <summary>Authored green.</summary>
        internal const string Green =
            ArtAssetPathsConstants.GrimoireMaterials
            + "Effects/EnchantedVerdigris.mat";

        /// <summary>Authored red.</summary>
        internal const string Red =
            ArtAssetPathsConstants.GrimoireMaterials
            + "Hardware/OxbloodEnamelKeys.mat";

        /// <summary>Authored shadow.</summary>
        internal const string Shadow =
            ArtAssetPathsConstants.GrimoireMaterials + "Binding/OxLeather.mat";

        /// <summary>Authored table stand offset.</summary>
        internal const float TableStandOffset = .29f;

        /// <summary>Authored station height.</summary>
        internal const float StationHeight = .87f;

        /// <summary>
        /// Second accessible height when lower wall space is full.
        /// </summary>
        internal const float RaisedStationHeight = 1.44f;

        /// <summary>
        /// Separation between the two available mounting heights.
        /// </summary>
        internal const float ShelfSeparation = .53f;

        /// <summary>Authored door offset.</summary>
        internal const float DoorOffset = .025f;

        /// <summary>Authored wall offset.</summary>
        internal const float WallOffset = .055f;

        /// <summary>Authored reach clearance.</summary>
        internal const float ReachClearance = .17f;

        /// <summary>Authored room probe.</summary>
        internal const float RoomProbe = 2.5f;

        /// <summary>Authored station spacing.</summary>
        internal const float StationSpacing = .64f;

        /// <summary>Authored door spacing.</summary>
        internal const float DoorSpacing = .93f;

        /// <summary>Authored min wall width.</summary>
        internal const float MinWallWidth = .64f;

        /// <summary>Authored min door width.</summary>
        internal const float MinDoorWidth = .92f;

        /// <summary>Authored half.</summary>
        internal const float Half = .5f;

        /// <summary>Authored handle radius.</summary>
        internal const float HandleRadius = .034f;

        /// <summary>Authored door travel.</summary>
        internal const float DoorTravel = .14f;

        /// <summary>Authored hinge speed.</summary>
        internal const float HingeSpeed = 170f;

        /// <summary>Authored lid angle.</summary>
        internal const float LidAngle = 68f;

        /// <summary>Authored door angle.</summary>
        internal const float DoorAngle = 76f;

        /// <summary>Authored dial tick.</summary>
        internal const float DialTick = 90f;

        /// <summary>Authored label size.</summary>
        internal const float LabelSize = .255f;

        /// <summary>Authored bit.</summary>
        internal const float Bit = .025f;

        /// <summary>Authored weight mass.</summary>
        internal const float WeightMass = .17f;

        /// <summary>Authored contact slop.</summary>
        internal const float ContactSlop = .012f;

        /// <summary>Authored arc sample count.</summary>
        internal const int ArcSampleCount = 11;

        /// <summary>Authored arch radius.</summary>
        internal const float ArchRadius = .42f;

        /// <summary>Authored arch height.</summary>
        internal const float ArchHeight = 1.53f;

        /// <summary>The minimum margin around measured furniture.</summary>
        internal const float FaceClearance = .025f;

        /// <summary>
        /// Vertical extent of the door to check against furniture.
        /// </summary>
        internal const float DoorHeight = 1.94f;

        /// <summary>
        /// Room above a wall shelf to keep its inscription visible.
        /// </summary>
        internal const float StationHeadroom = .52f;

        /// <summary>Clearance just outside a measured tabletop.</summary>
        internal const float TableApproach = .25f;

        /// <summary>Size in local meters of a centered inscription.</summary>
        internal static readonly Vector2 TextRect = new(.55f, .13f);

        /// <summary>
        /// Frontwards search offsets along each wall segment.
        /// </summary>
        internal static readonly float[] WallSamples =
        {
            0f,
            -.15f,
            .15f,
            -.25f,
            .25f,
            -.38f,
            .38f,
        };

        /// <summary>Distances at which to find a clear wall approach.</summary>
        internal static readonly float[] WallApproaches = { .48f, .62f, .75f };

        /// <summary>
        /// Samples across a mounted piece's horizontal footprint.
        /// </summary>
        internal static readonly float[] FaceSamples = { -.42f, 0f, .42f };

        /// <summary>
        /// Check the closed door and the area swept when opened.
        /// </summary>
        internal static readonly float[] DoorSweep = { .05f, .28f, .55f, .70f };

        /// <summary>
        /// Check both the back and the front edge of a shelf.
        /// </summary>
        internal static readonly float[] ShelfDepths = { .04f, .25f };

        /// <summary>
        /// Inward directions for the usable edges of a table.
        /// </summary>
        internal static readonly Vector3[] TableSides =
        {
            Vector3.forward,
            Vector3.back,
            Vector3.left,
            Vector3.right,
        };

        /// <summary>Offsets for three controls or shelves.</summary>
        internal static readonly float[] ThreePoints = { -.18f, 0f, .18f };

        /// <summary>Authored shelf in local meters.</summary>
        internal static readonly Vector3 Shelf = new(.63f, .045f, .31f);

        /// <summary>Authored back in local meters.</summary>
        internal static readonly Vector3 Back = new(.63f, .48f, .035f);

        /// <summary>Authored key size in local meters.</summary>
        internal static readonly Vector3 KeySize = new(.036f, .09f, .025f);

        /// <summary>Authored lid in local meters.</summary>
        internal static readonly Vector3 Lid = new(.25f, .028f, .15f);

        /// <summary>Authored knob size in local meters.</summary>
        internal static readonly Vector3 KnobSize = new(.039f, .039f, .034f);

        /// <summary>Authored lamp at in local meters.</summary>
        internal static readonly Vector3 LampAt = new(-.16f, .169f, -.15f);

        /// <summary>Authored door panel in local meters.</summary>
        internal static readonly Vector3 DoorPanel = new(.83f, 1.73f, .08f);

        /// <summary>Authored door pivot in local meters.</summary>
        internal static readonly Vector3 DoorPivot = new(-.414f, 0f, -.046f);

        /// <summary>Authored door panel at in local meters.</summary>
        internal static readonly Vector3 DoorPanelAt = new(.414f, .865f, 0f);

        /// <summary>Authored door handle at in local meters.</summary>
        internal static readonly Vector3 DoorHandleAt = new(
            .675f,
            1.02f,
            -.071f
        );

        /// <summary>Authored door brace in local meters.</summary>
        internal static readonly Vector3 DoorBrace = new(.04f, 1.64f, .022f);

        /// <summary>Authored door pillar in local meters.</summary>
        internal static readonly Vector3 DoorPillar = new(.094f, 1.57f, .125f);

        /// <summary>Authored exit text at in local meters.</summary>
        internal static readonly Vector3 ExitTextAt = new(.414f, 1.46f, -.05f);

        /// <summary>Authored stone in local meters.</summary>
        internal static readonly Vector3 Stone = new(.118f, .115f, .126f);
    }
}
