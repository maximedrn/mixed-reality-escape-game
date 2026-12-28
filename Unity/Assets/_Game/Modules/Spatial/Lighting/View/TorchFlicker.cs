namespace Project.Spatial.Infrastructure
{
    using Project.Core.Configuration;
    using UnityEngine;

    /// <summary>
    /// Irregular low-frequency flame movement and lighting without rapid
    /// flashes.
    /// </summary>
    internal sealed class TorchFlicker : MonoBehaviour
    {
        private Light _source;
        private Light _fill;
        private Transform _flame;
        private Vector3 _restScale;
        private float _intensity;
        private float _phase;
        private float _fillIntensity;

        /// <summary>
        /// Assigns the dependencies and settings used by the torch flicker.
        /// </summary>
        /// <param name="source">The input to read or transform.</param>
        /// <param name="flame">The flame.</param>
        /// <param name="intensity">The intensity.</param>
        /// <param name="phase">The phase.</param>
        /// <param name="fill">The fill.</param>
        internal void Configure(
            Light source,
            Transform flame,
            float intensity,
            float phase,
            Light fill = null
        )
        {
            this._source = source;
            this._flame = flame;
            this._intensity = intensity;
            this._phase = phase;
            this._fill = fill;
            this._fillIntensity = fill ? fill.intensity : 0f;
            this._restScale = flame.localScale;
            source.intensity = intensity;
        }

        /// <summary>Updates the torch flicker for the current frame.</summary>
        private void Update()
        {
            if (!this._source || !this._flame)
            {
                return;
            }

            float t = Time.unscaledTime;
            float pulseInput =
                this._phase
                + GameConfiguration.Float(SettingId.Room_Torch_Update_Pulse2);
            float pulse = Mathf.PerlinNoise(
                (t * GameConfiguration.Float(SettingId.Room_Torch_Update_Pulse))
                    + this._phase,
                pulseInput
            );
            float tremor = Mathf.PerlinNoise(
                t * GameConfiguration.Float(SettingId.Room_Torch_Update_Tremor),
                this._phase
            );
            float strength =
                GameConfiguration.Float(SettingId.Room_Torch_Update_Strength)
                + (
                    pulse
                    * GameConfiguration.Float(
                        SettingId.Room_Torch_Update_Strength2
                    )
                )
                + (
                    tremor
                    * GameConfiguration.Float(
                        SettingId.Room_Torch_Update_Strength3
                    )
                );

            // Animate the flame geometry, with only a slow and subtle change in
            // light output.
            float lightStrength =
                GameConfiguration.Float(
                    SettingId.Room_Torch_Update_LightStrength
                )
                + (
                    Mathf.PerlinNoise(
                        (
                            t
                            * GameConfiguration.Float(
                                SettingId.Room_Torch_Update_LightStrength2
                            )
                        ) + this._phase,
                        this._phase
                    )
                    * GameConfiguration.Float(
                        SettingId.Room_Torch_Update_LightStrength3
                    )
                );
            this._source.intensity = this._intensity * lightStrength;
            if (this._fill)
            {
                this._fill.intensity = this._fillIntensity * lightStrength;
            }

            float pointZ =
                GameConfiguration.Float(
                    SettingId.Room_Torch_Update_LocalScale_Z
                )
                - (
                    pulse
                    * GameConfiguration.Float(
                        SettingId.Room_Torch_Update_LocalScale_Z2
                    )
                );
            this._flame.localScale = Vector3.Scale(
                this._restScale,
                new Vector3(
                    GameConfiguration.Float(
                        SettingId.Room_Torch_Update_LocalScale_X
                    )
                        - (
                            pulse
                            * GameConfiguration.Float(
                                SettingId.Room_Torch_Update_LocalScale_X2
                            )
                        ),
                    strength,
                    pointZ
                )
            );
            float eulerInput =
                (
                    pulse
                    - GameConfiguration.Float(
                        SettingId.Room_Torch_Update_LocalRotation
                    )
                )
                * GameConfiguration.Float(
                    SettingId.Room_Torch_Update_LocalRotation2
                );
            this._flame.localRotation = Quaternion.Euler(0f, 0f, eulerInput);
        }
    }
}
