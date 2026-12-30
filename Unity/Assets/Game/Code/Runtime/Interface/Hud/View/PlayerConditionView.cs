namespace Project.Interface
{
    using Project.Core.Configuration;
    using Project.Interface.Constants;
    using UnityEngine;
    using UnityEngine.Rendering;
    using UnityEngine.Rendering.Universal;

    /// <summary>Shows the injury state on the active headset camera.</summary>
    public sealed class PlayerConditionView : MonoBehaviour
    {
        [SerializeField]
        private Shader _bloodShader;

        private MeshRenderer _blood;
        private Mesh _mesh;
        private Material _material;
        private Volume _volume;
        private VolumeProfile _profile;
        private UniversalAdditionalCameraData _camera;
        private LayerMask _oldMask;
        private bool _oldPostProcessing;

        /// <summary>Registers the packaged headset overlay shader.</summary>
        /// <param name="bloodShader">The transparent blood vignette.</param>
        public void Configure(Shader bloodShader) =>
            this._bloodShader = bloodShader;

        /// <summary>Shows the effect for the remaining hearts.</summary>
        /// <param name="view">The active game camera.</param>
        /// <param name="hearts">The player's remaining hearts.</param>
        internal void Show(Camera view, int hearts)
        {
            UniversalAdditionalCameraData criticalView =
                view && hearts == PlayerConditionConstants.CriticalHearts
                    ? view.GetUniversalAdditionalCameraData()
                    : null;
            if (!criticalView)
            {
                this.RestoreCamera();
            }
            else if (this._camera != criticalView)
            {
                this.RestoreCamera();
                this.EnableGrayscale(criticalView);
            }

            if (
                view
                && this._bloodShader
                && (
                    criticalView
                    || hearts == PlayerConditionConstants.BloodHearts
                )
            )
            {
                this.ShowBlood(view, criticalView);
            }
            else if (this._blood)
            {
                this._blood.gameObject.SetActive(false);
            }
        }

        /// <summary>Returns the camera to its original configuration.</summary>
        private void RestoreCamera()
        {
            if (this._volume)
            {
                this._volume.enabled = false;
            }

            if (this._camera)
            {
                this._camera.volumeLayerMask = this._oldMask;
                this._camera.renderPostProcessing = this._oldPostProcessing;
            }

            this._camera = null;
        }

        /// <summary>Enables grayscale on the active camera.</summary>
        /// <param name="camera">The active camera's URP data.</param>
        private void EnableGrayscale(UniversalAdditionalCameraData camera)
        {
            if (!this._volume)
            {
                this._profile =
                    ScriptableObject.CreateInstance<VolumeProfile>();
                ColorAdjustments color = this._profile.Add<ColorAdjustments>();
                color.saturation.Override(
                    GameConfiguration.Float(
                        SettingId.Ui_Injury_CriticalSaturation
                    )
                );
                this._volume = this.gameObject.AddComponent<Volume>();
                this._volume.isGlobal = true;
                this._volume.priority = PlayerConditionConstants.VolumePriority;
                this._volume.sharedProfile = this._profile;
            }

            this._camera = camera;
            this._oldPostProcessing = camera.renderPostProcessing;
            this._oldMask = camera.volumeLayerMask;
            camera.volumeLayerMask =
                this._oldMask.value | (1 << this._volume.gameObject.layer);
            camera.renderPostProcessing = true;
            this._volume.enabled = true;
        }

        /// <summary>Places the overlay where both eyes can render it.</summary>
        /// <param name="view">The active game camera.</param>
        /// <param name="critical">Whether only one heart remains.</param>
        private void ShowBlood(Camera view, bool critical)
        {
            if (!this._blood)
            {
                GameObject overlay = new(nameof(PlayerConditionView));
                this._mesh = new Mesh
                {
                    vertices = PlayerConditionConstants.ScreenCorners,
                    triangles = PlayerConditionConstants.ScreenTriangles,
                };
                overlay.AddComponent<MeshFilter>().sharedMesh = this._mesh;
                this._material = new Material(this._bloodShader);
                this._blood = overlay.AddComponent<MeshRenderer>();
                this._blood.shadowCastingMode = ShadowCastingMode.Off;
                this._blood.receiveShadows = false;
                this._blood.sharedMaterial = this._material;
            }

            SettingId density = critical
                ? SettingId.Ui_Injury_CriticalBloodOpacity
                : SettingId.Ui_Injury_BloodOpacity;
            this._material.SetFloat(
                PlayerConditionConstants.Opacity,
                GameConfiguration.Float(density)
            );
            this._material.SetFloat(
                PlayerConditionConstants.Critical,
                critical ? 1f : 0f
            );

            Transform overlayFrame = this._blood.transform;
            overlayFrame.SetParent(view.transform, false);
            overlayFrame.localPosition =
                Vector3.forward
                * (view.nearClipPlane + PlayerConditionConstants.CullingDepth);
            this._blood.gameObject.SetActive(true);
        }

        /// <summary>Clears effects when the view is disabled.</summary>
        private void OnDisable() => this.Show(null, 0);

        /// <summary>Disposes runtime render assets.</summary>
        private void OnDestroy()
        {
            if (this._blood)
            {
                Destroy(this._blood.gameObject);
            }

            Destroy(this._mesh);
            Destroy(this._material);
            if (this._profile)
            {
                foreach (VolumeComponent effect in this._profile.components)
                {
                    Destroy(effect);
                }

                Destroy(this._profile);
            }
        }
    }
}
