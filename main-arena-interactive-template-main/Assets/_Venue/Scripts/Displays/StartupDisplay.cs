using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LedVenue
{
    /// <summary>
    /// Built game only: puts the game's main window (Unity Display 1) on the monitor Display 1 belongs to,
    /// full screen at that monitor's own resolution, and says in the log which screen that is.
    /// </summary>
    /// <remarks>
    /// The three-screen flow: the PC monitor (1920x1080) is the Windows main display, so it is Display 1, the
    /// game opens there and its white loading flash lands on it instead of on an LED. The LED floor and the LED
    /// wall are found among the other displays by their resolution (ScreenFinder), and the admin screen sits
    /// on the PC monitor. Unity numbers its displays once, when the game opens: when it opened on an LED, that
    /// LED is Display 1 for the whole run and moving the window cannot change it, so this only warns.
    /// Unity can also reopen the window where it was last (or windowed after a hard kill), so every start the
    /// window is moved back to Display 1's monitor when it is somewhere else.
    /// </remarks>
    [RequireComponent(typeof(VenueConfig))]
    public sealed class StartupDisplay : MonoBehaviour
    {
        const string LogTag = "[StartupDisplay] ";
        const int MainDisplayIndex = 0;            // Unity's Display 1: the main window
        const int MainDisplayNumber = MainDisplayIndex + 1;

        VenueConfig venue;

        /// <summary>True once the main window has been placed (always true in the Editor).</summary>
        public bool Placed { get; private set; }

        /// <summary>True when Display 1 (the main window) is the PC monitor: the three-screen flow is in place.</summary>
        public bool MainWindowIsPcScreen { get; private set; }

        void Start()
        {
            venue = GetComponent<VenueConfig>();
            if (Application.isEditor)
            {
                // The Editor's Game views stand in for the monitors: the admin screen previews on the PC's display number.
                Placed = true;
                return;
            }
            StartCoroutine(PlaceMainWindow());
        }

        IEnumerator PlaceMainWindow()
        {
            // The window cannot be moved during the first frame, and VenueConfig assigns the screens in its Start.
            yield return null;

            var layout = new List<DisplayInfo>();
            Screen.GetDisplayLayout(layout);
            LogLayout(layout);

            var main = UnityEngine.Display.displays[MainDisplayIndex];
            Vector2Int mainSize = new Vector2Int(main.systemWidth, main.systemHeight);
            int target = FindMonitorOfSize(layout, mainSize);
            if (target >= 0 && !layout[target].Equals(Screen.mainWindowDisplayInfo))
            {
                Debug.Log($"{LogTag}Moving the main window to monitor {target} \"{layout[target].name}\" ({mainSize.x}x{mainSize.y})", this);
                // Moving a full-screen window is unreliable: move it as a window, then go full screen.
                if (Screen.fullScreenMode != FullScreenMode.Windowed)
                {
                    Screen.fullScreenMode = FullScreenMode.Windowed;
                    yield return null;
                }
                yield return Screen.MoveMainWindowTo(layout[target], Vector2Int.zero);
                yield return null;
            }

            Screen.SetResolution(mainSize.x, mainSize.y, FullScreenMode.FullScreenWindow);
            yield return null;

            ReportMainWindowRole(mainSize);
            Placed = true;
        }

        void LogLayout(List<DisplayInfo> layout)
        {
            for (int i = 0; i < layout.Count; i++)
                Debug.Log($"{LogTag}Monitor {i}: \"{layout[i].name}\" {layout[i].width}x{layout[i].height}, workArea={layout[i].workArea}", this);
            var displays = UnityEngine.Display.displays;
            for (int i = 0; i < displays.Length; i++)
                Debug.Log($"{LogTag}Unity Display {i + 1}: {displays[i].systemWidth}x{displays[i].systemHeight}", this);
        }

        // The monitor the main window is on when it has this size, otherwise the first monitor of this size; -1 = none.
        static int FindMonitorOfSize(List<DisplayInfo> layout, Vector2Int size)
        {
            DisplayInfo current = Screen.mainWindowDisplayInfo;
            if (current.width == size.x && current.height == size.y)
            {
                int index = layout.FindIndex(m => m.Equals(current));
                if (index >= 0) return index;
            }
            return layout.FindIndex(m => m.width == size.x && m.height == size.y);
        }

        void ReportMainWindowRole(Vector2Int mainSize)
        {
            string monitor = $"\"{Screen.mainWindowDisplayInfo.name}\" {mainSize.x}x{mainSize.y}";
            if (venue.Roles.IsLed(MainDisplayNumber))
            {
                Debug.LogWarning($"{LogTag}The game opened on an LED ({monitor} is Display 1), so the loading flash shows there. " +
                                 $"Make the PC monitor ({venue.Settings.PcScreenSize.x}x{venue.Settings.PcScreenSize.y}) the Windows main display " +
                                 "(Settings > System > Display > Make this my main display).", this);
                return;
            }
            MainWindowIsPcScreen = venue.Roles.Pc == MainDisplayNumber;
            Debug.Log(MainWindowIsPcScreen
                ? $"{LogTag}Main window = PC / admin screen on {monitor}. LED floor and wall are secondary displays."
                : $"{LogTag}Main window is on {monitor}: not an LED, but not the PC monitor either.", this);
        }
    }
}
