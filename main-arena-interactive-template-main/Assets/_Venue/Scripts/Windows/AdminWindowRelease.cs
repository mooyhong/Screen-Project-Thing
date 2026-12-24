using System.Collections;
using UnityEngine;

namespace LedVenue
{
    /// <summary>
    /// Built game on Windows only: keeps the admin screen's window on the PC monitor out of Windows'
    /// always-on-top band, so the staff can still click the desktop and taskbar there and Explorer or any
    /// other program opens over the game instead of under it. The LED floor's and walls' windows are left
    /// exactly as they are.
    /// </summary>
    /// <remarks>
    /// Unity's full-screen windows can end up "topmost", and a borderless topmost window covering the PC
    /// monitor swallows every click and buries every new window there. Every few seconds this looks at the
    /// game's own windows and, only when the admin one is topmost, lowers it once (lowering it every time
    /// would lift it over the PC's other windows again). Which window is the admin's comes from
    /// <see cref="ScreenRoles.AdminWindow"/>.
    /// </remarks>
    [RequireComponent(typeof(VenueConfig))]
    public sealed class AdminWindowRelease : MonoBehaviour
    {
        const string LogTag = "[AdminWindow] ";
        const float DefaultCheckInterval = 1f;

        [Tooltip("Off = never touch the game's windows.")]
        [SerializeField] bool releaseAdminWindow = true;

        [Tooltip("Seconds between looks at the game's windows.")]
        [SerializeField, Min(0.1f)] float checkInterval = DefaultCheckInterval;

        VenueConfig venue;
        string lastState;
        int timesLowered;

        /// <summary>How many times the admin window has been taken out of the always-on-top band this run.</summary>
        public int TimesLowered => timesLowered;

        IEnumerator Start()
        {
            if (Application.isEditor || !releaseAdminWindow) yield break;
            venue = GetComponent<VenueConfig>();

            var wait = new WaitForSecondsRealtime(checkInterval);
            while (true)
            {
                Check();
                yield return wait;
            }
        }

        void Check()
        {
#if UNITY_STANDALONE_WIN
            ScreenRoles roles = venue.Roles;
            GameWindowSpot admin = roles.AdminWindow;
            GameWindowsReport report = ProcessWindows.ReleaseAdminWindow(admin);

            if (report.Lowered > 0)
            {
                timesLowered += report.Lowered;
                if (timesLowered == report.Lowered)
                    Debug.Log($"{LogTag}The admin window ({admin}) was always-on-top; lowered it so the PC monitor's other windows and mouse work again.", this);
            }

            // Logged when the windows or the admin spot change, not when Unity merely makes a window topmost again.
            string state = $"{report.Windows} game window(s); admin = {admin}, {report.AdminWindows} found";
            if (state == lastState) return;
            lastState = state;
            string line = $"{LogTag}{state}; {report.Topmost} were always-on-top, {timesLowered} admin lowering(s) so far";
            int pc = roles.Pc;
            bool sizeTie = !admin.Exists && roles.IsConnected(pc);
            if (sizeTie)
                Debug.LogWarning($"{line}. The PC monitor (Display {pc}) is the same size as an LED output, " +
                                 "so its window can't be told apart and is left as it is.", this);
            else
                Debug.Log(line + ".", this);
#endif
        }
    }
}
