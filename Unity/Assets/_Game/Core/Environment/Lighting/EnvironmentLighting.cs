using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RoomGeneration
{
    public static class EnvironmentLighting
    {
        // A point light needs six shadow faces. Five fit under URP's 32-slice limit on this backend.
        internal const int ShadowedFixtureLimit = 5;

        public static void ConfigureDesktop()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.17f, 0.17f, 0.19f);
            RenderSettings.reflectionIntensity = 0.1f;
        }

        internal static void AddDesktopFixture(Transform fixture, Vector3 size, bool lantern, bool castShadows)
        {
            var offset = new Vector3(0f, size.y * (lantern ? -0.18f : 0.43f), (size.z / 2f) + 0.16f);

            Light light = AddPointLight(fixture, offset);
            light.useColorTemperature = true;
            light.colorTemperature = lantern ? 2850f : 2450f;
            light.range = lantern ? 8f : 7.5f;
            light.intensity = lantern ? 2.8f : 2.5f;
            if (castShadows)
            {
                light.shadows = LightShadows.Soft;
                light.shadowBias = 0.15f;
                light.shadowNormalBias = 0.25f;
                light.GetUniversalAdditionalLightData().usePipelineSettings = false;
            }
        }

        internal static void AddFixture(Transform fixture, Vector3 extents)
        {
            Light light = AddPointLight(fixture, new Vector3(0f, extents.y * 0.55f, extents.z + 0.15f));
            light.color = new Color(1f, 0.62f, 0.31f);
            light.range = 3.2f;
            light.intensity = 0.8f;
        }

        private static Light AddPointLight(Transform fixture, Vector3 offset)
        {
            var source = new GameObject("Warm light");
            source.transform.SetParent(fixture, false);
            source.transform.localPosition = offset;
            var light = source.AddComponent<Light>();
            light.type = LightType.Point;
            return light;
        }
    }
}
