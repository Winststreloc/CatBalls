using SatisfyRings.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SatisfyRings.UI
{
    /// <summary>Pause: a sepia freeze frame, "to be continued", above Exit, Restart and Continue.</summary>
    public partial class GameUI
    {
        private GameObject _pausePopup;
        private Image _pauseCat;

        private void BuildPausePopup()
        {
            var root = Scrim("PausePopup", Rgb(0x4A2E16, 0.88f)); // the whole screen turns into an old film
            _pausePopup = root.gameObject;

            var group = Node(root, "PauseGroup");
            group.sizeDelta = new Vector2(ContentWidth, 1240f);
            group.gameObject.AddComponent<UIPopIn>();

            _pauseCat = Picture(group, "PausedCat", null, Color.white);
            Dock(_pauseCat.rectTransform, Top, Vector2.zero, new Vector2(760f, 760f));
            var arrow = Picture(group, "Arrow", ProceduralSprites.GetUiSprite("arrow"), Color.white);
            Dock(arrow.rectTransform, Top, new Vector2(60f, -590f), new Vector2(880f, 199f));
            arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 3f);
            var words = Title(arrow.transform, Localization.MemeToBeContinued, 100, Rgb(0xFFF1D0));
            Inset(words.rectTransform, 130f, 46f, 40f, 46f);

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
            var text = Caption(item, caption, 68, Color.white);
            Dock(text.rectTransform, Bottom, new Vector2(0f, 0f), new Vector2(312f, 96f));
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
