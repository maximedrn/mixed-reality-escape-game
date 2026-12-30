namespace Project.Editor.Constants
{
    using UnityEngine;

    /// <summary>
    /// Authoring settings of the small props in the fitted room.
    /// </summary>
    internal static class PropPresentationConstants
    {
        /// <summary>Shader for the transparent bottle shell.</summary>
        internal const string GlassShader = "Tohannic/Props/Potion Glass";

        /// <summary>Shader for the colored volume and stream.</summary>
        internal const string LiquidShader = "Tohannic/Props/Potion Liquid";

        /// <summary>Shared shell asset generated for the fitted room.</summary>
        internal const string GlassMaterial =
            ArtAssetPathsConstants.RoomSurfaceMaterials
            + "Alchemy/ApothecaryGlass.mat";

        /// <summary>Shared dyed fill asset for all fitted bottles.</summary>
        internal const string LiquidMaterial =
            ArtAssetPathsConstants.RoomSurfaceMaterials
            + "Alchemy/ApothecaryLiquid.mat";

        /// <summary>Muted wax finish using the original molded atlas.</summary>
        internal const string WaxMaterial =
            ArtAssetPathsConstants.RoomSurfaceMaterials
            + "Accents/WornCandleWax.mat";

        /// <summary>
        /// Diffuse tint of the original atlas shader.
        /// </summary>
        internal const string ImportedBaseColor = "baseColorFactor";

        /// <summary>
        /// Emission tint property of the original atlas shader.
        /// </summary>
        internal const string ImportedEmission = "emissiveFactor";

        /// <summary>Surface roughness of the original atlas shader.</summary>
        internal const string ImportedRoughness = "roughnessFactor";

        /// <summary>Tint channel of the wick shader.</summary>
        internal const string BaseColor = "_BaseColor";

        /// <summary>Brightness channel of the wick shader.</summary>
        internal const string FlameRadiance = "_Radiance";

        /// <summary>Visible wick brightness inside the dark room.</summary>
        internal const float CandleRadiance = .55f;

        /// <summary>Matte surface roughness of worked wax.</summary>
        internal const float WaxRoughness = .86f;

        /// <summary>Vertical location of the glass bulb center.</summary>
        internal const float FillCenter = .38f;

        /// <summary>
        /// Shared mesh based on the observed flask interior rings.
        /// </summary>
        internal const string VialCavityMesh =
            "Assets/Game/Art/Props/Models/Decoration/Alchemy/VialCavity.asset";

        /// <summary>
        /// Inner bore relative to the outside of its glass lip.
        /// </summary>
        internal const float GlassBore = .71f;

        /// <summary>Frame of the separate glass neck collider.</summary>
        internal const string BottleNeck = "Bottle neck contact";

        /// <summary>Diameter of the falling stream in metres.</summary>
        internal const float StreamWidth = .0038f;

        /// <summary>Height occupied by the rounded lower flask.</summary>
        internal const float BulbHeight = .67f;

        /// <summary>Radius of the lip relative to the glass envelope.</summary>
        internal const float LipWidth = .24f;

        /// <summary>Height of the glass lip within its mesh bounds.</summary>
        internal const float LipInset = .986f;

        /// <summary>Bounds ratio at the top ring of the bottle mesh.</summary>
        internal const float LipSampleHeight = .963f;

        /// <summary>Shader for the small translucent stream.</summary>
        internal const string StreamShader = "Tohannic/Props/Potion Stream";

        /// <summary>Shared material for the pouring strand.</summary>
        internal const string StreamMaterial =
            ArtAssetPathsConstants.RoomSurfaceMaterials
            + "Fluids/ApothecaryStream.mat";

        /// <summary>Stable material for the carved prop wood.</summary>
        internal const string GrainFinish =
            ArtAssetPathsConstants.RoomSurfaceMaterials
            + "Timber/CarvedFixtureWood.mat";

        /// <summary>Stable material for the worn fixture metal.</summary>
        internal const string HammeredFinish =
            ArtAssetPathsConstants.RoomSurfaceMaterials
            + "Accents/HammeredFixtureBrass.mat";

        /// <summary>Authored wood grain normal texture.</summary>
        internal const string CarvedGrainMap =
            ArtAssetPathsConstants.RoomWoodTextures + "Wood_Normal.png";

        /// <summary>Authored hammered metal normal texture.</summary>
        internal const string HammeredMap =
            "Assets/Game/Art/Furniture/Textures/Panel/Metal/"
            + "MetalPanel_Normal.png";

        /// <summary>URP lit tangent normal texture.</summary>
        internal const string Normal = "_BumpMap";

        /// <summary>URP lit normal strength.</summary>
        internal const string NormalStrength = "_BumpScale";

        /// <summary>URP surface clip toggle.</summary>
        internal const string AlphaClip = "_AlphaClip";

        /// <summary>Coverage setting used by cutouts.</summary>
        internal const string AlphaToCoverage = "_AlphaToMask";

        /// <summary>Cutout variant removed from opaque parts.</summary>
        internal const string AlphaTest = "_ALPHATEST_ON";

        /// <summary>Variant sampling the surface relief.</summary>
        internal const string NormalFeature = "_NORMALMAP";

        /// <summary>Material tag controlling replacement rendering.</summary>
        internal const string RenderType = "RenderType";

        /// <summary>Opaque tag for fully solid metal and wood.</summary>
        internal const string OpaqueTag = "Opaque";

        /// <summary>Normal strength for carved wood.</summary>
        internal const float WoodRelief = .72f;

        /// <summary>Normal strength for worn hammered brass.</summary>
        internal const float MetalRelief = .54f;

        /// <summary>
        /// Fraction of the glass volume occupied by the bulb.
        /// </summary>
        internal static readonly Vector3 InnerFill = new(.83f, .53f, .83f);

        /// <summary>Muted dust color around the carved stone hatch.</summary>
        internal static readonly Color SlateDustTint = new(
            .36f,
            .29f,
            .22f,
            .42f
        );

        /// <summary>
        /// Warm flame tint before the illumination multiplier.
        /// </summary>
        internal static readonly Color WickTint = new(.89f, .52f, .24f);

        /// <summary>
        /// Patinated wax color applied to the original atlas.
        /// </summary>
        internal static readonly Color WaxTint = new(.62f, .53f, .42f);

        /// <summary>Color of the generic apothecary bottle.</summary>
        internal static readonly Color DecorativeDye = new(.32f, .11f, .045f);

        /// <summary>Distinct pigments for the alchemy ingredients.</summary>
        internal static readonly Color[] IngredientDye =
        {
            new(.21f, .43f, .12f),
            new(.49f, .27f, .048f),
            new(.41f, .076f, .038f),
        };
    }
}
