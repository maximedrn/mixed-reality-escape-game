namespace Project.Spatial.Infrastructure
{
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using Project.Spatial.Constants;
    using UnityEngine;
    using static Project.Spatial.Constants.RoomLightFogConstants;

    /// <summary>
    /// Publishes the actual room lights to the stereo depth-fog pass.
    /// </summary>
    public sealed class RoomLightFog : MonoBehaviour
    {
        /// <summary>Resource used by fixed rooms and the Quest capture scene.</summary>
        public const string PrefabResource = "Effects/Atmosphere/RoomFog";

        private static readonly int _eyeLightId = Shader.PropertyToID(
            RoomLightFogConstants.RoomFogEyeLight
        );

        private static readonly int _fogColorId = Shader.PropertyToID(
            RoomLightFogConstants.RoomFogColor
        );

        private static readonly int _fogParametersId = Shader.PropertyToID(
            RoomLightFogConstants.RoomFogParameters
        );

        private static readonly int _lightCountId = Shader.PropertyToID(
            RoomLightFogConstants.RoomFogLightCount
        );

        private static readonly int _positionsId = Shader.PropertyToID(
            RoomLightFogConstants.RoomFogLightPositions
        );

        private static readonly int _colorsId = Shader.PropertyToID(
            RoomLightFogConstants.RoomFogLightColors
        );

        private static readonly int _directionsId = Shader.PropertyToID(
            RoomLightFogConstants.RoomFogLightDirections
        );

        private static RoomLightFog _active;
        private readonly Vector4[] _positions = new Vector4[MaximumLights];

        private readonly Vector4[] _colors = new Vector4[MaximumLights];
        private readonly Vector4[] _directions = new Vector4[MaximumLights];
        private Transform _eye;
        private Light[] _lights;
        private int _lightBudget = MaximumLights;

        /// <summary>Gets or sets the interface light.</summary>
        internal static Light InterfaceLight { get; set; }

        /// <summary>Gets a value indicating whether active.</summary>
        internal static bool IsActive => _active && _active.isActiveAndEnabled;

        /// <summary>Activates the room prefab and returns its particle controller.</summary>
        internal static RoomAtmosphere Attach(Transform room)
        {
            RoomLightFog fog = room.GetComponentInChildren<RoomLightFog>(true);
            if (!fog)
            {
                GameObject prefab = Resources.Load<GameObject>(PrefabResource);
                if (!prefab)
                {
                    return null;
                }

                fog = Instantiate(prefab, room, false)
                    .GetComponent<RoomLightFog>();
            }

            if (!fog || !fog.isActiveAndEnabled)
            {
                return null;
            }

            fog.Configure(room);
            return fog.GetComponent<RoomAtmosphere>();
        }

        private void Configure(Transform room)
        {
            if (Application.platform == RuntimePlatform.Android)
            {
                int count = GameConfiguration.Integer(
                    SettingId.Room_Fog_QuestLights
                );
                this._lightBudget = Mathf.Clamp(count, 1, MaximumLights);
            }

            this._lights = room.GetComponentsInChildren<Light>(true);
            System.Array.Sort(
                this._lights,
                (a, b) =>
                    (
                        b.type == LightType.Spot
                            ? b.intensity
                            : b.intensity
                                * GameConfiguration.Float(
                                    SettingId.Room_Fog_NonSpotPriority
                                )
                    ).CompareTo(
                        a.type == LightType.Spot
                            ? a.intensity
                            : a.intensity
                                * GameConfiguration.Float(
                                    SettingId.Room_Fog_NonSpotPriority
                                )
                    )
            );
            _active = this;
            OVRCameraRig rig = FindFirstObjectByType<OVRCameraRig>();
            this._eye = rig
                ? rig.centerEyeAnchor
                : ((bool)Camera.main) switch
                {
                    true => Camera.main.transform,
                    false => null,
                };
            Shader.SetGlobalColor(
                _fogColorId,
                new Color(
                    GameConfiguration.Float(SettingId.Room_Fog_Color_R),
                    GameConfiguration.Float(SettingId.Room_Fog_Color_G),
                    GameConfiguration.Float(SettingId.Room_Fog_Color_B)
                )
            );

            // Exponential extinction leaves only a very short unlit viewing
            // distance.
            Shader.SetGlobalVector(
                _fogParametersId,
                new Vector4(
                    GameConfiguration.Float(SettingId.Room_Fog_Density),
                    GameConfiguration.Float(SettingId.Room_Fog_ClearDistance),
                    GameConfiguration.Float(SettingId.Room_Fog_LitDensity),
                    GameConfiguration.Float(SettingId.Room_Fog_Scattering)
                )
            );
            this.PublishLights();
        }

        /// <summary>
        /// Registers the component with its runtime dependencies.
        /// </summary>
        private void OnEnable()
        {
            if (this._lights != null)
            {
                _active = this;
            }

            OVRCameraRig rig = FindFirstObjectByType<OVRCameraRig>();
            this._eye = rig
                ? rig.centerEyeAnchor
                : ((bool)Camera.main) switch
                {
                    true => Camera.main.transform,
                    false => null,
                };
        }

        /// <summary>
        /// Releases the component&apos;s active subscriptions or resources.
        /// </summary>
        private void OnDisable()
        {
            if (_active == this)
            {
                _active = null;
            }
        }

        /// <summary>
        /// Updates the room light fog after the frame&apos;s regular updates.
        /// </summary>
        private void LateUpdate()
        {
            if (_active == this)
            {
                this.PublishLights();
            }
        }

        /// <summary>Publishes lights.</summary>
        private void PublishLights()
        {
            int count = 0;
            float eyeLight = 0f;
            Vector3 eyePosition = this._eye
                ? this._eye.position
                : this.transform.position;
            foreach (Light light in this._lights)
            {
                if (light != InterfaceLight)
                {
                    this.AddLight(light, eyePosition, ref count, ref eyeLight);
                }

                if (count >= this._lightBudget)
                {
                    break;
                }
            }

            // Room lights remain in the fog while the grimoire appears or
            // vanishes.
            // Its local glow still influences visibility around the player's
            // eyes.
            if (InterfaceLight && InterfaceLight.isActiveAndEnabled)
            {
                float radius = Mathf.Max(
                    GameConfiguration.Float(
                        SettingId.Room_Fog_UiLightMinRadius
                    ),
                    InterfaceLight.range
                );
                float falloff = Mathf.Clamp01(
                    1f
                        - (
                            (
                                eyePosition - InterfaceLight.transform.position
                            ).sqrMagnitude / (radius * radius)
                        )
                );
                float maxInput =
                    Mathf.Clamp01(
                        InterfaceLight.intensity
                            / GameConfiguration.Float(
                                SettingId.Room_Fog_UiLightIntensity
                            )
                    )
                    * falloff
                    * falloff;
                eyeLight = Mathf.Max(eyeLight, maxInput);
            }

            Shader.SetGlobalFloat(_eyeLightId, eyeLight);
            Shader.SetGlobalInt(_lightCountId, count);
            Shader.SetGlobalVectorArray(_positionsId, this._positions);
            Shader.SetGlobalVectorArray(_colorsId, this._colors);
            Shader.SetGlobalVectorArray(_directionsId, this._directions);
        }

        /// <summary>
        /// Adds an eligible light to the fog shader data and calculates its
        /// influence at the player's eyes.
        /// </summary>
        /// <param name="light">The light.</param>
        /// <param name="eyePosition">The eye position.</param>
        /// <param name="count">The count.</param>
        /// <param name="eyeLight">The eye light.</param>
        private void AddLight(
            Light light,
            Vector3 eyePosition,
            ref int count,
            ref float eyeLight
        )
        {
            if (
                !light
                || !light.isActiveAndEnabled
                || light.type == LightType.Directional
                || light.intensity <= 0f
                || count == MaximumLights
            )
            {
                return;
            }

            Vector3 p = light.transform.position;
            float radius = Mathf.Max(
                GameConfiguration.Float(SettingId.Room_Fog_RoomLightMinRadius),
                light.range
            );
            this._positions[count] = new Vector4(
                p.x,
                p.y,
                p.z,
                1f / (radius * radius)
            );
            Color c = light.color;
            float strength = Mathf.Clamp01(
                light.intensity
                    / (light.type == LightType.Point) switch
                    {
                        true => GameConfiguration.Float(
                            SettingId.Room_Fog_PointLightIntensity
                        ),
                        false => GameConfiguration.Float(
                            SettingId.Room_Fog_SpotLightIntensity
                        ),
                    }
            );
            this._colors[count] = new Vector4(c.r, c.g, c.b, strength);
            Vector3 fromLightToEye = eyePosition - p;
            float distanceSquared = fromLightToEye.sqrMagnitude;
            float falloff = Mathf.Clamp01(
                1f - (distanceSquared / (radius * radius))
            );
            Vector3 direction = light.transform.forward;
            float cone = (light.type == LightType.Spot) switch
            {
                true => Mathf.Cos(
                    light.spotAngle * Mathf.Deg2Rad * UnitConstants.Half
                ),
                false => -1f,
            };
            float influence = falloff * falloff;
            if (
                cone >= 0f
                && distanceSquared
                    > GameConfiguration.Float(SettingId.Room_Fog_SpotEpsilon)
            )
            {
                influence *= Mathf.Clamp01(
                    (
                        (
                            Vector3.Dot(fromLightToEye, direction)
                            / Mathf.Sqrt(distanceSquared)
                        ) - cone
                    )
                        / Mathf.Max(
                            GameConfiguration.Float(
                                SettingId.Room_Fog_SpotFalloff
                            ),
                            1f - cone
                        )
                );
            }

            eyeLight = Mathf.Max(eyeLight, strength * influence);
            this._directions[count] = new Vector4(
                direction.x,
                direction.y,
                direction.z,
                cone
            );
            count++;
        }
    }
}
