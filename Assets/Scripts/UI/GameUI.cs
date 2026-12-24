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
        // Game Design System tokens (Deep Cozy Navy + Ocean Blue + Indoor Plant Cyan + Sunset Coral + Lavender Purple)
        private static readonly Color CreamCard = new Color(0.137f, 0.208f, 0.306f, 0.84f);     // Deep Cozy Navy #23354E
        private static readonly Color CreamSoft = new Color(0.165f, 0.235f, 0.365f, 0.88f);     // Elevated Navy Glass
        private static readonly Color CocoaText = new Color(0.96f, 0.97f, 1.00f, 1f);           // Crisp White
        private static readonly Color CocoaMuted = new Color(0.64f, 0.72f, 0.84f, 1f);          // Cool Mist
        private static readonly Color CoralPrimary = new Color(0.114f, 0.306f, 0.859f, 0.96f);  // Ocean Blue #1D4EDB
        private static readonly Color MintAccent = new Color(0.024f, 0.714f, 0.831f, 0.95f);    // Indoor Plant Cyan #06B6D4
        private static readonly Color HoneyGold = new Color(0.961f, 0.620f, 0.043f, 0.96f);     // Warm Amber Gold #F59E0B
        private static readonly Color SunsetCoral = new Color(0.957f, 0.247f, 0.369f, 0.96f);   // Sunset Coral #F43F5E
        private static readonly Color LavenderAccent = new Color(0.545f, 0.361f, 0.965f, 0.94f);// Lavender Purple #8B5CF6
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
        private int _menuHeroTier = 10;
        private Text _menuMuteText;

        // HUD
        private Text _scoreText;
        private Text _hudBestText;
        private Text _timerText;
        private Text _comboText;
        private Text _toastText;
        private float _toastTimer;
        private Image _nextCatPreviewImg;
        private Image[] _evolutionHighlightRings;

        // Game over
        private Text _gameOverSummaryText;

        public void Bind(GameManager gm, CatMergeGame mergeGame)
        {
            _gm = gm;
            _mergeGame = mergeGame;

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
            RebuildLevelGrid();

            _gm.OnStateChanged += HandleStateChanged;
            _gm.OnPauseChanged += HandlePauseChanged;
            _gm.OnScoreChanged += HandleScoreChanged;
            _gm.OnNextCatChanged += HandleNextCatChanged;
            _gm.OnToast += HandleToast;
            _gm.OnSkillsChanged += RefreshSkillLabels;
            _gm.OnLevelCompleted += HandleLevelCompleted;
            Localization.OnLanguageChanged += HandleLanguageChanged;

            HandleStateChanged(_gm.State);
            HandleScoreChanged(_gm.Score, _gm.Combo);
            RefreshSettingsLabels();
            RefreshSkillLabels();
        }

        private void OnDestroy()
        {
            if (_gm == null) return;
            _gm.OnStateChanged -= HandleStateChanged;
            _gm.OnPauseChanged -= HandlePauseChanged;
            _gm.OnScoreChanged -= HandleScoreChanged;
            _gm.OnNextCatChanged -= HandleNextCatChanged;
            _gm.OnToast -= HandleToast;
            _gm.OnSkillsChanged -= RefreshSkillLabels;
            _gm.OnLevelCompleted -= HandleLevelCompleted;
            Localization.OnLanguageChanged -= HandleLanguageChanged;
        }

        private void Update()
        {
            if (Screen.width != _lastScreenW || Screen.height != _lastScreenH)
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

            if (_dangerLabelRect != null && _mergeGame != null && _gm != null && _gm.State == GameState.Playing && Camera.main != null)
            {
                Vector3 sp = Camera.main.WorldToScreenPoint(new Vector3(0f, _mergeGame.DangerWorldY, 0f));
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_hudPanel.GetComponent<RectTransform>(), sp, null, out Vector2 localPt))
                    _dangerLabelRect.anchoredPosition = new Vector2(28f, localPt.y - 14f);
            }

            if (_gm != null && _gm.State == GameState.Playing && _mergeGame != null)
                if (_objectiveText != null && _objectiveText.transform.parent != null && _objectiveText.transform.parent.parent != null)
                    _objectiveText.transform.parent.parent.gameObject.SetActive(_gm.IsLevelMode);
                RefreshHudDynamic();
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
                        _levelProgressFill.anchorMax = new Vector2(Mathf.Lerp(0.08f, 1f, prog), 1f);
                    }
                    if (_hintCard != null)
                    {
                        if (!_hintCard.activeSelf) _hintCard.SetActive(true);
                        if (_hintText != null) _hintText.text = lvl.Hint;
                    }
                }
                else
                {
                    _objectiveText.text = Localization.EndlessMode;
                    if (_dropsText != null) _dropsText.text = "";
                    if (_hintCard != null && _hintCard.activeSelf) _hintCard.SetActive(false);
                }
            }

            // Exact Default / Pressed / Locked states from КНОПКИ И СТЕЙТЫ
            bool remLocked = _gm.RemoveCharges <= 0;
            bool remActive = !remLocked && _mergeGame.RemoveModeActive;
            if (_removeBtnImage != null)
            {
                _removeBtnImage.sprite = remLocked
                    ? ProceduralSprites.GetUiPill("pill_locked")
                    : ProceduralSprites.GetUiPill(remActive ? "pill_coral_pressed" : "pill_coral");
                _removeBtnImage.color = Color.white;
            }
            Color remTextCol = remLocked ? new Color(0.50f, 0.61f, 0.76f, 1f) : Color.white;
            if (_removeBtnText != null)
            {
                _removeBtnText.text = $"{Localization.RemoveSkill.ToUpperInvariant()} x{_gm.RemoveCharges}";
                _removeBtnText.color = remTextCol;
            }
            if (_removeBtnIcon != null) _removeBtnIcon.color = remTextCol;

            bool shkLocked = _gm.ShakeCharges <= 0;
            if (_shakeBtnImage != null)
            {
                _shakeBtnImage.sprite = shkLocked
                    ? ProceduralSprites.GetUiPill("pill_locked")
                    : ProceduralSprites.GetUiPill("pill_cyan");
                _shakeBtnImage.color = Color.white;
            }
            Color shkTextCol = shkLocked ? new Color(0.50f, 0.61f, 0.76f, 1f) : Color.white;
            if (_shakeBtnText != null)
            {
                _shakeBtnText.text = $"{Localization.ShakeSkill.ToUpperInvariant()} x{_gm.ShakeCharges}";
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
            _lastScreenW = Screen.width;
            _lastScreenH = Screen.height;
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

            // Bold HIG top utility bar: personal best + settings + music (136px tall)
            var topBar = CreateHBox(menuBox, "TopUtil", 20f, 136f);
            var bestPill = CreatePillCard(topBar, CreamCard, 136f);
            AddFlexibleWidth(bestPill, 1f);
            _menuBestText = CreateText(bestPill.transform, Localization.BestLine(_gm.BestScore), 48, FontStyle.Bold, CocoaText);
            Stretch(_menuBestText.rectTransform, 0.05f, 0f, 0.95f, 1f);

            var settingsBtn = CreateMenuIconButton(topBar, 136f, 136f, OpenSettings);
            AddLayoutWidth(settingsBtn.gameObject, 136f);

            var muteBtn = CreateChunkyButton(topBar, _gm.MusicEnabled ? "♪" : "✕", CreamCard, CaramelBorder, CocoaText, 136f, ToggleMusic);
            var muteImg = muteBtn.GetComponent<Image>();
            if (muteImg != null)
            {
                muteImg.sprite = ProceduralSprites.GetUiSprite("circle_btn_dark");
                muteImg.type = Image.Type.Simple;
                muteImg.preserveAspect = true;
            }
            muteBtn.transition = Selectable.Transition.None;
            AddLayoutWidth(muteBtn.gameObject, 136f);
            _menuMuteText = muteBtn.GetComponentInChildren<Text>();
            if (_menuMuteText != null)
            {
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
                _menuHeroTier = (_menuHeroTier + 1) % CatCatalog.MergeTierCats.Length;
                _menuHeroImg.sprite = ProceduralSprites.GetCatSprite(CatCatalog.MergeTierCats[_menuHeroTier]);
                heroSpring.Punch();
                ProceduralAudio.Instance?.PlayAnimalChime();
                HapticService.Trigger(HapticStrength.Light);
            });

            CreateSpacer(menuBox, 1f, 28f);

            // Primary PLAY 3D button (168px tall, big bold label)
            var playBtn = CreateChunkyButton(menuBox, Localization.Play, CoralPrimary, CaramelBorder, Color.white, 168f, () =>
            {
                _showLevelsOnMenu = false;
                _gm.StartGame();
            });
            var playTxt = playBtn.GetComponentInChildren<Text>();
            if (playTxt != null) { playTxt.fontSize = 62; playTxt.resizeTextMaxSize = 64; }

            // 2 large readable capsule buttons side-by-side below PLAY (140px tall)
            var secondaryRow = CreateHBox(menuBox, "MenuSecondaryRow", 20f, 140f);
            var tutBtn = CreateChunkyButton(secondaryRow, Localization.Tutorial, LavenderAccent, CaramelBorder, Color.white, 140f, OpenLevelSelect);
            AddFlexibleWidth(tutBtn.gameObject, 1f);
            var compBtn = CreateChunkyButton(secondaryRow, Localization.MyCompanions, CreamSoft, CaramelBorder, CocoaText, 140f, OpenCompanionPopup);
            AddFlexibleWidth(compBtn.gameObject, 1f);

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
            topBgImg.color = new Color(0.114f, 0.161f, 0.251f, 0.96f); // #1D2940
            topBgImg.raycastTarget = false;
            var topBgRt = topBarBg.GetComponent<RectTransform>();
            topBgRt.anchorMin = new Vector2(0f, 1f);
            topBgRt.anchorMax = new Vector2(1f, 1f);
            topBgRt.pivot = new Vector2(0.5f, 1f);
            // Extend 240px upward behind punch-hole/status bar so there is ZERO empty dark band at top!
            topBgRt.offsetMin = new Vector2(0f, -CatMergeGame.TopHudCanvasHeight);
            topBgRt.offsetMax = new Vector2(0f, 240f);

            var topDivider = new GameObject("TopHudDivider");
            topDivider.transform.SetParent(topBarBg.transform, false);
            var topDivImg = topDivider.AddComponent<Image>();
            topDivImg.color = new Color(0.24f, 0.34f, 0.50f, 0.96f);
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
            bsRt.anchoredPosition = new Vector2(14f, 3f);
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
            hbRt.offsetMin = new Vector2(68f, 6f);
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
            clkRt.anchoredPosition = new Vector2(22f, 2f);
            clkRt.sizeDelta = new Vector2(46f, 46f);

            _timerText = CreateText(timerPill.transform, "00:00", 46, FontStyle.Bold, new Color(0.92f, 0.96f, 1.00f, 1f));
            _timerText.alignment = TextAnchor.MiddleCenter;
            var tmrRt = _timerText.rectTransform;
            tmrRt.anchorMin = new Vector2(0f, 0f);
            tmrRt.anchorMax = new Vector2(1f, 1f);
            tmrRt.offsetMin = new Vector2(72f, 4f);
            tmrRt.offsetMax = new Vector2(-18f, 0f);

            // ================= 2. PLAY ZONE OVERLAYS (Large 130x130 Pause Circle, Synced Danger Label, Level Bar) =================
            var pauseBtn = CreateCircleIconButton(_hudPanel.transform, "circle_btn_indigo", "icon_pause", 130f, 56f, () => _gm.SetPaused(true));
            var pbRt = pauseBtn.GetComponent<RectTransform>();
            pbRt.anchorMin = new Vector2(1f, 1f);
            pbRt.anchorMax = new Vector2(1f, 1f);
            pbRt.pivot = new Vector2(1f, 1f);
            pbRt.anchoredPosition = new Vector2(-24f, -(CatMergeGame.TopHudCanvasHeight + 22f));

            // Danger Line label dynamically synced right under the world Danger Line!
            var dangerLbl = CreateText(
                _hudPanel.transform,
                Localization.IsRussian ? "ЛИНИЯ ПЕРЕПОЛНЕНИЯ" : "DANGER LINE",
                34,
                FontStyle.Bold,
                new Color(0.98f, 0.34f, 0.45f, 0.78f)
            );
            dangerLbl.alignment = TextAnchor.UpperLeft;
            _dangerLabelRect = dangerLbl.rectTransform;
            _dangerLabelRect.anchorMin = new Vector2(0f, 0.5f);
            _dangerLabelRect.anchorMax = new Vector2(0f, 0.5f);
            _dangerLabelRect.pivot = new Vector2(0f, 1f);
            _dangerLabelRect.anchoredPosition = new Vector2(28f, 360f);
            _dangerLabelRect.sizeDelta = new Vector2(520f, 52f);

            // Level Score Progress Bar (large readable 760x78px in Level Mode)
            var levelBarWrap = new GameObject("LevelScoreBar");
            levelBarWrap.transform.SetParent(_hudPanel.transform, false);
            levelBarWrap.AddComponent<RectTransform>();
            CenterWidthTop(levelBarWrap.transform, 760f, CatMergeGame.TopHudCanvasHeight + 26f, 84f);

            var trackObj = CreateDesignPillSurface(levelBarWrap.transform, "pill_hud_dark", 60f);
            var trkRt = trackObj.GetComponent<RectTransform>();
            trkRt.anchorMin = new Vector2(0f, 0.5f);
            trkRt.anchorMax = new Vector2(1f, 0.5f);
            trkRt.pivot = new Vector2(0.5f, 0.5f);
            trkRt.offsetMin = new Vector2(40f, -30f);
            trkRt.offsetMax = new Vector2(-140f, 30f);

            var fillObj = CreateDesignPillSurface(trackObj.transform, "pill_amber", 48f);
            _levelProgressFill = fillObj.GetComponent<RectTransform>();
            _levelProgressFill.anchorMin = new Vector2(0f, 0f);
            _levelProgressFill.anchorMax = new Vector2(0.35f, 1f);
            _levelProgressFill.offsetMin = new Vector2(6f, 6f);
            _levelProgressFill.offsetMax = new Vector2(-6f, -6f);

            var lvlStarObj = new GameObject("LevelStarBadge");
            lvlStarObj.transform.SetParent(levelBarWrap.transform, false);
            var lvlStarImg = lvlStarObj.AddComponent<Image>();
            lvlStarImg.sprite = ProceduralSprites.GetUiSprite("icon_star_badge");
            lvlStarImg.preserveAspect = true;
            lvlStarImg.raycastTarget = false;
            var lsRt = lvlStarObj.GetComponent<RectTransform>();
            lsRt.anchorMin = new Vector2(0f, 0.5f);
            lsRt.anchorMax = new Vector2(0f, 0.5f);
            lsRt.pivot = new Vector2(0f, 0.5f);
            lsRt.anchoredPosition = new Vector2(2f, 0f);
            lsRt.sizeDelta = new Vector2(84f, 84f);

            var objRow = new GameObject("ObjRow");
            objRow.transform.SetParent(levelBarWrap.transform, false);
            var orRt = objRow.AddComponent<RectTransform>();
            Stretch(orRt, 0f, 0f, 1f, 1f);
            _objectiveText = CreateText(objRow.transform, Localization.EndlessMode, 34, FontStyle.Bold, Color.white);
            _objectiveText.alignment = TextAnchor.MiddleCenter;
            _objectiveText.resizeTextForBestFit = true;
            _objectiveText.resizeTextMinSize = 26;
            _objectiveText.resizeTextMaxSize = 36;
            var otRt = _objectiveText.rectTransform;
            otRt.anchorMin = new Vector2(0f, 0f);
            otRt.anchorMax = new Vector2(1f, 1f);
            otRt.offsetMin = new Vector2(88f, 0f);
            otRt.offsetMax = new Vector2(-144f, 0f);

            // Floating combo & toast banners
            _comboText = CreateText(_hudPanel.transform, "", 64, FontStyle.Bold, LavenderAccent);
            AnchorTopCentered(_comboText.rectTransform, 940f, CatMergeGame.TopHudCanvasHeight + 120f, 76f);

            _toastText = CreateText(_hudPanel.transform, "", 48, FontStyle.Bold, MintAccent);
            AnchorTopCentered(_toastText.rectTransform, 940f, CatMergeGame.TopHudCanvasHeight + 200f, 64f);

            // Level hint card
            var hintObj = CreateDesignPillSurface(_hudPanel.transform, "pill_amber", 96f);
            CenterWidthTop(hintObj.transform, 940f, CatMergeGame.TopHudCanvasHeight + 274f, 96f);
            _hintText = CreateText(hintObj.transform, "", 38, FontStyle.Bold, Color.white);
            _hintText.resizeTextForBestFit = true;
            _hintText.resizeTextMinSize = 28;
            _hintText.resizeTextMaxSize = 40;
            Stretch(_hintText.rectTransform, 0.05f, 0.08f, 0.95f, 1f);
            _hintCard = hintObj;
            _hintCard.SetActive(false);

            // ================= 3. BOTTOM BOOSTER PANEL (416px + bottom bleed, big bold buttons & 2-row evolution!) =================
            var bottomPanel = new GameObject("BottomBoosterPanel");
            bottomPanel.transform.SetParent(_hudPanel.transform, false);
            var bpImg = bottomPanel.AddComponent<Image>();
            bpImg.color = new Color(0.106f, 0.149f, 0.231f, 0.98f); // #1B263B
            bpImg.raycastTarget = false;
            var bpRt = bottomPanel.GetComponent<RectTransform>();
            bpRt.anchorMin = new Vector2(0f, 0f);
            bpRt.anchorMax = new Vector2(1f, 0f);
            bpRt.pivot = new Vector2(0.5f, 0f);
            // Extend 240px downward behind home indicator bar so panel goes seamlessly to bottom bezel!
            bpRt.offsetMin = new Vector2(0f, -240f);
            bpRt.offsetMax = new Vector2(0f, CatMergeGame.BottomPanelCanvasHeight);

            var bpBorder = new GameObject("BottomPanelBorder");
            bpBorder.transform.SetParent(bottomPanel.transform, false);
            var bpbImg = bpBorder.AddComponent<Image>();
            bpbImg.color = new Color(0.25f, 0.36f, 0.53f, 0.98f);
            bpbImg.raycastTarget = false;
            var bpbRt = bpBorder.GetComponent<RectTransform>();
            bpbRt.anchorMin = new Vector2(0f, 1f);
            bpbRt.anchorMax = new Vector2(1f, 1f);
            bpbRt.pivot = new Vector2(0.5f, 1f);
            bpbRt.anchoredPosition = Vector2.zero;
            bpbRt.sizeDelta = new Vector2(0f, 4f);

            // Upper row inside Booster Panel (156px tall): [🗑 УБРАТЬ x1 (138px)] [🔀 ВЗБУЧКА x2 (138px)] [Next Ball (120px) + ДАЛЕЕ (32px)]
            var bottomDock = CreateHBox(_hudPanel.transform, "BottomBoosterRow", 18f, 156f);
            CenterWidthBottom(bottomDock.gameObject, 1032f, 246f, 156f);

            var removeBtn = CreateIconPillButton(
                bottomDock,
                "pill_coral",
                "pill_coral_pressed",
                "icon_trash",
                "УБРАТЬ x1",
                138f,
                () => _mergeGame?.ToggleRemoveMode(),
                out _removeBtnImage,
                out _removeBtnIcon,
                out _removeBtnText
            );
            AddFlexibleWidth(removeBtn.gameObject, 1f);

            var shakeBtn = CreateIconPillButton(
                bottomDock,
                "pill_cyan",
                "pill_cyan_pressed",
                "icon_shuffle",
                "ВЗБУЧКА x2",
                138f,
                () => _mergeGame?.UseShake(),
                out _shakeBtnImage,
                out _shakeBtnIcon,
                out _shakeBtnText
            );
            AddFlexibleWidth(shakeBtn.gameObject, 1f);

            // Right circular Next Ball slot (118x118px ring + 32px bold ДАЛЕЕ / NEXT caption!)
            var nextSlotWrap = new GameObject("NextBallSlot");
            nextSlotWrap.transform.SetParent(bottomDock, false);
            nextSlotWrap.AddComponent<RectTransform>();
            AddLayoutWidth(nextSlotWrap, 146f);
            AddLayoutHeight(nextSlotWrap, 156f);

            var nextCircleObj = new GameObject("NextBallRing");
            nextCircleObj.transform.SetParent(nextSlotWrap.transform, false);
            var ncImg = nextCircleObj.AddComponent<Image>();
            ncImg.sprite = ProceduralSprites.GetUiSprite("circle_btn_dark");
            ncImg.preserveAspect = true;
            ncImg.raycastTarget = false;
            var ncRt = nextCircleObj.GetComponent<RectTransform>();
            ncRt.anchorMin = new Vector2(0.5f, 1f);
            ncRt.anchorMax = new Vector2(0.5f, 1f);
            ncRt.pivot = new Vector2(0.5f, 1f);
            ncRt.anchoredPosition = new Vector2(0f, -2f);
            ncRt.sizeDelta = new Vector2(116f, 116f);

            var nextImgObj = new GameObject("NextCatImg");
            nextImgObj.transform.SetParent(nextCircleObj.transform, false);
            _nextCatPreviewImg = nextImgObj.AddComponent<Image>();
            _nextCatPreviewImg.preserveAspect = true;
            _nextCatPreviewImg.raycastTarget = false;
            Stretch(_nextCatPreviewImg.rectTransform, 0.12f, 0.12f, 0.88f, 0.88f);

            var nextCap = CreateText(nextSlotWrap.transform, Localization.IsRussian ? "ДАЛЕЕ" : "NEXT", 32, FontStyle.Bold, CocoaText);
            var ncapRt = nextCap.rectTransform;
            ncapRt.anchorMin = new Vector2(0f, 0f);
            ncapRt.anchorMax = new Vector2(1f, 0f);
            ncapRt.pivot = new Vector2(0.5f, 0f);
            ncapRt.anchoredPosition = new Vector2(0f, 0f);
            ncapRt.sizeDelta = new Vector2(0f, 38f);

            // Lower 2-row Evolution Panel (224px tall, big 98x98 meme cat icons!)
            BuildEvolutionCards();

            // Bold Onboarding Banner
            var onbCard = CreateDesignPillSurface(_hudPanel.transform, "pill_amber", 98f);
            CenterWidthBottom(onbCard, 940f, CatMergeGame.BottomPanelCanvasHeight + 20f, 98f);
            var onbTxt = CreateText(onbCard.transform, Localization.OnboardingHint, 40, FontStyle.Bold, Color.white);
            Stretch(onbTxt.rectTransform, 0.05f, 0.08f, 0.95f, 1f);
            _onboardingBanner = onbCard;
            _onboardingBanner.SetActive(false);
        }

        private void BuildEvolutionCards()
        {
            var evoCard = CreatePillCard(_hudPanel.transform, CreamCard, 224f);
            CenterWidthBottom(evoCard, 1032f, 12f, 224f);
            var vBox = CreateVBox(evoCard.transform, "EvolutionRows", 8f, new RectOffset(18, 18, 10, 10));
            Stretch(vBox, 0f, 0f, 1f, 1f);

            _evolutionHighlightRings = new Image[CatCatalog.MergeTierCats.Length];

            var topRow = CreateHBox(vBox, "EvoTop6", 12f, 98f);
            for (int i = 0; i < 6 && i < CatCatalog.MergeTierCats.Length; i++)
                CreateEvoSlot(topRow, i, 98f);

            var botRow = CreateHBox(vBox, "EvoBot5", 16f, 98f);
            for (int i = 6; i < CatCatalog.MergeTierCats.Length; i++)
                CreateEvoSlot(botRow, i, 98f);
        }

        private void CreateEvoSlot(Transform row, int tierIndex, float size)
        {
            var catSkin = CatCatalog.MergeTierCats[tierIndex];

            var slot = new GameObject($"Evo_{tierIndex}");
            slot.transform.SetParent(row, false);
            AddFlexibleWidth(slot, 1f);
            AddLayoutHeight(slot, size);
            var ring = slot.AddComponent<Image>();
            ring.sprite = ProceduralSprites.GetUiSprite("circle_btn_dark");
            ring.preserveAspect = true;
            ring.color = Color.white;
            ring.raycastTarget = true;
            _evolutionHighlightRings[tierIndex] = ring;

            var catImgObj = new GameObject("Cat");
            catImgObj.transform.SetParent(slot.transform, false);
            var img = catImgObj.AddComponent<Image>();
            img.sprite = ProceduralSprites.GetCatSprite(catSkin);
            img.preserveAspect = true;
            img.raycastTarget = false;
            Stretch(img.rectTransform, 0.12f, 0.12f, 0.88f, 0.88f);

            int capturedTier = tierIndex;
            slot.AddComponent<UIButtonSpring>();
            var slotBtn = slot.AddComponent<Button>();
            slotBtn.targetGraphic = ring;
            slotBtn.transition = Selectable.Transition.None;
            slotBtn.onClick.AddListener(() =>
            {
                ProceduralAudio.Instance?.PlayAnimalChime();
                HapticService.Trigger(HapticStrength.Light);
                ShowCatInfo(capturedTier);
            });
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

            var closeBtn = CreateChunkyButton(header, "✕", CreamSoft, CaramelBorder, CocoaText, 112f, () => _settingsPopup.SetActive(false));
            AddLayoutWidth(closeBtn.gameObject, 116f);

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
            var backBtn = CreateChunkyButton(header, "←", CreamCard, CaramelBorder, CocoaText, 104f, CloseLevelSelect);
            AddLayoutWidth(backBtn.gameObject, 112f);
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
                cardImg.sprite = ProceduralSprites.RoundedRect;
                cardImg.type = Image.Type.Sliced;
                cardImg.color = unlocked ? CreamCard : new Color(0.08f, 0.09f, 0.13f, 0.90f);
                var shadow = cardObj.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
                shadow.effectDistance = new Vector2(0f, -6f);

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
                        si.sprite = ProceduralSprites.Star;
                        si.color = s < stars ? new Color(1.0f, 0.78f, 0.20f, 1f) : new Color(0.32f, 0.36f, 0.44f, 0.45f);
                        si.raycastTarget = false;
                        var rt = si.rectTransform;
                        rt.anchorMin = new Vector2(0.5f, 0f);
                        rt.anchorMax = new Vector2(0.5f, 0f);
                        rt.pivot = new Vector2(0.5f, 0.5f);
                        rt.anchoredPosition = new Vector2((s - 1) * 60f, 42f);
                        rt.sizeDelta = new Vector2(52f, 52f);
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
            _levelCompletePanel = CreateFullScreenPanel("LevelCompletePanel", new Color(0.04f, 0.05f, 0.08f, 0.78f));
            var card = CreateCenteredCard(_levelCompletePanel.transform, 980f, 950f);

            var box = CreateVBox(card.transform, "LevelCompleteBox", 14f, new RectOffset(38, 38, 34, 34));
            Stretch(box, 0f, 0f, 1f, 1f);
            box.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;

            var title = CreateText(box, Localization.LevelCompleteTitle, 60, FontStyle.Bold, CoralPrimary);
            AddLayoutHeight(title.gameObject, 86f);

            var starsRow = CreateHBox(box, "StarsRow", 22f, 118f);
            _lcStars = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var starObj = new GameObject($"CompleteStar_{i}");
                starObj.transform.SetParent(starsRow, false);
                var si = starObj.AddComponent<Image>();
                si.sprite = ProceduralSprites.Star;
                si.color = new Color(0.32f, 0.36f, 0.44f, 0.45f);
                si.raycastTarget = false;
                var le = starObj.AddComponent<LayoutElement>();
                le.preferredWidth = 108f;
                le.minWidth = 108f;
                le.preferredHeight = 108f;
                le.minHeight = 108f;
                le.flexibleWidth = 0f;
                _lcStars[i] = si;
            }

            _lcLevelName = CreateText(box, "", 48, FontStyle.Bold, CocoaText);
            AddLayoutHeight(_lcLevelName.gameObject, 70f);

            _lcSummary = CreateText(box, "", 42, FontStyle.Bold, CocoaMuted);
            AddLayoutHeight(_lcSummary.gameObject, 96f);

            _lcCoins = CreateText(box, "", 44, FontStyle.Bold, new Color(0.32f, 0.86f, 0.64f, 1f));
            AddLayoutHeight(_lcCoins.gameObject, 66f);

            _lcNextButton = CreateChunkyButton(box, Localization.NextLevel, CoralPrimary, new Color(0.14f, 0.33f, 0.72f, 1f), Color.white, 114f, () =>
            {
                int next = _gm.CurrentLevelIndex + 1;
                if (next < LevelCatalog.Count) _gm.StartLevel(next);
            });
            _lcNextText = _lcNextButton.GetComponentInChildren<Text>();
            AddLayoutHeight(_lcNextButton.gameObject, 120f);

            var retryLc = CreateChunkyButton(box, Localization.Retry, HoneyGold, new Color(0.68f, 0.40f, 0.02f, 1f), DarkInk, 110f, () => _gm.RestartCurrent());
            AddLayoutHeight(retryLc.gameObject, 110f);
            var backLc = CreateChunkyButton(box, Localization.BackToLevels, CreamSoft, CaramelBorder, CocoaText, 110f, () =>
            {
                _showLevelsOnMenu = true;
                _gm.OpenMainMenu();
            });
            AddLayoutHeight(backLc.gameObject, 110f);

            _levelCompletePanel.SetActive(false);
        }

        private void HandleLevelCompleted(int levelIndex, int stars, int coins)
        {
            if (_lcStars != null)
            {
                for (int i = 0; i < _lcStars.Length; i++)
                {
                    if (_lcStars[i] == null) continue;
                    _lcStars[i].color = i < stars ? new Color(1.0f, 0.78f, 0.20f, 1f) : new Color(0.32f, 0.36f, 0.44f, 0.45f);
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
            if (_removeBtnText != null)
                _removeBtnText.text = Localization.ChargeLabel(Localization.RemoveSkill, _gm.RemoveCharges);
            if (_shakeBtnText != null)
                _shakeBtnText.text = Localization.ChargeLabel(Localization.ShakeSkill, _gm.ShakeCharges);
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
                _pausePopup.SetActive(paused);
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
            RebuildLevelGrid();
            _showLevelsOnMenu = keepLevelsOpen;

            HandleStateChanged(_gm.State);
            HandleScoreChanged(_gm.Score, _gm.Combo);
            RefreshSettingsLabels();
            RefreshSkillLabels();
            if (_mergeGame != null && _gm.State == GameState.Playing)
                HandleNextCatChanged(_mergeGame.QueuedTier);
            if (_gm.IsPaused && _pausePopup != null) _pausePopup.SetActive(true);
            if (keepSettingsOpen && _settingsPopup != null) _settingsPopup.SetActive(true);
        }

        // ================= GAME OVER =================

        private void BuildGameOverPanel()
        {
            _gameOverPanel = CreateFullScreenPanel("GameOverPanel", new Color(0.04f, 0.05f, 0.08f, 0.80f));
            var card = CreateCenteredCard(_gameOverPanel.transform, 720f, 990f);

            var box = CreateVBox(card.transform, "Box", 22f, new RectOffset(38, 38, 38, 36));
            Stretch(box, 0f, 0f, 1f, 1f);
            box.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;

            _gameOverTitleText = CreateText(box, Localization.GameOverTitle, 60, FontStyle.Bold, CoralPrimary);
            _gameOverTitleText.resizeTextForBestFit = true;
            _gameOverTitleText.resizeTextMinSize = 38;
            _gameOverTitleText.resizeTextMaxSize = 60;
            AddLayoutHeight(_gameOverTitleText.gameObject, 88f);

            _gameOverSummaryText = CreateText(box, Localization.ScoreLine(0), 42, FontStyle.Bold, CocoaText);
            AddLayoutHeight(_gameOverSummaryText.gameObject, 176f);
            _gameOverSummaryText.resizeTextForBestFit = true;
            _gameOverSummaryText.resizeTextMinSize = 30;
            _gameOverSummaryText.resizeTextMaxSize = 42;

            CreateChunkyButton(box, Localization.PlayAgain, CoralPrimary, new Color(0.14f, 0.33f, 0.72f, 1f), Color.white, 116f, () => _gm.RestartCurrent());
            var secondary = CreateChunkyButton(box, Localization.MainMenu, CreamSoft, CaramelBorder, CocoaText, 104f, () =>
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
            _catInfoPopup = CreateFullScreenPanel("CatInfoPopup", new Color(0.04f, 0.05f, 0.08f, 0.78f));
            var card = CreateCenteredCard(_catInfoPopup.transform, 860f, 1020f);

            var box = CreateVBox(card.transform, "CatInfoBox", 14f, new RectOffset(38, 38, 32, 30));
            Stretch(box, 0f, 0f, 1f, 1f);
            box.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;

            var portraitCard = CreatePillCard(box, CreamSoft, 324f);
            var portraitObj = new GameObject("CatInfoPortrait");
            portraitObj.transform.SetParent(portraitCard.transform, false);
            _catInfoPortrait = portraitObj.AddComponent<Image>();
            _catInfoPortrait.preserveAspect = true;
            _catInfoPortrait.raycastTarget = false;
            Stretch(_catInfoPortrait.rectTransform, 0.22f, 0.04f, 0.78f, 0.96f);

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
            Debug.Log($"[UI] ShowCatInfo {tierIndex}");
            if (_catInfoPopup == null) return;
            int idx = Mathf.Clamp(tierIndex, 0, CatCatalog.MergeTierCats.Length - 1);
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
            if (_menuBestText != null)
                _menuBestText.text = Localization.BestLine(_gm.BestScore);
            if (_hudBestText != null)
                _hudBestText.text = _gm.BestScore.ToString();
        }

        private void HandleStateChanged(GameState state)
        {
            if (state != GameState.MainMenu && _companionPopup != null)
                _companionPopup.SetActive(false);
            if (_mainMenuPanel != null) _mainMenuPanel.SetActive(state == GameState.MainMenu && !_showLevelsOnMenu);
            if (_levelSelectPanel != null) _levelSelectPanel.SetActive(state == GameState.MainMenu && _showLevelsOnMenu);
            if (_hudPanel != null) _hudPanel.SetActive(state == GameState.Playing);
            if (_gameOverPanel != null) _gameOverPanel.SetActive(state == GameState.GameOver);
            if (_levelCompletePanel != null) _levelCompletePanel.SetActive(state == GameState.LevelComplete);

            if (state != GameState.Playing && _pausePopup != null)
                _pausePopup.SetActive(false);
            if (state != GameState.Playing && _settingsPopup != null)
                _settingsPopup.SetActive(false);
            if (state != GameState.Playing && _catInfoPopup != null)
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
                if (_onboardingBanner != null)
                    _onboardingBanner.SetActive(!_gm.OnboardingCompleted);
                UpdateEvolutionRings(-1);
                if (_objectiveText != null && _objectiveText.transform.parent != null && _objectiveText.transform.parent.parent != null)
                    _objectiveText.transform.parent.parent.gameObject.SetActive(_gm.IsLevelMode);
                RefreshHudDynamic();
            }
            else if (state == GameState.GameOver)
            {
                int bestTier = _mergeGame != null ? _mergeGame.HighestTierReached : 0;
                bestTier = Mathf.Clamp(bestTier, 0, CatCatalog.MergeTierCats.Length - 1);
                string bestCat = CatCatalog.MergeTierCats[bestTier].LocalizedName;
                if (_gameOverTitleText != null)
                    _gameOverTitleText.text = _gm.IsLevelMode ? Localization.LevelFailTitle : Localization.GameOverTitle;
                if (_gameOverSecondaryText != null)
                    _gameOverSecondaryText.text = _gm.IsLevelMode ? Localization.BackToLevels : Localization.MainMenu;
                if (_gameOverSummaryText != null)
                {
                    if (_gm.IsLevelMode && _gm.CurrentLevel != null)
                        _gameOverSummaryText.text = $"{Localization.ScoreLine(_gm.Score)}\n{_gm.CurrentLevel.GoalText}";
                    else
                        _gameOverSummaryText.text = Localization.GameOverSummary(_gm.Score, _gm.BestScore, bestCat);
                }
            }
        }

        private void HandleScoreChanged(int score, int combo)
        {
            if (_onboardingBanner != null)
                _onboardingBanner.SetActive(_gm.State == GameState.Playing && !_gm.OnboardingCompleted);
            if (_scoreText != null)
                _scoreText.text = score.ToString();
            if (_hudBestText != null)
                _hudBestText.text = _gm.BestScore.ToString();
            if (_menuBestText != null)
                _menuBestText.text = Localization.BestLine(_gm.BestScore);
            if (_comboText != null)
            {
                int mult = Mathf.Min(3, Mathf.Max(1, combo));
                _comboText.text = combo > 1 ? Localization.ComboLabel(mult, combo >= 3) : "";
            }
        }

        private void UpdateEvolutionRings(int targetTier)
        {
            if (_evolutionHighlightRings == null) return;
            for (int i = 0; i < _evolutionHighlightRings.Length; i++)
            {
                if (_evolutionHighlightRings[i] == null) continue;
                Color rc = CatCatalog.GetRarityColor(CatCatalog.MergeTierCats[i].Rarity);
                _evolutionHighlightRings[i].sprite = ProceduralSprites.GetUiSprite(i == targetTier ? "circle_btn_indigo" : "circle_btn_dark");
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
            img.sprite = ProceduralSprites.GetUiPill(pillName);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 160f / Mathf.Max(20f, height);
            img.color = Color.white;
            AddLayoutHeight(obj, height);
            return obj;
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
            bgImage.pixelsPerUnitMultiplier = 160f / Mathf.Max(24f, height);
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
            Stretch(row, 0.07f, 0.10f, 0.94f, 1.00f);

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
            img.pixelsPerUnitMultiplier = 160f / Mathf.Max(24f, height);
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
            Stretch(txt.rectTransform, 0.07f, 0.08f, 0.93f, 1.00f);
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
