using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using SansadSurfers.Audio;
using SansadSurfers.Core;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SansadSurfers.UI
{
    public class GameUIManager : MonoBehaviour
    {
        [Serializable]
        public class PowerUpWidget
        {
            public GameObject root;
            public UnityEngine.UI.Image fillRing;
            public TextMeshProUGUI timerText;
        }

        [Header("Top-Level Screen Panels")]
        public CanvasGroup titlePanel;
        public CanvasGroup hudPanel;
        public CanvasGroup pausePanel;
        public CanvasGroup gameOverPanel;
        public CanvasGroup charactersPanel;
        public CanvasGroup settingsPanel;
        public CanvasGroup satirePanel;
        public CanvasGroup fadeOverlay;

        [Header("Title Elements")]
        public TextMeshProUGUI titleCoinsText;
        public TextMeshProUGUI titleBestText;
        public TextMeshProUGUI titleSelectedNetaText;
        public TextMeshProUGUI titlePromptText;
        public UnityEngine.UI.Button titlePlayButton;
        public UnityEngine.UI.Button titleCharsButton;
        public UnityEngine.UI.Button titleSettingsButton;
        public UnityEngine.UI.Button titleSatireButton;
        public UnityEngine.UI.Button titleAudioToggleButton;
        public TextMeshProUGUI titleAudioToggleLabel;

        [Header("HUD Elements")]
        public TextMeshProUGUI hudScoreText;
        public TextMeshProUGUI hudBestText;
        public TextMeshProUGUI hudCoinsText;
        public GameObject hudMultiplierBadge;
        public TextMeshProUGUI hudGuardWarningBadge;
        public TextMeshProUGUI hudControlsHintText;
        public UnityEngine.UI.Button hudPauseButton;
        public UnityEngine.UI.Button hudMuteButton;
        public TextMeshProUGUI hudMuteLabel;
        public UnityEngine.UI.Button hudAutoButton;
        public UnityEngine.UI.Image hudAutoFillRing;
        public TextMeshProUGUI hudAutoLabel;
        public PowerUpWidget magnetWidget;
        public PowerUpWidget kettleWidget;
        public PowerUpWidget springsWidget;
        public PowerUpWidget multiplierWidget;

        [Header("Character Select Carousel")]
        public TextMeshProUGUI charBankCoinsText;
        public TextMeshProUGUI charNameText;
        public TextMeshProUGUI charCostBadgeText;
        public TextMeshProUGUI charBioText;
        public TextMeshProUGUI charStatusMsgText;
        public UnityEngine.UI.Button charPrevButton;
        public UnityEngine.UI.Button charNextButton;
        public UnityEngine.UI.Button charActionButton;
        public TextMeshProUGUI charActionLabel;
        public UnityEngine.UI.Button charBackButton;

        [Header("Pause Panel")]
        public UnityEngine.UI.Button pauseResumeButton;
        public UnityEngine.UI.Button pauseSettingsButton;
        public UnityEngine.UI.Button pauseRestartButton;
        public UnityEngine.UI.Button pauseMenuButton;

        [Header("Settings Panel")]
        public UnityEngine.UI.Slider settingsMusicSlider;
        public UnityEngine.UI.Slider settingsSfxSlider;
        public UnityEngine.UI.Button settingsMusicMuteButton;
        public TextMeshProUGUI settingsMusicMuteLabel;
        public UnityEngine.UI.Button settingsSfxMuteButton;
        public TextMeshProUGUI settingsSfxMuteLabel;
        public UnityEngine.UI.Button settingsLangToggleButton;
        public TextMeshProUGUI settingsLangLabel;
        public UnityEngine.UI.Button settingsBackButton;

        [Header("Satire Notice Modal")]
        public TextMeshProUGUI satireHeaderText;
        public TextMeshProUGUI satireBodyText;
        public TextMeshProUGUI satireAcceptLabel;
        public TextMeshProUGUI satireLangToggleLabel;
        public UnityEngine.UI.Button satireLangToggleButton;
        public UnityEngine.UI.Button satireAcceptButton;

        [Header("Game Over — The Daily Jumla")]
        public TextMeshProUGUI gameOverHeadlineText;
        public TextMeshProUGUI gameOverScoreText;
        public TextMeshProUGUI gameOverBestText;
        public TextMeshProUGUI gameOverCoinsText;
        public GameObject gameOverNewRecordBadge;
        public UnityEngine.UI.Button gameOverRetryButton;
        public UnityEngine.UI.Button gameOverCharsButton;
        public UnityEngine.UI.Button gameOverMenuButton;

        private int _browseCharIndex;
        private int _lastDisplayedCoins = -1;
        private float _coinBumpTimer;
        private float _hintFadeTimer;
        private bool _settingsFromPause;
        private bool _updatingSliders;

        private const string SatireTitleEn = "PUBLIC SATIRE & PARODY NOTICE";
        private const string SatireBodyEn =
            "<b>Sansad Surfers: Rail Se Sansad</b> is a 100% fictional work of political satire, caricature humor, and comedy created purely for entertainment.\n\n" +
            "• Zero real politicians' names, party symbols, slogans, or cloned voices appear in this game.\n" +
            "• All runners (<i>Mitra Runner, Padyatra Pal, Mega Seth, Muffler Uncle, Chai Bhaiya</i>), chaser <i>Hawaldar Whistle</i>, and <i>The Daily Jumla</i> headlines are fictional cartoon parodies.";

        private const string SatireAcceptEn = "I UNDERSTAND — BOARD TRAIN!";

        private const string SatireTitleHi = "जनहित व्यंग्य एवं हास्य सूचना";
        private const string SatireBodyHi =
            "<b>संसद सर्फर्स: रेल से संसद</b> पूर्णतः काल्पनिक राजनीतिक व्यंग्य, कार्टून हास्य और मनोरंजन के लिए बनाया गया खेल है।\n\n" +
            "• इसमें किसी भी वास्तविक नेता का नाम, चुनाव चिन्ह, नारा या असली आवाज शामिल नहीं है।\n" +
            "• सभी पात्र (मित्र रनर, पदयात्रा पाल, मेगा सेठ, मफलर अंकल, चाय भैया) तथा 'द डेली जुमला' की सुर्खियां मात्र हंसी-मजाक की कल्पना हैं।";

        private const string SatireAcceptHi = "समझ गया — ट्रेन पकड़ें!";

        private void Start()
        {
            WireButtonListeners();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.StateChanged += HandleGameStateChanged;
            }

            _browseCharIndex = Mathf.Clamp(SaveData.Current.selectedCharacter, 0, CharacterSpec.Roster.Length - 1);
            ApplyGameStateImmediate(GameManager.Instance != null ? GameManager.Instance.State : GameState.Title);

            if (!SaveData.Current.disclaimerAccepted)
            {
                OpenSatireNotice();
            }
            else
            {
                SetGroupVisible(satirePanel, false, instant: true);
            }
            SetGroupVisible(fadeOverlay, false, instant: true);
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.StateChanged -= HandleGameStateChanged;
            }
        }

        private void WireButtonListeners()
        {
            BindBtn(titlePlayButton, () =>
            {
                UnlockAudioAndClick();
                GameManager.Instance?.StartNewRun();
            });
            BindBtn(titleCharsButton, () => { UnlockAudioAndClick(); OpenCharacters(); });
            BindBtn(titleSettingsButton, () => { UnlockAudioAndClick(); OpenSettings(fromPause: false); });
            BindBtn(titleSatireButton, () => { UnlockAudioAndClick(); OpenSatireNotice(); });
            BindBtn(titleAudioToggleButton, ToggleGlobalAudio);

            BindBtn(hudPauseButton, () => { PlayClick(); GameManager.Instance?.TogglePause(); });
            BindBtn(hudMuteButton, ToggleGlobalAudio);
            BindBtn(hudAutoButton, () =>
            {
                UnlockAudioAndClick();
                GameManager.Instance?.TryActivateAutoShield();
            });

            BindBtn(charPrevButton, () => { PlayClick(); StepCharacter(-1); });
            BindBtn(charNextButton, () => { PlayClick(); StepCharacter(1); });
            BindBtn(charActionButton, HandleCharacterAction);
            BindBtn(charBackButton, () => { PlayClick(); CloseSubPanels(); });

            BindBtn(pauseResumeButton, () => { PlayClick(); GameManager.Instance?.TogglePause(); });
            BindBtn(pauseSettingsButton, () => { PlayClick(); OpenSettings(fromPause: true); });
            BindBtn(pauseRestartButton, () => { PlayClick(); GameManager.Instance?.StartNewRun(); });
            BindBtn(pauseMenuButton, () =>
            {
                PlayClick();
                GameManager.Instance?.ResetToTitleState();
            });

            if (settingsMusicSlider != null)
            {
                settingsMusicSlider.onValueChanged.AddListener(v =>
                {
                    if (_updatingSliders) return;
                    SaveData.Current.musicVolume = v;
                    if (v > 0.01f) SaveData.Current.musicMuted = false;
                    AudioManager.Instance?.ApplyVolumeSettings();
                    SaveData.Save();
                    RefreshSettingsLabels();
                });
            }
            if (settingsSfxSlider != null)
            {
                settingsSfxSlider.onValueChanged.AddListener(v =>
                {
                    if (_updatingSliders) return;
                    SaveData.Current.sfxVolume = v;
                    if (v > 0.01f) SaveData.Current.sfxMuted = false;
                    AudioManager.Instance?.ApplyVolumeSettings();
                    SaveData.Save();
                    RefreshSettingsLabels();
                });
            }
            BindBtn(settingsMusicMuteButton, () =>
            {
                SaveData.Current.musicMuted = !SaveData.Current.musicMuted;
                AudioManager.Instance?.ApplyVolumeSettings();
                SaveData.Save();
                PlayClick();
                RefreshSettingsLabels();
            });
            BindBtn(settingsSfxMuteButton, () =>
            {
                SaveData.Current.sfxMuted = !SaveData.Current.sfxMuted;
                AudioManager.Instance?.ApplyVolumeSettings();
                SaveData.Save();
                PlayClick();
                RefreshSettingsLabels();
            });
            BindBtn(settingsLangToggleButton, () =>
            {
                SaveData.Current.hindiMode = !SaveData.Current.hindiMode;
                SaveData.Save();
                PlayClick();
                RefreshSatireText();
                RefreshSettingsLabels();
            });
            BindBtn(settingsBackButton, () =>
            {
                PlayClick();
                SetGroupVisible(settingsPanel, false);
                if (_settingsFromPause && GameManager.Instance != null && GameManager.Instance.State == GameState.Paused)
                {
                    SetGroupVisible(pausePanel, true);
                }
                else
                {
                    SetGroupVisible(titlePanel, true);
                }
            });

            BindBtn(satireLangToggleButton, () =>
            {
                SaveData.Current.hindiMode = !SaveData.Current.hindiMode;
                SaveData.Save();
                PlayClick();
                RefreshSatireText();
                RefreshSettingsLabels();
            });
            BindBtn(satireAcceptButton, () =>
            {
                SaveData.Current.disclaimerAccepted = true;
                SaveData.Save();
                UnlockAudioAndClick();
                SetGroupVisible(satirePanel, false);
                RefreshAll();
            });

            BindBtn(gameOverRetryButton, () => { UnlockAudioAndClick(); GameManager.Instance?.StartNewRun(); });
            BindBtn(gameOverCharsButton, () =>
            {
                PlayClick();
                GameManager.Instance?.ResetToTitleState();
                OpenCharacters();
            });
            BindBtn(gameOverMenuButton, () => { PlayClick(); GameManager.Instance?.ResetToTitleState(); });
        }

        private static void BindBtn(UnityEngine.UI.Button btn, Action callback)
        {
            if (btn != null && callback != null) btn.onClick.AddListener(() => callback());
        }

        private static void UnlockAudioAndClick()
        {
            AudioManager.Instance?.UnlockWebAudio();
            AudioManager.Instance?.PlayUiClick();
        }

        private static void PlayClick()
        {
            AudioManager.Instance?.UnlockWebAudio();
            AudioManager.Instance?.PlayUiClick();
        }

        private void ToggleGlobalAudio()
        {
            bool nowMuted = !(SaveData.Current.musicMuted && SaveData.Current.sfxMuted);
            SaveData.Current.musicMuted = nowMuted;
            SaveData.Current.sfxMuted = nowMuted;
            AudioManager.Instance?.UnlockWebAudio();
            AudioManager.Instance?.ApplyVolumeSettings();
            SaveData.Save();
            if (!nowMuted) PlayClick();
            RefreshAll();
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            if (gm.State == GameState.Title && titlePromptText != null)
            {
                float alpha = 0.55f + 0.45f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.8f));
                Color c = titlePromptText.color;
                c.a = alpha;
                titlePromptText.color = c;
            }

            if (gm.State == GameState.Playing)
            {
                UpdateLiveHud(gm);
            }

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
            {
                if (IsGroupOpen(satirePanel))
                {
                    satireAcceptButton?.onClick.Invoke();
                }
                else if (gm.State == GameState.Title && !IsGroupOpen(charactersPanel) && !IsGroupOpen(settingsPanel))
                {
                    UnlockAudioAndClick();
                    gm.StartNewRun();
                }
                else if (gm.State == GameState.Ended)
                {
                    UnlockAudioAndClick();
                    gm.StartNewRun();
                }
            }
#endif
        }

        private void HandleGameStateChanged(GameState state)
        {
            StartCoroutine(TransitionStateRoutine(state));
        }

        private IEnumerator TransitionStateRoutine(GameState state)
        {
            if (fadeOverlay != null)
            {
                fadeOverlay.gameObject.SetActive(true);
                yield return Ease.Tween(0.14f, v => fadeOverlay.alpha = v * 0.55f, unscaled: true);
            }

            ApplyGameStateImmediate(state);

            if (fadeOverlay != null)
            {
                yield return Ease.Tween(0.16f, v => fadeOverlay.alpha = (1f - v) * 0.55f, unscaled: true);
                fadeOverlay.gameObject.SetActive(false);
            }
        }

        private void ApplyGameStateImmediate(GameState state)
        {
            if (GameManager.Instance != null && GameManager.Instance.cameraRig != null && state != GameState.Title)
            {
                GameManager.Instance.cameraRig.IsShowcaseMode = false;
            }

            SetGroupVisible(titlePanel, state == GameState.Title, instant: true);
            SetGroupVisible(hudPanel, state == GameState.Playing, instant: true);
            SetGroupVisible(pausePanel, state == GameState.Paused, instant: true);
            SetGroupVisible(gameOverPanel, state == GameState.Ended, instant: true);
            SetGroupVisible(charactersPanel, false, instant: true);
            SetGroupVisible(settingsPanel, false, instant: true);

            if (state == GameState.Playing)
            {
                _hintFadeTimer = 4.5f;
                _lastDisplayedCoins = -1;
            }

            RefreshAll();
        }

        public void RefreshAll()
        {
            var save = SaveData.Current;
            bool anyMuted = save.musicMuted && save.sfxMuted;
            string muteTxt = anyMuted ? "AUDIO: OFF" : "AUDIO: ON";

            if (titleCoinsText != null) titleCoinsText.text = $"KURSI COINS: {save.totalCoins:N0}";
            if (titleBestText != null) titleBestText.text = $"BEST SCORE: {save.highScore:N0}";
            if (titleSelectedNetaText != null)
            {
                var spec = CharacterSpec.Get((CharacterId)save.selectedCharacter);
                titleSelectedNetaText.text = $"SELECTED: {spec.displayName.ToUpperInvariant()}";
            }
            if (titleAudioToggleLabel != null) titleAudioToggleLabel.text = muteTxt;
            if (hudMuteLabel != null) hudMuteLabel.text = anyMuted ? "MUTE" : "SFX";

            RefreshCharacterCard();
            RefreshSettingsLabels();
            RefreshSatireText();

            var gm = GameManager.Instance;
            if (gm != null && gm.State == GameState.Ended)
            {
                if (gameOverHeadlineText != null) gameOverHeadlineText.text = string.IsNullOrEmpty(gm.LastHeadline) ? "BREAKING NEWS: Express Run Ended!" : gm.LastHeadline;
                if (gameOverScoreText != null) gameOverScoreText.text = $"{gm.RunScore:N0}";
                if (gameOverBestText != null) gameOverBestText.text = $"{save.highScore:N0}";
                if (gameOverCoinsText != null) gameOverCoinsText.text = $"+{gm.RunCoins:N0} COINS";
                if (gameOverNewRecordBadge != null) gameOverNewRecordBadge.SetActive(gm.IsNewHighScoreThisRun);
            }
            else if (gm != null && gm.State == GameState.Playing)
            {
                UpdateLiveHud(gm);
            }
        }

        private void UpdateLiveHud(GameManager gm)
        {
            if (hudScoreText != null) hudScoreText.text = $"{gm.RunScore:D6}";
            if (hudBestText != null) hudBestText.text = $"BEST {Mathf.Max(SaveData.Current.highScore, gm.RunScore):N0}";
            if (hudCoinsText != null)
            {
                if (gm.RunCoins != _lastDisplayedCoins)
                {
                    _lastDisplayedCoins = gm.RunCoins;
                    hudCoinsText.text = $"{gm.RunCoins:N0}";
                    _coinBumpTimer = 0.14f;
                }
                if (_coinBumpTimer > 0f)
                {
                    _coinBumpTimer -= Time.unscaledDeltaTime;
                    float s = 1f + 0.22f * Mathf.Clamp01(_coinBumpTimer / 0.14f);
                    hudCoinsText.transform.localScale = new Vector3(s, s, 1f);
                }
                else
                {
                    hudCoinsText.transform.localScale = Vector3.one;
                }
            }

            if (hudMultiplierBadge != null) hudMultiplierBadge.SetActive(gm.ActiveMultiplier > 1);

            if (hudGuardWarningBadge != null)
            {
                bool close = gm.guardChaser != null && gm.guardChaser.IsClose;
                hudGuardWarningBadge.gameObject.SetActive(close);
                if (close)
                {
                    float a = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 11f);
                    Color wc = hudGuardWarningBadge.color;
                    wc.a = a;
                    hudGuardWarningBadge.color = wc;
                }
            }

            if (hudControlsHintText != null)
            {
                if (_hintFadeTimer > 0f)
                {
                    _hintFadeTimer -= Time.deltaTime;
                    hudControlsHintText.gameObject.SetActive(true);
                    Color hc = hudControlsHintText.color;
                    hc.a = Mathf.Clamp01(_hintFadeTimer);
                    hudControlsHintText.color = hc;
                }
                else
                {
                    hudControlsHintText.gameObject.SetActive(false);
                }
            }

            UpdatePowerUpWidget(magnetWidget, gm.MagnetTimer, gm.voteMagnetDuration);
            UpdatePowerUpWidget(kettleWidget, gm.KettleTimer, gm.pushpakKettleDuration);
            UpdatePowerUpWidget(springsWidget, gm.SpringsTimer, gm.jumlaSpringsDuration);
            UpdatePowerUpWidget(multiplierWidget, gm.MultiplierTimer, gm.exitPoll2xDuration);

            // Flying Auto-Rickshaw Shield Radial
            if (hudAutoButton != null && hudAutoFillRing != null && hudAutoLabel != null)
            {
                if (gm.AutoShieldTimer > 0f)
                {
                    hudAutoFillRing.fillAmount = Mathf.Clamp01(gm.AutoShieldTimer / gm.flyingAutoDuration);
                    hudAutoFillRing.color = Palette.AutoGreen;
                    hudAutoLabel.text = $"SHIELD\n{gm.AutoShieldTimer:F0}s";
                    hudAutoButton.interactable = false;
                }
                else if (gm.AutoCooldownTimer > 0f)
                {
                    hudAutoFillRing.fillAmount = Mathf.Clamp01(1f - gm.AutoCooldownTimer / (gm.flyingAutoDuration + gm.flyingAutoCooldown));
                    hudAutoFillRing.color = Palette.GalvanizedSteel;
                    hudAutoLabel.text = $"WAIT\n{gm.AutoCooldownTimer:F0}s";
                    hudAutoButton.interactable = false;
                }
                else
                {
                    hudAutoFillRing.fillAmount = 1f;
                    hudAutoFillRing.color = Palette.MarigoldGold;
                    hudAutoLabel.text = "AUTO\n[SPACE]";
                    hudAutoButton.interactable = true;
                }
            }
        }

        private static void UpdatePowerUpWidget(PowerUpWidget w, float timer, float maxDuration)
        {
            if (w == null || w.root == null) return;
            bool active = timer > 0f;
            if (w.root.activeSelf != active) w.root.SetActive(active);
            if (!active) return;

            if (w.fillRing != null) w.fillRing.fillAmount = Mathf.Clamp01(timer / Mathf.Max(0.1f, maxDuration));
            if (w.timerText != null) w.timerText.text = $"{Mathf.CeilToInt(timer)}s";
        }

        public void OpenCharacters()
        {
            _browseCharIndex = Mathf.Clamp(SaveData.Current.selectedCharacter, 0, CharacterSpec.Roster.Length - 1);
            SetGroupVisible(titlePanel, false);
            SetGroupVisible(gameOverPanel, false);
            SetGroupVisible(charactersPanel, true);
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SpawnSelectedCharacter((CharacterId)_browseCharIndex);
                if (GameManager.Instance.cameraRig != null) GameManager.Instance.cameraRig.IsShowcaseMode = true;
            }
            if (charStatusMsgText != null) charStatusMsgText.text = string.Empty;
            RefreshCharacterCard();
        }

        public void CloseSubPanels()
        {
            SetGroupVisible(charactersPanel, false);
            SetGroupVisible(settingsPanel, false);
            SetGroupVisible(satirePanel, false);
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SpawnSelectedCharacter((CharacterId)SaveData.Current.selectedCharacter);
                if (GameManager.Instance.cameraRig != null) GameManager.Instance.cameraRig.IsShowcaseMode = false;
            }
            SetGroupVisible(titlePanel, GameManager.Instance == null || GameManager.Instance.State == GameState.Title);
            RefreshAll();
        }

        public void OpenSettings(bool fromPause = false)
        {
            _settingsFromPause = fromPause;
            SetGroupVisible(titlePanel, false);
            SetGroupVisible(pausePanel, false);
            SetGroupVisible(settingsPanel, true);
            RefreshSettingsLabels();
        }

        public void OpenSatireNotice()
        {
            RefreshSatireText();
            SetGroupVisible(satirePanel, true);
        }

        public void StepCharacter(int delta)
        {
            int count = CharacterSpec.Roster.Length;
            _browseCharIndex = (_browseCharIndex + delta + count) % count;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SpawnSelectedCharacter((CharacterId)_browseCharIndex);
            }
            if (charStatusMsgText != null) charStatusMsgText.text = string.Empty;
            RefreshCharacterCard();
        }

        private void HandleCharacterAction()
        {
            var id = (CharacterId)_browseCharIndex;
            bool ok = SaveData.TryUnlockOrSelect(id, out string msg);
            if (ok)
            {
                AudioManager.Instance?.PlayPowerUpActivate();
                AudioManager.Instance?.PlayCharacterBark();
            }
            else
            {
                AudioManager.Instance?.PlayUiClick();
            }
            if (charStatusMsgText != null)
            {
                charStatusMsgText.text = msg;
                charStatusMsgText.color = ok ? Palette.AutoGreen : Palette.RajdhaniRed;
            }
            RefreshAll();
        }

        private void RefreshCharacterCard()
        {
            var spec = CharacterSpec.Get((CharacterId)_browseCharIndex);
            bool unlocked = SaveData.IsUnlocked(spec.id);
            bool selected = SaveData.Current.selectedCharacter == (int)spec.id;

            if (charBankCoinsText != null) charBankCoinsText.text = $"BANK: {SaveData.Current.totalCoins:N0} COINS";
            if (charNameText != null) charNameText.text = spec.displayName.ToUpperInvariant();
            if (charBioText != null) charBioText.text = spec.bio;
            if (charCostBadgeText != null)
            {
                charCostBadgeText.text = unlocked ? (selected ? "EQUIPPED" : "UNLOCKED") : $"UNLOCK: {spec.unlockCost} COINS";
                charCostBadgeText.color = unlocked ? Palette.AutoGreen : Palette.SaffronAccent;
            }
            if (charActionLabel != null)
            {
                if (selected) charActionLabel.text = "ACTIVE RUNNER";
                else if (unlocked) charActionLabel.text = "SELECT RUNNER";
                else charActionLabel.text = $"UNLOCK ({spec.unlockCost} COINS)";
            }
            if (charActionButton != null)
            {
                charActionButton.interactable = !selected;
            }
        }

        private void RefreshSettingsLabels()
        {
            var save = SaveData.Current;
            _updatingSliders = true;
            if (settingsMusicSlider != null) settingsMusicSlider.value = save.musicVolume;
            if (settingsSfxSlider != null) settingsSfxSlider.value = save.sfxVolume;
            _updatingSliders = false;

            if (settingsMusicMuteLabel != null) settingsMusicMuteLabel.text = save.musicMuted ? "MUTED" : $"{Mathf.RoundToInt(save.musicVolume * 100f)}%";
            if (settingsSfxMuteLabel != null) settingsSfxMuteLabel.text = save.sfxMuted ? "MUTED" : $"{Mathf.RoundToInt(save.sfxVolume * 100f)}%";
            if (settingsLangLabel != null) settingsLangLabel.text = save.hindiMode ? "HINDI (हिंदी)" : "ENGLISH";
        }

        private void RefreshSatireText()
        {
            bool hi = SaveData.Current.hindiMode;
            if (satireHeaderText != null) satireHeaderText.text = hi ? SatireTitleHi : SatireTitleEn;
            if (satireBodyText != null) satireBodyText.text = hi ? SatireBodyHi : SatireBodyEn;
            if (satireAcceptLabel != null) satireAcceptLabel.text = hi ? SatireAcceptHi : SatireAcceptEn;
            if (satireLangToggleLabel != null) satireLangToggleLabel.text = hi ? "SWITCH TO EN" : "हिंदी / HI";
        }

        private static bool IsGroupOpen(CanvasGroup cg)
        {
            return cg != null && cg.gameObject.activeSelf && cg.alpha > 0.1f;
        }

        private static void SetGroupVisible(CanvasGroup cg, bool visible, bool instant = false)
        {
            if (cg == null) return;
            cg.gameObject.SetActive(visible);
            cg.alpha = visible ? 1f : 0f;
            cg.interactable = visible;
            cg.blocksRaycasts = visible;
        }
    }
}
