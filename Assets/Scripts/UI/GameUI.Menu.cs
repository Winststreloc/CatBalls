using SatisfyRings.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SatisfyRings.UI
{
    /// <summary>Main menu: top three players, the biggest cat found so far, Play and an icon dock.</summary>
    public partial class GameUI
    {
        private const float PodiumHeight = 452f;
        private const float PlayBottom = 252f;
        private const float PlayHeight = 176f;
        private const float MenuMinHeight = 1800f; // below this the cat has no room, so the menu shrinks (iPad)

        private GameObject _mainMenuPanel;
        private Image _menuHeroImg;
        private Text _menuHeroName;
        private Text _menuSpeech;
        private int _menuLine;
        private Text _menuBestText;

        private void BuildMainMenuPanel()
        {
            var panel = FullScreen("MainMenuPanel", true);
            _mainMenuPanel = panel.gameObject;
            var root = Node(panel, "Content");
            Fill(root);
            root.gameObject.AddComponent<MinHeightScaler>().MinHeight = MenuMinHeight;

            bool podium = _gm.Leaderboard.IsAvailable;
            if (podium) BuildPodium(root);

            // The cat takes whatever height is left between the podium and Play.
            var stage = Node(root, "HeroStage");
            Inset(stage, 40f, PlayBottom + PlayHeight + 24f, 40f, podium ? PodiumHeight + 56f : 40f);

            var hero = Node(stage, "Hero");
            Inset(hero, 90f, 180f, 90f, 120f);
            var burst = Picture(hero, "Burst", ProceduralSprites.GetUiSprite("burst"), Color.white);
            Inset(burst.rectTransform, -50f, -50f, -50f, -50f);
            _menuHeroImg = Picture(hero, "Cat", null, Color.white);
            _menuHeroImg.raycastTarget = true;
            Fill(_menuHeroImg.rectTransform);
            var spring = _menuHeroImg.gameObject.AddComponent<UIButtonSpring>();
            var heroBtn = _menuHeroImg.gameObject.AddComponent<Button>();
            heroBtn.transition = Selectable.Transition.None;
            heroBtn.onClick.AddListener(() =>
            {
                spring.Punch();
                PreviewCat(_gm.HighestUnlockedTier);
            });

            _menuSpeech = Speech(stage, "", new Vector2(0.5f, 1f), new Vector2(50f, -160f), new Vector2(450f, 150f));

            _menuHeroName = Caption(stage, "", 132, Color.white);
            Dock(_menuHeroName.rectTransform, Bottom, new Vector2(0f, 150f), new Vector2(1000f, 150f));

            var best = Row(stage, "Best", 20f, 130f);
            Dock(best, Bottom, new Vector2(0f, 14f), new Vector2(900f, 130f));
            PopIcon(best, "crown", 92f, Amber);
            _menuBestText = Caption(best, "", 124, Amber);
            KeepNaturalWidth(_menuBestText, 130f);

            var play = TextButton(root, Localization.Play, ButtonStyle.Primary, PlayHeight, () => _gm.StartGame());
            Dock(play, Bottom, new Vector2(0f, PlayBottom), new Vector2(ContentWidth, PlayHeight));

            var dock = Row(root, "Dock", Gap, 160f);
            Dock(dock, Bottom, new Vector2(0f, 56f), new Vector2(ContentWidth, 160f));
            DockButton(dock, "paw", OpenCompanionPopup);
            DockButton(dock, "boost", OpenShop);
            if (_gm.PlatformGames.IsAvailable) DockButton(dock, "trophy", OpenAchievements);
            DockButton(dock, "settings", OpenSettings);

            RefreshPortraits();
        }

        private static void DockButton(Transform dock, string icon, UnityEngine.Events.UnityAction onClick) =>
            StretchWidth(IconButton(dock, icon, ButtonStyle.Neutral, 0f, 160f, 80f, onClick));

        private void OpenAchievements()
        {
            // Only Game Center has no window of its own to offer here, so the cat says what to do.
            if (!_gm.PlatformGames.Open()) _menuSpeech.text = Localization.GameCenterSignIn.ToUpperInvariant();
        }

        private void PreviewCat(int tier)
        {
            ProceduralAudio.Instance?.PlayCatPreview(tier);
            HapticService.Trigger(HapticStrength.Light);
            ShowCatInfo(tier);
        }

        private void RefreshPortraits()
        {
            var cat = CatCatalog.MergeTierCats[_gm.HighestUnlockedTier];
            _menuHeroImg.sprite = ProceduralSprites.GetStickerSprite(cat);
            _menuHeroName.text = $"{cat.LocalizedName} {_gm.HighestUnlockedTier + 1}/{CatCatalog.MergeTierCats.Length}".ToUpperInvariant();
            var lines = Localization.MenuLines;
            _menuSpeech.text = lines[_menuLine++ % lines.Length].ToUpperInvariant();
            RefreshBest();
        }

        private void RefreshBest()
        {
            string best = FormatScore(_gm.BestScore);
            if (_menuBestText != null) _menuBestText.text = best;
            if (_hudBestText != null) _hudBestText.text = best;
        }

        /// <summary>Groups thousands with a thin gap that reads the same in every language.</summary>
        private static string FormatScore(int score) => score.ToString("N0", ScoreFormat);

        private static readonly System.Globalization.NumberFormatInfo ScoreFormat = new() { NumberGroupSeparator = " " };
    }
}
