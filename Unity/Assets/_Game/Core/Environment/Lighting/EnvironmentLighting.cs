using UnityEngine;
using UnityEngine.Rendering;

namespace RoomGeneration
{
    public static class EnvironmentLighting
    {
        public static void Create()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.46f, 0.46f, 0.46f);
            GameObject lightObject = new GameObject("Directional Light");
            lightObject.transform.rotation = new Quaternion(0.43640366f, -0.24559468f, 0.12513673f, 0.85649043f);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.93f, 0.83f);
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.85f;
            light.shadowBias = 0.25f;
            light.shadowNormalBias = 0.2f;
            RenderSettings.sun = light;
        }
    }
}
