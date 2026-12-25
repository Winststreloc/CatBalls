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

        private GameObject _settingsPopup;
        private GameObject _resetConfirmPopup;
        private Switch[] _switches;

        private void BuildSettingsPopup()
        {
            _settingsPopup = Popup("SettingsPopup", Localization.Settings, 792f, ProceduralSprites.GetStickerSprite(CatCatalog.MergeTierCats[2]), Localization.MemeHuh, () => _settingsPopup.SetActive(false), out var body);

            _switches = new[]
            {
                SwitchRow(body, "sound", Localization.Sound, () => !_gm.IsMuted, on => _gm.IsMuted = !on),
                SwitchRow(body, "music", Localization.Music, () => _gm.MusicEnabled, on => _gm.MusicEnabled = on),
                SwitchRow(body, "vibrate", Localization.Vibration, () => _gm.HapticsEnabled, on => _gm.HapticsEnabled = on)
            };
            LinkRow(body, "language", Localization.LanguageDisplayName, TextMain, Localization.ToggleLanguage);
            LinkRow(body, "privacy", Localization.PrivacyPolicy, TextMain, TelemetryService.OpenPrivacyPolicy);
            LinkRow(body, "trash", Localization.ResetProgress, Coral, () => _resetConfirmPopup.SetActive(true));
            RefreshSwitches();
        }

        private static Transform SettingRow(Transform body, string icon, string label, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var box = Box(body, $"Setting_{icon}", Raised);
            FixedHeight(box, 112f);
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

        private static void LinkRow(Transform body, string icon, string label, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var row = SettingRow(body, icon, label, color, onClick);
            Dock(Icon(row, "next", 44f, Faint), new Vector2(1f, 0.5f), new Vector2(-36f, 0f), new Vector2(44f, 44f));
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

        private void OpenSettings()
        {
            RefreshSwitches();
            _settingsPopup.SetActive(true);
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
