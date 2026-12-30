namespace Project.Spatial
{
    using Project.Core.Constants;
    using UnityEngine;
    using UnityEngine.Rendering;

    /// <summary>
    /// Installs the baked HDR environment once per room load.
    /// </summary>
    public sealed class RoomHdri : MonoBehaviour
    {
        [SerializeField]
        private Cubemap _illumination;

        [SerializeField]
        private Material _sky;

        [SerializeField]
        private Vector3[] _irradiance;

        [SerializeField]
        private float _reflection;

        /// <summary>Stores the lighting baked from the HDR texture.</summary>
        /// <param name="light">The filtered HDR reflection cube.</param>
        /// <param name="sky">Sky material using the same HDR image.</param>
        /// <param name="coefficients">
        /// RGB spherical-harmonic coefficients.
        /// </param>
        /// <param name="reflection">
        /// Global reflection weight for the room.
        /// </param>
        public void Bind(
            Cubemap light,
            Material sky,
            Vector3[] coefficients,
            float reflection
        )
        {
            this._illumination = light;
            this._sky = sky;
            this._irradiance = coefficients;
            this._reflection = reflection;
        }

        /// <summary>
        /// Restores image-based lighting without a runtime capture.
        /// </summary>
        public void Apply()
        {
            if (!this._illumination)
            {
                return;
            }

            SphericalHarmonicsL2 probe = default;
            for (int i = 0; i < this._irradiance.Length; ++i)
            {
                Vector3 rgb = this._irradiance[i];
                probe[0, i] = rgb.x;
                probe[1, i] = rgb.y;
                probe[UnitConstants.DiameterFactor, i] = rgb.z;
            }

            RenderSettings.skybox = this._sky;
            RenderSettings.ambientMode = AmbientMode.Custom;
            RenderSettings.ambientProbe = probe;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = this._illumination;
            RenderSettings.reflectionIntensity = this._reflection;
        }

        /// <summary>
        /// Applies the environment after loading the room scene.
        /// </summary>
        private void OnEnable() => this.Apply();
    }
}
