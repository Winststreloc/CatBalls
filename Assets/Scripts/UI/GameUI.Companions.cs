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
            _companionPopup = CreateFullScreenPanel("CompanionPopup", new Color(0.04f, 0.05f, 0.08f, 0.80f));
            var card = CreateCenteredCard(_companionPopup.transform, 1250f, 940f);
            var box = CreateVBox(card.transform, "CompanionCard", 26f, new RectOffset(36, 36, 30, 30));
            Stretch(box, 0f, 0f, 1f, 1f);
            box.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            var title = CreateText(box, Localization.MyCompanions, 56, FontStyle.Bold, CocoaText);
            AddLayoutHeight(title.gameObject, 80f);
            _companionBalance = CreateText(box, "", 42, FontStyle.Bold, CocoaMuted);
            AddLayoutHeight(_companionBalance.gameObject, 60f);

            var carousel = CreateHBox(box, "CompanionCarousel", 24f, 320f);
            var row = carousel.GetComponent<HorizontalLayoutGroup>();
            row.childAlignment = TextAnchor.MiddleCenter;
            var previous = CreateChunkyButton(carousel, "‹", CreamSoft, CaramelBorder, CocoaText, 112f, () => BrowseCompanion(-1));
            AddLayoutWidth(previous.gameObject, 132f);
            var portrait = new GameObject("CompanionPreview");
            portrait.transform.SetParent(carousel, false);
            _companionPortrait = portrait.AddComponent<Image>();
            _companionPortrait.preserveAspect = true;
            _companionPortrait.raycastTarget = false;
            AddFlexibleWidth(portrait, 1f);
            AddLayoutHeight(portrait, 320f);
            var next = CreateChunkyButton(carousel, "›", CreamSoft, CaramelBorder, CocoaText, 112f, () => BrowseCompanion(1));
            AddLayoutWidth(next.gameObject, 132f);

            _companionName = CreateText(box, "", 53, FontStyle.Bold, CocoaText);
            AddLayoutHeight(_companionName.gameObject, 76f);
            _companionStats = CreateText(box, "", 38, FontStyle.Bold, CocoaMuted);
            AddLayoutHeight(_companionStats.gameObject, 120f);

            _companionSelect = CreateChunkyButton(box, "", MintAccent, new Color(0.04f, 0.48f, 0.34f, 1f), Color.white, 108f, () =>
            {
                if (!_gm.TrySelectCompanion(_browsedCompanion)) return;
                RefreshPortraits();
                RefreshCompanionPopup();
            });
            _companionSelectText = _companionSelect.GetComponentInChildren<Text>();
            _companionUpgrade = CreateChunkyButton(box, "", HoneyGold, new Color(0.68f, 0.40f, 0.02f, 1f), DarkInk, 108f, () =>
            {
                if (_gm.TryUpgradeCompanion(_browsedCompanion)) RefreshCompanionPopup();
            });
            _companionUpgradeText = _companionUpgrade.GetComponentInChildren<Text>();
            CreateChunkyButton(box, Localization.Close, CreamSoft, CaramelBorder, CocoaText, 92f, () => _companionPopup.SetActive(false));
            _companionPopup.SetActive(false);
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
            var companion = CatCatalog.Skins[index];
            _companionPortrait.sprite = ProceduralSprites.GetCatSprite(companion);
            _companionName.text = $"{companion.LocalizedName}  ·  {index + 1}/{CatCatalog.Skins.Length}";
            _companionBalance.text = Localization.PawCoinsLabel(coins);
            _companionStats.text = unlocked
                ? Localization.CompanionStats(level, CompanionProgress.ScoreBonusPercent(level))
                : companion.LocalizedDescription;

            int unlockCost = CompanionProgress.UnlockCost(index);
            _companionSelect.interactable = unlocked ? !selected : coins >= unlockCost;
            _companionSelectText.text = !unlocked ? Localization.UnlockCompanion(unlockCost)
                : selected ? Localization.Selected : Localization.Select;

            int upgradeCost = CompanionProgress.UpgradeCost(level);
            _companionUpgrade.gameObject.SetActive(unlocked);
            _companionUpgrade.interactable = !maxed && coins >= upgradeCost;
            _companionUpgradeText.text = maxed ? Localization.Max : Localization.UpgradeCompanion(upgradeCost);
        }
    }
}
