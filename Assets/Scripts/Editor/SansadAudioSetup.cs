using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SansadSurfers.Audio;

namespace SansadSurfers.EditorTools
{
    public static class SansadAudioSetup
    {
        [MenuItem("Tools/Sansad Surfers/Configure & Wire Audio")]
        public static string ConfigureAndWireAudio()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var guids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" });
            int configured = 0;
            foreach (string g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                if (path.StartsWith("Assets/Audio/Resources/Comedy/", StringComparison.OrdinalIgnoreCase) ||
                    path.StartsWith("Assets/Audio/CustomDeathMemes/", StringComparison.OrdinalIgnoreCase))
                    continue;
                var imp = AssetImporter.GetAtPath(path) as AudioImporter;
                if (imp == null) continue;

                bool isMusic = path.EndsWith("bgm_sansad_express.wav", StringComparison.OrdinalIgnoreCase);
                bool isLongOrAmbient =
                    path.EndsWith("sfx_track_clack.wav", StringComparison.OrdinalIgnoreCase) ||
                    path.EndsWith("sfx_train_horn.wav", StringComparison.OrdinalIgnoreCase) ||
                    path.EndsWith("sfx_guard_whistle.wav", StringComparison.OrdinalIgnoreCase) ||
                    path.EndsWith("sfx_auto_break.wav", StringComparison.OrdinalIgnoreCase) ||
                    path.EndsWith("sfx_gameover_stinger.wav", StringComparison.OrdinalIgnoreCase) ||
                    path.EndsWith("amb_chai_bell.wav", StringComparison.OrdinalIgnoreCase);

                imp.forceToMono = !isMusic;
                imp.loadInBackground = false;
                imp.ambisonic = false;

                var settings = imp.defaultSampleSettings;
                settings.loadType = (isMusic || isLongOrAmbient)
                    ? AudioClipLoadType.CompressedInMemory
                    : AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = isMusic ? 0.55f : (isLongOrAmbient ? 0.52f : 0.62f);
                if (isMusic)
                {
                    settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                }
                else
                {
                    settings.sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate;
                    settings.sampleRateOverride = 32000;
                }
                imp.defaultSampleSettings = settings;
                imp.SetOverrideSampleSettings("WebGL", settings);
                imp.SaveAndReimport();
                configured++;
            }

            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
            var mgr = UnityEngine.Object.FindFirstObjectByType<AudioManager>();
            if (mgr == null) throw new Exception("AudioManager missing in Main.unity");

            mgr.bgmLoop = LoadClip("bgm_sansad_express");
            mgr.trackClackLoop = LoadClip("sfx_track_clack");
            mgr.trainHorn = LoadClip("sfx_train_horn");
            mgr.guardWhistle = LoadClip("sfx_guard_whistle");
            mgr.coinPickup = LoadClip("sfx_coin_pickup");
            mgr.jumpSfx = LoadClip("sfx_jump");
            mgr.landSfx = LoadClip("sfx_land");
            mgr.rollSfx = LoadClip("sfx_roll");
            mgr.laneSwitchSfx = LoadClip("sfx_lane_switch");
            mgr.stumbleBonk = LoadClip("sfx_stumble_bonk");
            mgr.powerUpActivate = LoadClip("sfx_powerup_activate");
            mgr.powerUpExpire = LoadClip("sfx_powerup_expire");
            mgr.autoHorn = LoadClip("sfx_auto_horn");
            mgr.autoBreak = LoadClip("sfx_auto_break");
            mgr.gameOverStinger = LoadClip("sfx_gameover_stinger");
            mgr.uiClick = LoadClip("sfx_ui_click");

            mgr.characterBarks = new[]
            {
                LoadClip("vo_bark_mitra_0"),
                LoadClip("vo_bark_mitra_1"),
                LoadClip("vo_bark_mitra_2"),
                LoadClip("vo_bark_chai_0"),
            };

            mgr.stationEasterEggs = new[]
            {
                LoadClip("amb_chai_bell"),
                LoadClip("amb_cow_moo"),
            };

            EditorUtility.SetDirty(mgr);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"Configured {configured} AudioClips (WebGL Vorbis) and wired all AudioManager slots in Main.unity.";
        }

        [MenuItem("Tools/Sansad Surfers/Apply Phase 3 WebGL Budgets")]
        public static void ApplyWebGLAudioAndTextureBudgets()
        {
            string texSummary = SansadTextureImporter.ConfigureAllProjectTextures();
            string audioSummary = ConfigureAndWireAudio();
            DeathAudioSetup.RefreshMapping();
            WebOptimizer.ApplyWebReleaseSettings();
            Debug.Log($"[Phase3Budgets] {texSummary} | {audioSummary}");
        }

        private static AudioClip LoadClip(string fileBase)
        {
            string p = $"Assets/Audio/{fileBase}.wav";
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(p);
            if (clip == null) throw new Exception($"Missing AudioClip at {p}");
            return clip;
        }
    }
}
