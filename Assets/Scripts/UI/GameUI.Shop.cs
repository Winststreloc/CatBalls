using SatisfyRings.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SatisfyRings.UI
{
    public partial class GameUI
    {
        private BoostStore _store;
        private GameObject _shopPopup;
        private Text _shopOwnedText;
        private Text _shopStatusText;
        private Button[] _shopBuyButtons;
        private Text[] _shopPriceTexts;
        private GameObject _secondChancePopup;
        private Text _secondChanceUseText;

        private void BuildShopPopup()
        {
            _shopPopup = CreateFullScreenPanel("ShopPopup", new Color(0.04f, 0.05f, 0.08f, 0.80f));
            var card = CreateCenteredCard(_shopPopup.transform, 1330f, 980f);
            var box = CreateVBox(card.transform, "ShopCard", 20f, new RectOffset(36, 36, 30, 30));
            Stretch(box, 0f, 0f, 1f, 1f);
            box.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;

            var title = CreateText(box, Localization.BoostShop, 56, FontStyle.Bold, CocoaText);
            AddLayoutHeight(title.gameObject, 76f);
            _shopOwnedText = CreateText(box, "", 34, FontStyle.Bold, CocoaMuted);
            FitText(_shopOwnedText, 24, 34);
            AddLayoutHeight(_shopOwnedText.gameObject, 60f);

            _shopBuyButtons = new Button[BoostCatalog.Packs.Length];
            _shopPriceTexts = new Text[BoostCatalog.Packs.Length];
            for (int i = 0; i < BoostCatalog.Packs.Length; i++)
            {
                var pack = BoostCatalog.Packs[i];
                var row = CreateHBox(box, $"Pack_{pack.ProductId}", 20f, 190f);
                var label = CreateText(row, $"{Localization.PackName(pack)}\n<size=32>{Localization.PackDescription(pack)}</size>", 42, FontStyle.Bold, CocoaText);
                label.supportRichText = true;
                label.alignment = TextAnchor.MiddleLeft;
                FitText(label, 24, 42);
                AddFlexibleWidth(label.gameObject, 1f);
                AddLayoutHeight(label.gameObject, 190f);

                string productId = pack.ProductId;
                _shopBuyButtons[i] = CreateChunkyButton(row, "", HoneyGold, CaramelBorder, Color.white, 116f, () => _store.Buy(productId));
                AddLayoutWidth(_shopBuyButtons[i].gameObject, 290f);
                _shopPriceTexts[i] = _shopBuyButtons[i].GetComponentInChildren<Text>();
            }

            _shopStatusText = CreateText(box, "", 36, FontStyle.Bold, MintAccent);
            FitText(_shopStatusText, 24, 36);
            AddLayoutHeight(_shopStatusText.gameObject, 84f);
            CreateChunkyButton(box, Localization.Close, CreamSoft, CaramelBorder, CocoaText, 100f, () => _shopPopup.SetActive(false));
            _shopPopup.SetActive(false);
        }

        private void OpenShop()
        {
            _shopPopup.SetActive(true);
            _store.Refresh();
            RefreshShop();
        }

        private void RefreshShop()
        {
            if (_shopPopup == null || !_shopPopup.activeSelf) return;
            _shopOwnedText.text = Localization.BoostsOwned(_gm.RemoveCharges, _gm.BoughtShakes, _gm.SecondChances);
            _shopStatusText.text = Localization.StoreStatus(_store.Status);
            for (int i = 0; i < BoostCatalog.Packs.Length; i++)
            {
                string productId = BoostCatalog.Packs[i].ProductId;
                _shopPriceTexts[i].text = _store.PriceOf(productId) ?? "…";
                _shopBuyButtons[i].interactable = _store.CanBuy(productId);
            }
        }

        private void BuildSecondChancePopup()
        {
            _secondChancePopup = CreateFullScreenPanel("SecondChancePopup", new Color(0.04f, 0.05f, 0.08f, 0.72f));
            var card = CreateCenteredCard(_secondChancePopup.transform, 640f, 900f);
            var box = CreateVBox(card.transform, "SecondChanceCard", 24f, new RectOffset(38, 38, 34, 34));
            Stretch(box, 0f, 0f, 1f, 1f);
            box.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;

            var title = CreateText(box, Localization.SecondChance, 56, FontStyle.Bold, CocoaText);
            AddLayoutHeight(title.gameObject, 80f);
            var hint = CreateText(box, Localization.SecondChanceHint, 38, FontStyle.Normal, CocoaMuted);
            FitText(hint, 26, 38);
            AddLayoutHeight(hint.gameObject, 130f);
            var use = CreateChunkyButton(box, "", HoneyGold, CaramelBorder, Color.white, 130f, () => _mergeGame.AcceptSecondChance());
            _secondChanceUseText = use.GetComponentInChildren<Text>();
            CreateChunkyButton(box, Localization.EndGame, CreamSoft, CaramelBorder, CocoaText, 112f, () => _mergeGame.DeclineSecondChance());
            _secondChancePopup.SetActive(false);
        }

        private void RefreshSecondChancePopup()
        {
            if (_secondChancePopup == null) return;
            _secondChanceUseText.text = Localization.UseSecondChance(_gm.SecondChances);
            _secondChancePopup.SetActive(_gm.SecondChanceOffered);
        }

        private static void FitText(Text text, int min, int max)
        {
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = min;
            text.resizeTextMaxSize = max;
            text.verticalOverflow = VerticalWrapMode.Truncate;
        }
    }
}
