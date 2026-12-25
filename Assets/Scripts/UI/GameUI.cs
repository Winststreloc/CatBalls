using SatisfyRings.CatMerge;
using SatisfyRings.Core;
using SatisfyRings.Presentation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SatisfyRings.UI
{
    /// <summary>
    /// Cozy storybook-style mobile UI:
    /// - Main menu with personal best, companion and Play button
    /// - HUD with score, next animal preview, evolution strip and pause
    /// - Settings (sound, music, haptics, language, privacy, reset best score)
    /// - Game Over summary with score, personal best and biggest animal reached
    /// </summary>
    public partial class GameUI : MonoBehaviour
    {
        // Deep Indigo Edition v1.2 Design System Tokens (#11162C / #1B2348 / #06B6D4 / #F59E0B / #F43F5E / #8B5CF6)
        private static readonly Color CreamCard = new Color(0.106f, 0.137f, 0.282f, 0.94f);     // Card Dark Navy #1B2348
        private static readonly Color CreamSoft = new Color(0.145f, 0.188f, 0.365f, 0.94f);     // Elevated Indigo #25305D
        private static readonly Color CocoaText = new Color(1.00f, 1.00f, 1.00f, 1f);           // High Contrast White #FFFFFF
        private static readonly Color CocoaMuted = new Color(0.62f, 0.69f, 0.86f, 1f);          // Cool Indigo Mist
        private static readonly Color CoralPrimary = new Color(0.145f, 0.388f, 0.922f, 1f);     // Cobalt Blue (Modals / Restart)
        private static readonly Color MintAccent = new Color(0.024f, 0.714f, 0.831f, 1f);       // Accent Neon Cyan #06B6D4
        private static readonly Color HoneyGold = new Color(0.961f, 0.620f, 0.043f, 1f);        // Golden Amber #F59E0B (PLAY & Scores)
        private static readonly Color SunsetCoral = new Color(0.957f, 0.247f, 0.369f, 1f);      // Vibrant Coral #F43F5E
        private static readonly Color LavenderAccent = new Color(0.545f, 0.361f, 0.965f, 1f);   // Soft Lavender #8B5CF6
        private static readonly Color CaramelBorder = new Color(1.00f, 1.00f, 1.00f, 0.18f);
        private static readonly Color DarkInk = new Color(0.08f, 0.10f, 0.18f, 1f);
        private const float ButtonGap = 24f;
        private const float ControlWidth = 1000f;

        private GameManager _gm;
        private CatMergeGame _mergeGame;

        private Canvas _canvas;
        private CanvasScaler _canvasScaler;
        private int _lastScreenW;
        private int _lastScreenH;
        private RectTransform _safeRoot;
        private GameObject _mainMenuPanel;
        private GameObject _settingsPopup;
        private GameObject _pausePopup;
        private GameObject _resetConfirmPopup;
        private GameObject _hudPanel;
        private GameObject _gameOverPanel;
        private GameObject _catInfoPopup;
        private GameObject _onboardingBanner;
        private GameObject _levelSelectPanel;
        private GameObject _levelCompletePanel;
        private Transform _levelGrid;
        private Text _levelCoinsText;
        private Text _shopRemoveText;
        private Text _objectiveText;
        private Text _dropsText;
        private Text _hintText;
        private GameObject _hintCard;
        private Text _removeBtnText;
        private Text _shakeBtnText;
        private Image _removeBtnImage;
        private Image _removeBtnIcon;
        private Image _shakeBtnImage;
        private Image _shakeBtnIcon;
        private RectTransform _levelProgressFill;
        private GameObject _levelScoreBarObj;
        private RectTransform _dangerLabelRect;
        private Text _gameOverTitleText;
        private Text _gameOverSecondaryText;
        private Text _lcLevelName;
        private Text _lcSummary;
        private Text _lcCoins;
        private Text _lcNextText;
        private Button _lcNextButton;
        private Image[] _lcStars;
        private bool _showLevelsOnMenu;
        private int _lastObjectiveRefreshFrame = -1;

        // Cat detail popup
        private Image _catInfoPortrait;
        private Text _catInfoName;
        private Text _catInfoRarity;
        private Text _catInfoStage;
        private Text _catInfoDesc;

        // Settings dynamic labels
        private Text _settingsSoundText;
        private Text _settingsMusicText;
        private Text _settingsHapticsText;
        private Text _settingsLangText;

        // Main menu
        private Text _menuBestText;
        private Image _menuHeroImg;
        private int _menuHeroTier = 0;
        private Text _menuMuteText;

        // HUD
        private Text _scoreText;
        private Text _hudBestText;
        private Text _timerText;
        private Text _gameOverScoreBigText;
        private Text _gameOverRecordBadgeText;
        private GameObject _gameOverRecordBadge;
        private Text _toastText;
        private float _toastTimer;
        private Image _nextCatPreviewImg;
        private Image[] _evolutionHighlightRings;
        private Image[] _evolutionCatPortraits;
        private GameObject[] _evolutionLockLabels;
        private int _activeCatInfoTier;

        // Game over
        private Text _gameOverSummaryText;

        public void Bind(GameManager gm, CatMergeGame mergeGame, BoostStore store)
        {
            _gm = gm;
            _mergeGame = mergeGame;
            _store = store;

            EnsureEventSystem();
            BuildCanvas();
            BuildMainMenuPanel();
            BuildHudPanel();
            BuildPausePopup();
            BuildSettingsPopup();
            BuildResetConfirmPopup();
            BuildGameOverPanel();
            BuildCatInfoPopup();
            BuildLevelSelectPanel();
            BuildLevelCompletePanel();
            BuildCompanionPopup();
            BuildShopPopup();
            BuildSecondChancePopup();
            BuildLeaderboardPopup();
            RebuildLevelGrid();

            _gm.OnStateChanged += HandleStateChanged;
            _gm.OnPauseChanged += HandlePauseChanged;
            _gm.OnScoreChanged += HandleScoreChanged;
            _gm.OnNextCatChanged += HandleNextCatChanged;
            _gm.OnToast += HandleToast;
            _gm.OnSkillsChanged += RefreshSkillLabels;
            _gm.OnLevelCompleted += HandleLevelCompleted;
            _gm.OnMemeTierUnlocked += HandleMemeTierUnlocked;
            _store.OnChanged += RefreshShop;
            Localization.OnLanguageChanged += HandleLanguageChanged;

            HandleStateChanged(_gm.State);
            HandleScoreChanged(_gm.Score);
            RefreshSettingsLabels();
            RefreshSkillLabels();
        }

        private void OnDestroy()
        {
            if (_gm == null) return;
            _store.OnChanged -= RefreshShop;
            _gm.OnStateChanged -= HandleStateChanged;
            _gm.OnPauseChanged -= HandlePauseChanged;
            _gm.OnScoreChanged -= HandleScoreChanged;
            _gm.OnNextCatChanged -= HandleNextCatChanged;
            _gm.OnToast -= HandleToast;
            _gm.OnSkillsChanged -= RefreshSkillLabels;
            _gm.OnLevelCompleted -= HandleLevelCompleted;
            _gm.OnMemeTierUnlocked -= HandleMemeTierUnlocked;
            Localization.OnLanguageChanged -= HandleLanguageChanged;
        }

        private void Update()
        {
            var mainCam = Camera.main;
            int curW = mainCam != null && mainCam.targetTexture != null ? mainCam.pixelWidth : Screen.width;
            int curH = mainCam != null && mainCam.targetTexture != null ? mainCam.pixelHeight : Screen.height;
            if (curW != _lastScreenW || curH != _lastScreenH)
                ApplyResponsiveCanvasScale();

            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f && _toastText != null)
                    _toastText.text = "";
            }

            if (_onboardingBanner != null && _onboardingBanner.activeSelf && _gm != null && _gm.OnboardingCompleted)
                _onboardingBanner.SetActive(false);

            if (_timerText != null && _mergeGame != null && _gm != null && _gm.State == GameState.Playing)
            {
                int sec = Mathf.Max(0, Mathf.FloorToInt(_mergeGame.SessionSeconds));
                _timerText.text = $"{sec / 60:00}:{sec % 60:00}";
            }

            if (_dangerLabelRect != null && _mergeGame != null && _gm != null && _gm.State == GameState.Playing && mainCam != null)
            {
                Vector3 sp = mainCam.WorldToScreenPoint(new Vector3(0f, _mergeGame.DangerWorldY, 0f));
                Camera uiCam = _canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay ? _canvas.worldCamera : null;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_hudPanel.GetComponent<RectTransform>(), sp, uiCam, out Vector2 localPt))
                    _dangerLabelRect.anchoredPosition = new Vector2(28f, localPt.y - 34f);
            }

            if (_gm != null && _gm.State == GameState.Playing && _mergeGame != null)
            {
                if (_levelScoreBarObj != null && _levelScoreBarObj.activeSelf != _gm.IsLevelMode)
                    _levelScoreBarObj.SetActive(_gm.IsLevelMode);
                RefreshHudDynamic();
            }
        }

        private void RefreshHudDynamic()
        {
            if (_objectiveText != null)
            {
                if (_mergeGame.IsLevelMode && _mergeGame.CurrentLevelDef != null)
                {
                    var lvl = _mergeGame.CurrentLevelDef;
                    _objectiveText.text = $"{lvl.Title} • {lvl.GoalText}  ({Localization.DropsLeft(_mergeGame.DropsLeft)})";
                    if (_levelProgressFill != null)
                    {
                        float prog = lvl.GoalKind == LevelGoalKind.MergeTier
                            ? Mathf.Clamp01((float)_mergeGame.HighestTierReached / Mathf.Max(1, lvl.TargetTier))
                            : Mathf.Clamp01((float)_gm.Score / Mathf.Max(1, lvl.TargetScore));
                        _levelProgressFill.anchorMax = new Vector2(Mathf.Lerp(0.16f, 1f, prog), 1f);
                    }
                    if (_hintCard != null)
                    {
                        bool showHint = _mergeGame.DropsLeft >= lvl.MaxDrops;
                        if (_hintCard.activeSelf != showHint) _hintCard.SetActive(showHint);
                        if (showHint && _hintText != null) _hintText.text = lvl.Hint;
                    }
                }
                else
                {
                    _objectiveText.text = Localization.EndlessMode;
                    if (_dropsText != null) _dropsText.text = "";
                    if (_hintCard != null && _hintCard.activeSelf) _hintCard.SetActive(false);
                }
            }

            // Compact circular action-icon states (Default / Armed / Locked, zero text!)
            bool remLocked = _gm.RemoveCharges <= 0;
            bool remActive = !remLocked && _mergeGame.RemoveModeActive;
            if (_removeBtnImage != null)
            {
                _removeBtnImage.sprite = remLocked
                    ? ProceduralSprites.GetUiSprite("circle_locked")
                    : ProceduralSprites.GetUiSprite(remActive ? "circle_coral_active" : "circle_coral");
                _removeBtnImage.color = Color.white;
            }
            Color remTextCol = remLocked ? new Color(0.50f, 0.61f, 0.76f, 1f) : Color.white;
            if (_removeBtnText != null)
            {
                _removeBtnText.text = _gm.RemoveCharges.ToString();
                _removeBtnText.color = remTextCol;
            }
            if (_removeBtnIcon != null) _removeBtnIcon.color = remTextCol;

            bool shkLocked = _gm.ShakeCharges <= 0;
            if (_shakeBtnImage != null)
            {
                _shakeBtnImage.sprite = shkLocked
                    ? ProceduralSprites.GetUiSprite("circle_locked")
                    : ProceduralSprites.GetUiSprite("circle_cyan");
                _shakeBtnImage.color = Color.white;
            }
            Color shkTextCol = shkLocked ? new Color(0.50f, 0.61f, 0.76f, 1f) : Color.white;
            if (_shakeBtnText != null)
            {
                _shakeBtnText.text = _gm.ShakeCharges.ToString();
                _shakeBtnText.color = shkTextCol;
            }
            if (_shakeBtnIcon != null) _shakeBtnIcon.color = shkTextCol;
        }

        private static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null)
                return;

            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        private void BuildCanvas()
        {
            var canvasObj = new GameObject("MainCanvas");
            canvasObj.transform.SetParent(transform, false);

            _canvas = canvasObj.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;

            _canvasScaler = canvasObj.AddComponent<CanvasScaler>();
            _canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _canvasScaler.referenceResolution = new Vector2(1080f, 1920f);
            _canvasScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            ApplyResponsiveCanvasScale();

            canvasObj.AddComponent<GraphicRaycaster>();

            var safeObj = new GameObject("SafeAreaRoot");
            safeObj.transform.SetParent(canvasObj.transform, false);
            _safeRoot = safeObj.AddComponent<RectTransform>();
            Stretch(_safeRoot, 0f, 0f, 1f, 1f);
            safeObj.AddComponent<SafeAreaFitter>();
        }

        /// <summary>
        /// Portrait: lock logical width to 1080 so UI never squashes horizontally on tall phones.
        /// Landscape: lock logical height instead so popups and menus still fit vertically.
        /// </summary>
        private void ApplyResponsiveCanvasScale()
        {
            var cam = Camera.main;
            _lastScreenW = cam != null && cam.targetTexture != null ? cam.pixelWidth : Screen.width;
            _lastScreenH = cam != null && cam.targetTexture != null ? cam.pixelHeight : Screen.height;
            if (_canvasScaler == null) return;
            bool landscape = _lastScreenW > _lastScreenH;
            _canvasScaler.matchWidthOrHeight = landscape ? 1f : 0f;
        }

        // ================= COZY MAIN MENU =================

        private void BuildMainMenuPanel()
        {
            _mainMenuPanel = CreateFullScreenPanel("MainMenuPanel", Color.clear);
            AddCozyBackdrop(_mainMenuPanel);

            var menuBox = CreateVBox(_mainMenuPanel.transform, "MenuBox", ButtonGap, new RectOffset(0, 0, 0, 0));
            CenterWidth(menuBox, 940f, 0.04f, 0.965f);
            var vlg = menuBox.GetComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childForceExpandWidth = true;

            // Bold HIG top utility bar: personal best capsule + 1:1 circular-cornered settings + music (132px tall)
            var topBar = CreateHBox(menuBox, "TopUtil", 20f, 132f);
            var bestPill = CreateDesignPillSurface(topBar, "pill_hud_dark", 132f);
            AddFlexibleWidth(bestPill, 1f);
            _menuBestText = CreateText(bestPill.transform, Localization.BestLine(_gm.BestScore), 48, FontStyle.Bold, CocoaText);
            Stretch(_menuBestText.rectTransform, 0.06f, 0f, 0.94f, 1f);

            var settingsBtn = CreateSquircleIconButton(topBar, "icon_gear", 132f, 66f, OpenSettings);
            AddLayoutWidth(settingsBtn.gameObject, 132f);

            var muteBtn = CreateChunkyButton(topBar, _gm.MusicEnabled ? "♪" : "✕", CreamCard, CaramelBorder, CocoaText, 132f, ToggleMusic);
            var muteImg = muteBtn.GetComponent<Image>();
            if (muteImg != null)
            {
                muteImg.sprite = ProceduralSprites.GetUiSprite("squircle_btn_indigo");
                muteImg.type = Image.Type.Simple;
                muteImg.preserveAspect = true;
            }
            muteBtn.transition = Selectable.Transition.None;
            AddLayoutWidth(muteBtn.gameObject, 132f);
            _menuMuteText = muteBtn.GetComponentInChildren<Text>();
            if (_menuMuteText != null)
            {
                Stretch(_menuMuteText.rectTransform, 0f, 0f, 1f, 1f);
                _menuMuteText.fontSize = 54;
                _menuMuteText.resizeTextMaxSize = 58;
            }

            CreateSpacer(menuBox, 1f, 24f);

            // Bold readable title block
            var title = CreateText(menuBox, Application.productName, 120, FontStyle.Bold, CocoaText);
            AddLayoutHeight(title.gameObject, 138f);
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 84;
            title.resizeTextMaxSize = 120;

            var subtitle = CreateText(menuBox, Localization.Subtitle, 46, FontStyle.Bold, CocoaMuted);
            AddLayoutHeight(subtitle.gameObject, 64f);

            CreateSpacer(menuBox, 0.6f, 20f);

            // Meme Cat Hero Showcase (tap to cycle meme cats with spring bounce!)
            var heroSlot = new GameObject("MemeHeroSlot");
            heroSlot.transform.SetParent(menuBox, false);
            heroSlot.AddComponent<RectTransform>();
            AddLayoutHeight(heroSlot, 430f);

            var haloObj = new GameObject("HeroGlow");
            haloObj.transform.SetParent(heroSlot.transform, false);
            var haloImg = haloObj.AddComponent<Image>();
            haloImg.sprite = ProceduralSprites.SoftGlow;
            haloImg.color = new Color(0.24f, 0.56f, 1.00f, 0.24f);
            haloImg.raycastTarget = false;
            var haloRt = haloObj.GetComponent<RectTransform>();
            haloRt.anchorMin = new Vector2(0.5f, 0.5f);
            haloRt.anchorMax = new Vector2(0.5f, 0.5f);
            haloRt.sizeDelta = new Vector2(520f, 520f);

            _menuHeroTier = _gm != null ? _gm.HighestUnlockedTier : 0;
            var heroObj = new GameObject("MenuMemeCat");
            heroObj.transform.SetParent(heroSlot.transform, false);
            _menuHeroImg = heroObj.AddComponent<Image>();
            _menuHeroImg.sprite = ProceduralSprites.GetCatSprite(CatCatalog.MergeTierCats[_menuHeroTier]);
            _menuHeroImg.preserveAspect = true;
            var heroRt = heroObj.GetComponent<RectTransform>();
            heroRt.anchorMin = new Vector2(0.5f, 0.5f);
            heroRt.anchorMax = new Vector2(0.5f, 0.5f);
            heroRt.sizeDelta = new Vector2(390f, 390f);

            var heroSpring = heroObj.AddComponent<UIButtonSpring>();
            var heroBtn = heroObj.AddComponent<Button>();
            heroBtn.targetGraphic = _menuHeroImg;
            heroBtn.transition = Selectable.Transition.None;
            heroBtn.onClick.AddListener(() =>
            {
                _menuHeroTier = _gm != null ? _gm.HighestUnlockedTier : 0;
                heroSpring.Punch();
                ProceduralAudio.Instance?.PlayCatPreview(_menuHeroTier);
                HapticService.Trigger(HapticStrength.Light);
                ShowCatInfo(_menuHeroTier);
            });

            CreateSpacer(menuBox, 1f, 28f);

            // Primary ИГРАТЬ / PLAY Golden Amber 3D hero button (exact BUTTONS & INTERACTIVE STATES!)
            var playBtn = CreateChunkyButton(menuBox, Localization.Play.ToUpperInvariant(), HoneyGold, CaramelBorder, Color.white, 172f, () =>
            {
                _showLevelsOnMenu = false;
                _gm.StartGame();
            });
            var playTxt = playBtn.GetComponentInChildren<Text>();
            if (playTxt != null) { playTxt.fontSize = 62; playTxt.resizeTextMaxSize = 64; }

            // 2 glossy 3D capsule buttons side-by-side below PLAY (Lavender Levels + Neon Cyan Companions)
            var secondaryRow = CreateHBox(menuBox, "MenuSecondaryRow", 20f, 140f);
            var tutBtn = CreateChunkyButton(secondaryRow, Localization.Tutorial, LavenderAccent, CaramelBorder, Color.white, 140f, OpenLevelSelect);
            AddFlexibleWidth(tutBtn.gameObject, 1f);
            var compBtn = CreateChunkyButton(secondaryRow, Localization.MyCompanions, MintAccent, CaramelBorder, Color.white, 140f, OpenCompanionPopup);
            AddFlexibleWidth(compBtn.gameObject, 1f);
            // One shared row, so the menu is no taller than with the boost shop alone.
            var extrasRow = CreateHBox(menuBox, "MenuExtrasRow", 20f, 120f);
            var shopBtn = CreateChunkyButton(extrasRow, Localization.BoostShop, SunsetCoral, CaramelBorder, Color.white, 120f, OpenShop);
            AddFlexibleWidth(shopBtn.gameObject, 1f);
            BuildLeaderboardButton(extrasRow);

            CreateSpacer(menuBox, 0.3f, 12f);

            RefreshPortraits();
        }

        private void AddCozyBackdrop(GameObject panel)
        {
            if (ProceduralSprites.CozyBackground != null)
            {
                var bgImg = panel.AddComponent<Image>();
                bgImg.sprite = ProceduralSprites.CozyBackground;
                bgImg.preserveAspect = false;
            }
            else
            {
                var bgImg = panel.AddComponent<Image>();
                bgImg.color = new Color(0.08f, 0.09f, 0.13f, 1f);
            }
        }

        // ================= CLEAN MINIMALIST HUD =================

        private void BuildHudPanel()
        {
            _hudPanel = CreateFullScreenPanel("HudPanel", Color.clear);

            // ================= 1. TOP HUD BAR (236px + top notch bleed, true HIG sizes!) =================
            var topBarBg = new GameObject("TopHudSurface");
            topBarBg.transform.SetParent(_hudPanel.transform, false);
            var topBgImg = topBarBg.AddComponent<Image>();
            topBgImg.color = new Color(0.106f, 0.137f, 0.282f, 0.96f); // Card Dark Navy #1B2348
            topBgImg.raycastTarget = true;
            var topBgRt = topBarBg.GetComponent<RectTransform>();
            topBgRt.anchorMin = new Vector2(0f, 1f);
            topBgRt.anchorMax = new Vector2(1f, 1f);
            topBgRt.pivot = new Vector2(0.5f, 1f);
            topBgRt.offsetMin = new Vector2(0f, -CatMergeGame.TopHudCanvasHeight);
            topBgRt.offsetMax = new Vector2(0f, 240f);

            var topDivider = new GameObject("TopHudDivider");
            topDivider.transform.SetParent(topBarBg.transform, false);
            var topDivImg = topDivider.AddComponent<Image>();
            topDivImg.color = new Color(0.22f, 0.29f, 0.56f, 0.96f);
            topDivImg.raycastTarget = false;
            var tdRt = topDivider.GetComponent<RectTransform>();
            tdRt.anchorMin = new Vector2(0f, 0f);
            tdRt.anchorMax = new Vector2(1f, 0f);
            tdRt.pivot = new Vector2(0.5f, 0f);
            tdRt.anchoredPosition = Vector2.zero;
            tdRt.sizeDelta = new Vector2(0f, 4f);

            // Left: Large HIG 48pt (132x132px) Circular Back button
            var backBtn = CreateCircleIconButton(_hudPanel.transform, "circle_btn_dark", "icon_back", 132f, 64f, () => _gm.OpenMainMenu());
            var backRt = backBtn.GetComponent<RectTransform>();
            backRt.anchorMin = new Vector2(0f, 1f);
            backRt.anchorMax = new Vector2(0f, 1f);
            backRt.pivot = new Vector2(0f, 1f);
            backRt.anchoredPosition = new Vector2(24f, -48f);

            // Center: Huge Design System 48pt (112px) Score Number + large 3D Amber Best Score pill (316x76px)
            _scoreText = CreateText(_hudPanel.transform, "0", 112, FontStyle.Bold, Color.white);
            _scoreText.alignment = TextAnchor.MiddleCenter;
            _scoreText.resizeTextForBestFit = true;
            _scoreText.resizeTextMinSize = 72;
            _scoreText.resizeTextMaxSize = 112;
            AnchorTopCentered(_scoreText.rectTransform, 480f, 14f, 118f);

            var bestPill = CreateDesignPillSurface(_hudPanel.transform, "pill_amber", 76f);
            CenterWidthTop(bestPill.transform, 316f, 138f, 76f);
            var bestStarObj = new GameObject("StarMedal");
            bestStarObj.transform.SetParent(bestPill.transform, false);
            var bestStarImg = bestStarObj.AddComponent<Image>();
            bestStarImg.sprite = ProceduralSprites.GetUiSprite("icon_star_badge");
            bestStarImg.preserveAspect = true;
            bestStarImg.raycastTarget = false;
            var bsRt = bestStarObj.GetComponent<RectTransform>();
            bsRt.anchorMin = new Vector2(0f, 0.5f);
            bsRt.anchorMax = new Vector2(0f, 0.5f);
            bsRt.pivot = new Vector2(0f, 0.5f);
            bsRt.anchoredPosition = new Vector2(14f, 0f);
            bsRt.sizeDelta = new Vector2(52f, 52f);

            _hudBestText = CreateText(bestPill.transform, _gm.BestScore.ToString(), 44, FontStyle.Bold, Color.white);
            _hudBestText.alignment = TextAnchor.MiddleCenter;
            _hudBestText.resizeTextForBestFit = true;
            _hudBestText.resizeTextMinSize = 32;
            _hudBestText.resizeTextMaxSize = 44;
            var hbShadow = _hudBestText.gameObject.AddComponent<Shadow>();
            hbShadow.effectColor = new Color(0.45f, 0.20f, 0.02f, 0.55f);
            hbShadow.effectDistance = new Vector2(0f, -2f);
            var hbRt = _hudBestText.rectTransform;
            hbRt.anchorMin = new Vector2(0f, 0f);
            hbRt.anchorMax = new Vector2(1f, 1f);
            hbRt.offsetMin = new Vector2(68f, 0f);
            hbRt.offsetMax = new Vector2(-18f, 0f);

            // Right: Large readable Timer Capsule (272x98px, 46px bold digits + 46px stopwatch icon)
            var timerPill = CreateDesignPillSurface(_hudPanel.transform, "pill_hud_dark", 98f);
            var tpRt = timerPill.GetComponent<RectTransform>();
            tpRt.anchorMin = new Vector2(1f, 1f);
            tpRt.anchorMax = new Vector2(1f, 1f);
            tpRt.pivot = new Vector2(1f, 1f);
            tpRt.anchoredPosition = new Vector2(-24f, -66f);
            tpRt.sizeDelta = new Vector2(272f, 98f);

            var clockObj = new GameObject("ClockIcon");
            clockObj.transform.SetParent(timerPill.transform, false);
            var clockImg = clockObj.AddComponent<Image>();
            clockImg.sprite = ProceduralSprites.GetUiSprite("icon_clock");
            clockImg.preserveAspect = true;
            clockImg.raycastTarget = false;
            var clkRt = clockObj.GetComponent<RectTransform>();
            clkRt.anchorMin = new Vector2(0f, 0.5f);
            clkRt.anchorMax = new Vector2(0f, 0.5f);
            clkRt.pivot = new Vector2(0f, 0.5f);
            clkRt.anchoredPosition = new Vector2(22f, 0f);
            clkRt.sizeDelta = new Vector2(46f, 46f);

            _timerText = CreateText(timerPill.transform, "00:00", 46, FontStyle.Bold, new Color(0.92f, 0.96f, 1.00f, 1f));
            _timerText.alignment = TextAnchor.MiddleCenter;
            var tmrRt = _timerText.rectTransform;
            tmrRt.anchorMin = new Vector2(0f, 0f);
            tmrRt.anchorMax = new Vector2(1f, 1f);
            tmrRt.offsetMin = new Vector2(72f, 0f);
            tmrRt.offsetMax = new Vector2(-18f, 0f);

            // ================= 2. DROP ZONE OVERLAYS: Top-Right "ДАЛЕЕ [🐱]", Wavy Danger Label, XP Level Bar =================
            var nextTopBadge = CreateDesignPillSurface(_hudPanel.transform, "pill_hud_dark", 108f);
            var ntbRt = nextTopBadge.GetComponent<RectTransform>();
            ntbRt.anchorMin = new Vector2(1f, 1f);
            ntbRt.anchorMax = new Vector2(1f, 1f);
            ntbRt.pivot = new Vector2(1f, 1f);
            ntbRt.anchoredPosition = new Vector2(-24f, -(CatMergeGame.TopHudCanvasHeight + 18f));
            ntbRt.sizeDelta = new Vector2(254f, 108f);

            var nextTopLbl = CreateText(nextTopBadge.transform, Localization.IsRussian ? "ДАЛЕЕ" : "NEXT", 32, FontStyle.Bold, CocoaMuted);
            nextTopLbl.alignment = TextAnchor.MiddleLeft;
            var ntlRt = nextTopLbl.rectTransform;
            ntlRt.anchorMin = new Vector2(0f, 0f);
            ntlRt.anchorMax = new Vector2(1f, 1f);
            ntlRt.offsetMin = new Vector2(24f, 0f);
            ntlRt.offsetMax = new Vector2(-114f, 0f);

            var nextTopCircle = new GameObject("NextCatRing");
            nextTopCircle.transform.SetParent(nextTopBadge.transform, false);
            var ntcImg = nextTopCircle.AddComponent<Image>();
            ntcImg.sprite = ProceduralSprites.GetUiSprite("circle_btn_indigo");
            ntcImg.preserveAspect = true;
            ntcImg.raycastTarget = false;
            var ntcRt = nextTopCircle.GetComponent<RectTransform>();
            ntcRt.anchorMin = new Vector2(1f, 0.5f);
            ntcRt.anchorMax = new Vector2(1f, 0.5f);
            ntcRt.pivot = new Vector2(1f, 0.5f);
            ntcRt.anchoredPosition = new Vector2(-10f, 0f);
            ntcRt.sizeDelta = new Vector2(88f, 88f);

            var nextImgObj = new GameObject("NextCatImg");
            nextImgObj.transform.SetParent(nextTopCircle.transform, false);
            _nextCatPreviewImg = nextImgObj.AddComponent<Image>();
            _nextCatPreviewImg.preserveAspect = true;
            _nextCatPreviewImg.raycastTarget = false;
            Stretch(_nextCatPreviewImg.rectTransform, 0.11f, 0.11f, 0.89f, 0.89f);

            // Danger Line label dynamically synced right under the wavy Coral Danger Line!
            var dangerLbl = CreateText(
                _hudPanel.transform,
                Localization.IsRussian ? "ЛИНИЯ ПЕРЕПОЛНЕНИЯ\n(DANGER LINE)" : "DANGER LINE",
                30,
                FontStyle.Bold,
                new Color(0.98f, 0.34f, 0.45f, 0.82f)
            );
            dangerLbl.alignment = TextAnchor.UpperLeft;
            _dangerLabelRect = dangerLbl.rectTransform;
            _dangerLabelRect.anchorMin = new Vector2(0f, 0.5f);
            _dangerLabelRect.anchorMax = new Vector2(0f, 0.5f);
            _dangerLabelRect.pivot = new Vector2(0f, 1f);
            _dangerLabelRect.anchoredPosition = new Vector2(28f, 360f);
            _dangerLabelRect.sizeDelta = new Vector2(540f, 78f);

            // ШКАЛА ОПЫТА / LEVEL PROGRESS Bar (label cleanly ABOVE glowing white-tipped pill_xp_fill + 3D gold star!)
            var levelBarWrap = new GameObject("LevelScoreBar");
            levelBarWrap.transform.SetParent(_hudPanel.transform, false);
            var lbwRt = levelBarWrap.AddComponent<RectTransform>();
            lbwRt.anchorMin = new Vector2(0f, 1f);
            lbwRt.anchorMax = new Vector2(0f, 1f);
            lbwRt.pivot = new Vector2(0f, 1f);
            lbwRt.anchoredPosition = new Vector2(24f, -(CatMergeGame.TopHudCanvasHeight + 14f));
            lbwRt.sizeDelta = new Vector2(752f, 118f);
            _levelScoreBarObj = levelBarWrap;

            _objectiveText = CreateText(levelBarWrap.transform, Localization.EndlessMode, 30, FontStyle.Bold, new Color(0.86f, 0.91f, 1.00f, 0.96f));
            _objectiveText.alignment = TextAnchor.LowerLeft;
            _objectiveText.resizeTextForBestFit = true;
            _objectiveText.resizeTextMinSize = 22;
            _objectiveText.resizeTextMaxSize = 30;
            var otRt = _objectiveText.rectTransform;
            otRt.anchorMin = new Vector2(0f, 1f);
            otRt.anchorMax = new Vector2(1f, 1f);
            otRt.pivot = new Vector2(0.5f, 1f);
            otRt.anchoredPosition = new Vector2(0f, 0f);
            otRt.sizeDelta = new Vector2(-56f, 44f);
            otRt.offsetMin = new Vector2(56f, -44f);
            otRt.offsetMax = new Vector2(0f, 0f);

            var trackObj = CreateDesignPillSurface(levelBarWrap.transform, "pill_hud_dark", 52f);
            var trkRt = trackObj.GetComponent<RectTransform>();
            trkRt.anchorMin = new Vector2(0f, 0f);
            trkRt.anchorMax = new Vector2(1f, 0f);
            trkRt.pivot = new Vector2(0.5f, 0f);
            trkRt.offsetMin = new Vector2(38f, 10f);
            trkRt.offsetMax = new Vector2(0f, 62f);

            var fillObj = CreateDesignPillSurface(trackObj.transform, "pill_xp_fill", 38f);
            _levelProgressFill = fillObj.GetComponent<RectTransform>();
            _levelProgressFill.anchorMin = new Vector2(0f, 0f);
            _levelProgressFill.anchorMax = new Vector2(0.45f, 1f);
            _levelProgressFill.offsetMin = new Vector2(28f, 7f);
            _levelProgressFill.offsetMax = new Vector2(-6f, -7f);

            var lvlStarObj = new GameObject("LevelStarBadge");
            lvlStarObj.transform.SetParent(levelBarWrap.transform, false);
            var lvlStarImg = lvlStarObj.AddComponent<Image>();
            lvlStarImg.sprite = ProceduralSprites.GetUiSprite("star_gold_3d");
            lvlStarImg.preserveAspect = true;
            lvlStarImg.raycastTarget = false;
            var lsRt = lvlStarObj.GetComponent<RectTransform>();
            lsRt.anchorMin = new Vector2(0f, 0f);
            lsRt.anchorMax = new Vector2(0f, 0f);
            lsRt.pivot = new Vector2(0f, 0.5f);
            lsRt.anchoredPosition = new Vector2(-2f, 36f);
            lsRt.sizeDelta = new Vector2(84f, 84f);

            _toastText = CreateText(_hudPanel.transform, "", 46, FontStyle.Bold, MintAccent);
            AnchorTopCentered(_toastText.rectTransform, 940f, CatMergeGame.TopHudCanvasHeight + 226f, 64f);

            // Level hint card cleanly positioned right above Bottom Booster Deck (never overlapping preview cat!)
            var hintObj = CreateDesignPillSurface(_hudPanel.transform, "pill_badge_gold", 92f);
            CenterWidthBottom(hintObj, 940f, CatMergeGame.BottomPanelCanvasHeight + 22f, 92f);
            _hintText = CreateText(hintObj.transform, "", 34, FontStyle.Bold, Color.white);
            _hintText.resizeTextForBestFit = true;
            _hintText.resizeTextMinSize = 26;
            _hintText.resizeTextMaxSize = 38;
            Stretch(_hintText.rectTransform, 0.05f, 0.06f, 0.95f, 1f);
            _hintCard = hintObj;
            _hintCard.SetActive(false);

            // ================= 3. BOTTOM BOOSTER DECK (Card Dark Navy #1B2348 + Bottom-Left Pause || + 11 Cats) =================
            var bottomPanel = new GameObject("BottomBoosterPanel");
            bottomPanel.transform.SetParent(_hudPanel.transform, false);
            var bpImg = bottomPanel.AddComponent<Image>();
            bpImg.color = new Color(0.106f, 0.137f, 0.282f, 0.98f); // Card Dark Navy #1B2348
            bpImg.raycastTarget = true;
            var bpRt = bottomPanel.GetComponent<RectTransform>();
            bpRt.anchorMin = new Vector2(0f, 0f);
            bpRt.anchorMax = new Vector2(1f, 0f);
            bpRt.pivot = new Vector2(0.5f, 0f);
            bpRt.offsetMin = new Vector2(0f, -240f);
            bpRt.offsetMax = new Vector2(0f, CatMergeGame.BottomPanelCanvasHeight);

            var bpBorder = new GameObject("BottomPanelBorder");
            bpBorder.transform.SetParent(bottomPanel.transform, false);
            var bpbImg = bpBorder.AddComponent<Image>();
            bpbImg.color = new Color(0.22f, 0.29f, 0.56f, 0.98f);
            bpbImg.raycastTarget = false;
            var bpbRt = bpBorder.GetComponent<RectTransform>();
            bpbRt.anchorMin = new Vector2(0f, 1f);
            bpbRt.anchorMax = new Vector2(1f, 1f);
            bpbRt.pivot = new Vector2(0.5f, 1f);
            bpbRt.anchoredPosition = Vector2.zero;
            bpbRt.sizeDelta = new Vector2(0f, 4f);

            // Compact circular action-icon row above Evolution Card: [|| Pause] on left, [Remove] [Shake] on right (zero text!)
            var compactActionBar = new GameObject("CompactActionIconBar");
            compactActionBar.transform.SetParent(_hudPanel.transform, false);
            var cabRt = compactActionBar.AddComponent<RectTransform>();
            CenterWidthBottom(compactActionBar, 1012f, 236f, 104f);

            var pauseBtn = CreateCircleIconButton(compactActionBar.transform, "circle_btn_dark", "icon_pause", 102f, 44f, () => _gm.SetPaused(true));
            var pbRt = pauseBtn.GetComponent<RectTransform>();
            pbRt.anchorMin = new Vector2(0f, 0.5f);
            pbRt.anchorMax = new Vector2(0f, 0.5f);
            pbRt.pivot = new Vector2(0f, 0.5f);
            pbRt.anchoredPosition = Vector2.zero;

            var removeBtn = CreateCompactActionCircleButton(
                compactActionBar.transform,
                "circle_coral",
                "circle_coral_pressed",
                "icon_action_remove",
                102f,
                () => _mergeGame?.ToggleRemoveMode(),
                out _removeBtnImage,
                out _removeBtnIcon,
                out _removeBtnText
            );
            var rbRt = removeBtn.GetComponent<RectTransform>();
            rbRt.anchorMin = new Vector2(1f, 0.5f);
            rbRt.anchorMax = new Vector2(1f, 0.5f);
            rbRt.pivot = new Vector2(1f, 0.5f);
            rbRt.anchoredPosition = new Vector2(-124f, 0f);

            var shakeBtn = CreateCompactActionCircleButton(
                compactActionBar.transform,
                "circle_cyan",
                "circle_cyan_pressed",
                "icon_action_shake",
                102f,
                () => _mergeGame?.UseShake(),
                out _shakeBtnImage,
                out _shakeBtnIcon,
                out _shakeBtnText
            );
            var sbRt = shakeBtn.GetComponent<RectTransform>();
            sbRt.anchorMin = new Vector2(1f, 0.5f);
            sbRt.anchorMax = new Vector2(1f, 0.5f);
            sbRt.pivot = new Vector2(1f, 0.5f);
            sbRt.anchoredPosition = Vector2.zero;

            // Lower row inside Booster Deck: Full-width centered 2-row 11-Cat Wrapping Progression Strip
            BuildEvolutionCards();

            // Bold Gold-Rimmed Onboarding Banner
            var onbCard = CreateDesignPillSurface(_hudPanel.transform, "pill_badge_gold", 96f);
            CenterWidthBottom(onbCard, 940f, CatMergeGame.BottomPanelCanvasHeight + 18f, 96f);
            var onbTxt = CreateText(onbCard.transform, Localization.OnboardingHint, 38, FontStyle.Bold, Color.white);
            Stretch(onbTxt.rectTransform, 0.05f, 0.06f, 0.95f, 1f);
            _onboardingBanner = onbCard;
            _onboardingBanner.SetActive(false);
        }

        private void BuildEvolutionCards()
        {
            // Full-width centered 1012x216 2-Row Continuous Wrapping Progression Arrow Card
            var evoCard = new GameObject("EvoSnakeArrowCard");
            evoCard.transform.SetParent(_hudPanel.transform, false);
            var evoImg = evoCard.AddComponent<Image>();
            evoImg.sprite = ProceduralSprites.GetUiSprite("evo_snake_arrow");
            evoImg.type = Image.Type.Simple;
            evoImg.preserveAspect = true;
            evoImg.color = Color.white;
            evoImg.raycastTarget = false;
            CenterWidthBottom(evoCard, 1012f, 10f, 216f);

            int count = CatCatalog.MergeTierCats.Length;
            _evolutionHighlightRings = new Image[count];
            _evolutionCatPortraits = new Image[count];
            _evolutionLockLabels = new GameObject[count];

            // Top row (left -> right): tiers 0..5 at x = 76, 232, 388, 544, 700, 856, yFromTop = 58
            float[] topXs = { 76f, 232f, 388f, 544f, 700f, 856f };
            for (int i = 0; i < 6 && i < count; i++)
                CreateEvoPinnedSlot(evoCard.transform, i, topXs[i], 58f, 84f);

            // Bottom row (right -> left following the wrapping U-turn arrow into final golden Mega-Cat at x = 92):
            // tiers 6..10 at x = 856, 670, 484, 298, 92, yFromTop = 158
            float[] botXs = { 856f, 670f, 484f, 298f, 92f };
            for (int j = 0; j < 5 && (6 + j) < count; j++)
            {
                int tierIdx = 6 + j;
                float diameter = tierIdx == 10 ? 90f : 84f;
                CreateEvoPinnedSlot(evoCard.transform, tierIdx, botXs[j], 158f, diameter);
            }

            RefreshEvolutionUnlockVisuals();
        }

        private void CreateEvoPinnedSlot(Transform cardTransform, int tierIndex, float xFromLeft, float yFromTop, float diameter)
        {
            var catSkin = CatCatalog.MergeTierCats[tierIndex];

            var slot = new GameObject($"Evo_{tierIndex}");
            slot.transform.SetParent(cardTransform, false);
            var ring = slot.AddComponent<Image>();
            ring.sprite = ProceduralSprites.GetUiSprite(tierIndex == 10 ? "circle_btn_gold" : "circle_btn_dark");
            ring.preserveAspect = true;
            ring.color = Color.white;
            ring.raycastTarget = true;
            _evolutionHighlightRings[tierIndex] = ring;

            var rt = slot.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(xFromLeft, -yFromTop);
            rt.sizeDelta = new Vector2(diameter, diameter);

            var catImgObj = new GameObject("Cat");
            catImgObj.transform.SetParent(slot.transform, false);
            var img = catImgObj.AddComponent<Image>();
            img.sprite = ProceduralSprites.GetCatSprite(catSkin);
            img.preserveAspect = true;
            img.raycastTarget = false;
            Stretch(img.rectTransform, 0.10f, 0.10f, 0.90f, 0.90f);
            _evolutionCatPortraits[tierIndex] = img;

            var lockTxt = CreateText(slot.transform, "?", 38, FontStyle.Bold, new Color(0.56f, 0.66f, 0.88f, 0.95f));
            lockTxt.raycastTarget = false;
            Stretch(lockTxt.rectTransform, 0f, 0f, 1f, 1f);
            _evolutionLockLabels[tierIndex] = lockTxt.gameObject;

            int capturedTier = tierIndex;
            slot.AddComponent<UIButtonSpring>();
            var slotBtn = slot.AddComponent<Button>();
            slotBtn.targetGraphic = ring;
            slotBtn.transition = Selectable.Transition.None;
            slotBtn.onClick.AddListener(() =>
            {
                if (_gm != null && !_gm.IsMemeTierUnlocked(capturedTier))
                {
                    HapticService.Trigger(HapticStrength.Light);
                    _gm.ShowToast(Localization.IsRussian
                        ? "Сначала открой этого кота в игре!"
                        : "Merge up to this cat to unlock its meme!");
                    return;
                }
                ProceduralAudio.Instance?.PlayCatPreview(capturedTier);
                HapticService.Trigger(HapticStrength.Light);
                ShowCatInfo(capturedTier);
            });
        }

        private void HandleMemeTierUnlocked(int _)
        {
            RefreshPortraits();
            RefreshEvolutionUnlockVisuals();
        }

        private void RefreshEvolutionUnlockVisuals()
        {
            if (_evolutionCatPortraits == null) return;
            for (int i = 0; i < _evolutionCatPortraits.Length; i++)
            {
                bool unlocked = _gm == null || _gm.IsMemeTierUnlocked(i);
                if (_evolutionCatPortraits[i] != null)
                    _evolutionCatPortraits[i].color = unlocked ? Color.white : new Color(0.05f, 0.07f, 0.16f, 0.95f);
                if (_evolutionLockLabels != null && i < _evolutionLockLabels.Length && _evolutionLockLabels[i] != null)
                    _evolutionLockLabels[i].SetActive(!unlocked);
            }
        }

        // ================= PAUSE, SETTINGS & RESET POPUPS =================

        private void BuildPausePopup()
        {
            _pausePopup = CreateFullScreenPanel("PausePopup", new Color(0.04f, 0.05f, 0.08f, 0.78f));
            var card = CreateCenteredCard(_pausePopup.transform, 800f, 960f);

            var box = CreateVBox(card.transform, "PauseBox", 28f, new RectOffset(38, 38, 36, 34));
            Stretch(box, 0f, 0f, 1f, 1f);
            box.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;

            var title = CreateText(box, Localization.Pause, 60, FontStyle.Bold, CocoaText);
            AddLayoutHeight(title.gameObject, 84f);

            CreateChunkyButton(box, Localization.Resume, CoralPrimary, new Color(0.14f, 0.33f, 0.72f, 1f), Color.white, 128f, () => _gm.SetPaused(false));
            CreateChunkyButton(box, Localization.Restart, HoneyGold, new Color(0.68f, 0.40f, 0.02f, 1f), DarkInk, 120f, () => _gm.RestartCurrent());
            CreateChunkyButton(box, Localization.Settings, MintAccent, new Color(0.04f, 0.48f, 0.34f, 1f), Color.white, 120f, OpenSettings);
            CreateChunkyButton(box, Localization.MainMenu, CreamSoft, CaramelBorder, CocoaText, 120f, () =>
            {
                _showLevelsOnMenu = false;
                _gm.OpenMainMenu();
            });

            _pausePopup.SetActive(false);
        }

        private void BuildSettingsPopup()
        {
            _settingsPopup = CreateFullScreenPanel("SettingsPopup", new Color(0.04f, 0.05f, 0.08f, 0.78f));
            var card = CreateCenteredCard(_settingsPopup.transform, 1040f, 940f);

            var box = CreateVBox(card.transform, "SettingsBox", 26f, new RectOffset(34, 34, 28, 26));
            Stretch(box, 0f, 0f, 1f, 1f);
            box.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;

            var header = CreateHBox(box, "SetHeader", 24f, 112f);
            var title = CreateText(header, Localization.Settings, 54, FontStyle.Bold, CocoaText);
            title.alignment = TextAnchor.MiddleLeft;
            AddFlexibleWidth(title.gameObject, 1f);
            AddLayoutHeight(title.gameObject, 88f);

            var closeBtn = CreateSquircleIconButton(header, "icon_close", 112f, 52f, () => _settingsPopup.SetActive(false));
            AddLayoutWidth(closeBtn.gameObject, 112f);

            var soundBtn = CreateChunkyButton(box, "", CreamSoft, CaramelBorder, CocoaText, 112f, () =>
            {
                _gm.IsMuted = !_gm.IsMuted;
                RefreshSettingsLabels();
            });
            _settingsSoundText = soundBtn.GetComponentInChildren<Text>();

            var musicBtn = CreateChunkyButton(box, "", CreamSoft, CaramelBorder, CocoaText, 112f, () =>
            {
                _gm.MusicEnabled = !_gm.MusicEnabled;
                RefreshSettingsLabels();
            });
            _settingsMusicText = musicBtn.GetComponentInChildren<Text>();

            var hapBtn = CreateChunkyButton(box, "", CreamSoft, CaramelBorder, CocoaText, 112f, () =>
            {
                _gm.HapticsEnabled = !_gm.HapticsEnabled;
                RefreshSettingsLabels();
            });
            _settingsHapticsText = hapBtn.GetComponentInChildren<Text>();

            var langBtn = CreateChunkyButton(box, "", HoneyGold, new Color(0.68f, 0.40f, 0.02f, 1f), DarkInk, 116f, () =>
            {
                Localization.ToggleLanguage();
            });
            _settingsLangText = langBtn.GetComponentInChildren<Text>();

            CreateChunkyButton(box, Localization.PrivacyPolicy, CreamSoft, CaramelBorder, CocoaText, 110f, TelemetryService.OpenPrivacyPolicy);
            CreateChunkyButton(box, Localization.ResetProgress, new Color(0.82f, 0.18f, 0.22f, 1f), new Color(0.55f, 0.10f, 0.14f, 1f), Color.white, 110f, () =>
            {
                _resetConfirmPopup.SetActive(true);
            });

            RefreshSettingsLabels();
            _settingsPopup.SetActive(false);
        }

        private void BuildResetConfirmPopup()
        {
            _resetConfirmPopup = CreateFullScreenPanel("ResetConfirmPopup", new Color(0.04f, 0.05f, 0.08f, 0.84f));
            var card = CreateCenteredCard(_resetConfirmPopup.transform, 420f, 880f);

            var box = CreateVBox(card.transform, "ConfirmBox", 20f, new RectOffset(36, 36, 36, 32));
            Stretch(box, 0f, 0f, 1f, 1f);
            box.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;

            var title = CreateText(box, Localization.ResetAllTitle, 52, FontStyle.Bold, CocoaText);
            AddLayoutHeight(title.gameObject, 78f);

            var desc = CreateText(box, Localization.ResetAllDesc, 36, FontStyle.Normal, CocoaMuted);
            AddLayoutHeight(desc.gameObject, 104f);

            var row = CreateHBox(box, "ConfirmRow", ButtonGap, 104f);
            var cancelBtn = CreateChunkyButton(row, Localization.Cancel, CreamSoft, CaramelBorder, CocoaText, 104f, () => _resetConfirmPopup.SetActive(false));
            AddFlexibleWidth(cancelBtn.gameObject, 1f);
            var okBtn = CreateChunkyButton(row, Localization.ResetConfirm, new Color(0.82f, 0.18f, 0.22f, 1f), new Color(0.55f, 0.10f, 0.14f, 1f), Color.white, 104f, () =>
            {
                _gm.ResetAllProgress();
                _resetConfirmPopup.SetActive(false);
                _settingsPopup.SetActive(false);
                _gm.OpenMainMenu();
            });
            AddFlexibleWidth(okBtn.gameObject, 1f);

            _resetConfirmPopup.SetActive(false);
        }

        // ================= LEVEL SELECT & COMPLETE =================

        private void BuildLevelSelectPanel()
        {
            _levelSelectPanel = CreateFullScreenPanel("LevelSelectPanel", Color.clear);
            AddCozyBackdrop(_levelSelectPanel);

            var col = CreateVBox(_levelSelectPanel.transform, "LevelCol", 24f, new RectOffset(0, 0, 12, 12));
            CenterWidth(col, 1000f, 0.02f, 0.98f);
            col.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;

            var header = CreateHBox(col, "Header", 24f, 116f);
            var backBtn = CreateCircleIconButton(header, "circle_btn_dark", "icon_back", 112f, 54f, CloseLevelSelect);
            var title = CreateText(header, Localization.LevelSelectTitle, 54, FontStyle.Bold, CocoaText);
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 34;
            title.resizeTextMaxSize = 54;
            AddFlexibleWidth(title.gameObject, 1f);
            AddLayoutHeight(title.gameObject, 92f);

            var info = CreateHBox(col, "Info", 24f, 116f);
            var coinsPill = CreatePillCard(info, CreamCard, 104f);
            AddFlexibleWidth(coinsPill, 1f);
            _levelCoinsText = CreateText(coinsPill.transform, Localization.PawCoinsLabel(_gm.PawCoins), 38, FontStyle.Bold, CocoaText);
            _levelCoinsText.alignment = TextAnchor.MiddleLeft;
            Stretch(_levelCoinsText.rectTransform, 0.06f, 0f, 0.94f, 1f);

            var shopBtn = CreateChunkyButton(info, "", HoneyGold, new Color(0.68f, 0.40f, 0.02f, 1f), DarkInk, 104f, TryBuyRemove);
            AddLayoutWidth(shopBtn.gameObject, 600f);
            _shopRemoveText = shopBtn.GetComponentInChildren<Text>();

            var gridObj = new GameObject("LevelGrid");
            gridObj.transform.SetParent(col, false);
            gridObj.AddComponent<RectTransform>();
            var gridLe = gridObj.AddComponent<LayoutElement>();
            gridLe.preferredHeight = 1370f;
            gridLe.minHeight = 1370f;
            gridLe.flexibleWidth = 1f;
            var grid = gridObj.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.cellSize = new Vector2(306f, 318f);
            grid.spacing = new Vector2(26f, 26f);
            grid.padding = new RectOffset(12, 12, 8, 8);
            grid.childAlignment = TextAnchor.UpperCenter;
            _levelGrid = gridObj.transform;

            RefreshLevelSelectStats();
            _levelSelectPanel.SetActive(false);
        }

        private void RebuildLevelGrid()
        {
            if (_levelGrid == null) return;
            for (int i = _levelGrid.childCount - 1; i >= 0; i--)
                DestroyImmediate(_levelGrid.GetChild(i).gameObject);

            int count = LevelCatalog.Count;
            for (int i = 0; i < count; i++)
            {
                var def = LevelCatalog.Get(i);
                bool unlocked = _gm.IsLevelUnlocked(i);
                int stars = _gm.GetLevelStars(i);

                var cardObj = new GameObject($"LevelCard_{i + 1}");
                cardObj.transform.SetParent(_levelGrid, false);
                var cardImg = cardObj.AddComponent<Image>();
                cardImg.sprite = ProceduralSprites.GetUiCard("card_navy");
                cardImg.type = Image.Type.Sliced;
                cardImg.color = unlocked ? Color.white : new Color(0.55f, 0.60f, 0.75f, 0.72f);

                var btn = cardObj.AddComponent<Button>();
                btn.targetGraphic = cardImg;
                btn.interactable = unlocked;
                int captured = i;
                btn.onClick.AddListener(() =>
                {
                    _showLevelsOnMenu = false;
                    _gm.StartLevel(captured);
                });

                var num = CreateText(cardObj.transform, Localization.LevelNumber(i + 1), 36, FontStyle.Bold, unlocked ? CoralPrimary : CocoaMuted);
                num.alignment = TextAnchor.UpperLeft;
                num.rectTransform.anchorMin = new Vector2(0.07f, 0.77f);
                num.rectTransform.anchorMax = new Vector2(0.93f, 0.95f);
                num.rectTransform.offsetMin = Vector2.zero;
                num.rectTransform.offsetMax = Vector2.zero;

                var nameTxt = CreateText(cardObj.transform, def != null ? def.Title : "", 44, FontStyle.Bold, unlocked ? CocoaText : CocoaMuted);
                nameTxt.resizeTextForBestFit = true;
                nameTxt.resizeTextMinSize = 24;
                nameTxt.resizeTextMaxSize = 44;
                nameTxt.rectTransform.anchorMin = new Vector2(0.07f, 0.50f);
                nameTxt.rectTransform.anchorMax = new Vector2(0.93f, 0.79f);
                nameTxt.rectTransform.offsetMin = Vector2.zero;
                nameTxt.rectTransform.offsetMax = Vector2.zero;

                var goalTxt = CreateText(cardObj.transform, def != null ? def.GoalText : "", 34, FontStyle.Normal, unlocked ? CocoaMuted : new Color(0.36f, 0.40f, 0.48f, 1f));
                goalTxt.resizeTextForBestFit = true;
                goalTxt.resizeTextMinSize = 20;
                goalTxt.resizeTextMaxSize = 34;
                goalTxt.rectTransform.anchorMin = new Vector2(0.07f, 0.25f);
                goalTxt.rectTransform.anchorMax = new Vector2(0.93f, 0.50f);
                goalTxt.rectTransform.offsetMin = Vector2.zero;
                goalTxt.rectTransform.offsetMax = Vector2.zero;

                if (unlocked)
                {
                    for (int s = 0; s < 3; s++)
                    {
                        var starObj = new GameObject($"Star_{s}");
                        starObj.transform.SetParent(cardObj.transform, false);
                        var si = starObj.AddComponent<Image>();
                        si.sprite = ProceduralSprites.GetUiSprite("star_gold_3d");
                        si.preserveAspect = true;
                        si.color = s < stars ? Color.white : new Color(0.32f, 0.38f, 0.56f, 0.40f);
                        si.raycastTarget = false;
                        var rt = si.rectTransform;
                        rt.anchorMin = new Vector2(0.5f, 0f);
                        rt.anchorMax = new Vector2(0.5f, 0f);
                        rt.pivot = new Vector2(0.5f, 0.5f);
                        rt.anchoredPosition = new Vector2((s - 1) * 64f, 44f);
                        rt.sizeDelta = new Vector2(58f, 58f);
                    }
                }
                else
                {
                    var lockTxt = CreateText(cardObj.transform, Localization.Locked, 36, FontStyle.Bold, CocoaMuted);
                    lockTxt.rectTransform.anchorMin = new Vector2(0.07f, 0.02f);
                    lockTxt.rectTransform.anchorMax = new Vector2(0.93f, 0.25f);
                    lockTxt.rectTransform.offsetMin = Vector2.zero;
                    lockTxt.rectTransform.offsetMax = Vector2.zero;
                }
            }
        }

        private void OpenLevelSelect()
        {
            if (_levelSelectPanel == null) return;
            _showLevelsOnMenu = true;
            RebuildLevelGrid();
            RefreshLevelSelectStats();
            if (_mainMenuPanel != null) _mainMenuPanel.SetActive(false);
            _levelSelectPanel.SetActive(true);
        }

        private void CloseLevelSelect()
        {
            _showLevelsOnMenu = false;
            if (_levelSelectPanel != null) _levelSelectPanel.SetActive(false);
            if (_mainMenuPanel != null) _mainMenuPanel.SetActive(true);
        }

        private void RefreshLevelSelectStats()
        {
            if (_levelCoinsText != null)
                _levelCoinsText.text = Localization.PawCoinsLabel(_gm.PawCoins);
            if (_shopRemoveText != null)
                _shopRemoveText.text = Localization.BuyRemove(SaveService.RemoveCostPawCoins);
        }

        private void TryBuyRemove()
        {
            if (!_gm.BuyRemoveCharge())
                ProceduralAudio.Instance?.PlayFail();
        }

        private void BuildLevelCompletePanel()
        {
            _levelCompletePanel = CreateFullScreenPanel("LevelCompletePanel", new Color(0.04f, 0.05f, 0.11f, 0.84f));
            var card = CreateCenteredCard(_levelCompletePanel.transform, 1040f, 880f);

            var box = CreateVBox(card.transform, "LevelCompleteBox", 16f, new RectOffset(42, 42, 38, 38));
            Stretch(box, 0f, 0f, 1f, 1f);
            box.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;

            // Gold-rimmed "УРОВЕНЬ ПОВЫШЕН! / LEVEL UP" header badge from MODALS, DIALOGS & POPUPS
            var lvlBadge = CreateDesignPillSurface(box, "pill_badge_gold", 86f);
            var lvlLe = lvlBadge.GetComponent<LayoutElement>() ?? lvlBadge.AddComponent<LayoutElement>();
            lvlLe.preferredWidth = 540f;
            var title = CreateText(lvlBadge.transform, Localization.LevelCompleteTitle.ToUpperInvariant(), 38, FontStyle.Bold, new Color(1.00f, 0.86f, 0.42f, 1f));
            Stretch(title.rectTransform, 0.06f, 0.06f, 0.94f, 1f);

            var starsRow = CreateHBox(box, "StarsRow", 16f, 152f);
            _lcStars = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                float sz = i == 1 ? 148f : 114f;
                var starObj = new GameObject($"CompleteStar_{i}");
                starObj.transform.SetParent(starsRow, false);
                var si = starObj.AddComponent<Image>();
                si.sprite = ProceduralSprites.GetUiSprite("star_gold_3d");
                si.preserveAspect = true;
                si.color = new Color(0.32f, 0.38f, 0.56f, 0.40f);
                si.raycastTarget = false;
                var le = starObj.AddComponent<LayoutElement>();
                le.preferredWidth = sz;
                le.minWidth = sz;
                le.preferredHeight = sz;
                le.minHeight = sz;
                le.flexibleWidth = 0f;
                _lcStars[i] = si;
            }

            _lcLevelName = CreateText(box, "", 48, FontStyle.Bold, Color.white);
            AddLayoutHeight(_lcLevelName.gameObject, 68f);

            _lcSummary = CreateText(box, "", 44, FontStyle.Bold, new Color(1.00f, 0.72f, 0.18f, 1f));
            AddLayoutHeight(_lcSummary.gameObject, 68f);

            _lcCoins = CreateText(box, "", 42, FontStyle.Bold, MintAccent);
            AddLayoutHeight(_lcCoins.gameObject, 60f);

            _lcNextButton = CreateChunkyButton(box, Localization.NextLevel.ToUpperInvariant(), HoneyGold, new Color(0.68f, 0.40f, 0.02f, 1f), Color.white, 130f, () =>
            {
                int next = _gm.CurrentLevelIndex + 1;
                if (next < LevelCatalog.Count) _gm.StartLevel(next);
            });
            _lcNextText = _lcNextButton.GetComponentInChildren<Text>();
            AddLayoutHeight(_lcNextButton.gameObject, 130f);

            var retryLc = CreateChunkyButton(box, Localization.Retry.ToUpperInvariant(), CoralPrimary, new Color(0.14f, 0.33f, 0.72f, 1f), Color.white, 118f, () => _gm.RestartCurrent());
            AddLayoutHeight(retryLc.gameObject, 118f);
            var backLc = CreateChunkyButton(box, Localization.BackToLevels.ToUpperInvariant(), CreamSoft, CaramelBorder, CocoaText, 114f, () =>
            {
                _showLevelsOnMenu = true;
                _gm.OpenMainMenu();
            });
            AddLayoutHeight(backLc.gameObject, 114f);

            _levelCompletePanel.SetActive(false);
        }

        private void HandleLevelCompleted(int levelIndex, int stars, int coins)
        {
            if (_lcStars != null)
            {
                for (int i = 0; i < _lcStars.Length; i++)
                {
                    if (_lcStars[i] == null) continue;
                    _lcStars[i].color = i < stars ? Color.white : new Color(0.32f, 0.38f, 0.56f, 0.40f);
                }
            }
            var def = LevelCatalog.Get(levelIndex);
            if (_lcLevelName != null)
                _lcLevelName.text = $"{Localization.LevelNumber(levelIndex + 1)} • {(def != null ? def.Title : "")}";
            if (_lcSummary != null)
                _lcSummary.text = Localization.ScoreLine(_gm.Score);
            if (_lcCoins != null)
                _lcCoins.text = coins > 0 ? Localization.CoinsEarned(coins) : "";
            bool hasNext = levelIndex + 1 < LevelCatalog.Count;
            if (_lcNextButton != null) _lcNextButton.gameObject.SetActive(hasNext);
            if (_lcNextText != null) _lcNextText.text = Localization.NextLevel;
            if (_levelCompletePanel != null) _levelCompletePanel.SetActive(true);
        }

        private void RefreshSkillLabels()
        {
            RefreshLevelSelectStats();
            if (_gm == null) return;
            RefreshShop();
            if (_removeBtnText != null)
                _removeBtnText.text = _gm.RemoveCharges.ToString();
            if (_shakeBtnText != null)
                _shakeBtnText.text = _gm.ShakeCharges.ToString();
        }

        private void OpenSettings()
        {
            RefreshSettingsLabels();
            _settingsPopup.SetActive(true);
        }

        private void RefreshSettingsLabels()
        {
            if (_settingsSoundText != null)
                _settingsSoundText.text = Localization.SoundSetting(!_gm.IsMuted);
            if (_settingsMusicText != null)
                _settingsMusicText.text = Localization.MusicSetting(_gm.MusicEnabled);
            if (_settingsHapticsText != null)
                _settingsHapticsText.text = Localization.HapticsSetting(_gm.HapticsEnabled);
            if (_settingsLangText != null)
                _settingsLangText.text = Localization.LanguageDisplayName;
            if (_menuMuteText != null)
                _menuMuteText.text = _gm.MusicEnabled ? "♪" : "✕";
        }

        private void HandlePauseChanged(bool paused)
        {
            if (_pausePopup != null)
                _pausePopup.SetActive(paused && !_gm.SecondChanceOffered);
            RefreshSecondChancePopup();
            if (!paused && _settingsPopup != null && _gm.State == GameState.Playing)
                _settingsPopup.SetActive(false);
        }

        private void HandleLanguageChanged(AppLanguage _)
        {
            bool keepSettingsOpen = _settingsPopup != null && _settingsPopup.activeSelf;
            bool keepLevelsOpen = _showLevelsOnMenu;

            // Destroy old canvas IMMEDIATELY so the new canvas builds cleanly with the new language & font!
            if (_canvas != null)
            {
                var oldCanvasObj = _canvas.gameObject;
                _canvas = null;
                _safeRoot = null;
                _levelGrid = null;
                _levelSelectPanel = null;
                _levelCompletePanel = null;
                DestroyImmediate(oldCanvasObj);
            }

            BuildCanvas();
            BuildMainMenuPanel();
            BuildHudPanel();
            BuildPausePopup();
            BuildSettingsPopup();
            BuildResetConfirmPopup();
            BuildGameOverPanel();
            BuildCatInfoPopup();
            BuildLevelSelectPanel();
            BuildLevelCompletePanel();
            BuildCompanionPopup();
            BuildShopPopup();
            BuildSecondChancePopup();
            BuildLeaderboardPopup();
            RebuildLevelGrid();
            _showLevelsOnMenu = keepLevelsOpen;

            HandleStateChanged(_gm.State);
            HandleScoreChanged(_gm.Score);
            RefreshSettingsLabels();
            RefreshSkillLabels();
            if (_mergeGame != null && _gm.State == GameState.Playing)
                HandleNextCatChanged(_mergeGame.QueuedTier);
            HandlePauseChanged(_gm.IsPaused);
            if (keepSettingsOpen && _settingsPopup != null) _settingsPopup.SetActive(true);
        }

        // ================= GAME OVER =================

        private void BuildGameOverPanel()
        {
            // Exact MODALS, DIALOGS & POPUPS -> ИГРА ОКОНЧЕНА / GAME OVER design!
            _gameOverPanel = CreateFullScreenPanel("GameOverPanel", new Color(0.04f, 0.05f, 0.11f, 0.84f));
            var card = CreateCenteredCard(_gameOverPanel.transform, 1060f, 880f);

            var box = CreateVBox(card.transform, "Box", 18f, new RectOffset(44, 44, 42, 42));
            Stretch(box, 0f, 0f, 1f, 1f);
            box.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;

            _gameOverTitleText = CreateText(box, Localization.IsRussian ? "ИГРА ОКОНЧЕНА" : "GAME OVER", 54, FontStyle.Bold, Color.white);
            _gameOverTitleText.resizeTextForBestFit = true;
            _gameOverTitleText.resizeTextMinSize = 36;
            _gameOverTitleText.resizeTextMaxSize = 54;
            AddLayoutHeight(_gameOverTitleText.gameObject, 68f);

            var subTitle = CreateText(box, "GAME OVER", 32, FontStyle.Bold, CocoaMuted);
            AddLayoutHeight(subTitle.gameObject, 38f);
            subTitle.gameObject.SetActive(Localization.IsRussian);

            // 3 Glowing 3D Golden Stars (center star larger & raised!)
            var starRow = CreateHBox(box, "GameOverStars", 12f, 168f);
            for (int s = 0; s < 3; s++)
            {
                float sz = s == 1 ? 156f : 118f;
                var stObj = new GameObject($"GoStar_{s}");
                stObj.transform.SetParent(starRow, false);
                var stImg = stObj.AddComponent<Image>();
                stImg.sprite = ProceduralSprites.GetUiSprite("star_gold_3d");
                stImg.preserveAspect = true;
                stImg.raycastTarget = false;
                AddLayoutWidth(stObj, sz);
                AddLayoutHeight(stObj, sz);
            }

            // Huge Golden Amber Score Number ("1290")
            _gameOverScoreBigText = CreateText(box, "0", 104, FontStyle.Bold, new Color(1.00f, 0.72f, 0.18f, 1f));
            AddLayoutHeight(_gameOverScoreBigText.gameObject, 114f);

            // Compact centered Gold-Rimmed "★ НОВЫЙ РЕКОРД!" Badge (460px wide, not stretched full-width!)
            var badgeRow = CreateHBox(box, "RecordBadgeRow", 0f, 80f);
            var badgePill = CreateDesignPillSurface(badgeRow, "pill_badge_gold", 80f);
            AddLayoutWidth(badgePill, 460f);
            AddLayoutHeight(badgePill, 80f);
            _gameOverRecordBadge = badgeRow.gameObject;
            _gameOverRecordBadgeText = CreateText(badgePill.transform, Localization.IsRussian ? "★ НОВЫЙ РЕКОРД!" : "★ NEW RECORD!", 36, FontStyle.Bold, new Color(1.00f, 0.84f, 0.36f, 1f));
            Stretch(_gameOverRecordBadgeText.rectTransform, 0.06f, 0.06f, 0.94f, 1f);

            _gameOverSummaryText = CreateText(box, "", 36, FontStyle.Bold, CocoaMuted);
            AddLayoutHeight(_gameOverSummaryText.gameObject, 96f);
            _gameOverSummaryText.resizeTextForBestFit = true;
            _gameOverSummaryText.resizeTextMinSize = 28;
            _gameOverSummaryText.resizeTextMaxSize = 36;

            // Primary Cobalt Blue "РЕСТАРТ / RESTART" + Dark Indigo "В МЕНЮ / MAIN MENU" (exact MODALS, DIALOGS & POPUPS!)
            string restartLbl = Localization.IsRussian ? "РЕСТАРТ" : "RESTART";
            CreateChunkyButton(box, restartLbl, CoralPrimary, CaramelBorder, Color.white, 134f, () => _gm.RestartCurrent());
            var secondary = CreateChunkyButton(box, Localization.MainMenu.ToUpperInvariant(), CreamSoft, CaramelBorder, CocoaText, 124f, () =>
            {
                if (_gm.IsLevelMode) _showLevelsOnMenu = true;
                else _showLevelsOnMenu = false;
                _gm.OpenMainMenu();
            });
            _gameOverSecondaryText = secondary.GetComponentInChildren<Text>();

            _gameOverPanel.SetActive(false);
        }

        // ================= CAT DETAIL POPUP =================

        private void BuildCatInfoPopup()
        {
            _catInfoPopup = CreateFullScreenPanel("CatInfoPopup", new Color(0.04f, 0.05f, 0.11f, 0.84f));
            var card = CreateCenteredCard(_catInfoPopup.transform, 1020f, 880f);

            // Top-right Close squircle (✕) cleanly above the golden portrait frame
            var closeX = CreateCircleIconButton(card.transform, "squircle_btn_indigo", "icon_close", 76f, 34f, () => _catInfoPopup.SetActive(false));
            var cxRect = closeX.GetComponent<RectTransform>();
            cxRect.anchorMin = new Vector2(1f, 1f);
            cxRect.anchorMax = new Vector2(1f, 1f);
            cxRect.pivot = new Vector2(1f, 1f);
            cxRect.anchoredPosition = new Vector2(-18f, -16f);

            var box = CreateVBox(card.transform, "CatInfoBox", 14f, new RectOffset(44, 44, 96, 34));
            Stretch(box, 0f, 0f, 1f, 1f);
            box.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;

            var portraitCard = CreatePillCard(box, CreamSoft, 340f);
            var pcImg = portraitCard.GetComponent<Image>();
            if (pcImg != null) pcImg.sprite = ProceduralSprites.GetUiCard("card_gold_reward");
            var portraitObj = new GameObject("CatInfoPortrait");
            portraitObj.transform.SetParent(portraitCard.transform, false);
            _catInfoPortrait = portraitObj.AddComponent<Image>();
            _catInfoPortrait.preserveAspect = true;
            _catInfoPortrait.raycastTarget = true;
            Stretch(_catInfoPortrait.rectTransform, 0.22f, 0.04f, 0.78f, 0.96f);
            var pSpring = portraitObj.AddComponent<UIButtonSpring>();
            var pBtn = portraitObj.AddComponent<Button>();
            pBtn.targetGraphic = _catInfoPortrait;
            pBtn.transition = Selectable.Transition.None;
            pBtn.onClick.AddListener(() =>
            {
                pSpring.Punch();
                ProceduralAudio.Instance?.PlayCatPreview(_activeCatInfoTier);
                HapticService.Trigger(HapticStrength.Light);
            });

            _catInfoName = CreateText(box, "", 68, FontStyle.Bold, CocoaText);
            _catInfoName.resizeTextForBestFit = true;
            _catInfoName.resizeTextMinSize = 44;
            _catInfoName.resizeTextMaxSize = 68;
            AddLayoutHeight(_catInfoName.gameObject, 90f);

            _catInfoRarity = CreateText(box, "", 44, FontStyle.Bold, CocoaText);
            AddLayoutHeight(_catInfoRarity.gameObject, 60f);

            _catInfoStage = CreateText(box, "", 38, FontStyle.Bold, CocoaMuted);
            AddLayoutHeight(_catInfoStage.gameObject, 54f);

            _catInfoDesc = CreateText(box, "", 38, FontStyle.Normal, CocoaText);
            AddLayoutHeight(_catInfoDesc.gameObject, 142f);
            _catInfoDesc.resizeTextForBestFit = true;
            _catInfoDesc.resizeTextMinSize = 26;
            _catInfoDesc.resizeTextMaxSize = 38;

            CreateChunkyButton(box, Localization.Close, CoralPrimary, new Color(0.14f, 0.33f, 0.72f, 1f), Color.white, 108f, () => _catInfoPopup.SetActive(false));

            _catInfoPopup.SetActive(false);
        }

        private void ShowCatInfo(int tierIndex)
        {
            if (_catInfoPopup == null) return;
            if (_gm != null && !_gm.IsMemeTierUnlocked(tierIndex)) return;
            int idx = Mathf.Clamp(tierIndex, 0, CatCatalog.MergeTierCats.Length - 1);
            _activeCatInfoTier = idx;
            var skin = CatCatalog.MergeTierCats[idx];
            if (_catInfoPortrait != null)
                _catInfoPortrait.sprite = ProceduralSprites.GetCatSprite(skin);
            if (_catInfoName != null)
                _catInfoName.text = skin.LocalizedName;
            if (_catInfoRarity != null)
            {
                _catInfoRarity.text = Localization.Rarity(skin.Rarity);
                _catInfoRarity.color = CatCatalog.GetRarityColor(skin.Rarity);
            }
            if (_catInfoStage != null)
                _catInfoStage.text = Localization.CatStage(idx + 1, CatCatalog.MergeTierCats.Length);
            if (_catInfoDesc != null)
                _catInfoDesc.text = skin.LocalizedDescription;
            _catInfoPopup.SetActive(true);
        }

        // ================= EVENTS =================

        private void ToggleMusic()
        {
            _gm.MusicEnabled = !_gm.MusicEnabled;
            RefreshSettingsLabels();
        }

        private void RefreshPortraits()
        {
            if (_gm == null) return;
            _menuHeroTier = _gm.HighestUnlockedTier;
            if (_menuHeroImg != null)
                _menuHeroImg.sprite = ProceduralSprites.GetCatSprite(CatCatalog.MergeTierCats[_menuHeroTier]);
            if (_menuBestText != null)
                _menuBestText.text = Localization.BestLine(_gm.BestScore);
            if (_hudBestText != null)
                _hudBestText.text = _gm.BestScore.ToString();
        }

        private void HandleStateChanged(GameState state)
        {
            if (state != GameState.MainMenu && _companionPopup != null)
                _companionPopup.SetActive(false);
            if (state != GameState.MainMenu && _shopPopup != null)
                _shopPopup.SetActive(false);
            if (state != GameState.MainMenu && _leaderboardPopup != null)
                _leaderboardPopup.SetActive(false);
            if (_mainMenuPanel != null) _mainMenuPanel.SetActive(state == GameState.MainMenu && !_showLevelsOnMenu);
            if (_levelSelectPanel != null) _levelSelectPanel.SetActive(state == GameState.MainMenu && _showLevelsOnMenu);
            if (_hudPanel != null) _hudPanel.SetActive(state == GameState.Playing);
            if (_gameOverPanel != null) _gameOverPanel.SetActive(state == GameState.GameOver);
            if (_levelCompletePanel != null) _levelCompletePanel.SetActive(state == GameState.LevelComplete);

            if (state != GameState.Playing && _pausePopup != null)
                _pausePopup.SetActive(false);
            if (state != GameState.Playing && _settingsPopup != null)
                _settingsPopup.SetActive(false);
            if (_catInfoPopup != null)
                _catInfoPopup.SetActive(false);
            if (state != GameState.Playing && _resetConfirmPopup != null)
                _resetConfirmPopup.SetActive(false);

            if (state == GameState.MainMenu)
            {
                RefreshPortraits();
                if (_showLevelsOnMenu)
                {
                    RebuildLevelGrid();
                    RefreshLevelSelectStats();
                }
            }
            else if (state == GameState.Playing)
            {
                RefreshPortraits();
                RefreshSkillLabels();
                RefreshEvolutionUnlockVisuals();
                if (_onboardingBanner != null)
                    _onboardingBanner.SetActive(!_gm.OnboardingCompleted);
                UpdateEvolutionRings(-1);
                if (_levelScoreBarObj != null)
                    _levelScoreBarObj.SetActive(_gm.IsLevelMode);
                RefreshHudDynamic();
            }
            else if (state == GameState.GameOver)
            {
                int bestTier = _mergeGame != null ? _mergeGame.HighestTierReached : 0;
                bestTier = Mathf.Clamp(bestTier, 0, CatCatalog.MergeTierCats.Length - 1);
                string bestCat = CatCatalog.MergeTierCats[bestTier].LocalizedName;
                if (_gameOverTitleText != null)
                {
                    string defaultGoTitle = Localization.IsRussian ? "ИГРА ОКОНЧЕНА" : Localization.GameOverTitle.ToUpperInvariant();
                    _gameOverTitleText.text = _gm.IsLevelMode ? Localization.LevelFailTitle.ToUpperInvariant() : defaultGoTitle;
                }
                if (_gameOverSecondaryText != null)
                    _gameOverSecondaryText.text = (_gm.IsLevelMode ? Localization.BackToLevels : Localization.MainMenu).ToUpperInvariant();
                if (_gameOverScoreBigText != null)
                    _gameOverScoreBigText.text = _gm.Score.ToString();
                if (_gameOverRecordBadge != null)
                {
                    bool isNewBest = !_gm.IsLevelMode && _gm.Score > 0 && _gm.Score >= _gm.BestScore;
                    _gameOverRecordBadge.SetActive(isNewBest);
                }
                if (_gameOverSummaryText != null)
                {
                    if (_gm.IsLevelMode && _gm.CurrentLevel != null)
                        _gameOverSummaryText.text = _gm.CurrentLevel.GoalText;
                    else
                        _gameOverSummaryText.text = $"{Localization.BestLine(_gm.BestScore)}\n{bestCat}";
                }
            }
        }

        private void HandleScoreChanged(int score)
        {
            if (_onboardingBanner != null)
                _onboardingBanner.SetActive(_gm.State == GameState.Playing && !_gm.OnboardingCompleted);
            if (_scoreText != null)
                _scoreText.text = score.ToString();
            if (_hudBestText != null)
                _hudBestText.text = _gm.BestScore.ToString();
            if (_menuBestText != null)
                _menuBestText.text = Localization.BestLine(_gm.BestScore);
        }

        private void UpdateEvolutionRings(int targetTier)
        {
            if (_evolutionHighlightRings == null) return;
            for (int i = 0; i < _evolutionHighlightRings.Length; i++)
            {
                if (_evolutionHighlightRings[i] == null) continue;
                string ringSpr = i == targetTier
                    ? "circle_btn_indigo"
                    : (i == _evolutionHighlightRings.Length - 1 ? "circle_btn_gold" : "circle_btn_dark");
                _evolutionHighlightRings[i].sprite = ProceduralSprites.GetUiSprite(ringSpr);
                _evolutionHighlightRings[i].color = Color.white;
            }
        }

        private void HandleToast(string message)
        {
            if (_toastText == null) return;
            _toastText.text = message;
            _toastTimer = 2.6f;
        }

        private void HandleNextCatChanged(int tier)
        {
            if (_nextCatPreviewImg == null) return;
            int idx = Mathf.Clamp(tier, 0, CatCatalog.MergeTierCats.Length - 1);
            _nextCatPreviewImg.sprite = ProceduralSprites.GetCatSprite(CatCatalog.MergeTierCats[idx]);
        }

        // ================= COZY UI FACTORY HELPERS =================

        private GameObject CreateFullScreenPanel(string name, Color bgColor)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(_safeRoot != null ? _safeRoot : _canvas.transform, false);
            var rect = obj.AddComponent<RectTransform>();
            Stretch(rect, 0f, 0f, 1f, 1f);

            if (bgColor.a > 0f)
            {
                var img = obj.AddComponent<Image>();
                img.color = bgColor;
            }
            return obj;
        }

        private static GameObject CreateCenteredCard(Transform parent, float height, float width = 0f)
        {
            var card = CreatePillCard(parent, CreamCard, height);
            var rect = card.GetComponent<RectTransform>();
            float resolvedWidth = width > 0f ? width : 880f;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(resolvedWidth, height);
            return card;
        }

        private static void CenterWidth(Transform target, float width, float anchorMinY, float anchorMaxY)
        {
            var rect = target.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, anchorMinY);
            rect.anchorMax = new Vector2(0.5f, anchorMaxY);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(-width * 0.5f, 0f);
            rect.offsetMax = new Vector2(width * 0.5f, 0f);
        }

        private static void CenterWidthTop(Transform target, float width, float offsetFromTop, float height)
        {
            var rect = target.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -offsetFromTop);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void CenterWidthBottom(GameObject target, float width, float offsetFromBottom, float height)
        {
            var rect = target.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, offsetFromBottom);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void AnchorTopCentered(RectTransform rect, float width, float offsetFromTop, float height)
        {
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -offsetFromTop);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void CreateSpacer(Transform parent, float flexibleHeight, float preferredHeight = 0f)
        {
            var obj = new GameObject("Spacer");
            obj.transform.SetParent(parent, false);
            obj.AddComponent<RectTransform>();
            var le = obj.AddComponent<LayoutElement>();
            le.preferredHeight = preferredHeight;
            le.minHeight = preferredHeight;
            le.flexibleHeight = flexibleHeight;
            le.flexibleWidth = 1f;
        }

        private static GameObject CreateDesignPillSurface(Transform parent, string pillName, float height)
        {
            var obj = new GameObject($"Pill_{pillName}");
            obj.transform.SetParent(parent, false);
            var img = obj.AddComponent<Image>();
            var spr = ProceduralSprites.GetUiPill(pillName);
            img.sprite = spr;
            img.type = Image.Type.Sliced;
            float sprH = spr != null ? spr.rect.height : 160f;
            img.pixelsPerUnitMultiplier = sprH / Mathf.Max(20f, height);
            img.color = Color.white;
            AddLayoutHeight(obj, height);
            return obj;
        }

        private static Button CreateSquircleIconButton(Transform parent, string iconSpriteName, float size, float iconSize, UnityEngine.Events.UnityAction onClick)
        {
            var obj = new GameObject($"SquircleBtn_{iconSpriteName}");
            obj.transform.SetParent(parent, false);
            var img = obj.AddComponent<Image>();
            img.sprite = ProceduralSprites.GetUiSprite("squircle_btn_indigo");
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.color = Color.white;

            var rt = obj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(size, size);
            AddLayoutWidth(obj, size);
            AddLayoutHeight(obj, size);

            var icObj = new GameObject("Icon");
            icObj.transform.SetParent(obj.transform, false);
            var icImg = icObj.AddComponent<Image>();
            icImg.sprite = ProceduralSprites.GetUiSprite(iconSpriteName);
            icImg.preserveAspect = true;
            icImg.raycastTarget = false;
            var icRt = icObj.GetComponent<RectTransform>();
            icRt.anchorMin = new Vector2(0.5f, 0.5f);
            icRt.anchorMax = new Vector2(0.5f, 0.5f);
            icRt.sizeDelta = new Vector2(iconSize, iconSize);

            obj.AddComponent<UIButtonSpring>();
            var btn = obj.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(onClick);
            return btn;
        }

        private static Button CreateCompactActionCircleButton(
            Transform parent,
            string defaultCircle,
            string pressedCircle,
            string iconSpriteName,
            float diameter,
            UnityEngine.Events.UnityAction onClick,
            out Image bgImage,
            out Image iconImage,
            out Text countBadgeText)
        {
            var obj = new GameObject($"ActionCircle_{iconSpriteName}");
            obj.transform.SetParent(parent, false);
            bgImage = obj.AddComponent<Image>();
            var defSpr = ProceduralSprites.GetUiSprite(defaultCircle);
            var prsSpr = ProceduralSprites.GetUiSprite(pressedCircle);
            bgImage.sprite = defSpr;
            bgImage.preserveAspect = true;
            bgImage.color = Color.white;

            var rt = obj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(diameter, diameter);
            AddLayoutWidth(obj, diameter);
            AddLayoutHeight(obj, diameter);

            obj.AddComponent<UIButtonSpring>();
            var btn = obj.AddComponent<Button>();
            btn.targetGraphic = bgImage;
            btn.transition = Selectable.Transition.SpriteSwap;
            btn.spriteState = new SpriteState
            {
                pressedSprite = prsSpr,
                highlightedSprite = defSpr,
                selectedSprite = defSpr,
                disabledSprite = ProceduralSprites.GetUiSprite("circle_locked")
            };
            btn.onClick.AddListener(onClick);

            var icObj = new GameObject("ActionIcon");
            icObj.transform.SetParent(obj.transform, false);
            iconImage = icObj.AddComponent<Image>();
            iconImage.sprite = ProceduralSprites.GetUiSprite(iconSpriteName);
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
            var icRt = icObj.GetComponent<RectTransform>();
            icRt.anchorMin = new Vector2(0.5f, 0.5f);
            icRt.anchorMax = new Vector2(0.5f, 0.5f);
            icRt.sizeDelta = new Vector2(diameter * 0.60f, diameter * 0.60f);

            // Compact bottom-right circular count badge (no words, just crisp charge digit!)
            var badgeObj = new GameObject("CountBadge");
            badgeObj.transform.SetParent(obj.transform, false);
            var badgeImg = badgeObj.AddComponent<Image>();
            badgeImg.sprite = ProceduralSprites.GetUiSprite("circle_btn_dark");
            badgeImg.preserveAspect = true;
            badgeImg.raycastTarget = false;
            var bRt = badgeObj.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(1f, 0f);
            bRt.anchorMax = new Vector2(1f, 0f);
            bRt.pivot = new Vector2(1f, 0f);
            bRt.anchoredPosition = new Vector2(4f, -4f);
            bRt.sizeDelta = new Vector2(42f, 42f);

            countBadgeText = CreateText(badgeObj.transform, "1", 26, FontStyle.Bold, Color.white);
            countBadgeText.fontSize = 26;
            countBadgeText.raycastTarget = false;
            Stretch(countBadgeText.rectTransform, 0f, 0f, 1f, 1f);

            return btn;
        }

        private static Button CreateCircleIconButton(Transform parent, string circleSpriteName, string iconSpriteName, float diameter, float iconSize, UnityEngine.Events.UnityAction onClick)
        {
            var obj = new GameObject($"CircleBtn_{iconSpriteName}");
            obj.transform.SetParent(parent, false);
            var img = obj.AddComponent<Image>();
            img.sprite = ProceduralSprites.GetUiSprite(circleSpriteName);
            img.preserveAspect = true;
            img.color = Color.white;

            var rt = obj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(diameter, diameter);
            AddLayoutWidth(obj, diameter);
            AddLayoutHeight(obj, diameter);

            var icObj = new GameObject("Icon");
            icObj.transform.SetParent(obj.transform, false);
            var icImg = icObj.AddComponent<Image>();
            icImg.sprite = ProceduralSprites.GetUiSprite(iconSpriteName);
            icImg.preserveAspect = true;
            icImg.raycastTarget = false;
            var icRt = icObj.GetComponent<RectTransform>();
            icRt.anchorMin = new Vector2(0.5f, 0.5f);
            icRt.anchorMax = new Vector2(0.5f, 0.5f);
            icRt.sizeDelta = new Vector2(iconSize, iconSize);

            obj.AddComponent<UIButtonSpring>();
            var btn = obj.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(onClick);
            return btn;
        }

        private static Button CreateIconPillButton(
            Transform parent,
            string defaultPill,
            string pressedPill,
            string iconSpriteName,
            string label,
            float height,
            UnityEngine.Events.UnityAction onClick,
            out Image bgImage,
            out Image iconImage,
            out Text labelText)
        {
            var obj = new GameObject($"IconPill_{label}");
            obj.transform.SetParent(parent, false);
            bgImage = obj.AddComponent<Image>();
            var defSpr = ProceduralSprites.GetUiPill(defaultPill);
            var prsSpr = ProceduralSprites.GetUiPill(pressedPill);
            bgImage.sprite = defSpr;
            bgImage.type = Image.Type.Sliced;
            float defH = defSpr != null ? defSpr.rect.height : 160f;
            bgImage.pixelsPerUnitMultiplier = defH / Mathf.Max(24f, height);
            bgImage.color = Color.white;

            obj.AddComponent<UIButtonSpring>();
            var btn = obj.AddComponent<Button>();
            btn.targetGraphic = bgImage;
            btn.transition = Selectable.Transition.SpriteSwap;
            btn.spriteState = new SpriteState
            {
                pressedSprite = prsSpr,
                highlightedSprite = defSpr,
                selectedSprite = defSpr,
                disabledSprite = ProceduralSprites.GetUiPill("pill_locked")
            };
            btn.onClick.AddListener(onClick);
            AddLayoutHeight(obj, height);

            var row = CreateHBox(obj.transform, "ContentRow", 16f, height);
            Stretch(row, 0.08f, 0f, 0.94f, 1f);

            var icObj = new GameObject("Icon");
            icObj.transform.SetParent(row, false);
            iconImage = icObj.AddComponent<Image>();
            iconImage.sprite = ProceduralSprites.GetUiSprite(iconSpriteName);
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
            AddLayoutWidth(icObj, 54f);
            AddLayoutHeight(icObj, 54f);

            labelText = CreateText(row, label, 44, FontStyle.Bold, Color.white);
            labelText.alignment = TextAnchor.MiddleLeft;
            labelText.resizeTextForBestFit = true;
            labelText.resizeTextMinSize = 32;
            labelText.resizeTextMaxSize = 46;
            AddFlexibleWidth(labelText.gameObject, 1f);
            AddLayoutHeight(labelText.gameObject, height * 0.85f);
            var txtShadow = labelText.gameObject.AddComponent<Shadow>();
            txtShadow.effectColor = new Color(0f, 0f, 0f, 0.30f);
            txtShadow.effectDistance = new Vector2(0f, -2f);

            return btn;
        }

        private static (string def, string prs) ResolvePillTheme(Color c)
        {
            if (c.r > 0.75f && c.g > 0.45f && c.b < 0.35f) return ("pill_amber", "pill_amber_pressed");
            if (c.r > 0.75f && c.g < 0.40f) return ("pill_coral", "pill_coral_pressed");
            if (c.b > 0.70f && c.g > 0.55f && c.r < 0.30f) return ("pill_cyan", "pill_cyan_pressed");
            if (c.r > 0.40f && c.b > 0.75f) return ("pill_lavender", "pill_lavender_pressed");
            if (c.b > 0.70f && c.r < 0.35f) return ("pill_ocean", "pill_ocean_pressed");
            return ("pill_hud_dark", "pill_locked");
        }

        private static GameObject CreateCapsuleCard(Transform parent, Color color, float height)
        {
            var (pillName, _) = ResolvePillTheme(color);
            return CreateDesignPillSurface(parent, pillName, height);
        }

        private static GameObject CreatePillCard(Transform parent, Color color, float height)
        {
            var obj = new GameObject("PillCard");
            obj.transform.SetParent(parent, false);
            var img = obj.AddComponent<Image>();
            img.sprite = ProceduralSprites.GetUiCard("card_navy");
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            AddLayoutHeight(obj, height);
            return obj;
        }

        /// <summary>
        /// Circular icon-only menu button using circle_btn_dark.
        /// </summary>
        private static Button CreateMenuIconButton(Transform parent, float width, float height, UnityEngine.Events.UnityAction onClick)
        {
            var btn = CreateCircleIconButton(parent, "circle_btn_dark", "icon_pause", height, 0f, onClick);
            var fakeIcon = btn.transform.Find("Icon");
            if (fakeIcon != null) fakeIcon.gameObject.SetActive(false);

            float barHeight = Mathf.Max(5f, height * 0.055f);
            float spacing = height * 0.145f;
            for (int i = -1; i <= 1; i++)
            {
                var barObj = new GameObject("MenuBar");
                barObj.transform.SetParent(btn.transform, false);
                var bar = barObj.AddComponent<Image>();
                bar.sprite = ProceduralSprites.RoundedRect;
                bar.type = Image.Type.Sliced;
                bar.color = CocoaText;
                bar.raycastTarget = false;
                var rt = barObj.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(width * 0.40f, barHeight);
                rt.anchoredPosition = new Vector2(0f, i * spacing);
            }
            return btn;
        }

        private static Button CreateChunkyButton(Transform parent, string label, Color bgColor, Color lipColor, Color textColor, float height, UnityEngine.Events.UnityAction onClick)
        {
            var obj = new GameObject($"Btn_{label}");
            obj.transform.SetParent(parent, false);
            var img = obj.AddComponent<Image>();
            var (defName, prsName) = ResolvePillTheme(bgColor);
            var defSpr = ProceduralSprites.GetUiPill(defName);
            var prsSpr = ProceduralSprites.GetUiPill(prsName);
            img.sprite = defSpr;
            img.type = Image.Type.Sliced;
            float defH = defSpr != null ? defSpr.rect.height : 160f;
            img.pixelsPerUnitMultiplier = defH / Mathf.Max(24f, height);
            img.color = Color.white;

            obj.AddComponent<UIButtonSpring>();
            var btn = obj.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.SpriteSwap;
            btn.spriteState = new SpriteState
            {
                pressedSprite = prsSpr,
                highlightedSprite = defSpr,
                selectedSprite = defSpr,
                disabledSprite = ProceduralSprites.GetUiPill("pill_locked")
            };
            btn.onClick.AddListener(onClick);
            AddLayoutHeight(obj, height);

            var txt = CreateText(obj.transform, label, 48, FontStyle.Bold, Color.white);
            Stretch(txt.rectTransform, 0.07f, 0f, 0.93f, 1f);
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = 32;
            txt.resizeTextMaxSize = 54;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            var txtShadow = txt.gameObject.AddComponent<Shadow>();
            txtShadow.effectColor = new Color(0f, 0f, 0f, 0.32f);
            txtShadow.effectDistance = new Vector2(0f, -2f);
            return btn;
        }

        private static Transform CreateVBox(Transform parent, string name, float spacing, RectOffset padding)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.AddComponent<RectTransform>();
            var v = obj.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = padding;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            v.childAlignment = TextAnchor.UpperCenter;
            return obj.transform;
        }

        private static Transform CreateHBox(Transform parent, string name, float spacing, float height)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.AddComponent<RectTransform>();
            AddLayoutHeight(obj, height);
            var h = obj.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.childControlWidth = true;
            h.childForceExpandWidth = false;
            h.childControlHeight = true;
            h.childForceExpandHeight = false;
            h.childAlignment = TextAnchor.MiddleCenter;
            return obj.transform;
        }

        private static Text CreateText(Transform parent, string content, int fontSize, FontStyle style, Color color)
        {
            var obj = new GameObject("Text");
            obj.transform.SetParent(parent, false);
            var txt = obj.AddComponent<Text>();
            txt.text = content;
            txt.font = ProceduralSprites.DefaultFont;
            // Comfortable mobile reading floor on the 1080-wide reference canvas
            txt.fontSize = Mathf.Max(32, fontSize);
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }

        private static void Stretch(RectTransform rect, float minX, float minY, float maxX, float maxY)
        {
            rect.anchorMin = new Vector2(minX, minY);
            rect.anchorMax = new Vector2(maxX, maxY);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Stretch(Transform tr, float minX, float minY, float maxX, float maxY)
        {
            Stretch(tr.GetComponent<RectTransform>(), minX, minY, maxX, maxY);
        }

        private static void AddLayoutHeight(GameObject go, float height)
        {
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            le.flexibleHeight = 0f;
        }

        private static void AddLayoutWidth(GameObject go, float width)
        {
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            le.preferredWidth = width;
            le.minWidth = width;
        }

        private static void AddFlexibleWidth(GameObject go, float flex)
        {
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            le.flexibleWidth = flex;
        }
    }
}
