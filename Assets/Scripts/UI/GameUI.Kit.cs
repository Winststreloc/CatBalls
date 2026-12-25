using SatisfyRings.Core;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SatisfyRings.UI
{
    /// <summary>
    /// Design system: colours, type and the few building blocks every screen is made of.
    /// One accent (Amber) marks the main action of a screen; everything else stays indigo.
    /// </summary>
    public partial class GameUI
    {
        private static readonly Color Night = Rgb(0x12133A);      // scrims and text on Amber
        private static readonly Color Surface = Rgb(0x25276A);    // cards and the bottom deck
        private static readonly Color Raised = Rgb(0x34378A);     // rows and chips on a card
        private static readonly Color Lifted = Rgb(0x4146A6);     // same as a neutral button: tappable cards on the backdrop
        private static readonly Color Well = Rgb(0x1A1B4E);       // progress tracks, switches that are off
        private static readonly Color TextMain = Color.white;
        private static readonly Color TextMuted = Rgb(0xB4B8EC);
        private static readonly Color Faint = Rgb(0x7478C0);
        private static readonly Color Amber = Rgb(0xFFC22E);
        private static readonly Color Coral = Rgb(0xFF7A8E);
        private static readonly Color Mint = Rgb(0x5BE3C6);
        private static readonly Color Silver = Rgb(0xC9CEF2);
        private static readonly Color Bronze = Rgb(0xE59A66);

        private const float Gap = 24f;
        private const float ContentWidth = 1000f;
        private const float ButtonLip = 10f; // darker edge drawn under every button face

        private enum ButtonStyle { Primary, Neutral, Danger }

        private static Color Rgb(int hex, float alpha = 1f) =>
            new(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f, alpha);

        private static Color Fade(Color color, float alpha) => new(color.r, color.g, color.b, alpha);

        // --- Shapes ---

        private static RectTransform Node(Transform parent, string name)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            return (RectTransform)obj.transform;
        }

        /// <summary>A tinted rounded rectangle. Corner radius is 56 or 36.</summary>
        private static Image Box(Transform parent, string name, Color color, int radius = 36)
        {
            var img = Node(parent, name).gameObject.AddComponent<Image>();
            img.sprite = ProceduralSprites.GetUiShape($"round_{radius}");
            img.type = Image.Type.Sliced;
            img.color = color;
            return img;
        }

        private static Image Picture(Transform parent, string name, Sprite sprite, Color color)
        {
            var img = Node(parent, name).gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        private static Image Icon(Transform parent, string icon, float size, Color color)
        {
            var img = Picture(parent, icon, ProceduralSprites.GetUiSprite($"icon_{icon}"), color);
            img.rectTransform.sizeDelta = new Vector2(size, size);
            FixedSize(img, size, size);
            return img;
        }

        /// <summary>Text that shrinks to fit its box instead of spilling out of it.</summary>
        private static Text Label(Transform parent, string content, int size, Color color, bool bold = true, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var txt = Node(parent, "Label").gameObject.AddComponent<Text>();
            txt.text = content;
            txt.font = bold ? ProceduralSprites.BoldFont : ProceduralSprites.DefaultFont;
            txt.fontSize = size;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = Mathf.Max(20, size / 2);
            txt.resizeTextMaxSize = size;
            txt.color = color;
            txt.alignment = align;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            txt.raycastTarget = false;
            return txt;
        }

        /// <summary>For text beside an icon in a centred row: the row needs the real text width, so no shrinking.</summary>
        private static void KeepNaturalWidth(Text text, float height)
        {
            text.resizeTextForBestFit = false;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            FixedHeight(text, height);
        }

        // --- Buttons ---

        private static Button ButtonBase(Transform parent, string name, ButtonStyle style, UnityAction onClick)
        {
            var img = Node(parent, name).gameObject.AddComponent<Image>();
            img.sprite = ButtonSprite(style);
            img.type = Image.Type.Sliced;
            img.gameObject.AddComponent<UIButtonSpring>();
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.SpriteSwap;
            btn.spriteState = new SpriteState { disabledSprite = ProceduralSprites.GetUiButton("btn_disabled") };
            btn.onClick.AddListener(onClick);
            return btn;
        }

        private static Sprite ButtonSprite(ButtonStyle style) => ProceduralSprites.GetUiButton(style switch
        {
            ButtonStyle.Primary => "btn_primary",
            ButtonStyle.Danger => "btn_danger",
            _ => "btn_neutral"
        });

        private static Color OnButton(ButtonStyle style) => style == ButtonStyle.Primary ? Night : Color.white;

        private static Button TextButton(Transform parent, string label, ButtonStyle style, float height, UnityAction onClick, out Text text)
        {
            var btn = ButtonBase(parent, $"Button_{label}", style, onClick);
            FixedHeight(btn, height);
            text = Label(btn.transform, label, Mathf.RoundToInt(height * 0.36f), OnButton(style));
            Inset(text.rectTransform, 36f, ButtonLip, 36f, 0f);
            return btn;
        }

        private static Button TextButton(Transform parent, string label, ButtonStyle style, float height, UnityAction onClick) =>
            TextButton(parent, label, style, height, onClick, out _);

        private static Button IconButton(Transform parent, string icon, ButtonStyle style, float width, float height, float iconSize, UnityAction onClick)
        {
            var btn = ButtonBase(parent, $"Button_{icon}", style, onClick);
            ((RectTransform)btn.transform).sizeDelta = new Vector2(width, height);
            FixedSize(btn, width, height);
            var img = Icon(btn.transform, icon, iconSize, OnButton(style));
            img.rectTransform.anchoredPosition = new Vector2(0f, ButtonLip * 0.5f);
            return btn;
        }

        // --- Panels and popups ---

        private RectTransform FullScreen(string name, bool backdrop)
        {
            var rect = Node(_safeRoot, name);
            Fill(rect);
            if (!backdrop) return rect;
            var bg = Node(rect, "Backdrop").gameObject.AddComponent<Image>();
            bg.sprite = ProceduralSprites.CozyBackground;
            Bleed(bg.rectTransform);
            return rect;
        }

        /// <summary>Full-screen dimmer. It also covers the notch and home bar areas.</summary>
        private RectTransform Scrim(string name, float alpha)
        {
            var rect = FullScreen(name, false);
            var img = Node(rect, "Scrim").gameObject.AddComponent<Image>();
            img.color = Fade(Night, alpha);
            Bleed(img.rectTransform);
            return rect;
        }

        private static RectTransform CenterCard(Transform parent, float width, float height)
        {
            var card = Box(parent, "Card", Surface, 56).rectTransform;
            card.sizeDelta = new Vector2(width, height);
            card.gameObject.AddComponent<UIPopIn>();
            return card;
        }

        private const float PopupChrome = 224f; // header above the content plus the margin below it

        /// <summary>Resizes a popup's card so it ends right below its content.</summary>
        private static void FitPopup(Transform body, float contentHeight) =>
            ((RectTransform)body.parent).sizeDelta = new Vector2(ContentWidth, contentHeight + PopupChrome);

        /// <summary>Standard popup: title on the left, close button on the right, content column below.</summary>
        private GameObject Popup(string name, string title, float contentHeight, UnityAction onClose, out Transform body)
        {
            var root = Scrim(name, 0.82f);
            var card = CenterCard(root, ContentWidth, contentHeight + PopupChrome);

            var titleText = Label(card, title, 60, TextMain, true, TextAnchor.MiddleLeft);
            Dock(titleText.rectTransform, new Vector2(0f, 1f), new Vector2(48f, -40f), new Vector2(ContentWidth - 230f, 104f));
            var close = IconButton(card, "close", ButtonStyle.Neutral, 104f, 104f, 44f, onClose);
            Dock(close, new Vector2(1f, 1f), new Vector2(-40f, -40f), new Vector2(104f, 104f));

            body = Column(card, "Body", Gap, TextAnchor.UpperCenter);
            Inset((RectTransform)body, 48f, 48f, 48f, 176f);
            root.gameObject.SetActive(false);
            return root.gameObject;
        }

        // --- Layout ---

        private static Transform Column(Transform parent, string name, float spacing, TextAnchor align)
        {
            var v = Node(parent, name).gameObject.AddComponent<VerticalLayoutGroup>();
            Setup(v, spacing, align);
            v.childForceExpandWidth = true;
            return v.transform;
        }

        private static Transform Row(Transform parent, string name, float spacing, float height, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var h = Node(parent, name).gameObject.AddComponent<HorizontalLayoutGroup>();
            Setup(h, spacing, align);
            FixedHeight(h, height);
            return h.transform;
        }

        private static void Setup(HorizontalOrVerticalLayoutGroup group, float spacing, TextAnchor align)
        {
            group.spacing = spacing;
            group.childAlignment = align;
            group.childControlWidth = true;
            group.childControlHeight = true;
            group.childForceExpandWidth = false;
            group.childForceExpandHeight = false;
        }

        private static LayoutElement Layout(Component c) =>
            c.TryGetComponent<LayoutElement>(out var le) ? le : c.gameObject.AddComponent<LayoutElement>();

        private static void FixedHeight(Component c, float height)
        {
            var le = Layout(c);
            le.minHeight = le.preferredHeight = height;
        }

        private static void FixedWidth(Component c, float width)
        {
            var le = Layout(c);
            le.minWidth = le.preferredWidth = width;
        }

        private static void FixedSize(Component c, float width, float height)
        {
            FixedWidth(c, width);
            FixedHeight(c, height);
        }

        /// <summary>Takes the free width of a row, sharing it equally with other stretched items.</summary>
        private static void StretchWidth(Component c)
        {
            var le = Layout(c);
            le.minWidth = 0f;
            le.preferredWidth = 0f;
            le.flexibleWidth = 1f;
        }

        /// <summary>Pins a fixed-size element to a corner or edge of its parent.</summary>
        private static void Dock(RectTransform rect, Vector2 corner, Vector2 offset, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.sizeDelta = size;
            rect.anchoredPosition = offset;
        }

        private static void Dock(Component c, Vector2 corner, Vector2 offset, Vector2 size) =>
            Dock((RectTransform)c.transform, corner, offset, size);

        private static void Fill(RectTransform rect) => Inset(rect, 0f, 0f, 0f, 0f);

        private static void Inset(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        /// <summary>Reaches past the safe area to the physical screen edges.</summary>
        private static void Bleed(RectTransform rect) => Inset(rect, -240f, -240f, -240f, -240f);

        private static readonly Vector2 Top = new(0.5f, 1f);
        private static readonly Vector2 Bottom = new(0.5f, 0f);
        private static readonly Vector2 Middle = new(0.5f, 0.5f);
    }
}
