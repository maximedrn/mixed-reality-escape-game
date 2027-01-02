namespace Project.Interface
{
    using Project.Core.Configuration;
    using TMPro;
    using UnityEngine;
    using static Project.Interface.Constants.PlayerConditionConstants;

    /// <summary>Composited warning text and the shared full-screen grade.</summary>
    internal sealed class HidingFeedback : System.IDisposable
    {
        private const float ViewDistance = .94f;
        private const float Rise = .09f;
        private const float PixelsToMetres = .00135f;
        private const float CaptionSize = 39f;
        private const int TextureSize = 768;
        private const float WarningVignette = .68f;
        private const float BarrelVignette = .82f;
        private static readonly Color WarningInk = new(.96f, .14f, .095f);
        private static readonly Color SetupInk = new(.94f, .81f, .63f);

        private static HidingFeedback _active;
        private readonly Material _material;
        private readonly Canvas _canvas;
        private readonly TMP_Text _label;
        private readonly OVROverlayCanvas _overlay;
        private Camera _camera;
        private int _second = -1;
        private TextId? _shown;
        private bool _visible;
        private bool _warning;

        internal HidingFeedback(TMP_FontAsset font)
        {
            GameObject prefab = Resources.Load<GameObject>(PrefabResource);
            PlayerInjuryEffect feedback = prefab
                ? prefab.GetComponentInChildren<PlayerInjuryEffect>(true)
                : null;
            if (feedback && feedback.Template)
            {
                this._material = new Material(feedback.Template);
                this._material.SetFloat(BloodOpacity, 0f);
                this._material.SetFloat(BloodPulse, 0f);
            }

            GameObject panel = new(
                nameof(HidingFeedback),
                typeof(RectTransform),
                typeof(Canvas)
            );
            panel.SetActive(false);
            RectTransform root = (RectTransform)panel.transform;
            root.sizeDelta = new Vector2(700f, 170f);
            this._canvas = panel.GetComponent<Canvas>();
            this._canvas.renderMode = RenderMode.WorldSpace;
            GameObject text = new(
                nameof(TMP_Text),
                typeof(RectTransform),
                typeof(TextMeshProUGUI)
            );
            text.transform.SetParent(root, false);
            RectTransform rect = (RectTransform)text.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            this._label = text.GetComponent<TMP_Text>();
            if (font)
            {
                this._label.font = font;
            }

            this._label.color = WarningInk;
            this._label.fontSize = CaptionSize;
            this._label.alignment = TextAlignmentOptions.Center;
            this._label.raycastTarget = false;
            if (!Application.isEditor)
            {
                this._overlay = panel.AddComponent<OVROverlayCanvas>();
                this._overlay.rectTransform = root;
                this._overlay.opacity = OVROverlayCanvas.DrawMode.Transparent;
                this._overlay.compositionMode = OVROverlayCanvas
                    .CompositionMode
                    .DepthTested;
                this._overlay.maxTextureSize = TextureSize;
                this._overlay.manualRedraw = true;
                Application.onBeforeRender += this.KeepWarningInFront;
            }
        }

        internal static Material Grade(Camera camera)
        {
            HidingFeedback active = _active;
            return active != null && active._visible && active._camera == camera
                ? active._material
                : null;
        }

        internal void Show(
            Transform eye,
            bool sheltered,
            float? remaining,
            TextId warningText
        )
        {
            if (!eye)
            {
                this.Clear();
                return;
            }

            bool warning = remaining.HasValue;
            this.Place(eye);

            if (this._material && (this._warning != warning || !this._visible))
            {
                SettingId exposure = warning
                    ? SettingId.Ui_Injury_CriticalExposure
                    : SettingId.Hiding_BarrelExposure;
                this._material.SetFloat(SceneSaturation, 0f);
                this._material.SetFloat(
                    SceneExposure,
                    GameConfiguration.Float(exposure)
                );
                this._material.SetFloat(
                    Vignette,
                    warning ? WarningVignette : BarrelVignette
                );
            }

            this._warning = warning;
            this._visible = sheltered || warning;
            _active =
                this._visible ? this
                : _active == this ? null
                : _active;
            this._canvas.gameObject.SetActive(warning);
            if (!warning)
            {
                this._shown = null;
                return;
            }

            int second = Mathf.CeilToInt(remaining.GetValueOrDefault());
            this.Caption(warningText, second);
        }

        internal void ShowSetup(Transform eye, TextId id)
        {
            if (!eye)
            {
                return;
            }

            if (_active == this)
            {
                _active = null;
            }

            this._visible = false;
            this._warning = false;
            this.Place(eye);
            this._canvas.gameObject.SetActive(true);
            this.Caption(id);
        }

        private void Place(Transform eye)
        {
            if (this._canvas.transform.parent == eye && this._camera)
            {
                return;
            }

            this._camera = eye.GetComponent<Camera>() ?? Camera.main;
            this._canvas.worldCamera = this._camera;
            this._canvas.transform.SetParent(eye, false);
            this._canvas.transform.SetLocalPositionAndRotation(
                new Vector3(0f, Rise, ViewDistance),
                Quaternion.identity
            );
            this._canvas.transform.localScale = Vector3.one * PixelsToMetres;
        }

        private void Caption(TextId id, int second = -1)
        {
            if (id == this._shown && second == this._second)
            {
                return;
            }

            this._label.color = second < 0 ? SetupInk : WarningInk;
            this._label.text =
                second < 0
                    ? GameConfiguration.Text(id)
                    : GameConfiguration.Format(id, second);
            this._second = second;
            this._shown = id;
            if (this._overlay)
            {
                this._overlay.SetFrameDirty();
            }
        }

        private void KeepWarningInFront()
        {
            if (
                this._canvas.isActiveAndEnabled
                && this._overlay
                && this._overlay.Overlay
            )
            {
                this._overlay.Overlay.noDepthBufferTesting = true;
            }
        }

        internal void Clear()
        {
            if (_active == this)
            {
                _active = null;
            }

            this._visible = false;
            this._shown = null;
            if (this._canvas)
            {
                this._canvas.gameObject.SetActive(false);
            }
        }

        public void Dispose()
        {
            Application.onBeforeRender -= this.KeepWarningInFront;
            this.Clear();
            if (this._canvas)
            {
                Object.Destroy(this._canvas.gameObject);
            }

            Object.Destroy(this._material);
        }
    }
}
