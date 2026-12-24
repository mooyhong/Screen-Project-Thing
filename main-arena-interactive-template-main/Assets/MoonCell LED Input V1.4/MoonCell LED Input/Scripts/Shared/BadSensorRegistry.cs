using System;
using System.Collections.Generic;
using UnityEngine;

namespace MoonCellLEDInput
{

    /// <summary>
    /// A permanent ignore-list for floor cells whose hardware misfires — a sensor that
    /// reports with nothing on it, a false threshold, a dead-short cell. Unlike
    /// <see cref="StuckSensorBlocker"/>, which mutes a cell only while it keeps talking
    /// and lets it back on its own, a cell marked bad here stays ignored until it is
    /// unmarked or cleared by hand. That is the point: in a game where a player holds one
    /// position for minutes, a self-releasing mute cannot tell bad hardware from a
    /// dedicated foot, so bad cells are found up front instead.
    ///
    /// They are found by calibration, not by timing. Clear the floor of feet, open a
    /// check window with <see cref="BeginCheck"/>, and every cell that reports inside it
    /// is marked — because with nobody standing on the floor, anything that fires can
    /// only be misbehaving hardware.
    ///
    /// Pure state machine: no Unity time, no scene dependency. The caller supplies the
    /// clock, so the same class works for live packets and for replayed captures.
    /// </summary>
    public sealed class BadSensorRegistry
    {
        readonly HashSet<Vector2Int> _bad = new HashSet<Vector2Int>();

        // Presses arriving before this instant (caller's clock) are marked bad. Starts in
        // the past so no window is open until BeginCheck moves it forward.
        float _checkUntil = float.NegativeInfinity;

        /// <summary>Raised when a cell is first marked bad, on the thread that called <see cref="RegisterPress"/>.</summary>
        public event Action<Vector2Int> SensorMarkedBad;

        /// <summary>Raised when a cell is taken off the bad-list by <see cref="Unmark"/> or <see cref="Clear"/>.</summary>
        public event Action<Vector2Int> SensorUnmarked;

        /// <summary>Cells currently marked bad.</summary>
        public IReadOnlyCollection<Vector2Int> BadCells => _bad;

        /// <summary>How many cells are currently marked bad.</summary>
        public int BadCount => _bad.Count;

        /// <summary>True while this cell is marked bad.</summary>
        public bool IsBad(Vector2Int cell) => _bad.Contains(cell);

        /// <summary>True while a check window opened by <see cref="BeginCheck"/> is still running.</summary>
        /// <param name="now">Current time, on the same clock as <see cref="RegisterPress"/>.</param>
        public bool IsChecking(float now) => now < _checkUntil;

        /// <summary>
        /// Opens a check window of <paramref name="duration"/> seconds. Every cell that
        /// reports before it closes is marked bad, so the floor must be clear of feet
        /// first. Calling again while a window is open replaces it.
        /// </summary>
        /// <param name="now">Current time, on the caller's clock.</param>
        /// <param name="duration">Length of the window in seconds; clamped to zero at minimum.</param>
        public void BeginCheck(float now, float duration) => _checkUntil = now + Mathf.Max(0f, duration);

        /// <summary>Closes any open check window immediately, without marking anything further.</summary>
        public void EndCheck() => _checkUntil = float.NegativeInfinity;

        /// <summary>
        /// Records one reported press. Inside a check window a fresh cell is marked bad;
        /// outside one nothing new is marked. Returns false when the cell is bad and the
        /// press should be dropped — which is always true for a cell marked this call, so
        /// a cell caught mid-check never leaks an event.
        /// </summary>
        /// <param name="cell">0-based floor cell.</param>
        /// <param name="arrivalTime">When the packet arrived, on the caller's clock.</param>
        public bool RegisterPress(Vector2Int cell, float arrivalTime)
        {
            if (arrivalTime < _checkUntil && _bad.Add(cell))
                SensorMarkedBad?.Invoke(cell);

            return !_bad.Contains(cell);
        }

        /// <summary>Takes one cell off the bad-list, letting its presses through again.</summary>
        /// <returns>True if the cell was marked bad and is now cleared.</returns>
        public bool Unmark(Vector2Int cell)
        {
            if (!_bad.Remove(cell)) return false;
            SensorUnmarked?.Invoke(cell);
            return true;
        }

        /// <summary>Empties the bad-list, raising <see cref="SensorUnmarked"/> for each cell.</summary>
        public void Clear()
        {
            if (_bad.Count == 0) return;

            var cleared = new List<Vector2Int>(_bad);
            _bad.Clear();
            foreach (Vector2Int cell in cleared) SensorUnmarked?.Invoke(cell);
        }
    }
}
