namespace Project.Editor.Constants
{
    using UnityEngine;

    /// <summary>Technical literals owned by FixedRoomRenderBudget.</summary>
    internal static class FixedRoomRenderBudgetConstants
    {
        /// <summary>The indoor ceiling must admit the baked lighting.</summary>
        internal const string Vault = "Vaulted stone ceiling";

        /// <summary>Woodwork over the directional light's interior.</summary>
        internal const string TimberVault =
            "Grooved Gothic timber arches and cornices";

        /// <summary>Value used by FixedRoomRenderBudget.Configure.</summary>
        internal const string AssetsSettingsMobileRPAssetAsset =
            "Assets/Settings/Rendering/Mobile/Mobile_RPAsset.asset";

        /// <summary>Value used by FixedRoomRenderBudget.Configure.</summary>
        internal const string MMSAA = "m_MSAA";

        /// <summary>Value used by FixedRoomRenderBudget.Configure.</summary>
        internal const int ConfigureIntValue = 2;

        /// <summary>Additional light shadow support.</summary>
        internal const string MRoomAdditionalShadows =
            "m_AdditionalLightShadowsSupported";

        /// <summary>Name of the interior light that casts shadows.</summary>
        internal const string SalonShadowLight = "Stable interior lighting";

        /// <summary>The medium shadow resolution tier.</summary>
        internal const int SalonShadowTier = 2;

        /// <summary>Value used by FixedRoomRenderBudget.Configure.</summary>
        internal const string MRenderScale = "m_RenderScale";

        /// <summary>Value used by FixedRoomRenderBudget.Configure.</summary>
        internal const float ConfigureFloatValue = .8f;

        /// <summary>Value used by FixedRoomRenderBudget.Configure.</summary>
        internal const string MEnableLODCrossFade = "m_EnableLODCrossFade";

        /// <summary>Value used by FixedRoomRenderBudget.Configure.</summary>
        internal const string MAdditionalLightsPerObjectLimit =
            "m_AdditionalLightsPerObjectLimit";

        /// <summary>Value used by FixedRoomRenderBudget.Configure.</summary>
        internal const int ConfigureIntValue2 = 2;

        /// <summary>Value used by FixedRoomRenderBudget.Configure.</summary>
        internal const string MAdditionalLightsShadowmapResolution =
            "m_AdditionalLightsShadowmapResolution";

        /// <summary>Value used by FixedRoomRenderBudget.Configure.</summary>
        internal const int ConfigureIntValue3 = 1024;

        /// <summary>Value used by FixedRoomRenderBudget.Configure.</summary>
        internal const string MShadowDistance = "m_ShadowDistance";

        /// <summary>Value used by FixedRoomRenderBudget.Configure.</summary>
        internal const float ConfigureFloatValue2 = 7.5f;

        /// <summary>Value used by FixedRoomRenderBudget.Configure.</summary>
        internal const string MSoftShadowQuality = "m_SoftShadowQuality";

        /// <summary>Value used by FixedRoomRenderBudget.Configure.</summary>
        internal const string AssetsSettingsMobileRendererAsset =
            "Assets/Settings/Rendering/Mobile/Mobile_Renderer.asset";

        /// <summary>Value used by FixedRoomRenderBudget.Configure.</summary>
        internal const string MRenderingMode = "m_RenderingMode";

        /// <summary>Value used by FixedRoomRenderBudget.Configure.</summary>
        internal const string ColdMoonlight = "Cold moonlight";

        /// <summary>Value used by FixedRoomRenderBudget.Configure.</summary>
        internal const string MAdditionalLightsShadowResolutionTier =
            "m_AdditionalLightsShadowResolutionTier";

        /// <summary>
        /// Value used by FixedRoomRenderBudget.CreateFurnitureLods.
        /// </summary>
        internal const string ScanSpaceFurniture = "ScanSpace furniture";

        /// <summary>
        /// Value used by FixedRoomRenderBudget.CreateFurnitureLods.
        /// </summary>
        internal const string FurnitureFittedLodsAsset =
            "/Geometry/Furniture/FurnitureFittedLods.asset";

        /// <summary>
        /// Value used by FixedRoomRenderBudget.CreateFurnitureLods.
        /// </summary>
        internal const string DistanceLOD = "Distance LOD";

        /// <summary>
        /// Value used by FixedRoomRenderBudget.CreateFurnitureLods.
        /// </summary>
        internal const string MediumLOD = "Medium LOD";

        /// <summary>
        /// Value used by FixedRoomRenderBudget.CreateFurnitureLods.
        /// </summary>
        internal const string FarLOD = "Far LOD";

        /// <summary>
        /// Value used by FixedRoomRenderBudget.CreateFurnitureLods.
        /// </summary>
        internal const string Value = ")";

        /// <summary>
        /// Value used by FixedRoomRenderBudget.CreateFurnitureLods.
        /// </summary>
        internal const float CreateFurnitureLodsResizeArgument3 = .32f;

        /// <summary>
        /// Value used by FixedRoomRenderBudget.CreateFurnitureLods.
        /// </summary>
        internal const string Close = "Close ";

        /// <summary>
        /// Value used by FixedRoomRenderBudget.CreateFurnitureLods.
        /// </summary>
        internal const string Medium = "Medium ";

        /// <summary>
        /// Value used by FixedRoomRenderBudget.CreateFurnitureLods.
        /// </summary>
        internal const string Far = "Far ";

        /// <summary>
        /// Value used by FixedRoomRenderBudget.CreateFurnitureLods.
        /// </summary>
        internal const float CreateFurnitureLodsSetLODsArgument1 = .42f;

        /// <summary>
        /// Value used by FixedRoomRenderBudget.CreateFurnitureLods.
        /// </summary>
        internal const float CreateFurnitureLodsSetLODsArgument12 = .17f;

        /// <summary>
        /// Value used by FixedRoomRenderBudget.ValidateFittedMesh.
        /// </summary>
        internal const float ValidateFittedMeshValue = .003f;

        /// <summary>
        /// Value used by FixedRoomRenderBudget.TriangleCount.
        /// </summary>
        internal const int TriangleCountCount = 3;

        /// <summary>
        /// Value used by FixedRoomRenderBudget.ConfigureTextureStreaming.
        /// </summary>
        internal const string AssetsGameArtTexturesFurniture =
            "Assets/Game/Art/Furniture/Textures";

        /// <summary>
        /// Value used by FixedRoomRenderBudget.ConfigureTextureStreaming.
        /// </summary>
        internal const string AssetsGameArtTexturesRoom =
            "Assets/Game/Art/Environment/Textures";

        /// <summary>
        /// Value used by FixedRoomRenderBudget.ConfigureTextureStreaming.
        /// </summary>
        internal const string TTexture2D = "t:Texture2D";

        /// <summary>
        /// Value used by FixedRoomRenderBudget.ConfigureTextureStreaming.
        /// </summary>
        internal const string Color = "Color";

        /// <summary>
        /// Value used by FixedRoomRenderBudget.ConfigureTextureStreaming.
        /// </summary>
        internal const string Normal = "Normal";

        /// <summary>
        /// Value used by FixedRoomRenderBudget.ConfigureTextureStreaming.
        /// </summary>
        internal const string Occlusion = "Occlusion";

        /// <summary>
        /// Value used by FixedRoomRenderBudget.ConfigureTextureStreaming.
        /// </summary>
        internal const string UnityMask = "UnityMask";

        /// <summary>
        /// Value used by FixedRoomRenderBudget.ConfigureTextureStreaming.
        /// </summary>
        internal const string Height = "Height";

        /// <summary>
        /// Start of the original model name in a generated object name.
        /// </summary>
        internal const char ModelNameStart = '(';

        /// <summary>
        /// Oblique angle that reveals stone and timber relief.
        /// </summary>
        internal static readonly Vector3 SalonLightDirection = new(
            74f,
            -28f,
            0f
        );

        /// <summary>Soft and slightly warm indirect light.</summary>
        internal static readonly Color SalonLightColor = new(1f, .85f, .71f);
    }
}
