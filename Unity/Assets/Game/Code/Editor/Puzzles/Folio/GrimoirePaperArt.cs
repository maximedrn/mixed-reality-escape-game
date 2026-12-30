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
            TMP_FontAsset ink = GrimoireSceneInstaller.FontAsset(
                Handwriting,
                FontFamily
            );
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

            view.SetPaperArt(ink, SalonPuzzleArt.Load<Texture2D>(Drawings));
            EditorUtility.SetDirty(view);
            Texture2D paper = Finish();
            Material stationary = SalonPuzzleArt.Load<Material>(PaperMaterial);
            stationary.SetTexture(BaseMap, paper);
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

        /// <summary>
        /// Pairs the approved paper grain with the dissolve mask.
        /// </summary>
        /// <returns>
        /// Persistent RGBA paper texture read by both leaf materials.
        /// </returns>
        private static Texture2D Finish()
        {
            Texture2D paper = AssetDatabase.LoadAssetAtPath<Texture2D>(
                PaperTexture
            );
            if (paper)
            {
                return paper;
            }

            TextureImporter importer =
                AssetImporter.GetAtPath(Source) as TextureImporter;
            importer.isReadable = true;
            importer.maxTextureSize = TextureSize;
            importer.npotScale = TextureImporterNPOTScale.ToNearest;
            importer.SaveAndReimport();
            Texture2D source = SalonPuzzleArt.Load<Texture2D>(Source);
            int size = source.width;
            Color32[] pixels = source.GetPixels32();
            paper = new Texture2D(
                size,
                source.height,
                TextureFormat.RGBA32,
                true
            )
            {
                name = nameof(PaperTexture),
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
            AssetDatabase.CreateAsset(paper, PaperTexture);
            importer.isReadable = false;
            importer.SaveAndReimport();
            return paper;
        }
    }
}
