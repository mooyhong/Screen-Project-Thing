using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace MoonCellLEDInput
{

    /// <summary>
    /// Drives a <see cref="LedInputSystem"/> from the mouse, so the floor can be tested
    /// at a desk — no controller, no socket. While the chosen mouse button is held, the
    /// cell under the cursor is fired as a sensor press at the floor's repeat rate, and
    /// every consumer (<see cref="LedTouchFollower"/>, <see cref="LedSensorProbe"/>, game
    /// code) reacts the same as it does to the real floor.
    ///
    /// It invokes the very events the device fires, so nothing downstream has to know it
    /// exists — point your consumers at the same <see cref="LedInputSystem"/> as always.
    /// Leave that LedInputSystem <b>disabled</b> to skip the UDP socket entirely and run
    /// on the mouse alone; leave it enabled and simulated presses simply add on top of
    /// whatever the real floor is sending.
    ///
    /// A real touch lights up a spread of sensors that the controller reports a shifting
    /// subset of each frame; <see cref="contactRadius"/> reproduces the spread so the
    /// dead-zone in the follower has something to smooth.
    ///
    /// The cursor is read against the input system's Target Display, so keep the Game
    /// view on that display or the cell will be off.
    /// </summary>
    [DisallowMultipleComponent]
    public class LedInputSimulator : MonoBehaviour
    {
        /// <summary>Which mouse button stands in for a touch.</summary>
        public enum MouseButton { Left, Right, Middle }

        [Header("Input")]
        [Tooltip("Leave empty to find the LedInputSystem in the scene on Awake. Its events " +
                 "are what this drives, and its grid is what the cursor is mapped through.")]
        [SerializeField] LedInputSystem ledInput;

        [Header("Mouse")]
        [Tooltip("Mouse button that stands in for a touch on the floor.")]
        [SerializeField] MouseButton button = MouseButton.Left;

        [Tooltip("On: fire continuously while the button is held — a touch dragged across " +
                 "the floor. Off: one press per click.")]
        [SerializeField] bool holdToPress = true;

        [Header("Fidelity")]
        [Tooltip("Presses per second while held, matching the floor's repeat of a blocked " +
                 "sensor (~6 Hz). This is the honest rate to test at: cranking it up hides " +
                 "the per-frame reshuffle the real floor would show. Ignored when Hold To " +
                 "Press is off.")]
        [SerializeField, Min(1f)] float repeatHz = 6f;

        [Tooltip("Cells around the cursor to fire together, standing in for the spread of " +
                 "one contact. 0 = a single cell; 1 = a 3×3 block; 2 = 5×5. The spread is " +
                 "what makes adjacent sensors report at once — the jitter the follower's " +
                 "dead-zone swallows — so 1 exercises that path, while 0 is a clean pointer.")]
        [SerializeField, Min(0)] int contactRadius = 1;

        [Header("Logging")]
        [Tooltip("Log the centre cell on each emitted press (noisy while held).")]
        [SerializeField] bool logPresses = false;

        float _lastEmit = float.NegativeInfinity;

        void Awake()
        {
            if (ledInput == null) ledInput = FindAnyObjectByType<LedInputSystem>();

            if (ledInput == null)
            {
                Debug.LogError($"[LedSim] '{name}' found no LedInputSystem — assign the " +
                               "Led Input field.", this);
                enabled = false;
            }
        }

        void Update()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return; // no mouse this frame (e.g. touch-only device)

            if (!IsPressing(mouse)) return;

            if (holdToPress)
            {
                // Throttle a held button down to the floor's repeat rate; a click already
                // fires once, so it skips the gate.
                if (Time.unscaledTime - _lastEmit < 1f / repeatHz) return;
                _lastEmit = Time.unscaledTime;
            }

            EmitAround(mouse.position.ReadValue());
        }

        bool IsPressing(Mouse mouse)
        {
            ButtonControl control = button switch
            {
                MouseButton.Right => mouse.rightButton,
                MouseButton.Middle => mouse.middleButton,
                _ => mouse.leftButton,
            };
            return holdToPress ? control.isPressed : control.wasPressedThisFrame;
        }

        /// <summary>Fires the cursor's cell and its surrounding contact spread as presses.</summary>
        void EmitAround(Vector2 cursor)
        {
            Vector2Int centre = ledInput.ScreenToCell(cursor);
            if (centre.x < 0) return; // cursor is off the floor

            for (int dy = -contactRadius; dy <= contactRadius; dy++)
                for (int dx = -contactRadius; dx <= contactRadius; dx++)
                {
                    int col = centre.x + dx, row = centre.y + dy;
                    if (col < 0 || col >= ledInput.GridCols || row < 0 || row >= ledInput.GridRows)
                        continue; // spread hanging off the edge
                    Emit(col, row);
                }

            if (logPresses) Debug.Log($"[LedSim] press at (c{centre.x},r{centre.y})", this);
        }

        /// <summary>Raises both device events for one cell, mirroring what the floor sends.</summary>
        void Emit(int col, int row)
        {
            ledInput.OnRawSensorPress.Invoke(col, row);
            Vector2 s = ledInput.CellToScreen(col, row);
            ledInput.OnScreenSensorPress.Invoke(s.x, s.y);
        }
    }
}
