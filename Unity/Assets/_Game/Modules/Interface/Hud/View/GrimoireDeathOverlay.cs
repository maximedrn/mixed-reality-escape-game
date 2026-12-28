namespace Project.Interface
{
    using Project.Core.Configuration;
    using UnityEngine;

    /// <summary>
    /// A head-tracked, unscaled five-second defeat sequence that leaves the
    /// camera motion intact.
    /// </summary>
    public sealed class GrimoireDeathOverlay : MonoBehaviour
    {
        [SerializeField]
        private Canvas _canvas;

        [SerializeField]
        private CanvasGroup _background;

        [SerializeField]
        private CanvasGroup _title;

        [SerializeField]
        private RectTransform _titleTransform;

        [SerializeField]
        private OVROverlayCanvas _overlay;

        [SerializeField]
        private AudioSource _sound;

        private float _elapsed;
        private float _previousBackground = -1f;
        private float _previousTitle = -1f;

        private bool _reducedMotion;

        /// <summary>Gets the duration.</summary>
        public static float Duration =>
            GameConfiguration.Float(SettingId.Ui_Death_Duration);

        /// <summary>
        /// Assigns the dependencies and settings used by the grimoire death
        /// overlay.
        /// </summary>
        /// <param name="viewCanvas">The view canvas.</param>
        /// <param name="darkBackground">The dark background.</param>
        /// <param name="lettering">The lettering.</param>
        /// <param name="letteringTransform">The lettering transform.</param>
        /// <param name="compositor">The compositor.</param>
        /// <param name="deathSound">The death sound.</param>
        public void Configure(
            Canvas viewCanvas,
            CanvasGroup darkBackground,
            CanvasGroup lettering,
            RectTransform letteringTransform,
            OVROverlayCanvas compositor,
            AudioSource deathSound
        )
        {
            this._canvas = viewCanvas;
            this._background = darkBackground;
            this._title = lettering;
            this._titleTransform = letteringTransform;
            this._overlay = compositor;
            this._sound = deathSound;
        }

        /// <summary>Plays.</summary>
        /// <param name="head">The head.</param>
        /// <param name="reduceMotion">Whether to use reduce motion.</param>
        public void Play(Transform head, bool reduceMotion)
        {
            if (
                this._titleTransform.TryGetComponent(
                    out TMPro.TMP_Text lettering
                )
            )
            {
                lettering.text = GameConfiguration.Text(TextId.Death_Title);
            }

            this.transform.SetParent(head, false);
            this.transform.localPosition = new Vector3(
                0,
                0,
                GameConfiguration.Float(SettingId.Ui_Death_Play_LocalPosition_Z)
            );
            this.transform.localRotation = Quaternion.identity;
            this.transform.localScale =
                Vector3.one
                * GameConfiguration.Float(SettingId.Ui_Death_Play_LocalScale);
            if (head.TryGetComponent(out Camera camera))
            {
                this._canvas.worldCamera = camera;
            }

            this._elapsed = 0f;
            this._reducedMotion = reduceMotion;
            this._previousBackground = this._previousTitle = -1f;
            this._background.alpha = this._title.alpha = 0f;
            this.gameObject.SetActive(true);
            if (this._overlay)
            {
                this._overlay.enabled = !Application.isEditor;
            }

            this.ApplyFrame();
            if (Application.isPlaying && this._sound && this._sound.clip)
            {
                this._sound.Play();
            }
        }

        /// <summary>Advances.</summary>
        /// <param name="unscaledDelta">The unscaled delta.</param>
        /// <returns>Whether the stated condition holds.</returns>
        public bool Advance(float unscaledDelta)
        {
            this._elapsed = Mathf.Min(
                Duration,
                this._elapsed + Mathf.Max(0f, unscaledDelta)
            );
            this.ApplyFrame();
            if (this._elapsed < Duration)
            {
                return false;
            }

            this.Hide();
            return true;
        }

        /// <summary>Hides.</summary>
        public void Hide()
        {
            if (this._sound)
            {
                this._sound.Stop();
            }

            this.gameObject.SetActive(false);
        }

        /// <summary>Applies frame.</summary>
        private void ApplyFrame()
        {
            float outFade =
                1f
                - Mathf.SmoothStep(
                    0f,
                    1f,
                    Mathf.InverseLerp(
                        GameConfiguration.Float(
                            SettingId.Ui_Death_FadeOutStart
                        ),
                        Duration,
                        this._elapsed
                    )
                );
            float dark =
                Mathf.SmoothStep(
                    0f,
                    1f,
                    Mathf.InverseLerp(
                        0f,
                        GameConfiguration.Float(
                            SettingId.Ui_Death_BackgroundFadeIn
                        ),
                        this._elapsed
                    )
                ) * outFade;
            float lettering =
                Mathf.SmoothStep(
                    0f,
                    1f,
                    Mathf.InverseLerp(
                        GameConfiguration.Float(
                            SettingId.Ui_Death_TitleFadeStart
                        ),
                        GameConfiguration.Float(
                            SettingId.Ui_Death_TitleFadeEnd
                        ),
                        this._elapsed
                    )
                ) * outFade;
            if (
                Mathf.Abs(dark - this._previousBackground)
                    < GameConfiguration.Float(
                        SettingId.Ui_Death_ApplyFrame_Value
                    )
                && Mathf.Abs(lettering - this._previousTitle)
                    < GameConfiguration.Float(
                        SettingId.Ui_Death_ApplyFrame_Value2
                    )
            )
            {
                return;
            }

            this._background.alpha = dark;
            this._title.alpha = lettering;
            this._titleTransform.localScale =
                Vector3.one
                * this._reducedMotion switch
                {
                    true => 1f,
                    false => Mathf.Lerp(
                        GameConfiguration.Float(
                            SettingId.Ui_Death_ApplyFrame_LocalScale
                        ),
                        1f,
                        Mathf.InverseLerp(
                            GameConfiguration.Float(
                                SettingId.Ui_Death_ApplyFrame_LocalScale2
                            ),
                            GameConfiguration.Float(
                                SettingId.Ui_Death_ApplyFrame_LocalScale3
                            ),
                            this._elapsed
                        )
                    ),
                };
            this._previousBackground = dark;
            this._previousTitle = lettering;
            if (this._overlay && this._overlay.isActiveAndEnabled)
            {
                this._overlay.SetFrameDirty();
            }
        }

        /// <summary>
        /// Updates the grimoire death overlay after the frame&apos;s regular
        /// updates.
        /// </summary>
        private void LateUpdate()
        {
            if (this._overlay && this._overlay.Overlay)
            {
                this._overlay.Overlay.noDepthBufferTesting = true;
            }
        }
    }
}
