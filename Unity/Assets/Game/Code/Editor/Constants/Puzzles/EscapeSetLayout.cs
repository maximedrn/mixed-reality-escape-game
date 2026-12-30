namespace Project.Editor.Constants
{
    using UnityEngine;

    /// <summary>Authored proportions for the new six puzzle fixtures.</summary>
    internal static class EscapeSetLayout
    {
        /// <summary>Authored liquid height.</summary>
        internal const float LiquidHeight = .042f;

        /// <summary>Height of the ingredient band along the glass.</summary>
        internal const float VialBandRise = .075f;

        /// <summary>Authored vial tag depth.</summary>
        internal const float VialTagDepth = .044f;

        /// <summary>Flat support width in glass radii.</summary>
        internal const float VialFootWidth = 1.4f;

        /// <summary>Depth of the flat bottom in meters.</summary>
        internal const float VialFootDepth = .012f;

        /// <summary>Authored vapor life.</summary>
        internal const float VaporLife = .72f;

        /// <summary>Authored vapor size.</summary>
        internal const float VaporSize = .015f;

        /// <summary>Authored vapor speed.</summary>
        internal const float VaporSpeed = .1f;

        /// <summary>Rendered size of a small smoke wisp.</summary>
        internal const float WispSize = .036f;

        /// <summary>
        /// Existing drifting mist surface shared with the room.
        /// </summary>
        internal const string MistMaterial =
            ArtAssetPathsConstants.RoomAtmosphereMaterials
            + "DirtyDriftingMist.mat";

        /// <summary>Authored vapor limit.</summary>
        internal const int VaporLimit = 24;

        /// <summary>Authored cross slope.</summary>
        internal const float CrossSlope = 45f;

        /// <summary>Authored tile key height.</summary>
        internal const float TileKeyHeight = .32f;

        /// <summary>Authored drawer key rise.</summary>
        internal const float DrawerKeyRise = .08f;

        /// <summary>Outward travel of the cabinet drawer.</summary>
        internal const float DrawerTravel = .16f;

        /// <summary>Speed of the cabinet drawer.</summary>
        internal const float DrawerSpeed = .52f;

        /// <summary>Authored weight handle rise.</summary>
        internal const float WeightHandleRise = .083f;

        /// <summary>Authored chain side offset.</summary>
        internal const float ChainSideOffset = .022f;

        /// <summary>Authored chain end offset.</summary>
        internal const float ChainEndOffset = .028f;

        /// <summary>Authored hideout side distance.</summary>
        internal const float HideoutSideDistance = .102f;

        /// <summary>Authored hideout side rise.</summary>
        internal const float HideoutSideRise = .12f;

        /// <summary>Authored hideout side back.</summary>
        internal const float HideoutSideBack = .026f;

        /// <summary>Authored weight home rise.</summary>
        internal const float WeightHomeRise = .092f;

        /// <summary>Authored hatch drop depth.</summary>
        internal const float HatchDropDepth = .17f;

        /// <summary>Authored hatch swing.</summary>
        internal const float HatchSwing = 75f;

        /// <summary>Authored key ring side fraction.</summary>
        internal const float KeyRingSideFraction = .33f;

        /// <summary>Authored maze frame drop.</summary>
        internal const float MazeFrameDrop = .027f;

        /// <summary>Authored maze deck drop.</summary>
        internal const float MazeDeckDrop = .009f;

        /// <summary>Clearance below the decorative foot of the tray.</summary>
        internal const float MazeTableClearance = .003f;

        /// <summary>Authored maze ball mass.</summary>
        internal const float MazeBallMass = .010f;

        /// <summary>Engraved border of the round maze case.</summary>
        internal const string MazeBezel =
            "Assets/Game/Art/Props/Models/Lockwork/LabyrinthBezel.obj";

        /// <summary>
        /// Width of the low-relief metal rim around a pocket.
        /// </summary>
        internal const float PocketRim = .003f;

        /// <summary>
        /// Projects the pocket center above its inlaid metal.
        /// </summary>
        internal const float PocketRelief = .0013f;

        /// <summary>Shared inset model on the maze tray.</summary>
        internal const string MazeWellAsset =
            "Assets/Game/Art/Props/Models/Lockwork/LabyrinthWell.asset";

        /// <summary>Number of faces around each carved well.</summary>
        internal const int WellSides = 20;

        /// <summary>Height of an inset on top of the rolling surface.</summary>
        internal const float WellHeight = .006f;

        /// <summary>Segments around one forged link.</summary>
        internal const int LinkRings = 20;

        /// <summary>Cross section of one forged link.</summary>
        internal const int LinkSides = 8;

        /// <summary>Half the width of the forged link section.</summary>
        internal const float LinkEdge = .004f;

        /// <summary>Half the depth of the forged link section.</summary>
        internal const float LinkDepth = .006f;

        /// <summary>Shader for red pigment on the stone.</summary>
        internal const string TargetPaintShader = "Tohannic/Room/Alchemy Mark";

        /// <summary>Saved red pigment material.</summary>
        internal const string TargetPaintMaterial =
            ArtAssetPathsConstants.RoomSurfaceMaterials
            + "Alchemy/AlchemyMark.mat";

        /// <summary>
        /// Clearance of the ink overlay from the probe surface.
        /// </summary>
        internal const float TargetPaintBias = .008f;

        /// <summary>
        /// The invisible target catcher is only millimeters thick.
        /// </summary>
        internal const float TargetCatchDepth = .012f;

        /// <summary>Side measurement of the painted target.</summary>
        internal const float TargetPaintSize = .26f;

        /// <summary>Room-space depth to search for the actual wall.</summary>
        internal const float TargetWallProbe = .27f;

        /// <summary>Authored pocket depth.</summary>
        internal const float PocketDepth = .004f;

        /// <summary>Authored reflector count.</summary>
        internal const int ReflectorCount = 2;

        /// <summary>Authored near mirror solution.</summary>
        internal const float NearMirrorSolution = 135f;

        /// <summary>Authored far mirror solution.</summary>
        internal const float FarMirrorSolution = 45f;

        /// <summary>Authored crystal lid rise.</summary>
        internal const float CrystalLidRise = .11f;

        /// <summary>Authored mirror radius.</summary>
        internal const float MirrorRadius = .054f;

        /// <summary>Authored screen depth.</summary>
        internal const float ScreenDepth = .023f;

        /// <summary>Authored screen fit.</summary>
        internal const float ScreenFit = .91f;

        /// <summary>Authored lamp extent.</summary>
        internal const float LampExtent = .17f;

        /// <summary>Authored pedestal offset.</summary>
        internal const float PedestalOffset = .66f;

        /// <summary>Authored pedestal scale.</summary>
        internal const float PedestalScale = .78f;

        /// <summary>Authored mirror handle height.</summary>
        internal const float MirrorHandleHeight = .094f;

        /// <summary>Authored mirror handle depth.</summary>
        internal const float MirrorHandleDepth = .051f;

        /// <summary>Authored mirror base drop.</summary>
        internal const float MirrorBaseDrop = .106f;

        /// <summary>Authored caster start angle.</summary>
        internal const float CasterStartAngle = 55f;

        /// <summary>Authored caster handle spread.</summary>
        internal const float CasterHandleSpread = .05f;

        /// <summary>Authored caster handle height.</summary>
        internal const float CasterHandleHeight = .039f;

        /// <summary>Authored caster handle depth.</summary>
        internal const float CasterHandleDepth = .018f;

        /// <summary>Directory containing the existing project models.</summary>
        internal const string ModelFolder = "Assets/Game/Art/Props/Models";

        /// <summary>
        /// Short name for the generated puzzle models folder.
        /// </summary>
        internal const string CrystalDirectory = "Puzzles";

        /// <summary>Folder containing the authored prism.</summary>
        internal const string CrystalFolder =
            ModelFolder + "/" + CrystalDirectory;

        /// <summary>Project asset path for the prism mesh.</summary>
        internal const string CrystalMesh =
            CrystalFolder + "/FacetedCrystal.asset";

        /// <summary>Number of facets around the prism.</summary>
        internal const int CrystalSides = 8;

        /// <summary>Ceiling reconstructed from the measured Salon.</summary>
        internal const string VaultedCeiling = "Vaulted stone ceiling";

        /// <summary>Authored bookcase.</summary>
        internal const string Bookcase = "Bookcase";

        /// <summary>Authored cabinet.</summary>
        internal const string Cabinet = "Cabinet";

        /// <summary>Authored ceiling.</summary>
        internal const string Ceiling = "CEILING_EffectMesh";

        /// <summary>Authored cabinet width.</summary>
        internal const float CabinetWidth = .79f;

        /// <summary>Authored cabinet reach.</summary>
        internal const float CabinetReach = .48f;

        /// <summary>Authored sample.</summary>
        internal const float Sample = .23f;

        /// <summary>Authored remote distance.</summary>
        internal const float RemoteDistance = 1.22f;

        /// <summary>Authored variant spacing.</summary>
        internal const float VariantSpacing = .68f;

        /// <summary>Authored small room.</summary>
        internal const float SmallRoom = 8f;

        /// <summary>Authored medium room.</summary>
        internal const float MediumRoom = 12f;

        /// <summary>Authored large room.</summary>
        internal const float LargeRoom = 15f;

        /// <summary>Authored small stations.</summary>
        internal const int SmallStations = 3;

        /// <summary>Authored medium stations.</summary>
        internal const int MediumStations = 4;

        /// <summary>Authored large stations.</summary>
        internal const int LargeStations = 5;

        /// <summary>Active puzzle stations in a full-sized room.</summary>
        internal const int FocusedStations = 4;

        /// <summary>Authored sound key.</summary>
        internal const string SoundKey =
            ArtAssetPathsConstants.MonsterAudio
            + "Footsteps/SoftFloor/MonsterFootstepDeep.wav";

        /// <summary>Authored folio lo.</summary>
        internal const string FolioLo =
            ArtAssetPathsConstants.GrimoireMaterials
            + "Binding/IvoryVellum.mat";

        /// <summary>Authored core glyph.</summary>
        internal const string CoreGlyph = "+";

        /// <summary>Authored banner width.</summary>
        internal const float BannerWidth = .45f;

        /// <summary>Authored thin label.</summary>
        internal const float ThinLabel = .19f;

        /// <summary>Authored rune label.</summary>
        internal const float RuneLabel = .16f;

        /// <summary>Authored journal letter.</summary>
        internal const float JournalLetter = .205f;

        /// <summary>Authored pinch width.</summary>
        internal const float PinchWidth = .075f;

        /// <summary>Authored vial model.</summary>
        internal const float VialModel = .118f;

        /// <summary>Authored outline lip.</summary>
        internal const float OutlineLip = .004f;

        /// <summary>Authored key mass.</summary>
        internal const float KeyMass = .17f;

        /// <summary>Authored weight mass.</summary>
        internal const float WeightMass = 1.05f;

        /// <summary>Authored vial mass.</summary>
        internal const float VialMass = .13f;

        /// <summary>Authored leash width.</summary>
        internal const float LeashWidth = 1.27f;

        /// <summary>Authored leash speed.</summary>
        internal const float LeashSpeed = .58f;

        /// <summary>Authored chain pitch.</summary>
        internal const float ChainPitch = .074f;

        /// <summary>Authored link count.</summary>
        internal const int LinkCount = 11;

        /// <summary>Authored chain moving count.</summary>
        internal const int ChainMovingCount = 4;

        /// <summary>Four solid bars create the open link silhouette.</summary>
        internal const int ChainBarCount = 4;

        /// <summary>Shared mesh used for all visible links.</summary>
        internal const string ChainLinkAsset =
            "Assets/Game/Art/Props/Models/Decoration/Room/IronChainLink.asset";

        /// <summary>Authored chain height.</summary>
        internal const float ChainHeight = 1.33f;

        /// <summary>Authored curtain travel.</summary>
        internal const float CurtainTravel = .56f;

        /// <summary>Authored bearing height.</summary>
        internal const float BearingHeight = .15f;

        /// <summary>Authored bright width.</summary>
        internal const float BrightWidth = .007f;

        /// <summary>Authored cup width.</summary>
        internal const float CupWidth = .046f;

        /// <summary>Authored tilt grab range.</summary>
        internal const float TiltGrabRange = 1f;

        /// <summary>Authored mirror travel.</summary>
        internal const float MirrorTravel = 160f;

        /// <summary>Authored mirror known turn.</summary>
        internal const float MirrorKnownTurn = 72f;

        /// <summary>Authored shadow turn.</summary>
        internal const float ShadowTurn = 180f;

        /// <summary>Authored shaft depth.</summary>
        internal const float ShaftDepth = .036f;

        /// <summary>Authored track lift.</summary>
        internal const float TrackLift = .046f;

        /// <summary>Authored floor hatch size.</summary>
        internal const float FloorHatchSize = .38f;

        /// <summary>Height of the lid center above the stone floor.</summary>
        internal const float HatchCenter = .063f;

        /// <summary>
        /// Offset just above the top face, in lid coordinates.
        /// </summary>
        internal const float HatchFaceOffset = .518f;

        /// <summary>Width of the inset relative to the frame.</summary>
        internal const float HatchFaceFit = .925f;

        /// <summary>Folder for the baked hatch surfaces.</summary>
        internal const string HatchReliefFolder = "Relief/";

        /// <summary>Directory containing engraved hatch finishes.</summary>
        internal const string HatchMaterials =
            "Assets/Game/Art/Environment/Materials/Architecture/Hatches/";

        /// <summary>Unity material extension.</summary>
        internal const string HatchExtension = ".mat";

        /// <summary>Opaque lit shader for the inset.</summary>
        internal const string HatchLitShader = "Universal Render Pipeline/Lit";

        /// <summary>Diffuse channel of the lit shader.</summary>
        internal const string HatchBaseMap = "_BaseMap";

        /// <summary>Rune mask channel of the lit shader.</summary>
        internal const string HatchEmissionMap = "_EmissionMap";

        /// <summary>Lit shader variant for the rune feedback.</summary>
        internal const string HatchEmissionKeyword = "_EMISSION";

        /// <summary>Name of the baked emission mask.</summary>
        internal const string HatchGlowName = "Incised rune mask";

        /// <summary>Metalness channel of the lit shader.</summary>
        internal const string HatchMetallic = "_Metallic";

        /// <summary>Smoothness channel of the lit shader.</summary>
        internal const string HatchSmoothness = "_Smoothness";

        /// <summary>Metal content of the oxidized surface.</summary>
        internal const float HatchMetalAmount = 0f;

        /// <summary>Smoothness of the worn copper.</summary>
        internal const float HatchRoughness = .22f;

        /// <summary>Resolution of each engraved texture.</summary>
        internal const int HatchResolution = 256;

        /// <summary>Circle position in the alchemy notation.</summary>
        internal const int HatchCircleIndex = 0;

        /// <summary>Diagonal cross position in the notation.</summary>
        internal const int HatchCrossIndex = 2;

        /// <summary>Location of the center in texture space.</summary>
        internal const float HatchUvCenter = .5f;

        /// <summary>Radius of the carved circle.</summary>
        internal const float HatchCircleRadius = .237f;

        /// <summary>Length of an incised cross stroke.</summary>
        internal const float HatchArmLength = .265f;

        /// <summary>Scale of the diagonal basis vectors.</summary>
        internal const float HatchDiagonal = .70710678f;

        /// <summary>Half-width of the incised stroke.</summary>
        internal const float HatchRuneWidth = .030f;

        /// <summary>Outer edge of the burnished bevel.</summary>
        internal const float HatchRuneBevel = .038f;

        /// <summary>Location of the engraved border.</summary>
        internal const float HatchRim = .439f;

        /// <summary>Half-width of the engraved border.</summary>
        internal const float HatchRimWidth = .011f;

        /// <summary>Frequency of broad oxidation patches.</summary>
        internal const float HatchPatina = 4.4f;

        /// <summary>Frequency of fine metal grain.</summary>
        internal const float HatchGrain = 56f;

        /// <summary>Origin of the deterministic grain field.</summary>
        internal const float HatchGrainSeed = 22f;

        /// <summary>Width and height of the fixed stone border.</summary>
        internal const float HatchRimWidthMeters = .024f;

        /// <summary>
        /// Height of the static stone that covers lid travel.
        /// </summary>
        internal const float HatchRimHeight = .069f;

        /// <summary>Remaining width between adjoining book colliders.</summary>
        internal const float BookContactClearance = .0015f;

        /// <summary>Part of the crown shelf clear of the arch.</summary>
        internal const float BookCrownWidth = .71f;

        /// <summary>
        /// Strength of the cover color on the imported atlas.
        /// </summary>
        internal const float BookTintStrength = .68f;

        /// <summary>
        /// Folder for the shared colored table book variants.
        /// </summary>
        internal const string BookTintFolder =
            ArtAssetPathsConstants.GrimoireMaterials + "Bookbindings/Props/";

        /// <summary>Extra shelf room around the answer sockets.</summary>
        internal const float ShelfSocketClearance = .026f;

        /// <summary>Outer border offset around a moving stone.</summary>
        internal const float HatchRimAt = .176f;

        /// <summary>Normal channel of the carved stone material.</summary>
        internal const string HatchNormalMap = "_BumpMap";

        /// <summary>Shader keyword for tangent-space normal sampling.</summary>
        internal const string HatchNormalKeyword = "_NORMALMAP";

        /// <summary>
        /// Extension of an imported tangent-space normal map.
        /// </summary>
        internal const string HatchNormalSuffix = "Relief.png";

        /// <summary>Steepness of the carved texture relief.</summary>
        internal const float HatchSlope = 8.5f;

        /// <summary>Depth of an incised rune.</summary>
        internal const float HatchRuneDepth = .041f;

        /// <summary>Low-frequency strata distortion of the slate.</summary>
        internal const float SlateLayers = 47f;

        /// <summary>Height contributed by small grains in the stone.</summary>
        internal const float SlateGrainHeight = .025f;

        /// <summary>Height variation of weathered stone.</summary>
        internal const float SlatePatinaHeight = .038f;

        /// <summary>Gap separating the lid from the fixed rim.</summary>
        internal const float SlateInset = .032f;

        /// <summary>Width of the dust plume produced by a step.</summary>
        internal const float HatchDustRadius = .14f;

        /// <summary>Size of the stone dust particles in meters.</summary>
        internal const float HatchDustSize = .032f;

        /// <summary>
        /// Places the dust above the face of the lowered slab.
        /// </summary>
        internal const float HatchDustLift = .085f;

        /// <summary>Largest dust billboard in the short puff.</summary>
        internal const float HatchDustSpread = .081f;

        /// <summary>Lifetime of a fast particle.</summary>
        internal const float HatchDustLife = .43f;

        /// <summary>Lifetime of a settling particle.</summary>
        internal const float HatchDustTail = .68f;

        /// <summary>Speed of dust released along the floor.</summary>
        internal const float HatchDustDrift = .058f;

        /// <summary>Speed of the initial rising dust.</summary>
        internal const float HatchDustRise = .29f;

        /// <summary>Angle of the shallow dust plume.</summary>
        internal const float HatchDustAngle = 53f;

        /// <summary>Particle limit around each plate.</summary>
        internal const int HatchDustBudget = 18;

        /// <summary>Soft dust shader for both eyes.</summary>
        internal const string HatchDustShader = "Tohannic/Room/Slate Dust";

        /// <summary>Shared material of the small dust puffs.</summary>
        internal const string HatchDustMaterial =
            ArtAssetPathsConstants.RoomSurfaceMaterials + "SlateDust.mat";

        /// <summary>Material already used by the room masonry.</summary>
        internal const string WeatheredStone =
            ArtAssetPathsConstants.RoomSurfaceMaterials
            + "Stone/MasonryStoneFaces.mat";

        /// <summary>Authored ceiling support.</summary>
        internal const float CeilingSupport = .26f;

        /// <summary>Authored maze wall height.</summary>
        internal const float MazeWallHeight = .018f;

        /// <summary>Authored maze wall width.</summary>
        internal const float MazeWallWidth = .0035f;

        /// <summary>Authored maze ball size.</summary>
        internal const float MazeBallSize = .014f;

        /// <summary>Authored trap diameter.</summary>
        internal const float TrapDiameter = .011f;

        /// <summary>Authored goal diameter.</summary>
        internal const float GoalDiameter = .013f;

        /// <summary>Authored hatch lock offset.</summary>
        internal const float HatchLockOffset = .11f;

        /// <summary>Authored key slot gap.</summary>
        internal const float KeySlotGap = .106f;

        /// <summary>Authored stage variants.</summary>
        internal const int StageVariants = 4;

        /// <summary>Authored phials material.</summary>
        internal const string PhialsMaterial =
            ArtAssetPathsConstants.RoomLightingMaterials + "EmberFlame.mat";

        /// <summary>Inset of the pages from the spine.</summary>
        internal const float BookPageInset = .008f;

        /// <summary>Thickness of each leather cover.</summary>
        internal const float BookCoverThickness = .004f;

        /// <summary>Depth of the leather spine.</summary>
        internal const float BookSpineThickness = .012f;

        /// <summary>Fractional position of the binding bands.</summary>
        internal const float BookBandHeight = .33f;

        /// <summary>Relief of a gilt binding band.</summary>
        internal const float BookBandThickness = .003f;

        /// <summary>Separation of the symbol from the leather.</summary>
        internal const float BookInkLift = .0025f;

        /// <summary>Spine mark size near the cabinet.</summary>
        internal const float BookGlyph = .163f;

        /// <summary>Hierarchy label for an unmarked book.</summary>
        internal const string BookDecoration = "Unmarked volume";

        /// <summary>Existing materials folder.</summary>
        internal const string GrimoireMaterials =
            "Assets/Game/Art/Interface/Materials/Grimoire";

        /// <summary>Folder name for shared cover materials.</summary>
        internal const string BookPalette = "Bookbindings";

        /// <summary>Relative path for warm leather colors.</summary>
        internal const string WarmBookFolder = "Warm/";

        /// <summary>Relative path for cool leather colors.</summary>
        internal const string CoolBookFolder = "Cool/";

        /// <summary>Path to the shared cover palette.</summary>
        internal const string BookPaletteFolder =
            GrimoireMaterials + "/" + BookPalette;

        /// <summary>Asset path prefix for leather swatches.</summary>
        internal const string BookPalettePath =
            BookPaletteFolder + "/Swatches/";

        /// <summary>Unity material extension.</summary>
        internal const string MaterialSuffix = ".mat";

        /// <summary>Space between adjacent ingredients.</summary>
        internal const float VialGap = .125f;

        /// <summary>Height offset for the turned brass band.</summary>
        internal const float MazeBandDrop = .016f;

        /// <summary>Pinch tolerance around the handle.</summary>
        internal const float MazeHandleRadius = .048f;

        /// <summary>Inset of the brass ring at each grip.</summary>
        internal const float MazeGripCapOffset = .017f;

        /// <summary>Depth where the original boards are sampled.</summary>
        internal const float ShelfProbeDepth = .197f;

        /// <summary>Free ray length through an existing opening.</summary>
        internal const float ShelfClearOpening = .33f;

        /// <summary>Minimum vertical component of a shelf normal.</summary>
        internal const float ShelfUpNormal = .4f;

        /// <summary>Book center behind the existing facade.</summary>
        internal const float ShelfBookDepth = .18f;

        /// <summary>Usable width inside the carved side pillars.</summary>
        internal const float ShelfInnerRatio = .86f;

        /// <summary>Spacing of the playable volumes across a row.</summary>
        internal const float BookSlotRatio = .122f;

        /// <summary>Distance from the board to a resting book.</summary>
        internal const float BookRestGap = .003f;

        /// <summary>Thickness of the hidden shelf support.</summary>
        internal const float ShelfPhysicsDepth = .025f;

        /// <summary>Depth of the hidden shelf support.</summary>
        internal const float ShelfPhysicsLength = .24f;

        /// <summary>Width fraction of the inset drawer position.</summary>
        internal const float HiddenDrawerX = .313f;

        /// <summary>Rest center of the drawer inside the shelf.</summary>
        internal const float HiddenDrawerDepth = .154f;

        /// <summary>Width fraction between unmarked volumes.</summary>
        internal const float BookDecorRatio = .094f;

        /// <summary>Width fraction near the end of a shelf.</summary>
        internal const float BookEndRatio = .425f;

        /// <summary>Index of the first shelf above the playable rows.</summary>
        internal const int BookUpperRow = 2;

        /// <summary>Number of volumes across the main upper row.</summary>
        internal const int BookOpenRowCount = 9;

        /// <summary>Number of volumes between the upper carvings.</summary>
        internal const int BookCrownRowCount = 5;

        /// <summary>Both directions along a support.</summary>
        internal static readonly float[] Sides = { -1f, 1f };

        /// <summary>Authored cork scale.</summary>
        internal static readonly Vector3 CorkScale = new(.031f, .012f, .031f);

        /// <summary>Authored hideout side.</summary>
        internal static readonly Vector3 HideoutSide = new(.045f, .23f, .18f);

        /// <summary>
        /// Six floor-edge samples used for physical clearance.
        /// </summary>
        internal static readonly Vector3[] Footprint =
        {
            new(-.17f, 0f, -.17f),
            new(.17f, 0f, -.17f),
            new(-.17f, 0f, .17f),
            new(.17f, 0f, .17f),
        };

        /// <summary>
        /// Three separated floor hatches in an accessible area.
        /// </summary>
        internal static readonly Vector3[] TileOffsets =
        {
            new(-.34f, 0f, -.23f),
            new(.34f, 0f, -.23f),
            new(0f, 0f, .32f),
        };

        /// <summary>Local book scale in meters.</summary>
        internal static readonly Vector3 BookScale = new(.039f, .149f, .115f);

        /// <summary>Local book drawer in meters.</summary>
        internal static readonly Vector3 BookDrawer = new(.28f, .045f, .177f);

        /// <summary>Local drawer pivot in meters.</summary>
        internal static readonly Vector3 DrawerPivot = new(0f, -.104f, -.18f);

        /// <summary>Neutral color curve for the dust lifetime.</summary>
        internal static readonly GradientColorKey[] HatchDustColors =
        {
            new(Color.white, 0f),
            new(Color.white, 1f),
        };

        /// <summary>
        /// Appearance and settling envelope of one dust particle.
        /// </summary>
        internal static readonly GradientAlphaKey[] HatchDustFade =
        {
            new(.10f, 0f),
            new(1f, .14f),
            new(.62f, .48f),
            new(0f, 1f),
        };

        /// <summary>Albedo of the oxidized copper.</summary>
        internal static readonly Color HatchTarnish = new(.26f, .245f, .225f);

        /// <summary>Albedo of the burnished copper.</summary>
        internal static readonly Color HatchCopper = new(.52f, .49f, .425f);

        /// <summary>Shadow inside the cut of the engraving.</summary>
        internal static readonly Color HatchChiselShadow = new(
            .19f,
            .12f,
            .07f
        );

        /// <summary>Light caught at the edge of the engraving.</summary>
        internal static readonly Color HatchChiselHighlight = new(
            .83f,
            .65f,
            .38f
        );

        /// <summary>
        /// Persistent material names in alchemy symbol order.
        /// </summary>
        internal static readonly string[] HatchNames =
        {
            "SlateCircleHatch",
            "SlateCardinalHatch",
            "SlateSaltireHatch",
        };

        /// <summary>Dimensions of the lid, including its raised rim.</summary>
        internal static readonly Vector3 HatchBody = new(
            FloorHatchSize - SlateInset,
            HatchRimWidthMeters,
            FloorHatchSize - SlateInset
        );

        /// <summary>Local slot plate in meters.</summary>
        internal static readonly Vector3 SlotPlate = new(.10f, .01f, .12f);

        /// <summary>Local vial scale in meters.</summary>
        internal static readonly Vector3 VialScale = new(.072f, .127f, .072f);

        /// <summary>Local bowl at in meters.</summary>
        internal static readonly Vector3 BowlAt = new(0f, .056f, -.23f);

        /// <summary>Local bowl shape in meters.</summary>
        internal static readonly Vector3 BowlShape = new(.158f, .068f, .158f);

        /// <summary>Local liquid surface in meters.</summary>
        internal static readonly Vector3 LiquidSurface = new(
            .131f,
            .003f,
            .131f
        );

        /// <summary>Local ingredient home in meters.</summary>
        internal static readonly Vector3 IngredientHome = new(
            0f,
            .054f,
            -.088f
        );

        /// <summary>Local lab potion home in meters.</summary>
        internal static readonly Vector3 LabPotionHome = new(
            .255f,
            .054f,
            -.202f
        );

        /// <summary>Local reveal board in meters.</summary>
        internal static readonly Vector3 RevealBoard = new(.69f, .37f, .03f);

        /// <summary>Local reveal position in meters.</summary>
        internal static readonly Vector3 RevealPosition = new(0f, .23f, -.021f);

        /// <summary>Local cross at in meters.</summary>
        internal static readonly Vector3 CrossAt = new(0f, .19f, -.048f);

        /// <summary>Local cross beam in meters.</summary>
        internal static readonly Vector3 CrossBeam = new(.036f, .23f, .014f);

        /// <summary>Local reveal text in meters.</summary>
        internal static readonly Vector3 RevealText = new(0f, .27f, -.074f);

        /// <summary>Local shadow plate in meters.</summary>
        internal static readonly Vector3 ShadowPlate = new(.58f, .52f, .034f);

        /// <summary>Local screen at in meters.</summary>
        internal static readonly Vector3 ScreenAt = new(0f, .246f, -.029f);

        /// <summary>Local lamp at in meters.</summary>
        internal static readonly Vector3 LampAt = new(0f, .246f, -.404f);

        /// <summary>Local cutout at in meters.</summary>
        internal static readonly Vector3 CutoutAt = new(0f, .246f, -.238f);

        /// <summary>Local cutout1 in meters.</summary>
        internal static readonly Vector3 Cutout1 = new(.102f, .017f, .008f);

        /// <summary>Local cutout2 in meters.</summary>
        internal static readonly Vector3 Cutout2 = new(.071f, .011f, .008f);

        /// <summary>Local cutout front in meters.</summary>
        internal static readonly Vector3 CutoutFront = new(0f, 0f, -.07f);

        /// <summary>Local arm contact in meters.</summary>
        internal static readonly Vector3 ArmContact = new(0f, .052f, -.022f);

        /// <summary>Local shadow rail in meters.</summary>
        internal static readonly Vector3 ShadowRail = new(.146f, .023f, .024f);

        /// <summary>Local shadow rail at in meters.</summary>
        internal static readonly Vector3 ShadowRailAt = new(0f, .115f, -.215f);

        /// <summary>Local beam start in meters.</summary>
        internal static readonly Vector3 BeamStart = new(-.241f, .134f, -.251f);

        /// <summary>Local mirror near in meters.</summary>
        internal static readonly Vector3 MirrorNear = new(.173f, .134f, -.251f);

        /// <summary>Local mirror far in meters.</summary>
        internal static readonly Vector3 MirrorFar = new(.173f, .134f, -.092f);

        /// <summary>Local beam end in meters.</summary>
        internal static readonly Vector3 BeamEnd = new(-.241f, .134f, -.092f);

        /// <summary>Local mirror glass in meters.</summary>
        internal static readonly Vector3 MirrorGlass = new(.11f, .104f, .011f);

        /// <summary>Local mirror border in meters.</summary>
        internal static readonly Vector3 MirrorBorder = new(
            .135f,
            .132f,
            .021f
        );

        /// <summary>Local crystal size in meters.</summary>
        internal static readonly Vector3 CrystalSize = new(.079f, .151f, .077f);

        /// <summary>Local pillar in meters.</summary>
        internal static readonly Vector3 Pillar = new(.076f, .040f, .076f);

        /// <summary>Local chain origin in meters.</summary>
        internal static readonly Vector3 ChainOrigin = new(0f, 0f, -.22f);

        /// <summary>Local chain link side in meters.</summary>
        internal static readonly Vector3 ChainLinkSide = new(
            .008f,
            .057f,
            .014f
        );

        /// <summary>Local chain link top in meters.</summary>
        internal static readonly Vector3 ChainLinkTop = new(
            .049f,
            .008f,
            .015f
        );

        /// <summary>Local counter body in meters.</summary>
        internal static readonly Vector3 CounterBody = new(.105f, .126f, .098f);

        /// <summary>Local counter handle in meters.</summary>
        internal static readonly Vector3 CounterHandle = new(
            .046f,
            .07f,
            .041f
        );

        /// <summary>Local chain mount in meters.</summary>
        internal static readonly Vector3 ChainMount = new(.22f, .041f, .18f);

        /// <summary>Local chain hook in meters.</summary>
        internal static readonly Vector3 ChainHook = new(0f, -.26f, 0f);

        /// <summary>Local catch box in meters.</summary>
        internal static readonly Vector3 CatchBox = new(.26f, .071f, .20f);

        /// <summary>Local remote raised in meters.</summary>
        internal static readonly Vector3 RemoteRaised = new(0f, .24f, 0f);

        /// <summary>Local remote drop in meters.</summary>
        internal static readonly Vector3 RemoteDrop = new(0f, .58f, 0f);

        /// <summary>
        /// Clearance for the board and both hands over a table.
        /// </summary>
        internal static readonly Vector3 MazeStationExtent = new(
            .23f,
            .087f,
            .18f
        );

        /// <summary>Local maze center in meters.</summary>
        internal static readonly Vector3 MazeCenter = new(0f, .025f, .035f);

        /// <summary>Local maze hand in meters.</summary>
        internal static readonly Vector3 MazeHand = new(.183f, -.01f, 0f);

        /// <summary>Local maze grip in meters.</summary>
        internal static readonly Vector3 MazeGrip = new(.068f, .044f, .051f);

        /// <summary>Local maze frame in meters.</summary>
        internal static readonly Vector3 MazeFrame = new(.332f, .01f, .332f);

        /// <summary>Local maze deck in meters.</summary>
        internal static readonly Vector3 MazeDeck = new(.319f, .009f, .319f);

        /// <summary>Local key size in meters.</summary>
        internal static readonly Vector3 KeySize = new(.062f, .032f, .112f);

        /// <summary>Local key start in meters.</summary>
        internal static readonly Vector3 KeyStart = new(0f, .149f, -.232f);

        /// <summary>Local key head in meters.</summary>
        internal static readonly Vector3 KeyHead = new(0f, 0f, -.039f);

        /// <summary>Local key rod in meters.</summary>
        internal static readonly Vector3 KeyRod = new(.016f, .017f, .07f);

        /// <summary>Local key loop in meters.</summary>
        internal static readonly Vector3 KeyLoop = new(.062f, .012f, .056f);

        /// <summary>Local key teeth in meters.</summary>
        internal static readonly Vector3 KeyTeeth = new(.041f, .014f, .022f);

        /// <summary>Local key cut in meters.</summary>
        internal static readonly Vector3 KeyCut = new(0f, 0f, .035f);

        /// <summary>Local key ring bar in meters.</summary>
        internal static readonly Vector3 KeyRingBar = new(.038f, .012f, .007f);

        /// <summary>Local key door start in meters.</summary>
        internal static readonly Vector3 KeyDoorStart = new(
            .149f,
            1.235f,
            -.086f
        );

        /// <summary>Local key mark in meters.</summary>
        internal static readonly Vector3 KeyMark = new(.061f, .081f, .017f);

        /// <summary>Local maze wall at in meters.</summary>
        internal static readonly Vector3 MazeWallAt = new(0f, .009f, 0f);

        /// <summary>Varied size of the unmarked volumes.</summary>
        internal static readonly float[] BookDecorSizes =
        {
            .93f,
            .81f,
            .96f,
            .87f,
            .91f,
            .79f,
        };

        /// <summary>Space for the covers and spine.</summary>
        internal static readonly Vector3 BookPageMargins = new(
            .012f,
            .014f,
            .02f
        );

        /// <summary>Distinct existing leather grain tints.</summary>
        internal static readonly (
            string Name,
            Color Tint,
            string Folder
        )[] BookBindings =
        {
            ("CrimsonLeather", new Color(.52f, .062f, .049f), WarmBookFolder),
            ("OchreLeather", new Color(.56f, .30f, .07f), WarmBookFolder),
            ("MossLeather", new Color(.115f, .36f, .115f), CoolBookFolder),
            ("IndigoLeather", new Color(.067f, .23f, .46f), CoolBookFolder),
            ("PlumLeather", new Color(.35f, .105f, .31f), CoolBookFolder),
            ("ChestnutLeather", new Color(.30f, .14f, .074f), WarmBookFolder),
        };

        /// <summary>Round band wrapping the frame.</summary>
        internal static readonly Vector3 MazeBand = new(.337f, .003f, .337f);

        /// <summary>Bright collar near each pinch.</summary>
        internal static readonly Vector3 MazeGripCap = new(.026f, .048f, .055f);

        /// <summary>Flat collision area beneath the grid.</summary>
        internal static readonly Vector3 MazePlaySurface = new(
            .222f,
            .018f,
            .222f
        );

        /// <summary>Compartment in the rounded front edge.</summary>
        internal static readonly Vector3 MazeDrawer = new(.126f, .013f, .054f);

        /// <summary>Hinge in the front edge of the tray.</summary>
        internal static readonly Vector3 MazeDrawerAt = new(0f, .014f, -.121f);

        /// <summary>Physical tray under the released key.</summary>
        internal static readonly Vector3 MazeKeyRest = new(0f, -.012f, -.148f);

        /// <summary>Center of the hidden key.</summary>
        internal static readonly Vector3 MazeKeyAt = new(0f, .024f, -.148f);

        /// <summary>
        /// Interior scan heights on the fitted Bookcase model.
        /// </summary>
        internal static readonly float[] ShelfProbeRows =
        {
            .378f,
            .514f,
            .658f,
            .822f,
        };

        /// <summary>
        /// Size of the hidden drawer in the lowest open shelf.
        /// </summary>
        internal static readonly Vector3 HiddenDrawerSize = new(
            .145f,
            .038f,
            .16f
        );

        /// <summary>Normalized radius and height of each inset ring.</summary>
        internal static readonly Vector2[] WellProfile =
        {
            new(0f, .13f),
            new(.30f, .14f),
            new(.39f, .64f),
            new(.45f, .95f),
            new(.50f, .63f),
        };
    }
}
