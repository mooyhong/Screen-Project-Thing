using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LedVenue
{
    /// <summary>
    /// The admin screen's look: a full-screen panel on one display with a title, a live status block, rows of
    /// big mouse buttons and the detected screens along the bottom. It only builds and shows UI; what the
    /// buttons do and what the status says comes from <see cref="AdminMenu"/>.
    /// </summary>
    public sealed class AdminMenuView
    {
        // Laid out on a 1920 x 1080 screen (the PC monitor) and scaled to the real one.
        static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);
        const float MatchWidthOrHeight = .5f;
        // Above the operator bar (450) and its previews (440), under the F3 page (600),
        // so the set-up page opened from here draws over it.
        const int SortingOrder = 470;

        const float Margin = 40f;
        const float TitleHeight = 76f;
        const float StatusHeight = 170f;
        const float SectionLabelHeight = 36f;
        const float ButtonHeight = 92f;
        const float ButtonGap = 14f;
        const float SectionGap = 16f;
        const float FooterHeight = 64f;

        const int TitleFontSize = 48;
        const int StatusFontSize = 26;
        const int SectionFontSize = 22;
        const int ButtonFontSize = 28;
        const int FooterFontSize = 18;

        static readonly Color BackgroundColor = new Color(.03f, .035f, .05f, 1f);
        static readonly Color StatusBackColor = new Color(.07f, .08f, .12f, 1f);
        static readonly Color ButtonColor = new Color(.16f, .19f, .27f, 1f);
        static readonly Color ButtonOnColor = new Color(.2f, .37f, 1f, 1f);
        static readonly Color DangerColor = new Color(.5f, .16f, .16f, 1f);
        static readonly Color DangerArmedColor = new Color(.95f, .3f, .2f, 1f);
        static readonly Color TextColor = new Color(.94f, .95f, .98f, 1f);
        static readonly Color DimTextColor = new Color(.62f, .67f, .78f, 1f);

        readonly Canvas canvas;
        readonly RectTransform panel;
        readonly Text statusText;
        readonly Text footerText;
        readonly Font font;
        readonly List<(Image image, Func<bool> isOn, Color offColor, Color onColor)> toggles = new();
        float cursorY;           // where the next row starts, down from the top (layout pixels)
        float nextButtonX;       // where the next button in the row starts
        bool rowOpen;

        /// <param name="parent">The object the admin canvas is created under.</param>
        /// <param name="title">The big title along the top.</param>
        /// <param name="font">The font of every label.</param>
        public AdminMenuView(Transform parent, string title, Font font)
        {
            this.font = font;
            var root = new GameObject("Admin screen", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(parent, false);
            canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.matchWidthOrHeight = MatchWidthOrHeight;

            panel = NewBox(root.transform, "Panel", BackgroundColor);
            Stretch(panel);

            var titleText = NewText(panel, "Title", title, TitleFontSize, TextAnchor.MiddleLeft, TextColor);
            titleText.fontStyle = FontStyle.Bold;
            PlaceTop(titleText.rectTransform, Margin, TitleHeight);
            cursorY = Margin + TitleHeight;

            var statusBox = NewBox(panel, "Status", StatusBackColor);
            PlaceTop(statusBox, cursorY, StatusHeight);
            statusText = NewText(statusBox, "Text", "", StatusFontSize, TextAnchor.UpperLeft, TextColor);
            Stretch(statusText.rectTransform, ButtonGap);
            cursorY += StatusHeight + SectionGap;

            footerText = NewText(panel, "Screens", "", FooterFontSize, TextAnchor.LowerLeft, DimTextColor);
            var footer = footerText.rectTransform;
            footer.anchorMin = new Vector2(0f, 0f); footer.anchorMax = new Vector2(1f, 0f); footer.pivot = new Vector2(.5f, 0f);
            footer.offsetMin = new Vector2(Margin, Margin * .5f); footer.offsetMax = new Vector2(-Margin, Margin * .5f + FooterHeight);
        }

        /// <summary>The width that lets this many buttons share one row, at most <paramref name="widest"/>.</summary>
        public static float ButtonWidthFor(int count, float widest) =>
            Mathf.Min(widest, (ReferenceResolution.x - Margin * 2f + ButtonGap) / Mathf.Max(1, count) - ButtonGap);

        /// <summary>Starts a new row of buttons under a small section label.</summary>
        public void AddSection(string label)
        {
            var text = NewText(panel, "Section " + label, label, SectionFontSize, TextAnchor.LowerLeft, DimTextColor);
            text.fontStyle = FontStyle.Bold;
            PlaceTop(text.rectTransform, cursorY, SectionLabelHeight);
            cursorY += SectionLabelHeight;
            nextButtonX = Margin;
            rowOpen = true;
        }

        /// <summary>Adds a button to the current row.</summary>
        /// <param name="label">The words on the button.</param>
        /// <param name="width">Its width on the 1920-wide layout.</param>
        /// <param name="onClick">What it does.</param>
        /// <param name="isOn">Lit while this is true (a toggle, the open scene, an armed confirm); null = never lit.</param>
        /// <param name="danger">Red: it ends a round, wipes data or closes the game (needs a second click).</param>
        public void AddButton(string label, float width, Action onClick, Func<bool> isOn = null, bool danger = false)
        {
            if (!rowOpen) throw new InvalidOperationException("AddSection before AddButton.");
            Color off = danger ? DangerColor : ButtonColor;
            Color on = danger ? DangerArmedColor : ButtonOnColor;
            var box = NewBox(panel, "Button " + label, off);
            box.anchorMin = box.anchorMax = new Vector2(0f, 1f);
            box.pivot = new Vector2(0f, 1f);
            box.anchoredPosition = new Vector2(nextButtonX, -cursorY);
            box.sizeDelta = new Vector2(width, ButtonHeight);
            var text = NewText(box, "Label", label, ButtonFontSize, TextAnchor.MiddleCenter, TextColor);
            text.fontStyle = FontStyle.Bold;
            Stretch(text.rectTransform);

            var button = box.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
            colors.pressedColor = new Color(.75f, .75f, .75f, 1f);
            button.colors = colors;
            button.onClick.AddListener(() => onClick());
            if (isOn != null) toggles.Add((box.GetComponent<Image>(), isOn, off, on));
            nextButtonX += width + ButtonGap;
        }

        /// <summary>Closes the current row so the next section starts below it.</summary>
        public void EndSection()
        {
            if (!rowOpen) return;
            cursorY += ButtonHeight + SectionGap;
            rowOpen = false;
        }

        /// <summary>The live status block under the title.</summary>
        public void SetStatus(string text) => statusText.text = text;

        /// <summary>The small line along the bottom (the screens found).</summary>
        public void SetFooter(string text) => footerText.text = text;

        /// <summary>The Unity display index (0 = Display 1) the screen is drawn on.</summary>
        public void SetTargetDisplay(int displayIndex)
        {
            if (canvas.targetDisplay != displayIndex) canvas.targetDisplay = displayIndex;
        }

        /// <summary>Shows or hides the whole admin screen.</summary>
        public void SetVisible(bool visible)
        {
            if (canvas.gameObject.activeSelf != visible) canvas.gameObject.SetActive(visible);
        }

        /// <summary>Lights the buttons whose state is on.</summary>
        public void RefreshToggles()
        {
            foreach (var (image, isOn, off, on) in toggles) image.color = isOn() ? on : off;
        }

        RectTransform NewBox(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            return go.GetComponent<RectTransform>();
        }

        Text NewText(Transform parent, string name, string words, int size, TextAnchor anchor, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = font; text.fontSize = size; text.color = color; text.alignment = anchor; text.text = words;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        // Full width between the side margins, `height` tall, `top` down from the top edge.
        static void PlaceTop(RectTransform rect, float top, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f); rect.anchorMax = new Vector2(1f, 1f); rect.pivot = new Vector2(.5f, 1f);
            rect.offsetMin = new Vector2(Margin, -top - height);
            rect.offsetMax = new Vector2(-Margin, -top);
        }

        static void Stretch(RectTransform rect, float inset = 0f)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset); rect.offsetMax = new Vector2(-inset, -inset);
        }
    }
}
