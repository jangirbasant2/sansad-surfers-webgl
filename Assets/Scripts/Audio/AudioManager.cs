using UnityEngine;
using SansadSurfers.Core;
using System.Runtime.InteropServices;
using System.Collections;

namespace SansadSurfers.Audio
{
    public class AudioManager : MonoBehaviour
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void SansadResumeAudio();
#endif
        public static AudioManager Instance { get; private set; }

        [Header("Audio Clips (Populated in Phase 4)")]
        public AudioClip bgmLoop;
        public AudioClip trackClackLoop;
        public AudioClip trainHorn;
        public AudioClip guardWhistle;
        public AudioClip coinPickup;
        public AudioClip jumpSfx;
        public AudioClip landSfx;
        public AudioClip rollSfx;
        public AudioClip laneSwitchSfx;
        public AudioClip stumbleBonk;
        public AudioClip powerUpActivate;
        public AudioClip powerUpExpire;
        public AudioClip autoHorn;
        public AudioClip autoBreak;
        public AudioClip gameOverStinger;
        public AudioClip uiClick;
        public AudioClip[] characterBarks;
        public AudioClip[] stationEasterEggs;

        private AudioSource _bgmSource;
        private AudioSource _clackSource;
        private AudioSource _sfxSource;
        private AudioSource _laneSource;
        private AudioSource _comedySource;
        private DeathAudioLibrary _deathAudio;
        private float _nextComedyTime;
        private Coroutine _comedyRoutine;
        public DeathAudioSlot LastDeathAudioSlot { get; private set; }
        public DeathCause LastDeathReaction { get; private set; }
        private AudioSource[] _spatialSources;
        private int _spatialIndex;
        private float _nextLaneTime;
        private float _nextTrafficTime;
        private float _duck = 1f;
        private float _stumbleUntil;
        private bool _audioUnlocked;
        private bool _pausedDuck;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _bgmSource = gameObject.AddComponent<AudioSource>();
            _bgmSource.loop = true;
            _bgmSource.playOnAwake = false;
            _bgmSource.spatialBlend = 0f;

            _clackSource = gameObject.AddComponent<AudioSource>();
            _clackSource.loop = true;
            _clackSource.playOnAwake = false;
            _clackSource.spatialBlend = 0f;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.loop = false;
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            _laneSource = gameObject.AddComponent<AudioSource>();
            _laneSource.playOnAwake = false;
            _comedySource = gameObject.AddComponent<AudioSource>();
            _comedySource.playOnAwake = false;
            _comedySource.spatialBlend = 0f;
            _deathAudio = new DeathAudioLibrary();
            _spatialSources = new AudioSource[4];
            for (int i = 0; i < _spatialSources.Length; i++)
            {
                var voiceObject = new GameObject("Spatial audio " + i);
                voiceObject.transform.SetParent(transform, false);
                var voice = voiceObject.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.spatialBlend = 1f;
                voice.rolloffMode = AudioRolloffMode.Logarithmic;
                voice.minDistance = 3f;
                voice.maxDistance = 55f;
                _spatialSources[i] = voice;
            }

            ApplyVolumeSettings();
        }

        public void UnlockWebAudio()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            SansadResumeAudio();
#endif
            _audioUnlocked = true;
            ApplyVolumeSettings();
            if (_bgmSource.clip != null && !_bgmSource.isPlaying)
            {
                _bgmSource.Play();
            }
        }

        public void ApplyVolumeSettings()
        {
            var save = SaveData.Current;
            float musicGain = save.musicMuted ? 0f : save.masterVolume * save.musicVolume * _duck;
            float sfxGain = save.sfxMuted ? 0f : save.masterVolume * save.sfxVolume;

            if (_bgmSource != null) _bgmSource.volume = musicGain;
            if (_clackSource != null) _clackSource.volume = sfxGain * 0.35f;
            if (_sfxSource != null) _sfxSource.volume = sfxGain;
            if (_laneSource != null) _laneSource.volume = sfxGain * 0.26f;
            if (_comedySource != null)
            {
                _comedySource.volume = SaveData.Current.comedyMuted ? 0f : sfxGain * 0.72f;
                if (SaveData.Current.comedyMuted || SaveData.Current.sfxMuted) _comedySource.Stop();
            }
        }

        private void Update()
        {
            float target = _pausedDuck ? 0.45f : Time.unscaledTime < _stumbleUntil ? 0.65f : 1f;
            float next = Mathf.MoveTowards(_duck, target, Time.unscaledDeltaTime * 2.5f);
            if (!Mathf.Approximately(next, _duck))
            {
                _duck = next;
                ApplyVolumeSettings();
            }
        }

        public void SetStumbleDuck() => _stumbleUntil = Time.unscaledTime + 0.65f;

        public void SetPausedDuck(bool paused)
        {
            _pausedDuck = paused;
            ApplyVolumeSettings();
        }

        public void PlayMenuAmbience()
        {
            _pausedDuck = false;
            ApplyVolumeSettings();
            if (_clackSource != null) _clackSource.Stop();
            if (_audioUnlocked && bgmLoop != null && _bgmSource != null)
            {
                if (_bgmSource.clip != bgmLoop) _bgmSource.clip = bgmLoop;
                if (!_bgmSource.isPlaying) _bgmSource.Play();
            }
        }

        public void PlayStartWhistleAndMusic()
        {
            _audioUnlocked = true;
            _pausedDuck = false;
            ApplyVolumeSettings();
            if (bgmLoop != null && _bgmSource != null)
            {
                _bgmSource.clip = bgmLoop;
                if (!_bgmSource.isPlaying) _bgmSource.Play();
            }
            if (trackClackLoop != null && _clackSource != null)
            {
                _clackSource.clip = trackClackLoop;
                if (!_clackSource.isPlaying) _clackSource.Play();
            }
            PlayOneShot(guardWhistle, 0.9f, 1.0f);
        }

        public void UpdateTrackClackPitch(float speedRatio, bool grounded)
        {
            if (_clackSource == null || trackClackLoop == null) return;
            var save = SaveData.Current;
            float targetVol = (grounded && !save.sfxMuted && speedRatio > 0.1f) ? save.masterVolume * save.sfxVolume * 0.32f : 0f;
            _clackSource.volume = Mathf.Lerp(_clackSource.volume, targetVol, Time.unscaledDeltaTime * 8f);
            _clackSource.pitch = Mathf.Clamp(0.85f + speedRatio * 0.3f, 0.8f, 1.45f);
        }

        public void PlayCoinPickup(int combo)
        {
            float pitch = 1.0f + Mathf.Clamp(combo, 0, 12) * 0.035f;
            PlayOneShot(coinPickup, 0.72f, pitch);
        }

        public void PlayJump() => PlayOneShot(jumpSfx, 0.82f, Random.Range(0.95f, 1.07f));
        public void PlayLand() => PlayOneShot(landSfx, 0.7f, Random.Range(0.94f, 1.06f));
        public void PlayRoll() => PlayOneShot(rollSfx, 0.8f, Random.Range(0.95f, 1.05f));
        public void PlayLaneSwitch()
        {
            if (_laneSource == null || laneSwitchSfx == null || SaveData.Current.sfxMuted || Time.unscaledTime < _nextLaneTime) return;
            _nextLaneTime = Time.unscaledTime + 0.12f;
            _laneSource.Stop();
            _laneSource.clip = laneSwitchSfx;
            _laneSource.pitch = Random.Range(0.94f, 1.06f);
            _laneSource.Play();
        }

        public void PlayTrainHorn(Vector3 position) => PlaySpatial(trainHorn, position, 0.88f);

        public void PlayTrafficPass(Vector3 position)
        {
            if (Time.unscaledTime < _nextTrafficTime) return;
            _nextTrafficTime = Time.unscaledTime + 1.2f;
            PlaySpatial(autoHorn, position, 0.20f);
        }

        private void PlaySpatial(AudioClip clip, Vector3 position, float gain)
        {
            var save = SaveData.Current;
            if (clip == null || save.sfxMuted || _spatialSources == null) return;
            var voice = _spatialSources[_spatialIndex];
            _spatialIndex = (_spatialIndex + 1) % _spatialSources.Length;
            voice.Stop();
            voice.transform.position = position;
            voice.clip = clip;
            voice.volume = save.masterVolume * save.sfxVolume * gain;
            voice.pitch = Random.Range(0.97f, 1.03f);
            voice.Play();
        }
        public void PlayGuardWhistle() => PlayOneShot(guardWhistle, 0.92f, Random.Range(0.98f, 1.04f));
        public void PlayStumbleBonk() => PlayOneShot(stumbleBonk, 0.95f, 1.0f);
        public void PlayPowerUpActivate() => PlayOneShot(powerUpActivate, 0.9f, 1.0f);
        public void PlayPowerUpExpire() => PlayOneShot(powerUpExpire, 0.75f, 1.0f);
        public void PlayAutoRickshawHorn() => PlayOneShot(autoHorn, 0.9f, 1.0f);
        public void PlayAutoRickshawBreak() => PlayOneShot(autoBreak, 0.95f, 1.0f);
        public void PlayUiClick() => PlayOneShot(uiClick, 0.7f, Random.Range(0.96f, 1.05f));

        public AudioClip GetDeathClip(DeathAudioSlot slot) => _deathAudio?.Get(slot);

        public void PlayDeathReaction(DeathCause cause)
        {
            LastDeathReaction = cause;
            GameManager.ReportWebEvent(6, (int)cause);
            bool clipReady = cause == DeathCause.FrontTrain ? trainHorn != null && stumbleBonk != null :
                cause == DeathCause.LowBarrier ? GetDeathClip(DeathAudioSlot.LowTrip) != null :
                cause == DeathCause.OverheadGantry ? GetDeathClip(DeathAudioSlot.OverheadBonk) != null :
                cause == DeathCause.GuardCatch ? guardWhistle != null : autoBreak != null && autoHorn != null;
            GameManager.ReportWebEvent(10, clipReady ? 1 : 0);
            switch (cause)
            {
                case DeathCause.FrontTrain:
                    PlayOneShot(trainHorn, 0.65f, 1f);
                    PlayStumbleBonk();
                    break;
                case DeathCause.LowBarrier:
                    PlayOneShot(GetDeathClip(DeathAudioSlot.LowTrip), 0.9f, 1f);
                    break;
                case DeathCause.OverheadGantry:
                    PlayOneShot(GetDeathClip(DeathAudioSlot.OverheadBonk), 0.9f, 1f);
                    break;
                case DeathCause.GuardCatch:
                    PlayGuardWhistle();
                    break;
                case DeathCause.AutoShield:
                    PlayAutoRickshawBreak();
                    PlayAutoRickshawHorn();
                    break;
            }
#if UNITY_WEBGL && !UNITY_EDITOR
            StartCoroutine(ReportReactionPlayback(cause));
#endif
            LastDeathAudioSlot = cause == DeathCause.LowBarrier ? DeathAudioSlot.LowTrip :
                cause == DeathCause.OverheadGantry ? DeathAudioSlot.OverheadBonk : DeathAudioSlot.KoStinger;
            if (cause != DeathCause.AutoShield && ComedyAvailable())
            {
                _nextComedyTime = Time.unscaledTime + 3.5f;
                if (_comedyRoutine != null) StopCoroutine(_comedyRoutine);
                _comedyRoutine = StartCoroutine(DeathComedyRoutine());
            }
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        private IEnumerator ReportReactionPlayback(DeathCause cause)
        {
            yield return null;
            GameManager.ReportWebEvent(11, (int)cause * 2 + (_sfxSource != null && _sfxSource.isPlaying ? 1 : 0));
        }
#endif

        private bool ComedyAvailable() => _comedySource != null && !SaveData.Current.comedyMuted &&
            !SaveData.Current.sfxMuted && Time.unscaledTime >= _nextComedyTime;

        private IEnumerator DeathComedyRoutine()
        {
            PlayComedyClip(DeathAudioSlot.KoStinger);
            yield return new WaitForSecondsRealtime(0.55f);
            if (!SaveData.Current.comedyMuted && !SaveData.Current.sfxMuted)
                PlayComedyClip((DeathAudioSlot)((int)DeathAudioSlot.Voice0 + Random.Range(0, 3)));
            _comedyRoutine = null;
        }

        private void PlayComedyClip(DeathAudioSlot slot)
        {
            var clip = GetDeathClip(slot);
            if (clip == null) return;
            _comedySource.Stop();
            _comedySource.clip = clip;
            _comedySource.pitch = 1f;
            _comedySource.Play();
        }

        public void PlayComedyVoice(int index)
        {
            if (!ComedyAvailable()) return;
            _nextComedyTime = Time.unscaledTime + 3.5f;
            PlayComedyClip((DeathAudioSlot)((int)DeathAudioSlot.Voice0 + Mathf.Clamp(index, 0, 2)));
        }

        public void PlayGameOverStinger()
        {
            if (_clackSource != null) _clackSource.Stop();
            SetPausedDuck(true);
        }

        public void PlayCharacterBark()
        {
            if (SaveData.Current.comedyMuted || characterBarks == null || characterBarks.Length == 0) return;
            var clip = characterBarks[Random.Range(0, characterBarks.Length)];
            PlayOneShot(clip, 0.85f, Random.Range(0.96f, 1.05f));
        }

        public void PlayStationEasterEgg()
        {
            if (stationEasterEggs == null || stationEasterEggs.Length == 0) return;
            var clip = stationEasterEggs[Random.Range(0, stationEasterEggs.Length)];
            PlayOneShot(clip, 0.45f, 1.0f);
        }

        private void PlayOneShot(AudioClip clip, float volumeScale, float pitch)
        {
            if (clip == null || _sfxSource == null || SaveData.Current.sfxMuted) return;
            _sfxSource.pitch = pitch;
            _sfxSource.PlayOneShot(clip, volumeScale);
        }
    }
}
