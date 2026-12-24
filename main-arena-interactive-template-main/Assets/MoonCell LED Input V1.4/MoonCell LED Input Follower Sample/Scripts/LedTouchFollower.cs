using System.Collections.Generic;
using UnityEngine;

namespace MoonCellLEDInput
{

    /// <summary>
    /// Moves a UI element to where the floor is being touched. Drop it on the Image
    /// (or any RectTransform under a Canvas) and it follows the touch — a ship, a
    /// cursor, a spotlight. Two ways to steady it, picked by <see cref="averagePosition"/>:
    ///
    /// <b>Dead-zone (default).</b> A real touch covers several sensors, but the controller
    /// reports only so many per packet, so a different subset of that same contact arrives
    /// each frame. Following whichever sensor came this frame makes the element shake in
    /// place — the jitter. A <see cref="deadzoneTiles"/> dead-zone sits around where the
    /// element already is: new input inside it is ignored as the same contact reshuffling,
    /// and only input beyond it — a genuine move — pulls the element across.
    ///
    /// <b>Average.</b> The element rests at the average of every sensor active in the last
    /// <see cref="averageWindow"/> seconds — each distinct cell counted once, no matter how
    /// often it repeats. (Averaging raw reports instead would let the mean drift, because how
    /// many of a sensor's ~6 Hz repeats fall inside the window flickers between one and two.)
    /// Because the floor spreads its reports across frames, the window — not a single frame —
    /// is what gathers them, so a steady set of lit cells yields a steady centre that several
    /// contacts settle the element at and hold. The dead-zone is not used in this mode.
    ///
    /// A <see cref="SetColumnBand"/> filter lets a manager hand each of several followers
    /// its own vertical strip of the floor, so many elements can share one floor split by
    /// screen X. Left unset, a follower listens to the whole width.
    ///
    /// Distances are in floor cells, not pixels — that is the grid the sensors and the
    /// jitter live on, and it stays the same size whatever display it maps to.
    ///
    /// The floor sends no release packet, so there is nothing to return to: when the touch
    /// lifts, the element simply stays where it last was.
    ///
    /// The Canvas must render on the same display as the input system's Target Display,
    /// or the pixels the two talk about are not the same pixels.
    /// </summary>
    [DisallowMultipleComponent]
    public class LedTouchFollower : MonoBehaviour
    {
        [Header("Input")]
        [Tooltip("Leave empty to find the LedInputSystem in the scene on Awake.")]
        [SerializeField] LedInputSystem ledInput;

        [Header("Target")]
        [Tooltip("The UI element to move. Leave empty to move this GameObject's own " +
                 "RectTransform. It must have a RectTransform parent — that parent is " +
                 "the plane the screen position is projected onto.")]
        [SerializeField] RectTransform target;

        [Header("Steadying")]
        [Tooltip("Off: dead-zone mode. Move only when input lands beyond Deadzone Tiles of " +
                 "the current cell.\n\nOn: average mode. Sit at the average of every touch " +
                 "in the last Average Window seconds, ignoring the dead-zone — several " +
                 "touches, even reported on different frames, pull the element to their " +
                 "shared centre and hold it there.")]
        [SerializeField] bool averagePosition = false;

        [Tooltip("DEAD-ZONE MODE. Ignore new input within this many tiles of where the " +
                 "element sits — the jitter fix. The floor reports a different subset of a " +
                 "touch's sensors each frame, so without a dead-zone the element chases " +
                 "whichever arrived and shakes.\n\nSet it to just cover one contact's " +
                 "spread: too low and it still jitters, too high and small real moves are " +
                 "ignored. Counted per axis (2 = a 5×5 tolerance). 0 = follow every sensor.")]
        [SerializeField, Min(0)] int deadzoneTiles = 2;

        [Tooltip("AVERAGE MODE. Seconds a cell stays in the averaged set after its last " +
                 "report. Must exceed the floor's repeat interval (~0.167 s at 6 Hz), or a " +
                 "sensor drops out of the set between its own repeats and the centre jumps. " +
                 "0.2 leaves headroom; raise it if the element still shifts.")]
        [SerializeField, Min(0f)] float averageWindow = 0.2f;

        [Header("Follow")]
        [Tooltip("Follow horizontally. Turn off to pin the element to its current X.")]
        [SerializeField] bool followX = true;

        [Tooltip("Follow vertically. Turn off for a ship that only slides left and right.")]
        [SerializeField] bool followY = true;

        [Tooltip("How fast the element lerps to a new position, in 1/seconds — higher is " +
                 "snappier, 0 snaps instantly. Frame-rate independent, so it eases the same " +
                 "on any machine.")]
        [SerializeField, Min(0f)] float lerpSpeed = 15f;

        // Average mode: the last time each distinct cell reported. Averaging the live keys —
        // one vote per cell, not per repeat — keeps the mean fixed while the same sensors fire.
        readonly Dictionary<Vector2Int, float> _lastSeen = new Dictionary<Vector2Int, float>();
        readonly List<Vector2Int> _expired = new List<Vector2Int>(); // scratch, no per-frame alloc

        Canvas _canvas;
        RectTransform _plane;
        int _bandMinCol;                 // input column filter, inclusive
        int _bandMaxCol = int.MaxValue;  // input column filter, exclusive
        Vector2 _committedCell;          // where the element is anchored, in floor cells (fractional under averaging)
        Vector2 _targetPosition;         // that cell in screen pixels
        Vector2 _shownPosition;          // lerped, what the element actually shows
        bool _hasPosition;

        /// <summary>The followed position in screen pixels, smoothing included. Meaningless until <see cref="HasPosition"/>.</summary>
        public Vector2 ScreenPosition => _shownPosition;

        /// <summary>The floor cell the element is anchored to (fractional when averaging).</summary>
        public Vector2 CommittedCell => _committedCell;

        /// <summary>True once the floor has been touched at least since the last reset.</summary>
        public bool HasPosition => _hasPosition;

        /// <summary>The element being moved.</summary>
        public RectTransform Target => target;

        /// <summary>Average recent touches (windowed) instead of holding on a dead-zone.</summary>
        public bool AveragePosition
        {
            get => averagePosition;
            set => averagePosition = value;
        }

        /// <summary>
        /// Restricts which reports this follower listens to by floor column, so several
        /// followers can split one floor by screen X. Half-open [min, max). Reset to the
        /// full width with min 0 and max &gt;= grid columns.
        /// </summary>
        public void SetColumnBand(int minColumnInclusive, int maxColumnExclusive)
        {
            _bandMinCol = minColumnInclusive;
            _bandMaxCol = maxColumnExclusive;
        }

        /// <summary>
        /// Places the element on a cell right now, as if freshly touched there — for a
        /// manager to seat a spawned element at its starting spot before any real input.
        /// </summary>
        public void Warp(int col, int row)
        {
            _lastSeen.Clear();
            Commit(new Vector2(col, row), snap: true);
            if (_plane != null) MoveTarget(_shownPosition);
        }

        /// <summary>
        /// Forgets the current position, leaving the element where it stands until the
        /// floor is touched again. Use it between rounds so the last touch doesn't carry
        /// over into the next.
        /// </summary>
        public void ResetFollow()
        {
            _lastSeen.Clear();
            _hasPosition = false;
        }

        void Awake()
        {
            if (ledInput == null) ledInput = FindAnyObjectByType<LedInputSystem>();
            if (target == null) target = transform as RectTransform;

            if (ledInput == null)
            {
                Fail("found no LedInputSystem — assign the Led Input field.");
                return;
            }

            if (target == null)
            {
                Fail("has no RectTransform to move — put it on a UI object or assign Target.");
                return;
            }

            // The parent rect is the plane a screen point is projected onto, so writing
            // world position keeps this correct for every canvas render mode.
            _plane = target.parent as RectTransform;
            _canvas = target.GetComponentInParent<Canvas>();

            if (_plane == null || _canvas == null)
                Fail($"'{target.name}' must be a child of a RectTransform under a Canvas.");
        }

        void OnEnable()
        {
            if (ledInput != null) ledInput.OnRawSensorPress.AddListener(HandleCellPress);
        }

        void OnDisable()
        {
            // Also runs on a component that disabled itself in Awake, hence the guard.
            if (ledInput != null) ledInput.OnRawSensorPress.RemoveListener(HandleCellPress);
            _lastSeen.Clear();
        }

        void Start() => WarnOnDisplayMismatch();

        void Update()
        {
            if (_plane == null) return; // Awake failed and something re-enabled us

            if (averagePosition) AimAtWindowAverage();

            if (!_hasPosition) return; // nothing touched yet — leave the element alone

            if (lerpSpeed > 0f)
            {
                // Exponential catch-up: t is derived from dt so the ease is identical at
                // any frame rate, which a Lerp with a constant t would not be.
                float t = 1f - Mathf.Exp(-lerpSpeed * Time.unscaledDeltaTime);
                _shownPosition = Vector2.Lerp(_shownPosition, _targetPosition, t);
            }
            else
            {
                _shownPosition = _targetPosition;
            }

            MoveTarget(_shownPosition);
        }

        /// <summary>
        /// Dead-zone mode processes each report as it arrives; average mode just banks it
        /// for <see cref="AimAtWindowAverage"/> to fold in over the window.
        /// </summary>
        void HandleCellPress(int col, int row)
        {
            if (col < _bandMinCol || col >= _bandMaxCol) return; // another column's input

            if (averagePosition)
            {
                // Same cell reporting again just refreshes its timestamp — counted once,
                // however many repeats the floor sends.
                _lastSeen[new Vector2Int(col, row)] = Time.unscaledTime;
                return;
            }

            // Dead-zone: hold while the same contact reshuffles inside the zone; a report
            // beyond it is a real move.
            var cell = new Vector2Int(col, row);
            if (_hasPosition && WithinDeadzone(cell)) return;
            Commit(new Vector2(col, row), snap: !_hasPosition);
        }

        /// <summary>Aims the lerp at the average of the distinct cells still inside the window.</summary>
        void AimAtWindowAverage()
        {
            float cutoff = Time.unscaledTime - averageWindow;

            _expired.Clear();
            foreach (KeyValuePair<Vector2Int, float> seen in _lastSeen)
                if (seen.Value < cutoff) _expired.Add(seen.Key);
            foreach (Vector2Int cell in _expired) _lastSeen.Remove(cell);

            if (_lastSeen.Count == 0) return; // nothing active — hold the last position

            Vector2 sum = Vector2.zero;
            foreach (Vector2Int cell in _lastSeen.Keys) sum += cell;
            Commit(sum / _lastSeen.Count, snap: !_hasPosition);
        }

        /// <summary>Anchors the element on a cell and aims the lerp there.</summary>
        void Commit(Vector2 cell, bool snap)
        {
            _committedCell = cell;
            _targetPosition = ledInput.CellToScreen(cell.x, cell.y);

            if (snap)
            {
                // First touch (or a warp): be there, don't lerp in from the old spot.
                _shownPosition = _targetPosition;
                _hasPosition = true;
            }
        }

        /// <summary>
        /// Square dead-zone: "2 tiles away" means the same straight and diagonal, so a
        /// contact's spread is covered evenly in every direction.
        /// </summary>
        bool WithinDeadzone(Vector2Int cell) =>
            Mathf.Abs(cell.x - _committedCell.x) <= deadzoneTiles &&
            Mathf.Abs(cell.y - _committedCell.y) <= deadzoneTiles;

        void MoveTarget(Vector2 screenPosition)
        {
            Camera cam = _canvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? null                  // overlay canvases take a null camera by contract
                : _canvas.worldCamera;

            Vector2 point = ConstrainAxes(screenPosition, cam);

            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(_plane, point, cam,
                                                                       out Vector3 world))
                target.position = world;
        }

        /// <summary>Replaces the un-followed axes with where the element already is.</summary>
        Vector2 ConstrainAxes(Vector2 screenPosition, Camera cam)
        {
            if (followX && followY) return screenPosition;

            // Round-tripping through screen space keeps the lock exact under any canvas
            // rotation or scale, which reading world x/y back would not.
            Vector2 current = RectTransformUtility.WorldToScreenPoint(cam, target.position);
            if (!followX) screenPosition.x = current.x;
            if (!followY) screenPosition.y = current.y;
            return screenPosition;
        }

        /// <summary>Pixels only agree when the canvas and the floor mean the same display.</summary>
        void WarnOnDisplayMismatch()
        {
            if (_canvas == null) return;

            int canvasDisplay = _canvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? _canvas.rootCanvas.targetDisplay
                : _canvas.worldCamera != null ? _canvas.worldCamera.targetDisplay : -1;

            if (canvasDisplay >= 0 && canvasDisplay != ledInput.TargetDisplay)
                Debug.LogWarning($"[LedFollower] '{name}' draws on display {canvasDisplay + 1} but " +
                                 $"LedInputSystem maps to display {ledInput.TargetDisplay + 1} — the " +
                                 "element will follow the wrong pixels. Match the two.", this);
        }

        void Fail(string message)
        {
            Debug.LogError($"[LedFollower] '{name}' {message}", this);
            enabled = false;
        }
    }
}
