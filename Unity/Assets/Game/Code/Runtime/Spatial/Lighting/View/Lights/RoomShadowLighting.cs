namespace Project.Spatial.Infrastructure
{
    using Project.Core.Configuration;
    using Project.Spatial.Constants;
    using UnityEngine;
    using UnityEngine.Rendering;
    using static Project.Core.Configuration.SettingId;

    /// <summary>Installs the Salon's stable shadow and torch lighting.</summary>
    public static class RoomShadowLighting
    {
        private const string KeyName = "Stable interior lighting";
        private static readonly Vector3 KeyDirection = new(74f, -28f, 0f);
        private static readonly Color KeyColor = new(1f, .85f, .71f);

        /// <summary>Uses the shared shadow budget on fitted architecture.</summary>
        public static void Apply(
            Transform room,
            Transform parent,
            Vector3 center
        )
        {
            foreach (Light light in room.GetComponentsInChildren<Light>(true))
            {
                light.shadows = LightShadows.None;
                if (light.type == LightType.Directional)
                {
                    light.enabled = false;
                }
            }

            foreach (
                MeshRenderer surface in room.GetComponentsInChildren<MeshRenderer>(
                    true
                )
            )
            {
                if (
                    surface.name
                    is RoomVaultBuilderConstants.VaultedStoneCeiling
                        or RoomVaultBuilderConstants.GroovedGothicTimberArchesAndCornices
                )
                {
                    surface.shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            Light key = new GameObject(KeyName).AddComponent<Light>();
            key.transform.SetParent(parent, false);
            key.transform.SetPositionAndRotation(
                center,
                Quaternion.Euler(KeyDirection)
            );
            key.type = LightType.Directional;
            key.color = KeyColor;
            key.intensity = GameConfiguration.Float(Room_Fog_KeyIntensity);
            key.useViewFrustumForShadowCasterCull = false;
            key.shadows = LightShadows.Soft;
            key.shadowStrength = GameConfiguration.Float(
                Room_Fog_KeyShadowStrength
            );
            key.shadowBias = GameConfiguration.Float(Room_Fog_KeyBias);
            key.shadowNormalBias = GameConfiguration.Float(
                Room_Fog_KeyNormalBias
            );
            RenderSettings.sun = key;
        }
    }
}
