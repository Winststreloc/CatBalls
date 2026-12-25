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
        private Text _gameOverCaption;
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
            var root = Scrim("GameOverPanel", 0.72f);
            _gameOverPanel = root.gameObject;
            var card = CenterCard(root, ContentWidth, 1160f, null, out _gameOverCat);
            _gameOverCard = card;

            // The biggest cat of the game looks over the top edge of the card.
            Dock(_gameOverCat.rectTransform, Top, new Vector2(0f, 460f), new Vector2(600f, 600f));
            _gameOverCaption = EdgeCaption(card, "");

            _gameOverTitle = Label(card, "", 48, TextMuted);
            Dock(_gameOverTitle.rectTransform, Top, new Vector2(0f, -124f), new Vector2(880f, 68f));
            _gameOverScore = Title(card, "", 260, TextMain);
            Dock(_gameOverScore.rectTransform, Top, new Vector2(0f, -196f), new Vector2(880f, 270f));

            var record = Panel(card, "NewRecord", Amber);
            Dock(record, Top, new Vector2(0f, -476f), new Vector2(520f, 104f));
            var recordRow = Row(record.transform, "Row", 16f, 98f);
            Inset((RectTransform)recordRow, 0f, 6f, 0f, 0f);
            Icon(recordRow, "crown", 48f, Night);
            var recordText = Title(recordRow, Localization.NewRecord, 64, Night);
            KeepNaturalWidth(recordText, 76f);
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
            _gameOverCat.sprite = ProceduralSprites.GetStickerSprite(cat);
            bool record = !_gm.IsLevelMode && _gm.Score > 0 && _gm.Score >= _gm.BestScore;
            _gameOverTitle.text = _gm.IsLevelMode ? Localization.LevelFailTitle : Localization.GameOver;
            _gameOverCaption.text = (_gm.IsLevelMode ? Localization.MemeFail : record ? Localization.MemeBoss : Localization.MemeBruh).ToUpperInvariant();
            _gameOverScore.text = FormatScore(_gm.Score);
            _gameOverRecord.SetActive(record);
            float recordSpace = record ? 120f : 0f;
            _gameOverCard.sizeDelta = new Vector2(ContentWidth, 992f + recordSpace);
            Dock(_gameOverSummary.rectTransform, Top, new Vector2(0f, -484f - recordSpace), new Vector2(880f, 112f));
            _gameOverSummary.text = _gm.IsLevelMode
                ? _gm.CurrentLevel.GoalText
                : record ? Localization.BiggestCat(cat.LocalizedName)
                : $"{Localization.BestLine(FormatScore(_gm.BestScore))}\n{Localization.BiggestCat(cat.LocalizedName)}";
            _gameOverBackText.text = _gm.IsLevelMode ? Localization.Levels : Localization.MainMenu;
            _gameOverBackText.text = _gameOverBackText.text.ToUpperInvariant();
        }

        private void BuildLevelCompletePanel()
        {
            var root = Scrim("LevelCompletePanel", 0.72f);
            _levelCompletePanel = root.gameObject;
            var card = CenterCard(root, ContentWidth, 1140f, ProceduralSprites.CoolCatSticker, out var cat);
            Dock(cat.rectTransform, Top, new Vector2(0f, 420f), new Vector2(600f, 600f));
            EdgeCaption(card, Localization.MemeBoss);

            _lcStars = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                bool middle = i == 1;
                float size = middle ? 220f : 170f;
                _lcStars[i] = PopIcon(card, "star", size, Amber);
                Dock(_lcStars[i].rectTransform, Top, new Vector2((i - 1) * 200f, middle ? -112f : -146f), new Vector2(size, size));
            }

            var title = Title(card, Localization.LevelCompleteTitle, 88, TextMain);
            Dock(title.rectTransform, Top, new Vector2(0f, -338f), new Vector2(880f, 100f));
            _lcLevelName = Label(card, "", 44, TextMuted);
            Dock(_lcLevelName.rectTransform, Top, new Vector2(0f, -436f), new Vector2(880f, 60f));
            _lcScore = Title(card, "", 180, TextMain);
            Dock(_lcScore.rectTransform, Top, new Vector2(0f, -494f), new Vector2(880f, 190f));
            _lcCoins = Label(card, "", 46, Coral);
            Dock(_lcCoins.rectTransform, Top, new Vector2(0f, -680f), new Vector2(880f, 68f));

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
                _lcStars[i].color = i < stars ? Amber : Well;
            _lcLevelName.text = $"{Localization.LevelNumber(levelIndex + 1)}  ·  {LevelCatalog.Get(levelIndex).Title}";
            _lcScore.text = FormatScore(_gm.Score);
            _lcCoins.text = coins > 0 ? Localization.CoinsEarned(coins) : "";
            _lcNextButton.gameObject.SetActive(levelIndex + 1 < LevelCatalog.Count);
            _levelCompletePanel.SetActive(true);
        }
    }
}
