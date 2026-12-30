using UnityEngine;
using UnityEngine.Rendering;

namespace SansadSurfers.Core
{
    public static class WorldLighting
    {
        public static void Apply()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.Hex("#8EB8E5");
            RenderSettings.ambientEquatorColor = Palette.Hex("#D9C1A4");
            RenderSettings.ambientGroundColor = Palette.Hex("#79665A");
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 0.85f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Palette.Hex("#F5D8AE");
            RenderSettings.fogStartDistance = 54f;
            RenderSettings.fogEndDistance = 178f;

            var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            bool sunFound = false;
            for (int i = 0; i < lights.Length; i++)
            {
                var light = lights[i];
                if (light.type == LightType.Directional && !sunFound)
                {
                    sunFound = true;
                    light.transform.rotation = Quaternion.Euler(34f, -34f, 0f);
                    light.color = Palette.Hex("#FFE0B2");
                    light.intensity = 1.32f;
                    light.shadows = LightShadows.Soft;
                    light.shadowStrength = 0.68f;
                    light.shadowBias = 0.04f;
                    light.shadowNormalBias = 0.25f;
                    RenderSettings.sun = light;
                }
                else
                {
                    light.shadows = LightShadows.None;
                }
            }

            var sky = RenderSettings.skybox;
            if (sky != null && sky.HasProperty("_HorizonColor"))
            {
                sky.SetColor("_HorizonColor", RenderSettings.fogColor);
                sky.SetColor("_MidColor", Palette.Hex("#93BEEB"));
                sky.SetColor("_ZenithColor", Palette.Hex("#4A85CC"));
                sky.SetColor("_SunColor", Palette.Hex("#FFE0B2"));
            }
        }
    }
}
