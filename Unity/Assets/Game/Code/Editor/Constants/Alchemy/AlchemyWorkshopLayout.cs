namespace Project.Editor.Constants
{
    using UnityEngine;

    /// <summary>Meter-scale models and fixed tabletop positions.</summary>
    internal static class AlchemyWorkshopLayout
    {
        /// <summary>Shared meshes for this alchemy set.</summary>
        internal const string MeshAsset =
            ArtAssetPathsConstants.DecorationModels
            + "Alchemy/AlchemyWorkshop.asset";

        /// <summary>One of the existing unlabelled cork surfaces.</summary>
        internal const string CorkMaterial = SalonEscapeLayout.Wood;

        /// <summary>Material for localized smoke and liquid drops.</summary>
        internal const string DisturbedMix =
            ArtAssetPathsConstants.RoomSurfaceMaterials + "SlateDust.mat";

        /// <summary>Frame point below which the metal feet taper.</summary>
        internal const float FootHeight = .068f;

        /// <summary>Distance to the outside of the crooked foot.</summary>
        internal const float FootOut = .083f;

        /// <summary>Distance to the top of the crooked foot.</summary>
        internal const float FootIn = .06f;

        /// <summary>Lateral curvature of the sculpted feet.</summary>
        internal const float FootSway = .022f;

        /// <summary>Radius at the floor of one cast foot.</summary>
        internal const float FootTip = .009f;

        /// <summary>Radius at the pot body of one cast foot.</summary>
        internal const float FootShoulder = .013f;

        /// <summary>Horizontal spacing of the ring handles.</summary>
        internal const float HandleOffset = .093f;

        /// <summary>Height at which the ring handles are fixed.</summary>
        internal const float HandleHeight = .117f;

        /// <summary>
        /// Scale of the side handle compared with a chain link.
        /// </summary>
        internal const float HandleScale = .59f;

        /// <summary>Relative width of the tabletop cork.</summary>
        internal const float CorkWidth = .92f;

        /// <summary>Maximum particles retained by the mix emitters.</summary>
        internal const int ReactionBudget = 24;

        /// <summary>Cloud material local to the alchemy reaction.</summary>
        internal const string SmokeMaterial =
            ArtAssetPathsConstants.RoomSurfaceMaterials
            + "Alchemy/AlchemySmoke.mat";

        /// <summary>Soft turbulent smoke impostor shader.</summary>
        internal const string SmokeShader = "Tohannic/Props/Alchemy Smoke";

        /// <summary>
        /// Frosted glass refraction represented by a lit shard.
        /// </summary>
        internal const string ShardMaterial =
            ArtAssetPathsConstants.RoomSurfaceMaterials
            + "Alchemy/AlchemyShard.mat";

        /// <summary>
        /// Scale of little glass fragments relative to a drop.
        /// </summary>
        internal const float ShardWidth = .58f;

        /// <summary>Short glass fragment rotation and flight.</summary>
        internal const float ShardSpeed = 1.25f;

        /// <summary>Open cone above the bubbling mix.</summary>
        internal const float BurstAngle = 30f;

        /// <summary>Upward drag of the liquid drops.</summary>
        internal const float SplashGravity = .95f;

        /// <summary>Start of the expanding smoke over the whole pot.</summary>
        internal const float SmokeRadius = .045f;

        /// <summary>Smoke's spread at the rim.</summary>
        internal const float SmokeAngle = 24f;

        /// <summary>Short smoky reaction lifetime in seconds.</summary>
        internal const float SmokeLife = 2.25f;

        /// <summary>Upward speed of the smoke.</summary>
        internal const float SmokeSpeed = .185f;

        /// <summary>Typical smoke size at emission.</summary>
        internal const float SmokeSize = .125f;

        /// <summary>Longest airborne time of a splash droplet.</summary>
        internal const float SplashLife = .58f;

        /// <summary>Velocity with which the mix bursts from the pot.</summary>
        internal const float SplashSpeed = .70f;

        /// <summary>Width of the dense liquid droplets in meters.</summary>
        internal const float SplashSize = .012f;

        /// <summary>Lower light output at the alchemy bench.</summary>
        internal const float CandlePowerScale = .29f;

        /// <summary>
        /// Extra rings forming the turned lip and inner collar.
        /// </summary>
        internal const int GlassLipRings = 4;

        /// <summary>Minimum glass radius at the overhanging lip.</summary>
        internal const float GlassLip = .031f;

        /// <summary>Shoulder at the top of the rolled glass lip.</summary>
        internal const float GlassLipAt = .981f;

        /// <summary>Angular lobes of the hand-cut amber flask.</summary>
        internal const int AmberFacets = 8;

        /// <summary>
        /// Height at which the amber facets fade into the neck.
        /// </summary>
        internal const float GlassShoulder = .74f;

        /// <summary>Amount by which each amber facet extends.</summary>
        internal const float AmberRelief = .075f;

        /// <summary>Nonuniform cast facets around the iron shell.</summary>
        internal const int ForgeFacets = 14;

        /// <summary>Height modulation of the hammered surface.</summary>
        internal const float ForgeHeight = 91f;

        /// <summary>
        /// Real radial relief of the hammered iron in meters.
        /// </summary>
        internal const float ForgeRelief = .0019f;

        /// <summary>First pot ring after the outside shell.</summary>
        internal const int ForgeOuterRings = 11;

        /// <summary>Scale of the stopper at the mouth.</summary>
        internal const float CorkInset = .94f;

        /// <summary>Height of the cap in meters.</summary>
        internal const float CorkLength = .017f;

        /// <summary>Thickness added to the glass at the neck.</summary>
        internal const float GlassWall = .025f;

        /// <summary>Bottom thickness on the normalized bottle shell.</summary>
        internal const float GlassFoot = .02f;

        /// <summary>Number of feet around the cast vessel.</summary>
        internal const int Feet = 3;

        /// <summary>Number of curved steps in the foot shape.</summary>
        internal const int FootRings = 16;

        /// <summary>Degrees in a full rotation around the metal rim.</summary>
        internal const float Turn = 360f;

        /// <summary>Top of the cauldron where liquid enters the bowl.</summary>
        internal const float RimHeight = .145f;

        /// <summary>Clearance for a falling reward above the lip.</summary>
        internal const float KeyDropClearance = .05f;

        /// <summary>Height of the surface at the end of mixing.</summary>
        internal const float MixHeight = .117f;

        /// <summary>Width of the liquid within the cauldron.</summary>
        internal const float MixWidth = .163f;

        /// <summary>Thickness of the visual fluid disk.</summary>
        internal const float MixDepth = .0025f;

        /// <summary>
        /// Time of peak cloud density along the particle life.
        /// </summary>
        internal const float SmokeRise = .18f;

        /// <summary>Opacity multiplier at the center of the burst.</summary>
        internal const float SmokeDensity = .92f;

        /// <summary>Minimum table width for both side-by-side groups.</summary>
        internal const float MinimumWidth = 1f;

        /// <summary>Minimum depth to leave clearance behind the bowl.</summary>
        internal const float MinimumDepth = .74f;

        /// <summary>
        /// Distance to the pot's axis from the player's edge.
        /// </summary>
        internal const float PotFromEdge = .20f;

        /// <summary>Working position halfway across the table.</summary>
        internal static readonly Vector3 PotAt = new(
            0f,
            0f,
            PotFromEdge - SalonEscapeLayout.TableStandOffset
        );

        /// <summary>
        /// Authored wax height and width above the drip tray.
        /// </summary>
        internal static readonly Vector3 WaxScale = new(.073f, .094f, .073f);

        /// <summary>Width and thickness of the brass drip tray.</summary>
        internal static readonly Vector3 DishScale = new(.09f, .017f, .09f);

        /// <summary>Small dark tip where the candle burns.</summary>
        internal static readonly Vector3 WickScale = new(.006f, .009f, .006f);

        /// <summary>Bounds of the physical candle and holder.</summary>
        internal static readonly Vector3 CandleContact = new(
            .085f,
            .104f,
            .085f
        );

        /// <summary>
        /// Three bottles in front and two behind, within reach.
        /// </summary>
        internal static readonly Vector3[] Stops =
        {
            new(.131f, 0f, .083f),
            new(.250f, 0f, .132f),
            new(.384f, 0f, .098f),
            new(.192f, 0f, .251f),
            new(.331f, 0f, .225f),
        };

        /// <summary>Uneven angles of the bottles on the tabletop.</summary>
        internal static readonly float[] BottleYaw =
        {
            -28f,
            16f,
            41f,
            9f,
            -21f,
        };

        /// <summary>
        /// Width, height, and depth of the five unique bottles.
        /// </summary>
        internal static readonly Vector3[] VesselSizes =
        {
            new(.071f, .102f, .068f),
            new(.078f, .117f, .070f),
            new(.065f, .124f, .064f),
            new(.047f, .139f, .048f),
            new(.061f, .154f, .058f),
            new(.057f, .137f, .058f),
        };

        /// <summary>
        /// Staggered vertical rings through the glass and neck.
        /// </summary>
        internal static readonly float[] RingHeight =
        {
            .015f,
            .045f,
            .098f,
            .18f,
            .255f,
            .335f,
            .425f,
            .505f,
            .59f,
            .67f,
            .74f,
            .82f,
            .89f,
            .93f,
            .963f,
            .993f,
        };

        /// <summary>
        /// Each profile describes one of the drawn silhouettes.
        /// </summary>
        internal static readonly float[][] RingRadius =
        {
            new[]
            {
                .27f,
                .32f,
                .41f,
                .475f,
                .48f,
                .47f,
                .44f,
                .38f,
                .26f,
                .17f,
                .13f,
                .13f,
                .13f,
                .155f,
                .148f,
                .145f,
            },
            new[]
            {
                .29f,
                .31f,
                .34f,
                .41f,
                .48f,
                .48f,
                .40f,
                .35f,
                .29f,
                .225f,
                .15f,
                .12f,
                .12f,
                .152f,
                .149f,
                .146f,
            },
            new[]
            {
                .20f,
                .30f,
                .39f,
                .455f,
                .48f,
                .47f,
                .435f,
                .37f,
                .29f,
                .22f,
                .16f,
                .115f,
                .112f,
                .145f,
                .14f,
                .139f,
            },
            new[]
            {
                .39f,
                .45f,
                .48f,
                .48f,
                .48f,
                .48f,
                .48f,
                .48f,
                .48f,
                .47f,
                .44f,
                .375f,
                .342f,
                .404f,
                .405f,
                .401f,
            },
            new[]
            {
                .18f,
                .31f,
                .38f,
                .44f,
                .48f,
                .46f,
                .40f,
                .35f,
                .25f,
                .176f,
                .128f,
                .105f,
                .105f,
                .135f,
                .132f,
                .13f,
            },
            new[]
            {
                .24f,
                .32f,
                .36f,
                .42f,
                .48f,
                .48f,
                .45f,
                .37f,
                .27f,
                .20f,
                .14f,
                .12f,
                .12f,
                .152f,
                .149f,
                .145f,
            },
        };

        /// <summary>Degrees of tilt for the released reward.</summary>
        internal static readonly Vector3 KeyDropTilt = new(12f, 0f, 9f);

        /// <summary>
        /// Outside and inside of the open rim, ordered to give it thickness.
        /// </summary>
        internal static readonly Vector2[] PotProfile =
        {
            new(.028f, 0f),
            new(.028f, .04f),
            new(.032f, .065f),
            new(.045f, .085f),
            new(.065f, .099f),
            new(.091f, .103f),
            new(.117f, .092f),
            new(.132f, .085f),
            new(.139f, .092f),
            new(.145f, .095f),
            new(.15f, .092f),
            new(.149f, .0845f),
            new(.138f, .080f),
            new(.113f, .083f),
            new(.103f, .080f),
            new(.090f, .068f),
            new(.081f, .048f),
            new(.079f, 0f),
        };

        /// <summary>Thin raised brass saucer with a rolled edge.</summary>
        internal static readonly Vector2[] DishProfile =
        {
            new(0f, 0f),
            new(0f, .20f),
            new(.03f, .32f),
            new(.08f, .36f),
            new(.15f, .405f),
            new(.26f, .45f),
            new(.40f, .49f),
            new(.57f, .50f),
            new(.67f, .49f),
            new(.68f, .465f),
            new(.57f, .45f),
            new(.38f, .4f),
            new(.23f, .33f),
            new(.20f, .24f),
            new(.18f, .12f),
            new(.18f, 0f),
        };

        /// <summary>Outward winding of the four glass faces.</summary>
        internal static readonly int[] ShardFaces =
        {
            0,
            2,
            1,
            0,
            1,
            3,
            0,
            3,
            2,
            1,
            2,
            3,
        };

        /// <summary>Blue glass flash in the fragment burst.</summary>
        internal static readonly Color ShardTint = new(.67f, .84f, .91f);

        /// <summary>Dark soot over the failed mix.</summary>
        internal static readonly Color Soot = new(.038f, .030f, .026f, .72f);

        /// <summary>Smoke disperses after the initial dense burst.</summary>
        internal static readonly Vector2 SmokeExpansion = new(.44f, 2.12f);
    }
}
