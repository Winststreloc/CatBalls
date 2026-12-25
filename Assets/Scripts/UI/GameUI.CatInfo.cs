using SatisfyRings.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SatisfyRings.UI
{
    public partial class GameUI
    {
        private GameObject _catInfoPopup;
        private Image _catInfoPortrait;
        private Text _catInfoName;
        private Text _catInfoStage;
        private Text _catInfoDesc;
        private int _activeCatInfoTier;

        private void BuildCatInfoPopup()
        {
            var root = Scrim("CatInfoPopup", 0.82f);
            _catInfoPopup = root.gameObject;
            var card = CenterCard(root, 880f, 800f, null, out _catInfoPortrait);

            // The whole sticker is the picture here, so it stands in front of the card.
            _catInfoPortrait.transform.SetAsLastSibling();
            Dock(_catInfoPortrait.rectTransform, Top, new Vector2(0f, 300f), new Vector2(620f, 620f));
            _catInfoPortrait.raycastTarget = true;
            var spring = _catInfoPortrait.gameObject.AddComponent<UIButtonSpring>();
            var btn = _catInfoPortrait.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            UnityEngine.Events.UnityAction playSound = () =>
            {
                spring.Punch();
                ProceduralAudio.Instance?.PlayCatPreview(_activeCatInfoTier);
                HapticService.Trigger(HapticStrength.Light);
            };
            btn.onClick.AddListener(playSound);

            var sound = IconButton(_catInfoPortrait.transform, "sound", ButtonStyle.Primary, 120f, 120f, 60f, playSound);
            Dock(sound, new Vector2(1f, 0f), new Vector2(-10f, 20f), new Vector2(120f, 120f));
            var close = IconButton(card, "close", ButtonStyle.Neutral, 104f, 104f, 44f, () => _catInfoPopup.SetActive(false));
            Dock(close, new Vector2(1f, 1f), new Vector2(-36f, -36f), new Vector2(104f, 104f));

            _catInfoName = Title(card, "", 112, TextMain);
            Dock(_catInfoName.rectTransform, Top, new Vector2(0f, -324f), new Vector2(784f, 124f));
            _catInfoStage = Label(card, "", 40, TextMuted);
            Dock(_catInfoStage.rectTransform, Top, new Vector2(0f, -456f), new Vector2(784f, 56f));
            _catInfoDesc = Label(card, "", 44, TextMain, false);
            Dock(_catInfoDesc.rectTransform, Top, new Vector2(0f, -548f), new Vector2(752f, 200f));

            _catInfoPopup.SetActive(false);
        }

        private void ShowCatInfo(int tier)
        {
            if (!_gm.IsMemeTierUnlocked(tier)) return;
            _activeCatInfoTier = tier;
            var cat = CatCatalog.MergeTierCats[tier];
            _catInfoPortrait.sprite = ProceduralSprites.GetStickerSprite(cat);
            _catInfoName.text = cat.LocalizedName.ToUpperInvariant();
            _catInfoStage.text = $"{Localization.CatStage(tier + 1, CatCatalog.MergeTierCats.Length)}  ·  {Localization.Rarity(cat.Rarity)}";
            _catInfoDesc.text = cat.LocalizedDescription;
            _catInfoPopup.SetActive(true);
        }
    }
}
