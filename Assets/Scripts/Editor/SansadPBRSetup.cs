using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using SansadSurfers.Core;

namespace SansadSurfers.EditorTools
{
    public static class SansadPBRSetup
    {
        public struct PbrSpec
        {
            public string pack;
            public Color tint;
            public float metallic;
            public float smoothness;
            public float bumpScale;
            public float occlusion;
            public Color emission;
            public float rim;
            public bool boxProject;
            public float boxScale;
            public bool alphaCutout;
            public bool doubleSided;
            public bool skipMaps;

            public PbrSpec(
                string pack,
                Color tint,
                float metallic = 0f,
                float smoothness = 0.45f,
                float bumpScale = 0.85f,
                float occlusion = 0.85f,
                Color? emission = null,
                float rim = 0.14f,
                bool boxProject = false,
                float boxScale = 0.35f,
                bool alphaCutout = false,
                bool doubleSided = false,
                bool skipMaps = false)
            {
                this.pack = pack;
                this.tint = tint;
                this.metallic = metallic;
                this.smoothness = smoothness;
                this.bumpScale = bumpScale;
                this.occlusion = occlusion;
                this.emission = emission ?? Color.black;
                this.rim = rim;
                this.boxProject = boxProject;
                this.boxScale = boxScale;
                this.alphaCutout = alphaCutout;
                this.doubleSided = doubleSided;
                this.skipMaps = skipMaps;
            }
        }

        [MenuItem("Tools/Sansad Surfers/Upgrade Materials to Curved PBR")]
        public static string UpgradeAll()
        {
            SansadTextureImporter.ConfigureAllProjectTextures();
            var mats = BuildAndUpdateAllMaterials();
            UpdateSkyMaterial();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return $"Upgraded {mats.Count} materials to SansadSurfers/PBRCurved + Sky Panorama.";
        }

        public static Dictionary<string, Material> BuildAndUpdateAllMaterials()
        {
            Shader pbrShader = Shader.Find("SansadSurfers/PBRCurved");
            if (pbrShader == null) throw new Exception("Shader 'SansadSurfers/PBRCurved' not found.");

            var specs = new Dictionary<string, PbrSpec>
            {
                // Characters (Cotton / Wool / Leather / Skin / Hair / Lens / Brass)
                ["Mat_SkinWarm"] = new PbrSpec("skin", Palette.SkinWarm, 0f, 0.40f, 0.18f, 0.65f, null, 0.10f),
                ["Mat_SkinFair"] = new PbrSpec("skin", Palette.SkinFair, 0f, 0.40f, 0.18f, 0.65f, null, 0.10f),
                ["Mat_SkinDeep"] = new PbrSpec("skin", Palette.SkinDeep, 0f, 0.40f, 0.18f, 0.65f, null, 0.10f),
                ["Mat_SaffronJacket"] = new PbrSpec("wool", Palette.SaffronAccent, 0f, 0.24f, 1.05f, 0.88f, null, 0.12f),
                ["Mat_KurtaCream"] = new PbrSpec("cotton", Palette.CreamBand, 0f, 0.22f, 1.05f, 0.85f, null, 0.10f),
                ["Mat_WhiteHair"] = new PbrSpec("cotton", Palette.WhiteHair, 0f, 0.24f, 0.50f, 0.72f, null, 0.12f),
                ["Mat_DarkHair"] = new PbrSpec("cotton", Palette.DarkHair, 0f, 0.26f, 0.50f, 0.72f, null, 0.10f),
                ["Mat_EyeWhite"] = new PbrSpec(null, new Color(0.95f, 0.94f, 0.92f), 0f, 0.72f, 0f, 1f, null, 0.04f, skipMaps: true),
                ["Mat_InkDark"] = new PbrSpec("leather", Palette.ShadowIndigo, 0.05f, 0.34f, 0.45f, 0.85f, null, 0.06f),
                ["Mat_GlassLens"] = new PbrSpec(null, Palette.GlassLens, 0.28f, 0.92f, 0f, 1f, Palette.GlassLens * 0.18f, 0.45f, skipMaps: true),
                ["Mat_GoldTrim"] = new PbrSpec("metal_plate", Palette.MarigoldGold, 0.85f, 0.78f, 0.45f, 0.90f, Palette.MarigoldGold * 0.10f, 0.20f),
                ["Mat_CobaltBlue"] = new PbrSpec("cotton", new Color(0.16f, 0.36f, 0.62f), 0f, 0.24f, 1.05f, 0.88f),
                ["Mat_CoralAccent"] = new PbrSpec("leather", Palette.CoralAccent, 0f, 0.46f, 0.65f, 0.85f),
                ["Mat_NavySuit"] = new PbrSpec("wool", Palette.NavySuit, 0f, 0.26f, 1.05f, 0.88f),
                ["Mat_TealSweater"] = new PbrSpec("wool", Palette.TealSweater, 0f, 0.24f, 1.05f, 0.88f),
                ["Mat_RedStripe"] = new PbrSpec("wool", Palette.RajdhaniRed, 0f, 0.26f, 0.95f, 0.85f),
                ["Mat_YellowBright"] = new PbrSpec("cotton", new Color(0.84f, 0.62f, 0.22f), 0f, 0.24f, 1.00f, 0.85f),
                ["Mat_Khaki"] = new PbrSpec("wool", Palette.KhakiUniform, 0f, 0.25f, 1.05f, 0.88f),
                ["Mat_MaroonCap"] = new PbrSpec("wool", Palette.MaroonCap, 0f, 0.30f, 0.85f, 0.85f),
                ["Mat_WoodLathi"] = new PbrSpec("wood", Palette.ChaiWood, 0f, 0.38f, 0.85f, 0.88f),
                ["Mat_Terracotta"] = new PbrSpec("plaster", Palette.Terracotta, 0f, 0.28f, 0.95f, 0.88f, null, 0.08f, true, 0.25f),
                ["Mat_CowCream"] = new PbrSpec("cotton", Palette.CowCream, 0f, 0.34f, 0.45f, 0.80f),
                ["Mat_CowSpot"] = new PbrSpec("cotton", Palette.CowSpot, 0f, 0.34f, 0.45f, 0.80f),
                ["Mat_CowPink"] = new PbrSpec("skin", Palette.CowPink, 0f, 0.42f, 0.35f, 0.75f),
                ["Mat_Marigold"] = new PbrSpec("cotton", Palette.MarigoldGold, 0f, 0.36f, 0.55f, 0.80f, Palette.MarigoldGold * 0.12f),

                // Trains (Painted Sheet Metal + Corrugated Iron + Reflective Glass + Steel + Glow)
                ["Mat_VB_Body"] = new PbrSpec("metal_plate", new Color(0.95f, 0.94f, 0.91f), 0.22f, 0.74f, 0.55f, 0.85f, null, 0.18f),
                ["Mat_VB_Stripe"] = new PbrSpec("metal_plate", Palette.RailwayBlue, 0.25f, 0.72f, 0.50f, 0.85f),
                ["Mat_VB_Visor"] = new PbrSpec(null, new Color(0.09f, 0.11f, 0.18f), 0.22f, 0.92f, 0f, 1f, null, 0.38f, skipMaps: true),
                ["Mat_VB_NoseBand"] = new PbrSpec("metal_plate", Palette.SaffronAccent, 0.24f, 0.72f, 0.50f, 0.85f),
                ["Mat_ICFBlue"] = new PbrSpec("metal_plate", Palette.RailwayBlue, 0.22f, 0.56f, 0.75f, 0.90f),
                ["Mat_RajdhaniRed"] = new PbrSpec("metal_plate", Palette.RajdhaniRed, 0.25f, 0.62f, 0.70f, 0.90f),
                ["Mat_CreamBand"] = new PbrSpec("metal_plate", Palette.CreamBand, 0.12f, 0.52f, 0.50f, 0.85f),
                ["Mat_GoldStripe"] = new PbrSpec("metal_plate", Palette.MarigoldGold, 0.65f, 0.72f, 0.40f, 0.85f),
                ["Mat_SteelGrey"] = new PbrSpec("corrugated", Palette.SteelSilver, 0.68f, 0.60f, 0.80f, 0.90f),
                ["Mat_MaroonBand"] = new PbrSpec("metal_plate", Palette.MumbaiMaroon, 0.20f, 0.55f, 0.65f, 0.85f),
                ["Mat_HazardYellow"] = new PbrSpec("metal_plate", Palette.StationYellow, 0.12f, 0.44f, 0.35f, 0.85f, Palette.StationYellow * 0.08f),
                ["Mat_RoofGrey"] = new PbrSpec("corrugated", new Color(0.54f, 0.57f, 0.61f), 0.45f, 0.42f, 0.95f, 0.90f, null, 0.10f, true, 0.45f),
                ["Mat_WindowDark"] = new PbrSpec(null, new Color(0.11f, 0.15f, 0.24f), 0.18f, 0.90f, 0f, 1f, new Color(0.06f, 0.07f, 0.09f), 0.35f, skipMaps: true),
                ["Mat_BogieDark"] = new PbrSpec("rust_steel", new Color(0.42f, 0.42f, 0.45f), 0.62f, 0.36f, 0.95f, 0.92f),
                ["Mat_SteelBar"] = new PbrSpec("metal_plate", Palette.SteelSilver, 0.82f, 0.72f, 0.35f, 0.85f),
                ["Mat_HeadlightGlow"] = new PbrSpec(null, Palette.HeadlightGlow, 0.10f, 0.85f, 0f, 1f, Palette.HeadlightGlow * 2.1f, 0.25f, skipMaps: true),
                ["Mat_TailRed"] = new PbrSpec(null, Palette.RajdhaniRed, 0.10f, 0.80f, 0f, 1f, Palette.RajdhaniRed * 1.5f, 0.25f, skipMaps: true),

                // Tracks, Ground, Environment & Heritage Architecture (Box-Projected PBR)
                ["Mat_Ballast"] = new PbrSpec("ballast", new Color(0.92f, 0.90f, 0.88f), 0f, 0.24f, 1.10f, 0.95f, null, 0.04f, true, 0.42f),
                ["Mat_BallastOily"] = new PbrSpec("ballast", new Color(0.62f, 0.59f, 0.56f), 0.08f, 0.34f, 1.15f, 0.96f, null, 0.04f, true, 0.42f),
                ["Mat_Sleeper"] = new PbrSpec("concrete", new Color(0.96f, 0.95f, 0.93f), 0f, 0.30f, 0.95f, 0.90f, null, 0.05f, true, 0.48f),
                ["Mat_SteelRail"] = new PbrSpec("rust_steel", new Color(0.75f, 0.78f, 0.82f), 0.82f, 0.64f, 0.75f, 0.85f, null, 0.18f, true, 0.55f),
                ["Mat_Platform"] = new PbrSpec("concrete", new Color(0.96f, 0.93f, 0.88f), 0f, 0.32f, 0.95f, 0.90f, null, 0.06f, true, 0.35f),
                ["Mat_PlatformSafety"] = new PbrSpec("concrete", Palette.Hex("#C99B20"), 0f, 0.24f, 1.00f, 0.90f, null, 0.04f, true, 0.45f),
                ["Mat_CanopyBlue"] = new PbrSpec("corrugated", Palette.RailwayBlue, 0.35f, 0.48f, 1.0f, 0.90f, null, 0.14f, true, 0.42f),
                ["Mat_Saffron"] = new PbrSpec("metal_plate", Palette.SaffronAccent, 0.15f, 0.54f, 0.65f, 0.85f),
                ["Mat_RedBar"] = new PbrSpec("metal_plate", Palette.RajdhaniRed, 0.12f, 0.52f, 0.65f, 0.85f),
                ["Mat_Sandstone"] = new PbrSpec("sandstone", new Color(0.98f, 0.92f, 0.84f), 0f, 0.28f, 1.05f, 0.90f, null, 0.08f, true, 0.24f),
                ["Mat_SandstoneDark"] = new PbrSpec("sandstone_moss", new Color(0.92f, 0.85f, 0.76f), 0f, 0.24f, 1.05f, 0.92f, null, 0.06f, true, 0.24f),
                ["Mat_Galvanized"] = new PbrSpec("metal_plate", new Color(0.84f, 0.87f, 0.90f), 0.72f, 0.58f, 0.65f, 0.88f),
                ["Mat_Wood"] = new PbrSpec("wood", Color.white, 0f, 0.34f, 0.95f, 0.90f, null, 0.06f, true, 0.36f),
                ["Mat_GoldCoin"] = new PbrSpec("metal_plate", Palette.CoinGold, 0.90f, 0.82f, 0.35f, 0.85f, Palette.CoinGold * 0.48f, 0.30f),
                ["Mat_GoldRim"] = new PbrSpec("metal_plate", Palette.CoinRim, 0.88f, 0.76f, 0.45f, 0.88f, Palette.CoinRim * 0.28f, 0.26f),
                ["Mat_AutoGreen"] = new PbrSpec("metal_plate", Palette.AutoGreen, 0.15f, 0.46f, 0.35f, 0.85f),
                ["Mat_Brass"] = new PbrSpec("metal_plate", Palette.MarigoldGold, 0.88f, 0.76f, 0.45f, 0.88f, Palette.MarigoldGold * 0.20f),
                ["Mat_White"] = new PbrSpec("plaster", Palette.CreamBand, 0f, 0.42f, 0.50f, 0.80f, Palette.HeadlightGlow * 0.65f),
                ["Mat_GlowCyan"] = new PbrSpec(null, Palette.GlowCyan, 0.25f, 0.85f, 0f, 1f, Palette.GlowCyan * 1.65f, 0.40f, skipMaps: true),
                ["Mat_ShadowBlob"] = new PbrSpec(null, Palette.ShadowIndigo, 0f, 0.10f, 0f, 1f, null, 0f, skipMaps: true),

                // New Realistic Environment & Prop Materials
                ["Mat_AsphaltRoad"] = new PbrSpec("asphalt", new Color(0.95f, 0.95f, 0.95f), 0f, 0.34f, 1.05f, 0.92f, null, 0.05f, true, 0.28f),
                ["Mat_DesertGround"] = new PbrSpec("sandstone_moss", new Color(0.84f, 0.74f, 0.62f), 0f, 0.22f, 0.95f, 0.90f, null, 0.04f, true, 0.22f),
                ["Mat_Bark"] = new PbrSpec("bark", Color.white, 0f, 0.20f, 1.15f, 0.92f, null, 0.04f, true, 0.55f),
                ["Mat_TireRubber"] = new PbrSpec("rubber", new Color(0.32f, 0.33f, 0.35f), 0f, 0.28f, 0.95f, 0.90f),
                ["Mat_TreeFoliage"] = new PbrSpec("foliage", new Color(0.95f, 0.98f, 0.88f), 0f, 0.36f, 0.75f, 0.85f, null, 0.12f, false, 1f, alphaCutout: true, doubleSided: true),
                ["Mat_StationSign"] = new PbrSpec(null, Color.white, 0.04f, 0.42f, 0f, 1f, null, 0.06f, skipMaps: true, doubleSided: true),
                ["Mat_StationSign_0"] = new PbrSpec(null, Color.white, 0.04f, 0.42f, 0f, 1f, null, 0.06f, skipMaps: true, doubleSided: true),
                ["Mat_StationSign_1"] = new PbrSpec(null, Color.white, 0.04f, 0.42f, 0f, 1f, null, 0.06f, skipMaps: true, doubleSided: true),
                ["Mat_StationSign_2"] = new PbrSpec(null, Color.white, 0.04f, 0.42f, 0f, 1f, null, 0.06f, skipMaps: true, doubleSided: true),
                ["Mat_StationSign_3"] = new PbrSpec(null, Color.white, 0.04f, 0.42f, 0f, 1f, null, 0.06f, skipMaps: true, doubleSided: true),
                ["Mat_ShopSign"] = new PbrSpec(null, Color.white, 0.04f, 0.40f, 0f, 1f, null, 0.06f, skipMaps: true, doubleSided: true),
                ["Mat_ShopSign_0"] = new PbrSpec(null, Color.white, 0.04f, 0.40f, 0f, 1f, null, 0.06f, skipMaps: true, doubleSided: true),
                ["Mat_ShopSign_1"] = new PbrSpec(null, Color.white, 0.04f, 0.40f, 0f, 1f, null, 0.06f, skipMaps: true, doubleSided: true),
                ["Mat_ShopSign_2"] = new PbrSpec(null, Color.white, 0.04f, 0.40f, 0f, 1f, null, 0.06f, skipMaps: true, doubleSided: true),
                ["Mat_ShopSign_3"] = new PbrSpec(null, Color.white, 0.04f, 0.40f, 0f, 1f, null, 0.06f, skipMaps: true, doubleSided: true),
            };

            var result = new Dictionary<string, Material>();
            foreach (var kv in specs)
            {
                string matPath = $"Assets/Materials/{kv.Key}.mat";
                if (kv.Key == "Mat_ShadowBlob")
                {
                    Shader cs = Shader.Find("SansadSurfers/ContactShadow");
                    var shMat = LoadOrCreateMaterial(matPath, cs != null ? cs : pbrShader);
                    if (cs != null) shMat.shader = cs;
                    var shTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/PBR/contact_shadow.png");
                    shMat.SetTexture("_BaseMap", shTex != null ? shTex : Texture2D.whiteTexture);
                    shMat.SetColor("_BaseColor", new Color(0.03f, 0.03f, 0.05f, 0.72f));
                    shMat.SetOverrideTag("RenderType", "Transparent");
                    shMat.renderQueue = (int)RenderQueue.Transparent - 10;
                    shMat.enableInstancing = true;
                    EditorUtility.SetDirty(shMat);
                    result[kv.Key] = shMat;
                    continue;
                }
                var mat = LoadOrCreateMaterial(matPath, pbrShader);
                ApplyPbrSpec(mat, pbrShader, kv.Key, kv.Value);
                result[kv.Key] = mat;
            }

            // Scenery Mohalla Stucco Variants under Assets/Generated/Scenery/
            if (!AssetDatabase.IsValidFolder("Assets/Generated")) AssetDatabase.CreateFolder("Assets", "Generated");
            if (!AssetDatabase.IsValidFolder("Assets/Generated/Scenery")) AssetDatabase.CreateFolder("Assets/Generated", "Scenery");
            var mohallaColors = new (string name, string hex)[]
            {
                ("Mint", "#8BC9AC"),
                ("Blue", "#87BCE3"),
                ("Mustard", "#D8A83F"),
                ("Rose", "#D98570"),
            };
            foreach (var item in mohallaColors)
            {
                string path = $"Assets/Generated/Scenery/{item.name}.mat";
                var mat = LoadOrCreateMaterial(path, pbrShader);
                ApplyPbrSpec(mat, pbrShader, item.name, new PbrSpec("plaster", Palette.Hex(item.hex), 0f, 0.32f, 0.90f, 0.88f, null, 0.10f, true, 0.25f));
                result[item.name] = mat;
            }

            return result;
        }

        private static Material LoadOrCreateMaterial(string matPath, Shader shader)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }
            return mat;
        }

        private static void ApplyPbrSpec(Material mat, Shader shader, string matKey, PbrSpec sp)
        {
            mat.shader = shader;
            mat.SetColor("_BaseColor", sp.tint);
            mat.SetFloat("_Metallic", sp.metallic);
            mat.SetFloat("_Smoothness", sp.smoothness);
            mat.SetFloat("_BumpScale", sp.bumpScale);
            mat.SetFloat("_OcclusionStrength", sp.occlusion);
            mat.SetColor("_EmissionColor", sp.emission);
            mat.SetColor("_RimColor", Palette.SunWarmLight);
            mat.SetFloat("_RimPower", 4.0f);
            mat.SetFloat("_RimStrength", sp.rim);
            mat.SetFloat("_UseBoxProjection", sp.boxProject ? 1f : 0f);
            mat.SetFloat("_TriplanarScale", sp.boxScale);
            mat.SetFloat("_Cutoff", 0.42f);
            mat.SetFloat("_Cull", sp.doubleSided ? 0f : 2f);

            if (sp.alphaCutout)
            {
                mat.SetFloat("_AlphaClip", 1f);
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.SetOverrideTag("RenderType", "TransparentCutout");
                mat.renderQueue = (int)RenderQueue.AlphaTest;
            }
            else
            {
                mat.SetFloat("_AlphaClip", 0f);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.SetOverrideTag("RenderType", "Opaque");
                mat.renderQueue = -1;
            }

            if (matKey.StartsWith("Mat_StationSign"))
            {
                int row = 0;
                if (matKey.Length > "Mat_StationSign_".Length && int.TryParse(matKey.Substring("Mat_StationSign_".Length), out int parsed))
                    row = Mathf.Clamp(parsed, 0, 3);
                mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Signs/station_boards_albedo.png"));
                mat.SetTextureScale("_BaseMap", Vector2.one);
                mat.SetTextureOffset("_BaseMap", new Vector2(0f, -0.25f * row));
                mat.SetTexture("_BumpMap", null);
                mat.SetTexture("_ORMMap", null);
                mat.SetFloat("_UseNormalMap", 0f);
                mat.SetFloat("_UseORM", 0f);
            }
            else if (matKey.StartsWith("Mat_ShopSign"))
            {
                int row = 0;
                if (matKey.Length > "Mat_ShopSign_".Length && int.TryParse(matKey.Substring("Mat_ShopSign_".Length), out int parsed))
                    row = Mathf.Clamp(parsed, 0, 3);
                mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Signs/shop_signs_albedo.png"));
                mat.SetTextureScale("_BaseMap", new Vector2(1f, 0.25f));
                mat.SetTextureOffset("_BaseMap", new Vector2(0f, 0.75f - 0.25f * row));
                mat.SetTexture("_BumpMap", null);
                mat.SetTexture("_ORMMap", null);
                mat.SetFloat("_UseNormalMap", 0f);
                mat.SetFloat("_UseORM", 0f);
            }
            else if (sp.skipMaps || string.IsNullOrEmpty(sp.pack))
            {
                mat.SetTexture("_BaseMap", Texture2D.whiteTexture);
                mat.SetTexture("_BumpMap", null);
                mat.SetTexture("_ORMMap", null);
                mat.SetFloat("_UseNormalMap", 0f);
                mat.SetFloat("_UseORM", 0f);
            }
            else
            {
                var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/PBR/{sp.pack}_albedo.png");
                var normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/PBR/{sp.pack}_normal.png");
                var orm = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/PBR/{sp.pack}_orm.png");

                mat.SetTexture("_BaseMap", albedo != null ? albedo : Texture2D.whiteTexture);
                mat.SetTexture("_BumpMap", normal);
                mat.SetTexture("_ORMMap", orm);
                mat.SetFloat("_UseNormalMap", normal != null ? 1f : 0f);
                mat.SetFloat("_UseORM", orm != null ? 1f : 0f);
            }

            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
        }

        public static void UpdateSkyMaterial()
        {
            string path = "Assets/Materials/Sky_SansadDay.mat";
            Shader skyShader = Shader.Find("SansadSurfers/SkyGradient");
            if (skyShader == null) return;
            var mat = LoadOrCreateMaterial(path, skyShader);
            var skyTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Sky/sky_golden_hour.png");
            if (skyTex != null) mat.SetTexture("_SkyPanorama", skyTex);
            mat.SetFloat("_PanoramaBlend", 0.42f);
            mat.SetFloat("_PanoramaExposure", 1.06f);
            mat.SetColor("_ZenithColor", Palette.SkyZenith);
            mat.SetColor("_MidColor", Palette.SkyMid);
            mat.SetColor("_HorizonColor", Palette.SkyHorizon);
            mat.SetColor("_GroundColor", Palette.AmbientGround);
            mat.SetColor("_SunColor", Palette.SunWarmLight);
            Vector3 sunDir = (Quaternion.Euler(29f, -38f, 0f) * Vector3.back).normalized;
            mat.SetVector("_SunDirection", new Vector4(sunDir.x, sunDir.y, sunDir.z, 0f));
            mat.SetFloat("_SunSize", 0.068f);
            EditorUtility.SetDirty(mat);
        }
    }
}
