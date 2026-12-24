using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LedVenue
{
    /// <summary>
    /// Built game on Windows only: puts the LED floor's and wall's windows above every other program's, once,
    /// after the screens have been found and the main window placed, so no launcher, browser or taskbar can
    /// cover an LED.
    /// </summary>
    /// <remarks>
    /// Which windows those are comes from <see cref="ScreenRoles.FindLedWindows"/>. The admin screen's window
    /// on the PC monitor is never pinned (<see cref="AdminWindowRelease"/> even takes it back down), and nothing
    /// is pinned on a PC with a single monitor, where the game would bury the whole desktop. A secondary
    /// output's window opens a little after it is activated, so this waits for all of them before pinning.
    /// Switched off by "ledWindowsOnTop" in venue_config.json.
    /// </remarks>
    [RequireComponent(typeof(VenueConfig), typeof(StartupDisplay))]
    public sealed class LedWindowsOnTop : MonoBehaviour
    {
        const string LogTag = "[LedWindowsOnTop] ";
        const float DefaultWindowWaitTimeout = 5f;
        const float DefaultWindowPollInterval = .25f;
        const float ShortestPollInterval = .01f;
        const int SingleMonitor = 1;

        [Tooltip("Longest wait, in seconds after the screens are in place, for the LED windows to open.")]
        [SerializeField, Min(0f)] float windowWaitTimeout = DefaultWindowWaitTimeout;

        [Tooltip("Seconds between checks for the LED windows while waiting for them.")]
        [SerializeField, Min(ShortestPollInterval)] float windowPollInterval = DefaultWindowPollInterval;

#if UNITY_STANDALONE_WIN
        IEnumerator Start()
        {
            if (Application.isEditor) yield break;

            // StartupDisplay is done only after VenueConfig has found the screens.
            var startup = GetComponent<StartupDisplay>();
            var venue = GetComponent<VenueConfig>();
            while (!startup.Placed) yield return null;

            if (!venue.Settings.ledWindowsOnTop)
            {
                Debug.Log($"{LogTag}Switched off in venue_config.json: the LED windows are left as they are.", this);
                yield break;
            }
            if (Display.displays.Length <= SingleMonitor)
            {
                Debug.Log($"{LogTag}Only one monitor, so no window is put on top and the desktop stays usable.", this);
                yield break;
            }

            yield return PinOnce(venue.Roles.FindLedWindows());
        }

        IEnumerator PinOnce(List<GameWindowSpot> ledWindows)
        {
            if (ledWindows.Count == 0)
            {
                Debug.LogWarning($"{LogTag}No LED floor or wall window to put on top. If the LEDs are plugged in, check their sizes on the F3 page.", this);
                yield break;
            }

            var poll = new WaitForSecondsRealtime(windowPollInterval);
            float giveUpAt = Time.realtimeSinceStartup + windowWaitTimeout;
            while (ProcessWindows.CountOpen(ledWindows) < ledWindows.Count && Time.realtimeSinceStartup < giveUpAt)
                yield return poll;

            int pinned = ProcessWindows.PinToTopmost(ledWindows);
            string windows = string.Join(", ", ledWindows);
            if (pinned < ledWindows.Count)
                Debug.LogWarning($"{LogTag}Put {pinned} of {ledWindows.Count} LED window(s) on top ({windows}); " +
                                 $"the rest did not open within {windowWaitTimeout} s, or Windows refused.", this);
            else
                Debug.Log($"{LogTag}Put {pinned} LED window(s) on top ({windows}); the admin window is left as it is.", this);
        }
#endif
    }
}
