using System.Runtime.InteropServices;
using UnityEngine;

namespace SansadSurfers.Core
{
    public static class WebPerformanceSettings
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void SansadSetPixelRatio(int high);
#endif

        public static void Apply(bool high)
        {
            string desired = high ? "PC" : "Mobile";
            string[] names = QualitySettings.names;
            for (int i = 0; i < names.Length; i++)
            {
                if (names[i] != desired) continue;
                QualitySettings.SetQualityLevel(i, true);
                break;
            }
            if (high)
                Shader.DisableKeyword("SANSAD_LOW_QUALITY");
            else
                Shader.EnableKeyword("SANSAD_LOW_QUALITY");
#if UNITY_WEBGL && !UNITY_EDITOR
            SansadSetPixelRatio(high ? 1 : 0);
#endif
        }

        public static void SetHighQuality(bool high)
        {
            SaveData.Current.highQuality = high;
            SaveData.Save();
            Apply(high);
        }
    }
}
