using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MoonCellLEDInput
{

    /// <summary>
    /// Builds and maintains the Screen Space – Overlay grid of UI <see cref="Image"/>
    /// cells. Cells stretch to fill the whole display and re-lay-out whenever the
    /// resolution changes. Knows nothing about UDP or packet decoding.
    /// </summary>
    public sealed class LedFloorGridView : IDisposable
    {
        static readonly Color ActiveColor = new Color(1f, 0.85f, 0.1f);
        static readonly Color BlockedColor = new Color(0.85f, 0.15f, 0.15f);

        readonly RectTransform _canvasRect;
        readonly RectTransform _gridRect;
        readonly RectTransform[,] _cells;
        readonly Image[,] _cellImages;
        readonly Color[,] _baseColors;
        readonly int _cols;
        readonly int _rows;
        readonly float _paddingFraction;
        readonly float _cellFill;
        readonly List<Vector2Int> _active = new List<Vector2Int>();

        Vector2 _lastCanvasSize = new Vector2(-1f, -1f);
        Vector2 _cell;      // per-cell width/height (fills the display, not square)
        Vector2 _gridSize;

        /// <summary>True when the display resolution changed since the last relayout.</summary>
        public bool NeedsRelayout => _canvasRect != null && _canvasRect.rect.size != _lastCanvasSize;

        /// <summary>
        /// Creates the canvas hierarchy and one cell per floor sensor.
        /// </summary>
        /// <param name="cols">Assembled floor width in sensor cells.</param>
        /// <param name="rows">Assembled floor height in sensor cells.</param>
        /// <param name="sensorColumns">Sensor columns per screen — drives the checker pattern.</param>
        /// <param name="sensorRows">Sensor rows per screen — drives the checker pattern.</param>
        /// <param name="targetDisplay">Display index: 0 = Display 1, 1 = Display 2, …</param>
        /// <param name="paddingFraction">Border kept around the grid, as a fraction of the short axis.</param>
        /// <param name="cellFill">Cell size vs its slot (0..1); leaves gaps between tiles.</param>
        public LedFloorGridView(int cols, int rows, int sensorColumns, int sensorRows,
                                int targetDisplay, float paddingFraction, float cellFill)
        {
            _cols = cols;
            _rows = rows;
            _paddingFraction = paddingFraction;
            _cellFill = cellFill;

            var canvasGo = new GameObject("FloorCanvas",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.targetDisplay = targetDisplay;
            canvasGo.GetComponent<CanvasScaler>().uiScaleMode =
                CanvasScaler.ScaleMode.ConstantPixelSize; // canvas px == display px
            _canvasRect = canvasGo.GetComponent<RectTransform>();

            var bg = NewImage("Background", _canvasRect, new Color(0.05f, 0.05f, 0.07f));
            StretchFull(bg.rectTransform);

            var gridGo = new GameObject("FloorGrid", typeof(RectTransform));
            _gridRect = gridGo.GetComponent<RectTransform>();
            _gridRect.SetParent(_canvasRect, false);
            Center(_gridRect);

            _cells = new RectTransform[cols, rows];
            _cellImages = new Image[cols, rows];
            _baseColors = new Color[cols, rows];
            for (int gx = 0; gx < cols; gx++)
                for (int gy = 0; gy < rows; gy++)
                {
                    bool alt = ((gx / sensorColumns) + (gy / sensorRows)) % 2 == 0;
                    var color = alt ? new Color(0.13f, 0.13f, 0.16f)
                                    : new Color(0.18f, 0.18f, 0.22f);
                    var cell = NewImage($"cell_{gx}_{gy}", _gridRect, color);
                    Center(cell.rectTransform);
                    _cells[gx, gy] = cell.rectTransform;
                    _cellImages[gx, gy] = cell;
                    _baseColors[gx, gy] = color;
                }

            Relayout();
        }

        /// <summary>Refits the grid to the current display resolution.</summary>
        public void Relayout()
        {
            if (_canvasRect == null) return;

            Vector2 canvas = _canvasRect.rect.size;
            _lastCanvasSize = canvas;

            float pad = Mathf.Min(canvas.x, canvas.y) * _paddingFraction;
            _gridSize = new Vector2(Mathf.Max(1f, canvas.x - 2f * pad),
                                    Mathf.Max(1f, canvas.y - 2f * pad));

            // Cells stretch to fill the whole padded area (non-square allowed).
            _cell = new Vector2(_gridSize.x / _cols, _gridSize.y / _rows);

            var cellDelta = _cell * _cellFill;
            for (int gx = 0; gx < _cols; gx++)
                for (int gy = 0; gy < _rows; gy++)
                {
                    var rt = _cells[gx, gy];
                    rt.sizeDelta = cellDelta;
                    rt.anchoredPosition = CellPosition(gx, gy);
                }
        }

        /// <summary>
        /// Lights pressed cells yellow and muted ones red, clearing everything lit by
        /// the previous call. Out-of-range cells are ignored. A cell in both lists is
        /// drawn as muted, since that is the state worth seeing.
        /// </summary>
        /// <param name="active">Cells reporting a press right now.</param>
        /// <param name="blocked">Cells muted by stuck-sensor blocking. May be null.</param>
        public void SetCells(IReadOnlyList<Vector2Int> active, IReadOnlyList<Vector2Int> blocked = null)
        {
            foreach (var c in _active)
                if (InRange(c)) _cellImages[c.x, c.y].color = _baseColors[c.x, c.y];

            _active.Clear();

            Paint(active, ActiveColor);
            Paint(blocked, BlockedColor); // last, so muted wins over a stale press
        }

        void Paint(IReadOnlyList<Vector2Int> cells, Color color)
        {
            if (cells == null) return;

            foreach (var c in cells)
                if (InRange(c))
                {
                    _cellImages[c.x, c.y].color = color;
                    _active.Add(c);
                }
        }

        /// <summary>True when a cell is inside the grid.</summary>
        public bool InRange(Vector2Int c) => c.x >= 0 && c.x < _cols && c.y >= 0 && c.y < _rows;

        /// <summary>Destroys the canvas hierarchy this view created.</summary>
        public void Dispose()
        {
            if (_canvasRect == null) return;
            var go = _canvasRect.gameObject;
            if (Application.isPlaying) UnityEngine.Object.Destroy(go); else UnityEngine.Object.DestroyImmediate(go);
        }

        /// <summary>Anchored position of a floor cell, with gy = 0 at the top.</summary>
        Vector2 CellPosition(int gx, int gy) => new Vector2(
            -_gridSize.x * 0.5f + (gx + 0.5f) * _cell.x,
             _gridSize.y * 0.5f - (gy + 0.5f) * _cell.y);

        static Image NewImage(string name, RectTransform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static void Center(RectTransform rt) =>
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);

        static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}