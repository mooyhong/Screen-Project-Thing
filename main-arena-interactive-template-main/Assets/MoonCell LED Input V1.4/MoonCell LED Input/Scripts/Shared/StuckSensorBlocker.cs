using System;
using System.Collections.Generic;
using UnityEngine;

namespace MoonCellLEDInput
{

    /// <summary>
    /// Mutes a floor cell that keeps reporting a press for longer than any real step
    /// lasts — a sensor blocked by debris, water, a dropped bag, or one whose hardware
    /// threshold is set too low. The mute is temporary: the cell comes back on its own
    /// once it stops reporting, so nothing needs clearing by hand.
    ///
    /// The stream carries no release packet, so "still held" is inferred from the gap
    /// between repeats: anything arriving within <see cref="HoldGapTolerance"/> of the
    /// previous report continues the same hold, and a wider gap starts a fresh one.
    /// That makes the blink between repeats — and a foot that lifts and lands again
    /// quickly — count as one continuous hold, which is what catches a stuck sensor.
    ///
    /// Pure state machine: no Unity time, no scene dependency. The caller supplies the
    /// clock, so the same class works for live packets and for replayed captures.
    /// </summary>
    public sealed class StuckSensorBlocker
    {
        /// <summary>What one cell is doing right now.</summary>
        struct CellState
        {
            /// <summary>Start of the current unbroken chain of repeats.</summary>
            public float HoldStart;

            /// <summary>Arrival time of the most recent report.</summary>
            public float LastSeen;

            /// <summary>Whether the cell is currently muted.</summary>
            public bool Blocked;
        }

        readonly Dictionary<Vector2Int, CellState> _cells = new Dictionary<Vector2Int, CellState>();
        readonly HashSet<Vector2Int> _blocked = new HashSet<Vector2Int>();
        readonly List<Vector2Int> _expired = new List<Vector2Int>(); // scratch: no alloc per frame

        float _holdToBlock = 3f;
        float _releaseToUnblock = 1f;
        float _holdGapTolerance = 0.15f;

        /// <summary>Raised when a cell becomes muted, on the thread that called <see cref="RegisterPress"/>.</summary>
        public event Action<Vector2Int> SensorBlocked;

        /// <summary>Raised when a muted cell is let back in, from <see cref="ReleaseExpired"/>.</summary>
        public event Action<Vector2Int> SensorUnblocked;

        /// <summary>
        /// Seconds a cell must report continuously before it is muted. Keep it well
        /// above the longest deliberate stand a player can make on one cell.
        /// </summary>
        public float HoldToBlockDuration
        {
            get => _holdToBlock;
            set => _holdToBlock = Mathf.Max(0f, value);
        }

        /// <summary>Seconds of silence a muted cell needs before it is let back in.</summary>
        public float ReleaseToUnblockDuration
        {
            get => _releaseToUnblock;
            set => _releaseToUnblock = Mathf.Max(0f, value);
        }

        /// <summary>
        /// Longest gap between two reports still counted as one continuous hold.
        /// Must exceed the controller's repeat interval (~10–170 ms) or every hold
        /// breaks at the first blink and nothing is ever blocked.
        /// </summary>
        public float HoldGapTolerance
        {
            get => _holdGapTolerance;
            set => _holdGapTolerance = Mathf.Max(0f, value);
        }

        /// <summary>Cells currently muted.</summary>
        public IReadOnlyCollection<Vector2Int> BlockedCells => _blocked;

        /// <summary>How many cells are currently muted.</summary>
        public int BlockedCount => _blocked.Count;

        /// <summary>True while this cell is muted.</summary>
        public bool IsBlocked(Vector2Int cell) => _blocked.Contains(cell);

        /// <summary>
        /// Records one reported press and returns false when the cell is muted and the
        /// press should be dropped. Reporting while muted is expected — a stuck sensor
        /// keeps talking — and each report restarts that cell's release countdown.
        /// </summary>
        /// <param name="cell">0-based floor cell.</param>
        /// <param name="arrivalTime">When the packet arrived, on the caller's clock.</param>
        public bool RegisterPress(Vector2Int cell, float arrivalTime)
        {
            if (!_cells.TryGetValue(cell, out CellState state))
            {
                _cells[cell] = new CellState { HoldStart = arrivalTime, LastSeen = arrivalTime };
                return true; // first sighting can never be a stuck sensor
            }

            // A gap wider than the tolerance means the foot came off: restart the hold.
            if (arrivalTime - state.LastSeen > _holdGapTolerance)
                state.HoldStart = arrivalTime;

            state.LastSeen = arrivalTime;

            bool wasBlocked = state.Blocked;
            if (!wasBlocked && arrivalTime - state.HoldStart >= _holdToBlock)
            {
                state.Blocked = true;
                _blocked.Add(cell);
            }

            _cells[cell] = state;

            if (state.Blocked && !wasBlocked) SensorBlocked?.Invoke(cell);
            return !state.Blocked;
        }

        /// <summary>
        /// Lets back in every muted cell that has been silent for
        /// <see cref="ReleaseToUnblockDuration"/>. Call once per frame — a release is
        /// the *absence* of packets, so nothing else can drive it.
        /// </summary>
        /// <param name="now">Current time, on the same clock as <see cref="RegisterPress"/>.</param>
        public void ReleaseExpired(float now)
        {
            if (_blocked.Count == 0) return;

            _expired.Clear();
            foreach (Vector2Int cell in _blocked)
                if (now - _cells[cell].LastSeen >= _releaseToUnblock)
                    _expired.Add(cell);

            foreach (Vector2Int cell in _expired)
            {
                _blocked.Remove(cell);
                _cells.Remove(cell); // forget it: the next press starts a clean hold chain
                SensorUnblocked?.Invoke(cell);
            }
        }

        /// <summary>Forgets every cell, muted or not. Raises no events.</summary>
        public void Clear()
        {
            _cells.Clear();
            _blocked.Clear();
            _expired.Clear();
        }
    }
}
