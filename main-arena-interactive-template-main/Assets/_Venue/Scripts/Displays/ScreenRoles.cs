using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LedVenue
{
    /// <summary>
    /// Which display shows what right now (1 = Display 1, 0 = none), worked out from the F3 page and the monitors
    /// plugged in, and which of the game's windows that makes the admin's and the LEDs'.
    /// </summary>
    public sealed class ScreenRoles
    {
        const int MainWindowDisplay = 1;    // Display 1 is the game's main window; every other display is a secondary output window
        const int FewestMonitorsToSearch = 2;

        readonly IReadOnlyList<Vector2Int> monitors;
        readonly bool isEditor;
        readonly HashSet<int> sureLeds = new();     // the displays that certainly show an LED

        ScreenRoles(int floor, int wall, int pc, int kiosk, IEnumerable<int> sureLeds, IReadOnlyList<Vector2Int> monitors, bool isEditor)
        {
            this.monitors = monitors;
            this.isEditor = isEditor;
            Floor = floor;
            Wall = wall == floor ? 0 : wall;
            Pc = IsLed(pc) ? 0 : pc;                                    // the admin screen never lands on an LED
            Kiosk = IsLed(kiosk) || kiosk == Pc ? 0 : kiosk;
            foreach (int number in sureLeds) if (IsLed(number)) this.sureLeds.Add(number);
        }

        /// <summary>The display of the LED floor.</summary>
        public int Floor { get; }

        /// <summary>The display of the LED wall.</summary>
        public int Wall { get; }

        /// <summary>The display of the PC monitor: the admin screen.</summary>
        public int Pc { get; }

        /// <summary>The display of the kiosk screen.</summary>
        public int Kiosk { get; }

        /// <summary>The highest display number in use.</summary>
        public int Highest => Mathf.Max(Mathf.Max(Floor, Wall), Mathf.Max(Pc, Kiosk));

        /// <summary>The displays the public sees.</summary>
        public IEnumerable<int> PublicDisplays => new[] { Floor, Wall, Kiosk }.Where(IsConnected);

        /// <summary>Works the roles out.</summary>
        /// <param name="settings">What the F3 page says.</param>
        /// <param name="monitors">Every monitor's size in the game's display order.</param>
        /// <param name="isEditor">In the Editor the Game views stand in for the monitors: the typed numbers are used as they are.</param>
        public static ScreenRoles Resolve(VenueSettings settings, IReadOnlyList<Vector2Int> monitors, bool isEditor)
        {
            int floor = settings.floorOut, wall = settings.wallOut, pc = settings.pcOut;
            if (isEditor || !settings.findScreensByResolution)
                return new ScreenRoles(floor, wall, pc, settings.kioskOut, new[] { floor, wall }, monitors, isEditor);
            if (monitors.Count < FewestMonitorsToSearch)
                return new ScreenRoles(floor, wall, pc, settings.kioskOut, Enumerable.Empty<int>(), monitors, false);

            FoundScreens found = ScreenFinder.Find(monitors, settings.FloorOutputSize, settings.WallOutputSize, settings.PcScreenSize);
            // A screen that was not found keeps its typed number, unless another screen was found there. With no LED
            // found at all (an office PC) every typed number stands.
            bool foundLed = found.Floor > 0 || found.Wall > 0;
            if (found.Floor > 0) floor = found.Floor;
            else if (floor == found.Wall || (foundLed && floor == found.Pc)) floor = 0;
            if (found.Wall > 0) wall = found.Wall;
            else if (wall == found.Floor || (foundLed && wall == found.Pc)) wall = 0;
            if (foundLed && found.Pc > 0) pc = found.Pc;
            return new ScreenRoles(floor, wall, pc, settings.kioskOut, new[] { found.Floor, found.Wall }, monitors, false);
        }

        /// <summary>True when this display shows the LED floor or the LED wall.</summary>
        public bool IsLed(int number) => number > 0 && (number == Floor || number == Wall);

        /// <summary>True when this display is plugged in (in the Editor every display counts as plugged in).</summary>
        public bool IsConnected(int number) => number > 0 && (isEditor || number <= monitors.Count);

        /// <summary>
        /// Which game window shows the admin screen, so it can be kept out of the always-on-top band.
        /// <see cref="GameWindowSpot.Nowhere"/> in the Editor, without a PC monitor, or when an LED's window is on a
        /// monitor of the same size, so no LED is ever let down.
        /// </summary>
        public GameWindowSpot AdminWindow
        {
            get
            {
                if (isEditor || !IsConnected(Pc)) return GameWindowSpot.Nowhere;
                if (Pc == MainWindowDisplay) return GameWindowSpot.MainWindow;
                Vector2Int size = monitors[Pc - 1];
                return IsOutputOfSize(Floor, size) || IsOutputOfSize(Wall, size)
                    ? GameWindowSpot.Nowhere : GameWindowSpot.OutputOnMonitorOfSize(size);
            }
        }

        /// <summary>
        /// The windows of the LED floor and wall, so they can be put above other programs. Empty in the Editor. An LED
        /// that is only guessed (its monitor was not recognised), or whose monitor is the same size as one without an
        /// LED, is left out, so the PC monitor's window is never pinned by mistake.
        /// </summary>
        public List<GameWindowSpot> FindLedWindows()
        {
            var spots = new List<GameWindowSpot>();
            if (isEditor) return spots;
            for (int number = MainWindowDisplay; number <= monitors.Count; number++)
            {
                if (!sureLeds.Contains(number)) continue;
                if (number == MainWindowDisplay) spots.Add(GameWindowSpot.MainWindow);
                else if (!SharesSizeWithOtherOutput(monitors[number - 1])) spots.Add(GameWindowSpot.OutputOnMonitorOfSize(monitors[number - 1]));
            }
            return spots;
        }

        /// <summary>What a display shows, for people: "FLOOR", "WALL", "PC", "KIOSK" or "not used".</summary>
        public string Describe(int number) =>
            number == Floor ? "FLOOR" : number == Wall ? "WALL" : number == Pc ? "PC" : number == Kiosk ? "KIOSK" : "not used";

        /// <summary>Every display with its size and what it shows, for people.</summary>
        public string Summary => isEditor
            ? $"Editor Game views: Display {Pc} = PC / admin · Display {Floor} = LED floor · Display {Wall} = LED wall"
            : string.Join(" · ", monitors.Select((size, i) => $"{i + 1} = {size.x}x{size.y} [{Describe(i + 1)}]"));

        // True when a secondary output that is not surely an LED is on a monitor of this size.
        bool SharesSizeWithOtherOutput(Vector2Int size)
        {
            for (int number = MainWindowDisplay + 1; number <= monitors.Count; number++)
                if (!sureLeds.Contains(number) && IsOutputOfSize(number, size)) return true;
            return false;
        }

        bool IsOutputOfSize(int number, Vector2Int size) =>
            number > MainWindowDisplay && number <= monitors.Count && monitors[number - 1] == size;
    }
}
