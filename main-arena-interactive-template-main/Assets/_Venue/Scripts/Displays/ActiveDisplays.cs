using UnityEngine;

namespace LedVenue
{
    /// <summary>
    /// Turns on the extra monitors in a built game (Unity only drives Display 1 by itself), each at its own
    /// resolution. In the Editor it does nothing: there each Game view's display dropdown stands in for a monitor.
    /// </summary>
    public static class ActiveDisplays
    {
        // Display 1 is always on, and a display can be activated only once per run.
        static int activeCount = 1;

        /// <summary>Turns on displays 2 to <paramref name="highestNumber"/>. Monitors after that are left alone. Safe to call again.</summary>
        public static void Activate(int highestNumber)
        {
            if (Application.isEditor) return;
            int wanted = Mathf.Min(highestNumber, Display.displays.Length);
            for (; activeCount < wanted; activeCount++)
            {
                Display display = Display.displays[activeCount];
                display.Activate();
                display.SetRenderingResolution(display.systemWidth, display.systemHeight);
            }
        }
    }
}
