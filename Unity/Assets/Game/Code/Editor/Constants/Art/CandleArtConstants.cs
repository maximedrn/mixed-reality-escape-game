namespace Project.Editor.Constants
{
    using UnityEngine;

    /// <summary>
    /// Source dimensions and shading of the hand-sculpted wax.
    /// </summary>
    internal static class CandleArtConstants
    {
        /// <summary>Scene node holding the sculpted wax.</summary>
        internal const string ShapeName = "Dripped wax";

        /// <summary>Shared wax mesh asset.</summary>
        internal const string MeshPath =
            "Assets/Game/Art/Props/Models/Decoration/Lighting/DrippedWax.asset";

        /// <summary>Surface applied to the dripped wax.</summary>
        internal const string SurfacePath =
            ArtAssetPathsConstants.RoomSurfaceMaterials
            + "Accents/WeatheredIvoryWax.mat";

        /// <summary>Material shared by the charred wicks.</summary>
        internal const string WickPath =
            ArtAssetPathsConstants.RoomSurfaceMaterials
            + "Accents/CharredWick.mat";

        /// <summary>Opaque lit shader for wax and wick.</summary>
        internal const string LitShader = "Universal Render Pipeline/Lit";

        /// <summary>Lit shader diffuse tint property.</summary>
        internal const string Diffuse = "_BaseColor";

        /// <summary>Lit shader surface texture property.</summary>
        internal const string Albedo = "_BaseMap";

        /// <summary>Lit shader microsurface smoothness property.</summary>
        internal const string Roughness = "_Smoothness";

        /// <summary>Baked wax grain and heat discoloration.</summary>
        internal const string WaxGrain =
            "Assets/Game/Art/Environment/Textures/Surfaces/WaxGrain.png";

        /// <summary>Segments around each profile ring.</summary>
        internal const int Segments = 36;

        /// <summary>Height occupied by the wax above its dish.</summary>
        internal const float WaxFraction = .84f;

        /// <summary>Vertical size of the candle dish.</summary>
        internal const float HolderFraction = .085f;

        /// <summary>Wax offset relative to the original base.</summary>
        internal const float HolderInset = .11f;

        /// <summary>Wick diameter relative to the wax body.</summary>
        internal const float WickWidth = .075f;

        /// <summary>Wick height relative to the wax body.</summary>
        internal const float WickHeight = .043f;

        /// <summary>Small variation around the cast wax.</summary>
        internal const float WaxRipple = .022f;

        /// <summary>Vertical variation due to melted wax.</summary>
        internal const float MeltRipple = .037f;

        /// <summary>Depth of the raised dripped wax.</summary>
        internal const float DripStrength = .097f;

        /// <summary>Angular concentration of each drip.</summary>
        internal const float DripSharpness = 17f;

        /// <summary>Low specular smoothness of old wax.</summary>
        internal const float Matte = .14f;

        /// <summary>Ivory tint of the original wax.</summary>
        internal static readonly Color Ivory = new(.83f, .73f, .58f);

        /// <summary>Dark brown tint at the burnt wick.</summary>
        internal static readonly Color Char = new(.055f, .036f, .021f);

        /// <summary>
        /// Closed lathe profile of the base, walls and melted well.
        /// </summary>
        internal static readonly (float Y, float Radius)[] Rings =
        {
            (0f, .015f),
            (0f, .37f),
            (.018f, .43f),
            (.08f, .425f),
            (.23f, .411f),
            (.44f, .398f),
            (.63f, .391f),
            (.81f, .36f),
            (.94f, .375f),
            (.99f, .338f),
            (.971f, .255f),
            (.92f, .17f),
            (.903f, .075f),
            (.90f, .006f),
        };

        /// <summary>Origins and lengths of the raised wax rivulets.</summary>
        internal static readonly (
            float Angle,
            float Center,
            float Reach
        )[] Drips =
        {
            (.47f, .68f, .27f),
            (1.69f, .53f, .37f),
            (2.92f, .73f, .22f),
            (4.11f, .50f, .32f),
            (5.46f, .71f, .19f),
        };
    }
}
