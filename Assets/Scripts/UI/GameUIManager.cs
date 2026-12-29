using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using SansadSurfers.Audio;
using SansadSurfers.Core;
using SansadSurfers.Player;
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
            [NonSerialized] public int lastSecond = -1;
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
        private int _lastDisplayedScore = -1;
        private int _lastDisplayedBest = -1;
        private int _lastAutoSecond = -1;
        private int _lastAutoState = -1;
        private float _coinBumpTimer;
        private float _hintFadeTimer;
        private bool _settingsFromPause;
        private bool _updatingSliders;
        private UnityEngine.UI.Slider _masterSlider;
        private TextMeshProUGUI _masterLabel;
        private UnityEngine.UI.Button _qualityButton;
        private UnityEngine.UI.Button _shakeButton;
        private TextMeshProUGUI _qualityLabel;
        private TextMeshProUGUI _shakeLabel;
        private TextMeshProUGUI _comedyLabel;
        private TextMeshProUGUI _guideLabel;
        private OpeningControlsGuide _openingGuide;
        public OpeningControlsGuide OpeningGuide => _openingGuide;
        private TextMeshProUGUI _countdownText;
        private TextMeshProUGUI _bannerText;
        private Coroutine _bannerRoutine;
        private int _lastCountdown;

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
            CreateSettingsExtras();
            CreateGameOverlays();
            var graphics = GetComponentsInChildren<UnityEngine.UI.Graphic>(true);
            for (int i = 0; i < graphics.Length; i++)
                if (graphics[i].GetComponentInParent<UnityEngine.UI.Selectable>() == null)
                    graphics[i].raycastTarget = false;
            IsolateHudText(hudScoreText);
            IsolateHudText(hudBestText);
            IsolateHudText(hudCoinsText);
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

        private static void SetTopPosition(RectTransform rect, float y)
        {
            if (rect == null) return;
            Vector2 p = rect.anchoredPosition;
            p.y = y;
            rect.anchoredPosition = p;
        }

        private static void MoveRow(Transform card, string name, float y)
        {
            var cap = card.Find(name + "_Cap");
            var slider = card.Find(name + "_Slider");
            var button = card.Find(name + "_MuteBtn");
            if (cap != null) SetTopPosition(cap as RectTransform, y);
            if (slider != null) SetTopPosition(slider as RectTransform, y - 56f);
            if (button != null) SetTopPosition(button as RectTransform, y - 24f);
        }

        private void CreateSettingsExtras()
        {
            if (settingsMusicSlider == null || settingsMusicMuteButton == null || settingsLangToggleButton == null) return;
            Transform card = settingsMusicSlider.transform.parent;
            if (card == null || card.Find("MasterRow_Slider") != null) return;
            var rect = card as RectTransform;
            if (rect != null) rect.sizeDelta = new Vector2(rect.sizeDelta.x, 860f);
            var musicCap = card.Find("MusicRow_Cap");
            if (musicCap != null)
            {
                var cap = Instantiate(musicCap.gameObject, card);
                cap.name = "MasterRow_Cap";
                cap.GetComponent<TextMeshProUGUI>().text = "MASTER VOLUME";
            }
            _masterSlider = Instantiate(settingsMusicSlider, card);
            _masterSlider.name = "MasterRow_Slider";
            var masterButton = Instantiate(settingsMusicMuteButton, card);
            masterButton.name = "MasterRow_MuteBtn";
            _masterLabel = masterButton.GetComponentInChildren<TextMeshProUGUI>(true);
            MoveRow(card, "MasterRow", -105f);
            MoveRow(card, "MusicRow", -215f);
            MoveRow(card, "SfxRow", -325f);
            _qualityButton = Instantiate(settingsLangToggleButton, card);
            _qualityButton.name = "QualityButton";
            _shakeButton = Instantiate(settingsLangToggleButton, card);
            _shakeButton.name = "ShakeButton";
            _qualityLabel = _qualityButton.GetComponentInChildren<TextMeshProUGUI>(true);
            _shakeLabel = _shakeButton.GetComponentInChildren<TextMeshProUGUI>(true);
            PlaceSettingButton(_qualityButton, false, -465f);
            PlaceSettingButton(_shakeButton, true, -465f);
            var langCap = card.Find("LangCap");
            if (langCap != null) SetTopPosition(langCap as RectTransform, -565f);
            SetTopPosition(settingsLangToggleButton.transform as RectTransform, -559f);
            var comedyButton = Instantiate(settingsLangToggleButton, card);
            comedyButton.name = "ComedyButton";
            var guideButton = Instantiate(settingsLangToggleButton, card);
            guideButton.name = "GuideButton";
            _comedyLabel = comedyButton.GetComponentInChildren<TextMeshProUGUI>(true);
            _guideLabel = guideButton.GetComponentInChildren<TextMeshProUGUI>(true);
            PlaceSettingButton(comedyButton, false, -640f);
            PlaceSettingButton(guideButton, true, -640f);
            if (_comedyLabel != null) _comedyLabel.fontSize = 17f;
            if (_guideLabel != null) _guideLabel.fontSize = 17f;
            comedyButton.onClick.AddListener(() =>
            {
                SaveData.Current.comedyMuted = !SaveData.Current.comedyMuted;
                AudioManager.Instance?.ApplyVolumeSettings();
                SaveData.Save();
                RefreshSettingsLabels();
            });
            guideButton.onClick.AddListener(() =>
            {
                SaveData.Current.showControlsGuide = !SaveData.Current.showControlsGuide;
                SaveData.Save();
                RefreshSettingsLabels();
            });
            _masterSlider.onValueChanged.AddListener(v =>
            {
                if (_updatingSliders) return;
                SaveData.Current.masterVolume = v;
                AudioManager.Instance?.ApplyVolumeSettings();
                SaveData.Save();
                if (_masterLabel != null) _masterLabel.text = Mathf.RoundToInt(v * 100f) + "%";
            });
            masterButton.onClick.AddListener(() =>
            {
                SaveData.Current.masterVolume = SaveData.Current.masterVolume > 0f ? 0f : 1f;
                AudioManager.Instance?.ApplyVolumeSettings();
                SaveData.Save();
                RefreshSettingsLabels();
            });
            _qualityButton.onClick.AddListener(() =>
            {
                WebPerformanceSettings.SetHighQuality(!SaveData.Current.highQuality);
                RefreshSettingsLabels();
            });
            _shakeButton.onClick.AddListener(() =>
            {
                SaveData.Current.screenShake = !SaveData.Current.screenShake;
                SaveData.Save();
                RefreshSettingsLabels();
            });
            RefreshSettingsLabels();
        }

        private static void PlaceSettingButton(UnityEngine.UI.Button button, bool right, float y)
        {
            var r = button.transform as RectTransform;
            if (r == null) return;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(right ? 1f : 0f, 1f);
            r.anchoredPosition = new Vector2(right ? -48f : 48f, y);
            r.sizeDelta = new Vector2(290f, 58f);
        }

        private TextMeshProUGUI MakeOverlayText(string name, float y, float size)
        {
            if (hudPanel == null || hudPanel.transform.parent == null) return null;
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            var rect = (RectTransform)go.transform;
            rect.SetParent(hudPanel.transform.parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, y);
            rect.sizeDelta = new Vector2(620f, 130f);
            var text = go.GetComponent<TextMeshProUGUI>();
            if (hudScoreText != null) text.font = hudScoreText.font;
            text.fontSize = size;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Palette.StationYellow;
            text.outlineWidth = 0.22f;
            text.outlineColor = Palette.UIInkDark;
            text.raycastTarget = false;
            go.SetActive(false);
            return text;
        }

        private void CreateGameOverlays()
        {
            _countdownText = MakeOverlayText("Resume countdown", 0f, 92f);
            _bannerText = MakeOverlayText("Run banner", 180f, 44f);
        }

        public void ShowBanner(string message)
        {
            if (_bannerText == null) return;
            if (_bannerRoutine != null) StopCoroutine(_bannerRoutine);
            _bannerRoutine = StartCoroutine(BannerRoutine(message));
        }

        private IEnumerator BannerRoutine(string message)
        {
            _bannerText.text = message;
            _bannerText.gameObject.SetActive(true);
            yield return new WaitForSecondsRealtime(1.15f);
            _bannerText.gameObject.SetActive(false);
            _bannerRoutine = null;
        }

        public void AcceptWebBoarding()
        {
            SetGroupVisible(satirePanel, false, instant: true);
        }

        private static void IsolateHudText(TextMeshProUGUI text)
        {
            if (text != null && text.GetComponent<Canvas>() == null)
                text.gameObject.AddComponent<Canvas>();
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

            if (_countdownText != null)
            {
                if (_countdownText.gameObject.activeSelf != gm.IsResuming)
                    _countdownText.gameObject.SetActive(gm.IsResuming);
                if (gm.IsResuming)
                {
                    SetGroupVisible(pausePanel, false, instant: true);
                    if (_lastCountdown != gm.ResumeCountdown)
                    {
                        _lastCountdown = gm.ResumeCountdown;
                        _countdownText.text = gm.ResumeCountdown.ToString();
                    }
                }
                else _lastCountdown = 0;
            }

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
                else if (gm.State == GameState.Ended && !gm.IsDeathAnimating)
                {
                    UnlockAudioAndClick();
                    gm.StartNewRun();
                }
            }
#endif
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (state != GameState.Playing) _openingGuide?.Hide();
            StartCoroutine(TransitionStateRoutine(state));
        }

        private IEnumerator TransitionStateRoutine(GameState state)
        {
            if (state == GameState.Ended && GameManager.Instance != null && GameManager.Instance.IsDeathAnimating)
            {
                SetGroupVisible(hudPanel, false, instant: true);
                yield return new WaitForSecondsRealtime(1.15f);
                if (GameManager.Instance == null || GameManager.Instance.State != state) yield break;
            }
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
                _hintFadeTimer = 0f;
                _lastDisplayedCoins = -1;
                _lastDisplayedScore = -1;
                _lastDisplayedBest = -1;
            }

            RefreshAll();
        }

        public void ShowOpeningGuide()
        {
            var save = SaveData.Current;
            if (save.hasSeenControlsGuide && !save.showControlsGuide) return;
            if (hudPanel == null) return;
            if (_openingGuide == null)
            {
                _openingGuide = gameObject.AddComponent<OpeningControlsGuide>();
                _openingGuide.Initialize(hudPanel.transform, hudScoreText != null ? hudScoreText.font : null,
                    GameManager.Instance != null ? GameManager.Instance.runnerInput : null);
            }
            _openingGuide.Show(OpeningControlsGuide.IsTouchDevice());
            save.hasSeenControlsGuide = true;
            save.showControlsGuide = false;
            SaveData.Save();
        }

        public void DismissControlHint(BufferedAction action) => _openingGuide?.Dismiss(action);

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
            if (hudMuteLabel != null) hudMuteLabel.text = anyMuted ? "OFF" : "ON";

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
            if (hudScoreText != null && gm.RunScore != _lastDisplayedScore)
            {
                _lastDisplayedScore = gm.RunScore;
                hudScoreText.text = $"{gm.RunScore:D6}";
            }
            int best = Mathf.Max(SaveData.Current.highScore, gm.RunScore);
            if (hudBestText != null && best != _lastDisplayedBest)
            {
                _lastDisplayedBest = best;
                hudBestText.text = $"BEST {best:N0}";
            }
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
                else if (hudCoinsText.transform.localScale != Vector3.one)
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
                int autoState = gm.AutoShieldTimer > 0f ? 1 : gm.AutoCooldownTimer > 0f ? 2 : 0;
                int autoSecond = Mathf.CeilToInt(autoState == 1 ? gm.AutoShieldTimer : gm.AutoCooldownTimer);
                bool updateLabel = autoState != _lastAutoState || autoSecond != _lastAutoSecond;
                _lastAutoState = autoState;
                _lastAutoSecond = autoSecond;
                if (gm.AutoShieldTimer > 0f)
                {
                    hudAutoFillRing.fillAmount = Mathf.Clamp01(gm.AutoShieldTimer / gm.flyingAutoDuration);
                    hudAutoFillRing.color = Palette.AutoGreen;
                    if (updateLabel) hudAutoLabel.text = $"SHIELD\n{autoSecond}s";
                    hudAutoButton.interactable = false;
                }
                else if (gm.AutoCooldownTimer > 0f)
                {
                    hudAutoFillRing.fillAmount = Mathf.Clamp01(1f - gm.AutoCooldownTimer / (gm.flyingAutoDuration + gm.flyingAutoCooldown));
                    hudAutoFillRing.color = Palette.GalvanizedSteel;
                    if (updateLabel) hudAutoLabel.text = $"WAIT\n{autoSecond}s";
                    hudAutoButton.interactable = false;
                }
                else
                {
                    hudAutoFillRing.fillAmount = 1f;
                    hudAutoFillRing.color = Palette.MarigoldGold;
                    if (updateLabel) hudAutoLabel.text = "AUTO\n[SPACE]";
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
            if (w.timerText != null)
            {
                int seconds = Mathf.CeilToInt(timer);
                if (seconds != w.lastSecond)
                {
                    w.lastSecond = seconds;
                    w.timerText.text = $"{seconds}s";
                }
            }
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
            if (_masterSlider != null) _masterSlider.value = save.masterVolume;
            if (_masterLabel != null) _masterLabel.text = save.masterVolume <= 0f ? "MUTED" : Mathf.RoundToInt(save.masterVolume * 100f) + "%";
            if (_qualityLabel != null) _qualityLabel.text = save.highQuality ? "QUALITY: HIGH" : "QUALITY: LOW";
            if (_shakeLabel != null) _shakeLabel.text = save.screenShake ? "SHAKE: ON" : "SHAKE: OFF";
            if (_comedyLabel != null) _comedyLabel.text = save.comedyMuted ? "COMEDY VOICES / SFX: OFF" : "COMEDY VOICES / SFX: ON";
            if (_guideLabel != null) _guideLabel.text = save.showControlsGuide ? "GUIDE NEXT RUN: ON" : "GUIDE NEXT RUN: OFF";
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
