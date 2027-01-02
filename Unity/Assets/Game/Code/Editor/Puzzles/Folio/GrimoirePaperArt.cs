namespace Project.Editor
{
    using Project.Interface;
    using TMPro;
    using UnityEditor;
    using UnityEngine;
    using static Project.Editor.Constants.GrimoirePaperAssets;

    /// <summary>
    /// Shares the approved manuscript finish across the room books.
    /// </summary>
    internal static class GrimoirePaperArt
    {
        /// <summary>
        /// Assigns the ink face, colored artwork and matching paper.
        /// </summary>
        /// <param name="view">The authored grimoire canvas.</param>
        internal static void Apply(GrimoireView view)
        {
            ApplyInk(view);
            GrimoireThemeConfig theme = view.Theme;
            Texture2D paper = theme.Parchment ? theme.Parchment : Parchment();
            Material stationary = SalonPuzzleArt.Load<Material>(PaperMaterial);
            stationary.SetTexture(BaseMap, paper);
            stationary.color = theme.Paper;
            stationary.SetFloat(
                Constants.GrimoireModelBuilderConstants.ReceiveShadows,
                1f
            );
            stationary.DisableKeyword(
                Constants.GrimoireModelBuilderConstants.RECEIVESHADOWSOFF
            );
            EditorUtility.SetDirty(stationary);
            Material turning = SalonPuzzleArt.Load<Material>(MovingMaterial);
            turning.SetTexture(MovingPaper, paper);
            turning.SetColor(PaperTint, stationary.color);
            EditorUtility.SetDirty(turning);
        }

        /// <summary>Returns the oak with the standard dissolve mask.</summary>
        /// <returns>The baked texture shared by wood surfaces.</returns>
        internal static Texture2D Oak() =>
            Finish(OakSource, OakTexture, OakTextureSize);

        /// <summary>Returns the default physical parchment.</summary>
        /// <returns>The parchment with its dissolve mask.</returns>
        internal static Texture2D Parchment() =>
            Finish(Source, PaperTexture, TextureSize);

        /// <summary>Applies the gothic and roman faces to the book.</summary>
        /// <param name="view">The authored grimoire canvas.</param>
        internal static void ApplyInk(GrimoireView view)
        {
            GrimoireThemeConfig theme = GrimoireThemeAuthoring.Load();
            TMP_FontAsset heading = theme.Title
                ? theme.Title
                : GrimoireSceneInstaller.FontAsset(GothicFace);
            TMP_FontAsset body = theme.Body
                ? theme.Body
                : GrimoireSceneInstaller.FontAsset(RomanFace);
            FinishInk(heading);
            FinishInk(body);
            Material iron = GrimoireModelBuilder.ButtonMetal;
            if (iron)
            {
                iron.color = theme.Metal;
                EditorUtility.SetDirty(iron);
            }

            view.Configure(
                heading,
                body,
                GrimoireModelBuilder.ButtonMesh,
                iron,
                GrimoireModelBuilder.ButtonPrimary
            );
            view.SetPaperArt(
                SalonPuzzleArt.Load<Texture2D>(MenuDrawings),
                SalonPuzzleArt.Load<Texture2D>(Drawings)
            );
            view.SetTheme(theme);
            GrimoireProp prop = view.GetComponentInParent<GrimoireProp>(true);
            if (prop)
            {
                prop.SetTheme(theme);
                EditorUtility.SetDirty(prop);
            }

            EditorUtility.SetDirty(view);
        }

        /// <summary>Improves distance-field legibility on parchment.</summary>
        /// <param name="ink">The font face used on the book.</param>
        private static void FinishInk(TMP_FontAsset ink)
        {
            Material inkMaterial = ink ? ink.material : null;
            if (
                inkMaterial
                && inkMaterial.HasProperty(InkDilate)
                && inkMaterial.HasProperty(InkSharpness)
            )
            {
                inkMaterial.SetFloat(InkDilate, FaceDilation);
                inkMaterial.SetFloat(InkSharpness, EdgeSharpness);
                EditorUtility.SetDirty(inkMaterial);
            }
        }

        /// <summary>Pairs the diffuse scan with the dissolve mask.</summary>
        /// <param name="sourcePath">The diffuse scan.</param>
        /// <param name="output">The persistent texture path.</param>
        /// <param name="textureSize">Maximum import dimension.</param>
        /// <returns>The baked texture preserving the original color.</returns>
        private static Texture2D Finish(
            string sourcePath,
            string output,
            int textureSize
        )
        {
            Texture2D paper = AssetDatabase.LoadAssetAtPath<Texture2D>(output);
            if (paper)
            {
                return paper;
            }

            TextureImporter importer =
                AssetImporter.GetAtPath(sourcePath) as TextureImporter;
            importer.isReadable = true;
            importer.maxTextureSize = textureSize;
            importer.npotScale = TextureImporterNPOTScale.ToNearest;
            importer.SaveAndReimport();
            Texture2D source = SalonPuzzleArt.Load<Texture2D>(sourcePath);
            int size = source.width;
            Color32[] pixels = source.GetPixels32();
            paper = new Texture2D(
                size,
                source.height,
                TextureFormat.RGBA32,
                true
            )
            {
                name = System.IO.Path.GetFileNameWithoutExtension(output),
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            for (int i = 0; i < pixels.Length; i++)
            {
                float noise = Mathf.PerlinNoise(
                    (i % size) * DissolveGrain,
                    (i / size) * DissolveGrain
                );
                float opacity = Mathf.Clamp01(noise * DissolveContrast);
                pixels[i].a = (byte)Mathf.RoundToInt(byte.MaxValue * opacity);
            }

            paper.SetPixels32(pixels);
            paper.Apply(true, true);
            AssetDatabase.CreateAsset(paper, output);
            importer.isReadable = false;
            importer.SaveAndReimport();
            return paper;
        }
    }
}
