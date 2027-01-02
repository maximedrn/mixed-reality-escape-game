namespace Project.Interface
{
    using Project.Core.Configuration;
    using UnityEngine;
    using static Project.Interface.Constants.PlayerConditionConstants;

    /// <summary>Owns the injury material and the active gameplay camera.</summary>
    public sealed class PlayerInjuryEffect : MonoBehaviour
    {
        private static PlayerInjuryEffect _active;

        [SerializeField]
        private Material _template;

        [SerializeField]
        private PlayerHeartbeatAudio _heartbeat;

        private Camera _camera;
        private Material _material;
        private float _pulseStrength;
        private bool _critical;
        private bool _suspended;

        internal Material Template => this._template;

        /// <summary>Supplies the material only to the injured player's camera.</summary>
        /// <param name="camera">The camera building its render passes.</param>
        /// <param name="material">The active injury material.</param>
        /// <param name="critical">Whether the scene needs a grayscale pass.</param>
        /// <returns>Whether the camera must render an injury effect.</returns>
        internal static bool TryGetPass(
            Camera camera,
            out Material material,
            out bool critical
        )
        {
            material = HidingFeedback.Grade(camera);
            if (material)
            {
                critical = true;
                return true;
            }

            PlayerInjuryEffect active = _active;
            bool visible =
                active && !active._suspended && active._camera == camera;
            material = visible ? active._material : null;
            critical = visible && active._critical;
            return visible;
        }

        /// <summary>Activates the corresponding injury effect.</summary>
        /// <param name="camera">The active gameplay view.</param>
        /// <param name="critical">Whether only one heart remains.</param>
        internal void Show(Camera camera, bool critical)
        {
            if (
                !this._material
                || (this._camera == camera && this._critical == critical)
            )
            {
                return;
            }

            this._camera = camera;
            this._critical = critical;
            this._pulseStrength = GameConfiguration.Float(
                SettingId.Ui_Injury_HeartbeatPulse
            );
            this._material.SetFloat(
                BloodCoverage,
                GameConfiguration.Float(SettingId.Ui_Injury_BloodCoverage)
            );
            this._material.SetFloat(
                BloodOpacity,
                GameConfiguration.Float(
                    critical
                        ? SettingId.Ui_Injury_CriticalBloodOpacity
                        : SettingId.Ui_Injury_BloodOpacity
                )
            );
            this._material.SetFloat(
                SceneSaturation,
                1f
                    + GameConfiguration.Float(
                        SettingId.Ui_Injury_CriticalSaturation
                    ) / Percent
            );
            this._material.SetFloat(
                SceneExposure,
                GameConfiguration.Float(SettingId.Ui_Injury_CriticalExposure)
            );
            this._material.SetFloat(
                Vignette,
                GameConfiguration.Float(SettingId.Ui_Injury_CriticalVignette)
            );
            _active = this;
            this.enabled = true;
            if (!this._suspended)
            {
                this.StartHeartbeat();
            }
        }

        /// <summary>Stops rendering and playback when the session leaves play.</summary>
        internal void Hide() => this.enabled = false;

        /// <summary>Prepares the one local material used by both states.</summary>
        private void Awake()
        {
            if (this._template)
            {
                this._material = new Material(this._template);
            }

            this.enabled = false;
        }

        /// <summary>Synchronizes a small opacity pulse to the audio clock.</summary>
        private void Update() =>
            this._material.SetFloat(
                BloodPulse,
                this._heartbeat.Tick() * this._pulseStrength
            );

        /// <summary>Stops audio while the headset suspends the player.</summary>
        /// <param name="paused">Whether the platform suspended the app.</param>
        private void OnApplicationPause(bool paused)
        {
            this._suspended = paused;
            if (!this._camera)
            {
                return;
            }

            if (paused)
            {
                this._heartbeat.Stop();
                this._material.SetFloat(BloodPulse, 0f);
            }
            else
            {
                this.StartHeartbeat();
            }
        }

        /// <summary>Starts the beat for the current number of hearts.</summary>
        private void StartHeartbeat() =>
            this._heartbeat.Begin(
                GameConfiguration.Float(
                    this._critical
                        ? SettingId.Ui_Injury_CriticalBpm
                        : SettingId.Ui_Injury_BloodBpm
                ),
                GameConfiguration.Float(SettingId.Ui_Injury_HeartbeatVolume)
            );

        /// <summary>Releases the camera and cancels scheduled beats.</summary>
        private void OnDisable()
        {
            if (_active == this)
            {
                _active = null;
            }

            this._camera = null;
            this._heartbeat.Stop();
        }

        /// <summary>Destroys the instance material.</summary>
        private void OnDestroy() => Destroy(this._material);
    }
}
