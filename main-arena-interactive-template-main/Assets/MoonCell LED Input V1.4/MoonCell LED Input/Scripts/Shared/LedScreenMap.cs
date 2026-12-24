using System.Collections.Generic;
using UnityEngine;

namespace MoonCellLEDInput
{

    /// <summary>
    /// Optional remap from controller-reported screens to physical positions, for
    /// when the real-world screen layout no longer matches what the controller
    /// thinks (screens moved, swapped, or mounted flipped) and reconfiguring the
    /// controller itself isn't an option.
    ///
    /// The wire decode (<see cref="UdpSampleReceiver"/>) is fixed and verified — this
    /// asset only re-shuffles whole screens after decoding. Left unassigned on the
    /// probe, or freshly created, it is an identity map: every screen stays where
    /// the controller reports it.
    ///
    /// Author it visually via its inspector: click two screens to swap them, select
    /// a screen to flip its sensors. Create via Assets ▸ Create ▸ LED Floor ▸ Screen Map.
    /// </summary>
    [CreateAssetMenu(fileName = "LedScreenMap", menuName = "LED Floor/Screen Map")]
    public class LedScreenMap : ScriptableObject
    {
        [Header("Floor size (in screens, as the controller reports it)")]
        [SerializeField, Min(1)] int screenCols = 22;
        [SerializeField, Min(1)] int screenRows = 5;

        [Header("Sensors per screen")]
        [SerializeField, Min(1)] int sensorCols = 4;
        [SerializeField, Min(1)] int sensorRows = 16;

        // physicalOf[srcIndex] = where the controller's screen srcIndex actually sits.
        // flipX/flipY[srcIndex] = that screen's sensors are mirrored in the real world.
        [SerializeField, HideInInspector] Vector2Int[] physicalOf;
        [SerializeField, HideInInspector] bool[] flipX;
        [SerializeField, HideInInspector] bool[] flipY;

        /// <summary>Screens across, as reported by the controller.</summary>
        public int ScreenCols => screenCols;

        /// <summary>Screens down, as reported by the controller.</summary>
        public int ScreenRows => screenRows;

        /// <summary>Sensor columns per screen.</summary>
        public int SensorCols => sensorCols;

        /// <summary>Sensor rows per screen.</summary>
        public int SensorRows => sensorRows;

        /// <summary>Total screens on the floor.</summary>
        public int ScreenCount => screenCols * screenRows;

        /// <summary>
        /// Remaps a decoded sensor cell through the screen layout. Cells outside the
        /// configured floor pass through unchanged (the caller range-checks anyway).
        /// </summary>
        public Vector2Int MapCell(int col, int row)
        {
            EnsureBuilt();

            int sx = col / sensorCols, sy = row / sensorRows;
            if (col < 0 || row < 0 || sx >= screenCols || sy >= screenRows)
                return new Vector2Int(col, row);

            int i = sy * screenCols + sx;
            int lx = col % sensorCols, ly = row % sensorRows;
            if (flipX[i]) lx = sensorCols - 1 - lx;
            if (flipY[i]) ly = sensorRows - 1 - ly;

            Vector2Int target = physicalOf[i];
            return new Vector2Int(target.x * sensorCols + lx, target.y * sensorRows + ly);
        }

        /// <summary>Physical position of a controller-reported screen.</summary>
        public Vector2Int PhysicalOf(int sx, int sy)
        {
            EnsureBuilt();
            return physicalOf[sy * screenCols + sx];
        }

        /// <summary>
        /// The controller-reported screen sitting at a physical position, or
        /// (-1,-1) when the map is broken and nothing sits there.
        /// </summary>
        public Vector2Int SourceAt(Vector2Int physical)
        {
            EnsureBuilt();
            for (int i = 0; i < physicalOf.Length; i++)
                if (physicalOf[i] == physical)
                    return new Vector2Int(i % screenCols, i / screenCols);
            return new Vector2Int(-1, -1);
        }

        /// <summary>True when the reported screen's sensor columns are mirrored.</summary>
        public bool GetFlipX(int sx, int sy) { EnsureBuilt(); return flipX[sy * screenCols + sx]; }

        /// <summary>True when the reported screen's sensor rows are mirrored.</summary>
        public bool GetFlipY(int sx, int sy) { EnsureBuilt(); return flipY[sy * screenCols + sx]; }

        /// <summary>Swaps whatever sits at two physical positions.</summary>
        public void SwapPhysical(Vector2Int a, Vector2Int b)
        {
            EnsureBuilt();
            int ia = IndexOfPhysical(a), ib = IndexOfPhysical(b);
            if (ia < 0 || ib < 0) return;
            (physicalOf[ia], physicalOf[ib]) = (physicalOf[ib], physicalOf[ia]);
        }

        /// <summary>Toggles the mirrored-columns flag of the screen at a physical position.</summary>
        public void ToggleFlipX(Vector2Int physical)
        {
            int i = IndexOfPhysical(physical);
            if (i >= 0) flipX[i] = !flipX[i];
        }

        /// <summary>Toggles the mirrored-rows flag of the screen at a physical position.</summary>
        public void ToggleFlipY(Vector2Int physical)
        {
            int i = IndexOfPhysical(physical);
            if (i >= 0) flipY[i] = !flipY[i];
        }

        /// <summary>Restores the identity layout: every screen where the controller says.</summary>
        public void ResetIdentity()
        {
            int n = ScreenCount;
            physicalOf = new Vector2Int[n];
            flipX = new bool[n];
            flipY = new bool[n];
            for (int i = 0; i < n; i++)
                physicalOf[i] = new Vector2Int(i % screenCols, i / screenCols);
        }

        /// <summary>
        /// Reports layout problems: physical slots that are empty or double-booked.
        /// Empty list = healthy. Swaps can't break this; resizing can.
        /// </summary>
        public List<string> Validate()
        {
            EnsureBuilt();
            var problems = new List<string>();
            var seen = new Dictionary<Vector2Int, int>();
            for (int i = 0; i < physicalOf.Length; i++)
            {
                Vector2Int p = physicalOf[i];
                if (p.x < 0 || p.x >= screenCols || p.y < 0 || p.y >= screenRows)
                    problems.Add($"screen ({i % screenCols + 1},{i / screenCols + 1}) maps outside the floor at {p}.");
                else if (seen.TryGetValue(p, out int other))
                    problems.Add($"physical slot ({p.x + 1},{p.y + 1}) holds two screens " +
                                 $"({other % screenCols + 1},{other / screenCols + 1}) and ({i % screenCols + 1},{i / screenCols + 1}).");
                else
                    seen[p] = i;
            }
            if (seen.Count < ScreenCount)
                problems.Add($"{ScreenCount - seen.Count} physical slot(s) have no screen.");
            return problems;
        }

        /// <summary>
        /// Exports the current layout to a JSON-serializable <see cref="LedScreenMapData"/>
        /// (with <c>enabled = true</c>), for writing into LedInputConfig.json. The arrays
        /// are copied, so the returned data is independent of this asset.
        /// </summary>
        public LedScreenMapData ToData()
        {
            EnsureBuilt();
            return new LedScreenMapData
            {
                enabled = true,
                screenCols = screenCols,
                screenRows = screenRows,
                sensorCols = sensorCols,
                sensorRows = sensorRows,
                physicalOf = (Vector2Int[])physicalOf.Clone(),
                flipX = (bool[])flipX.Clone(),
                flipY = (bool[])flipY.Clone(),
            };
        }

        /// <summary>
        /// Overwrites this map's layout from JSON-loaded <paramref name="data"/>. Falls back
        /// to <see cref="ResetIdentity"/> (and warns) when the arrays don't match the screen
        /// count, so a malformed config can never leave the map in a half-built state.
        /// </summary>
        public void ApplyData(LedScreenMapData data)
        {
            if (data == null) return;

            screenCols = Mathf.Max(1, data.screenCols);
            screenRows = Mathf.Max(1, data.screenRows);
            sensorCols = Mathf.Max(1, data.sensorCols);
            sensorRows = Mathf.Max(1, data.sensorRows);

            if (data.HasValidShape())
            {
                physicalOf = (Vector2Int[])data.physicalOf.Clone();
                flipX = (bool[])data.flipX.Clone();
                flipY = (bool[])data.flipY.Clone();
            }
            else
            {
                Debug.LogWarning("[LedScreenMap] Config screen-map arrays don't match " +
                                 $"{ScreenCount} screens; falling back to identity.");
                ResetIdentity();
            }
        }

        /// <summary>
        /// Builds a throwaway runtime map from JSON-loaded <paramref name="data"/> — for a
        /// consumer that wants a live <see cref="LedScreenMap"/> without an authored asset.
        /// The instance is not saved to disk; destroy it when done.
        /// </summary>
        public static LedScreenMap CreateFromData(LedScreenMapData data)
        {
            var map = CreateInstance<LedScreenMap>();
            map.ApplyData(data);
            return map;
        }

        int IndexOfPhysical(Vector2Int physical)
        {
            for (int i = 0; i < physicalOf.Length; i++)
                if (physicalOf[i] == physical) return i;
            return -1;
        }

        void EnsureBuilt()
        {
            int n = ScreenCount;
            if (physicalOf == null || physicalOf.Length != n || flipX?.Length != n || flipY?.Length != n)
                ResetIdentity();
        }
    }
}