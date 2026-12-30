using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using SansadSurfers.Audio;

namespace SansadSurfers.EditorTools
{
    public sealed class DeathAudioSetup : IPreprocessBuildWithReport
    {
        private const string CustomFolder = "Assets/Audio/CustomDeathMemes";
        private const string MappingPath = "Assets/Audio/Resources/DeathAudioOverrides.asset";
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report) => RefreshMapping();

        [MenuItem("Tools/Sansad Surfers/Refresh local comedy audio")]
        public static void RefreshMapping()
        {
            if (!AssetDatabase.IsValidFolder(CustomFolder)) return;
            var clips = new AudioClip[(int)DeathAudioSlot.Count];
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { CustomFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = Path.GetFileNameWithoutExtension(path);
                int index = System.Array.IndexOf(DeathAudioLibrary.Names, name);
                if (index >= 0) clips[index] = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }
            var mapping = AssetDatabase.LoadAssetAtPath<DeathAudioOverrides>(MappingPath);
            if (mapping == null)
            {
                bool any = false;
                foreach (var clip in clips) any |= clip != null;
                if (!any) return;
                mapping = ScriptableObject.CreateInstance<DeathAudioOverrides>();
                mapping.clips = clips;
                AssetDatabase.CreateAsset(mapping, MappingPath);
            }
            else
            {
                mapping.clips = clips;
                EditorUtility.SetDirty(mapping);
                AssetDatabase.SaveAssets();
            }
        }
    }

    public sealed class ComedyAudioImporter : AssetPostprocessor
    {
        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Audio/Resources/Comedy/") &&
                !assetPath.StartsWith("Assets/Audio/CustomDeathMemes/")) return;
            var importer = (AudioImporter)assetImporter;
            importer.forceToMono = true;
            importer.loadInBackground = false;
            bool isLong = assetPath.EndsWith("low_trip.wav") ||
                          assetPath.EndsWith("ko_stinger.wav") ||
                          assetPath.EndsWith("voice_2.wav");
            var settings = importer.defaultSampleSettings;
            settings.loadType = isLong ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = isLong ? 0.56f : 0.64f;
            settings.sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate;
            settings.sampleRateOverride = 32000;
            importer.defaultSampleSettings = settings;
            importer.SetOverrideSampleSettings("WebGL", settings);
        }
    }
}
