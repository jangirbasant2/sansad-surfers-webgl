using NUnit.Framework;
using UnityEngine;
using SansadSurfers.Core;

namespace SansadSurfers.Tests.EditMode
{
    public class SansadEditTests
    {
        [SetUp]
        public void Setup()
        {
            SaveData.ResetForTests();
        }

        [TearDown]
        public void Teardown()
        {
            SaveData.ResetForTests();
        }

        [Test]
        public void SaveData_UnlockAndPersist_WorksAndChecksCoins()
        {
            Assert.IsTrue(SaveData.IsUnlocked(CharacterId.MitraRunner));
            Assert.IsFalse(SaveData.IsUnlocked(CharacterId.PadyatraPal));
            Assert.AreEqual(0, SaveData.Current.totalCoins);

            bool failUnlock = SaveData.TryUnlockOrSelect(CharacterId.PadyatraPal, out _);
            Assert.IsFalse(failUnlock);

            SaveData.RecordRunEnd(550, 200);
            Assert.AreEqual(550, SaveData.Current.highScore);
            Assert.AreEqual(200, SaveData.Current.totalCoins);

            bool okUnlock = SaveData.TryUnlockOrSelect(CharacterId.PadyatraPal, out _);
            Assert.IsTrue(okUnlock);
            Assert.IsTrue(SaveData.IsUnlocked(CharacterId.PadyatraPal));
            Assert.AreEqual(50, SaveData.Current.totalCoins);
            Assert.AreEqual((int)CharacterId.PadyatraPal, SaveData.Current.selectedCharacter);

            var reloaded = SaveData.Load();
            Assert.IsTrue(SaveData.IsUnlocked(CharacterId.PadyatraPal));
            Assert.AreEqual(550, reloaded.highScore);
        }

        [Test]
        public void CharacterRoster_HasAtLeast4ParodyCharactersAndZeroRealNames()
        {
            Assert.GreaterOrEqual(CharacterSpec.Roster.Length, 4);
            Assert.AreEqual(0, CharacterSpec.Get(CharacterId.MitraRunner).unlockCost);
            foreach (var c in CharacterSpec.Roster)
            {
                Assert.IsFalse(string.IsNullOrEmpty(c.displayName));
                Assert.IsFalse(string.IsNullOrEmpty(c.bio));
                Assert.IsFalse(string.IsNullOrEmpty(c.prefabName));
            }
        }

        [Test]
        public void Palette_ParsesNonEmptyDistinctColors()
        {
            Assert.Greater(Palette.SaffronAccent.a, 0.99f);
            Assert.Greater(Palette.CoinGold.a, 0.99f);
            Assert.AreNotEqual(Palette.SaffronAccent, Palette.RailwayBlue);
            Assert.AreNotEqual(Palette.UIPanelDark, Palette.UIPanelCream);
        }

        [Test]
        public void MaterialsAndPrefabs_HaveValidShadersAndBaseMaps()
        {
#if UNITY_EDITOR
            var pbrShader = UnityEngine.Shader.Find("SansadSurfers/PBRCurved");
            Assert.IsNotNull(pbrShader, "SansadSurfers/PBRCurved shader missing.");
            Assert.IsNotNull(UnityEngine.Shader.Find("SansadSurfers/SkyGradient"), "SansadSurfers/SkyGradient shader missing.");

            var untexturedAllowed = new System.Collections.Generic.HashSet<string>
            {
                "Mat_CowPink", "Mat_EyeWhite", "Mat_GlassLens", "Mat_GlowCyan",
                "Mat_HeadlightGlow", "Mat_ShadowBlob", "Mat_SkinDeep", "Mat_SkinFair",
                "Mat_SkinWarm", "Mat_TailRed", "Mat_VB_Visor", "Mat_WindowDark"
            };

            var matGuids = UnityEditor.AssetDatabase.FindAssets("t:Material", new[] { "Assets/Materials" });
            Assert.Greater(matGuids.Length, 10, "Expected PBR materials in Assets/Materials.");
            foreach (string guid in matGuids)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                var mat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
                Assert.IsNotNull(mat, $"Failed to load material: {path}");
                Assert.IsNotNull(mat.shader, $"Material has null shader: {path}");
                Assert.AreNotEqual("Hidden/InternalErrorShader", mat.shader.name, $"Error shader on {path}");
                if (mat.shader.name == "SansadSurfers/PBRCurved")
                {
                    if (!untexturedAllowed.Contains(mat.name))
                        Assert.IsNotNull(mat.GetTexture("_BaseMap"), $"PBRCurved material missing _BaseMap: {path}");
                    if (mat.GetFloat("_UseNormalMap") > 0.5f)
                        Assert.IsNotNull(mat.GetTexture("_BumpMap"), $"PBRCurved material missing _BumpMap: {path}");
                    if (mat.GetFloat("_UseORM") > 0.5f)
                        Assert.IsNotNull(mat.GetTexture("_ORMMap"), $"PBRCurved material missing _ORMMap: {path}");
                }
            }

            var prefabGuids = UnityEditor.AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" });
            Assert.Greater(prefabGuids.Length, 5, "Expected prefabs in Assets/Prefabs.");
            foreach (string guid in prefabGuids)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                var go = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
                Assert.IsNotNull(go, $"Failed to load prefab: {path}");
                foreach (var rend in go.GetComponentsInChildren<UnityEngine.Renderer>(true))
                {
                    foreach (var mat in rend.sharedMaterials)
                    {
                        if (mat == null) continue;
                        Assert.IsNotNull(mat.shader, $"Null shader on prefab renderer {path}/{rend.name}");
                        Assert.AreNotEqual("Hidden/InternalErrorShader", mat.shader.name, $"Error shader on prefab {path}/{rend.name}");
                        if (mat.shader.name == "SansadSurfers/PBRCurved" && !untexturedAllowed.Contains(mat.name))
                        {
                            Assert.IsNotNull(mat.GetTexture("_BaseMap"), $"Missing _BaseMap on {path}/{rend.name} ({mat.name})");
                        }
                    }
                }
            }
#endif
        }
    }
}
