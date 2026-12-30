namespace Project.Editor
{
    using UnityEditor;
    using UnityEngine;
    using static Project.Editor.Constants.EscapeSetLayout;
    using static Project.Editor.Constants.PropPresentationConstants;
    using static Project.Editor.Constants.RoomDecorationConstants;

    /// <summary>Shares colored variants of the original book atlas.</summary>
    internal static class BookCoverTint
    {
        /// <summary>
        /// Applies the selected cover while preserving texture UVs.
        /// </summary>
        /// <param name="book">The fitted catalog model.</param>
        /// <param name="index">Its palette entry.</param>
        internal static void Apply(Transform book, int index)
        {
            MeshRenderer renderer = book.GetComponentInChildren<MeshRenderer>();
            Material original = renderer.sharedMaterial;
            (string name, Color tint, string folder) = BookBindings[index];
            string path =
                BookTintFolder + folder + Book + name + MaterialSuffix;
            Material variant = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!variant)
            {
                variant = new Material(original);
                string color = variant.HasProperty(ImportedBaseColor)
                    ? ImportedBaseColor
                    : BaseColor;
                variant.SetColor(
                    color,
                    Color.Lerp(Color.white, tint, BookTintStrength)
                );
                ArtAssetPaths.EnsureParent(path);
                AssetDatabase.CreateAsset(variant, path);
            }

            renderer.sharedMaterial = variant;
        }
    }
}
