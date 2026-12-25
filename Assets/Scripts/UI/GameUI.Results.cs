using SatisfyRings.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SatisfyRings.UI
{
    /// <summary>End screen: the biggest cat of the game, the score and the record.</summary>
    public partial class GameUI
    {
        private GameObject _gameOverPanel;
        private RectTransform _gameOverCard;
        private Image _gameOverCat;
        private Text _gameOverCaption;
        private Text _gameOverScore;
        private GameObject _gameOverRecord;
        private Text _gameOverSummary;

        private void BuildGameOverPanel()
        {
            var root = Scrim("GameOverPanel", 0.72f);
            _gameOverPanel = root.gameObject;
            var card = CenterCard(root, ContentWidth, 1160f, null, out _gameOverCat);
            _gameOverCard = card;

            // The biggest cat of the game looks over the top edge of the card.
            Dock(_gameOverCat.rectTransform, Top, new Vector2(0f, 460f), new Vector2(600f, 600f));
            _gameOverCaption = EdgeCaption(card, "");

            var title = Label(card, Localization.GameOver, 48, TextMuted);
            Dock(title.rectTransform, Top, new Vector2(0f, -124f), new Vector2(880f, 68f));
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

            var again = TextButton(card, Localization.PlayAgain, ButtonStyle.Primary, 152f, () => _gm.StartGame());
            Dock(again, Bottom, new Vector2(0f, 208f), new Vector2(904f, 152f));
            var back = TextButton(card, Localization.MainMenu, ButtonStyle.Neutral, 136f, () => _gm.OpenMainMenu());
            Dock(back, Bottom, new Vector2(0f, 48f), new Vector2(904f, 136f));

            _gameOverPanel.SetActive(false);
        }

        private void RefreshGameOver()
        {
            var cat = CatCatalog.MergeTierCats[Mathf.Clamp(_mergeGame.HighestTierReached, 0, CatCatalog.MaxTier)];
            _gameOverCat.sprite = ProceduralSprites.GetStickerSprite(cat);
            bool record = _gm.Score > 0 && _gm.Score >= _gm.BestScore;
            _gameOverCaption.text = (record ? Localization.MemeBoss : Localization.MemeBruh).ToUpperInvariant();
            _gameOverScore.text = FormatScore(_gm.Score);
            _gameOverRecord.SetActive(record);
            float recordSpace = record ? 120f : 0f;
            _gameOverCard.sizeDelta = new Vector2(ContentWidth, 992f + recordSpace);
            Dock(_gameOverSummary.rectTransform, Top, new Vector2(0f, -484f - recordSpace), new Vector2(880f, 112f));
            _gameOverSummary.text = record
                ? Localization.BiggestCat(cat.LocalizedName)
                : $"{Localization.BestLine(FormatScore(_gm.BestScore))}\n{Localization.BiggestCat(cat.LocalizedName)}";
        }
    }
}
