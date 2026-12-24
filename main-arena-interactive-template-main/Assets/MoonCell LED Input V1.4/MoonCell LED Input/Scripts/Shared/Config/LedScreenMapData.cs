using UnityEngine;

namespace MoonCellLEDInput
{
    /// <summary>
    /// JSON-serializable snapshot of a <see cref="LedScreenMap"/> layout, so a screen
    /// remap authored visually in the editor can be exported into LedInputConfig.json
    /// and reloaded on site without opening Unity.
    ///
    /// The arrays mirror <see cref="LedScreenMap"/>'s own storage one-for-one: one entry
    /// per controller-reported screen, indexed in reading order
    /// (<c>index = sy * screenCols + sx</c>). They are meant to be produced by the editor
    /// exporter rather than hand-written — 110 screens is a lot to type by hand. Convert
    /// to and from a live map with <see cref="LedScreenMap.ToData"/>,
    /// <see cref="LedScreenMap.ApplyData"/>, and <see cref="LedScreenMap.CreateFromData"/>.
    /// </summary>
    [System.Serializable]
    public class LedScreenMapData
    {
        [Tooltip("Apply this map at runtime. False = identity: every screen stays where the controller reports it.")]
        public bool enabled = false;

        [Tooltip("Floor size in screens, as the controller reports it.")]
        public int screenCols = 22;
        public int screenRows = 5;

        [Tooltip("Sensors per screen.")]
        public int sensorCols = 4;
        public int sensorRows = 16;

        [Tooltip("physicalOf[i] = where controller screen i actually sits. i = sy * screenCols + sx.")]
        public Vector2Int[] physicalOf = new Vector2Int[0];

        [Tooltip("flipX[i] = screen i's sensor columns are mirrored in the real world.")]
        public bool[] flipX = new bool[0];

        [Tooltip("flipY[i] = screen i's sensor rows are mirrored in the real world.")]
        public bool[] flipY = new bool[0];

        /// <summary>Total screens the arrays should hold: <see cref="screenCols"/> × <see cref="screenRows"/>.</summary>
        public int ScreenCount => screenCols * screenRows;

        /// <summary>
        /// True when every array is present and sized to <see cref="ScreenCount"/> — the
        /// shape <see cref="LedScreenMap.ApplyData"/> needs before it will trust the data.
        /// </summary>
        public bool HasValidShape()
        {
            int n = ScreenCount;
            return n > 0
                && physicalOf != null && physicalOf.Length == n
                && flipX != null && flipX.Length == n
                && flipY != null && flipY.Length == n;
        }
    }
}
