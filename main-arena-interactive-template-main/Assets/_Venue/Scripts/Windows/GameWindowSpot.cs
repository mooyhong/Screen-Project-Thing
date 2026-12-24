using UnityEngine;

namespace LedVenue
{
    /// <summary>
    /// One of the game's windows, told the way the Win32 side can find it: the main window, or a secondary
    /// output window on a monitor of a given size. Used to keep the admin screen's window out of Windows'
    /// always-on-top band and to put the LED floor's and wall's windows into it.
    /// </summary>
    public readonly struct GameWindowSpot
    {
        /// <summary>No window, or one that can't be told apart from another screen's.</summary>
        public static readonly GameWindowSpot Nowhere = new GameWindowSpot(false, Vector2Int.zero);

        /// <summary>The main window (Unity Display 1).</summary>
        public static readonly GameWindowSpot MainWindow = new GameWindowSpot(true, Vector2Int.zero);

        GameWindowSpot(bool isMainWindow, Vector2Int outputMonitorSize)
        {
            IsMainWindow = isMainWindow;
            OutputMonitorSize = outputMonitorSize;
        }

        /// <summary>A secondary output window on a monitor of <paramref name="monitorSize"/> pixels.</summary>
        public static GameWindowSpot OutputOnMonitorOfSize(Vector2Int monitorSize) =>
            new GameWindowSpot(false, monitorSize);

        /// <summary>True for the main window.</summary>
        public bool IsMainWindow { get; }

        /// <summary>The size of the monitor of a secondary output window, or zero for any other spot.</summary>
        public Vector2Int OutputMonitorSize { get; }

        /// <summary>True for a secondary output window.</summary>
        public bool IsOutput => OutputMonitorSize != Vector2Int.zero;

        /// <summary>True when there is a window to look for.</summary>
        public bool Exists => IsMainWindow || IsOutput;

        /// <inheritdoc/>
        public override string ToString() =>
            IsMainWindow ? "main window" : IsOutput ? $"output window on the {OutputMonitorSize.x}x{OutputMonitorSize.y} monitor" : "nowhere";
    }
}
