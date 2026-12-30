namespace Project.Spatial.Infrastructure
{
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using Project.Spatial.Constants;
    using UnityEngine;

    /// <summary>
    /// Varies firelight while the shadow source stays stable.
    /// </summary>
    public sealed class TorchFlicker : MonoBehaviour
    {
        [SerializeField]
        private Light _source;

        [SerializeField]
        private Light _glow;

        [SerializeField]
        private float _baseIntensity;

        [SerializeField]
        private float _baseGlow;

        [SerializeField]
        private float _phase;

        private float _rate;
        private float _depth;

        /// <summary>Gets the light driven by the fire envelope.</summary>
        public Light Source => this._source;

        /// <summary>Finds the matching flame of a wall fixture.</summary>
        /// <param name="light">Light next to the wick.</param>
        /// <returns>The closest flame in the exported fixture.</returns>
        public static Transform FindSconceFlame(Light light)
        {
            if (
                light.name != RoomAppearanceConstants.LowAmberTorchlight
                || !light.transform.parent
            )
            {
                return null;
            }

            return NearestSibling(
                light.transform,
                RoomAppearanceConstants.SmallFlickeringFlame
            );
        }

        /// <summary>
        /// Upgrades a sconce authored before firelight was animated.
        /// </summary>
        /// <param name="source">One of the recorded lights in the room.</param>
        /// <returns>The flame if the light belongs to a sconce.</returns>
        public static Transform BindSavedSconce(Light source)
        {
            Transform parent = source.transform.parent;
            if (
                source.name != RoomAppearanceConstants.LowAmberTorchlight
                || !parent
            )
            {
                return null;
            }

            TorchFlicker fire = parent.GetComponent<TorchFlicker>();
            bool needsBinding =
                !fire || (fire._source && fire._source != source);
            if (needsBinding && !source.TryGetComponent(out fire))
            {
                fire = source.gameObject.AddComponent<TorchFlicker>();
                fire._phase = source.transform.position.sqrMagnitude;
            }

            if (!fire._source)
            {
                Transform fill = NearestSibling(
                    source.transform,
                    RoomAppearanceConstants.LocalTorchGlow
                );
                fire.Configure(
                    source,
                    source.intensity,
                    fire._phase,
                    fill ? fill.GetComponent<Light>() : null
                );
            }

            return NearestSibling(
                source.transform,
                RoomAppearanceConstants.SmallFlickeringFlame
            );
        }

        /// <summary>
        /// Binds the stable position and intensity of each light.
        /// </summary>
        /// <param name="source">The main light emitted by the wick.</param>
        /// <param name="intensity">The authored mean intensity.</param>
        /// <param name="phase">
        /// Offset that desynchronizes nearby flames.
        /// </param>
        /// <param name="glow">
        /// The warm fill for a wall sconce, if present.
        /// </param>
        public void Configure(
            Light source,
            float intensity,
            float phase,
            Light glow = null
        )
        {
            this._source = source;
            this._glow = glow;
            this._baseIntensity = intensity;
            this._baseGlow = glow ? glow.intensity : 0f;
            this._phase = phase;
            source.intensity = intensity;
        }

        /// <summary>Relinks fixture parts in a flattened room export.</summary>
        /// <param name="origin">The authored main light.</param>
        /// <param name="partName">Name of the flame or local fill.</param>
        /// <returns>The matching part nearest the light.</returns>
        private static Transform NearestSibling(
            Transform origin,
            string partName
        )
        {
            Transform nearest = null;
            float best = float.PositiveInfinity;
            foreach (Transform part in origin.parent)
            {
                if (part.name != partName)
                {
                    continue;
                }

                float distance = (part.position - origin.position).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    nearest = part;
                }
            }

            return nearest;
        }

        /// <summary>Reads the firelight envelope once per fixture.</summary>
        private void OnEnable()
        {
            this._rate = GameConfiguration.Float(
                SettingId.Room_Torch_Update_Pulse
            );
            this._depth = GameConfiguration.Float(
                SettingId.Room_Torch_LightDepth
            );
        }

        /// <summary>
        /// Uses coherent noise to avoid abrupt intensity changes.
        /// </summary>
        private void Update()
        {
            if (!this._source || !this._source.enabled)
            {
                return;
            }

            float time = Time.unscaledTime * this._rate;
            float pulse =
                Mathf.PerlinNoise(time + this._phase, this._phase)
                - UnitConstants.Half;
            float power = 1f + (pulse * this._depth);
            this._source.intensity = this._baseIntensity * power;
            if (this._glow)
            {
                this._glow.intensity = this._baseGlow * power;
            }
        }
    }
}
