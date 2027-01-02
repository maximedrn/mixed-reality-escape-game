namespace Project.Editor
{
    using Project.Editor.Constants;
    using Project.Interface;
    using TMPro;
    using UnityEditor;
    using UnityEngine;
    using static Project.Editor.Constants.GrimoireThemePaths;

    /// <summary>
    /// Creates the default theme while preserving artist choices.
    /// </summary>
    internal static class GrimoireThemeAuthoring
    {
        /// <summary>
        /// Resolves the shared theme for an authored grimoire.
        /// </summary>
        /// <returns>The persistent theme asset.</returns>
        internal static GrimoireThemeConfig Load()
        {
            GrimoireThemeConfig theme =
                AssetDatabase.LoadAssetAtPath<GrimoireThemeConfig>(Theme);
            if (theme)
            {
                return theme;
            }

            ArtAssetPaths.EnsureParent(Theme);
            theme = ScriptableObject.CreateInstance<GrimoireThemeConfig>();
            AssetDatabase.CreateAsset(theme, Theme);
            AuthorTypography(theme);
            Texture2D engravings = AssetDatabase.LoadAssetAtPath<Texture2D>(
                GrimoirePaperAssets.MenuDrawings
            );
            theme.AuthorArtwork(
                WholeSprite(theme, Logo, nameof(Logo)),
                WholeSprite(theme, Border, nameof(Border)),
                GrimoirePaperArt.Parchment(),
                LoadAdvice(),
                AtlasSprite(theme, engravings, Pinch, nameof(Pinch)),
                AtlasSprite(theme, engravings, Book, nameof(Book)),
                AtlasSprite(theme, engravings, Key, nameof(Key))
            );
            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
            return theme;
        }

        /// <summary>
        /// Connects existing SDF fonts and creates button ink.
        /// </summary>
        /// <param name="theme">Theme being authored.</param>
        private static void AuthorTypography(GrimoireThemeConfig theme)
        {
            TMP_FontAsset title = GrimoireSceneInstaller.FontAsset(
                GrimoirePaperAssets.GothicFace
            );
            TMP_FontAsset roman = GrimoireSceneInstaller.FontAsset(
                GrimoirePaperAssets.RomanFace
            );
            TMP_FontAsset subtitle = GrimoireSceneInstaller.FontAsset(
                SubtitleFont
            );
            Material ink = new(title.material) { name = ButtonInk };
            ink.SetColor(OutlineColor, theme.Ink);
            ink.SetFloat(OutlineWidth, theme.Outline);
            AssetDatabase.AddObjectToAsset(ink, theme);
            theme.AuthorTypography(title, title, roman, subtitle, ink);
        }

        /// <summary>Creates the reusable opening advice once.</summary>
        /// <returns>The advice component from the prefab.</returns>
        private static GrimoireAdviceView LoadAdvice()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                Advice
            );
            if (!prefab)
            {
                ArtAssetPaths.EnsureParent(Advice);
                GameObject root = new(
                    nameof(GrimoireAdviceView),
                    typeof(RectTransform),
                    typeof(GrimoireAdviceView)
                );
                root.GetComponent<GrimoireAdviceView>().BuildLayout();
                prefab = PrefabUtility.SaveAsPrefabAsset(root, Advice);
                Object.DestroyImmediate(root);
            }

            return prefab.GetComponent<GrimoireAdviceView>();
        }

        /// <summary>
        /// Uses the whole image for a title or border sprite.
        /// </summary>
        /// <param name="theme">Asset owning the generated sprite.</param>
        /// <param name="path">Path of the source PNG.</param>
        /// <param name="name">Name inside the theme asset.</param>
        /// <returns>A sprite when the image is present.</returns>
        private static Sprite WholeSprite(
            GrimoireThemeConfig theme,
            string path,
            string name
        ) =>
            AtlasSprite(
                theme,
                AssetDatabase.LoadAssetAtPath<Texture2D>(path),
                new Rect(Vector2.zero, Vector2.one),
                name
            );

        /// <summary>
        /// Saves one atlas rectangle as a prefab-ready sprite.
        /// </summary>
        /// <param name="theme">Asset owning the generated sprite.</param>
        /// <param name="source">Imported image.</param>
        /// <param name="region">Normalized UV bounds.</param>
        /// <param name="name">Name inside the theme asset.</param>
        /// <returns>A sprite when the image is present.</returns>
        private static Sprite AtlasSprite(
            GrimoireThemeConfig theme,
            Texture2D source,
            Rect region,
            string name
        )
        {
            if (!source)
            {
                return null;
            }

            Vector2 size = new(source.width, source.height);
            Rect pixels = new(
                Vector2.Scale(region.position, size),
                Vector2.Scale(region.size, size)
            );
            Sprite sprite = Sprite.Create(source, pixels, Vector2.zero);
            sprite.name = name;
            AssetDatabase.AddObjectToAsset(sprite, theme);
            return sprite;
        }
    }
}
