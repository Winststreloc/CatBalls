using System;
using SatisfyRings.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SatisfyRings.UI
{
    public partial class GameUI
    {
        private sealed class Switch
        {
            public Image Track;
            public RectTransform Knob;
            public Func<bool> IsOn;
        }

        private const float SettingRowHeight = 112f;

        private GameObject _settingsPopup;
        private GameObject _resetConfirmPopup;
        private GameObject _leaderboardDeletePopup;
        private Text _leaderboardDeleteInfo;
        private Button _leaderboardDeleteConfirm;
        private Transform _settingsBody;
        private GameObject _leaderboardDeleteRow;
        private Switch[] _switches;

        private void BuildSettingsPopup()
        {
            _settingsPopup = Popup("SettingsPopup", Localization.Settings, 0f, ProceduralSprites.GetStickerSprite(CatCatalog.MergeTierCats[2]), Localization.MemeHuh, () => _settingsPopup.SetActive(false), out var body);
            _settingsBody = body;

            _switches = new[]
            {
                SwitchRow(body, "sound", Localization.Sound, () => !_gm.IsMuted, on => _gm.IsMuted = !on),
                SwitchRow(body, "music", Localization.Music, () => _gm.MusicEnabled, on => _gm.MusicEnabled = on),
                SwitchRow(body, "vibrate", Localization.Vibration, () => _gm.HapticsEnabled, on => _gm.HapticsEnabled = on)
            };
            LinkRow(body, "language", Localization.LanguageDisplayName, TextMain, Localization.ToggleLanguage);
            LinkRow(body, "privacy", Localization.PrivacyPolicy, TextMain, TelemetryService.OpenPrivacyPolicy);
            _leaderboardDeleteRow = LinkRow(body, "trophy", Localization.LeaderboardDelete, Coral, OpenLeaderboardDelete);
            LinkRow(body, "trash", Localization.ResetProgress, Coral, () => _resetConfirmPopup.SetActive(true));
            RefreshSettings();
        }

        private static Transform SettingRow(Transform body, string icon, string label, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var box = Box(body, $"Setting_{icon}", Raised);
            FixedHeight(box, SettingRowHeight);
            box.gameObject.AddComponent<UIButtonSpring>();
            var btn = box.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(onClick);
            Dock(Icon(box.transform, icon, 56f, color), new Vector2(0f, 0.5f), new Vector2(36f, 0f), new Vector2(56f, 56f));
            var text = Label(box.transform, label, 42, color, true, TextAnchor.MiddleLeft);
            Inset(text.rectTransform, 124f, 0f, 190f, 0f);
            return box.transform;
        }

        private Switch SwitchRow(Transform body, string icon, string label, Func<bool> isOn, Action<bool> set)
        {
            var row = SettingRow(body, icon, label, TextMain, () =>
            {
                set(!isOn());
                RefreshSwitches();
            });
            var track = Box(row, "Track", Well);
            track.raycastTarget = false;
            Dock(track, new Vector2(1f, 0.5f), new Vector2(-32f, 0f), new Vector2(124f, 72f));
            var knob = Picture(track.transform, "Knob", ProceduralSprites.GetUiSprite("disc"), Color.white);
            return new Switch { Track = track, Knob = knob.rectTransform, IsOn = isOn };
        }

        private static GameObject LinkRow(Transform body, string icon, string label, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var row = SettingRow(body, icon, label, color, onClick);
            Dock(Icon(row, "next", 44f, Faint), new Vector2(1f, 0.5f), new Vector2(-36f, 0f), new Vector2(44f, 44f));
            return row.gameObject;
        }

        private void RefreshSwitches()
        {
            foreach (var s in _switches)
            {
                bool on = s.IsOn();
                s.Track.color = on ? Amber : Well;
                Dock(s.Knob, new Vector2(on ? 1f : 0f, 0.5f), new Vector2(on ? -8f : 8f, 0f), new Vector2(56f, 56f));
            }
        }

        /// <summary>Players without an online score have nothing to delete, so they do not see that row.</summary>
        private void RefreshSettings()
        {
            RefreshSwitches();
            _leaderboardDeleteRow.SetActive(_gm.Leaderboard.IsAvailable && _gm.Leaderboard.IsJoined);
            int rows = 0;
            foreach (Transform row in _settingsBody)
                if (row.gameObject.activeSelf) rows++;
            FitPopup(_settingsBody, rows * (SettingRowHeight + Gap) - Gap);
        }

        private void OpenSettings()
        {
            RefreshSettings();
            _settingsPopup.SetActive(true);
        }

        private void BuildLeaderboardDeletePopup()
        {
            _leaderboardDeletePopup = Popup("LeaderboardDeletePopup", Localization.LeaderboardDeleteTitle, 408f, ProceduralSprites.GetStickerSprite(CatCatalog.MergeTierCats[6]), Localization.MemeNooo, () => _leaderboardDeletePopup.SetActive(false), out var body);
            _leaderboardDeleteInfo = Label(body, "", 42, TextMuted, false, TextAnchor.UpperLeft);
            FixedHeight(_leaderboardDeleteInfo, 256f);
            var row = Row(body, "Actions", Gap, 128f);
            StretchWidth(TextButton(row, Localization.Cancel, ButtonStyle.Neutral, 128f, () => _leaderboardDeletePopup.SetActive(false)));
            _leaderboardDeleteConfirm = TextButton(row, Localization.Delete, ButtonStyle.Danger, 128f, DeleteLeaderboardScore);
            StretchWidth(_leaderboardDeleteConfirm);
        }

        private void OpenLeaderboardDelete()
        {
            _leaderboardDeleteInfo.text = Localization.LeaderboardDeleteInfo;
            _leaderboardDeletePopup.SetActive(true);
        }

        private void DeleteLeaderboardScore()
        {
            var popup = _leaderboardDeletePopup;
            _leaderboardDeleteConfirm.interactable = false;
            _leaderboardDeleteInfo.text = Localization.LeaderboardLoading;
            _gm.Leaderboard.Leave(ok =>
            {
                // The interface may have been rebuilt while the request was running.
                if (this == null) return;
                RefreshSettings();
                RefreshPodium();
                if (popup != _leaderboardDeletePopup) return;
                _leaderboardDeleteConfirm.interactable = true;
                if (ok) popup.SetActive(false);
                else _leaderboardDeleteInfo.text = Localization.LeaderboardOffline;
            });
        }

        private void BuildResetConfirmPopup()
        {
            _resetConfirmPopup = Popup("ResetConfirmPopup", Localization.ResetAllTitle, 264f, ProceduralSprites.GetStickerSprite(CatCatalog.MergeTierCats[6]), Localization.MemeNooo, () => _resetConfirmPopup.SetActive(false), out var body);
            var desc = Label(body, Localization.ResetAllDesc, 42, TextMuted, false, TextAnchor.UpperLeft);
            FixedHeight(desc, 112f);
            var row = Row(body, "Actions", Gap, 128f);
            StretchWidth(TextButton(row, Localization.Cancel, ButtonStyle.Neutral, 128f, () => _resetConfirmPopup.SetActive(false)));
            StretchWidth(TextButton(row, Localization.ResetConfirm, ButtonStyle.Danger, 128f, () =>
            {
                _gm.ResetAllProgress();
                _resetConfirmPopup.SetActive(false);
                _settingsPopup.SetActive(false);
                _gm.OpenMainMenu();
            }));
        }
    }
}
