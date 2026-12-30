using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif
using SansadSurfers.Audio;
using SansadSurfers.Player;
using SansadSurfers.UI;
using SansadSurfers.World;

namespace SansadSurfers.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Scene Wiring")]
        public RunnerController runner;
        public RunnerInput runnerInput;
        public GuardChaser guardChaser;
        public TrackGenerator trackGenerator;
        public CameraRigController cameraRig;
        public VfxPool vfxPool;
        public CurvedWorldController curvedWorld;
        public GameUIManager uiManager;
        public AudioManager audioManager;

        [Header("Playable Character Prefabs")]
        public GameObject[] characterPrefabs; // Indexed by CharacterId

        [Header("Power-up Durations & Shield")]
        public float voteMagnetDuration = 10f;
        public float pushpakKettleDuration = 8f;
        public float jumlaSpringsDuration = 10f;
        public float exitPoll2xDuration = 12f;
        public float flyingAutoDuration = 12f;
        public float flyingAutoCooldown = 18f;

        public GameState State { get; private set; } = GameState.Title;
        public int RunScore { get; private set; }
        public int RunCoins { get; private set; }
        public int CoinCombo { get; private set; }
        public float MagnetTimer { get; private set; }
        public float KettleTimer { get; private set; }
        public float SpringsTimer { get; private set; }
        public float MultiplierTimer { get; private set; }
        public float AutoShieldTimer { get; private set; }
        public float AutoCooldownTimer { get; private set; }
        public int ActiveMultiplier => MultiplierTimer > 0f ? 2 : 1;
        public string LastHeadline { get; private set; }
        public bool IsNewHighScoreThisRun { get; private set; }
        public bool IsResuming { get; private set; }
        public int ResumeCountdown { get; private set; }
        public DeathCause LastDeathCause { get; private set; }
        public float DeathReactionUntil { get; private set; }
        public bool IsDeathAnimating => State == GameState.Ended && Time.unscaledTime < DeathReactionUntil;

        public event Action<GameState> StateChanged;

        private GameObject _activeCharInstance;
        private int _loadedCharIndex = -1;
        private float _comboResetTimer;
        private float _hitStopTimer;
        private float _rawScoreAccum;
        private float _ambientEggTimer = 14f;
        private Coroutine _resumeRoutine;
        private int _speedMilestone;
        private float _nextPaceReport;
        private bool _started;
        private bool _webBoardRequested;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void SansadReportEvent(int kind, int value);
        [DllImport("__Internal")]
        private static extern int SansadVerificationEnabled();
#endif

#if UNITY_WEBGL && !UNITY_EDITOR
        [UnityEngine.Scripting.Preserve]
        public void VerifyDeathReaction(int requested)
        {
            if (SansadVerificationEnabled() == 0 || requested < 0 || requested > 4) return;
            WebReactionVerification.Run(this, (DeathCause)requested);
        }
#endif
        public static void ReportWebEvent(int kind, int value)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            SansadReportEvent(kind, value);
#endif
        }

        private static readonly string[] RandomJumlaHeadlines = new[]
        {
            "EXIT POLL ALERT: Projections confirm you were 100% about to beat your high score — margin of error: 1 train!",
            "BREAKING: Sources say Chai Bhaiya demands compensation after Flying Auto-Rickshaw hovered over Vande Bharat!",
            "SANSAD EXPRESS: Hawaldar Whistle awarded 'Fastest Waddle of the Year' after dramatic platform sprint!",
            "AAJ KA MUDDA: Stray cow spotted cheering near Chai Chowk while commuter forgets to duck under 25kV gantry!",
            "SPECIAL BULLETIN: Jumla Springs recall issued after runner overshoots Sansad Junction entirely!",
            "RAIL BUDGET UPDATE: Kursi Coins surge 400% following daring rooftop sprint across Rajdhani coaches!"
        };

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Application.targetFrameRate = -1; // WebGL browser requestAnimationFrame
            GameLayers.ConfigureRuntimeCollisionMatrix();
            SaveData.Load();
            WorldLighting.Apply();
#if UNITY_WEBGL && !UNITY_EDITOR
            WebPerformanceSettings.Apply(SaveData.Current.highQuality);
#endif
        }

        private void Start()
        {
            if (runnerInput != null)
            {
                runnerInput.PausePressed += HandlePauseToggle;
            }

            if (runner != null)
            {
                runner.Jumped += () => { audioManager?.PlayJump(); ReportWebEvent(2, 1); };
                runner.Landed += () =>
                {
                    audioManager?.PlayLand();
                    vfxPool?.PlayLandingDust(runner.transform.position);
                };
                runner.Rolled += () => audioManager?.PlayRoll();
                runner.LaneSwitched += () => { audioManager?.PlayLaneSwitch(); ReportWebEvent(1, runner.CurrentLane); };
                vfxPool?.AttachPlayerTrails(runner.transform);
            }

            SpawnSelectedCharacter((CharacterId)SaveData.Current.selectedCharacter);
            ResetToTitleState();
            _started = true;
            if (_webBoardRequested)
            {
                _webBoardRequested = false;
                BoardTrainFromWeb();
            }
        }

        public void SpawnSelectedCharacter(CharacterId id)
        {
            int idx = Mathf.Clamp((int)id, 0, characterPrefabs != null ? characterPrefabs.Length - 1 : 0);
            if (characterPrefabs == null || characterPrefabs.Length == 0 || characterPrefabs[idx] == null) return;
            if (_loadedCharIndex == idx && _activeCharInstance != null) return;

            if (_activeCharInstance != null) Destroy(_activeCharInstance);
            Transform parent = runner != null && runner.visualRoot != null ? runner.visualRoot : (runner != null ? runner.transform : transform);
            for (int c = parent.childCount - 1; c >= 0; c--)
            {
                var child = parent.GetChild(c);
                if (child.GetComponent<ProceduralCharacterAnimator>() != null || child.name.Contains("Char_"))
                {
                    Destroy(child.gameObject);
                }
            }
            _activeCharInstance = Instantiate(characterPrefabs[idx], parent);
            _activeCharInstance.transform.localPosition = Vector3.zero;
            _activeCharInstance.transform.localRotation = Quaternion.identity;
            _loadedCharIndex = idx;

            var anim = _activeCharInstance.GetComponent<ProceduralCharacterAnimator>();
            if (anim == null) anim = _activeCharInstance.AddComponent<ProceduralCharacterAnimator>();
            if (runner != null) runner.SetAnimator(anim);
        }

        public void ResetToTitleState()
        {
            Time.timeScale = 1f;
            ClearRunValues();
            if (runner != null) runner.ResetRunner();
            if (guardChaser != null) guardChaser.ResetChaser();
            if (trackGenerator != null && runner != null) trackGenerator.InitializeGenerator(runner.transform);
            vfxPool?.SetJetpackTrailActive(false);

            SetState(GameState.Title);
            cameraRig?.ResetCameraImmediate();
            audioManager?.PlayMenuAmbience();
        }

        public void StartNewRun()
        {
            Time.timeScale = 1f;
            ClearRunValues();
            SpawnSelectedCharacter((CharacterId)SaveData.Current.selectedCharacter);

            if (runner != null)
            {
                runner.ResetRunner();
                runner.StartRun();
            }
            if (guardChaser != null) guardChaser.ResetChaser();
            if (trackGenerator != null && runner != null) trackGenerator.InitializeGenerator(runner.transform);
            trackGenerator?.HideMenuBackground();

            SetState(GameState.Playing);
            uiManager?.ShowOpeningGuide();
            cameraRig?.ResetCameraImmediate();
            audioManager?.PlayStartWhistleAndMusic();
            audioManager?.PlayCharacterBark();
        }

        public void TogglePause()
        {
            if (State == GameState.Playing)
            {
                Time.timeScale = 0f;
                SetState(GameState.Paused);
                audioManager?.SetPausedDuck(true);
            }
            else if (State == GameState.Paused)
            {
                if (!IsResuming) _resumeRoutine = StartCoroutine(ResumeCountdownRoutine());
            }
        }

        private IEnumerator ResumeCountdownRoutine()
        {
            IsResuming = true;
            for (int count = 3; count > 0; count--)
            {
                ResumeCountdown = count;
                yield return new WaitForSecondsRealtime(1f);
            }
            IsResuming = false;
            ResumeCountdown = 0;
            DeathReactionUntil = 0f;
            _resumeRoutine = null;
            runnerInput?.ClearBuffer();
            Time.timeScale = 1f;
            SetState(GameState.Playing);
            audioManager?.SetPausedDuck(false);
        }

        private void HandlePauseToggle()
        {
            if (State == GameState.Playing || State == GameState.Paused)
            {
                TogglePause();
            }
        }

        private void ClearRunValues()
        {
            if (_resumeRoutine != null) StopCoroutine(_resumeRoutine);
            _resumeRoutine = null;
            IsResuming = false;
            ResumeCountdown = 0;
            DeathReactionUntil = 0f;
            _speedMilestone = 0;
            _nextPaceReport = 0f;
            RunScore = 0;
            RunCoins = 0;
            CoinCombo = 0;
            _rawScoreAccum = 0f;
            MagnetTimer = 0f;
            KettleTimer = 0f;
            SpringsTimer = 0f;
            MultiplierTimer = 0f;
            AutoShieldTimer = 0f;
            AutoCooldownTimer = 0f;
            _hitStopTimer = 0f;
            LastHeadline = string.Empty;
            IsNewHighScoreThisRun = false;
        }

        private void FixedUpdate()
        {
            if (State != GameState.Playing) return;
            float dt = Time.fixedDeltaTime;

            TickPowerUpTimers(dt);

            if (_comboResetTimer > 0f)
            {
                _comboResetTimer -= dt;
                if (_comboResetTimer <= 0f) CoinCombo = 0;
            }

            _ambientEggTimer -= dt;
            if (_ambientEggTimer <= 0f)
            {
                _ambientEggTimer = UnityEngine.Random.Range(16f, 26f);
                audioManager?.PlayStationEasterEgg();
                if (UnityEngine.Random.value < 0.3f) uiManager?.ShowBanner(ComedyLines.Ambient());
            }

            if (runner != null)
            {
                runner.StepSimulation(dt, true);
                if (State != GameState.Playing) return;
                _nextPaceReport -= dt;
                if (_nextPaceReport <= 0f)
                {
                    ReportWebEvent(7, Mathf.RoundToInt(runner.CurrentSpeed * 100f));
                    _nextPaceReport = 5f;
                }
                _rawScoreAccum += runner.CurrentSpeed * dt * 1.4f * ActiveMultiplier;
                RunScore = Mathf.FloorToInt(_rawScoreAccum) + RunCoins * 10 * ActiveMultiplier;
                if (_speedMilestone == 0 && runner.CurrentSpeed >= 12f)
                {
                    _speedMilestone = 1;
                    uiManager?.ShowBanner("EXPRESS!");
                    audioManager?.PlayComedyVoice(UnityEngine.Random.Range(0, 3));
                }
                else if (_speedMilestone == 1 && runner.CurrentSpeed >= 17f)
                {
                    _speedMilestone = 2;
                    uiManager?.ShowBanner("SUPERFAST!");
                    audioManager?.PlayComedyVoice(UnityEngine.Random.Range(0, 3));
                }
                else if (_speedMilestone == 2 && runner.CurrentSpeed >= 22f)
                {
                    _speedMilestone = 3;
                    uiManager?.ShowBanner("RAJDHANI!");
                    audioManager?.PlayComedyVoice(UnityEngine.Random.Range(0, 3));
                }
            }
            if (guardChaser != null)
            {
                guardChaser.TickChaser(dt, true);
            }
            if (trackGenerator != null)
            {
                trackGenerator.UpdateTrack(runner);
            }
        }

        private void Update()
        {
            if (_hitStopTimer > 0f)
            {
                _hitStopTimer -= Time.unscaledDeltaTime;
                if (_hitStopTimer <= 0f && State == GameState.Playing)
                {
                    Time.timeScale = 1f;
                }
            }

            bool isPlaying = State == GameState.Playing;
            float animDt = isPlaying ? Time.deltaTime : Time.unscaledDeltaTime;

            if (runner != null)
            {
                runner.StepVisualAnimator(animDt, isPlaying);
            }
            if (!isPlaying && guardChaser != null)
            {
                guardChaser.TickChaser(Time.unscaledDeltaTime, false);
            }
            if (!isPlaying && State == GameState.Title && trackGenerator != null)
            {
                trackGenerator.UpdateMenuBackground(Time.unscaledDeltaTime);
            }

            if (audioManager != null && runner != null)
            {
                audioManager.UpdateTrackClackPitch(isPlaying ? runner.CurrentSpeed / runner.baseSpeed : 0f, isPlaying && runner.IsGrounded);
            }
        }

        private void TickPowerUpTimers(float dt)
        {
            bool prevAny = MagnetTimer > 0f || KettleTimer > 0f || SpringsTimer > 0f || MultiplierTimer > 0f;
            if (MagnetTimer > 0f) MagnetTimer = Mathf.Max(0f, MagnetTimer - dt);
            if (KettleTimer > 0f) KettleTimer = Mathf.Max(0f, KettleTimer - dt);
            if (SpringsTimer > 0f) SpringsTimer = Mathf.Max(0f, SpringsTimer - dt);
            if (MultiplierTimer > 0f) MultiplierTimer = Mathf.Max(0f, MultiplierTimer - dt);
            if (AutoShieldTimer > 0f) AutoShieldTimer = Mathf.Max(0f, AutoShieldTimer - dt);
            if (AutoCooldownTimer > 0f) AutoCooldownTimer = Mathf.Max(0f, AutoCooldownTimer - dt);

            bool nowAny = MagnetTimer > 0f || KettleTimer > 0f || SpringsTimer > 0f || MultiplierTimer > 0f;
            if (prevAny && !nowAny)
            {
                audioManager?.PlayPowerUpExpire();
            }

            if (runner != null)
            {
                runner.SetPowerUpFlags(MagnetTimer > 0f, KettleTimer > 0f, SpringsTimer > 0f, AutoShieldTimer > 0f);
            }
            vfxPool?.SetJetpackTrailActive(KettleTimer > 0f);
        }

        public bool TryActivateAutoShield()
        {
            if (State != GameState.Playing || AutoShieldTimer > 0f || AutoCooldownTimer > 0f)
                return false;

            AutoShieldTimer = flyingAutoDuration;
            AutoCooldownTimer = flyingAutoDuration + flyingAutoCooldown;
            if (runner != null)
            {
                runner.SetPowerUpFlags(MagnetTimer > 0f, KettleTimer > 0f, SpringsTimer > 0f, true);
                vfxPool?.PlayPowerUpBurst(runner.transform.position, Palette.AutoGreen);
            }
            audioManager?.PlayAutoRickshawHorn();
            uiManager?.DismissControlHint(BufferedAction.Shield);
            return true;
        }

        public void NotifyCoinCollected(Vector3 pos)
        {
            RunCoins += 1;
            ReportWebEvent(3, RunCoins);
            CoinCombo = Mathf.Min(12, CoinCombo + 1);
            _comboResetTimer = 1.4f;
            vfxPool?.PlayCoinBurst(pos);
            audioManager?.PlayCoinPickup(CoinCombo);
        }

        public void NotifyNearMiss()
        {
            if (State != GameState.Playing) return;
            _rawScoreAccum += 25f;
            uiManager?.ShowBanner("CLOSE CALL +25");
        }

        public void BoardTrainFromWeb()
        {
            audioManager?.UnlockWebAudio();
            if (!_started)
            {
                _webBoardRequested = true;
                return;
            }
            SaveData.Current.disclaimerAccepted = true;
            SaveData.Save();
            uiManager?.AcceptWebBoarding();
            StartNewRun();
        }

        public void NotifyPowerUpCollected(PowerUpType pType, Vector3 pos)
        {
            Color tint = Palette.SaffronAccent;
            switch (pType)
            {
                case PowerUpType.VoteMagnet:
                    MagnetTimer = voteMagnetDuration;
                    tint = Palette.RajdhaniRed;
                    break;
                case PowerUpType.PushpakKettle:
                    KettleTimer = pushpakKettleDuration;
                    tint = Palette.SaffronAccent;
                    break;
                case PowerUpType.JumlaSprings:
                    SpringsTimer = jumlaSpringsDuration;
                    tint = Palette.GlowCyan;
                    break;
                case PowerUpType.ExitPoll2x:
                    MultiplierTimer = exitPoll2xDuration;
                    tint = Palette.CoinGold;
                    vfxPool?.PlayConfettiBurst(pos);
                    break;
            }

            if (runner != null)
            {
                runner.SetPowerUpFlags(MagnetTimer > 0f, KettleTimer > 0f, SpringsTimer > 0f, AutoShieldTimer > 0f);
            }
            vfxPool?.PlayPowerUpBurst(pos, tint);
            audioManager?.PlayPowerUpActivate();
            audioManager?.PlayCharacterBark();
        }

        public void NotifyTrainHorn(Vector3 position)
        {
            audioManager?.PlayTrainHorn(position);
        }

        public void NotifyAutoShieldBroken(Vector3 pos)
        {
            AutoShieldTimer = 0f;
            TriggerHitStop(0.065f);
            cameraRig?.AddShake(0.65f);
            LastDeathCause = DeathCause.AutoShield;
            vfxPool?.PlayDeathReaction(DeathCause.AutoShield, pos);
            audioManager?.PlayDeathReaction(DeathCause.AutoShield);
            ReportWebEvent(5, (int)DeathCause.AutoShield);
        }

        public void NotifyStumble()
        {
            audioManager?.SetStumbleDuck();
            if (runner != null) runner.SetStumbled(true);
            guardChaser?.TriggerStumbleChase();
            TriggerHitStop(0.055f);
            cameraRig?.AddShake(0.45f);
            audioManager?.PlayStumbleBonk();
            audioManager?.PlayGuardWhistle();
        }

        public void NotifyCrash(string causeHeadline, DeathCause cause = DeathCause.FrontTrain)
        {
            LastDeathCause = cause;
            ReportWebEvent(5, (int)cause);
            DeathReactionUntil = Time.unscaledTime + 1.15f;
            TriggerHitStop(0.08f);
            cameraRig?.AddShake(cause == DeathCause.OverheadGantry ? 0.55f : cause == DeathCause.LowBarrier ? 0.7f : 0.95f);
            if (cause == DeathCause.GuardCatch) guardChaser?.CatchRunner();
            vfxPool?.SetJetpackTrailActive(false);
            if (runner != null) vfxPool?.PlayDeathReaction(cause, runner.transform.position);

            int prevBest = SaveData.Current.highScore;
            SaveData.RecordRunEnd(RunScore, RunCoins);
            IsNewHighScoreThisRun = RunScore > 0 && RunScore > prevBest;

            LastHeadline = ComedyLines.Headline(cause);

            SetState(GameState.Ended);
            audioManager?.PlayDeathReaction(cause);
            audioManager?.PlayGameOverStinger();
        }

        private void TriggerHitStop(float unscaledSeconds)
        {
            Time.timeScale = 0.05f;
            _hitStopTimer = unscaledSeconds;
        }

        private void SetState(GameState next)
        {
            State = next;
            ReportWebEvent(0, (int)next);
            StateChanged?.Invoke(next);
        }
    }
}
