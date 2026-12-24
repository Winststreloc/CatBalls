using SatisfyRings.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SatisfyRings.UI
{
    public partial class GameUI
    {
        private sealed class LeaderboardRow
        {
            public GameObject Root;
            public Text Rank;
            public Text Name;
            public Text Score;
        }

        private GameObject _leaderboardPopup;
        private GameObject _leaderboardList;
        private Text _leaderboardStatus;
        private LeaderboardRow[] _leaderboardRows;
        private LeaderboardRow _leaderboardMine;
        private Button _leaderboardJoin;
        private Button _leaderboardLeave;
        private Text _leaderboardLeaveText;
        private bool _leaderboardLeaveArmed;
        private int _leaderboardRequest;

        private void BuildLeaderboardButton(Transform row)
        {
            if (!_gm.Leaderboard.IsAvailable) return;
            var button = CreateChunkyButton(row, Localization.Leaderboard, CoralPrimary, CaramelBorder, Color.white, 120f, OpenLeaderboard);
            AddFlexibleWidth(button.gameObject, 1f);
        }

        private void BuildLeaderboardPopup()
        {
            _leaderboardPopup = null;
            if (!_gm.Leaderboard.IsAvailable) return;

            _leaderboardPopup = CreateFullScreenPanel("LeaderboardPopup", new Color(0.04f, 0.05f, 0.08f, 0.84f));
            var card = CreateCenteredCard(_leaderboardPopup.transform, 1500f, 980f);
            var box = CreateVBox(card.transform, "LeaderboardBox", 16f, new RectOffset(40, 40, 34, 34));
            Stretch(box, 0f, 0f, 1f, 1f);
            box.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;

            var title = CreateText(box, Localization.Leaderboard, 56, FontStyle.Bold, CocoaText);
            AddLayoutHeight(title.gameObject, 80f);

            _leaderboardStatus = CreateText(box, "", 40, FontStyle.Bold, CocoaMuted);
            AddLayoutHeight(_leaderboardStatus.gameObject, 300f);

            var list = CreateVBox(box, "LeaderboardList", 6f, new RectOffset(0, 0, 0, 0));
            _leaderboardList = list.gameObject;
            _leaderboardRows = new LeaderboardRow[LeaderboardService.TopCount];
            for (int i = 0; i < _leaderboardRows.Length; i++)
                _leaderboardRows[i] = CreateLeaderboardRow(list);
            CreateSpacer(list, 0f, 16f);
            _leaderboardMine = CreateLeaderboardRow(list);

            _leaderboardJoin = CreateChunkyButton(box, Localization.LeaderboardJoin, HoneyGold, CaramelBorder, Color.white, 120f, () =>
            {
                _gm.Leaderboard.Join();
                RefreshLeaderboard();
            });
            _leaderboardLeave = CreateChunkyButton(box, "", CreamSoft, CaramelBorder, CocoaText, 92f, HandleLeaderboardLeave);
            _leaderboardLeaveText = _leaderboardLeave.GetComponentInChildren<Text>();
            CreateChunkyButton(box, Localization.Close, CreamSoft, CaramelBorder, CocoaText, 100f, () => _leaderboardPopup.SetActive(false));
            _leaderboardPopup.SetActive(false);
        }

        private static LeaderboardRow CreateLeaderboardRow(Transform parent)
        {
            var row = CreateHBox(parent, "LeaderboardRow", 18f, 72f);
            var rank = CreateText(row, "", 40, FontStyle.Bold, CocoaMuted);
            AddLayoutWidth(rank.gameObject, 150f);
            var name = CreateText(row, "", 40, FontStyle.Bold, CocoaText);
            name.alignment = TextAnchor.MiddleLeft;
            name.supportRichText = false; // names come from the network
            name.resizeTextForBestFit = true;
            name.resizeTextMinSize = 28;
            name.resizeTextMaxSize = 40;
            name.verticalOverflow = VerticalWrapMode.Truncate;
            AddFlexibleWidth(name.gameObject, 1f);
            var score = CreateText(row, "", 40, FontStyle.Bold, HoneyGold);
            score.alignment = TextAnchor.MiddleRight;
            AddLayoutWidth(score.gameObject, 220f);
            foreach (var text in new[] { rank, name, score })
                AddLayoutHeight(text.gameObject, 72f);
            return new LeaderboardRow { Root = row.gameObject, Rank = rank, Name = name, Score = score };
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
            _leaderboardLeave.gameObject.SetActive(joined);
            _leaderboardLeave.interactable = true;
            _leaderboardLeaveArmed = false;
            _leaderboardLeaveText.text = Localization.LeaderboardDelete;
            ShowLeaderboardStatus(joined ? Localization.LeaderboardLoading : Localization.LeaderboardJoinInfo);
            if (!joined) return;

            _gm.Leaderboard.Load(page =>
            {
                // The popup may have been rebuilt or refreshed while the request was running.
                if (this == null || _leaderboardPopup == null || request != _leaderboardRequest) return;
                if (page == null) ShowLeaderboardStatus(Localization.LeaderboardOffline);
                else if (page.Top.Count == 0) ShowLeaderboardStatus(Localization.LeaderboardEmpty);
                else ShowLeaderboardPage(page);
            });
        }

        private void ShowLeaderboardStatus(string message)
        {
            _leaderboardList.SetActive(false);
            _leaderboardStatus.gameObject.SetActive(true);
            _leaderboardStatus.text = message;
        }

        private void ShowLeaderboardPage(LeaderboardPage page)
        {
            _leaderboardStatus.gameObject.SetActive(false);
            _leaderboardList.SetActive(true);
            bool meInTop = false;
            for (int i = 0; i < _leaderboardRows.Length; i++)
            {
                var entry = i < page.Top.Count ? page.Top[i] : null;
                FillLeaderboardRow(_leaderboardRows[i], entry);
                if (entry != null && entry.IsMe) meInTop = true;
            }
            FillLeaderboardRow(_leaderboardMine, meInTop ? null : page.Mine);
        }

        private static void FillLeaderboardRow(LeaderboardRow row, LeaderboardEntry entry)
        {
            row.Root.SetActive(entry != null);
            if (entry == null) return;
            row.Rank.text = entry.Rank.ToString();
            row.Name.text = entry.IsMe ? Localization.LeaderboardYou(entry.Name) : entry.Name;
            row.Name.color = entry.IsMe ? MintAccent : CocoaText;
            row.Score.text = entry.Score.ToString();
        }

        private void HandleLeaderboardLeave()
        {
            if (!_leaderboardLeaveArmed)
            {
                _leaderboardLeaveArmed = true;
                _leaderboardLeaveText.text = Localization.LeaderboardDeleteConfirm;
                return;
            }

            int request = ++_leaderboardRequest;
            _leaderboardLeave.interactable = false;
            ShowLeaderboardStatus(Localization.LeaderboardLoading);
            _gm.Leaderboard.Leave(ok =>
            {
                if (this == null || _leaderboardPopup == null || request != _leaderboardRequest) return;
                RefreshLeaderboard();
                if (ok) return;
                _leaderboardRequest++; // keep the error on screen instead of the reloaded ranking
                ShowLeaderboardStatus(Localization.LeaderboardOffline);
            });
        }
    }
}
