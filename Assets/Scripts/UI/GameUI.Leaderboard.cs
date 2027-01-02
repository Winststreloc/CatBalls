using SatisfyRings.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SatisfyRings.UI
{
    /// <summary>The top-three podium on the main menu and the full ranking behind it.</summary>
    public partial class GameUI
    {
        private sealed class LeaderboardRow
        {
            public GameObject Root;
            public Image Background;
            public Image Medal;
            public Text Rank;
            public Text Name;
            public Text Score;
        }

        private const string EmptySlot = "–";

        private const float RowHeight = 88f;
        private const float RowGap = 8f;
        private const float StatusHeight = 420f;
        private const float JoinHeight = 152f;
        private const float NicknameHeight = 104f;

        private GameObject _leaderboardPopup;
        private GameObject _leaderboardAskPopup;
        private Transform _leaderboardBody;
        private GameObject _leaderboardList;
        private Text _leaderboardStatus;
        private LeaderboardRow[] _leaderboardRows;
        private LeaderboardRow _leaderboardMine;
        private Button _leaderboardJoin;
        private Button _leaderboardNickname;
        private int _leaderboardRequest;

        private GameObject _nicknamePopup;
        private Text _nicknameFirst;
        private Text _nicknameSecond;
        private int _nicknameFirstIndex;
        private int _nicknameSecondIndex;

        private Text[] _podiumNames;
        private Text[] _podiumScores;
        private Image _podiumChip;
        private Text _podiumChipText;
        private int _podiumRequest;

        // --- Podium on the main menu ---

        private void BuildPodium(Transform root)
        {
            var card = Panel(root, "Podium", Surface, 56);
            Dock(card, Top, new Vector2(0f, -32f), new Vector2(ContentWidth, PodiumHeight));
            card.gameObject.AddComponent<UIButtonSpring>();
            var btn = card.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(OpenLeaderboard);

            Dock(PopIcon(card.transform, "trophy", 68f, Amber), new Vector2(0f, 1f), new Vector2(32f, -22f), new Vector2(68f, 68f));
            var title = Title(card.transform, Localization.Leaderboard, 68, TextMain, TextAnchor.MiddleLeft);
            Dock(title.rectTransform, new Vector2(0f, 1f), new Vector2(112f, -16f), new Vector2(560f, 80f));

            _podiumChip = Box(card.transform, "Chip", Raised);
            _podiumChip.raycastTarget = false;
            _podiumChip.pixelsPerUnitMultiplier = 1.125f; // 32 unit corners: a pill at this height
            Dock(_podiumChip, new Vector2(1f, 1f), new Vector2(-32f, -22f), new Vector2(264f, 64f));
            _podiumChipText = Title(_podiumChip.transform, "", 50, TextMain);
            Inset(_podiumChipText.rectTransform, 20f, 4f, 20f, 4f);

            _podiumNames = new Text[3];
            _podiumScores = new Text[3];
            BuildPodiumStep(card.transform, 1, -312f, 164f, Silver, ProceduralSprites.GetStickerSprite(CatCatalog.MergeTierCats[2]));
            BuildPodiumStep(card.transform, 0, 0f, 196f, Amber, ProceduralSprites.CoolCatSticker);
            BuildPodiumStep(card.transform, 2, 312f, 140f, Bronze, ProceduralSprites.GetStickerSprite(CatCatalog.MergeTierCats[6]));
        }

        private void BuildPodiumStep(Transform card, int place, float x, float height, Color color, Sprite cat)
        {
            const float bottom = 28f;
            const float catSize = 172f;
            var sticker = Picture(card, $"Cat_{place + 1}", cat, Color.white);
            Dock(sticker.rectTransform, Bottom, new Vector2(x, bottom + height - 34f), new Vector2(catSize, catSize));
            var step = Panel(card, $"Step_{place + 1}", color);
            step.raycastTarget = false;
            Dock(step, Bottom, new Vector2(x, bottom), new Vector2(304f, height));

            var badge = Picture(card, "Rank", ProceduralSprites.GetUiSprite("disc"), Night);
            Dock(badge.rectTransform, Bottom, new Vector2(x + 104f, bottom + height - 24f), new Vector2(60f, 60f));
            Fill(Title(badge.transform, (place + 1).ToString(), 50, Color.white).rectTransform);

            _podiumNames[place] = Label(step.transform, "", 32, TextMain);
            _podiumNames[place].supportRichText = false; // names come from the network
            Dock(_podiumNames[place].rectTransform, Middle, new Vector2(0f, 32f), new Vector2(280f, 44f));
            _podiumScores[place] = Title(step.transform, EmptySlot, 66, TextMain);
            Dock(_podiumScores[place].rectTransform, Middle, new Vector2(0f, -18f), new Vector2(280f, 72f));
        }

        /// <summary>Shows the last known top three and asks for a fresh one. Players who declined or left see Join instead, and nothing is requested for them.</summary>
        private void RefreshPodium()
        {
            if (!_gm.Leaderboard.IsAvailable) return;
            int request = ++_podiumRequest;
            if (!_gm.Leaderboard.IsJoined)
            {
                ShowPodium(null, Localization.LeaderboardJoin);
                return;
            }
            ShowPodium(_gm.Leaderboard.LastPage, MyRank(_gm.Leaderboard.LastPage));
            _gm.Leaderboard.Load(page =>
            {
                if (this == null || request != _podiumRequest) return;
                ShowPodium(_gm.Leaderboard.LastPage, page != null ? MyRank(page) : Localization.Offline);
            });
        }

        private static string MyRank(LeaderboardPage page) => page?.Mine != null ? $"#{page.Mine.Rank}" : "";

        private void ShowPodium(LeaderboardPage page, string chip)
        {
            for (int i = 0; i < _podiumNames.Length; i++)
            {
                var entry = page != null && i < page.Top.Count ? page.Top[i] : null;
                _podiumNames[i].text = entry != null ? entry.Name : "";
                _podiumNames[i].color = entry != null && entry.IsMe ? Coral : TextMain;
                _podiumScores[i].text = entry != null ? FormatScore(entry.Score) : EmptySlot;
            }
            _podiumChip.gameObject.SetActive(chip.Length > 0);
            _podiumChipText.text = chip.ToUpperInvariant();
        }

        // --- First-launch question ---

        /// <summary>Has no close button: nothing goes online until the player picks an answer.</summary>
        private void BuildLeaderboardAskPopup()
        {
            var root = Scrim("LeaderboardAskPopup", 0.76f);
            _leaderboardAskPopup = root.gameObject;
            var card = CenterCard(root, ContentWidth, 1076f, ProceduralSprites.CoolCatSticker, out _);
            var title = Title(card, Localization.Leaderboard, 92, TextMain);
            Dock(title.rectTransform, Top, new Vector2(0f, -72f), new Vector2(880f, 104f));
            var info = Label(card, Localization.LeaderboardJoinInfo, 44, TextMuted, false);
            Dock(info.rectTransform, Top, new Vector2(0f, -192f), new Vector2(860f, 404f));
            var agree = TextButton(card, Localization.LeaderboardAgree, ButtonStyle.Primary, 152f, () => AnswerLeaderboardAsk(true));
            Dock(agree, Bottom, new Vector2(0f, 304f), new Vector2(904f, 152f));
            var decline = TextButton(card, Localization.LeaderboardDecline, ButtonStyle.Neutral, 136f, () => AnswerLeaderboardAsk(false));
            Dock(decline, Bottom, new Vector2(0f, 148f), new Vector2(904f, 136f));
            var privacy = TextButton(card, Localization.PrivacyPolicy, ButtonStyle.Neutral, 88f, TelemetryService.OpenPrivacyPolicy);
            Dock(privacy, Bottom, new Vector2(0f, 40f), new Vector2(904f, 88f));
            _leaderboardAskPopup.SetActive(false);
        }

        private void AnswerLeaderboardAsk(bool join)
        {
            if (join) _gm.Leaderboard.Join();
            else _gm.Leaderboard.Decline();
            _leaderboardAskPopup.SetActive(false);
            RefreshPodium();
        }

        // --- Full ranking ---

        private void BuildLeaderboardPopup()
        {
            _leaderboardPopup = null;
            if (!_gm.Leaderboard.IsAvailable) return;

            _leaderboardPopup = Popup("LeaderboardPopup", Localization.Leaderboard, StatusHeight, ProceduralSprites.CoolCatSticker, Localization.MemeTooEasy, () => _leaderboardPopup.SetActive(false), out var body);
            _leaderboardBody = body;
            _leaderboardStatus = Label(body, "", 46, TextMuted, false);
            FixedHeight(_leaderboardStatus, StatusHeight);

            var list = Column(body, "List", RowGap, TextAnchor.UpperCenter);
            _leaderboardList = list.gameObject;
            _leaderboardRows = new LeaderboardRow[LeaderboardService.TopCount];
            for (int i = 0; i < _leaderboardRows.Length; i++)
                _leaderboardRows[i] = CreateLeaderboardRow(list);
            _leaderboardMine = CreateLeaderboardRow(list);

            _leaderboardJoin = TextButton(body, Localization.LeaderboardJoin, ButtonStyle.Primary, JoinHeight, () =>
            {
                _gm.Leaderboard.Join();
                RefreshLeaderboard();
            });
            _leaderboardNickname = TextButton(body, Localization.NicknameChange, ButtonStyle.Neutral, NicknameHeight, OpenNickname);
        }

        private static LeaderboardRow CreateLeaderboardRow(Transform parent)
        {
            var background = Box(parent, "LeaderboardRow", Color.clear);
            background.pixelsPerUnitMultiplier = 1.5f;
            FixedHeight(background, RowHeight);
            var medal = Picture(background.transform, "Medal", ProceduralSprites.GetUiSprite("disc"), Color.clear);
            Dock(medal.rectTransform, new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(64f, 64f));
            var rank = Title(medal.transform, "", 52, TextMuted);
            Dock(rank.rectTransform, Middle, Vector2.zero, new Vector2(100f, 64f));
            var name = Label(background.transform, "", 42, TextMain, true, TextAnchor.MiddleLeft);
            name.supportRichText = false; // names come from the network
            Inset(name.rectTransform, 116f, 0f, 260f, 0f);
            var score = Title(background.transform, "", 58, TextMain, TextAnchor.MiddleRight);
            Dock(score.rectTransform, new Vector2(1f, 0.5f), new Vector2(-28f, 0f), new Vector2(224f, 72f));
            return new LeaderboardRow { Root = background.gameObject, Background = background, Medal = medal, Rank = rank, Name = name, Score = score };
        }

        private void OpenLeaderboard()
        {
            _leaderboardPopup.SetActive(true);
            RefreshLeaderboard();
        }

        private void RefreshLeaderboard()
        {
            int request = ++_leaderboardRequest;
            bool joined = _gm.Leaderboard.IsJoined;
            _leaderboardJoin.gameObject.SetActive(!joined);
            _leaderboardNickname.gameObject.SetActive(joined);
            if (!joined)
            {
                ShowLeaderboardStatus(Localization.LeaderboardJoinInfo);
                RefreshPodium();
                return;
            }
            var last = _gm.Leaderboard.LastPage;
            if (last != null) ShowLeaderboardPage(last, false);
            else ShowLeaderboardStatus(Localization.LeaderboardLoading);
            ShowPodium(last, MyRank(last));

            _podiumRequest++; // this answer also fills the podium, so drop any older one still on its way
            _gm.Leaderboard.Load(page =>
            {
                // The popup may have been rebuilt or refreshed while the request was running.
                if (this == null || _leaderboardPopup == null || request != _leaderboardRequest) return;
                var known = _gm.Leaderboard.LastPage;
                ShowPodium(known, page != null ? MyRank(page) : Localization.Offline);
                if (known != null) ShowLeaderboardPage(known, page == null);
                else ShowLeaderboardStatus(page == null ? Localization.LeaderboardOffline : Localization.LeaderboardEmpty);
            });
        }

        private void ShowLeaderboardStatus(string message)
        {
            _leaderboardList.SetActive(false);
            _leaderboardStatus.gameObject.SetActive(true);
            _leaderboardStatus.text = message;
            FixedHeight(_leaderboardStatus, StatusHeight);
            FitPopup(_leaderboardBody, StatusHeight + Gap + (_gm.Leaderboard.IsJoined ? NicknameHeight : JoinHeight));
        }

        /// <summary>Without a connection the last known ranking stays, and a note takes the place of the nickname button.</summary>
        private void ShowLeaderboardPage(LeaderboardPage page, bool offline)
        {
            _leaderboardStatus.gameObject.SetActive(offline);
            _leaderboardStatus.text = Localization.LeaderboardOffline;
            FixedHeight(_leaderboardStatus, NicknameHeight);
            _leaderboardNickname.gameObject.SetActive(!offline);
            _leaderboardList.SetActive(true);
            bool meInTop = false;
            for (int i = 0; i < _leaderboardRows.Length; i++)
            {
                var entry = i < page.Top.Count ? page.Top[i] : null;
                FillLeaderboardRow(_leaderboardRows[i], entry);
                if (entry != null && entry.IsMe) meInTop = true;
            }
            var mine = meInTop ? null : page.Mine;
            FillLeaderboardRow(_leaderboardMine, mine);
            int rows = Mathf.Min(page.Top.Count, _leaderboardRows.Length) + (mine != null ? 1 : 0);
            FitPopup(_leaderboardBody, rows * (RowHeight + RowGap) - RowGap + Gap + NicknameHeight);
        }

        private static void FillLeaderboardRow(LeaderboardRow row, LeaderboardEntry entry)
        {
            row.Root.SetActive(entry != null);
            if (entry == null) return;
            bool medal = entry.Rank <= 3;
            row.Background.color = entry.IsMe ? Raised : Color.clear;
            row.Medal.color = entry.Rank switch { 1 => Amber, 2 => Silver, 3 => Bronze, _ => Color.clear };
            row.Rank.color = medal ? Night : TextMuted;
            row.Rank.text = entry.Rank.ToString();
            row.Name.text = entry.IsMe ? Localization.LeaderboardYou(entry.Name) : entry.Name;
            row.Score.text = FormatScore(entry.Score);
        }

        // --- Nickname ---

        private void BuildNicknamePopup()
        {
            _nicknamePopup = Popup("NicknamePopup", Localization.Nickname, 120f + 3f * 120f + 136f + 4f * Gap, ProceduralSprites.CoolCatSticker, Localization.MemeHuh, () => _nicknamePopup.SetActive(false), out var body);
            var info = Label(body, Localization.NicknameInfo, 42, TextMuted, false);
            FixedHeight(info, 120f);
            _nicknameFirst = NicknameRow(body, step => StepNickname(step, 0));
            _nicknameSecond = NicknameRow(body, step => StepNickname(0, step));
            TextButton(body, Localization.NicknameRandom, ButtonStyle.Neutral, 120f, () =>
            {
                var words = _gm.Leaderboard.Words;
                ShowNickname(Random.Range(0, words.First.Length), Random.Range(0, words.Second.Length));
            });
            TextButton(body, Localization.Save, ButtonStyle.Primary, 136f, () =>
            {
                _nicknamePopup.SetActive(false);
                _gm.Leaderboard.Rename(_nicknameFirstIndex, _nicknameSecondIndex);
                RefreshLeaderboard();
            });
        }

        private static Text NicknameRow(Transform body, System.Action<int> step)
        {
            var row = Row(body, "NicknameWord", Gap, 120f);
            IconButton(row, "back", ButtonStyle.Neutral, 120f, 120f, 52f, () => step(-1));
            var word = Label(row, "", 60, TextMain);
            FixedHeight(word, 120f);
            StretchWidth(word);
            IconButton(row, "next", ButtonStyle.Neutral, 120f, 120f, 52f, () => step(1));
            return word;
        }

        private void OpenNickname()
        {
            var words = _gm.Leaderboard.Words;
            if (words.TryParse(_gm.Leaderboard.Nickname, out int first, out int second)) ShowNickname(first, second);
            else ShowNickname(Random.Range(0, words.First.Length), Random.Range(0, words.Second.Length));
            _nicknamePopup.SetActive(true);
        }

        private void StepNickname(int first, int second)
        {
            var words = _gm.Leaderboard.Words;
            ShowNickname((_nicknameFirstIndex + first + words.First.Length) % words.First.Length,
                (_nicknameSecondIndex + second + words.Second.Length) % words.Second.Length);
        }

        private void ShowNickname(int first, int second)
        {
            _nicknameFirstIndex = first;
            _nicknameSecondIndex = second;
            _nicknameFirst.text = _gm.Leaderboard.Words.First[first];
            _nicknameSecond.text = _gm.Leaderboard.Words.Second[second];
        }
    }
}
