using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using SansadSurfers.Core;
using SansadSurfers.UI;

namespace SansadSurfers.EditorTools
{
    public static class SansadUISetup
    {
        private static Sprite _panelSprite;
        private static Sprite _borderSprite;
        private static Sprite _circleSprite;
        private static Sprite _ringSprite;
        private static TMP_FontAsset _defaultFont;

        [MenuItem("Tools/Sansad Surfers/Build Game UI Canvas")]
        public static string BuildUI()
        {
            ConfigureSprites();
            _defaultFont = TMP_Settings.defaultFontAsset;
            if (_defaultFont == null)
            {
                _defaultFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            }

            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
            var uiRoot = GameObject.Find("UIRoot");
            if (uiRoot == null) uiRoot = new GameObject("UIRoot");

            for (int i = uiRoot.transform.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(uiRoot.transform.GetChild(i).gameObject);
            }

            var mgr = uiRoot.GetComponent<GameUIManager>();
            if (mgr == null) mgr = uiRoot.AddComponent<GameUIManager>();

            var gm = UnityEngine.Object.FindFirstObjectByType<GameManager>();
            if (gm != null)
            {
                gm.uiManager = mgr;
                EditorUtility.SetDirty(gm);
            }

            // Main Canvas
            var canvasGo = new GameObject("MainCanvas");
            canvasGo.transform.SetParent(uiRoot.transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();
            Transform root = canvasGo.transform;

            BuildTitlePanel(root, mgr);
            BuildHudPanel(root, mgr);
            BuildCharactersPanel(root, mgr);
            BuildPausePanel(root, mgr);
            BuildSettingsPanel(root, mgr);
            BuildGameOverPanel(root, mgr);
            BuildSatirePanel(root, mgr);
            BuildFadeOverlay(root, mgr);

            PlayerSettings.WebGL.template = "PROJECT:SansadRail";

            EditorUtility.SetDirty(mgr);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return "SansadUISetup.BuildUI complete: All 7 UI screens + WebGL SansadRail template wired.";
        }

        private static void ConfigureSprites()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            _panelSprite = ImportSprite("Assets/Sprites/UI/ui_panel_9slice.png", true);
            _borderSprite = ImportSprite("Assets/Sprites/UI/ui_border_9slice.png", true);
            _circleSprite = ImportSprite("Assets/Sprites/UI/ui_circle.png", false);
            _ringSprite = ImportSprite("Assets/Sprites/UI/ui_ring.png", false);
        }

        private static Sprite ImportSprite(string path, bool nineSlice)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                bool dirty = false;
                if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; dirty = true; }
                if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; dirty = true; }
                if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
                if (nineSlice && imp.spriteBorder != new Vector4(28, 28, 28, 28))
                {
                    imp.spriteBorder = new Vector4(28, 28, 28, 28);
                    dirty = true;
                }
                if (dirty) imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void BuildTitlePanel(Transform root, GameUIManager mgr)
        {
            var panel = CreateFullGroup(root, "TitlePanel");
            mgr.titlePanel = panel;
            Transform pt = panel.transform;

            // Unified Indian Railways Indigo (#112A4E) + Gold Border top status pills with safe margin above Station Board
            mgr.titleSatireButton = CreateButton(pt, "SatireNoticeBtn", "SATIRE NOTICE", Palette.RailIndigo, Palette.UIPanelCream, 19, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -26f), new Vector2(226f, 52f), out _, Palette.MarigoldGold);

            var bestCard = CreateComicBox(pt, "TitleBestPill", Palette.RailIndigo, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(274f, -26f), new Vector2(252f, 52f), raycast: false, borderColor: Palette.MarigoldGold);
            mgr.titleBestText = CreateTmp(bestCard.transform, "BestTxt", "BEST SCORE: 0", 20, Palette.CoinGold, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(mgr.titleBestText.rectTransform, 10, 4, 10, 4);

            var coinsCard = CreateComicBox(pt, "TitleCoinsPill", Palette.RailIndigo, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-228f, -26f), new Vector2(256f, 52f), raycast: false, borderColor: Palette.MarigoldGold);
            mgr.titleCoinsText = CreateTmp(coinsCard.transform, "CoinsTxt", "KURSI COINS: 0", 20, Palette.CoinGold, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(mgr.titleCoinsText.rectTransform, 10, 4, 10, 4);

            mgr.titleAudioToggleButton = CreateButton(pt, "TitleAudioBtn", "AUDIO: ON", Palette.RailIndigo, Palette.UIPanelCream, 19, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-32f, -26f), new Vector2(182f, 52f), out mgr.titleAudioToggleLabel, Palette.MarigoldGold);

            // High-Contrast Header Plaque: Dark Indigo Scrim + Thick Title Silhouette + Gold Rail Subtitle Pill
            var logoPlaque = CreateComicBox(pt, "HeroLogoGroup", new Color(Palette.RailIndigo.r, Palette.RailIndigo.g, Palette.RailIndigo.b, 0.88f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(780f, 158f), raycast: false, borderColor: Palette.MarigoldGold);
            var mainTitle = CreateTmp(logoPlaque.transform, "GameTitle", "SANSAD SURFERS", 72, Palette.CoinGold, FontStyles.Bold, TextAlignmentOptions.Center);
            mainTitle.outlineWidth = 0.28f;
            mainTitle.outlineColor = Palette.UIInkDark;
            AnchorBox(mainTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(750f, 88f));

            var subPill = CreateComicBox(logoPlaque.transform, "SubtitleBadge", Palette.RailIndigo, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -104f), new Vector2(468f, 40f), raycast: false, borderColor: Palette.SaffronAccent);
            var subTxt = CreateTmp(subPill.transform, "SubtitleTxt", "RAIL SE SANSAD  •  KURSI RUN", 20, Palette.UIPanelCream, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(subTxt.rectTransform, 8, 2, 8, 2);

            // Sleek Selected Neta badge integrated cleanly directly above bottom action bar (never covers hero feet)
            var netaPill = CreateComicBox(pt, "SelectedNetaPill", Palette.RailIndigo, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 146f), new Vector2(340f, 38f), raycast: false, borderColor: Palette.MarigoldGold);
            mgr.titleSelectedNetaText = CreateTmp(netaPill.transform, "SelectedNetaTxt", "SELECTED: MITRA RUNNER", 18, Palette.CoinGold, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(mgr.titleSelectedNetaText.rectTransform, 10, 2, 10, 2);

            // Bottom Action Bar: Flankers in Railways Indigo + One Hero Saffron CTA ("BOARD EXPRESS >>")
            mgr.titleCharsButton = CreateButton(pt, "CharactersBtn", "NETA ROSTER", Palette.RailIndigo, Palette.UIPanelCream, 23, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-334f, 56f), new Vector2(252f, 74f), out _, Palette.MarigoldGold);
            mgr.titlePlayButton = CreateButton(pt, "PlayBtn", "BOARD EXPRESS >>", Palette.SaffronAccent, Palette.UIPanelCream, 29, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(364f, 86f), out _, Palette.CoinGold);
            mgr.titleSettingsButton = CreateButton(pt, "SettingsBtn", "SETTINGS", Palette.RailIndigo, Palette.UIPanelCream, 23, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(334f, 56f), new Vector2(252f, 74f), out _, Palette.MarigoldGold);

            // Dark rounded scrim pill behind bottom prompt copy anchored cleanly at very bottom strip
            var promptScrim = CreateComicBox(pt, "PromptHolder", new Color(Palette.RailIndigo.r, Palette.RailIndigo.g, Palette.RailIndigo.b, 0.90f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(540f, 34f), raycast: false, borderColor: Palette.MarigoldGold);
            mgr.titlePromptText = CreateTmp(promptScrim.transform, "PromptTxt", "PRESS ENTER OR TAP \"BOARD EXPRESS\"", 17, Palette.UIPanelCream, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(mgr.titlePromptText.rectTransform, 10, 2, 10, 2);
        }

        private static void BuildHudPanel(Transform root, GameUIManager mgr)
        {
            var panel = CreateFullGroup(root, "HudPanel");
            mgr.hudPanel = panel;
            Transform pt = panel.transform;

            // Top-Left: Score Card
            var scoreCard = CreateComicBox(pt, "HudScoreCard", Palette.UIPanelDark, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -28f), new Vector2(290f, 112f), raycast: false);
            var scoreCap = CreateTmp(scoreCard.transform, "ScoreCap", "SCORE", 16, Palette.MarigoldGold, FontStyles.Bold, TextAlignmentOptions.TopLeft);
            AnchorBox(scoreCap.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -10f), new Vector2(160f, 24f));

            mgr.hudScoreText = CreateTmp(scoreCard.transform, "ScoreVal", "000000", 42, Palette.UIPanelCream, FontStyles.Bold, TextAlignmentOptions.Left);
            AnchorBox(mgr.hudScoreText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, -2f), new Vector2(250f, 50f));

            mgr.hudBestText = CreateTmp(scoreCard.transform, "BestVal", "BEST 0", 16, Palette.SkyMid, FontStyles.Bold, TextAlignmentOptions.BottomLeft);
            AnchorBox(mgr.hudBestText.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(18f, 10f), new Vector2(250f, 24f));

            var multBox = CreateComicBox(pt, "HudMultBadge", Palette.StationYellow, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(336f, -28f), new Vector2(126f, 54f), raycast: false);
            var multTxt = CreateTmp(multBox.transform, "MultTxt", "2x POLL!", 22, Palette.RajdhaniRed, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(multTxt.rectTransform, 4, 2, 4, 2);
            mgr.hudMultiplierBadge = multBox;
            multBox.SetActive(false);

            // Top-Center: Power-Up Radial Strip
            var strip = CreateRect(pt, "PowerUpStrip", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(540f, 96f));
            var hlg = strip.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 16f;
            hlg.childAlignment = TextAnchor.UpperCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;

            mgr.magnetWidget = CreatePowerUpWidget(strip.transform, "PU_Magnet", "MAGNET", Palette.RajdhaniRed);
            mgr.kettleWidget = CreatePowerUpWidget(strip.transform, "PU_Kettle", "KETTLE", Palette.SaffronAccent);
            mgr.springsWidget = CreatePowerUpWidget(strip.transform, "PU_Springs", "SPRING", Palette.GlowCyan);
            mgr.multiplierWidget = CreatePowerUpWidget(strip.transform, "PU_Exit2x", "2x POLL", Palette.CoinGold);

            // Top-Right: Coins + Mute + Pause + Guard Warning
            var coinPill = CreateComicBox(pt, "HudCoinPill", Palette.UIPanelCream, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-210f, -24f), new Vector2(204f, 76f), raycast: false);
            var coinCap = CreateTmp(coinPill.transform, "CoinCap", "COINS", 15, Palette.MumbaiMaroon, FontStyles.Bold, TextAlignmentOptions.TopRight);
            AnchorBox(coinCap.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -10f), new Vector2(120f, 22f));
            mgr.hudCoinsText = CreateTmp(coinPill.transform, "CoinVal", "0", 30, Palette.UIInkDark, FontStyles.Bold, TextAlignmentOptions.BottomRight);
            AnchorBox(mgr.hudCoinsText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-16f, 10f), new Vector2(160f, 36f));

            mgr.hudMuteButton = CreateButton(pt, "HudMuteBtn", "SFX", Palette.UIPanelCream, Palette.UIInkDark, 18, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-118f, -28f), new Vector2(76f, 64f), out mgr.hudMuteLabel);
            mgr.hudPauseButton = CreateButton(pt, "HudPauseBtn", "||", Palette.StationYellow, Palette.UIInkDark, 26, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-32f, -28f), new Vector2(74f, 64f), out _);

            var warnGo = CreateRect(pt, "GuardWarning", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-32f, -104f), new Vector2(280f, 38f));
            mgr.hudGuardWarningBadge = CreateTmp(warnGo.transform, "WarnTxt", "! HAWALDAR CLOSE !", 22, Palette.RajdhaniRed, FontStyles.Bold, TextAlignmentOptions.Right);
            mgr.hudGuardWarningBadge.outlineWidth = 0.22f;
            mgr.hudGuardWarningBadge.outlineColor = Palette.UIPanelCream;
            Stretch(mgr.hudGuardWarningBadge.rectTransform, 0, 0, 0, 0);
            mgr.hudGuardWarningBadge.gameObject.SetActive(false);

            // Bottom-Right: Flying Auto-Rickshaw Shield Radial Trigger
            var autoBtnBox = CreateButton(pt, "HudAutoShieldBtn", "", Palette.AutoGreen, Palette.UIPanelCream, 18, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-36f, 34f), new Vector2(148f, 148f), out _);
            mgr.hudAutoButton = autoBtnBox;
            var ringGo = new GameObject("AutoRing");
            ringGo.transform.SetParent(autoBtnBox.transform, false);
            var ringImg = ringGo.AddComponent<UnityEngine.UI.Image>();
            ringImg.sprite = _ringSprite;
            ringImg.type = UnityEngine.UI.Image.Type.Filled;
            ringImg.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
            ringImg.fillOrigin = (int)UnityEngine.UI.Image.Origin360.Top;
            ringImg.fillAmount = 1f;
            ringImg.color = Palette.MarigoldGold;
            ringImg.raycastTarget = false;
            Stretch(ringImg.rectTransform, 8, 8, 8, 8);
            mgr.hudAutoFillRing = ringImg;

            mgr.hudAutoLabel = CreateTmp(autoBtnBox.transform, "AutoLbl", "AUTO\n[SPACE]", 20, Palette.UIPanelCream, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(mgr.hudAutoLabel.rectTransform, 10, 10, 10, 10);

            // Bottom-Left: Transient Controls Hint
            var hintGo = CreateRect(pt, "ControlsHint", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(34f, 34f), new Vector2(540f, 40f));
            mgr.hudControlsHintText = CreateTmp(hintGo.transform, "HintTxt", "ARROWS / WASD OR SWIPE TO DODGE  •  SPACE FOR FLYING AUTO", 17, Palette.UIPanelCream, FontStyles.Bold, TextAlignmentOptions.Left);
            mgr.hudControlsHintText.outlineWidth = 0.2f;
            mgr.hudControlsHintText.outlineColor = Palette.UIInkDark;
            Stretch(mgr.hudControlsHintText.rectTransform, 0, 0, 0, 0);
        }

        private static GameUIManager.PowerUpWidget CreatePowerUpWidget(Transform parent, string name, string title, Color accent)
        {
            var box = CreateComicBox(parent, name, Palette.UIPanelDark, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(114f, 92f), raycast: false);
            var ringGo = new GameObject("FillRing");
            ringGo.transform.SetParent(box.transform, false);
            var ring = ringGo.AddComponent<UnityEngine.UI.Image>();
            ring.sprite = _circleSprite;
            ring.type = UnityEngine.UI.Image.Type.Filled;
            ring.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
            ring.fillOrigin = (int)UnityEngine.UI.Image.Origin360.Top;
            ring.color = new Color(accent.r, accent.g, accent.b, 0.35f);
            ring.raycastTarget = false;
            Stretch(ring.rectTransform, 10, 22, 10, 6);

            var cap = CreateTmp(box.transform, "Cap", title, 15, Palette.UIPanelCream, FontStyles.Bold, TextAlignmentOptions.Bottom);
            AnchorBox(cap.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 5f), new Vector2(106f, 20f));

            var timer = CreateTmp(box.transform, "Time", "8s", 26, Palette.UIPanelCream, FontStyles.Bold, TextAlignmentOptions.Center);
            AnchorBox(timer.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(96f, 38f));

            box.SetActive(false);
            return new GameUIManager.PowerUpWidget { root = box, fillRing = ring, timerText = timer };
        }

        private static void BuildCharactersPanel(Transform root, GameUIManager mgr)
        {
            var panel = CreateFullGroup(root, "CharactersPanel");
            mgr.charactersPanel = panel;
            Transform pt = panel.transform;

            // Left Showcase Controls (Leaves left-center open for live 3D Neta rotation)
            mgr.charPrevButton = CreateButton(pt, "CharPrevBtn", "< PREV", Palette.RailwayBlue, Palette.UIPanelCream, 22, new Vector2(0.28f, 0f), new Vector2(0.28f, 0f), new Vector2(0.5f, 0f), new Vector2(-135f, 52f), new Vector2(180f, 68f), out _);
            mgr.charNextButton = CreateButton(pt, "CharNextBtn", "NEXT >", Palette.RailwayBlue, Palette.UIPanelCream, 22, new Vector2(0.28f, 0f), new Vector2(0.28f, 0f), new Vector2(0.5f, 0f), new Vector2(135f, 52f), new Vector2(180f, 68f), out _);

            // Right Dossier Card
            var card = CreateComicBox(pt, "DossierCard", Palette.UIPanelCream, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-56f, 0f), new Vector2(720f, 680f), raycast: true);
            Transform ct = card.transform;

            var header = CreateComicBox(ct, "HeaderRibbon", Palette.SaffronAccent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(656f, 70f), raycast: false);
            var hdrTxt = CreateTmp(header.transform, "HdrTxt", "NETA LOK SABHA ROSTER", 30, Palette.UIPanelCream, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(hdrTxt.rectTransform, 10, 4, 10, 4);

            mgr.charBankCoinsText = CreateTmp(ct, "BankTxt", "BANK: 0 COINS", 22, Palette.MumbaiMaroon, FontStyles.Bold, TextAlignmentOptions.Right);
            AnchorBox(mgr.charBankCoinsText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -118f), new Vector2(360f, 34f));

            mgr.charCostBadgeText = CreateTmp(ct, "CostBadge", "UNLOCKED", 22, Palette.AutoGreen, FontStyles.Bold, TextAlignmentOptions.Left);
            AnchorBox(mgr.charCostBadgeText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -118f), new Vector2(300f, 34f));

            mgr.charNameText = CreateTmp(ct, "CharName", "MITRA RUNNER", 48, Palette.UIInkDark, FontStyles.Bold, TextAlignmentOptions.Left);
            AnchorBox(mgr.charNameText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -172f), new Vector2(648f, 64f));

            var bioBox = CreateComicBox(ct, "BioBox", Palette.CreamBand, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -264f), new Vector2(648f, 190f), raycast: false);
            mgr.charBioText = CreateTmp(bioBox.transform, "BioTxt", "Character bio...", 25, Palette.NavySuit, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            Stretch(mgr.charBioText.rectTransform, 24, 22, 24, 22);

            mgr.charStatusMsgText = CreateTmp(ct, "StatusMsg", "", 22, Palette.AutoGreen, FontStyles.Bold, TextAlignmentOptions.Center);
            AnchorBox(mgr.charStatusMsgText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 178f), new Vector2(640f, 36f));

            mgr.charActionButton = CreateButton(ct, "CharActionBtn", "ACTIVE RUNNER", Palette.AutoGreen, Palette.UIPanelCream, 26, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 96f), new Vector2(560f, 76f), out mgr.charActionLabel);
            mgr.charBackButton = CreateButton(ct, "CharBackBtn", "BACK TO STATION", Palette.UIPanelDark, Palette.UIPanelCream, 22, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(360f, 56f), out _);
        }

        private static void BuildPausePanel(Transform root, GameUIManager mgr)
        {
            var panel = CreateFullGroup(root, "PausePanel");
            mgr.pausePanel = panel;
            AddScrim(panel.transform, 0.78f);

            var card = CreateComicBox(panel.transform, "PauseCard", Palette.UIPanelCream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 520f), raycast: true);
            Transform ct = card.transform;

            var hdr = CreateTmp(ct, "PauseHdr", "TRAIN HALTED (PAUSED)", 34, Palette.RajdhaniRed, FontStyles.Bold, TextAlignmentOptions.Center);
            AnchorBox(hdr.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(500f, 52f));

            mgr.pauseResumeButton = CreateButton(ct, "ResumeBtn", "RESUME RUN >", Palette.AutoGreen, Palette.UIPanelCream, 26, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(400f, 74f), out _);
            mgr.pauseSettingsButton = CreateButton(ct, "PauseSettingsBtn", "AUDIO & SETTINGS", Palette.RailwayBlue, Palette.UIPanelCream, 23, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -214f), new Vector2(400f, 66f), out _);
            mgr.pauseRestartButton = CreateButton(ct, "RestartBtn", "RESTART RUN", Palette.SaffronAccent, Palette.UIPanelCream, 23, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -298f), new Vector2(400f, 66f), out _);
            mgr.pauseMenuButton = CreateButton(ct, "PauseMenuBtn", "MAIN STATION", Palette.UIPanelDark, Palette.UIPanelCream, 22, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -382f), new Vector2(400f, 64f), out _);
        }

        private static void BuildSettingsPanel(Transform root, GameUIManager mgr)
        {
            var panel = CreateFullGroup(root, "SettingsPanel");
            mgr.settingsPanel = panel;
            AddScrim(panel.transform, 0.80f);

            var card = CreateComicBox(panel.transform, "SettingsCard", Palette.UIPanelCream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720f, 540f), raycast: true);
            Transform ct = card.transform;

            var hdr = CreateTmp(ct, "SettingsHdr", "STATION SETTINGS", 36, Palette.UIInkDark, FontStyles.Bold, TextAlignmentOptions.Center);
            AnchorBox(hdr.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(560f, 50f));

            mgr.settingsMusicSlider = CreateLabeledSlider(ct, "MusicRow", "MUSIC VOLUME", -115f, out mgr.settingsMusicMuteButton, out mgr.settingsMusicMuteLabel);
            mgr.settingsSfxSlider = CreateLabeledSlider(ct, "SfxRow", "SFX VOLUME", -225f, out mgr.settingsSfxMuteButton, out mgr.settingsSfxMuteLabel);

            var langCap = CreateTmp(ct, "LangCap", "SATIRE NOTICE LANGUAGE", 22, Palette.NavySuit, FontStyles.Bold, TextAlignmentOptions.Left);
            AnchorBox(langCap.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -340f), new Vector2(360f, 44f));
            mgr.settingsLangToggleButton = CreateButton(ct, "SettingsLangBtn", "ENGLISH", Palette.RailwayBlue, Palette.UIPanelCream, 20, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-48f, -334f), new Vector2(220f, 56f), out mgr.settingsLangLabel);

            mgr.settingsBackButton = CreateButton(ct, "SettingsDoneBtn", "SAVE & CLOSE", Palette.SaffronAccent, Palette.UIPanelCream, 26, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(320f, 70f), out _);
        }

        private static UnityEngine.UI.Slider CreateLabeledSlider(Transform parent, string name, string caption, float yOffset, out UnityEngine.UI.Button muteBtn, out TextMeshProUGUI muteLbl)
        {
            var cap = CreateTmp(parent, name + "_Cap", caption, 22, Palette.NavySuit, FontStyles.Bold, TextAlignmentOptions.Left);
            AnchorBox(cap.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, yOffset), new Vector2(220f, 42f));

            var sliderGo = new GameObject(name + "_Slider");
            sliderGo.transform.SetParent(parent, false);
            var sRect = sliderGo.AddComponent<RectTransform>();
            AnchorBox(sRect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(48f, yOffset - 56f), new Vector2(440f, 34f));

            var bgGo = new GameObject("Background");
            bgGo.transform.SetParent(sliderGo.transform, false);
            var bgImg = bgGo.AddComponent<UnityEngine.UI.Image>();
            bgImg.sprite = _panelSprite;
            bgImg.type = UnityEngine.UI.Image.Type.Sliced;
            bgImg.color = Palette.PlatformConcrete;
            Stretch(bgImg.rectTransform, 0, 6, 0, 6);

            var fillArea = CreateRect(sliderGo.transform, "Fill Area", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(fillArea.GetComponent<RectTransform>(), 6, 6, 12, 6);
            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(fillArea.transform, false);
            var fillImg = fillGo.AddComponent<UnityEngine.UI.Image>();
            fillImg.sprite = _panelSprite;
            fillImg.type = UnityEngine.UI.Image.Type.Sliced;
            fillImg.color = Palette.SaffronAccent;
            Stretch(fillImg.rectTransform, 0, 0, 0, 0);

            var handleArea = CreateRect(sliderGo.transform, "Handle Slide Area", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(handleArea.GetComponent<RectTransform>(), 12, 0, 12, 0);
            var handleGo = new GameObject("Handle");
            handleGo.transform.SetParent(handleArea.transform, false);
            var handleImg = handleGo.AddComponent<UnityEngine.UI.Image>();
            handleImg.sprite = _circleSprite;
            handleImg.color = Palette.UIInkDark;
            handleImg.rectTransform.sizeDelta = new Vector2(36f, 36f);

            var slider = sliderGo.AddComponent<UnityEngine.UI.Slider>();
            slider.fillRect = fillImg.rectTransform;
            slider.handleRect = handleImg.rectTransform;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.targetGraphic = handleImg;

            muteBtn = CreateButton(parent, name + "_MuteBtn", "80%", Palette.StationYellow, Palette.UIInkDark, 20, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-48f, yOffset - 24f), new Vector2(148f, 54f), out muteLbl);
            return slider;
        }

        private static void BuildGameOverPanel(Transform root, GameUIManager mgr)
        {
            var panel = CreateFullGroup(root, "GameOverPanel");
            mgr.gameOverPanel = panel;
            AddScrim(panel.transform, 0.82f);

            var card = CreateComicBox(panel.transform, "DailyJumlaCard", Palette.UIPanelCream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(920f, 670f), raycast: true);
            Transform ct = card.transform;

            // Masthead Banner: THE DAILY JUMLA
            var masthead = CreateComicBox(ct, "Masthead", Palette.RajdhaniRed, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(856f, 82f), raycast: false);
            var mastTxt = CreateTmp(masthead.transform, "MastTxt", "THE DAILY JUMLA  •  BREAKING NEWS", 34, Palette.UIPanelCream, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(mastTxt.rectTransform, 12, 4, 12, 4);

            // Headline Box
            var headBox = CreateComicBox(ct, "HeadlineBox", Palette.CreamBand, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -126f), new Vector2(856f, 156f), raycast: false);
            mgr.gameOverHeadlineText = CreateTmp(headBox.transform, "HeadlineTxt", "BREAKING NEWS: Express Run Ended!", 29, Palette.UIInkDark, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(mgr.gameOverHeadlineText.rectTransform, 26, 16, 26, 16);

            // 3 Score Columns
            var scoreCol = CreateComicBox(ct, "ColScore", Palette.UIPanelDark, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-280f, -310f), new Vector2(260f, 146f), raycast: false);
            var sCap = CreateTmp(scoreCol.transform, "Cap", "RUN SCORE", 18, Palette.MarigoldGold, FontStyles.Bold, TextAlignmentOptions.Top);
            AnchorBox(sCap.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(220f, 28f));
            mgr.gameOverScoreText = CreateTmp(scoreCol.transform, "Val", "0", 46, Palette.UIPanelCream, FontStyles.Bold, TextAlignmentOptions.Center);
            AnchorBox(mgr.gameOverScoreText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(236f, 64f));

            var bestCol = CreateComicBox(ct, "ColBest", Palette.RailwayBlue, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -310f), new Vector2(260f, 146f), raycast: false);
            var bCap = CreateTmp(bestCol.transform, "Cap", "BEST SCORE", 18, Palette.CoinGold, FontStyles.Bold, TextAlignmentOptions.Top);
            AnchorBox(bCap.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(220f, 28f));
            mgr.gameOverBestText = CreateTmp(bestCol.transform, "Val", "0", 46, Palette.UIPanelCream, FontStyles.Bold, TextAlignmentOptions.Center);
            AnchorBox(mgr.gameOverBestText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(236f, 64f));

            var newRec = CreateComicBox(bestCol.transform, "NewRecBadge", Palette.StationYellow, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(180f, 34f), raycast: false);
            var recTxt = CreateTmp(newRec.transform, "Txt", "NEW RECORD!", 18, Palette.RajdhaniRed, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(recTxt.rectTransform, 4, 2, 4, 2);
            mgr.gameOverNewRecordBadge = newRec;
            newRec.SetActive(false);

            var coinsCol = CreateComicBox(ct, "ColCoins", Palette.MarigoldGold, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(280f, -310f), new Vector2(260f, 146f), raycast: false);
            var cCap = CreateTmp(coinsCol.transform, "Cap", "COLLECTED", 18, Palette.UIInkDark, FontStyles.Bold, TextAlignmentOptions.Top);
            AnchorBox(cCap.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(220f, 28f));
            mgr.gameOverCoinsText = CreateTmp(coinsCol.transform, "Val", "+0 COINS", 34, Palette.UIInkDark, FontStyles.Bold, TextAlignmentOptions.Center);
            AnchorBox(mgr.gameOverCoinsText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(236f, 64f));

            // Bottom Action Row
            mgr.gameOverMenuButton = CreateButton(ct, "GoMenuBtn", "STATION MENU", Palette.UIPanelDark, Palette.UIPanelCream, 22, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-276f, 44f), new Vector2(240f, 76f), out _);
            mgr.gameOverRetryButton = CreateButton(ct, "GoRetryBtn", "RUN AGAIN (ENTER)", Palette.SaffronAccent, Palette.UIPanelCream, 25, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 38f), new Vector2(280f, 88f), out _);
            mgr.gameOverCharsButton = CreateButton(ct, "GoCharsBtn", "CHANGE NETA", Palette.RailwayBlue, Palette.UIPanelCream, 22, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(276f, 44f), new Vector2(240f, 76f), out _);
        }

        private static void BuildSatirePanel(Transform root, GameUIManager mgr)
        {
            var panel = CreateFullGroup(root, "SatirePanel");
            mgr.satirePanel = panel;
            AddScrim(panel.transform, 0.86f);

            var card = CreateComicBox(panel.transform, "SatireCard", Palette.UIPanelCream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 620f), raycast: true);
            Transform ct = card.transform;

            var hdrBand = CreateComicBox(ct, "SatireHeaderBand", Palette.NavySuit, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(896f, 80f), raycast: false);
            mgr.satireHeaderText = CreateTmp(hdrBand.transform, "SatireHdrTxt", "PUBLIC SATIRE & PARODY NOTICE", 28, Palette.CoinGold, FontStyles.Bold, TextAlignmentOptions.Left);
            AnchorBox(mgr.satireHeaderText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(28f, 0f), new Vector2(620f, 56f));

            mgr.satireLangToggleButton = CreateButton(hdrBand.transform, "SatireLangBtn", "हिंदी / HI", Palette.StationYellow, Palette.UIInkDark, 20, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-18f, 0f), new Vector2(190f, 52f), out mgr.satireLangToggleLabel);

            var bodyBox = CreateComicBox(ct, "SatireBodyBox", Palette.CreamBand, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(896f, 340f), raycast: false);
            mgr.satireBodyText = CreateTmp(bodyBox.transform, "SatireBodyTxt", "Loading notice...", 25, Palette.UIInkDark, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            Stretch(mgr.satireBodyText.rectTransform, 30, 26, 30, 26);

            mgr.satireAcceptButton = CreateButton(ct, "SatireAcceptBtn", "I UNDERSTAND — BOARD TRAIN!", Palette.SaffronAccent, Palette.UIPanelCream, 26, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 32f), new Vector2(540f, 78f), out mgr.satireAcceptLabel);
        }

        private static void BuildFadeOverlay(Transform root, GameUIManager mgr)
        {
            var fadeGo = new GameObject("FadeOverlay");
            fadeGo.transform.SetParent(root, false);
            var img = fadeGo.AddComponent<UnityEngine.UI.Image>();
            img.color = Palette.UIPanelDark;
            img.raycastTarget = false;
            Stretch(img.rectTransform, 0, 0, 0, 0);
            var cg = fadeGo.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.interactable = false;
            cg.blocksRaycasts = false;
            fadeGo.SetActive(false);
            mgr.fadeOverlay = cg;
        }

        private static CanvasGroup CreateFullGroup(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            Stretch(rt, 0, 0, 0, 0);
            return go.AddComponent<CanvasGroup>();
        }

        private static GameObject CreateRect(Transform parent, string name, Vector2 minA, Vector2 maxA, Vector2 piv, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            AnchorBox(rt, minA, maxA, piv, pos, size);
            return go;
        }

        private static GameObject CreateComicBox(Transform parent, string name, Color fill, Vector2 minA, Vector2 maxA, Vector2 piv, Vector2 pos, Vector2 size, bool raycast, Color? borderColor = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = _panelSprite;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.color = fill;
            img.raycastTarget = raycast;
            AnchorBox(img.rectTransform, minA, maxA, piv, pos, size);

            var borderGo = new GameObject("ComicBorder");
            borderGo.transform.SetParent(go.transform, false);
            var bImg = borderGo.AddComponent<UnityEngine.UI.Image>();
            bImg.sprite = _borderSprite;
            bImg.type = UnityEngine.UI.Image.Type.Sliced;
            bImg.color = borderColor ?? Palette.UIInkDark;
            bImg.raycastTarget = false;
            Stretch(bImg.rectTransform, 0, 0, 0, 0);

            return go;
        }

        private static UnityEngine.UI.Button CreateButton(Transform parent, string name, string label, Color bgCol, Color txtCol, float fontSize, Vector2 minA, Vector2 maxA, Vector2 piv, Vector2 pos, Vector2 size, out TextMeshProUGUI labelComp, Color? borderColor = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = _panelSprite;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.color = bgCol;
            img.raycastTarget = true;
            AnchorBox(img.rectTransform, minA, maxA, piv, pos, size);

            var borderGo = new GameObject("Border");
            borderGo.transform.SetParent(go.transform, false);
            var bImg = borderGo.AddComponent<UnityEngine.UI.Image>();
            bImg.sprite = _borderSprite;
            bImg.type = UnityEngine.UI.Image.Type.Sliced;
            bImg.color = borderColor ?? Palette.UIInkDark;
            bImg.raycastTarget = false;
            Stretch(bImg.rectTransform, 0, 0, 0, 0);

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1f, 0.96f, 0.85f, 1f);
            cb.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            cb.disabledColor = new Color(0.65f, 0.65f, 0.65f, 0.8f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;

            labelComp = CreateTmp(go.transform, "Label", label, fontSize, txtCol, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(labelComp.rectTransform, 14, 6, 14, 6);
            return btn;
        }

        private static TextMeshProUGUI CreateTmp(Transform parent, string name, string text, float size, Color color, FontStyles style, TextAlignmentOptions align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (_defaultFont != null) tmp.font = _defaultFont;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.fontStyle = style;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }

        private static void AddScrim(Transform parent, float alpha)
        {
            var go = new GameObject("Scrim");
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.color = new Color(Palette.UIPanelDark.r, Palette.UIPanelDark.g, Palette.UIPanelDark.b, alpha);
            img.raycastTarget = true;
            Stretch(img.rectTransform, 0, 0, 0, 0);
        }

        private static void AnchorBox(RectTransform rt, Vector2 minA, Vector2 maxA, Vector2 piv, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = minA;
            rt.anchorMax = maxA;
            rt.pivot = piv;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void Stretch(RectTransform rt, float left, float bottom, float right, float top)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }
    }
}
