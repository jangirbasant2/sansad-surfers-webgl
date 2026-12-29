using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using SansadSurfers.Audio;
using SansadSurfers.Core;
using SansadSurfers.Player;
using SansadSurfers.UI;
using SansadSurfers.World;

namespace SansadSurfers.EditorTools
{
    public static class SansadSceneBuilder
    {
        private struct MatDef
        {
            public Color baseColor;
            public float outlineWidth;
            public Color emission;
            public float rimStrength;
            public float threshold;

            public MatDef(Color baseColor, float outlineWidth = 0.006f, Color? emission = null, float rim = 0.25f, float threshold = 0.06f)
            {
                this.baseColor = baseColor;
                this.outlineWidth = outlineWidth;
                this.emission = emission ?? Color.black;
                this.rimStrength = rim;
                this.threshold = threshold;
            }
        }

        [MenuItem("Tools/Sansad Surfers/Rebuild Scene & Prefabs")]
        public static string BuildAll()
        {
            EnsureFolders();
            ConfigureModelImporters();
            var mats = CreateMaterials();
            RemapAllFbxMaterials(mats);

            var charPrefabs = BuildCharacterPrefabs(mats);
            var guardPrefab = BuildSimpleToonPrefab("Assets/Models/Characters/Char_GuardWhistle.fbx", "Assets/Prefabs/Characters/Char_GuardWhistle.prefab", mats);
            var cowPrefab = BuildSimpleToonPrefab("Assets/Models/Characters/Char_GaiyyaCow.fbx", "Assets/Prefabs/Characters/Char_GaiyyaCow.prefab", mats);

            var trainPrefabs = BuildTrainPrefabs(mats);
            var rampPrefab = BuildRampPrefab(mats);
            var barrierLowPrefab = BuildBarrierPrefab("Assets/Models/Environment/Env_BarrierLow.fbx", "Assets/Prefabs/Environment/Env_BarrierLow.prefab", mats, ObstacleKind.BarrierLowJump, new Vector3(0f, 0.53f, 0f), new Vector3(2.05f, 1.06f, 0.45f), "a painted railway barricade");
            var barrierHighPrefab = BuildBarrierPrefab("Assets/Models/Environment/Env_BarrierHigh.fbx", "Assets/Prefabs/Environment/Env_BarrierHigh.prefab", mats, ObstacleKind.BarrierHighRoll, new Vector3(0f, 1.24f, 0f), new Vector3(2.12f, 2.48f, 0.45f), "a 25kV caution height-gauge gantry");

            var chunkPrefab = BuildTrackChunkPrefab(mats, cowPrefab);

            var coinPrefab = BuildCollectiblePrefab("Assets/Models/PowerUps/Prop_KursiCoin.fbx", "Assets/Prefabs/PowerUps/Prop_KursiCoin.prefab", mats, true, PowerUpType.None, 0.55f);
            var magnetPrefab = BuildCollectiblePrefab("Assets/Models/PowerUps/PowerUp_VoteMagnet.fbx", "Assets/Prefabs/PowerUps/PowerUp_VoteMagnet.prefab", mats, false, PowerUpType.VoteMagnet, 0.72f);
            var kettlePrefab = BuildCollectiblePrefab("Assets/Models/PowerUps/PowerUp_PushpakKettle.fbx", "Assets/Prefabs/PowerUps/PowerUp_PushpakKettle.prefab", mats, false, PowerUpType.PushpakKettle, 0.72f);
            var springsPrefab = BuildCollectiblePrefab("Assets/Models/PowerUps/PowerUp_JumlaSprings.fbx", "Assets/Prefabs/PowerUps/PowerUp_JumlaSprings.prefab", mats, false, PowerUpType.JumlaSprings, 0.72f);
            var exitPollPrefab = BuildCollectiblePrefab("Assets/Models/PowerUps/PowerUp_ExitPoll2x.fbx", "Assets/Prefabs/PowerUps/PowerUp_ExitPoll2x.prefab", mats, false, PowerUpType.ExitPoll2x, 0.72f);
            var flyingAutoPrefab = BuildSimpleToonPrefab("Assets/Models/PowerUps/Vehicle_FlyingAuto.fbx", "Assets/Prefabs/PowerUps/Vehicle_FlyingAuto.prefab", mats);
            var sansadDomePrefab = BuildSimpleToonPrefab("Assets/Models/Environment/Env_SansadDome.fbx", "Assets/Prefabs/Environment/Env_SansadDome.prefab", mats);

            ConfigureURPAssets();
            var volProfile = CreateVolumeProfile();
            var skyMat = CreateSkyMaterial();

            BuildMainScene(
                charPrefabs,
                guardPrefab,
                trainPrefabs,
                rampPrefab,
                barrierLowPrefab,
                barrierHighPrefab,
                chunkPrefab,
                coinPrefab,
                new[] { magnetPrefab, kettlePrefab, springsPrefab, exitPollPrefab },
                flyingAutoPrefab,
                kettlePrefab,
                springsPrefab,
                magnetPrefab,
                sansadDomePrefab,
                mats,
                volProfile,
                skyMat
            );

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            SansadHumanoidBuilder.Build();
            SansadSceneryBuilder.Build();
            SansadTrackBatcher.Build();
            return "SansadSceneBuilder v2 complete: Main.unity + 25 FBXs + 58 Materials + Prefabs ready.";
        }

        private static void EnsureFolders()
        {
            string[] folders =
            {
                "Assets/Materials",
                "Assets/Prefabs",
                "Assets/Prefabs/Characters",
                "Assets/Prefabs/Trains",
                "Assets/Prefabs/Environment",
                "Assets/Prefabs/PowerUps",
                "Assets/Scenes",
                "Assets/Settings"
            };
            foreach (string f in folders)
            {
                if (!AssetDatabase.IsValidFolder(f))
                {
                    int idx = f.LastIndexOf('/');
                    AssetDatabase.CreateFolder(f.Substring(0, idx), f.Substring(idx + 1));
                }
            }
        }

        private static void ConfigureModelImporters()
        {
            var guids = AssetDatabase.FindAssets("t:Model", new[] { "Assets/Models" });
            foreach (string g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                var imp = AssetImporter.GetAtPath(path) as ModelImporter;
                if (imp == null) continue;

                bool wantBakeAxis = path.Contains("/Characters/") || path.Contains("/Trains/");
                bool changed = false;
                if (imp.isReadable) { imp.isReadable = false; changed = true; }
                if (imp.meshCompression != ModelImporterMeshCompression.Medium) { imp.meshCompression = ModelImporterMeshCompression.Medium; changed = true; }
                if (imp.importCameras) { imp.importCameras = false; changed = true; }
                if (imp.importLights) { imp.importLights = false; changed = true; }
                if (imp.importAnimation) { imp.importAnimation = false; changed = true; }
                if (imp.bakeAxisConversion != wantBakeAxis) { imp.bakeAxisConversion = wantBakeAxis; changed = true; }
                if (changed) imp.SaveAndReimport();
            }
        }

        private static Dictionary<string, Material> CreateMaterials()
        {
            Shader toonShader = Shader.Find("SansadSurfers/ToonCurved");
            if (toonShader == null) throw new Exception("Shader 'SansadSurfers/ToonCurved' not found.");

            var defs = new Dictionary<string, MatDef>
            {
                // Characters
                ["Mat_SkinWarm"] = new MatDef(Palette.SkinWarm, 0.005f, null, 0.28f),
                ["Mat_SkinFair"] = new MatDef(Palette.SkinFair, 0.005f, null, 0.28f),
                ["Mat_SkinDeep"] = new MatDef(Palette.SkinDeep, 0.005f, null, 0.28f),
                ["Mat_SaffronJacket"] = new MatDef(Palette.SaffronAccent, 0.0065f, null, 0.34f),
                ["Mat_KurtaCream"] = new MatDef(Palette.CreamBand, 0.0055f, null, 0.25f),
                ["Mat_WhiteHair"] = new MatDef(Palette.WhiteHair, 0.0045f, null, 0.22f),
                ["Mat_DarkHair"] = new MatDef(Palette.DarkHair, 0.0045f, null, 0.20f),
                ["Mat_EyeWhite"] = new MatDef(Color.white, 0.0012f, null, 0.10f),
                ["Mat_InkDark"] = new MatDef(Palette.ShadowIndigo, 0.0012f, null, 0.10f),
                ["Mat_GlassLens"] = new MatDef(Palette.GlassLens, 0.0012f, Palette.GlassLens * 0.25f, 0.45f),
                ["Mat_GoldTrim"] = new MatDef(Palette.MarigoldGold, 0.0035f, Palette.MarigoldGold * 0.20f, 0.38f),
                ["Mat_CobaltBlue"] = new MatDef(Palette.RailwayBlue, 0.006f, null, 0.30f),
                ["Mat_CoralAccent"] = new MatDef(Palette.CoralAccent, 0.0055f, null, 0.32f),
                ["Mat_NavySuit"] = new MatDef(Palette.NavySuit, 0.006f, null, 0.28f),
                ["Mat_TealSweater"] = new MatDef(Palette.TealSweater, 0.006f, null, 0.30f),
                ["Mat_RedStripe"] = new MatDef(Palette.RajdhaniRed, 0.0045f, null, 0.30f),
                ["Mat_YellowBright"] = new MatDef(Palette.StationYellow, 0.005f, null, 0.30f),
                ["Mat_Khaki"] = new MatDef(Palette.KhakiUniform, 0.006f, null, 0.25f),
                ["Mat_MaroonCap"] = new MatDef(Palette.MaroonCap, 0.005f, null, 0.28f),
                ["Mat_WoodLathi"] = new MatDef(Palette.ChaiWood, 0.004f, null, 0.22f),
                ["Mat_Terracotta"] = new MatDef(Palette.Terracotta, 0.0045f, null, 0.24f),
                ["Mat_CowCream"] = new MatDef(Palette.CowCream, 0.006f, null, 0.28f),
                ["Mat_CowSpot"] = new MatDef(Palette.CowSpot, 0.004f, null, 0.20f),
                ["Mat_CowPink"] = new MatDef(Palette.CowPink, 0.0045f, null, 0.26f),
                ["Mat_Marigold"] = new MatDef(Palette.MarigoldGold, 0.004f, Palette.MarigoldGold * 0.18f, 0.35f),

                // Trains
                ["Mat_VB_Body"] = new MatDef(Palette.CreamBand, 0.008f, null, 0.26f),
                ["Mat_VB_Stripe"] = new MatDef(Palette.RailwayBlue, 0.006f, null, 0.32f),
                ["Mat_VB_Visor"] = new MatDef(Palette.ShadowIndigo, 0.005f, null, 0.35f),
                ["Mat_VB_NoseBand"] = new MatDef(Palette.SaffronAccent, 0.006f, null, 0.35f),
                ["Mat_ICFBlue"] = new MatDef(Palette.RailwayBlue, 0.008f, null, 0.28f),
                ["Mat_RajdhaniRed"] = new MatDef(Palette.RajdhaniRed, 0.008f, null, 0.28f),
                ["Mat_CreamBand"] = new MatDef(Palette.CreamBand, 0.005f, null, 0.22f),
                ["Mat_GoldStripe"] = new MatDef(Palette.MarigoldGold, 0.004f, null, 0.32f),
                ["Mat_SteelGrey"] = new MatDef(Palette.SteelSilver, 0.007f, null, 0.25f),
                ["Mat_MaroonBand"] = new MatDef(Palette.MumbaiMaroon, 0.006f, null, 0.28f),
                ["Mat_HazardYellow"] = new MatDef(Palette.StationYellow, 0.0055f, Palette.StationYellow * 0.12f, 0.30f),
                ["Mat_RoofGrey"] = new MatDef(Palette.GalvanizedSteel, 0.007f, null, 0.22f),
                ["Mat_WindowDark"] = new MatDef(Palette.ShadowIndigo, 0.002f, null, 0.30f),
                ["Mat_BogieDark"] = new MatDef(Palette.BogieDark, 0.004f, null, 0.16f),
                ["Mat_SteelBar"] = new MatDef(Palette.SteelSilver, 0.002f, null, 0.20f),
                ["Mat_HeadlightGlow"] = new MatDef(Palette.HeadlightGlow, 0.002f, Palette.HeadlightGlow * 1.9f, 0.40f),
                ["Mat_TailRed"] = new MatDef(Palette.RajdhaniRed, 0.002f, Palette.RajdhaniRed * 1.4f, 0.30f),

                // Environment & PowerUps
                ["Mat_Ballast"] = new MatDef(Palette.TrackBallast, 0.0f, null, 0.05f),
                ["Mat_Sleeper"] = new MatDef(Palette.SleeperConcrete, 0.0f, null, 0.10f),
                ["Mat_SteelRail"] = new MatDef(Palette.SteelRail, 0.0f, null, 0.22f),
                ["Mat_Platform"] = new MatDef(Palette.PlatformConcrete, 0.004f, null, 0.14f),
                ["Mat_CanopyBlue"] = new MatDef(Palette.RailwayBlue, 0.006f, null, 0.24f),
                ["Mat_Saffron"] = new MatDef(Palette.SaffronAccent, 0.0065f, null, 0.32f),
                ["Mat_RedBar"] = new MatDef(Palette.RajdhaniRed, 0.006f, null, 0.28f),
                ["Mat_Sandstone"] = new MatDef(Palette.SandstoneWarm, 0.0f, null, 0.18f),
                ["Mat_SandstoneDark"] = new MatDef(Palette.SandstoneDeep, 0.0f, null, 0.16f),
                ["Mat_Galvanized"] = new MatDef(Palette.GalvanizedSteel, 0.005f, null, 0.22f),
                ["Mat_Wood"] = new MatDef(Palette.ChaiWood, 0.005f, null, 0.18f),
                ["Mat_GoldCoin"] = new MatDef(Palette.CoinGold, 0.005f, Palette.CoinGold * 0.55f, 0.42f),
                ["Mat_GoldRim"] = new MatDef(Palette.CoinRim, 0.005f, Palette.CoinRim * 0.35f, 0.35f),
                ["Mat_AutoGreen"] = new MatDef(Palette.AutoGreen, 0.0065f, null, 0.32f),
                ["Mat_Brass"] = new MatDef(Palette.MarigoldGold, 0.0055f, Palette.MarigoldGold * 0.25f, 0.38f),
                ["Mat_White"] = new MatDef(Palette.CreamBand, 0.0045f, Palette.HeadlightGlow * 1.1f, 0.30f),
                ["Mat_GlowCyan"] = new MatDef(Palette.GlowCyan, 0.0045f, Palette.GlowCyan * 1.85f, 0.45f),

                // Extra Shadow Blob
                ["Mat_ShadowBlob"] = new MatDef(Palette.ShadowIndigo, 0.0f, null, 0.0f, 0.5f)
            };

            var mats = new Dictionary<string, Material>();
            foreach (var kv in defs)
            {
                string matPath = $"Assets/Materials/{kv.Key}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                {
                    mat = new Material(toonShader);
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                else
                {
                    mat.shader = toonShader;
                }

                mat.SetColor("_BaseColor", kv.Value.baseColor);
                mat.SetColor("_ShadowTint", Palette.ShadowToonTint);
                mat.SetColor("_OutlineColor", Palette.ShadowIndigo);
                mat.SetFloat("_OutlineWidth", kv.Value.outlineWidth);
                mat.SetColor("_RimColor", Palette.SunWarmLight);
                mat.SetFloat("_RimPower", 3.4f);
                mat.SetFloat("_RimStrength", kv.Value.rimStrength);
                mat.SetColor("_EmissionColor", kv.Value.emission);
                mat.SetFloat("_ToonThreshold", kv.Value.threshold);
                mat.SetFloat("_ToonSmooth", 0.035f);
                mat.enableInstancing = true;
                EditorUtility.SetDirty(mat);
                mats[kv.Key] = mat;
            }
            return mats;
        }

        private static void RemapAllFbxMaterials(Dictionary<string, Material> mats)
        {
            var guids = AssetDatabase.FindAssets("t:Model", new[] { "Assets/Models" });
            foreach (string g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                var imp = AssetImporter.GetAtPath(path) as ModelImporter;
                if (imp == null) continue;

                bool remapped = false;
                var assets = AssetDatabase.LoadAllAssetsAtPath(path);
                foreach (var obj in assets)
                {
                    if (obj is Material embeddedMat)
                    {
                        if (mats.TryGetValue(embeddedMat.name, out var targetMat))
                        {
                            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), embeddedMat.name), targetMat);
                            remapped = true;
                        }
                    }
                }
                if (remapped) imp.SaveAndReimport();
            }
        }

        private static void ApplyMaterials(GameObject root, Dictionary<string, Material> mats, Dictionary<string, Material> overrides = null)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var shared = r.sharedMaterials;
                bool dirty = false;
                for (int i = 0; i < shared.Length; i++)
                {
                    if (shared[i] == null)
                    {
                        shared[i] = mats["Mat_KurtaCream"];
                        dirty = true;
                        continue;
                    }
                    string mName = shared[i].name.Replace(" (Instance)", "");
                    if (overrides != null && overrides.TryGetValue(mName, out var overMat))
                    {
                        shared[i] = overMat;
                        dirty = true;
                    }
                    else if (mats.TryGetValue(mName, out var customMat))
                    {
                        if (shared[i] != customMat)
                        {
                            shared[i] = customMat;
                            dirty = true;
                        }
                    }
                }
                if (dirty) r.sharedMaterials = shared;
            }
        }

        private static GameObject BuildSimpleToonPrefab(string fbxPath, string prefabPath, Dictionary<string, Material> mats, Dictionary<string, Material> overrides = null)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (src == null) throw new Exception($"Missing FBX: {fbxPath}");

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
            ApplyMaterials(inst, mats, overrides);
            var prefab = PrefabUtility.SaveAsPrefabAsset(inst, prefabPath);
            UnityEngine.Object.DestroyImmediate(inst);
            return prefab;
        }

        private static GameObject[] BuildCharacterPrefabs(Dictionary<string, Material> mats)
        {
            string[] names =
            {
                "Char_MitraRunner",
                "Char_PadyatraPal",
                "Char_MegaSeth",
                "Char_MufflerUncle",
                "Char_ChaiBhaiya"
            };
            var result = new GameObject[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                var src = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/Characters/{names[i]}.fbx");
                var root = new GameObject(names[i]);
                var model = (GameObject)PrefabUtility.InstantiatePrefab(src);
                model.name = "Root";
                model.transform.SetParent(root.transform, false);
                ApplyMaterials(model, mats);
                root.AddComponent<ProceduralCharacterAnimator>();
                result[i] = PrefabUtility.SaveAsPrefabAsset(root, $"Assets/Prefabs/Characters/{names[i]}.prefab");
                UnityEngine.Object.DestroyImmediate(root);
            }
            return result;
        }

        private static GameObject[] BuildTrainPrefabs(Dictionary<string, Material> mats)
        {
            // Indexed by TrainVariant: 0 VB Blue, 1 VB Saffron, 2 ICF Blue, 3 Rajdhani, 4 Mumbai Local
            var vbSaffronOverrides = new Dictionary<string, Material>
            {
                ["Mat_VB_Stripe"] = mats["Mat_Saffron"]
            };

            var specs = new[]
            {
                (variant: TrainVariant.VandeBharatBlue, fbx: "Train_VandeBharat", outName: "Train_VandeBharatBlue", cause: "the Vande Bharat Express", over: (Dictionary<string, Material>)null),
                (variant: TrainVariant.VandeBharatSaffron, fbx: "Train_VandeBharat", outName: "Train_VandeBharatSaffron", cause: "the Saffron Vande Bharat Express", over: vbSaffronOverrides),
                (variant: TrainVariant.ICFBlue, fbx: "Train_ICFBlue", outName: "Train_ICFBlue", cause: "the Classic ICF Blue Express", over: (Dictionary<string, Material>)null),
                (variant: TrainVariant.RajdhaniLHB, fbx: "Train_RajdhaniLHB", outName: "Train_RajdhaniLHB", cause: "the Rajdhani Superfast LHB", over: (Dictionary<string, Material>)null),
                (variant: TrainVariant.MumbaiLocal, fbx: "Train_MumbaiLocal", outName: "Train_MumbaiLocal", cause: "a crowded Mumbai Local EMU", over: (Dictionary<string, Material>)null),
            };

            var result = new GameObject[specs.Length];
            for (int i = 0; i < specs.Length; i++)
            {
                var sp = specs[i];
                var src = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/Trains/{sp.fbx}.fbx");
                var root = new GameObject(sp.outName);
                var model = (GameObject)PrefabUtility.InstantiatePrefab(src);
                model.transform.SetParent(root.transform, false);
                ApplyMaterials(model, mats, sp.over);

                var mover = root.AddComponent<TrainMover>();
                mover.variant = sp.variant;

                AddObstacleCollider(root, "Col_TrainFront", ObstacleKind.TrainFrontFatal, new Vector3(0f, 1.48f, -5.85f), new Vector3(2.04f, 2.90f, 0.72f), sp.cause);
                AddObstacleCollider(root, "Col_TrainSide", ObstacleKind.TrainSideStumble, new Vector3(0f, 1.45f, 0.25f), new Vector3(2.18f, 2.84f, 11.2f), sp.cause);
                AddObstacleCollider(root, "Col_TrainRoof", ObstacleKind.TrainRoofWalkable, new Vector3(0f, 3.055f, 0f), new Vector3(2.14f, 0.25f, 12.1f), sp.cause);

                result[i] = PrefabUtility.SaveAsPrefabAsset(root, $"Assets/Prefabs/Trains/{sp.outName}.prefab");
                UnityEngine.Object.DestroyImmediate(root);
            }
            return result;
        }

        private static GameObject BuildRampPrefab(Dictionary<string, Material> mats)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Trains/Train_Ramp.fbx");
            var root = new GameObject("Train_Ramp");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(src);
            model.transform.SetParent(root.transform, false);
            ApplyMaterials(model, mats);

            float slopeDeg = Mathf.Atan2(3.16f, 6.0f) * Mathf.Rad2Deg;
            float rampLen = Mathf.Sqrt(6.0f * 6.0f + 3.16f * 3.16f);
            var colGo = new GameObject("Col_RampSlope");
            colGo.layer = GameLayers.Ramp;
            GameLayers.TrySetTag(colGo, GameLayers.TagRamp);
            colGo.transform.SetParent(root.transform, false);
            colGo.transform.localPosition = new Vector3(0f, 1.49f, 0.04f);
            colGo.transform.localRotation = Quaternion.Euler(-slopeDeg, 0f, 0f);
            var box = colGo.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(2.06f, 0.22f, rampLen);
            var obs = colGo.AddComponent<ObstacleCollider>();
            obs.kind = ObstacleKind.RampSlope;
            obs.headlineCause = "an express boarding ramp";

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, "Assets/Prefabs/Trains/Train_Ramp.prefab");
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildBarrierPrefab(string fbxPath, string prefabPath, Dictionary<string, Material> mats, ObstacleKind kind, Vector3 center, Vector3 size, string cause)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            var root = new GameObject(kind == ObstacleKind.BarrierLowJump ? "Env_BarrierLow" : "Env_BarrierHigh");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(src);
            model.transform.SetParent(root.transform, false);
            ApplyMaterials(model, mats);

            AddObstacleCollider(root, "Col_Barrier", kind, center, size, cause);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static void AddObstacleCollider(GameObject parent, string name, ObstacleKind kind, Vector3 center, Vector3 size, string cause)
        {
            var go = new GameObject(name);
            bool barrier = kind == ObstacleKind.BarrierLowJump || kind == ObstacleKind.BarrierHighRoll;
            go.layer = barrier ? GameLayers.Barrier : GameLayers.Train;
            GameLayers.TrySetTag(go, barrier ? GameLayers.TagBarrier : GameLayers.TagTrain);
            go.transform.SetParent(parent.transform, false);
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = center;
            col.size = size;
            var obs = go.AddComponent<ObstacleCollider>();
            obs.kind = kind;
            obs.headlineCause = cause;
        }

        private static TrackChunk BuildTrackChunkPrefab(Dictionary<string, Material> mats, GameObject cowPrefab)
        {
            var root = new GameObject("TrackChunk");
            var chunk = root.AddComponent<TrackChunk>();

            var segSrc = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Environment/Env_TrackSegment.fbx");
            for (int i = 0; i < 3; i++)
            {
                var seg = (GameObject)PrefabUtility.InstantiatePrefab(segSrc);
                seg.name = $"TrackSeg_{i}";
                seg.transform.SetParent(root.transform, false);
                seg.transform.localPosition = new Vector3(0f, 0f, 6f + i * 12f);
                ApplyMaterials(seg, mats);
            }

            // Side apron ground slabs wide enough to dissolve cleanly into horizon haze
            var groundApronMat = mats["Mat_SandstoneDark"];
            foreach (float sideX in new[] { -47f, 47f })
            {
                var apron = GameObject.CreatePrimitive(PrimitiveType.Cube);
                UnityEngine.Object.DestroyImmediate(apron.GetComponent<Collider>());
                apron.name = sideX < 0 ? "GroundApron_L" : "GroundApron_R";
                apron.transform.SetParent(root.transform, false);
                apron.transform.localPosition = new Vector3(sideX, -0.35f, 18f);
                apron.transform.localScale = new Vector3(85f, 0.4f, 36f);
                apron.GetComponent<Renderer>().sharedMaterial = groundApronMat;
            }

            // Stylized embankment props along right side & outer left border for depth
            for (int row = 0; row < 2; row++)
            {
                float rz = 6f + row * 18f;
                // Compound sandstone wall post & festive tree cluster on right side
                var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                UnityEngine.Object.DestroyImmediate(trunk.GetComponent<Collider>());
                trunk.name = $"TreeTrunk_{row}";
                trunk.transform.SetParent(root.transform, false);
                trunk.transform.localPosition = new Vector3(7.4f, 1.3f, rz);
                trunk.transform.localScale = new Vector3(0.45f, 1.4f, 0.45f);
                trunk.GetComponent<Renderer>().sharedMaterial = mats["Mat_Wood"];

                var crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                UnityEngine.Object.DestroyImmediate(crown.GetComponent<Collider>());
                crown.name = $"TreeCrown_{row}";
                crown.transform.SetParent(root.transform, false);
                crown.transform.localPosition = new Vector3(7.4f, 3.2f, rz);
                crown.transform.localScale = new Vector3(2.5f, 2.2f, 2.5f);
                crown.GetComponent<Renderer>().sharedMaterial = mats["Mat_AutoGreen"];

                var pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                UnityEngine.Object.DestroyImmediate(pillar.GetComponent<Collider>());
                pillar.name = $"KmPost_{row}";
                pillar.transform.SetParent(root.transform, false);
                pillar.transform.localPosition = new Vector3(5.3f, 0.55f, rz + 8f);
                pillar.transform.localScale = new Vector3(0.28f, 1.1f, 0.45f);
                pillar.GetComponent<Renderer>().sharedMaterial = mats["Mat_HazardYellow"];

                // Distant sandstone colonnade block behind left platform for urban depth
                var bldg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                UnityEngine.Object.DestroyImmediate(bldg.GetComponent<Collider>());
                bldg.name = $"HeritageBlock_{row}";
                bldg.transform.SetParent(root.transform, false);
                bldg.transform.localPosition = new Vector3(-13.5f, 3.2f, rz + 4f);
                bldg.transform.localScale = new Vector3(4.5f, 6.8f, 10.5f);
                bldg.GetComponent<Renderer>().sharedMaterial = mats["Mat_Sandstone"];
            }

            var oheSrc = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Environment/Env_OHE_Gantry.fbx");
            foreach (float oz in new[] { 12f, 30f })
            {
                var ohe = (GameObject)PrefabUtility.InstantiatePrefab(oheSrc);
                ohe.name = $"OHE_Gantry_{oz:F0}";
                ohe.transform.SetParent(root.transform, false);
                ohe.transform.localPosition = new Vector3(0f, 0f, oz);
                ohe.transform.localScale = new Vector3(1.05f, 1.38f, 1f);
                ApplyMaterials(ohe, mats);
            }

            // Station group (active periodically and at start chunk)
            var stationGroup = new GameObject("StationGroup");
            stationGroup.transform.SetParent(root.transform, false);
            chunk.stationGroup = stationGroup;

            var platSrc = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Environment/Env_StationPlatform.fbx");
            GameObject firstPlatform = null;
            foreach (float pz in new[] { 9f, 27f })
            {
                var plat = (GameObject)PrefabUtility.InstantiatePrefab(platSrc);
                plat.name = $"StationPlatform_{pz:F0}";
                plat.transform.SetParent(stationGroup.transform, false);
                plat.transform.localPosition = new Vector3(-6.75f, 0f, pz);
                ApplyMaterials(plat, mats);
                if (firstPlatform == null) firstPlatform = plat;
            }

            // Chai Tapri stall on left platform
            var tapriSrc = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Environment/Env_ChaiTapri.fbx");
            var tapri = (GameObject)PrefabUtility.InstantiatePrefab(tapriSrc);
            tapri.name = "ChaiTapri";
            tapri.transform.SetParent(stationGroup.transform, false);
            tapri.transform.localPosition = new Vector3(-6.4f, 1.05f, 15.2f);
            tapri.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            ApplyMaterials(tapri, mats);

            // Station Nameboard TextMeshes sitting cleanly inside the yellow frame
            var uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var enGo = new GameObject("StationSignText_EN");
            enGo.transform.SetParent(stationGroup.transform, false);
            enGo.transform.localPosition = new Vector3(-7.26f, 2.84f, 11.40f);
            enGo.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            enGo.transform.localScale = new Vector3(0.054f, 0.054f, 0.054f);
            var enMesh = enGo.AddComponent<TextMesh>();
            enMesh.text = "SANSAD JUNCTION";
            enMesh.font = uiFont;
            enMesh.fontSize = 36;
            enMesh.fontStyle = FontStyle.Bold;
            enMesh.alignment = TextAlignment.Center;
            enMesh.anchor = TextAnchor.MiddleCenter;
            enMesh.color = Palette.UIInkDark;
            chunk.stationSignText = enMesh;

            var hiGo = new GameObject("StationSignText_HI");
            hiGo.transform.SetParent(stationGroup.transform, false);
            hiGo.transform.localPosition = new Vector3(-7.26f, 2.52f, 11.40f);
            hiGo.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            hiGo.transform.localScale = new Vector3(0.044f, 0.044f, 0.044f);
            var hiMesh = hiGo.AddComponent<TextMesh>();
            hiMesh.text = "CHAI EXPRESS WAY";
            hiMesh.font = uiFont;
            hiMesh.fontSize = 32;
            hiMesh.alignment = TextAlignment.Center;
            hiMesh.anchor = TextAnchor.MiddleCenter;
            hiMesh.color = Palette.MumbaiMaroon;
            chunk.stationSignHindiText = hiMesh;

            // Cameo Gaiyya Cow cheering on the platform edge
            var cow = (GameObject)PrefabUtility.InstantiatePrefab(cowPrefab);
            cow.name = "CowCameo";
            cow.transform.SetParent(stationGroup.transform, false);
            cow.transform.localPosition = new Vector3(-5.55f, 1.05f, 22.8f);
            cow.transform.localRotation = Quaternion.Euler(0f, 138f, 0f);
            chunk.cowCameo = cow;

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, "Assets/Prefabs/Environment/TrackChunk.prefab");
            UnityEngine.Object.DestroyImmediate(root);
            return prefab.GetComponent<TrackChunk>();
        }

        private static GameObject BuildCollectiblePrefab(string fbxPath, string prefabPath, Dictionary<string, Material> mats, bool isCoin, PowerUpType pType, float radius)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            var root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(prefabPath));
            var model = (GameObject)PrefabUtility.InstantiatePrefab(src);
            model.transform.SetParent(root.transform, false);
            ApplyMaterials(model, mats);

            var col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = Mathf.Max(radius, 1.05f);
            root.layer = isCoin ? GameLayers.Coin : GameLayers.Powerup;
            GameLayers.TrySetTag(root, isCoin ? GameLayers.TagCoin : GameLayers.TagPowerup);

            var item = root.AddComponent<CollectibleItem>();
            item.isCoin = isCoin;
            item.powerUpType = pType;

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static void ConfigureURPAssets()
        {
            var guids = AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset", new[] { "Assets/Settings" });
            foreach (string g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                if (rp == null) continue;
                rp.supportsHDR = true;
                rp.msaaSampleCount = 2;
                rp.shadowDistance = 75f;
                rp.shadowCascadeCount = 2;
                EditorUtility.SetDirty(rp);
            }
        }

        private static VolumeProfile CreateVolumeProfile()
        {
            string path = "Assets/Settings/SansadVolumeProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            profile.components.Clear();

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.overrideState = true;
            tone.mode.value = TonemappingMode.Neutral;

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 1.05f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.36f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.62f;

            var colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.postExposure.overrideState = true;
            colorAdj.postExposure.value = 0.10f;
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = 14f;
            colorAdj.contrast.overrideState = true;
            colorAdj.contrast.value = 8f;

            var vig = profile.Add<Vignette>(true);
            vig.color.overrideState = true;
            vig.color.value = Palette.UIPanelDark;
            vig.intensity.overrideState = true;
            vig.intensity.value = 0.22f;
            vig.smoothness.overrideState = true;
            vig.smoothness.value = 0.45f;

            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static Material CreateSkyMaterial()
        {
            string path = "Assets/Materials/Sky_SansadDay.mat";
            Shader skyShader = Shader.Find("SansadSurfers/SkyGradient");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(skyShader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = skyShader;
            }
            mat.SetColor("_ZenithColor", Palette.SkyZenith);
            mat.SetColor("_MidColor", Palette.SkyMid);
            mat.SetColor("_HorizonColor", Palette.SkyHorizon);
            mat.SetColor("_GroundColor", Palette.SandstoneWarm);
            mat.SetColor("_SunColor", Palette.SunWarmLight);
            Vector3 sunDir = (Quaternion.Euler(42f, -34f, 0f) * Vector3.back).normalized;
            mat.SetVector("_SunDirection", new Vector4(sunDir.x, sunDir.y, sunDir.z, 0f));
            mat.SetFloat("_SunSize", 0.08f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void BuildMainScene(
            GameObject[] charPrefabs,
            GameObject guardPrefab,
            GameObject[] trainPrefabs,
            GameObject rampPrefab,
            GameObject barrierLowPrefab,
            GameObject barrierHighPrefab,
            TrackChunk chunkPrefab,
            GameObject coinPrefab,
            GameObject[] powerUpPrefabs,
            GameObject flyingAutoPrefab,
            GameObject kettlePrefab,
            GameObject springsPrefab,
            GameObject magnetPrefab,
            GameObject sansadDomePrefab,
            Dictionary<string, Material> mats,
            VolumeProfile volProfile,
            Material skyMat)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Lighting & Skybox
            RenderSettings.skybox = skyMat;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.AmbientSky;
            RenderSettings.ambientEquatorColor = Palette.AmbientEquator;
            RenderSettings.ambientGroundColor = Palette.AmbientGround;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Palette.FogWarm;
            RenderSettings.fogStartDistance = 68f;
            RenderSettings.fogEndDistance = 225f;

            // Directional Sun Light
            var sunGo = new GameObject("SunLight");
            sunGo.transform.rotation = Quaternion.Euler(42f, -34f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Palette.SunWarmLight;
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.65f;
            RenderSettings.sun = sun;

            // Global Post-Processing Volume
            var volGo = new GameObject("GlobalPostVolume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = volProfile;

            // Runner Root
            var runnerGo = new GameObject("Runner");
            var runnerInput = runnerGo.AddComponent<RunnerInput>();
            var runner = runnerGo.AddComponent<RunnerController>();

            var visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(runnerGo.transform, false);
            runner.visualRoot = visualRoot.transform;

            // Soft Blob Shadow Disc under Runner (never cast shadows)
            var shadowDisc = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            UnityEngine.Object.DestroyImmediate(shadowDisc.GetComponent<Collider>());
            shadowDisc.name = "ShadowBlob";
            shadowDisc.transform.SetParent(runnerGo.transform, false);
            shadowDisc.transform.localPosition = new Vector3(0f, 0.045f, 0f);
            shadowDisc.transform.localScale = new Vector3(0.85f, 0.02f, 0.85f);
            var shadowRend = shadowDisc.GetComponent<Renderer>();
            shadowRend.sharedMaterial = mats["Mat_ShadowBlob"];
            shadowRend.shadowCastingMode = ShadowCastingMode.Off;

            // Active Power-Up Attachments
            var autoVis = (GameObject)PrefabUtility.InstantiatePrefab(flyingAutoPrefab);
            autoVis.name = "FlyingAutoVisual";
            autoVis.transform.SetParent(runnerGo.transform, false);
            autoVis.transform.localPosition = new Vector3(0f, 0.14f, 0f);
            autoVis.SetActive(false);
            runner.flyingAutoVisual = autoVis;

            var kettleVis = (GameObject)PrefabUtility.InstantiatePrefab(kettlePrefab);
            kettleVis.name = "PushpakKettleVisual";
            kettleVis.transform.SetParent(runnerGo.transform, false);
            kettleVis.transform.localPosition = new Vector3(0f, 0.82f, -0.38f);
            kettleVis.SetActive(false);
            runner.pushpakKettleVisual = kettleVis;

            var springsHolder = new GameObject("JumlaSpringsVisual");
            springsHolder.transform.SetParent(runnerGo.transform, false);
            foreach (float sx in new[] { -0.14f, 0.14f })
            {
                var sp = (GameObject)PrefabUtility.InstantiatePrefab(springsPrefab);
                sp.transform.SetParent(springsHolder.transform, false);
                sp.transform.localPosition = new Vector3(sx, 0.16f, 0f);
                sp.transform.localScale = new Vector3(0.55f, 0.48f, 0.55f);
            }
            springsHolder.SetActive(false);
            runner.jumlaSpringsVisual = springsHolder;

            var magnetVis = (GameObject)PrefabUtility.InstantiatePrefab(magnetPrefab);
            magnetVis.name = "VoteMagnetVisual";
            magnetVis.transform.SetParent(runnerGo.transform, false);
            magnetVis.transform.localPosition = new Vector3(0f, 1.85f, 0.15f);
            magnetVis.transform.localScale = new Vector3(0.75f, 0.75f, 0.75f);
            magnetVis.SetActive(false);
            runner.voteMagnetVisual = magnetVis;

            // Default Menu Preview Character Instance (will cleanly stay or respawn via GameManager)
            var previewChar = (GameObject)PrefabUtility.InstantiatePrefab(charPrefabs[0]);
            previewChar.name = "Char_MitraRunner_Preview";
            previewChar.transform.SetParent(visualRoot.transform, false);

            // Guard Chaser (behind runner)
            var guardGo = new GameObject("GuardChaser");
            guardGo.transform.position = new Vector3(0f, 0f, -2.35f);
            var guardVis = (GameObject)PrefabUtility.InstantiatePrefab(guardPrefab);
            guardVis.name = "Root";
            guardVis.transform.SetParent(guardGo.transform, false);
            var guardChaser = guardGo.AddComponent<GuardChaser>();
            guardChaser.targetRunner = runner;

            // Distant Sansad Horizon Dome
            var domeGo = (GameObject)PrefabUtility.InstantiatePrefab(sansadDomePrefab);
            domeGo.name = "SansadDomeHorizon";
            domeGo.transform.position = new Vector3(0f, -4f, 148f);
            domeGo.transform.localScale = new Vector3(3.4f, 3.4f, 3.4f);

            // Track Generator
            var trackGo = new GameObject("TrackGenerator");
            var trackGen = trackGo.AddComponent<TrackGenerator>();
            trackGen.chunkPrefab = chunkPrefab;
            trackGen.trainPrefabs = trainPrefabs;
            trackGen.rampPrefab = rampPrefab;
            trackGen.barrierLowPrefab = barrierLowPrefab;
            trackGen.barrierHighPrefab = barrierHighPrefab;
            trackGen.coinPrefab = coinPrefab;
            trackGen.powerUpPrefabs = powerUpPrefabs;
            trackGen.sansadDomeHorizon = domeGo.transform;

            // Main Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0.55f, 2.0f, 4.2f);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = 50f;
            cam.nearClipPlane = 0.25f;
            cam.farClipPlane = 280f;
            camGo.AddComponent<AudioListener>();
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.volumeLayerMask = ~0;
            var camRig = camGo.AddComponent<CameraRigController>();
            camRig.target = runnerGo.transform;

            // Curved World Controller & VFX Pool & AudioManager
            var sysGo = new GameObject("GameSystems");
            var curved = sysGo.AddComponent<CurvedWorldController>();
            curved.followTarget = runnerGo.transform;
            var vfx = sysGo.AddComponent<VfxPool>();

            var audioGo = new GameObject("AudioManager");
            var audioMgr = audioGo.AddComponent<AudioManager>();

            var uiGo = new GameObject("UIRoot");
            var uiMgr = uiGo.AddComponent<GameUIManager>();

            // EventSystem
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            esGo.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            esGo.AddComponent<StandaloneInputModule>();
#endif

            // GameManager
            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<GameManager>();
            gm.runner = runner;
            gm.runnerInput = runnerInput;
            gm.guardChaser = guardChaser;
            gm.trackGenerator = trackGen;
            gm.cameraRig = camRig;
            gm.vfxPool = vfx;
            gm.curvedWorld = curved;
            gm.uiManager = uiMgr;
            gm.audioManager = audioMgr;
            gm.characterPrefabs = charPrefabs;

            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Main.unity");
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/Main.unity", true)
            };
        }
    }
}
