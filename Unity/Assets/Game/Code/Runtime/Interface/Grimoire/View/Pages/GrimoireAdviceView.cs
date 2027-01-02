namespace Project.Interface
{
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;
    using static Project.Interface.Constants.GrimoireOpeningLayout;

    /// <summary>Reusable illustrated advice on the left leaf.</summary>
    public sealed class GrimoireAdviceView : MonoBehaviour
    {
        [SerializeField]
        private TMP_Text _heading;

        [SerializeField]
        private TMP_Text _pinchCaption;

        [SerializeField]
        private TMP_Text _bookCaption;

        [SerializeField]
        private TMP_Text _keyCaption;

        [SerializeField]
        private Image _pinch;

        [SerializeField]
        private Image _book;

        [SerializeField]
        private Image _key;

#if UNITY_EDITOR
        /// <summary>Authors the anchored layout of the shared prefab.</summary>
        public void BuildLayout()
        {
            this._heading = this.Place<TextMeshProUGUI>(
                nameof(TipsTitle),
                TipsTitle
            );
            this._pinchCaption = this.Place<TextMeshProUGUI>(
                nameof(PinchText),
                PinchText
            );
            this._bookCaption = this.Place<TextMeshProUGUI>(
                nameof(BookText),
                BookText
            );
            this._keyCaption = this.Place<TextMeshProUGUI>(
                nameof(KeyText),
                KeyText
            );
            this._pinch = this.Place<Image>(nameof(PinchArt), PinchArt);
            this._book = this.Place<Image>(nameof(BookArt), BookArt);
            this._key = this.Place<Image>(nameof(KeyArt), KeyArt);
        }
#endif

        /// <summary>
        /// Prints the current translations and themed artwork.
        /// </summary>
        /// <param name="theme">Theme chosen by the author.</param>
        internal void Print(GrimoireThemeConfig theme)
        {
            PaintText(
                this._heading,
                TextId.Menu_TipsTitle,
                theme.Title,
                theme.TitleSize,
                theme,
                TextAlignmentOptions.Center
            );
            PaintText(
                this._pinchCaption,
                TextId.Menu_TipPinch,
                theme.Body,
                theme.BodySize,
                theme,
                TextAlignmentOptions.MidlineLeft
            );
            PaintText(
                this._bookCaption,
                TextId.Menu_TipBooks,
                theme.Body,
                theme.BodySize,
                theme,
                TextAlignmentOptions.MidlineLeft
            );
            PaintText(
                this._keyCaption,
                TextId.Menu_TipKeys,
                theme.Body,
                theme.BodySize,
                theme,
                TextAlignmentOptions.MidlineLeft
            );
            PaintImage(this._pinch, theme.Pinch);
            PaintImage(this._book, theme.Book);
            PaintImage(this._key, theme.Key);
        }

        /// <summary>Formats one advice caption.</summary>
        /// <param name="text">The anchored text component.</param>
        /// <param name="id">Localized advice identifier.</param>
        /// <param name="font">Font for this label.</param>
        /// <param name="size">Maximum label size.</param>
        /// <param name="theme">The current book theme.</param>
        /// <param name="alignment">Placement of text inside its bounds.</param>
        private static void PaintText(
            TMP_Text text,
            TextId id,
            TMP_FontAsset font,
            int size,
            GrimoireThemeConfig theme,
            TextAlignmentOptions alignment
        )
        {
            text.font = font ? font : TMP_Settings.defaultFontAsset;
            text.text = GameConfiguration.Text(id);
            text.color = theme.Ink;
            text.alignment = alignment;
            text.enableAutoSizing = true;
            text.fontSizeMax = size;
            text.fontSizeMin = Mathf.Min(theme.MinSize, size);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Truncate;
            text.richText = false;
        }

        /// <summary>
        /// Places a sprite while preserving its drawing ratio.
        /// </summary>
        /// <param name="image">The anchored illustration.</param>
        /// <param name="sprite">The optional ink drawing.</param>
        private static void PaintImage(Image image, Sprite sprite)
        {
            image.sprite = sprite;
            image.preserveAspect = true;
            image.enabled = sprite;
        }

#if UNITY_EDITOR
        /// <summary>
        /// Builds a non-interactive anchored illustration or label.
        /// </summary>
        /// <typeparam name="T">Kind of graphic to anchor.</typeparam>
        /// <param name="name">Name inside the reusable prefab.</param>
        /// <param name="layout">Position on the normalized spread.</param>
        /// <returns>The new anchored graphic.</returns>
        private T Place<T>(
            string name,
            (float X, float Y, float W, float H) layout
        )
            where T : Graphic
        {
            GameObject item = new(name, typeof(RectTransform), typeof(T));
            RectTransform rect = (RectTransform)item.transform;
            rect.SetParent(this.transform, false);
            Vector2 centre = new(
                layout.X + UnitConstants.Half,
                layout.Y + UnitConstants.Half
            );
            Vector2 half = new(
                layout.W * UnitConstants.Half,
                layout.H * UnitConstants.Half
            );
            rect.anchorMin = centre - half;
            rect.anchorMax = centre + half;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            T graphic = item.GetComponent<T>();
            graphic.raycastTarget = false;
            return graphic;
        }
#endif
    }
}
