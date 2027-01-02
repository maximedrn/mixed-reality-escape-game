namespace Project.Interface
{
    using TMPro;
    using UnityEngine;
    using Defaults = Project.Interface.Constants.GrimoireThemeDefaults;

    /// <summary>
    /// Shared presentation settings for the physical grimoires.
    /// </summary>
    [CreateAssetMenu(
        menuName = Defaults.AssetMenu,
        fileName = Defaults.AssetName
    )]
    public sealed class GrimoireThemeConfig : ScriptableObject
    {
        [SerializeField]
        private TMP_FontAsset _title;

        [SerializeField]
        private TMP_FontAsset _buttons;

        [SerializeField]
        private TMP_FontAsset _body;

        [SerializeField]
        private TMP_FontAsset _subtitle;

        [SerializeField]
        private Material _buttonInk;

        [SerializeField]
        private Color _ink = Defaults.Ink;

        [SerializeField]
        private Color _ivory = Defaults.Ivory;

        [SerializeField]
        private Color _hover = Defaults.Amber;

        [SerializeField]
        private Color _pressed = Defaults.Pressed;

        [SerializeField]
        private Color _metal = Defaults.Iron;

        [SerializeField]
        private Color _disabled = Defaults.Disabled;

        [SerializeField]
        private Color _paper = Defaults.Parchment;

        [SerializeField]
        private int _titleSize = Defaults.TitleSize;

        [SerializeField]
        private int _bodySize = Defaults.BodySize;

        [SerializeField]
        private int _buttonSize = Defaults.ButtonSize;

        [SerializeField]
        private int _subtitleSize = Defaults.SubtitleSize;

        [SerializeField]
        private int _minSize = Defaults.MinimumSize;

        [SerializeField]
        private float _outline = Defaults.OutlineWidth;

        [SerializeField]
        private float _canvasDensity = Defaults.CanvasDensity;

        [SerializeField]
        private float _hoverScale = Defaults.HoverScale;

        [SerializeField]
        private float _pressedScale = Defaults.PressedScale;

        [SerializeField]
        private Sprite _logo;

        [SerializeField]
        private Sprite _border;

        [SerializeField]
        private Texture2D _parchment;

        [SerializeField]
        private GrimoireAdviceView _advice;

        [SerializeField]
        private Sprite _pinch;

        [SerializeField]
        private Sprite _book;

        [SerializeField]
        private Sprite _key;

        [SerializeField]
        private AudioClip _hoverSound;

        [SerializeField]
        private AudioClip _clickSound;

        [SerializeField]
        private AudioClip _pageSound;

        [SerializeField]
        private AudioClip _difficultySound;

        /// <summary>Gets the gothic title face.</summary>
        public TMP_FontAsset Title => this._title;

        /// <summary>Gets the display face used for button captions.</summary>
        public TMP_FontAsset Buttons => this._buttons;

        /// <summary>Gets the body face used for advice and counters.</summary>
        public TMP_FontAsset Body => this._body;

        /// <summary>Gets the face used for session headings.</summary>
        public TMP_FontAsset Subtitle => this._subtitle;

        /// <summary>Gets the shared outlined button font material.</summary>
        public Material ButtonInk => this._buttonInk;

        /// <summary>Gets the color of ink on parchment.</summary>
        public Color Ink => this._ink;

        /// <summary>Gets the color of text over wood.</summary>
        public Color Ivory => this._ivory;

        /// <summary>Gets the highlight when pointing.</summary>
        public Color Hover => this._hover;

        /// <summary>Gets the stronger highlight when pressing.</summary>
        public Color Pressed => this._pressed;

        /// <summary>Gets the finish for the sculpted metal.</summary>
        public Color Metal => this._metal;

        /// <summary>Gets the muted text color for disabled actions.</summary>
        public Color Disabled => this._disabled;

        /// <summary>Gets the material tint of the parchment.</summary>
        public Color Paper => this._paper;

        /// <summary>Gets the normal gothic title size.</summary>
        public int TitleSize => this._titleSize;

        /// <summary>Gets the normal roman text size.</summary>
        public int BodySize => this._bodySize;

        /// <summary>Gets the normal interactive caption size.</summary>
        public int ButtonSize => this._buttonSize;

        /// <summary>Gets the size of secondary headings.</summary>
        public int SubtitleSize => this._subtitleSize;

        /// <summary>Gets the minimum size for fitted lettering.</summary>
        public int MinSize => this._minSize;

        /// <summary>
        /// Gets the outline width for the editor font preset.
        /// </summary>
        public float Outline => this._outline;

        /// <summary>Gets the world-space canvas density.</summary>
        public float CanvasDensity => this._canvasDensity;

        /// <summary>Gets the scale of a pointed-at control.</summary>
        public float HoverScale => this._hoverScale;

        /// <summary>Gets the scale of a pressed control.</summary>
        public float PressedScale => this._pressedScale;

        /// <summary>Gets the optional transparent title sprite.</summary>
        public Sprite Logo => this._logo;

        /// <summary>Gets the ornament overlay for the two leaves.</summary>
        public Sprite Border => this._border;

        /// <summary>
        /// Gets the optional paper texture for the 3D leaves.
        /// </summary>
        public Texture2D Parchment => this._parchment;

        /// <summary>
        /// Gets the advice block shared by the opening spreads.
        /// </summary>
        public GrimoireAdviceView Advice => this._advice;

        /// <summary>Gets the pinch engraving.</summary>
        public Sprite Pinch => this._pinch;

        /// <summary>Gets the clue book engraving.</summary>
        public Sprite Book => this._book;

        /// <summary>Gets the locked door engraving.</summary>
        public Sprite Key => this._key;

        /// <summary>Gets the optional pointing sound.</summary>
        public AudioClip HoverSound => this._hoverSound;

        /// <summary>Gets the optional press sound.</summary>
        public AudioClip ClickSound =>
            this._clickSound ? this._clickSound : GrimoireFoley.Press;

        /// <summary>Gets the optional page turn sound.</summary>
        public AudioClip PageSound =>
            this._pageSound ? this._pageSound : GrimoireFoley.Page;

        /// <summary>Gets the optional difficulty change sound.</summary>
        public AudioClip DifficultySound => this._difficultySound;

#if UNITY_EDITOR
        /// <summary>Sets the initial SDF assets for a new theme.</summary>
        /// <param name="title">Gothic display face.</param>
        /// <param name="buttons">Face for the button labels.</param>
        /// <param name="body">Roman text face.</param>
        /// <param name="subtitle">Face for uppercase headings.</param>
        /// <param name="ink">Shared button material preset.</param>
        public void AuthorTypography(
            TMP_FontAsset title,
            TMP_FontAsset buttons,
            TMP_FontAsset body,
            TMP_FontAsset subtitle,
            Material ink
        )
        {
            this._title = title;
            this._buttons = buttons;
            this._body = body;
            this._subtitle = subtitle;
            this._buttonInk = ink;
        }

        /// <summary>Sets the initial artwork for a new theme.</summary>
        /// <param name="logo">Transparent title design.</param>
        /// <param name="border">Double-page ornament.</param>
        /// <param name="parchment">
        /// Diffuse parchment with dissolve alpha.
        /// </param>
        /// <param name="advice">Opening spread prefab.</param>
        /// <param name="pinch">Illustrated pinch gesture.</param>
        /// <param name="book">Illustrated clue book.</param>
        /// <param name="key">Illustrated door key.</param>
        public void AuthorArtwork(
            Sprite logo,
            Sprite border,
            Texture2D parchment,
            GrimoireAdviceView advice,
            Sprite pinch,
            Sprite book,
            Sprite key
        )
        {
            this._logo = logo;
            this._border = border;
            this._parchment = parchment;
            this._advice = advice;
            this._pinch = pinch;
            this._book = book;
            this._key = key;
        }
#endif
    }
}
