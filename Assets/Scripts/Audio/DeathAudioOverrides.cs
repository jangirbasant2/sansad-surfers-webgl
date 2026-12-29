using UnityEngine;

namespace SansadSurfers.Audio
{
    public sealed class DeathAudioOverrides : ScriptableObject
    {
        public AudioClip[] clips = new AudioClip[(int)DeathAudioSlot.Count];
    }
}
