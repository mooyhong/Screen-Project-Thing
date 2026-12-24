using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LedVenue
{
    /// <summary>Shows each screen's number and role, big, on the screen itself for a few seconds.</summary>
    [RequireComponent(typeof(VenueConfig))]
    public sealed class ScreenIdentifier : MonoBehaviour
    {
        /// <summary>How long the numbers stay.</summary>
        public const float ShowSeconds = 8f;
        const int SortingOrder = 700;       // over the F3 page
        const int FontSize = 120;
        static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);
        static readonly Color BackColor = new Color(0f, 0f, 0f, .6f);
        static readonly Color TextColor = new Color(1f, .85f, .2f);

        readonly List<GameObject> labels = new();
        VenueConfig venue;
        Coroutine showing;

        void Awake() => venue = GetComponent<VenueConfig>();

        /// <summary>Shows the numbers now.</summary>
        public void Show()
        {
            if (showing != null) StopCoroutine(showing);
            showing = StartCoroutine(ShowForAWhile());
        }

        IEnumerator ShowForAWhile()
        {
            Clear();
            int count = Application.isEditor ? venue.Roles.Highest : Display.displays.Length;
            for (int number = 1; number <= count; number++)
                if (Application.isEditor || Display.displays[number - 1].active) labels.Add(NewLabel(number));
            yield return new WaitForSecondsRealtime(ShowSeconds);
            Clear();
            showing = null;
        }

        void Clear()
        {
            foreach (GameObject label in labels) Destroy(label);
            labels.Clear();
        }

        GameObject NewLabel(int number)
        {
            Canvas canvas = VenueUi.NewOverlay(transform, $"Identify display {number}", number, SortingOrder);
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.matchWidthOrHeight = 1f;
            RectTransform back = VenueUi.NewBox(canvas.transform, "Back", BackColor);
            back.GetComponent<Image>().raycastTarget = false;
            VenueUi.Fill(back);
            string size = Application.isEditor ? "" : $"\n{Display.displays[number - 1].systemWidth} x {Display.displays[number - 1].systemHeight}";
            Text text = VenueUi.NewText(canvas.transform, $"GAME DISPLAY {number}{size}\n{venue.Roles.Describe(number)}", FontSize, FontStyle.Bold);
            text.alignment = TextAnchor.MiddleCenter;
            text.color = TextColor;
            VenueUi.Fill(text.rectTransform);
            return canvas.gameObject;
        }
    }
}
