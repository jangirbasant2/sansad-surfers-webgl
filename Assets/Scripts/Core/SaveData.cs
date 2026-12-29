using System;
using System.Collections.Generic;
using UnityEngine;

namespace SansadSurfers.Core
{
    [Serializable]
    public class PlayerSaveModel
    {
        public int highScore;
        public int totalCoins;
        public int selectedCharacter;
        public List<int> unlockedCharacters = new List<int> { 0 };
        public float musicVolume = 0.78f;
        public float sfxVolume = 0.88f;
        public bool musicMuted;
        public bool sfxMuted;
        public bool comedyMuted;
        public bool hasSeenControlsGuide;
        public bool showControlsGuide;
        public bool disclaimerAccepted;
        public bool hindiMode;
        public bool highQuality;
        public bool screenShake = true;
        public float masterVolume = 1f;
    }

    public static class SaveData
    {
        private const string SaveKey = "SansadSurfers_Save_v1";
        private static PlayerSaveModel _cached;

        public static PlayerSaveModel Current
        {
            get
            {
                if (_cached == null) Load();
                return _cached;
            }
        }

        public static PlayerSaveModel Load()
        {
            string raw = PlayerPrefs.GetString(SaveKey, string.Empty);
            if (!string.IsNullOrEmpty(raw))
            {
                try
                {
                    _cached = JsonUtility.FromJson<PlayerSaveModel>(raw);
                }
                catch
                {
                    _cached = null;
                }
            }

            if (_cached == null)
            {
                _cached = new PlayerSaveModel();
            }
            if (_cached.unlockedCharacters == null || _cached.unlockedCharacters.Count == 0)
            {
                _cached.unlockedCharacters = new List<int> { 0 };
            }
            if (!_cached.unlockedCharacters.Contains(0))
            {
                _cached.unlockedCharacters.Add(0);
            }
            return _cached;
        }

        public static void Save()
        {
            if (_cached == null) return;
            string json = JsonUtility.ToJson(_cached);
            PlayerPrefs.SetString(SaveKey, json);
            PlayerPrefs.Save();
        }

        public static bool IsUnlocked(CharacterId id)
        {
            return id == CharacterId.MitraRunner || Current.unlockedCharacters.Contains((int)id);
        }

        public static bool TryUnlockOrSelect(CharacterId id, out string message)
        {
            var spec = CharacterSpec.Get(id);
            if (IsUnlocked(id))
            {
                Current.selectedCharacter = (int)id;
                Save();
                message = $"{spec.displayName} selected!";
                return true;
            }

            if (Current.totalCoins >= spec.unlockCost)
            {
                Current.totalCoins -= spec.unlockCost;
                Current.unlockedCharacters.Add((int)id);
                Current.selectedCharacter = (int)id;
                Save();
                message = $"Unlocked {spec.displayName}!";
                return true;
            }

            int need = spec.unlockCost - Current.totalCoins;
            message = $"Need {need} more Kursi Coins!";
            return false;
        }

        public static void RecordRunEnd(int score, int coinsCollected)
        {
            if (score > Current.highScore)
            {
                Current.highScore = score;
            }
            Current.totalCoins += Mathf.Max(0, coinsCollected);
            Save();
        }

        public static void ResetForTests()
        {
            _cached = new PlayerSaveModel();
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.Save();
        }
    }
}
