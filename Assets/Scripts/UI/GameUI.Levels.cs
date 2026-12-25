using SatisfyRings.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SatisfyRings.UI
{
    public partial class GameUI
    {
        private GameObject _levelSelectPanel;
        private Transform _levelGrid;
        private Text _levelCoinsText;
        private Button _buyRemoveButton;
        private bool _showLevelsOnMenu;

        private void BuildLevelSelectPanel()
        {
            var root = FullScreen("LevelSelectPanel", true);
            _levelSelectPanel = root.gameObject;

            var back = IconButton(root, "back", ButtonStyle.Neutral, 120f, 120f, 56f, CloseLevelSelect);
            Dock(back, new Vector2(0f, 1f), new Vector2(40f, -40f), new Vector2(120f, 120f));
            var title = Label(root, Localization.Levels, 68, TextMain);
            Dock(title.rectTransform, Top, new Vector2(0f, -40f), new Vector2(560f, 120f));

            var coins = Box(root, "Coins", Surface);
            Dock(coins, new Vector2(1f, 1f), new Vector2(-40f, -50f), new Vector2(184f, 100f));
            var coinsRow = Row(coins.transform, "Row", 12f, 100f);
            Fill((RectTransform)coinsRow);
            Icon(coinsRow, "paw", 48f, Amber);
            _levelCoinsText = Label(coinsRow, "", 48, TextMain);
            KeepNaturalWidth(_levelCoinsText, 64f);

            var grid = Node(root, "LevelGrid").gameObject.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.cellSize = new Vector2(317f, 340f);
            grid.spacing = new Vector2(Gap, Gap);
            grid.childAlignment = TextAnchor.UpperCenter;
            Dock(grid, Top, new Vector2(0f, -208f), new Vector2(ContentWidth, 1432f));
            _levelGrid = grid.transform;

            _buyRemoveButton = TextButton(root, Localization.BuyRemove(SaveService.RemoveCostPawCoins), ButtonStyle.Neutral, 128f, TryBuyRemove);
            Dock(_buyRemoveButton, Bottom, new Vector2(0f, 48f), new Vector2(ContentWidth, 128f));

            _levelSelectPanel.SetActive(false);
        }

        private void RebuildLevelGrid()
        {
            for (int i = _levelGrid.childCount - 1; i >= 0; i--)
                DestroyImmediate(_levelGrid.GetChild(i).gameObject);

            for (int i = 0; i < LevelCatalog.Count; i++)
            {
                int index = i;
                bool unlocked = _gm.IsLevelUnlocked(i);
                int stars = _gm.GetLevelStars(i);
                bool current = unlocked && stars == 0;

                var card = Box(_levelGrid, $"Level_{i + 1}", current ? Amber : unlocked ? Lifted : Fade(Surface, 0.7f), 56);
                card.gameObject.AddComponent<UIButtonSpring>();
                var btn = card.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.interactable = unlocked;
                btn.onClick.AddListener(() =>
                {
                    _showLevelsOnMenu = false;
                    _gm.StartLevel(index);
                });

                var number = Label(card.transform, (i + 1).ToString(), 104, current ? Night : unlocked ? TextMain : Faint);
                Dock(number.rectTransform, Top, new Vector2(0f, -28f), new Vector2(240f, 116f));
                var name = Label(card.transform, LevelCatalog.Get(i).Title, 36, current ? Night : unlocked ? TextMuted : Faint);
                Dock(name.rectTransform, Top, new Vector2(0f, -148f), new Vector2(273f, 84f));

                if (!unlocked)
                    Dock(Icon(card.transform, "lock", 52f, Faint), Bottom, new Vector2(0f, 36f), new Vector2(52f, 52f));
                else if (current)
                    Dock(Icon(card.transform, "play", 60f, Night), Bottom, new Vector2(0f, 32f), new Vector2(60f, 60f));
                else
                    for (int s = 0; s < 3; s++)
                        Dock(Icon(card.transform, "star", 56f, s < stars ? Amber : Well), Bottom, new Vector2((s - 1) * 68f, 34f), new Vector2(56f, 56f));
            }
        }

        private void OpenLevelSelect()
        {
            _showLevelsOnMenu = true;
            RefreshLevelSelect();
            _mainMenuPanel.SetActive(false);
            _levelSelectPanel.SetActive(true);
        }

        private void CloseLevelSelect()
        {
            _showLevelsOnMenu = false;
            _levelSelectPanel.SetActive(false);
            _mainMenuPanel.SetActive(true);
        }

        private void RefreshLevelSelect()
        {
            RebuildLevelGrid();
            RefreshWallet();
        }

        private void RefreshWallet()
        {
            _levelCoinsText.text = _gm.PawCoins.ToString();
            _buyRemoveButton.interactable = _gm.CanBuyRemoveCharge;
        }

        private void TryBuyRemove()
        {
            if (!_gm.BuyRemoveCharge()) ProceduralAudio.Instance?.PlayFail();
        }
    }
}
