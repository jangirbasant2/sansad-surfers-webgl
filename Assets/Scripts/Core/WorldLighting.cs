using UnityEngine;
using UnityEngine.Rendering;

namespace SansadSurfers.Core
{
    public static class WorldLighting
    {
        public static void Apply()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.AmbientSky;
            RenderSettings.ambientEquatorColor = Palette.AmbientEquator;
            RenderSettings.ambientGroundColor = Palette.AmbientGround;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 0.92f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Palette.FogWarm;
            RenderSettings.fogStartDistance = 64f;
            RenderSettings.fogEndDistance = 195f;

            var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            bool sunFound = false;
            for (int i = 0; i < lights.Length; i++)
            {
                var light = lights[i];
                if (light.type == LightType.Directional && !sunFound)
                {
                    sunFound = true;
                    light.transform.rotation = Quaternion.Euler(29f, -38f, 0f);
                    light.color = Palette.SunWarmLight;
                    light.intensity = 1.48f;
                    light.shadows = LightShadows.Soft;
                    light.shadowStrength = 0.78f;
                    light.shadowBias = 0.03f;
                    light.shadowNormalBias = 0.22f;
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
                sky.SetColor("_HorizonColor", Palette.SkyHorizon);
                sky.SetColor("_MidColor", Palette.SkyMid);
                sky.SetColor("_ZenithColor", Palette.SkyZenith);
                sky.SetColor("_SunColor", Palette.SunWarmLight);
            }
        }
    }
}
