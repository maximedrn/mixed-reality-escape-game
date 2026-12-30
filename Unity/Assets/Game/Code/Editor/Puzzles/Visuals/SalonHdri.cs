namespace Project.Editor
{
    using Project.Core.Constants;
    using Project.Spatial;
    using UnityEditor;
    using UnityEngine;
    using UnityEngine.Rendering;
    using static Project.Editor.Constants.RoomHdriArt;

    /// <summary>
    /// Bakes diffuse and specular HDR lighting for the Salon.
    /// </summary>
    internal static class SalonHdri
    {
        /// <summary>Configures the static environment of this room.</summary>
        /// <param name="root">Room to receive the HDR environment.</param>
        internal static void Apply(Transform root)
        {
            Cubemap cube = LoadCube();
            if (!cube)
            {
                return;
            }

            Material material = AssetDatabase.LoadAssetAtPath<Material>(
                SkyMaterial
            );
            if (!material)
            {
                material = new Material(UnityEngine.Shader.Find(SkyShader));
                material.SetTexture(CubeProperty, cube);
                AssetDatabase.CreateAsset(material, SkyMaterial);
            }

            RoomHdri environment = root.gameObject.AddComponent<RoomHdri>();
            environment.Bind(cube, material, Integrate(cube), SpecularGain);
            environment.Apply();
        }

        /// <summary>
        /// Imports the equirectangular image as a filtered cube.
        /// </summary>
        /// <returns>The imported HDR cubemap with reflection mipmaps.</returns>
        private static Cubemap LoadCube()
        {
            TextureImporter importer =
                AssetImporter.GetAtPath(Source) as TextureImporter;
            if (
                importer
                && importer.textureShape != TextureImporterShape.TextureCube
            )
            {
                importer.textureShape = TextureImporterShape.TextureCube;
                importer.generateCubemap =
                    TextureImporterGenerateCubemap.AutoCubemap;
                importer.maxTextureSize = TextureSize;
                importer.sRGBTexture = false;
                importer.mipmapEnabled = true;
                importer.isReadable = true;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Cubemap>(Source);
        }

        /// <summary>
        /// Projects low mip samples onto the diffuse irradiance probe.
        /// </summary>
        /// <param name="map">Readable HDR image in cubemap form.</param>
        /// <returns>RGB coefficients stored with the room.</returns>
        private static Vector3[] Integrate(Cubemap map)
        {
            SphericalHarmonicsL2 probe = default;
            foreach (
                CubemapFace face in System.Enum.GetValues(typeof(CubemapFace))
            )
            {
                if (face == CubemapFace.Unknown)
                {
                    continue;
                }

                SampleFace(map, face, ref probe);
            }

            Vector3[] result = new Vector3[Coefficients];
            for (int i = 0; i < result.Length; ++i)
            {
                result[i] = new Vector3(
                    probe[0, i],
                    probe[1, i],
                    probe[UnitConstants.DiameterFactor, i]
                );
            }

            return result;
        }

        /// <summary>
        /// Integrates a cube face with solid angle weighting.
        /// </summary>
        /// <param name="map">Linear HDR reflection cube.</param>
        /// <param name="face">The face being sampled.</param>
        /// <param name="probe">Diffuse projection being accumulated.</param>
        private static void SampleFace(
            Cubemap map,
            CubemapFace face,
            ref SphericalHarmonicsL2 probe
        )
        {
            Color[] pixels = map.GetPixels(face, DiffuseMip);
            int size = map.width >> DiffuseMip;
            float cell = (float)UnitConstants.DiameterFactor / size;
            for (int i = 0; i < pixels.Length; ++i)
            {
                float u = (((i % size) + UnitConstants.Half) * cell) - 1f;
                float v = (((i / size) + UnitConstants.Half) * cell) - 1f;
                Vector3 sample = Direction(face, u, v);
                float r = sample.magnitude;
                float weight = cell * cell / (r * r * r);
                probe.AddDirectionalLight(
                    sample / r,
                    pixels[i],
                    weight * DiffuseGain
                );
            }
        }

        /// <summary>Maps a cubemap sample to its world direction.</summary>
        /// <param name="face">Selected cube face.</param>
        /// <param name="u">Horizontal coordinate on the face.</param>
        /// <param name="v">Vertical coordinate on the face.</param>
        /// <returns>Non-normalized vector toward the sample.</returns>
        private static Vector3 Direction(CubemapFace face, float u, float v) =>
            face switch
            {
                CubemapFace.PositiveX => new Vector3(1f, v, -u),
                CubemapFace.NegativeX => new Vector3(-1f, v, u),
                CubemapFace.PositiveY => new Vector3(u, 1f, -v),
                CubemapFace.NegativeY => new Vector3(u, -1f, v),
                CubemapFace.PositiveZ => new Vector3(u, v, 1f),
                _ => new Vector3(-u, v, -1f),
            };
    }
}
