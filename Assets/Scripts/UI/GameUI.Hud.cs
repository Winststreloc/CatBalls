using SatisfyRings.CatMerge;
using SatisfyRings.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SatisfyRings.UI
{
    /// <summary>
    /// In-game HUD. The top bar and the bottom deck must keep the heights set in CatMergeGame,
    /// because the play area is measured from them and online scores depend on its size.
    /// </summary>
    public partial class GameUI
    {
        private sealed class BoosterButton
        {
            public Image Face;
            public Image Icon;
            public Text Count;
            public Color Tint;
            public int ShownCount = -1;
            public bool ShownArmed;
        }

        private GameObject _hudPanel;
        private Text _scoreText;
        private Text _hudBestText;
        private GameObject _hudBestRow;
        private Image _nextCatPreviewImg;
        private GameObject _levelBar;
        private Text _objectiveText;
        private Text _dropsText;
        private RectTransform _levelProgressFill;
        private int _shownDropsLeft = -1;
        private GameObject _hintCard;
        private Text _hintText;
        private GameObject _toast;
        private Text _toastText;
        private float _toastTimer;
        private BoosterButton _removeBooster;
        private BoosterButton _shakeBooster;
        private Image[] _chainPortraits;
        private GameObject[] _chainLocks;

        private void BuildHudPanel()
        {
            var root = FullScreen("HudPanel", false);
            _hudPanel = root.gameObject;
            BuildTopBar(root);
            BuildLevelBar(root);
            BuildDeck(root);

            _hintCard = Notice(root, "Hint", Surface, TextMain, out _hintText);
            Dock(_hintCard.transform, Bottom, new Vector2(0f, CatMergeGame.BottomPanelCanvasHeight + 24f), new Vector2(ContentWidth, 128f));

            _toast = Notice(root, "Toast", Amber, Night, out _toastText);
            Dock(_toast.transform, Top, new Vector2(0f, -(CatMergeGame.TopHudCanvasHeight + 176f)), new Vector2(840f, 104f));
        }

        private void BuildTopBar(Transform root)
        {
            var pause = IconButton(root, "pause", ButtonStyle.Neutral, 136f, 136f, 64f, () => _gm.SetPaused(true));
            Dock(pause, new Vector2(0f, 1f), new Vector2(32f, -44f), new Vector2(136f, 136f));

            _scoreText = Caption(root, "0", 160, Color.white);
            Dock(_scoreText.rectTransform, Top, new Vector2(0f, -14f), new Vector2(600f, 160f));

            var best = Row(root, "Best", 12f, 60f);
            Dock(best, Top, new Vector2(0f, -168f), new Vector2(500f, 60f));
            _hudBestRow = best.gameObject;
            PopIcon(best, "crown", 52f, Amber);
            _hudBestText = Caption(best, "", 54, Color.white);
            KeepNaturalWidth(_hudBestText, 60f);

            var next = Panel(root, "Next", Surface);
            Dock(next, new Vector2(1f, 1f), new Vector2(-32f, -36f), new Vector2(148f, 176f));
            var caption = Title(next.transform, Localization.Next, 42, TextMain);
            Dock(caption.rectTransform, Top, new Vector2(0f, -10f), new Vector2(128f, 48f));
            _nextCatPreviewImg = Picture(next.transform, "Cat", null, Color.white);
            Dock(_nextCatPreviewImg.rectTransform, Bottom, new Vector2(0f, 20f), new Vector2(98f, 98f));
        }

        private void BuildLevelBar(Transform root)
        {
            var bar = Panel(root, "LevelBar", Surface);
            bar.raycastTarget = false;
            Dock(bar, Top, new Vector2(0f, -(CatMergeGame.TopHudCanvasHeight + 12f)), new Vector2(1016f, 112f));
            _levelBar = bar.gameObject;

            _objectiveText = Label(bar.transform, "", 36, TextMain, true, TextAnchor.MiddleLeft);
            Dock(_objectiveText.rectTransform, new Vector2(0f, 1f), new Vector2(32f, -12f), new Vector2(560f, 52f));
            _dropsText = Label(bar.transform, "", 34, TextMuted, true, TextAnchor.MiddleRight);
            Dock(_dropsText.rectTransform, new Vector2(1f, 1f), new Vector2(-32f, -12f), new Vector2(380f, 52f));

            var track = Node(bar.transform, "Track").gameObject.AddComponent<Image>();
            SetBar(track, Well);
            Dock(track, Bottom, new Vector2(0f, 24f), new Vector2(952f, 20f));
            var fill = Node(track.transform, "Fill").gameObject.AddComponent<Image>();
            SetBar(fill, Coral);
            _levelProgressFill = fill.rectTransform;
        }

        private static void SetBar(Image img, Color color)
        {
            img.sprite = ProceduralSprites.GetUiShape("round_36");
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 3.6f; // 10 unit corners: fully rounded ends on a 20 unit bar
            img.color = color;
            img.raycastTarget = false;
        }

        private static GameObject Notice(Transform root, string name, Color fill, Color textColor, out Text text)
        {
            var box = Panel(root, name, fill);
            box.raycastTarget = false;
            box.gameObject.AddComponent<UIPopIn>();
            text = Label(box.transform, "", 42, textColor);
            Inset(text.rectTransform, 36f, 16f, 36f, 10f);
            box.gameObject.SetActive(false);
            return box.gameObject;
        }

        private void BuildDeck(Transform root)
        {
            var deck = Node(root, "Deck").gameObject.AddComponent<Image>();
            deck.color = Night;
            var rect = deck.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(1f, 0f);
            rect.offsetMin = new Vector2(-240f, -240f);
            rect.offsetMax = new Vector2(240f, CatMergeGame.BottomPanelCanvasHeight);
            var face = Node(rect, "Face").gameObject.AddComponent<Image>();
            face.color = Amber;
            Inset(face.rectTransform, 0f, 0f, 0f, 8f); // the dark edge on top is the floor of the jar

            var row = Row(root, "Boosters", Gap, 128f);
            Dock(row, Bottom, new Vector2(0f, CatMergeGame.BottomPanelCanvasHeight - 156f), new Vector2(1016f, 128f));
            _removeBooster = CreateBooster(row, "remove", Coral, () => _mergeGame.ToggleRemoveMode());
            _shakeBooster = CreateBooster(row, "shake", Mint, () => _mergeGame.UseShake());

            BuildCatChain(root);
        }

        private static BoosterButton CreateBooster(Transform row, string icon, Color tint, UnityEngine.Events.UnityAction onClick)
        {
            var btn = ButtonBase(row, $"Booster_{icon}", ButtonStyle.Neutral, onClick);
            FixedHeight(btn, 128f);
            StretchWidth(btn);
            var content = Row(btn.transform, "Content", 20f, 118f);
            Inset((RectTransform)content, 0f, ButtonLip, 0f, 0f);
            var image = PopIcon(content, icon, 88f, tint);
            var count = Title(content, "", 84, TextMain);
            KeepNaturalWidth(count, 100f);
            return new BoosterButton { Face = (Image)btn.targetGraphic, Icon = image, Count = count, Tint = tint };
        }

        /// <summary>All eleven cats in merge order, growing from left to right like they do in the game.</summary>
        private void BuildCatChain(Transform root)
        {
            const float smallest = 62f;
            const float largest = 104f;
            const float width = 1016f;
            int count = CatCatalog.MergeTierCats.Length;
            float gap = (width - count * (smallest + largest) * 0.5f) / (count - 1);

            var strip = Node(root, "CatChain");
            Dock(strip, Bottom, new Vector2(0f, 36f), new Vector2(width, 120f));
            _chainPortraits = new Image[count];
            _chainLocks = new GameObject[count];

            float x = 0f;
            for (int i = 0; i < count; i++)
            {
                int tier = i;
                float size = Mathf.Lerp(smallest, largest, i / (count - 1f));
                var cat = Picture(strip, $"Cat_{i}", ProceduralSprites.GetCatSprite(CatCatalog.MergeTierCats[i]), Color.white);
                cat.raycastTarget = true;
                Dock(cat.rectTransform, new Vector2(0f, 0.5f), new Vector2(x, 0f), new Vector2(size, size));
                x += size + gap;

                var spring = cat.gameObject.AddComponent<UIButtonSpring>();
                var btn = cat.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() =>
                {
                    if (_gm.IsMemeTierUnlocked(tier))
                    {
                        PreviewCat(tier);
                        return;
                    }
                    spring.Punch();
                    HapticService.Trigger(HapticStrength.Light);
                    _gm.ShowToast(Localization.CatLockedHint);
                });

                var cover = Picture(cat.transform, "Lock", ProceduralSprites.GetUiSprite("disc"), Rgb(0xD9A800));
                Fill(cover.rectTransform);
                Icon(cover.transform, "lock", size * 0.46f, Fade(Night, 0.55f));
                _chainPortraits[i] = cat;
                _chainLocks[i] = cover.gameObject;
            }
            RefreshCatChain();
        }

        private void RefreshCatChain()
        {
            for (int i = 0; i < _chainLocks.Length; i++)
                _chainLocks[i].SetActive(!_gm.IsMemeTierUnlocked(i));
        }

        private void HandleMemeTierUnlocked(int _)
        {
            RefreshPortraits();
            RefreshCatChain();
        }

        private void HandleNextCatChanged(int tier)
        {
            int index = Mathf.Clamp(tier, 0, CatCatalog.MaxTier);
            _nextCatPreviewImg.sprite = ProceduralSprites.GetCatSprite(CatCatalog.MergeTierCats[index]);
        }

        private void HandleToast(string message)
        {
            _toastText.text = message;
            _toast.SetActive(false); // replays the pop when a toast is already showing
            _toast.SetActive(true);
            _toastTimer = 2.6f;
        }

        private void TickToast()
        {
            if (_toastTimer <= 0f) return;
            _toastTimer -= Time.unscaledDeltaTime;
            if (_toastTimer <= 0f) _toast.SetActive(false);
        }

        /// <summary>Resets the HUD when a game starts.</summary>
        private void RefreshHudForSession()
        {
            var level = _gm.IsLevelMode ? _gm.CurrentLevel : null;
            _levelBar.SetActive(level != null);
            _hudBestRow.SetActive(level == null); // the record belongs to endless mode
            if (level != null) _objectiveText.text = level.GoalText;
            _hintText.text = level != null ? level.Hint : Localization.OnboardingHint;
            _shownDropsLeft = -1;
            _toastTimer = 0f;
            _toast.SetActive(false);
            RefreshCatChain();
            RefreshHudDynamic();
        }

        /// <summary>Runs every frame while playing, so it only touches what has changed.</summary>
        private void RefreshHudDynamic()
        {
            var level = _mergeGame.IsLevelMode ? _mergeGame.CurrentLevelDef : null;
            if (level != null)
            {
                int drops = _mergeGame.DropsLeft;
                if (drops != _shownDropsLeft)
                {
                    _shownDropsLeft = drops;
                    _dropsText.text = Localization.DropsLeft(drops);
                }
                float progress = level.GoalKind == LevelGoalKind.MergeTier
                    ? (float)_mergeGame.HighestTierReached / Mathf.Max(1, level.TargetTier)
                    : (float)_gm.Score / Mathf.Max(1, level.TargetScore);
                SetProgress(_levelProgressFill, progress);
            }

            bool showHint = level != null ? _mergeGame.DropsLeft >= level.MaxDrops : !_gm.OnboardingCompleted;
            if (_hintCard.activeSelf != showHint) _hintCard.SetActive(showHint);

            RefreshBooster(_removeBooster, _gm.RemoveCharges, _mergeGame.RemoveModeActive);
            RefreshBooster(_shakeBooster, _gm.ShakeCharges, false);
        }

        private static void SetProgress(RectTransform fill, float progress)
        {
            var max = new Vector2(Mathf.Lerp(0.04f, 1f, progress), 1f);
            if (fill.anchorMax == max) return;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = max;
            fill.offsetMin = fill.offsetMax = Vector2.zero;
        }

        private static void RefreshBooster(BoosterButton booster, int count, bool armed)
        {
            if (booster.ShownCount == count && booster.ShownArmed == armed) return;
            booster.ShownCount = count;
            booster.ShownArmed = armed;
            bool empty = count <= 0;
            booster.Face.sprite = empty
                ? ProceduralSprites.GetUiButton("btn_disabled")
                : ButtonSprite(armed ? ButtonStyle.Danger : ButtonStyle.Neutral);
            booster.Icon.color = empty ? Well : armed ? Color.white : booster.Tint;
            booster.Count.color = empty ? Faint : armed ? Color.white : TextMain;
            booster.Count.text = count.ToString();
        }
    }
}
