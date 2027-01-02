namespace Project.Interface
{
    using System;
    using System.Linq;
    using Project.Core.Configuration;
    using Project.Interface.Constants;
    using Project.Spatial.Infrastructure;
    using UnityEngine;
    using static Project.Core.Configuration.SettingId;

    /// <summary>
    /// A stationary room-relative book, with an animated leaf and magical
    /// arrival/departure.
    /// </summary>
    public sealed class GrimoireProp : MonoBehaviour
    {
        [SerializeField]
        private Transform _book;

        [SerializeField]
        private Transform _stand;

        [SerializeField]
        private bool _stationary;

        [SerializeField]
        private Transform _leaf;

        [SerializeField]
        private Transform _pageAnchor;

        [SerializeField]
        private ParticleSystem _motes;

        [SerializeField]
        private ParticleSystem _dust;

        [SerializeField]
        private ParticleSystem _standDust;

        [SerializeField]
        private Light _glow;

        [SerializeField]
        private Renderer[] _sigils;

        [SerializeField]
        private GrimoireThemeConfig _theme;

        [SerializeField]
        private Vector3 _roomPosition;

        [SerializeField]
        private Quaternion _roomRotation = Quaternion.identity;
        private bool _runtimeAnchor;
        private Pose _runtimeRoomPose;

        [SerializeField]
        private Material _boundaryMaterial;
        private FixedRoomAlignment _alignment;
        private AudioSource _foley;
        private MaterialPropertyBlock _properties;
        private MeshRenderer[] _dissolveRenderers;
        private double _turnTime = -1;
        private float _vanishTime = -1;
        private bool _bookRequested = true;
        private bool _reducedMotion;
        private bool _magical;
        private Mesh _animatedLeaf;
        private Vector3[] _sourceVertices;
        private Vector3[] _turnedVertices;
        private bool _reverseTurn;
        private MeshRenderer _leafRenderer;
        private GrimoirePageCapture _pageCapture;
        private Action _turnComplete;
        private GrimoireView _turnView;

        /// <summary>Gets the boundary material.</summary>
        public Material BoundaryMaterial => this._boundaryMaterial;

        /// <summary>Gets a value indicating whether turning page.</summary>
        public bool IsTurningPage => this._turnTime >= 0;

        /// <summary>Gets the turn progress.</summary>
        public float TurnProgress =>
            this.IsTurningPage switch
            {
                true => Mathf.Clamp01(
                    (float)(
                        (Time.realtimeSinceStartupAsDouble - this._turnTime)
                        / GameConfiguration.Double(Ui_Book_Turn_Clamp01Arg1)
                    )
                ),
                false => 0f,
            };

        /// <summary>
        /// Gets a value indicating whether the lectern is currently visible.
        /// </summary>
        public bool StandVisible =>
            this._stand && this._stand.gameObject.activeSelf;

        /// <summary>Gets the page anchor.</summary>
        public Transform PageAnchor => this._pageAnchor;

        /// <summary>
        /// Gets a value indicating whether the book mesh is currently visible.
        /// </summary>
        public bool BookVisible =>
            this._book && this._book.gameObject.activeSelf;

        /// <summary>
        /// Assigns the dependencies and settings used by the grimoire prop.
        /// </summary>
        /// <param name="geometry">
        /// The book, lectern, animated leaf and page anchor transforms.
        /// </param>
        /// <param name="particles">
        /// The ambient motes and the book and lectern dissolve effects.
        /// </param>
        /// <param name="highlight">The highlight.</param>
        /// <param name="ornaments">The ornaments.</param>
        /// <param name="perimeterMaterial">The perimeter material.</param>
        public void Configure(
            (
                Transform Volume,
                Transform Lectern,
                Transform TurningLeaf,
                Transform CanvasAnchor
            ) geometry,
            (
                ParticleSystem Ambient,
                ParticleSystem Burst,
                ParticleSystem LecternBurst
            ) particles,
            Light highlight,
            Renderer[] ornaments,
            Material perimeterMaterial
        )
        {
            this._book = geometry.Volume;
            this._stand = geometry.Lectern;
            this._leaf = geometry.TurningLeaf;
            this._pageAnchor = geometry.CanvasAnchor;
            this._motes = particles.Ambient;
            this._dust = particles.Burst;
            this._standDust = particles.LecternBurst;
            this._glow = highlight;
            this._sigils = ornaments;
            this._boundaryMaterial = perimeterMaterial;
        }

        /// <summary>Assigns the ambient glow colors of this book.</summary>
        /// <param name="theme">Theme of the linked physical interface.</param>
        public void SetTheme(GrimoireThemeConfig theme) => this._theme = theme;

        /// <summary>Sets anchor.</summary>
        /// <param name="room">
        /// The room whose geometry or state is being processed.
        /// </param>
        /// <param name="localPosition">The local position.</param>
        /// <param name="localRotation">The local rotation.</param>
        public void SetAnchor(
            FixedRoomAlignment room,
            Vector3 localPosition,
            Quaternion localRotation
        )
        {
            this._alignment = room;
            this._roomPosition = localPosition;
            this._roomRotation = localRotation;
            this.UpdateAnchor();
        }

        /// <summary>Sets runtime anchor.</summary>
        /// <param name="pose">The pose.</param>
        public void SetRuntimeAnchor(Pose pose)
        {
            this._runtimeRoomPose = pose;
            this._runtimeAnchor = true;
            this.UpdateAnchor();
        }

        /// <summary>Uses authored anchor.</summary>
        public void UseAuthoredAnchor()
        {
            this._runtimeAnchor = false;
            this.UpdateAnchor();
        }

        /// <summary>Binds.</summary>
        /// <param name="room">
        /// The room whose geometry or state is being processed.
        /// </param>
        public void Bind(FixedRoomAlignment room)
        {
            this._alignment = room;
            this.PreparePageTurn();
            FixedRoomAlignment.SetInterfaceLight(this._glow);
            this.UpdateAnchor();
        }

        /// <summary>Prepares a room-owned book without a menu light.</summary>
        public void BindStationary()
        {
            this._alignment = null;
            this._book.gameObject.SetActive(true);
            this._stand.gameObject.SetActive(false);
            this._glow.enabled = false;
            this.PreparePageTurn();
        }

        /// <summary>Positions the volume on its table support.</summary>
        /// <param name="position">The volume's local mounting position.</param>
        public void MountStationary(Vector3 position)
        {
            this._stationary = true;
            this._book.localPosition = position;
            this._book.gameObject.SetActive(true);
            this._stand.gameObject.SetActive(false);
            this._glow.enabled = false;
        }

        /// <summary>Places the open book directly on a tabletop.</summary>
        /// <param name="height">World height of the table surface.</param>
        /// <param name="pitch">Local pitch that faces the pages upward.</param>
        public void MountOnTable(float height, float pitch)
        {
            this.MountStationary(Vector3.zero);
            this._book.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            float bottom = float.PositiveInfinity;
            MeshRenderer[] meshes =
                this._book.GetComponentsInChildren<MeshRenderer>();
            foreach (MeshRenderer mesh in meshes)
            {
                if (mesh.enabled)
                {
                    bottom = Mathf.Min(bottom, mesh.bounds.min.y);
                }
            }

            if (float.IsFinite(bottom))
            {
                this._book.position += Vector3.up * (height - bottom);
            }
        }

        /// <summary>Shows.</summary>
        /// <param name="visible">Whether the object is visible.</param>
        /// <param name="magic">Whether to use magic.</param>
        /// <param name="animate">Whether to use animate.</param>
        /// <param name="reduceMotion">Whether to use reduce motion.</param>
        public void Show(
            bool visible,
            bool magic,
            bool animate,
            bool reduceMotion
        )
        {
            this._reducedMotion = reduceMotion;
            this._magical = magic;
            this.UpdateBookVisibility(visible, animate);

            this.UpdateAmbientMotes(visible, magic);

            this._glow.enabled = visible || this._vanishTime >= 0;
        }

        /// <summary>Turns page.</summary>
        /// <param name="reverse">Whether the operation runs in reverse.</param>
        /// <param name="view">The view.</param>
        /// <param name="oldPage">The old page.</param>
        /// <param name="newPage">The new page.</param>
        /// <param name="complete">
        /// The callback invoked when the operation completes.
        /// </param>
        /// <returns>Whether the stated condition holds.</returns>
        public bool TurnPage(
            bool reverse,
            GrimoireView view,
            RectTransform oldPage,
            RectTransform newPage,
            Action complete
        )
        {
            if (
                !Application.isPlaying
                || this._reducedMotion
                || !this._bookRequested
                || !this._animatedLeaf
                || !oldPage
                || !newPage
            )
            {
                return false;
            }

            this.CancelTurn();
            this._pageCapture ??= new GrimoirePageCapture();
            try
            {
                if (!this._pageCapture.Capture(view, oldPage, newPage, reverse))
                {
                    Debug.LogWarning(
                        GameConfiguration.Text(TextId.Book_RenderUnavailable)
                    );
                    return false;
                }
            }
            catch (Exception exception)
                when (exception is UnityException
                    || exception is ArgumentException
                    || exception is InvalidOperationException
                )
            {
                Debug.LogWarning(
                    GameConfiguration.Format(
                        TextId.Book_CaptureFailed,
                        exception.Message
                    )
                );
                return false;
            }

            Debug.Log(
                GameConfiguration.Format(TextId.Book_FacesCaptured, reverse)
            );
            this._reverseTurn = reverse;
            this._turnComplete = complete;
            this._turnView = view;
            this._properties ??= new MaterialPropertyBlock();
            this._leafRenderer.GetPropertyBlock(this._properties);
            this._properties.SetTexture(
                GrimoirePropConstants.Front,
                this._pageCapture.Front
            );
            this._properties.SetTexture(
                GrimoirePropConstants.Back,
                this._pageCapture.Back
            );
            this._properties.SetFloat(
                GrimoirePropConstants.Reverse,
                reverse ? 1f : 0f
            );
            this._leafRenderer.SetPropertyBlock(this._properties);
            this._turnTime = Time.realtimeSinceStartupAsDouble;
            this._leaf.gameObject.SetActive(true);
            this.DeformLeaf(0f);
            this.PlayFoley(
                this._theme ? this._theme.PageSound : GrimoireFoley.Page
            );
            return true;
        }

        /// <summary>Cancels turn.</summary>
        public void CancelTurn()
        {
            if (this._turnTime < 0)
            {
                return;
            }

            this._turnTime = -1;
            this._leaf.gameObject.SetActive(false);
            Action complete = this._turnComplete;
            this._turnComplete = null;
            this._turnView = null;
            complete?.Invoke();
        }

        /// <summary>Sets dissolve.</summary>
        /// <param name="cutoff">The cutoff.</param>
        private void SetDissolve(float cutoff)
        {
            if (this._dissolveRenderers == null)
            {
                return;
            }

            this._properties ??= new MaterialPropertyBlock();
            foreach (MeshRenderer renderer in this._dissolveRenderers)
            {
                if (!renderer)
                {
                    continue;
                }

                renderer.GetPropertyBlock(this._properties);
                this._properties.SetFloat(GrimoirePropConstants.Cutoff, cutoff);
                renderer.SetPropertyBlock(this._properties);
            }
        }

        /// <summary>Releases resources owned by the component.</summary>
        private void OnDestroy()
        {
            if (this._alignment)
            {
                FixedRoomAlignment.SetInterfaceLight(null);
            }

            if (this._animatedLeaf)
            {
                Destroy(this._animatedLeaf);
            }

            this._pageCapture?.Dispose();
        }

        /// <summary>Computes burst.</summary>
        private void Burst()
        {
            this._dust.Stop(
                true,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );
            this._dust.Play(true);
            this._standDust.Stop(
                true,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );
            this._standDust.Play(true);
        }

        /// <summary>
        /// Prepares the mutable leaf and its reusable buffers.
        /// </summary>
        private void PreparePageTurn()
        {
            this._dissolveRenderers = this
                ._book.GetComponentsInChildren<MeshRenderer>(true)
                .Concat(this._stand.GetComponentsInChildren<MeshRenderer>(true))
                .ToArray();
            this._animatedLeaf = this
                ._leaf.GetComponentInChildren<MeshFilter>(true)
                .mesh;
            this._leafRenderer =
                this._leaf.GetComponentInChildren<MeshRenderer>(true);
            this._animatedLeaf.MarkDynamic();
            this._sourceVertices = this._animatedLeaf.vertices;
            this._turnedVertices = new Vector3[this._sourceVertices.Length];
        }

        /// <summary>Updates anchor.</summary>
        private void UpdateAnchor()
        {
            if (this._alignment && this._alignment.ContentTransform)
            {
                Transform content = this._alignment.ContentTransform;
                Quaternion rotation2 =
                    content.rotation
                    * (
                        this._runtimeAnchor
                            ? this._runtimeRoomPose.rotation
                            : this._roomRotation
                    );
                this.transform.SetPositionAndRotation(
                    content.TransformPoint(
                        this._runtimeAnchor
                            ? this._runtimeRoomPose.position
                            : this._roomPosition
                    ),
                    rotation2
                );
            }
        }

        /// <summary>Computes deform leaf.</summary>
        /// <param name="progress">The progress.</param>
        private void DeformLeaf(float progress)
        {
            float direction = this._reverseTurn ? -1 : 1;
            float easing = Mathf.SmoothStep(0f, 1f, progress);
            float curvature =
                Mathf.Sin(easing * Mathf.PI)
                * GameConfiguration.Float(Ui_Book_DeformLeaf_Curvature);
            for (int i = 0; i < this._sourceVertices.Length; i++)
            {
                Vector3 p = this._sourceVertices[i];
                float u = p.x / GameConfiguration.Float(Ui_Book_DeformLeaf_U);
                float twist =
                    Mathf.Sin(easing * Mathf.PI)
                    * p.y
                    * GameConfiguration.Float(Ui_Book_DeformLeaf_Twist);
                float angle =
                    (easing * Mathf.PI)
                    - (
                        curvature
                        * GameConfiguration.Float(Ui_Book_DeformLeaf_Angle)
                    )
                    + twist;
                float tip = angle + (curvature * u);
                float x,
                    z;
                if (
                    Mathf.Abs(curvature)
                    < GameConfiguration.Float(Ui_Book_DeformLeaf_Value)
                )
                {
                    x = p.x * Mathf.Cos(angle);
                    z = -p.x * Mathf.Sin(angle);
                }
                else
                {
                    float radius =
                        GameConfiguration.Float(Ui_Book_DeformLeaf_Radius)
                        / curvature;
                    x = radius * (Mathf.Sin(tip) - Mathf.Sin(angle));
                    z = radius * (Mathf.Cos(tip) - Mathf.Cos(angle));
                }

                this._turnedVertices[i] = new Vector3(
                    direction
                        * (
                            x
                            + (p.z * Mathf.Sin(tip))
                            + (
                                GameConfiguration.Float(
                                    Ui_Book_DeformLeaf_TurnedVerticesI_X
                                ) * Mathf.Cos(easing * Mathf.PI)
                            )
                        ),
                    p.y,
                    z + (p.z * Mathf.Cos(tip))
                );
            }

            this._animatedLeaf.vertices = this._turnedVertices;
            this._animatedLeaf.RecalculateNormals();
            this._animatedLeaf.RecalculateBounds();
        }

        /// <summary>
        /// Updates the grimoire prop after the frame&apos;s regular updates.
        /// </summary>
        private void LateUpdate()
        {
            if (this._stationary)
            {
                if (this.IsTurningPage)
                {
                    this.UpdatePageAndDissolve();
                }

                return;
            }

            this.UpdateAnchor();

            // Calibration owns the room pose; suppress the prop while that pose
            // is unavailable.
            bool localized = !this._alignment || this._alignment.IsLocalized;
            if (!localized)
            {
                this._book.gameObject.SetActive(false);
                this._stand.gameObject.SetActive(false);
                this.CancelTurn();
                this._glow.enabled = false;
                if (this._motes.isPlaying)
                {
                    this._motes.Stop(
                        true,
                        ParticleSystemStopBehavior.StopEmittingAndClear
                    );
                }

                return;
            }

            if (this._bookRequested && !this._book.gameObject.activeSelf)
            {
                this._book.localScale = Vector3.one;
                this._book.gameObject.SetActive(true);
                this._stand.gameObject.SetActive(true);
                if (this._magical)
                {
                    this._motes.Play(true);
                }
            }

            this.UpdatePageAndDissolve();

            this.UpdateMagicLighting();
        }

        /// <summary>
        /// Updates the book's magical glow and sigil emission for the current
        /// animation state.
        /// </summary>
        private void UpdateMagicLighting()
        {
            float pulse = this._reducedMotion
                ? GameConfiguration.Float(Ui_Book_LateUpdate_Pulse)
                : GameConfiguration.Float(Ui_Book_LateUpdate_Pulse2)
                    + (
                        GameConfiguration.Float(Ui_Book_LateUpdate_Pulse3)
                        * Mathf.Sin(
                            Time.unscaledTime
                                * GameConfiguration.Float(
                                    Ui_Book_LateUpdate_Pulse4
                                )
                        )
                    );
            bool dissipating = this._vanishTime >= 0;
            bool lightVisible = this._bookRequested || dissipating;
            if (this._glow.enabled != lightVisible)
            {
                this._glow.enabled = lightVisible;
            }

            Color candle = this._theme
                ? this._theme.Paper
                : GrimoireThemeDefaults.Parchment;
            Color amber = this._theme
                ? this._theme.Pressed
                : GrimoireThemeDefaults.Pressed;
            this._glow.color = this._magical || dissipating ? amber : candle;
            this._glow.intensity = dissipating
                ? GameConfiguration.Float(Ui_Book_LateUpdate_Intensity)
                    * (
                        1f
                        - Mathf.Clamp01(
                            (Time.unscaledTime - this._vanishTime)
                                / GameConfiguration.Float(
                                    Ui_Book_LateUpdate_Intensity2
                                )
                        )
                    )
                : GameConfiguration.Float(Ui_Book_LateUpdate_Intensity3);
            this._properties ??= new MaterialPropertyBlock();
            foreach (Renderer sigil in this._sigils)
            {
                sigil.GetPropertyBlock(this._properties);
                Color setColorInput =
                    (
                        this._theme
                            ? this._theme.Hover
                            : GrimoireThemeDefaults.Amber
                    )
                    * this._magical switch
                    {
                        true => pulse
                            * GameConfiguration.Float(
                                Ui_Book_LateUpdate_SetColorArg22
                            ),
                        false => GameConfiguration.Float(
                            Ui_Book_LateUpdate_SetColorArg23
                        ),
                    };
                this._properties.SetColor(
                    GrimoirePropConstants.EmissionColor,
                    setColorInput
                );
                sigil.SetPropertyBlock(this._properties);
            }
        }

        /// <summary>
        /// Advances the book dissolution and page turn animations.
        /// </summary>
        private void UpdatePageAndDissolve()
        {
            if (this._vanishTime >= 0)
            {
                float t = Mathf.Clamp01(
                    (Time.unscaledTime - this._vanishTime)
                        / GameConfiguration.Float(Ui_Book_LateUpdate_T)
                );
                this.SetDissolve(Mathf.SmoothStep(0f, 1f, t));
                if (t >= 1f)
                {
                    this._book.gameObject.SetActive(false);
                    this._stand.gameObject.SetActive(false);
                    this.SetDissolve(0f);
                    this._vanishTime = -1;
                }
            }

            if (this._turnTime >= 0)
            {
                float t = this.TurnProgress;
                this._turnView?.UpdateTurnSides(t);
                this.DeformLeaf(t);
                if (t >= 1f)
                {
                    this.CancelTurn();
                }
            }
        }

        /// <summary>
        /// Shows the book or starts its disappearance animation.
        /// </summary>
        /// <param name="visible">The visible.</param>
        /// <param name="animate">The animate.</param>
        private void UpdateBookVisibility(bool visible, bool animate)
        {
            if (this._bookRequested != visible)
            {
                this._bookRequested = visible;
                if (visible)
                {
                    this._vanishTime = -1;
                    this._book.localScale = Vector3.one;
                    this.SetDissolve(0f);
                    this._book.gameObject.SetActive(true);
                    this._stand.gameObject.SetActive(true);
                    if (Application.isPlaying && animate)
                    {
                        this.Burst();
                        this.PlayFoley(GrimoireFoley.Summon);
                    }
                }
                else
                {
                    if (Application.isPlaying && animate)
                    {
                        this.Burst();
                        this._vanishTime = Time.unscaledTime;
                        this.PlayFoley(GrimoireFoley.Dissolve);
                    }
                    else
                    {
                        this._book.gameObject.SetActive(false);
                        this._stand.gameObject.SetActive(false);
                    }
                }
            }
        }

        private void PlayFoley(AudioClip clip) =>
            GrimoireFoley.Play(this._book.gameObject, ref this._foley, clip);

        /// <summary>Starts or stops the ambient magical particles.</summary>
        /// <param name="visible">The visible.</param>
        /// <param name="magic">The magic.</param>
        private void UpdateAmbientMotes(bool visible, bool magic)
        {
            if (Application.isPlaying)
            {
                if (visible && magic && !this._motes.isPlaying)
                {
                    this._motes.Play(true);
                }

                if ((!visible || !magic) && this._motes.isPlaying)
                {
                    this._motes.Stop(
                        true,
                        ParticleSystemStopBehavior.StopEmitting
                    );
                }
            }
        }
    }
}
