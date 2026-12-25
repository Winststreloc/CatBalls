using SatisfyRings.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SatisfyRings.UI
{
    /// <summary>Pause: a frozen meme cat above Exit, Restart and Continue.</summary>
    public partial class GameUI
    {
        private GameObject _pausePopup;
        private Image _pauseCat;

        private void BuildPausePopup()
        {
            var root = Scrim("PausePopup", 0.9f);
            _pausePopup = root.gameObject;

            var group = Node(root, "PauseGroup");
            group.sizeDelta = new Vector2(ContentWidth, 1060f);
            group.gameObject.AddComponent<UIPopIn>();

            _pauseCat = Picture(group, "PausedCat", null, Color.white);
            Dock(_pauseCat.rectTransform, Top, Vector2.zero, new Vector2(620f, 620f));
            var badge = Picture(_pauseCat.transform, "PauseBadge", ProceduralSprites.GetUiSprite("disc"), Color.white);
            Dock(badge.rectTransform, new Vector2(1f, 0f), new Vector2(-12f, 12f), new Vector2(188f, 188f)); // clear of the face
            Icon(badge.transform, "pause", 108f, Night);

            var row = Row(group, "Actions", 56f, 330f, TextAnchor.UpperCenter);
            Dock(row, Bottom, Vector2.zero, new Vector2(ContentWidth, 330f));
            PauseAction(row, "exit", Localization.Exit, ButtonStyle.Neutral, () =>
            {
                _showLevelsOnMenu = false;
                _gm.OpenMainMenu();
            });
            PauseAction(row, "restart", Localization.Restart, ButtonStyle.Neutral, () => _gm.RestartCurrent());
            PauseAction(row, "play", Localization.Continue, ButtonStyle.Primary, () => _gm.SetPaused(false));

            _pausePopup.SetActive(false);
        }

        private static void PauseAction(Transform row, string icon, string caption, ButtonStyle style, UnityEngine.Events.UnityAction onClick)
        {
            var item = Node(row, $"Pause_{icon}");
            FixedSize(item, 260f, 330f);
            var btn = IconButton(item, icon, style, 220f, 220f, 104f, onClick);
            Dock(btn, Top, Vector2.zero, new Vector2(220f, 220f));
            var text = Label(item, caption, 46, TextMain);
            Dock(text.rectTransform, Bottom, new Vector2(0f, 14f), new Vector2(300f, 68f));
        }

        private void HandlePauseChanged(bool paused)
        {
            bool show = paused && !_gm.SecondChanceOffered;
            if (show)
            {
                int tier = Mathf.Clamp(_mergeGame.HighestTierReached, 0, CatCatalog.MaxTier);
                _pauseCat.sprite = ProceduralSprites.GetPausedCatSprite(CatCatalog.MergeTierCats[tier]);
            }
            _pausePopup.SetActive(show);
            RefreshSecondChancePopup();
        }
    }
}
