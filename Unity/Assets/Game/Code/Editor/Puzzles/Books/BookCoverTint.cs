namespace Project.Editor
{
    using UnityEditor;
    using UnityEngine;
    using static Project.Editor.Constants.BookcaseDisplayLayout;
    using static Project.Editor.Constants.EscapeSetLayout;
    using static Project.Editor.Constants.RoomDecorationConstants;
    using FurnitureArt = Project.Editor.Constants.FurnitureAssetsConstants;
    using GrimoireArt = Project.Editor.Constants.GrimoireModelBuilderConstants;

    /// <summary>Shares colored variants of the original book atlas.</summary>
    internal static class BookCoverTint
    {
        private static Texture2D _pores;

        /// <summary>
        /// Applies the selected cover while preserving texture UVs.
        /// </summary>
        /// <param name="book">The fitted catalog model.</param>
        /// <param name="index">Its palette entry.</param>
        internal static void Apply(Transform book, int index)
        {
            MeshRenderer renderer = book.GetComponentInChildren<MeshRenderer>();
            Material original = renderer.sharedMaterial;
            if (!_pores)
            {
                _pores = AssetDatabase.LoadAssetAtPath<Texture2D>(
                    ArtAssetPaths.GrimoireTexture(
                        GrimoireArt.LeatherPoresDissolve
                    )
                );
            }

            (string name, Color tint, string folder) = BookBindings[index];
            string path =
                BookTintFolder + folder + Book + name + MaterialSuffix;
            Material variant = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!variant)
            {
                variant = new Material(original)
                {
                    name = System.IO.Path.GetFileNameWithoutExtension(path),
                };
                ArtAssetPaths.EnsureParent(path);
                AssetDatabase.CreateAsset(variant, path);
            }

            Bounds bounds = renderer
                .GetComponent<MeshFilter>()
                .sharedMesh.bounds;
            Vector4 bindingFrame = new(
                bounds.max.z,
                1f / bounds.size.z,
                bounds.max.x,
                1f / bounds.size.x
            );
            ApplyPigment(
                variant,
                original,
                tint,
                bindingFrame,
                index != CabinetDecorTint
            );
            renderer.sharedMaterial = variant;
        }

        /// <summary>Shares the original atlas and surface between all the volumes.</summary>
        /// <param name="variant">The shared visible book surface.</param>
        /// <param name="original">Source textures and grain.</param>
        /// <param name="pigment">The color printed in the grimoire.</param>
        /// <param name="bindingFrame">Spine highs and inverse extents.</param>
        /// <param name="dyed">Whether this is a playable color.</param>
        private static void ApplyPigment(
            Material variant,
            Material original,
            Color pigment,
            Vector4 bindingFrame,
            bool dyed
        )
        {
            Texture grain = original.GetTexture(CabinetImportedNormal);
            Texture atlas = original.GetTexture(CabinetImportedAtlas);
            float dye = dyed ? 1f : 0f;
            if (
                variant.shader.name == CabinetLeatherShader
                && variant.GetColor(CabinetPigment) == pigment
                && variant.GetVector(CabinetBindingFrame) == bindingFrame
                && variant.GetTexture(FurnitureArt.BumpMap) == grain
                && variant.GetTexture(FurnitureArt.BaseMap) == atlas
                && variant.GetTexture(CabinetLeatherPores) == _pores
                && Mathf.Approximately(variant.GetFloat(CabinetDye), dye)
                && Mathf.Approximately(
                    variant.GetFloat(CabinetBounce),
                    CabinetPigmentBounce
                )
            )
            {
                return;
            }

            variant.shader = Shader.Find(CabinetLeatherShader);
            variant.SetTexture(FurnitureArt.BaseMap, atlas);
            variant.SetTexture(FurnitureArt.BumpMap, grain);
            variant.SetTexture(CabinetLeatherPores, _pores);
            variant.SetColor(CabinetPigment, pigment);
            variant.SetVector(CabinetBindingFrame, bindingFrame);
            variant.SetFloat(CabinetDye, dye);
            variant.SetFloat(CabinetBounce, CabinetPigmentBounce);
            EditorUtility.SetDirty(variant);
        }
    }
}
