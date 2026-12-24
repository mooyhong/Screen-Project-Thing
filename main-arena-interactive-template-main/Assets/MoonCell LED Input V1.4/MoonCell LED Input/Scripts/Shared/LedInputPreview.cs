using System.Collections.Generic;
using UnityEngine;
using TMPro;

namespace MoonCellLEDInput
{

    /// <summary>
    /// Debug visualiser for the floor. Drop on an empty GameObject next to a
    /// <see cref="LedInputSystem"/>, press Play, switch the Game view to that
    /// component's display, and step on the floor: every pressed sensor lights
    /// yellow, and every sensor muted by stuck-sensor blocking lights red.
    ///
    /// Draws only — it owns no socket and decodes nothing. Port, image offset,
    /// grid size, screen map and orientation all live on
    /// <see cref="LedInputSystem"/>, so the picture always matches what game code
    /// receives, and the two can safely run in the same scene.
    ///
    /// The floor sends no release packet, so a cell stays lit until it has been
    /// silent for <see cref="cellHoldTime"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public class LedInputPreview : MonoBehaviour
    {
        [Header("Input")]
        [Tooltip("Leave empty to find the LedInputSystem in the scene on Awake.")]
        [SerializeField] LedInputSystem ledInput;

        [Tooltip("Seconds a cell stays lit after its last report. The floor repeats every " +
                 "held sensor and never says it stopped, so a cell is 'released' only by " +
                 "falling silent. 0.35 matches the stream gap used elsewhere in this package.")]
        [SerializeField, Min(0f)] float cellHoldTime = 0.35f;

        [Header("Checker pattern")]
        [Tooltip("Checker block width (sensor cols per screen), for reading position at a glance.")]
        [SerializeField, Min(1)] int checkerX = 4;
        [Tooltip("Checker block height (sensor rows per screen).")]
        [SerializeField, Min(1)] int checkerY = 16;

        [Header("UI")]
        [Range(0f, 0.4f)][SerializeField] float paddingFraction = 0.04f;
        [Range(0.5f, 1f)][SerializeField] float cellFill = 0.92f;

        [Header("Logging")]
        [Tooltip("Log every cell as it lights up (noisy).")]
        [SerializeField] bool logCells = false;

        [Header("References (optional)")]
        [SerializeField] TMP_Text infoLabel;

        readonly Dictionary<Vector2Int, float> _lastSeen = new Dictionary<Vector2Int, float>();
        readonly List<Vector2Int> _active = new List<Vector2Int>();
        readonly List<Vector2Int> _blocked = new List<Vector2Int>();
        readonly List<Vector2Int> _expired = new List<Vector2Int>();
        LedFloorGridView _view;
        string _info = "waiting for presses…";

        void Awake()
        {
            if (ledInput == null) ledInput = FindAnyObjectByType<LedInputSystem>();

            if (ledInput == null)
            {
                Debug.LogError($"[LedProbe] '{name}' found no LedInputSystem — assign the " +
                               "Led Input field.", this);
                enabled = false;
            }
        }

        void OnEnable()
        {
            if (ledInput != null) ledInput.OnRawSensorPress.AddListener(HandleSensorPress);
        }

        void OnDisable()
        {
            // Also runs on a component that disabled itself in Awake, hence the guard.
            if (ledInput != null) ledInput.OnRawSensorPress.RemoveListener(HandleSensorPress);
        }

        void Start()
        {
            if (ledInput == null) return;

            for (int i = 1; i < Display.displays.Length; i++) Display.displays[i].Activate();

            _view = new LedFloorGridView(ledInput.GridCols, ledInput.GridRows, checkerX, checkerY,
                                         ledInput.TargetDisplay, paddingFraction, cellFill);

            _info = $"ready — {ledInput.GridCols}x{ledInput.GridRows}";
        }

        void OnDestroy() => _view?.Dispose();

        void Update()
        {
            if (_view == null) return;

            ExpireStaleCells();
            Redraw();

            if (_view.NeedsRelayout) _view.Relayout();

            if (infoLabel != null) infoLabel.text = _info;
        }

        /// <summary>Remembers a reported cell; <see cref="ExpireStaleCells"/> forgets it later.</summary>
        void HandleSensorPress(int col, int row)
        {
            var cell = new Vector2Int(col, row);

            if (logCells && !_lastSeen.ContainsKey(cell)) Debug.Log($"[LedProbe] (c{col},r{row})");

            _lastSeen[cell] = Time.unscaledTime;
        }

        /// <summary>Drops cells that have gone quiet — the stream's only "release".</summary>
        void ExpireStaleCells()
        {
            _expired.Clear();
            float now = Time.unscaledTime;

            foreach (var pair in _lastSeen)
                if (now - pair.Value > cellHoldTime)
                    _expired.Add(pair.Key);

            foreach (var cell in _expired) _lastSeen.Remove(cell);
        }

        void Redraw()
        {
            _active.Clear();
            foreach (var pair in _lastSeen) _active.Add(pair.Key);

            _blocked.Clear();
            foreach (var cell in ledInput.BlockedSensors) _blocked.Add(cell);

            _view.SetCells(_active, _blocked);

            _info = _active.Count == 0 && _blocked.Count == 0
                ? "no touch"
                : $"{_active.Count} touch(es)" +
                  (_blocked.Count > 0 ? $"   {_blocked.Count} muted" : string.Empty);
        }
    }
}
