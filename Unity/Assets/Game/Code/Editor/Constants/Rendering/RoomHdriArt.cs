namespace Project.Editor.Constants
{
    /// <summary>Assets and budgets for the Salon HDR lighting.</summary>
    internal static class RoomHdriArt
    {
        /// <summary>
        /// Original radiance map of a cold window and overcast sky.
        /// </summary>
        internal const string Source =
            ArtAssetPathsConstants.RoomLightingTextures
            + "OvercastCloister.hdr";

        /// <summary>Sky material built around the imported cubemap.</summary>
        internal const string SkyMaterial =
            ArtAssetPathsConstants.RoomLightingMaterials
            + "OvercastCloister.mat";

        /// <summary>
        /// Built-in cubemap sky shader used by the night room.
        /// </summary>
        internal const string SkyShader = "Skybox/Cubemap";

        /// <summary>Sky shader property for the reflection cubemap.</summary>
        internal const string CubeProperty = "_Tex";

        /// <summary>Cube import size on the Quest.</summary>
        internal const int TextureSize = 128;

        /// <summary>Mip sampled by the offline diffuse integration.</summary>
        internal const int DiffuseMip = 3;

        /// <summary>Number of coefficients of an L2 irradiance field.</summary>
        internal const int Coefficients = 9;

        /// <summary>Indirect-light scale in the enclosed room.</summary>
        internal const float DiffuseGain = .12f;

        /// <summary>Weight of the specular HDR reflections.</summary>
        internal const float SpecularGain = .32f;
    }
}
