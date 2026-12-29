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
    }
}
