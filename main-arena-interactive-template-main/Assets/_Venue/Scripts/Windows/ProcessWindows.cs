#if UNITY_STANDALONE_WIN
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace LedVenue
{
    /// <summary>What one look at the game's own windows found.</summary>
    public readonly struct GameWindowsReport
    {
        /// <summary>Creates a report.</summary>
        public GameWindowsReport(int windows, int topmost, int adminWindows, int lowered)
        {
            Windows = windows;
            Topmost = topmost;
            AdminWindows = adminWindows;
            Lowered = lowered;
        }

        /// <summary>Visible, unowned top-level windows of this process (one per active display).</summary>
        public int Windows { get; }

        /// <summary>How many of them were in the always-on-top band before this look.</summary>
        public int Topmost { get; }

        /// <summary>How many of them are the admin screen's window.</summary>
        public int AdminWindows { get; }

        /// <summary>How many admin windows were taken out of the always-on-top band by this look.</summary>
        public int Lowered { get; }
    }

    /// <summary>
    /// This process's own top-level windows through the Win32 API. A Unity player opens one window per
    /// active display: the main window plus one "Unity Secondary Display" window per activated output.
    /// </summary>
    internal static class ProcessWindows
    {
        static readonly IntPtr TopmostBand = new IntPtr(-1);    // HWND_TOPMOST
        static readonly IntPtr NormalBand = new IntPtr(-2);     // HWND_NOTOPMOST
        const uint KeepSize = 0x0001;                           // SWP_NOSIZE
        const uint KeepPosition = 0x0002;                       // SWP_NOMOVE
        const uint KeepFocus = 0x0010;                          // SWP_NOACTIVATE
        const uint KeepPlacement = KeepSize | KeepPosition | KeepFocus;
        const uint OwnerQuery = 4;                              // GW_OWNER
        const int ExtendedStyleIndex = -20;                     // GWL_EXSTYLE
        const int TopmostStyle = 0x00000008;                    // WS_EX_TOPMOST
        const uint NearestMonitor = 2;                          // MONITOR_DEFAULTTONEAREST
        const int NameCapacity = 256;
        /// <summary>The Unity player's class name / title for every window but the main one (checked in UnityPlayer.dll 6000.0).</summary>
        const string SecondaryDisplayName = "Unity Secondary Display";

        delegate bool WindowVisitor(IntPtr window, IntPtr state);

        // Held in a field so the native side never calls a collected delegate.
        static readonly WindowVisitor Collector = CollectOwnWindow;
        static readonly List<IntPtr> Found = new List<IntPtr>();
        static readonly List<IntPtr> Matches = new List<IntPtr>();
        static readonly StringBuilder NameBuffer = new StringBuilder(NameCapacity);
        static uint ownProcessId;

        /// <summary>
        /// Takes the admin screen's window at <paramref name="admin"/> out of the always-on-top band when it
        /// is in it, without moving, resizing or focusing it; every other game window is left as it is.
        /// When another program's window is in front, the admin window goes right under it, so whatever the
        /// staff just opened (Explorer, a browser) stays on top.
        /// </summary>
        /// <param name="admin">Where the admin screen's window is.</param>
        /// <returns>What was found and done.</returns>
        public static GameWindowsReport ReleaseAdminWindow(GameWindowSpot admin)
        {
            CollectGameWindows();

            int topmost = 0, adminWindows = 0, lowered = 0;
            foreach (IntPtr window in Found)
            {
                bool isTopmost = IsTopmost(window);
                if (isTopmost) topmost++;
                if (!IsAt(window, admin)) continue;

                adminWindows++;
                // Only when it is topmost: lowering it every time would lift it over the PC's other windows again.
                if (!isTopmost) continue;
                Lower(window);
                lowered++;
            }
            return new GameWindowsReport(Found.Count, topmost, adminWindows, lowered);
        }

        /// <summary>How many of <paramref name="spots"/> already have their window open.</summary>
        /// <param name="spots">The windows to look for.</param>
        public static int CountOpen(IReadOnlyList<GameWindowSpot> spots)
        {
            CollectWindowsAt(spots);
            return Matches.Count;
        }

        /// <summary>
        /// Puts the windows at <paramref name="spots"/> into the always-on-top band, once, without moving,
        /// resizing or focusing them; every other game window is left as it is.
        /// </summary>
        /// <param name="spots">The windows to pin.</param>
        /// <returns>How many windows Windows accepted as always-on-top.</returns>
        public static int PinToTopmost(IReadOnlyList<GameWindowSpot> spots)
        {
            CollectWindowsAt(spots);
            int pinned = 0;
            foreach (IntPtr window in Matches)
                if (SetWindowPos(window, TopmostBand, 0, 0, 0, 0, KeepPlacement)) pinned++;
            return pinned;
        }

        // Fills Matches with one open window per spot. Two spots of the same size get two different windows.
        static void CollectWindowsAt(IReadOnlyList<GameWindowSpot> spots)
        {
            CollectGameWindows();
            Matches.Clear();
            foreach (GameWindowSpot spot in spots)
            {
                foreach (IntPtr window in Found)
                {
                    if (Matches.Contains(window) || !IsAt(window, spot)) continue;
                    Matches.Add(window);
                    break;
                }
            }
        }

        static void CollectGameWindows()
        {
            Found.Clear();
            ownProcessId = GetCurrentProcessId();
            EnumWindows(Collector, IntPtr.Zero);
        }

        // HWND_NOTOPMOST puts a window on top of all normal windows. Placing a topmost window after a normal
        // window also drops it out of the always-on-top band, but under that window: used when the staff are
        // in another program, so the game never comes up over it.
        static void Lower(IntPtr window)
        {
            IntPtr front = GetForegroundWindow();
            bool otherProgramInFront = front != IntPtr.Zero && !Found.Contains(front) && !IsTopmost(front);
            if (otherProgramInFront) SetWindowPos(window, front, 0, 0, 0, 0, KeepPlacement);
            if (IsTopmost(window)) SetWindowPos(window, NormalBand, 0, 0, 0, 0, KeepPlacement);
        }

        static bool IsAt(IntPtr window, GameWindowSpot spot)
        {
            bool isSecondary = IsSecondaryDisplayWindow(window);
            if (spot.IsMainWindow) return !isSecondary;
            if (!spot.IsOutput || !isSecondary) return false;
            return MonitorSizeOf(window) == spot.OutputMonitorSize;
        }

        static bool IsSecondaryDisplayWindow(IntPtr window)
        {
            NameBuffer.Clear();
            GetClassName(window, NameBuffer, NameCapacity);
            if (NameBuffer.ToString() == SecondaryDisplayName) return true;

            NameBuffer.Clear();
            GetWindowText(window, NameBuffer, NameCapacity);
            return NameBuffer.ToString() == SecondaryDisplayName;
        }

        static bool IsTopmost(IntPtr window) =>
            (GetWindowLong(window, ExtendedStyleIndex) & TopmostStyle) != 0;

        /// <summary>The pixel size of the monitor <paramref name="window"/> is on, or zero when unknown.</summary>
        static Vector2Int MonitorSizeOf(IntPtr window)
        {
            IntPtr monitor = MonitorFromWindow(window, NearestMonitor);
            var info = new MonitorInfo { size = (uint)Marshal.SizeOf<MonitorInfo>() };
            if (monitor == IntPtr.Zero || !GetMonitorInfo(monitor, ref info)) return Vector2Int.zero;

            return new Vector2Int(info.monitor.right - info.monitor.left, info.monitor.bottom - info.monitor.top);
        }

        [AOT.MonoPInvokeCallback(typeof(WindowVisitor))]
        static bool CollectOwnWindow(IntPtr window, IntPtr state)
        {
            GetWindowThreadProcessId(window, out uint processId);
            bool isGameWindow = processId == ownProcessId && IsWindowVisible(window) &&
                                GetWindow(window, OwnerQuery) == IntPtr.Zero;
            if (isGameWindow) Found.Add(window);
            return true;   // keep enumerating
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Rect
        {
            public int left;
            public int top;
            public int right;
            public int bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct MonitorInfo
        {
            public uint size;
            public Rect monitor;
            public Rect work;
            public uint flags;
        }

        [DllImport("user32.dll")]
        static extern bool EnumWindows(WindowVisitor visitor, IntPtr state);

        [DllImport("user32.dll")]
        static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

        [DllImport("user32.dll")]
        static extern bool IsWindowVisible(IntPtr window);

        [DllImport("user32.dll")]
        static extern IntPtr GetWindow(IntPtr window, uint relation);

        [DllImport("user32.dll")]
        static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        static extern bool SetWindowPos(IntPtr window, IntPtr insertAfter, int x, int y, int width, int height, uint flags);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetClassName(IntPtr window, StringBuilder name, int capacity);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetWindowText(IntPtr window, StringBuilder text, int capacity);

        [DllImport("user32.dll")]
        static extern int GetWindowLong(IntPtr window, int index);

        [DllImport("user32.dll")]
        static extern IntPtr MonitorFromWindow(IntPtr window, uint flags);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

        [DllImport("kernel32.dll")]
        static extern uint GetCurrentProcessId();
    }
}
#endif
