using System;
using UnityEditor;
using UnityEngine;

namespace SansadSurfers.EditorTools
{
    public sealed class SansadTextureImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Textures/", StringComparison.OrdinalIgnoreCase))
                return;
            ConfigureImporter((TextureImporter)assetImporter, assetPath);
        }

        [MenuItem("Tools/Sansad Surfers/Enforce PBR Texture Import Settings")]
        public static string ConfigureAllProjectTextures()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Textures" });
            int count = 0;
            foreach (string g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                if (ConfigureImporter(imp, path))
                {
                    imp.SaveAndReimport();
                    count++;
                }
            }
            return $"Verified texture import rules across {guids.Length} assets ({count} updated).";
        }

        public static bool ConfigureImporter(TextureImporter imp, string path)
        {
            bool dirty = false;
            string lower = path.ToLowerInvariant();
            bool isNormal = lower.Contains("_normal");
            bool isOrm = lower.Contains("_orm");
            bool isSign = lower.Contains("/signs/");
            bool isSky = lower.Contains("/sky/");
            bool isFoliage = lower.Contains("foliage_albedo");
            bool isShadow = lower.Contains("contact_shadow");
            bool isTrackOrGround = lower.Contains("ballast") || lower.Contains("asphalt") || lower.Contains("concrete");

            TextureImporterType targetType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (imp.textureType != targetType) { imp.textureType = targetType; dirty = true; }

            bool wantSrgb = !isNormal && !isOrm;
            if (imp.sRGBTexture != wantSrgb) { imp.sRGBTexture = wantSrgb; dirty = true; }

            bool wantMip = !isSky && !isShadow;
            if (imp.mipmapEnabled != wantMip) { imp.mipmapEnabled = wantMip; dirty = true; }

            if ((isFoliage || isShadow) && !imp.alphaIsTransparency) { imp.alphaIsTransparency = true; dirty = true; }

            FilterMode wantFilter = (isSky || isShadow) ? FilterMode.Bilinear : FilterMode.Trilinear;
            if (imp.filterMode != wantFilter) { imp.filterMode = wantFilter; dirty = true; }

            int wantAniso = isTrackOrGround ? 8 : (isSign || isSky || isShadow ? 1 : 4);
            if (imp.anisoLevel != wantAniso) { imp.anisoLevel = wantAniso; dirty = true; }

            TextureWrapMode wantWrap = (isSign || isSky || isFoliage || isShadow) ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            if (imp.wrapMode != wantWrap) { imp.wrapMode = wantWrap; dirty = true; }

            bool isSecondaryCharacterOrDetailMap = (isNormal || isOrm) &&
                (lower.Contains("cotton_") || lower.Contains("wool_") || lower.Contains("bark_") ||
                 lower.Contains("rubber_") || lower.Contains("leather_") || lower.Contains("foliage_"));
            int targetMax = isShadow ? 128 : ((isSky || isSign) ? 1024 : (isSecondaryCharacterOrDetailMap ? 256 : 512));
            if (imp.maxTextureSize != targetMax) { imp.maxTextureSize = targetMax; dirty = true; }
            if (imp.textureCompression != TextureImporterCompression.Compressed)
            {
                imp.textureCompression = TextureImporterCompression.Compressed;
                dirty = true;
            }

            var webSettings = imp.GetPlatformTextureSettings("WebGL");
            bool webDirty = !webSettings.overridden ||
                            webSettings.maxTextureSize != targetMax ||
                            webSettings.textureCompression != TextureImporterCompression.Compressed ||
                            webSettings.compressionQuality != 60;
            if (webDirty)
            {
                webSettings.name = "WebGL";
                webSettings.overridden = true;
                webSettings.maxTextureSize = targetMax;
                webSettings.textureCompression = TextureImporterCompression.Compressed;
                webSettings.compressionQuality = 60;
                webSettings.crunchedCompression = false;
                imp.SetPlatformTextureSettings(webSettings);
                dirty = true;
            }

            return dirty;
        }
    }
}
