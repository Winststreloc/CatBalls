using SatisfyRings.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SatisfyRings.UI
{
    /// <summary>End screens: game over, level failed and level complete.</summary>
    public partial class GameUI
    {
        private GameObject _gameOverPanel;
        private RectTransform _gameOverCard;
        private Image _gameOverCat;
        private Text _gameOverTitle;
        private Text _gameOverScore;
        private GameObject _gameOverRecord;
        private Text _gameOverSummary;
        private Text _gameOverBackText;

        private GameObject _levelCompletePanel;
        private Image[] _lcStars;
        private Text _lcLevelName;
        private Text _lcScore;
        private Text _lcCoins;
        private Button _lcNextButton;

        private void BuildGameOverPanel()
        {
            var root = Scrim("GameOverPanel", 0.82f);
            _gameOverPanel = root.gameObject;
            var card = CenterCard(root, ContentWidth, 1160f);
            _gameOverCard = card;

            // The biggest cat of the game sits on the top edge of the card.
            _gameOverCat = Picture(card, "BiggestCat", null, Color.white);
            Dock(_gameOverCat.rectTransform, Top, new Vector2(0f, 170f), new Vector2(400f, 400f));

            _gameOverTitle = Label(card, "", 52, TextMuted);
            Dock(_gameOverTitle.rectTransform, Top, new Vector2(0f, -262f), new Vector2(880f, 72f));
            _gameOverScore = Label(card, "", 176, TextMain);
            Dock(_gameOverScore.rectTransform, Top, new Vector2(0f, -338f), new Vector2(880f, 196f));

            var record = Box(card, "NewRecord", Amber);
            Dock(record, Top, new Vector2(0f, -556f), new Vector2(480f, 88f));
            var recordRow = Row(record.transform, "Row", 16f, 88f);
            Fill((RectTransform)recordRow);
            Icon(recordRow, "crown", 48f, Night);
            var recordText = Label(recordRow, Localization.NewRecord, 40, Night);
            KeepNaturalWidth(recordText, 56f);
            _gameOverRecord = record.gameObject;

            _gameOverSummary = Label(card, "", 44, TextMuted);

            var again = TextButton(card, Localization.PlayAgain, ButtonStyle.Primary, 152f, () => _gm.RestartCurrent());
            Dock(again, Bottom, new Vector2(0f, 208f), new Vector2(904f, 152f));
            var back = TextButton(card, "", ButtonStyle.Neutral, 136f, () =>
            {
                _showLevelsOnMenu = _gm.IsLevelMode;
                _gm.OpenMainMenu();
            }, out _gameOverBackText);
            Dock(back, Bottom, new Vector2(0f, 48f), new Vector2(904f, 136f));

            _gameOverPanel.SetActive(false);
        }

        private void RefreshGameOver()
        {
            var cat = CatCatalog.MergeTierCats[Mathf.Clamp(_mergeGame.HighestTierReached, 0, CatCatalog.MaxTier)];
            _gameOverCat.sprite = ProceduralSprites.GetCatSprite(cat);
            _gameOverTitle.text = _gm.IsLevelMode ? Localization.LevelFailTitle : Localization.GameOver;
            _gameOverScore.text = FormatScore(_gm.Score);
            bool record = !_gm.IsLevelMode && _gm.Score > 0 && _gm.Score >= _gm.BestScore;
            _gameOverRecord.SetActive(record);
            float recordSpace = record ? 104f : 0f;
            _gameOverCard.sizeDelta = new Vector2(ContentWidth, 1056f + recordSpace);
            Dock(_gameOverSummary.rectTransform, Top, new Vector2(0f, -552f - recordSpace), new Vector2(880f, 112f));
            _gameOverSummary.text = _gm.IsLevelMode
                ? _gm.CurrentLevel.GoalText
                : record ? Localization.BiggestCat(cat.LocalizedName)
                : $"{Localization.BestLine(FormatScore(_gm.BestScore))}\n{Localization.BiggestCat(cat.LocalizedName)}";
            _gameOverBackText.text = _gm.IsLevelMode ? Localization.Levels : Localization.MainMenu;
        }

        private void BuildLevelCompletePanel()
        {
            var root = Scrim("LevelCompletePanel", 0.82f);
            _levelCompletePanel = root.gameObject;
            var card = CenterCard(root, ContentWidth, 1080f);

            _lcStars = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                bool middle = i == 1;
                float size = middle ? 260f : 200f;
                _lcStars[i] = Icon(card, "star", size, Amber);
                Dock(_lcStars[i].rectTransform, Top, new Vector2((i - 1) * 232f, middle ? 40f : -20f), new Vector2(size, size));
            }

            var title = Label(card, Localization.LevelCompleteTitle, 68, TextMain);
            Dock(title.rectTransform, Top, new Vector2(0f, -256f), new Vector2(880f, 92f));
            _lcLevelName = Label(card, "", 44, TextMuted);
            Dock(_lcLevelName.rectTransform, Top, new Vector2(0f, -352f), new Vector2(880f, 60f));
            _lcScore = Label(card, "", 140, TextMain);
            Dock(_lcScore.rectTransform, Top, new Vector2(0f, -424f), new Vector2(880f, 160f));
            _lcCoins = Label(card, "", 48, Amber);
            Dock(_lcCoins.rectTransform, Top, new Vector2(0f, -592f), new Vector2(880f, 68f));

            _lcNextButton = TextButton(card, Localization.NextLevel, ButtonStyle.Primary, 152f, () => _gm.StartLevel(_gm.CurrentLevelIndex + 1));
            Dock(_lcNextButton, Bottom, new Vector2(0f, 208f), new Vector2(904f, 152f));
            var row = Row(card, "Secondary", Gap, 136f);
            Dock(row, Bottom, new Vector2(0f, 48f), new Vector2(904f, 136f));
            StretchWidth(TextButton(row, Localization.Retry, ButtonStyle.Neutral, 136f, () => _gm.RestartCurrent()));
            StretchWidth(TextButton(row, Localization.Levels, ButtonStyle.Neutral, 136f, () =>
            {
                _showLevelsOnMenu = true;
                _gm.OpenMainMenu();
            }));

            _levelCompletePanel.SetActive(false);
        }

        private void HandleLevelCompleted(int levelIndex, int stars, int coins)
        {
            for (int i = 0; i < _lcStars.Length; i++)
                _lcStars[i].color = i < stars ? Amber : Raised;
            _lcLevelName.text = $"{Localization.LevelNumber(levelIndex + 1)}  ·  {LevelCatalog.Get(levelIndex).Title}";
            _lcScore.text = FormatScore(_gm.Score);
            _lcCoins.text = coins > 0 ? Localization.CoinsEarned(coins) : "";
            _lcNextButton.gameObject.SetActive(levelIndex + 1 < LevelCatalog.Count);
            _levelCompletePanel.SetActive(true);
        }
    }
}
