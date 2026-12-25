using SatisfyRings.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SatisfyRings.UI
{
    public partial class GameUI
    {
        private BoostStore _store;
        private const float ShopHeight = 1100f;
        private const float ShopStatusHeight = 96f;

        private GameObject _shopPopup;
        private Transform _shopBody;
        private Text[] _shopOwned;
        private Button _shopPawButton;
        private Text _shopPawText;
        private Text _shopStatusText;
        private Button[] _shopBuyButtons;
        private Text[] _shopPriceTexts;
        private GameObject _secondChancePopup;
        private Text _secondChanceUseText;

        private void BuildShopPopup()
        {
            _shopPopup = Popup("ShopPopup", Localization.BoostShop, ShopHeight, ProceduralSprites.GetStickerSprite(CatCatalog.MergeTierCats[5]), Localization.MemeTreat, () => _shopPopup.SetActive(false), out var body);
            _shopBody = body;

            // What the player already has, with the same icons as in the game, and the paws to spend.
            var owned = Row(body, "Owned", Gap, 88f);
            _shopOwned = new[]
            {
                OwnedChip(owned, "remove", Coral),
                OwnedChip(owned, "shake", Mint),
                OwnedChip(owned, "restart", Amber),
                OwnedChip(owned, "paw", Amber)
            };

            _shopPawButton = TextButton(body, "", ButtonStyle.Neutral, 108f, () => _gm.BuyRemoveCharge(), out _shopPawText);

            _shopBuyButtons = new Button[BoostCatalog.Packs.Length];
            _shopPriceTexts = new Text[BoostCatalog.Packs.Length];
            for (int i = 0; i < BoostCatalog.Packs.Length; i++)
            {
                var pack = BoostCatalog.Packs[i];
                var (icon, tint) = PackIcon(pack);
                var row = Box(body, $"Pack_{pack.ProductId}", Raised).transform;
                FixedHeight(row, 196f);
                Dock(PopIcon(row, icon, 104f, tint), new Vector2(0f, 0.5f), new Vector2(28f, 0f), new Vector2(104f, 104f));
                var name = Title(row, Localization.PackName(pack), 62, TextMain, TextAnchor.LowerLeft);
                Dock(name.rectTransform, new Vector2(0f, 1f), new Vector2(156f, -22f), new Vector2(460f, 60f));
                var desc = Label(row, Localization.PackDescription(pack), 34, TextMuted, false, TextAnchor.UpperLeft);
                Dock(desc.rectTransform, new Vector2(0f, 1f), new Vector2(156f, -88f), new Vector2(460f, 88f));

                string productId = pack.ProductId;
                _shopBuyButtons[i] = TextButton(row, "", ButtonStyle.Primary, 120f, () => _store.Buy(productId), out _shopPriceTexts[i]);
                Dock(_shopBuyButtons[i], new Vector2(1f, 0.5f), new Vector2(-28f, 0f), new Vector2(236f, 120f));
                Inset(_shopPriceTexts[i].rectTransform, 16f, ButtonLip, 16f, 0f);
            }

            _shopStatusText = Label(body, "", 38, TextMuted, false);
            FixedHeight(_shopStatusText, ShopStatusHeight);
        }

        private static Text OwnedChip(Transform row, string icon, Color tint)
        {
            var chip = Box(row, $"Owned_{icon}", Well);
            FixedHeight(chip, 88f);
            StretchWidth(chip);
            var content = Row(chip.transform, "Row", 16f, 88f);
            Fill((RectTransform)content);
            PopIcon(content, icon, 60f, tint);
            var count = Title(content, "", 60, TextMain);
            KeepNaturalWidth(count, 72f);
            return count;
        }

        private static (string icon, Color tint) PackIcon(BoostPack pack) => pack.ProductId switch
        {
            BoostCatalog.RemovePackId => ("remove", Coral),
            BoostCatalog.ShakePackId => ("shake", Mint),
            BoostCatalog.SecondChancePackId => ("restart", Amber),
            _ => ("boost", Color.white)
        };

        private void OpenShop()
        {
            _shopPopup.SetActive(true);
            _store.Refresh();
            RefreshShop();
        }

        private void RefreshShop()
        {
            if (!_shopPopup.activeSelf) return;
            _shopOwned[0].text = _gm.RemoveCharges.ToString();
            _shopOwned[1].text = _gm.BoughtShakes.ToString();
            _shopOwned[2].text = _gm.SecondChances.ToString();
            _shopOwned[3].text = _gm.PawCoins.ToString();
            SetButton(_shopPawButton, _shopPawText, ButtonStyle.Neutral, _gm.CanBuyRemoveCharge, Localization.BuyRemove(SaveService.RemoveCostPawCoins));
            string status = Localization.StoreStatus(_store.Status);
            _shopStatusText.text = status;
            _shopStatusText.gameObject.SetActive(status.Length > 0);
            FitPopup(_shopBody, status.Length > 0 ? ShopHeight + Gap + ShopStatusHeight : ShopHeight);
            for (int i = 0; i < BoostCatalog.Packs.Length; i++)
            {
                string productId = BoostCatalog.Packs[i].ProductId;
                SetButton(_shopBuyButtons[i], _shopPriceTexts[i], ButtonStyle.Primary, _store.CanBuy(productId), _store.PriceOf(productId) ?? "…");
            }
        }

        private void BuildSecondChancePopup()
        {
            var root = Scrim("SecondChancePopup", 0.76f);
            _secondChancePopup = root.gameObject;
            var card = CenterCard(root, ContentWidth, 760f, ProceduralSprites.GetStickerSprite(CatCatalog.MergeTierCats[2]), out var cat);
            Dock(cat.rectTransform, Top, new Vector2(0f, 460f), new Vector2(600f, 600f));
            EdgeCaption(card, Localization.MemeWaitWhat);
            var title = Title(card, Localization.SecondChance, 92, TextMain);
            Dock(title.rectTransform, Top, new Vector2(0f, -104f), new Vector2(880f, 104f));
            var hint = Label(card, Localization.SecondChanceHint, 44, TextMuted, false);
            Dock(hint.rectTransform, Top, new Vector2(0f, -216f), new Vector2(840f, 160f));
            var use = TextButton(card, "", ButtonStyle.Primary, 152f, () => _mergeGame.AcceptSecondChance(), out _secondChanceUseText);
            Dock(use, Bottom, new Vector2(0f, 208f), new Vector2(904f, 152f));
            var end = TextButton(card, Localization.EndGame, ButtonStyle.Neutral, 136f, () => _mergeGame.DeclineSecondChance());
            Dock(end, Bottom, new Vector2(0f, 48f), new Vector2(904f, 136f));
            _secondChancePopup.SetActive(false);
        }

        private void RefreshSecondChancePopup()
        {
            _secondChanceUseText.text = Localization.UseSecondChance(_gm.SecondChances).ToUpperInvariant();
            _secondChancePopup.SetActive(_gm.SecondChanceOffered);
        }
    }
}
