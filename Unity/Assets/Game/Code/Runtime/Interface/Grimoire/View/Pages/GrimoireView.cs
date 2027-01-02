namespace Project.Interface
{
    using System;
    using System.Collections.Generic;
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using Project.Interface.Constants;
    using Project.Puzzles;
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;

    /// <summary>Manages grimoire view data and behavior.</summary>
    [RequireComponent(typeof(Canvas))]
    public sealed class GrimoireView : MonoBehaviour
    {
        /// <summary>Stores the HUD canvas size.</summary>
        public static readonly Vector2 HudCanvasSize = new(
            GrimoireViewConstants.HudCanvasSizeHudCanvasSize,
            GrimoireViewConstants.HudCanvasSizeHudCanvasSize
        );

        private readonly List<GameObject> _hiddenForTurn = new();
        private readonly List<GameObject> _underlyingControls = new();
        private readonly GrimoireButtonMaterialFactory _buttonMaterials = new();
        private bool _handInteracting;

        [SerializeField]
        private TMP_FontAsset _headingFont;

        [SerializeField]
        private TMP_FontAsset _bodyFont;

        [SerializeField]
        private Texture2D _menuArt;

        [SerializeField]
        private GrimoireThemeConfig _theme;

        private AudioSource _themeAudio;

        [SerializeField]
        private Texture2D _alchemyArt;
        private Texture2D _bookTrialArt;
        private Material _bookTrialPigment;

        [SerializeField]
        private Mesh _buttonMesh;

        [SerializeField]
        private Material _buttonMetal;

        [SerializeField]
        private Material _buttonPrimary;

        [SerializeField]
        private RectTransform _page;
        private RectTransform _retainedPage;
        private int _outgoingSide;
        private bool _revealedUnderlying;
        private bool _concealedOld;
        private bool _compactHud;
        private bool _highContrast;
        private Vector2 _referenceSize;

        /// <summary>Gets the current page.</summary>
        public RectTransform CurrentPage => this._page;

        /// <summary>Gets the design dimensions of the page.</summary>
        public Vector2 PageSize => this._referenceSize;

        /// <summary>Gets the canvas.</summary>
        public Canvas Canvas => this.GetComponent<Canvas>();

        /// <summary>
        /// Gets the editable presentation asset for this book.
        /// </summary>
        public GrimoireThemeConfig Theme => this._theme;

        /// <summary>Gets a value indicating whether interacting.</summary>
        public bool IsInteracting => this._handInteracting;

        /// <summary>Gets a value indicating whether visible.</summary>
        public bool IsVisible => this.gameObject.activeSelf;

        /// <summary>Gets the ink.</summary>
        private static Color Ink =>
            new(
                GameConfiguration.Float(SettingId.Ui_Colors_Ink_R),
                GameConfiguration.Float(SettingId.Ui_Colors_Ink_G),
                GameConfiguration.Float(SettingId.Ui_Colors_Ink_B)
            );

        /// <summary>Gets the gold.</summary>
        private static Color Gold =>
            new(
                GameConfiguration.Float(SettingId.Ui_Colors_Gold_R),
                GameConfiguration.Float(SettingId.Ui_Colors_Gold_G),
                GameConfiguration.Float(SettingId.Ui_Colors_Gold_B)
            );

        /// <summary>Gets the ivory.</summary>
        private static Color Ivory =>
            new(
                GameConfiguration.Float(SettingId.Ui_Colors_Ivory_R),
                GameConfiguration.Float(SettingId.Ui_Colors_Ivory_G),
                GameConfiguration.Float(SettingId.Ui_Colors_Ivory_B)
            );

        /// <summary>Sets meter.</summary>
        /// <param name="fill">The fill.</param>
        /// <param name="value">The value.</param>
        public static void SetMeter(Image fill, float value)
        {
            if (!fill)
            {
                return;
            }

            fill.transform.parent.gameObject.SetActive(value >= 0f);
            fill.rectTransform.anchorMax = new Vector2(
                Mathf.Clamp01(value),
                1f
            );
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax =
                Vector2.zero;
        }

        /// <summary>
        /// Assigns the dependencies and settings used by the grimoire view.
        /// </summary>
        /// <param name="heading">The heading.</param>
        /// <param name="body">The body.</param>
        /// <param name="bevel">The bevel.</param>
        /// <param name="metal">The metal.</param>
        /// <param name="primary">The primary.</param>
        public void Configure(
            TMP_FontAsset heading,
            TMP_FontAsset body,
            Mesh bevel,
            Material metal,
            Material primary
        )
        {
            this._headingFont = heading;
            this._bodyFont = body;
            this._buttonMesh = bevel;
            this._buttonMetal = metal;
            this._buttonPrimary = primary;
        }

        /// <summary>
        /// Registers the illustrations available on the physical pages.
        /// </summary>
        /// <param name="menuArt">Engravings on the opening spread.</param>
        /// <param name="alchemyArt">
        /// The transparent alchemy drawing atlas.
        /// </param>
        public void SetPaperArt(Texture2D menuArt, Texture2D alchemyArt)
        {
            this._menuArt = menuArt;
            this._alchemyArt = alchemyArt;
        }

        /// <summary>
        /// Assigns the book theme and world-space canvas density.
        /// </summary>
        /// <param name="theme">Theme asset for this physical book.</param>
        public void SetTheme(GrimoireThemeConfig theme)
        {
            this._theme = theme;
            if (!theme)
            {
                return;
            }

            CanvasScaler scaler = this.GetComponent<CanvasScaler>();
            if (!scaler)
            {
                scaler = this.gameObject.AddComponent<CanvasScaler>();
            }

            scaler.dynamicPixelsPerUnit = theme.CanvasDensity;
        }

        /// <summary>Computes lock page.</summary>
        /// <param name="locked">Whether to use locked.</param>
        public void LockPage(bool locked)
        {
            CanvasGroup group = this.GetComponent<CanvasGroup>();
            if (!group)
            {
                group = this.gameObject.AddComponent<CanvasGroup>();
            }

            group.interactable = !locked;
            group.blocksRaycasts = !locked;
        }

        /// <summary>Computes retain page.</summary>
        /// <returns>The resulting rect transform.</returns>
        public RectTransform RetainPage()
        {
            this.FinishTurn();
            this._retainedPage = this._page;
            return this._retainedPage;
        }

        /// <summary>Shows turn sides.</summary>
        /// <param name="reverse">Whether the operation runs in reverse.</param>
        public void ShowTurnSides(bool reverse)
        {
            this._outgoingSide = reverse ? -1 : 1;
            this._revealedUnderlying = false;
            this._concealedOld = false;
            HideSide(this._retainedPage, this._outgoingSide, null);
            HideSide(this._page, -this._outgoingSide, this._hiddenForTurn);
            HideSide(this._page, this._outgoingSide, this._underlyingControls);
        }

        /// <summary>Updates turn sides.</summary>
        /// <param name="progress">The progress.</param>
        public void UpdateTurnSides(float progress)
        {
            // At the binding the paper lies flush; reveal the controls
            // underneath only
            // once the turning leaf has lifted beyond their physical thickness.
            if (
                !this._revealedUnderlying
                && progress
                    >= GameConfiguration.Float(
                        SettingId.Ui_View_TurnSides_Value
                    )
            )
            {
                foreach (GameObject child in this._underlyingControls)
                {
                    if (child)
                    {
                        child.SetActive(true);
                    }
                }

                this._underlyingControls.Clear();
                this._revealedUnderlying = true;
            }

            if (
                !this._concealedOld
                && progress
                    >= GameConfiguration.Float(
                        SettingId.Ui_View_TurnSides_Value2
                    )
            )
            {
                HideSide(this._retainedPage, -this._outgoingSide, null);
                this._concealedOld = true;
            }
        }

        /// <summary>Finishes turn.</summary>
        public void FinishTurn()
        {
            foreach (GameObject child in this._hiddenForTurn)
            {
                if (child)
                {
                    child.SetActive(true);
                }
            }

            this._hiddenForTurn.Clear();
            foreach (GameObject child in this._underlyingControls)
            {
                if (child)
                {
                    child.SetActive(true);
                }
            }

            this._underlyingControls.Clear();
            if (this._retainedPage && this._retainedPage != this._page)
            {
                this._retainedPage.gameObject.SetActive(false);
                if (Application.isPlaying)
                {
                    Destroy(this._retainedPage.gameObject);
                }
                else
                {
                    DestroyImmediate(this._retainedPage.gameObject);
                }
            }

            this._retainedPage = null;
        }

        /// <summary>Computes begin.</summary>
        /// <param name="contrast">Whether to use contrast.</param>
        /// <param name="animate">Whether to use animate.</param>
        /// <param name="hud">Whether to use HUD.</param>
        public void Begin(bool contrast, bool animate = true, bool hud = false)
        {
            this._highContrast = contrast;
            this._compactHud = hud;
            RectTransform rect = (RectTransform)this.transform;
            this._referenceSize = hud switch
            {
                true => HudCanvasSize,
                false => new Vector2(
                    GameConfiguration.Integer(
                        SettingId.Ui_View_Begin_SizeDelta_X
                    ),
                    GameConfiguration.Integer(
                        SettingId.Ui_View_Begin_SizeDelta_Y
                    )
                ),
            };
            if (rect.rect.width <= 0f || rect.rect.height <= 0f)
            {
                rect.sizeDelta = this._referenceSize;
            }

            if (this._page && this._page != this._retainedPage)
            {
                this._page.gameObject.SetActive(false);
                if (Application.isPlaying)
                {
                    Destroy(this._page.gameObject);
                }
                else
                {
                    DestroyImmediate(this._page.gameObject);
                }
            }

            this._page = this.Make<RectTransform>(
                rect,
                GrimoireViewConstants.CurrentPage,
                0,
                0,
                this._referenceSize.x,
                this._referenceSize.y
            );
            if (!hud && this._theme && this._theme.Border)
            {
                this.PrintBorder(
                    -GrimoireOpeningLayout.LeafOffset,
                    GrimoireOpeningLayout.BorderLeft
                );
                this.PrintBorder(
                    GrimoireOpeningLayout.LeafOffset,
                    GrimoireOpeningLayout.BorderRight
                );
            }

            if (contrast && !hud)
            {
                foreach (
                    float x in new[]
                    {
                        -GameConfiguration.Float(SettingId.Ui_View_Begin_Value),
                        GameConfiguration.Float(SettingId.Ui_View_Begin_Value2),
                    }
                )
                {
                    Image surface = this.Make<Image>(
                        this._page,
                        GrimoireViewConstants.HighContrastParchment,
                        x,
                        0,
                        GameConfiguration.Integer(
                            SettingId.Ui_View_Begin_Surface
                        ),
                        GameConfiguration.Integer(
                            SettingId.Ui_View_Begin_Surface2
                        )
                    );
                    surface.color = new Color(
                        GameConfiguration.Float(
                            SettingId.Ui_View_Begin_Color_R
                        ),
                        GameConfiguration.Float(
                            SettingId.Ui_View_Begin_Color_G
                        ),
                        GameConfiguration.Float(SettingId.Ui_View_Begin_Color_B)
                    );
                    surface.raycastTarget = false;
                }
            }

            this._handInteracting = false;
        }

        /// <summary>Computes HUD panel at.</summary>
        /// <param name="x">The X coordinate.</param>
        /// <param name="y">The Y coordinate.</param>
        /// <param name="width">The width.</param>
        /// <param name="height">The height.</param>
        public void HudPanelAt(float x, float y, float width, float height)
        {
            Image border = this.Make<Image>(
                this._page,
                GrimoireViewConstants.BronzeEdge,
                x,
                y,
                width,
                height
            );
            border.color = new Color(
                GameConfiguration.Float(SettingId.Ui_View_HudPanelAt_Color_R),
                GameConfiguration.Float(SettingId.Ui_View_HudPanelAt_Color_G),
                GameConfiguration.Float(SettingId.Ui_View_HudPanelAt_Color_B),
                GameConfiguration.Float(SettingId.Ui_View_HudPanelAt_Color_A)
            );
            border.raycastTarget = false;
            float width2 =
                width
                - GameConfiguration.Integer(SettingId.Ui_View_HudPanelAt_Face);
            float height2 =
                height
                - GameConfiguration.Integer(SettingId.Ui_View_HudPanelAt_Face2);
            Image face = this.Make<Image>(
                border.rectTransform,
                GrimoireViewConstants.SmokedLeather,
                0,
                0,
                width2,
                height2
            );
            face.color = this._highContrast switch
            {
                true => new Color(
                    GameConfiguration.Float(
                        SettingId.Ui_View_HudPanelAt_Color_R2
                    ),
                    GameConfiguration.Float(
                        SettingId.Ui_View_HudPanelAt_Color_G2
                    ),
                    GameConfiguration.Float(
                        SettingId.Ui_View_HudPanelAt_Color_B2
                    ),
                    GameConfiguration.Float(
                        SettingId.Ui_View_HudPanelAt_Color_A2
                    )
                ),
                false => new Color(
                    GameConfiguration.Float(
                        SettingId.Ui_View_HudPanelAt_Color_R3
                    ),
                    GameConfiguration.Float(
                        SettingId.Ui_View_HudPanelAt_Color_G3
                    ),
                    GameConfiguration.Float(
                        SettingId.Ui_View_HudPanelAt_Color_B3
                    ),
                    GameConfiguration.Float(
                        SettingId.Ui_View_HudPanelAt_Color_A3
                    )
                ),
            };
            face.raycastTarget = false;
            for (
                int sx = -1;
                sx <= 1;
                sx += GameConfiguration.Integer(SettingId.Ui_View_HudPanelAt_Sx)
            )
            {
                for (
                    int sy = -1;
                    sy <= 1;
                    sy += GameConfiguration.Integer(
                            SettingId.Ui_View_HudPanelAt_Sy
                        )
                )
                {
                    float horizontalInput =
                        sx
                        * (
                            (
                                width
                                * GameConfiguration.Float(
                                    SettingId.Ui_View_HudPanelAt_Horizontal
                                )
                            )
                            - GameConfiguration.Integer(
                                SettingId.Ui_View_HudPanelAt_Horizontal2
                            )
                        );
                    float horizontalInput2 =
                        sy
                        * (
                            (
                                height
                                * GameConfiguration.Float(
                                    SettingId.Ui_View_HudPanelAt_Horizontal3
                                )
                            )
                            - GameConfiguration.Integer(
                                SettingId.Ui_View_HudPanelAt_Horizontal4
                            )
                        );
                    Image horizontal = this.Make<Image>(
                        border.rectTransform,
                        GrimoireViewConstants.GiltCorner,
                        horizontalInput,
                        horizontalInput2,
                        GameConfiguration.Integer(
                            SettingId.Ui_View_HudPanelAt_Horizontal5
                        ),
                        GameConfiguration.Integer(
                            SettingId.Ui_View_HudPanelAt_Horizontal6
                        )
                    );
                    float verticalInput =
                        sx
                        * (
                            (
                                width
                                * GameConfiguration.Float(
                                    SettingId.Ui_View_HudPanelAt_Vertical
                                )
                            )
                            - GameConfiguration.Integer(
                                SettingId.Ui_View_HudPanelAt_Vertical2
                            )
                        );
                    float verticalInput2 =
                        sy
                        * (
                            (
                                height
                                * GameConfiguration.Float(
                                    SettingId.Ui_View_HudPanelAt_Vertical3
                                )
                            )
                            - GameConfiguration.Integer(
                                SettingId.Ui_View_HudPanelAt_Vertical4
                            )
                        );
                    Image vertical = this.Make<Image>(
                        border.rectTransform,
                        GrimoireViewConstants.GiltCorner,
                        verticalInput,
                        verticalInput2,
                        GameConfiguration.Integer(
                            SettingId.Ui_View_HudPanelAt_Vertical5
                        ),
                        GameConfiguration.Integer(
                            SettingId.Ui_View_HudPanelAt_Vertical6
                        )
                    );
                    horizontal.color = vertical.color = Gold;
                    horizontal.raycastTarget = vertical.raycastTarget = false;
                }
            }
        }

        /// <summary>Computes meter at.</summary>
        /// <param name="x">The X coordinate.</param>
        /// <param name="y">The Y coordinate.</param>
        /// <param name="fillColor">The fill color.</param>
        /// <param name="width">The width.</param>
        /// <param name="height">The height.</param>
        /// <returns>The resulting image.</returns>
        public Image MeterAt(
            float x,
            float y,
            Color fillColor,
            float width = GrimoireViewConstants.MeterAtValue,
            float height = GrimoireViewConstants.MeterAtValue2
        )
        {
            Image track = this.Make<Image>(
                this._page,
                GrimoireViewConstants.StatusMeter,
                x,
                y,
                width,
                height
            );
            track.color = new Color(
                GameConfiguration.Float(SettingId.Ui_View_MeterAt_Color_R),
                GameConfiguration.Float(SettingId.Ui_View_MeterAt_Color_G),
                GameConfiguration.Float(SettingId.Ui_View_MeterAt_Color_B)
            );
            track.raycastTarget = false;
            Image fill = this.Make<Image>(
                track.rectTransform,
                GrimoireViewConstants.CurrentValue,
                0,
                0,
                width,
                height
            );
            fill.color = fillColor;
            fill.raycastTarget = false;
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax =
                Vector2.zero;
            return fill;
        }

        /// <summary>Computes heart at.</summary>
        /// <param name="x">The X coordinate.</param>
        /// <param name="y">The Y coordinate.</param>
        /// <param name="size">The size.</param>
        /// <returns>The resulting grimoire heart graphic.</returns>
        public GrimoireHeartGraphic HeartAt(float x, float y, float size)
        {
            GrimoireHeartGraphic heart = this.Make<GrimoireHeartGraphic>(
                this._page,
                GrimoireViewConstants.Heart,
                x,
                y,
                size,
                size
            );
            heart.raycastTarget = false;
            return heart;
        }

        /// <summary>Computes text at.</summary>
        /// <param name="value">The value.</param>
        /// <param name="layout">
        /// The position and dimensions of the text on the page.
        /// </param>
        /// <param name="size">The size.</param>
        /// <param name="heading">Whether to use heading.</param>
        /// <param name="color">The color.</param>
        /// <param name="alignment">The alignment.</param>
        /// <returns>The resulting TMP text.</returns>
        public TMP_Text TextAt(
            string value,
            Rect layout,
            int size = GrimoireViewConstants.TextAtValue,
            bool heading = false,
            Color? color = null,
            TextAnchor alignment = TextAnchor.MiddleCenter
        )
        {
            TMP_Text text = this.Make<TextMeshProUGUI>(
                this._page,
                GrimoireViewConstants.Text + value,
                layout.x,
                layout.y,
                layout.width,
                layout.height
            );
            Color paperInk = this._theme ? this._theme.Ink : Ink;
            Color fallback = this._compactHud ? Ivory : paperInk;
            this.ConfigureText(
                text,
                value,
                size,
                heading,
                color ?? fallback,
                alignment
            );
            return text;
        }

        /// <summary>Computes heading.</summary>
        /// <param name="title">The title.</param>
        /// <param name="subtitle">The subtitle.</param>
        public void Heading(string title, string subtitle = null)
        {
            this.TextAt(
                title,
                new Rect(
                    -GameConfiguration.Integer(
                        SettingId.Ui_View_Heading_TextAtArg2
                    ),
                    GameConfiguration.Integer(
                        SettingId.Ui_View_Heading_TextAtArg3
                    ),
                    GameConfiguration.Integer(
                        SettingId.Ui_View_Heading_TextAtArg4
                    ),
                    GameConfiguration.Integer(
                        SettingId.Ui_View_Heading_TextAtArg5
                    )
                ),
                GameConfiguration.Integer(SettingId.Ui_View_Heading_TextAtArg6),
                true
            );
            if (!string.IsNullOrEmpty(subtitle))
            {
                this.TextAt(
                    subtitle,
                    new Rect(
                        -GameConfiguration.Integer(
                            SettingId.Ui_View_Heading_TextAtArg22
                        ),
                        GameConfiguration.Integer(
                            SettingId.Ui_View_Heading_TextAtArg32
                        ),
                        GameConfiguration.Integer(
                            SettingId.Ui_View_Heading_TextAtArg42
                        ),
                        GameConfiguration.Integer(
                            SettingId.Ui_View_Heading_TextAtArg52
                        )
                    ),
                    GameConfiguration.Integer(
                        SettingId.Ui_View_Heading_TextAtArg62
                    ),
                    true,
                    new Color(
                        GameConfiguration.Float(
                            SettingId.Ui_View_Heading_TextAtArgument1_R
                        ),
                        GameConfiguration.Float(
                            SettingId.Ui_View_Heading_TextAtArgument2_G
                        ),
                        GameConfiguration.Float(
                            SettingId.Ui_View_Heading_TextAtArgument3_B
                        )
                    )
                );
            }

            this.Rule(
                -GameConfiguration.Integer(SettingId.Ui_View_Heading_RuleArg1),
                GameConfiguration.Integer(SettingId.Ui_View_Heading_RuleArg2)
            );
        }

        /// <summary>Computes rule.</summary>
        /// <param name="x">The X coordinate.</param>
        /// <param name="y">The Y coordinate.</param>
        public void Rule(float x, float y)
        {
            Image line = this.Make<Image>(
                this._page,
                GrimoireViewConstants.Rule,
                x,
                y,
                GameConfiguration.Integer(SettingId.Ui_View_Rule_Line),
                GameConfiguration.Integer(SettingId.Ui_View_Rule_Line2)
            );
            line.color = Gold;
            line.raycastTarget = false;
        }

        /// <summary>Computes button at.</summary>
        /// <param name="label">The label.</param>
        /// <param name="position">The button center on the page.</param>
        /// <param name="onClick">The on click.</param>
        /// <param name="primary">Whether to use primary.</param>
        /// <param name="interactable">Whether to use interactable.</param>
        /// <param name="width">The width.</param>
        /// <param name="height">The height.</param>
        /// <returns>The resulting button.</returns>
        public Button ButtonAt(
            string label,
            Vector2 position,
            Action onClick,
            bool primary = false,
            bool interactable = true,
            float width = GrimoireViewConstants.ButtonAtValue,
            float height = GrimoireViewConstants.ButtonAtValue2
        )
        {
            Image surface = this.Make<Image>(
                this._page,
                GrimoireViewConstants.Button + label,
                position.x,
                position.y,
                width,
                height
            );
            surface.color = new Color(
                1f,
                GameConfiguration.Float(SettingId.Ui_View_ButtonAt_Color_G),
                GameConfiguration.Float(SettingId.Ui_View_ButtonAt_Color_B),
                GameConfiguration.Float(SettingId.Ui_View_ButtonAt_Color_A)
            );
            (MeshRenderer plate, ResponsiveButtonMesh fit) =
                this.MakeButtonRelief(surface, primary);
            Button b = plate
                ? surface.gameObject.AddComponent<GrimoireButton>()
                : surface.gameObject.AddComponent<Button>();
            b.targetGraphic = surface;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            ColorBlock colors = b.colors;
            colors.normalColor = new Color(
                1f,
                1f,
                1f,
                GameConfiguration.Float(
                    SettingId.Ui_View_ButtonAt_NormalColor_A
                )
            );
            colors.highlightedColor = new Color(
                1f,
                GameConfiguration.Float(
                    SettingId.Ui_View_ButtonAt_HighlightedColor_G
                ),
                GameConfiguration.Float(
                    SettingId.Ui_View_ButtonAt_HighlightedColor_B
                ),
                GameConfiguration.Float(
                    SettingId.Ui_View_ButtonAt_HighlightedColor_A
                )
            );
            colors.pressedColor = new Color(
                GameConfiguration.Float(
                    SettingId.Ui_View_ButtonAt_PressedColor_R
                ),
                GameConfiguration.Float(
                    SettingId.Ui_View_ButtonAt_PressedColor_G
                ),
                GameConfiguration.Float(
                    SettingId.Ui_View_ButtonAt_PressedColor_B
                ),
                1f
            );
            colors.selectedColor = colors.normalColor;
            colors.disabledColor = new Color(
                GameConfiguration.Float(
                    SettingId.Ui_View_ButtonAt_DisabledColor_R
                ),
                GameConfiguration.Float(
                    SettingId.Ui_View_ButtonAt_DisabledColor_G
                ),
                GameConfiguration.Float(
                    SettingId.Ui_View_ButtonAt_DisabledColor_B
                ),
                GameConfiguration.Float(
                    SettingId.Ui_View_ButtonAt_DisabledColor_A
                )
            );
            colors.fadeDuration = GameConfiguration.Float(
                SettingId.Ui_View_ButtonAt_FadeDuration
            );
            b.colors = colors;
            b.interactable = interactable;
            float height3 =
                height
                - GameConfiguration.Integer(SettingId.Ui_View_ButtonAt_T2);
            TMP_Text t = this.Make<TextMeshProUGUI>(
                surface.rectTransform,
                GrimoireViewConstants.Label,
                0,
                0,
                width - GameConfiguration.Integer(SettingId.Ui_View_ButtonAt_T),
                height3
            );
            this.PaintButtonCaption(t, label);
            if (b is GrimoireButton sculpted)
            {
                sculpted.BindRelief(plate, fit, t, this, this._buttonMaterials);
            }

            b.onClick.AddListener(() =>
            {
                this.PlayFeedback(this._theme?.ClickSound);
                onClick?.Invoke();
            });
            return b;
        }

        /// <summary>
        /// Prints a title or decorative mark without a ray target.
        /// </summary>
        /// <param name="sprite">Artwork to print.</param>
        /// <param name="layout">Position on the spread.</param>
        internal void PrintSprite(Sprite sprite, Rect layout)
        {
            Image image = this.Make<Image>(
                this._page,
                GrimoireViewConstants.EngravingTexture,
                layout.x,
                layout.y,
                layout.width,
                layout.height
            );
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
        }

        /// <summary>
        /// Prints the same left leaf on the two opening pages.
        /// </summary>
        /// <returns>Whether the advice prefab was available.</returns>
        internal bool PrintAdvice()
        {
            if (!this._theme || !this._theme.Advice)
            {
                return false;
            }

            float left = this.PageSize.x * GrimoireOpeningLayout.LeafOffset;
            RectTransform leaf = this.Make<RectTransform>(
                this._page,
                nameof(GrimoireAdviceView),
                -left,
                0f,
                this.PageSize.x,
                this.PageSize.y
            );
            GrimoireAdviceView advice = Instantiate(this._theme.Advice, leaf);
            RectTransform rect = (RectTransform)advice.transform;
            rect.anchorMin = rect.anchorMax = Vector2.one * UnitConstants.Half;
            rect.sizeDelta = this.PageSize;
            rect.anchoredPosition = Vector2.right * left;
            advice.Print(this._theme);
            return true;
        }

        /// <summary>
        /// Prints a session heading in the theme subtitle face.
        /// </summary>
        /// <param name="value">Localized heading.</param>
        /// <param name="layout">Position on the leaf.</param>
        /// <param name="size">Maximum heading size.</param>
        internal void SubtitleAt(string value, Rect layout, int size)
        {
            TMP_Text text = this.TextAt(value, layout, size, true);
            if (this._theme && this._theme.Subtitle)
            {
                text.font = this._theme.Subtitle;
            }
        }

        /// <summary>
        /// Plays an optional themed sound using a reused source.
        /// </summary>
        /// <param name="clip">The sound chosen in the theme asset.</param>
        internal void PlayFeedback(AudioClip clip)
        {
            GrimoireFoley.Play(this.gameObject, ref this._themeAudio, clip);
        }

        /// <summary>Builds the central plaque of the difficulty dial.</summary>
        /// <param name="value">Selected difficulty.</param>
        /// <param name="layout">Position on the leaf.</param>
        /// <param name="size">Maximum label size.</param>
        /// <returns>The label to refresh when an arrow is pressed.</returns>
        internal TMP_Text DifficultyPlaque(string value, Rect layout, int size)
        {
            Button plaque = this.ButtonAt(
                value,
                layout.position,
                null,
                interactable: false,
                width: layout.width,
                height: layout.height
            );
            plaque.targetGraphic.raycastTarget = false;
            TMP_Text caption = plaque.GetComponentInChildren<TMP_Text>();
            caption.fontSizeMax = size;
            return caption;
        }

        /// <summary>Prints an opening-menu engraving into the paper.</summary>
        /// <param name="layout">The position on the opening spread.</param>
        /// <param name="cell">The image region in the menu atlas.</param>
        internal void MenuEngraving(Rect layout, Rect cell)
        {
            if (!this._menuArt)
            {
                return;
            }

            RawImage ink = this.Make<RawImage>(
                this._page,
                GrimoireViewConstants.EngravingTexture,
                layout.x,
                layout.y,
                layout.width,
                layout.height
            );
            ink.texture = this._menuArt;
            ink.uvRect = cell;
            ink.raycastTarget = false;
        }

        /// <summary>Prints one engraved figure on the active leaf.</summary>
        /// <param name="layout">Page-relative size and location.</param>
        /// <param name="cell">The image region in the shared atlas.</param>
        internal void EngravingAt(Rect layout, Rect cell)
        {
            RawImage ink = this.Make<RawImage>(
                this._page,
                GrimoireViewConstants.EngravingTexture,
                layout.x,
                layout.y,
                layout.width,
                layout.height
            );
            ink.texture = Resources.Load<Texture2D>(
                GrimoireViewConstants.EngravingTexture
            );
            ink.material = Resources.Load<Material>(
                GrimoireViewConstants.EngravingInk
            );
            ink.uvRect = cell;
            ink.color = Ink;
            ink.raycastTarget = false;
        }

        /// <summary>Paints the rejected six-book trials on the right leaf.</summary>
        /// <param name="clues">Examples with one brush mark per book.</param>
        /// <param name="pigments">The matching leather colors on the shelf.</param>
        internal void DrawBookClues(
            IReadOnlyList<BookClue> clues,
            IReadOnlyList<Color> pigments
        )
        {
            if (clues == null)
            {
                return;
            }

            for (int row = 0; row < clues.Count; row++)
            {
                BookClue clue = clues[row];
                float y =
                    PuzzleFolioLayout.TrialTop
                    - (row * PuzzleFolioLayout.TrialRowStep);
                for (int column = 0; column < clue.Trial.Count; column++)
                {
                    float x =
                        PuzzleFolioLayout.TrialFirstBook
                        + (column * PuzzleFolioLayout.TrialBookStep);
                    Rect location = new(
                        x,
                        y,
                        PuzzleFolioLayout.TrialBookWidth,
                        PuzzleFolioLayout.TrialBookHeight
                    );
                    this.BookIllustration(
                        pigments[clue.Trial[column]],
                        (int)clue.Marks[column],
                        location
                    );
                }
            }
        }

        /// <summary>Prints three ordered illustrated dose lines.</summary>
        /// <param name="recipe">The recipe generated for this run.</param>
        internal void DrawRecipe(AlchemyRecipe recipe)
        {
            if (recipe == null || !this._alchemyArt)
            {
                return;
            }

            Vector2 page = this.PageSize;
            this.TextAt(
                GameConfiguration.Text(TextId.Escape_RecipeHeading),
                GrimoireController.ScaleJournalRect(
                    page,
                    AlchemyLeafLayout.Heading
                ),
                AlchemyLeafLayout.HeadingSize,
                true
            );
            for (int i = 0; i < recipe.Ingredients.Length; ++i)
            {
                int pigment = recipe.Ingredients[i];
                float y =
                    (AlchemyLeafLayout.First - (AlchemyLeafLayout.Step * i))
                    * page.y;
                RawImage figure = this.Make<RawImage>(
                    this._page,
                    GrimoireViewConstants.EngravingTexture,
                    page.x * AlchemyLeafLayout.DrawingX,
                    y,
                    page.x * AlchemyLeafLayout.DrawingSize,
                    page.y * AlchemyLeafLayout.DrawingHeight
                );
                figure.raycastTarget = false;
                figure.texture = this._alchemyArt;
                (float x, float yMin, float width, float height) =
                    AlchemyLeafLayout.Cell(pigment);
                figure.uvRect = new Rect(x, yMin, width, height);
                Rect dose = new(
                    page.x * AlchemyLeafLayout.DoseX,
                    y,
                    page.x * AlchemyLeafLayout.DoseWidth,
                    page.y * AlchemyLeafLayout.DrawingHeight
                );
                this.TextAt(
                    GameConfiguration.Text(TextId.Escape_FullVial),
                    dose,
                    AlchemyLeafLayout.DoseSize
                );
            }
        }

        /// <summary>
        /// Places a text control printed directly on the paper.
        /// </summary>
        /// <param name="label">The localized legend.</param>
        /// <param name="layout">The page-relative interactive area.</param>
        /// <param name="click">The action selected by a gesture.</param>
        internal void PaperButton(string label, Rect layout, Action click)
        {
            TMP_Text text = this.TextAt(
                label,
                layout,
                GrimoireViewConstants.PaperButtonSize,
                true
            );
            text.raycastTarget = true;
            Button button = text.gameObject.AddComponent<Button>();
            button.targetGraphic = text;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            ColorBlock colors = button.colors;
            (float red, float green, float blue) =
                GrimoireViewConstants.PaperHover;
            colors.highlightedColor = colors.pressedColor = new Color(
                red,
                green,
                blue
            );
            if (this._theme)
            {
                colors.highlightedColor = this._theme.Hover;
                colors.pressedColor = this._theme.Pressed;
            }

            button.colors = colors;
            button.onClick.AddListener(() =>
            {
                if (this._theme)
                {
                    this.PlayFeedback(this._theme.ClickSound);
                }

                click();
            });
        }

        /// <summary>Updates the interaction state from hand input.</summary>
        /// <param name="interacting">Whether a hand targets a control.</param>
        internal void SetHandInteraction(bool interacting) =>
            this._handInteracting = interacting;

        /// <summary>Hides side.</summary>
        /// <param name="container">The container.</param>
        /// <param name="side">The side.</param>
        /// <param name="hidden">The hidden.</param>
        private static void HideSide(
            RectTransform container,
            int side,
            List<GameObject> hidden
        )
        {
            if (!container)
            {
                return;
            }

            foreach (Transform child in container)
            {
                if (
                    child is RectTransform rect
                    && ResponsiveRectLayout.PageSide(rect) == side
                    && child.gameObject.activeSelf
                )
                {
                    hidden?.Add(child.gameObject);
                    child.gameObject.SetActive(false);
                }
            }
        }

        /// <summary>Creates.</summary>
        /// <typeparam name="T">The t type.</typeparam>
        /// <param name="parent">The parent transform or container.</param>
        /// <param name="name">The name associated with the entry.</param>
        /// <param name="x">The X coordinate.</param>
        /// <param name="y">The Y coordinate.</param>
        /// <param name="width">The width.</param>
        /// <param name="height">The height.</param>
        /// <returns>The resulting t.</returns>
        private T Make<T>(
            RectTransform parent,
            string name,
            float x,
            float y,
            float width,
            float height
        )
            where T : Component
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            RectTransform rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            Vector2 pivot = new Vector2(
                GameConfiguration.Float(SettingId.Ui_View_Make_Pivot_X),
                GameConfiguration.Float(SettingId.Ui_View_Make_Pivot_Y)
            );
            ResponsiveRectLayout.Apply(
                rect,
                this.ReferenceSize(parent),
                new Rect(x, y, width, height),
                pivot
            );
            return typeof(T) == typeof(RectTransform)
                ? rect as T
                : go.AddComponent<T>();
        }

        /// <summary>
        /// Derives a descendant's original layout size from the root reference
        /// and its anchors.
        /// </summary>
        /// <param name="parent">The rectangle receiving a new child.</param>
        /// <returns>The parent dimensions in reference layout units.</returns>
        private Vector2 ReferenceSize(RectTransform parent)
        {
            if (parent == this.transform)
            {
                return this._referenceSize;
            }

            Vector2 ratio = parent.anchorMax - parent.anchorMin;
            return Vector2.Scale(
                this.ReferenceSize((RectTransform)parent.parent),
                ratio
            );
        }

        /// <summary>Clears interaction when the page is hidden.</summary>
        private void OnDisable() => this._handInteracting = false;

        /// <summary>Configures text.</summary>
        /// <param name="text">The text.</param>
        /// <param name="value">The value.</param>
        /// <param name="size">The size.</param>
        /// <param name="heading">Whether to use heading.</param>
        /// <param name="color">The color.</param>
        /// <param name="alignment">The alignment.</param>
        private void ConfigureText(
            TMP_Text text,
            string value,
            int size,
            bool heading,
            Color color,
            TextAnchor alignment
        )
        {
            TMP_FontAsset font = heading ? this._headingFont : this._bodyFont;
            text.font = font ? font : TMP_Settings.defaultFontAsset;
            text.text = value;
            text.fontSize = size;
            text.enableAutoSizing = true;
            int fallbackSize = GameConfiguration.Integer(
                SettingId.Ui_View_ConfigureText_FontSizeMin
            );
            int minimum =
                this._theme && !this._compactHud
                    ? this._theme.MinSize
                    : fallbackSize;
            text.fontSizeMin = Mathf.Min(size, minimum);
            text.fontSizeMax = size;
            text.color = color;
            text.alignment =
                alignment == TextAnchor.MiddleLeft
                    ? TextAlignmentOptions.MidlineLeft
                    : TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Truncate;
            text.raycastTarget = false;
            text.richText = false;
            text.extraPadding = !this._compactHud;
        }

        /// <summary>Builds geometry inside a fixed ray target.</summary>
        /// <param name="surface">The button hitbox.</param>
        /// <param name="primary">Whether to use the main finish.</param>
        /// <returns>The renderer and its rectangle binding.</returns>
        private (MeshRenderer Plate, ResponsiveButtonMesh Fit) MakeButtonRelief(
            Image surface,
            bool primary
        )
        {
            MeshRenderer plate = null;
            ResponsiveButtonMesh fit = null;
            if (this._buttonMesh && this._buttonMetal)
            {
                GameObject relief = new GameObject(
                    GrimoireViewConstants.SculptedBronzeKey,
                    typeof(MeshFilter),
                    typeof(MeshRenderer)
                );
                relief.transform.SetParent(surface.transform, false);
                relief.transform.localPosition = new Vector3(
                    0,
                    0,
                    GameConfiguration.Integer(
                        SettingId.Ui_View_ButtonAt_LocalPosition_Z
                    )
                );
                fit = surface.gameObject.AddComponent<ResponsiveButtonMesh>();
                fit.Configure(
                    relief.transform,
                    GameConfiguration.Integer(
                        SettingId.Ui_View_ButtonAt_LocalScale_Z
                    )
                );
                relief.GetComponent<MeshFilter>().sharedMesh = this._buttonMesh;
                plate = relief.GetComponent<MeshRenderer>();
                Material face = this._buttonPrimary
                    ? this._buttonPrimary
                    : this._buttonMetal;
                if (this._buttonMesh.subMeshCount > 1)
                {
                    plate.sharedMaterials = new[] { this._buttonMetal, face };
                }
                else
                {
                    plate.sharedMaterial = primary ? face : this._buttonMetal;
                }

                surface.color = Color.clear;
            }

            return (plate, fit);
        }

        /// <summary>Applies the shared button lettering to a control.</summary>
        /// <param name="caption">Text on the sculpted control.</param>
        /// <param name="label">The translated action.</param>
        private void PaintButtonCaption(TMP_Text caption, string label)
        {
            int fallbackSize = GameConfiguration.Integer(
                SettingId.Ui_View_ButtonAt_ConfigureTextArg3
            );
            int size = this._theme ? this._theme.ButtonSize : fallbackSize;
            Color ivory = this._theme ? this._theme.Ivory : Ivory;
            this.ConfigureText(
                caption,
                label,
                size,
                true,
                ivory,
                TextAnchor.MiddleCenter
            );
            caption.fontStyle = this._theme
                ? FontStyles.Normal
                : FontStyles.Bold;
            if (this._theme && this._theme.Buttons)
            {
                caption.font = this._theme.Buttons;
                if (this._theme.ButtonInk)
                {
                    caption.fontSharedMaterial = this._theme.ButtonInk;
                }
            }
        }

        /// <summary>
        /// Places one half of the border on its own turning leaf.
        /// </summary>
        /// <param name="x">Leaf centre relative to the spread.</param>
        /// <param name="region">Half of the border texture.</param>
        private void PrintBorder(float x, Rect region)
        {
            RawImage image = this.Make<RawImage>(
                this._page,
                nameof(GrimoireThemeConfig.Border),
                x * this.PageSize.x,
                0f,
                GrimoireOpeningLayout.BorderWidth * this.PageSize.x,
                GrimoireOpeningLayout.BorderHeight * this.PageSize.y
            );
            image.texture = this._theme.Border.texture;
            image.uvRect = region;
            image.raycastTarget = false;
        }

        /// <summary>Releases the shared runtime button finishes.</summary>
        private void OnDestroy() => this._buttonMaterials.Dispose();

        /// <summary>Selects a painted book cell from the shared artwork.</summary>
        /// <param name="color">The leather color of the book.</param>
        /// <param name="mark">The atlas row for its painted feedback.</param>
        /// <param name="location">The page-relative rectangle.</param>
        private void BookIllustration(Color color, int mark, Rect location)
        {
            if (!this._bookTrialArt)
            {
                this._bookTrialArt = Resources.Load<Texture2D>(
                    PuzzleFolioLayout.BookTrialArt
                );
            }

            if (!this._bookTrialPigment)
            {
                this._bookTrialPigment = Resources.Load<Material>(
                    PuzzleFolioLayout.BookTrialPigment
                );
            }

            if (!this._bookTrialArt)
            {
                return;
            }

            Vector2 page = this.PageSize;
            RawImage ink = this.Make<RawImage>(
                this._page,
                GrimoireViewConstants.EngravingTexture,
                page.x * location.x,
                page.y * location.y,
                page.x * location.width,
                page.y * location.height
            );
            float column = 1f / EscapeMechanicConstants.Books;
            float row = 1f / PuzzleFolioLayout.BookArtRows;
            ink.texture = this._bookTrialArt;
            ink.material = this._bookTrialPigment;
            ink.color = color;
            ink.uvRect = new Rect(
                1f - column,
                1f - ((mark + 1) * row),
                column,
                row
            );
            ink.raycastTarget = false;
        }
    }
}
