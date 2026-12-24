using System;
using MoonCellLEDInput;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LedVenue
{
    /// <summary>
    /// The steps on the LED floor, from its own sensors (<see cref="LedInputSystem"/>) and, for testing, from the
    /// left mouse button held on the floor picture. Games listen to <see cref="Stepped"/>.
    /// </summary>
    [RequireComponent(typeof(LedInputSystem), typeof(FloorStage), typeof(VenueHotkeys))]
    public sealed class FloorInput : MonoBehaviour
    {
        const float DefaultCellDebounce = .08f;

        [Tooltip("Hold the left mouse button on the floor picture to step there.")]
        [SerializeField] bool mouseSteps = true;
        [Tooltip("Shortest time in seconds between two steps of the same cell (the floor repeats a held cell about 6 times a second).")]
        [SerializeField, Min(0f)] float cellDebounce = DefaultCellDebounce;

        LedInputSystem sensors;
        FloorStage stage;
        VenueHotkeys hotkeys;
        float[,] lastPressAt = new float[0, 0];

        /// <summary>Someone pressed the floor. Repeats while the foot stays down.</summary>
        public event Action<FloorStep> Stepped;

        void Awake()
        {
            sensors = GetComponent<LedInputSystem>();
            stage = GetComponent<FloorStage>();
            hotkeys = GetComponent<VenueHotkeys>();
        }

        void OnEnable() => sensors.OnRawSensorPress.AddListener(Press);
        void OnDisable() => sensors.OnRawSensorPress.RemoveListener(Press);

        void Update()
        {
            if (mouseSteps && !hotkeys.Blocked) StepWithMouse();
        }

        /// <summary>Presses one cell, exactly as the LED floor does. For tests and other floor inputs.</summary>
        public void Press(int column, int row)
        {
            var cell = new Vector2Int(column, row);
            if (!stage.Contains(cell) || !PassesDebounce(cell)) return;
            Vector2 uv = stage.CellToUv(cell);
            Stepped?.Invoke(new FloorStep(cell, uv, stage.UvToWorld(uv)));
        }

        bool PassesDebounce(Vector2Int cell)
        {
            Vector2Int grid = stage.Grid;
            if (lastPressAt.GetLength(0) != grid.x || lastPressAt.GetLength(1) != grid.y)
            {
                lastPressAt = new float[grid.x, grid.y];
                for (int x = 0; x < grid.x; x++)
                    for (int y = 0; y < grid.y; y++) lastPressAt[x, y] = float.NegativeInfinity;
            }
            float now = Time.time;
            if (now - lastPressAt[cell.x, cell.y] < cellDebounce) return false;
            lastPressAt[cell.x, cell.y] = now;
            return true;
        }

        void StepWithMouse()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.isPressed) return;

            Camera floorCamera = stage.FloorCamera;
            Vector2 cursor = mouse.position.ReadValue();
            // In a build the cursor may be on another monitor; a Game view already gives its own display's position.
            if (!Application.isEditor)
            {
                Vector3 onDisplay = Display.RelativeMouseAt(cursor);
                if (onDisplay != Vector3.zero)
                {
                    if ((int)onDisplay.z != floorCamera.targetDisplay) return;
                    cursor = onDisplay;
                }
                else if (floorCamera.targetDisplay != 0) return;
            }
            if (!floorCamera.pixelRect.Contains(cursor)) return;

            Ray ray = floorCamera.ScreenPointToRay(cursor);
            if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float distance)) return;
            Vector2Int cell = stage.WorldToCell(ray.GetPoint(distance));
            Press(cell.x, cell.y);
        }
    }
}
