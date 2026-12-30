namespace Project.Editor
{
    using System.IO;
    using Project.Core.Constants;
    using Project.Puzzles;
    using UnityEditor;
    using UnityEngine;
    using static Project.Editor.Constants.EscapeSetLayout;

    /// <summary>Bakes the inset and rune into one lit hatch surface.</summary>
    internal static class HatchEngraving
    {
        /// <summary>Loads or bakes the engraved surface for a symbol.</summary>
        /// <param name="mark">The symbol index in the recipe notation.</param>
        /// <returns>The persistent material for the lid.</returns>
        internal static Material MaterialFor(int mark)
        {
            string path = HatchMaterials + HatchNames[mark] + HatchExtension;
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing)
            {
                return existing;
            }

            Texture2D surface = Map(HatchNames[mark], false);
            Texture2D glow = Map(HatchGlowName, true);
            Color[] copper = new Color[HatchResolution * HatchResolution];
            Color[] mask = new Color[copper.Length];
            float[] relief = new float[copper.Length];
            for (int y = 0; y < HatchResolution; y++)
            {
                for (int x = 0; x < HatchResolution; x++)
                {
                    Vector2 uv = new(
                        ((float)x / HatchResolution) - HatchUvCenter,
                        ((float)y / HatchResolution) - HatchUvCenter
                    );
                    int index = (y * HatchResolution) + x;
                    float rune = Rune(uv, mark);
                    float grain = SlateHeight(uv);
                    copper[index] = SurfaceColor(uv, rune, grain);
                    relief[index] = grain - (HatchRuneDepth * Cut(rune));
                    float ink =
                        1f - Mathf.SmoothStep(0f, 1f, rune / HatchRuneWidth);
                    mask[index] = new Color(ink, ink, ink, 1f);
                }
            }

            surface.SetPixels(copper);
            surface.Apply(true, true);
            glow.SetPixels(mask);
            glow.Apply(true, true);

            Material material = new(Shader.Find(HatchLitShader))
            {
                enableInstancing = true,
                globalIlluminationFlags = MaterialGlobalIlluminationFlags.None,
            };
            material.SetTexture(HatchBaseMap, surface);
            material.SetTexture(HatchEmissionMap, glow);
            material.SetTexture(HatchNormalMap, BakeNormal(mark, relief));
            material.EnableKeyword(HatchNormalKeyword);
            material.SetColor(
                EscapeMechanicConstants.HatchEmission,
                Color.black
            );
            material.SetFloat(HatchMetallic, HatchMetalAmount);
            material.SetFloat(HatchSmoothness, HatchRoughness);
            material.EnableKeyword(HatchEmissionKeyword);
            AssetDatabase.CreateAsset(material, path);
            AssetDatabase.AddObjectToAsset(surface, material);
            AssetDatabase.AddObjectToAsset(glow, material);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Creates a mipmapped, clamped material channel.</summary>
        /// <param name="name">Name inside the material asset.</param>
        /// <param name="linear">
        /// Whether the channel stores linear values.
        /// </param>
        /// <returns>The texture awaiting its baked pixels.</returns>
        private static Texture2D Map(string name, bool linear) =>
            new(
                HatchResolution,
                HatchResolution,
                TextureFormat.RGBA32,
                true,
                linear
            )
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
            };

        /// <summary>Measures the distance to the incised line.</summary>
        /// <param name="uv">Point in the center-relative plane.</param>
        /// <param name="mark">The requested symbol.</param>
        /// <returns>Distance in normalized texture units.</returns>
        private static float Rune(Vector2 uv, int mark)
        {
            if (mark == HatchCircleIndex)
            {
                return Mathf.Abs(uv.magnitude - HatchCircleRadius);
            }

            if (mark == HatchCrossIndex)
            {
                uv = new Vector2(uv.x + uv.y, uv.x - uv.y) * HatchDiagonal;
            }

            Vector2 absolute = new(Mathf.Abs(uv.x), Mathf.Abs(uv.y));
            float along = Mathf.Max(absolute.x, absolute.y);
            float across = Mathf.Min(absolute.x, absolute.y);
            return new Vector2(
                Mathf.Max(0f, along - HatchArmLength),
                across
            ).magnitude;
        }

        /// <summary>
        /// Writes and imports a tangent-space slate normal map.
        /// </summary>
        /// <param name="mark">The unique engraving index.</param>
        /// <param name="relief">Height of the grain and carved groove.</param>
        /// <returns>The imported normal texture.</returns>
        private static Texture2D BakeNormal(int mark, float[] relief)
        {
            Texture2D image = Map(HatchNormalMap, true);
            Color[] pixels = new Color[relief.Length];
            int last = HatchResolution - 1;
            for (int y = 0; y < HatchResolution; y++)
            {
                for (int x = 0; x < HatchResolution; x++)
                {
                    int index = (y * HatchResolution) + x;
                    int east = (y * HatchResolution) + Mathf.Min(x + 1, last);
                    int north = (Mathf.Min(y + 1, last) * HatchResolution) + x;
                    Vector3 n = new(
                        (relief[index] - relief[east]) * HatchSlope,
                        (relief[index] - relief[north]) * HatchSlope,
                        1f
                    );
                    n = (n.normalized + Vector3.one) * UnitConstants.Half;
                    pixels[index] = new Color(n.x, n.y, n.z);
                }
            }

            image.SetPixels(pixels);
            image.Apply();
            string path =
                HatchMaterials
                + HatchReliefFolder
                + HatchNames[mark]
                + HatchNormalSuffix;
            File.WriteAllBytes(path, image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
            AssetDatabase.ImportAsset(path);
            AssetImporter asset = AssetImporter.GetAtPath(path);
            TextureImporter importer = (TextureImporter)asset;
            importer.textureType = TextureImporterType.NormalMap;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Estimates the depth of a worn incision.</summary>
        /// <param name="rune">Distance to the engraved stroke.</param>
        /// <returns>Normalized groove depth.</returns>
        private static float Cut(float rune) =>
            1f - Mathf.SmoothStep(0f, 1f, rune / HatchRuneBevel);

        /// <summary>Builds grain from slate strata and stone pores.</summary>
        /// <param name="uv">Point in the surface.</param>
        /// <returns>Relative material height.</returns>
        private static float SlateHeight(Vector2 uv)
        {
            float grain = Mathf.PerlinNoise(
                HatchGrainSeed + (uv.x * HatchGrain),
                HatchGrainSeed + (uv.y * HatchGrain)
            );
            float patina = Mathf.PerlinNoise(
                HatchGrainSeed + (uv.x * HatchPatina),
                HatchGrainSeed + (uv.y * HatchPatina)
            );
            float layer = Mathf.Sin((uv.y + patina) * SlateLayers);
            return (grain * SlateGrainHeight) + (layer * SlatePatinaHeight);
        }

        /// <summary>
        /// Shades stone and the traces left by the chiseling.
        /// </summary>
        /// <param name="uv">Point in the center-relative plane.</param>
        /// <param name="rune">Distance to the symbol stroke.</param>
        /// <param name="height">Raised stony grain.</param>
        /// <returns>The diffuse limestone color.</returns>
        private static Color SurfaceColor(Vector2 uv, float rune, float height)
        {
            float variation = Mathf.InverseLerp(
                -SlatePatinaHeight,
                SlatePatinaHeight + SlateGrainHeight,
                height
            );
            Color slate = Color.Lerp(HatchTarnish, HatchCopper, variation);
            float margin = Mathf.Max(Mathf.Abs(uv.x), Mathf.Abs(uv.y));
            if (Mathf.Abs(margin - HatchRim) < HatchRimWidth)
            {
                return Color.Lerp(HatchChiselShadow, slate, variation);
            }

            return Color.Lerp(slate, HatchChiselShadow, Cut(rune));
        }
    }
}
