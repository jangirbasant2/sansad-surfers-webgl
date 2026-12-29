using System;
using UnityEngine;

namespace SansadSurfers.Audio
{
    public enum DeathAudioSlot { LowTrip, OverheadBonk, KoStinger, Voice0, Voice1, Voice2, Count }

    public sealed class DeathAudioLibrary
    {
        public static readonly string[] Names = { "low_trip", "overhead_bonk", "ko_stinger", "voice_0", "voice_1", "voice_2" };
        private readonly AudioClip[] _clips = new AudioClip[(int)DeathAudioSlot.Count];

        public DeathAudioLibrary()
        {
            var overrides = Resources.Load<DeathAudioOverrides>("DeathAudioOverrides");
            for (int i = 0; i < _clips.Length; i++)
            {
                _clips[i] = overrides != null && overrides.clips != null && i < overrides.clips.Length
                    ? overrides.clips[i] : null;
                if (_clips[i] == null) _clips[i] = Resources.Load<AudioClip>("Comedy/" + Names[i]);
            }
        }

        public AudioClip Get(DeathAudioSlot slot) => _clips[(int)slot];
    }
}
