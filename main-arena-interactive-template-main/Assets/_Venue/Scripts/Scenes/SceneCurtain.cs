using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LedVenue
{
    /// <summary>
    /// A black cover over the public's screens (LED floor, LED wall, kiosk) while one game scene is swapped for
    /// another, so nobody sees a half-loaded scene. The PC monitor is never covered. The sound fades with it.
    /// </summary>
    [RequireComponent(typeof(MasterVolume))]
    public sealed class SceneCurtain : MonoBehaviour
    {
        const int SortingOrder = 32000;     // over everything else on those screens
        const float DefaultFadeSeconds = .5f;
        const float ShortestFadeSeconds = .01f;

        [Tooltip("Seconds to fade to black, and again to fade back in.")]
        [SerializeField, Min(ShortestFadeSeconds)] float fadeSeconds = DefaultFadeSeconds;

        readonly Dictionary<int, Image> covers = new();
        MasterVolume sound;
        float black = 1f;                   // the game starts black and fades in

        void Awake() => sound = GetComponent<MasterVolume>();

        /// <summary>Covers exactly these displays (1 = Display 1) from now on.</summary>
        public void SetDisplays(IEnumerable<int> displayNumbers)
        {
            foreach (Image cover in covers.Values) Destroy(cover.transform.parent.gameObject);
            covers.Clear();
            foreach (int number in displayNumbers)
                if (!covers.ContainsKey(number)) covers.Add(number, NewCover(number));
            Show();
        }

        /// <summary>Fades to black.</summary>
        public IEnumerator Close() => FadeTo(1f);

        /// <summary>Fades back to the picture.</summary>
        public IEnumerator Open() => FadeTo(0f);

        IEnumerator FadeTo(float target)
        {
            while (!Mathf.Approximately(black, target))
            {
                black = Mathf.MoveTowards(black, target, Time.unscaledDeltaTime / fadeSeconds);
                Show();
                yield return null;
            }
        }

        void Show()
        {
            foreach (Image cover in covers.Values)
            {
                cover.color = new Color(0f, 0f, 0f, black);
                cover.enabled = black > 0f;
            }
            sound.SetFade(1f - black);
        }

        Image NewCover(int displayNumber)
        {
            Canvas canvas = VenueUi.NewOverlay(transform, $"Scene curtain (Display {displayNumber})", displayNumber, SortingOrder);
            RectTransform cover = VenueUi.NewBox(canvas.transform, "Black", Color.black);
            VenueUi.Fill(cover);
            var image = cover.GetComponent<Image>();
            image.raycastTarget = false;
            return image;
        }
    }
}
