using SatisfyRings.CatMerge;
using SatisfyRings.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SatisfyRings.UI
{
    /// <summary>
    /// Builds the whole interface in code and shows the screen that matches the game state.
    /// Each screen has its own GameUI.*.cs file; colours and shared building blocks are in GameUI.Kit.cs.
    /// </summary>
    public partial class GameUI : MonoBehaviour
    {
        private GameManager _gm;
        private CatMergeGame _mergeGame;

        private Canvas _canvas;
        private CanvasScaler _canvasScaler;
        private RectTransform _safeRoot;
        private int _lastScreenW;
        private int _lastScreenH;

        public void Bind(GameManager gm, CatMergeGame mergeGame, BoostStore store)
        {
            _gm = gm;
            _mergeGame = mergeGame;
            _store = store;

            EnsureEventSystem();
            BuildAll();

            _gm.OnStateChanged += HandleStateChanged;
            _gm.OnPauseChanged += HandlePauseChanged;
            _gm.OnScoreChanged += HandleScoreChanged;
            _gm.OnNextCatChanged += HandleNextCatChanged;
            _gm.OnToast += HandleToast;
            _gm.OnSkillsChanged += HandleSkillsChanged;
            _gm.OnLevelCompleted += HandleLevelCompleted;
            _gm.OnMemeTierUnlocked += HandleMemeTierUnlocked;
            _store.OnChanged += RefreshShop;
            Localization.OnLanguageChanged += HandleLanguageChanged;
        }

        private void OnDestroy()
        {
            if (_gm == null) return;
            _gm.OnStateChanged -= HandleStateChanged;
            _gm.OnPauseChanged -= HandlePauseChanged;
            _gm.OnScoreChanged -= HandleScoreChanged;
            _gm.OnNextCatChanged -= HandleNextCatChanged;
            _gm.OnToast -= HandleToast;
            _gm.OnSkillsChanged -= HandleSkillsChanged;
            _gm.OnLevelCompleted -= HandleLevelCompleted;
            _gm.OnMemeTierUnlocked -= HandleMemeTierUnlocked;
            _store.OnChanged -= RefreshShop;
            Localization.OnLanguageChanged -= HandleLanguageChanged;
        }

        private void Update()
        {
            if (_gm == null) return;
            var cam = Camera.main;
            bool toTexture = cam != null && cam.targetTexture != null;
            int width = toTexture ? cam.pixelWidth : Screen.width;
            int height = toTexture ? cam.pixelHeight : Screen.height;
            if (width != _lastScreenW || height != _lastScreenH) ApplyCanvasScale(width, height);

            TickToast();
            if (_gm.State == GameState.Playing) RefreshHudDynamic();
        }

        private void BuildAll()
        {
            BuildCanvas();
            BuildMainMenuPanel();
            BuildLevelSelectPanel();
            BuildHudPanel();
            BuildPausePopup();
            BuildGameOverPanel();
            BuildLevelCompletePanel();
            BuildCompanionPopup();
            BuildShopPopup();
            BuildLeaderboardPopup();
            BuildSecondChancePopup();
            BuildSettingsPopup();
            BuildResetConfirmPopup();
            BuildCatInfoPopup();
            HandleScoreChanged(_gm.Score);
            HandleStateChanged(_gm.State);
        }

        private static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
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
            ApplyCanvasScale(Screen.width, Screen.height);

            canvasObj.AddComponent<GraphicRaycaster>();

            _safeRoot = Node(canvasObj.transform, "SafeAreaRoot");
            Fill(_safeRoot);
            _safeRoot.gameObject.AddComponent<SafeAreaFitter>();
        }

        /// <summary>
        /// Portrait: lock logical width to 1080 so UI never squashes horizontally on tall phones.
        /// Landscape: lock logical height instead so popups and menus still fit vertically.
        /// </summary>
        private void ApplyCanvasScale(int width, int height)
        {
            _lastScreenW = width;
            _lastScreenH = height;
            _canvasScaler.matchWidthOrHeight = width > height ? 1f : 0f;
        }

        private void HandleStateChanged(GameState state)
        {
            bool menu = state == GameState.MainMenu;
            bool playing = state == GameState.Playing;
            _mainMenuPanel.SetActive(menu && !_showLevelsOnMenu);
            _levelSelectPanel.SetActive(menu && _showLevelsOnMenu);
            _hudPanel.SetActive(playing);
            _gameOverPanel.SetActive(state == GameState.GameOver);
            _levelCompletePanel.SetActive(state == GameState.LevelComplete);
            _catInfoPopup.SetActive(false);
            if (!playing) _pausePopup.SetActive(false);
            if (!menu)
            {
                _companionPopup.SetActive(false);
                _shopPopup.SetActive(false);
                _settingsPopup.SetActive(false);
                _resetConfirmPopup.SetActive(false);
                if (_leaderboardPopup != null) _leaderboardPopup.SetActive(false);
            }

            if (menu)
            {
                RefreshPortraits();
                RefreshLevelSelect();
                RefreshPodium();
            }
            else if (playing) RefreshHudForSession();
            else if (state == GameState.GameOver) RefreshGameOver();
        }

        private void HandleScoreChanged(int score)
        {
            _scoreText.text = FormatScore(score);
            RefreshBest();
        }

        private void HandleSkillsChanged()
        {
            RefreshWallet();
            RefreshShop();
        }

        /// <summary>Settings open only from the main menu, so a language change never meets a running game.</summary>
        private void HandleLanguageChanged(AppLanguage _)
        {
            bool settingsOpen = _settingsPopup.activeSelf;
            DestroyImmediate(_canvas.gameObject);
            BuildAll();
            _settingsPopup.SetActive(settingsOpen);
        }
    }
}
