using UnityEngine;
using UnityEngine.UI;

namespace LedVenue
{
    /// <summary>The few UI parts the venue's own pages are built from.</summary>
    internal static class VenueUi
    {
        const string BuiltinFontName = "LegacyRuntime.ttf";
        static Font font;

        /// <summary>Unity's built-in font, so the pages need no font asset.</summary>
        public static Font Font => font ? font : font = Resources.GetBuiltinResource<Font>(BuiltinFontName);

        /// <summary>A canvas drawn over a whole display (1 = Display 1).</summary>
        public static Canvas NewOverlay(Transform parent, string name, int displayNumber, int sortingOrder)
        {
            var canvas = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)).GetComponent<Canvas>();
            canvas.transform.SetParent(parent, false);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            canvas.targetDisplay = displayNumber - 1;
            return canvas;
        }

        /// <summary>A plain coloured rectangle.</summary>
        public static RectTransform NewBox(Transform parent, string name, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.rectTransform.SetParent(parent, false);
            image.color = color;
            return image.rectTransform;
        }

        /// <summary>A text that never catches clicks.</summary>
        public static Text NewText(Transform parent, string words, int size, FontStyle style = FontStyle.Normal)
        {
            var text = new GameObject("Text", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            text.rectTransform.SetParent(parent, false);
            text.font = Font;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = Color.white;
            text.text = words;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        /// <summary>Stretches a rectangle over its parent.</summary>
        public static void Fill(RectTransform rect) => Anchor(rect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        /// <summary>Sets a rectangle's anchors and its distances from them.</summary>
        public static void Anchor(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

        /// <summary>Places a rectangle by its top-left corner, down from the parent's top-left corner.</summary>
        public static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}
