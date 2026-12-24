using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using MoonCellLEDInput;

/// <summary>
/// Splits the LED floor into equal vertical columns and gives each one a white dot
/// that follows the touches in its own strip. Press <b>Space</b> to add a column: the
/// floor re-divides evenly and another dot spawns, so one floor drives many independent
/// followers side by side.
///
/// Each dot is a <see cref="LedTouchFollower"/> spawned from <see cref="dotPrefab"/>. The
/// manager only owns the layout — how many columns there are, which screen-X band each
/// dot listens to, and where a fresh dot starts. The following, dead-zone and averaging
/// all live in the follower.
///
/// The dots parent under <see cref="dotParent"/>, which must be a RectTransform on a
/// Canvas rendering to the input system's Target Display.
/// </summary>
public class LedColumnGameManager : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Leave empty to find the LedInputSystem in the scene on Awake.")]
    [SerializeField] LedInputSystem ledInput;

    [Tooltip("White-dot prefab with a LedTouchFollower on it. One is spawned per column.")]
    [SerializeField] LedTouchFollower dotPrefab;

    [Tooltip("RectTransform the dots parent under — a child of the Canvas that renders to " +
             "the input system's Target Display.")]
    [SerializeField] RectTransform dotParent;

    [Header("Columns")]
    [Tooltip("Columns to start with before any Space press.")]
    [SerializeField, Min(1)] int startColumns = 1;

    [Tooltip("Upper limit on columns, so a band never shrinks below a cell. Also capped " +
             "by the floor's column count.")]
    [SerializeField, Min(1)] int maxColumns = 22;

    [Tooltip("Turn on Average Position on every spawned dot, so each centres on the spread " +
             "of touches in its column rather than snapping to one sensor.")]
    [SerializeField] bool averagePosition = true;

    [Tooltip("Log a line whenever the column count changes.")]
    [SerializeField] bool logColumns = true;

    readonly List<LedTouchFollower> _dots = new List<LedTouchFollower>();
    int _columns;

    /// <summary>How many columns — and active dots — there are right now.</summary>
    public int Columns => _columns;

    void Awake()
    {
        if (ledInput == null) ledInput = FindAnyObjectByType<LedInputSystem>();

        if (ledInput == null) { Fail("no LedInputSystem in the scene."); return; }
        if (dotPrefab == null) { Fail("no dot prefab assigned."); return; }
        if (dotParent == null) { Fail("no dot parent assigned."); return; }
    }

    void Start()
    {
        if (enabled) SetColumns(startColumns);
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
            SetColumns(_columns + 1);
    }

    /// <summary>Re-divides the floor into <paramref name="count"/> equal columns, one dot each.</summary>
    public void SetColumns(int count)
    {
        int cols = ledInput.GridCols;
        int rows = ledInput.GridRows;
        count = Mathf.Clamp(count, 1, Mathf.Min(maxColumns, cols));

        if (count == _columns && _dots.Count >= count) return; // nothing to redraw

        _columns = count;

        while (_dots.Count < count) _dots.Add(SpawnDot());

        for (int i = 0; i < _dots.Count; i++)
        {
            bool active = i < count;
            _dots[i].gameObject.SetActive(active);
            if (!active) continue;

            // Half-open cell bands, wall to wall: rounding the shared edge the same way for
            // both neighbours leaves no gap and no overlap between columns.
            int min = Mathf.RoundToInt((float)i / count * cols);
            int max = Mathf.RoundToInt((float)(i + 1) / count * cols);

            _dots[i].AveragePosition = averagePosition;
            _dots[i].SetColumnBand(min, max);
            _dots[i].Warp((min + max) / 2, rows / 2); // seat it at the column's centre
        }

        if (logColumns) Debug.Log($"[LedColumns] {count} column(s)", this);
    }

    LedTouchFollower SpawnDot()
    {
        LedTouchFollower dot = Instantiate(dotPrefab, dotParent);
        dot.name = $"Dot {_dots.Count + 1}";
        return dot;
    }

    void Fail(string reason)
    {
        Debug.LogError($"[LedColumns] '{name}' disabled — {reason}", this);
        enabled = false;
    }
}
