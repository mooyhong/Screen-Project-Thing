using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LedVenue
{
    /// <summary>The keyboard: 1-9 then 0 = game scene, M = mute, F3 = set-up page.</summary>
    [RequireComponent(typeof(SceneSwitcher), typeof(VenueConfig), typeof(VenuePage))]
    public sealed class VenueHotkeys : MonoBehaviour
    {
        const int SceneKeyCount = 10;   // 1-9, then 0

        SceneSwitcher scenes;
        VenueConfig venue;
        VenuePage page;

        /// <summary>
        /// True while keys and the test mouse must do nothing: the F3 page is open, someone is typing in a field, or
        /// another program has the focus (Unity still sees keys typed there, because it runs in the background).
        /// </summary>
        public bool Blocked => page.IsOpen || !Application.isFocused || IsTyping();

        void Awake()
        {
            scenes = GetComponent<SceneSwitcher>();
            venue = GetComponent<VenueConfig>();
            page = GetComponent<VenuePage>();
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !Application.isFocused) return;
            if (keyboard.f3Key.wasPressedThisFrame) page.Toggle();
            if (Blocked) return;

            if (keyboard.mKey.wasPressedThisFrame) venue.SetMuted(!venue.Settings.muted);
            for (int place = 0; place < SceneKeyCount && place < scenes.Names.Count; place++)
                if (IsSceneKeyPressed(keyboard, place)) { scenes.SwitchTo(place); return; }
        }

        // The number key (top row or keypad) of the scene at that place in the build list; 0 comes after 9.
        static bool IsSceneKeyPressed(Keyboard keyboard, int place)
        {
            bool isZero = place == SceneKeyCount - 1;
            Key top = isZero ? Key.Digit0 : Key.Digit1 + place;
            Key pad = isZero ? Key.Numpad0 : Key.Numpad1 + place;
            return keyboard[top].wasPressedThisFrame || keyboard[pad].wasPressedThisFrame;
        }

        static bool IsTyping()
        {
            EventSystem events = EventSystem.current;
            GameObject selected = events ? events.currentSelectedGameObject : null;
            return selected && selected.GetComponent<InputField>();
        }
    }
}
