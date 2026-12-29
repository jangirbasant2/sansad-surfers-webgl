using UnityEngine;

namespace SansadSurfers.Core
{
    public static class WorldLighting
    {
        public static void Apply()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.Hex("#8EB8E5");
            RenderSettings.ambientEquatorColor = Palette.Hex("#D9C1A4");
            RenderSettings.ambientGroundColor = Palette.Hex("#79665A");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Palette.Hex("#F5D8AE");
            RenderSettings.fogStartDistance = 52f;
            RenderSettings.fogEndDistance = 165f;
            var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            bool sunFound = false;
            for (int i = 0; i < lights.Length; i++)
            {
                var light = lights[i];
                if (light.type == LightType.Directional && !sunFound)
                {
                    sunFound = true;
                    light.color = Palette.Hex("#FFE0B2");
                    light.intensity = 1.2f;
                    light.shadows = LightShadows.Hard;
                    light.shadowStrength = 0.65f;
                    RenderSettings.sun = light;
                }
                else light.shadows = LightShadows.None;
            }
            var sky = RenderSettings.skybox;
            if (sky != null && sky.HasProperty("_HorizonColor"))
            {
                sky.SetColor("_HorizonColor", RenderSettings.fogColor);
                sky.SetColor("_MidColor", Palette.Hex("#8EB8E5"));
                sky.SetColor("_ZenithColor", Palette.Hex("#508AD0"));
                sky.SetColor("_SunColor", Palette.Hex("#FFE0B2"));
            }
        }
    }
}
