using SatisfyRings.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SatisfyRings.UI
{
    public partial class GameUI
    {
        private GameObject _companionPopup;
        private Image _companionPortrait;
        private Text _companionName;
        private Text _companionBalance;
        private Text _companionStats;
        private Button _companionSelect;
        private Text _companionSelectText;
        private Button _companionUpgrade;
        private Text _companionUpgradeText;
        private int _browsedCompanion;

        private void BuildCompanionPopup()
        {
            _companionPopup = Popup("CompanionPopup", Localization.MyCompanions, 1076f, ProceduralSprites.GetStickerSprite(CatCatalog.MergeTierCats[1]), Localization.MemePickMe, () => _companionPopup.SetActive(false), out var body);

            var stage = Box(body, "Stage", Raised, 56);
            FixedHeight(stage, 440f);
            _companionPortrait = Picture(stage.transform, "Kitten", null, Color.white);
            Dock(_companionPortrait.rectTransform, Middle, Vector2.zero, new Vector2(430f, 430f));
            Dock(IconButton(stage.transform, "back", ButtonStyle.Neutral, 112f, 112f, 52f, () => BrowseCompanion(-1)),
                new Vector2(0f, 0.5f), new Vector2(28f, 0f), new Vector2(112f, 112f));
            Dock(IconButton(stage.transform, "next", ButtonStyle.Neutral, 112f, 112f, 52f, () => BrowseCompanion(1)),
                new Vector2(1f, 0.5f), new Vector2(-28f, 0f), new Vector2(112f, 112f));

            _companionName = Title(body, "", 84, TextMain);
            FixedHeight(_companionName, 92f);
            _companionStats = Label(body, "", 42, TextMuted, false);
            FixedHeight(_companionStats, 112f);

            var balance = Row(body, "Balance", 12f, 60f);
            PopIcon(balance, "paw", 60f, Amber);
            _companionBalance = Title(balance, "", 60, TextMain);
            KeepNaturalWidth(_companionBalance, 60f);

            _companionSelect = TextButton(body, "", ButtonStyle.Primary, 132f, () =>
            {
                if (_gm.TrySelectCompanion(_browsedCompanion)) RefreshCompanionPopup();
            }, out _companionSelectText);
            _companionUpgrade = TextButton(body, "", ButtonStyle.Neutral, 132f, () =>
            {
                if (_gm.TryUpgradeCompanion(_browsedCompanion)) RefreshCompanionPopup();
            }, out _companionUpgradeText);
        }

        private void OpenCompanionPopup()
        {
            _browsedCompanion = _gm.ActiveCompanionIndex;
            RefreshCompanionPopup();
            _companionPopup.SetActive(true);
        }

        private void BrowseCompanion(int offset)
        {
            int count = CatCatalog.Skins.Length;
            _browsedCompanion = (_browsedCompanion + offset + count) % count;
            RefreshCompanionPopup();
        }

        private void RefreshCompanionPopup()
        {
            int index = _browsedCompanion;
            int level = _gm.GetCompanionLevel(index);
            int coins = _gm.PawCoins;
            bool unlocked = level > 0;
            bool selected = index == _gm.ActiveCompanionIndex;
            bool maxed = level == CompanionProgress.MaxLevel;
            var companion = CatCatalog.CompanionFace(index);
            _companionPortrait.sprite = ProceduralSprites.GetStickerSprite(companion);
            _companionName.text = $"{companion.LocalizedName}  ·  {index + 1}/{CatCatalog.Skins.Length}".ToUpperInvariant();
            _companionBalance.text = coins.ToString();
            _companionStats.text = unlocked
                ? Localization.CompanionStats(level, CompanionProgress.ScoreBonusPercent(level))
                : companion.LocalizedDescription;

            int unlockCost = CompanionProgress.UnlockCost(index);
            SetButton(_companionSelect, _companionSelectText, ButtonStyle.Primary, unlocked ? !selected : coins >= unlockCost,
                !unlocked ? Localization.UnlockCompanion(unlockCost) : selected ? Localization.Selected : Localization.Select);

            int upgradeCost = CompanionProgress.UpgradeCost(level);
            _companionUpgrade.gameObject.SetActive(unlocked);
            SetButton(_companionUpgrade, _companionUpgradeText, ButtonStyle.Neutral, !maxed && coins >= upgradeCost,
                maxed ? Localization.Max : Localization.UpgradeCompanion(upgradeCost));
        }

        /// <summary>Sets a button's label and availability; the label stays readable on the grey disabled face.</summary>
        private static void SetButton(Button button, Text text, ButtonStyle style, bool enabled, string label)
        {
            button.interactable = enabled;
            text.text = label.ToUpperInvariant();
            text.color = enabled ? OnButton(style) : TextMuted;
        }
    }
}
