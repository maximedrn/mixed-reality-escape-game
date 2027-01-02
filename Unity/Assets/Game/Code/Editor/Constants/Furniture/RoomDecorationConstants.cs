namespace Project.Editor.Constants
{
    using UnityEngine;

    /// <summary>
    /// Assets and placement conventions from the room catalog.
    /// </summary>
    internal static class RoomDecorationConstants
    {
        /// <summary>Asset path for the imported models.</summary>
        internal const string ReadingModels = "Books/";

        /// <summary>Models with an authored light source.</summary>
        internal const string LightingModels = "Lighting/";

        /// <summary>Models used for alchemy.</summary>
        internal const string AlchemyModels = "Alchemy/";

        /// <summary>Room props and fixtures.</summary>
        internal const string RoomModels = "Room/";

        /// <summary>Root of the decoration models.</summary>
        internal const string Models = ArtAssetPathsConstants.DecorationModels;

        /// <summary>Imported file extension.</summary>
        internal const string Glb = ".glb";

        /// <summary>Group owned by the decoration installer.</summary>
        internal const string Group = "Room decorations";

        /// <summary>
        /// Rebuild the decorations for the currently opened room.
        /// </summary>
        internal const string DecorMenu =
            "Tohannic/Rooms/Place scanned room decor";

        /// <summary>
        /// Output for the separate Quest playtest application.
        /// </summary>
        internal const string PlaytestApk =
            "Builds/Quest/Tohannic-No-Way-Out.apk";

        /// <summary>
        /// Save directory and package identity of the playtest.
        /// </summary>
        internal const string PlaytestPackage = Project
            .Core
            .Constants
            .GameProduct
            .AndroidPackage;

        /// <summary>Command for the current aligned room playtest.</summary>
        internal const string PlaytestMenu =
            "Tohannic/Rooms/Build Quest playtest";

        /// <summary>Asset of the point marker.</summary>
        internal const string Marker =
            ArtAssetPathsConstants.GrimoireMaterials
            + "Effects/EnchantedVerdigris.mat";

        /// <summary>Fixed table label from the combined scan.</summary>
        internal const string Table = "table ";

        /// <summary>Root node names in the imported models.</summary>
        internal const string Cork = "Cork";

        /// <summary>Original fitted torch handle.</summary>
        internal const string TorchShaft = "Timber torch";

        /// <summary>Saved detachable torch frame.</summary>
        internal const string PortableTorch = "Portable wall torch";

        /// <summary>Folder of local room sound effects.</summary>
        internal const string RoomSoundPath =
            "Assets/Game/Art/Audio/Interaction/";

        /// <summary>
        /// Folder holding the score and sparse environmental Foley.
        /// </summary>
        internal const string AtmospherePath =
            "Assets/Game/Art/Audio/Atmosphere/";

        /// <summary>Local original score loop.</summary>
        internal const string RoomScore = "CryptTone.ogg";

        /// <summary>Asset name of the book.</summary>
        internal const string Book = "Book";

        /// <summary>Clearance between independently placed objects.</summary>
        internal const float DecorContactPadding = .008f;

        /// <summary>Height within which a puzzle reserves a tabletop.</summary>
        internal const float TableStageGap = .13f;

        /// <summary>Preferred rear position of the flask set.</summary>
        internal const int BottleRole = 2;

        /// <summary>Asset name of the usable potion.</summary>
        internal const string Potion = "PotionBottle";

        /// <summary>Asset name of the candle.</summary>
        internal const string Candle = "Candle";

        /// <summary>Asset name of the small bottles.</summary>
        internal const string Bottles = "PotionBottles";

        /// <summary>
        /// Individual flasks occupying the bundled prop's space.
        /// </summary>
        internal const int ClusterBottleCount = 3;

        /// <summary>
        /// Bottle spacing as a fraction of the original width.
        /// </summary>
        internal const float ClusterBottleSpacing = .32f;

        /// <summary>Horizontal size of each new flask.</summary>
        internal const float ClusterBottleWidth = .27f;

        /// <summary>Asset name of the lantern.</summary>
        internal const string Lantern = "WallLantern";

        /// <summary>Marker for a scanned barrel volume.</summary>
        internal const string Barrel = "Barrel";

        /// <summary>Marker for a scanned stool volume.</summary>
        internal const string Stool = "Stool";

        /// <summary>Stable number of random poses to try per object.</summary>
        internal const int PlacementAttempts = 48;

        /// <summary>Number of floor candidates to try.</summary>
        internal const int FloorAttempts = 2048;

        /// <summary>Stable hierarchy for the floor furniture.</summary>
        internal const string FloorGroup = "Floor decorations";

        /// <summary>
        /// Degrees for a full turn around the room's up axis.
        /// </summary>
        internal const float FullTurn = 360f;

        /// <summary>Minimum measured floor free around a new prop.</summary>
        internal const float WalkwayGap = .24f;

        /// <summary>Width of the perimeter band for new floor props.</summary>
        internal const float PerimeterBand = .95f;

        /// <summary>Ray length in metres for checking floor support.</summary>
        internal const float FloorProbe = 2f;

        /// <summary>Named scanned surface used to place furniture.</summary>
        internal const string Floor = "FLOOR_EffectMesh";

        /// <summary>Shared unlit material for the visible wick flame.</summary>
        internal const string FlameMaterial =
            ArtAssetPathsConstants.RoomLightingMaterials + "EmberFlame.mat";

        /// <summary>Hierarchy label for the visible flame.</summary>
        internal const string Flame = "Candle flame";

        /// <summary>Name of the sparse wick spark emitter.</summary>
        internal const string CandleEmbers = "Wick embers";

        /// <summary>Shared stereo shader material for soft motes.</summary>
        internal const string CandleEmberMaterial =
            ArtAssetPathsConstants.GrimoireMaterials + "Effects/MagicDust.mat";

        /// <summary>Maximum particles per candle.</summary>
        internal const int CandleEmberLimit = 5;

        /// <summary>Particle size in metres.</summary>
        internal const float CandleEmberSize = .003f;

        /// <summary>Time for which the ember is visible.</summary>
        internal const float CandleEmberLife = .58f;

        /// <summary>Initial ember speed in metres per second.</summary>
        internal const float CandleEmberSpeed = .11f;

        /// <summary>Particle size for a wall torch in metres.</summary>
        internal const float TorchEmberSize = .005f;

        /// <summary>Speed of torch embers in metres per second.</summary>
        internal const float TorchEmberSpeed = .22f;

        /// <summary>Sparks per second from a wall torch.</summary>
        internal const float TorchEmberRate = 5f;

        /// <summary>Radius for the wall torch particles in metres.</summary>
        internal const float TorchEmberRadius = .014f;

        /// <summary>Angle of the small plume in degrees.</summary>
        internal const float EmberSpread = 11f;

        /// <summary>Spark emission rate per second.</summary>
        internal const float CandleEmberRate = 3f;

        /// <summary>
        /// Small decal scale relative to the interaction radius.
        /// </summary>
        internal const float MarkerScale = .44f;

        /// <summary>Rare background variations in the room.</summary>
        internal static readonly string[] RoomNoises =
        {
            "DistantTimber.ogg",
            "StoneSettling.ogg",
            "FabricScuff.ogg",
        };

        /// <summary>
        /// Preferred table positions for candle, book and bottles.
        /// </summary>
        internal static readonly Vector2[] StagedSpots =
        {
            new(-.28f, .29f),
            new(-.11f, -.06f),
            new(.26f, .22f),
            new(.30f, -.19f),
            new(-.28f, -.21f),
            new(.08f, .26f),
            new(.04f, .02f),
        };

        /// <summary>Perimeter sites ordered without random sampling.</summary>
        internal static readonly Vector2[] PerimeterLocations =
        {
            new(.17f, .18f),
            new(.78f, .17f),
            new(.82f, .78f),
            new(.20f, .82f),
            new(.55f, .18f),
            new(.82f, .52f),
            new(.18f, .53f),
            new(.57f, .82f),
        };

        /// <summary>Measured furniture labels that use mesh contacts.</summary>
        internal static readonly string[] FurniturePrefixes =
        {
            "chair ",
            "table ",
            "storage ",
            "bed ",
            "sofa ",
            "couch ",
            "desk ",
        };

        /// <summary>Files in the order of the room feedback cues.</summary>
        internal static readonly string[] RoomSoundFiles =
        {
            "Impacts/WoodImpact.ogg",
            "Impacts/BookImpact.ogg",
            "Impacts/GlassImpact.ogg",
            "Impacts/GlassBreak.ogg",
            "Impacts/MetalImpact.ogg",
            "Footsteps/StoneStep.ogg",
            "Handling/LeatherGrip.ogg",
            "Mechanisms/Latch.ogg",
            "Mechanisms/FloorHatch.ogg",
            "Handling/Pour.ogg",
            "Mechanisms/Compartment.ogg",
            "Mechanisms/Reject.ogg",
            "Footsteps/StoneStepAlternate.ogg",
            "Library/BookLift.ogg",
            "Library/BookSeat.ogg",
            "Library/CabinetSolved.ogg",
            "Library/CabinetMagic.ogg",
        };

        /// <summary>
        /// Parts that detach together with the wooden handle.
        /// </summary>
        internal static readonly string[] PortableTorchParts =
        {
            "Iron torch band",
            "Iron basket",
            "Iron ember tray",
            "Small flickering flame",
            "Warm flame core",
            "Low amber torchlight",
            "Local torch glow",
            "Tiny drifting torch embers",
        };

        /// <summary>Only the iron parts use the forged material.</summary>
        internal static readonly string[] TorchHardware =
        {
            "Iron torch band",
            "Iron basket",
            "Iron ember tray",
        };

        /// <summary>Visible flame size in metres.</summary>
        internal static readonly Vector3 FlameSize = new Vector3(
            .009f,
            .021f,
            .009f
        );

        /// <summary>Metered warm color of a small flame.</summary>
        internal static readonly Color Amber = new Color(1f, .68f, .37f);
    }
}
