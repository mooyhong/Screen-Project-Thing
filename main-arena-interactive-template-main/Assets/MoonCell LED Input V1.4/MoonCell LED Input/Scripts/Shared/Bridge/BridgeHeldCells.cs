using System.Collections.Generic;

namespace MoonCellLEDInput
{
    /// <summary>
    /// The cells the bridge says are held right now, by bridge cell id. Not thread-safe:
    /// the owner locks around it.
    /// </summary>
    public sealed class BridgeHeldCells
    {
        readonly Dictionary<string, LedPoint> _byId = new Dictionary<string, LedPoint>();

        /// <summary>Number of held cells.</summary>
        public int Count => _byId.Count;

        /// <summary>Records (or moves) a held cell.</summary>
        public void Press(string id, LedPoint cell) => _byId[id] = cell;

        /// <summary>Forgets a cell. False when the id was not held.</summary>
        public bool Release(string id) => _byId.Remove(id);

        /// <summary>Forgets every cell (the bridge went away or sent a fresh hello).</summary>
        public void Clear() => _byId.Clear();

        /// <summary>A copy of every held cell, safe to hand to another thread.</summary>
        public LedPoint[] Snapshot()
        {
            var cells = new LedPoint[_byId.Count];
            _byId.Values.CopyTo(cells, 0);
            return cells;
        }
    }
}
