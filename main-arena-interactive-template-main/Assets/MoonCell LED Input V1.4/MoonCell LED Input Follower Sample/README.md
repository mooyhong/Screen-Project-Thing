# MoonCell LED Input — Follower Sample

A drop-in sample for the [MoonCell LED Input](../MoonCell%20LED%20Input/README.md)
package: move a UI element to where the floor is touched, and split one floor across
many of them.

## Contents

| Item | Role |
|---|---|
| `Scripts/LedTouchFollower.cs` | Moves a UI Image to the touch, steadied so the per-frame sensor reshuffle doesn't jitter it. |
| `Scripts/LedColumnGameManager.cs` | Splits the floor into vertical columns, one white dot each; **Space** adds a column. |
| `Prefabs/Touch Follower.prefab` | A white-dot Image with `LedTouchFollower` on it — the dot the manager spawns. |
| `Scenes/FollowerSample.unity` | A ready scene wiring the above to a `LedInputSystem`. |

Needs a `LedInputSystem` in the scene (from the core package) — the follower finds
it automatically on Awake.

---

## Following the touch with a UI element

A real touch covers several sensor cells, but the controller reports only so many
per packet, so a **different subset of the same contact arrives each frame**.
Anything that chases whichever sensor came this frame shakes between them in place
— the jitter. **Led Touch Follower** (`LedTouchFollower.cs`) is the ready-made
fix: drop it on the `Image` — a ship, a cursor, a spotlight — and a **dead-zone**
around its current cell swallows that reshuffling, so it only moves when the input
is genuinely somewhere else.

| Field | Default | What it does |
|---|---|---|
| `Average Position` | off | **Off = dead-zone mode**, below. **On = average mode**: sit at the average of the **distinct cells** active in the last `Average Window` seconds (each counted once, not per repeat), ignoring the dead-zone — several touches settle the element at their shared centre and hold it there. |
| `Deadzone Tiles` | `2` | *Dead-zone mode.* Ignore new input within this many tiles of the current cell, per axis (`2` = a 5×5 tolerance). **The jitter fix.** `0` = follow every sensor. |
| `Average Window` | `0.2` | *Average mode.* Seconds a cell stays in the averaged set after its last report. Must **exceed the floor's repeat interval** (~0.167 s at 6 Hz) or a sensor drops out between its own repeats and the centre jumps. |
| `Follow X / Y` | on | Axis locks — turn `Follow Y` off for a ship that only slides sideways. |
| `Lerp Speed` | `15` | How fast (1/sec) the element lerps to a new cell — higher is snappier, `0` snaps instantly. Frame-rate independent. |

The dead-zone is measured in **floor cells**, not pixels — that's the grid the
sensors and the jitter live on, and it stays the same size on any display.

The element must be a child of a RectTransform under a Canvas, and that Canvas
must render on the same **Target Display** as `LedInputSystem`.

> ⚠ **Sizing the dead-zone.** It has to cover the spread of one contact's
> sensors, or a sensor from the far edge of the same touch lands outside it and
> yanks the element — the jitter, just at arm's length. Too low and it still
> shakes; too high and small real movements are ignored. Start at `2` and raise
> it a tile at a time until it sits still, then stop.

Game code can read the followed point instead of the RectTransform:

```csharp
[SerializeField] LedTouchFollower follower;

void Update()
{
    if (!follower.HasPosition) return;
    float x = follower.ScreenPosition.x;   // screen pixels
    Vector2 cell = follower.CommittedCell; // or the anchored floor cell (fractional under averaging)
}
```

## Splitting one floor across many elements

`SetColumnBand(minCol, maxCol)` restricts a follower to a vertical strip of the
floor, so several followers can share the floor split by screen X — one dot per
lane. The demo `LedColumnGameManager` (`Scripts/` in this sample) does exactly
this: it spawns a dot per column from the **Touch Follower** prefab, and **Space**
adds a column and re-divides the floor evenly. `Warp(col, row)` seats an element on
a cell immediately, for placing a freshly spawned dot before any touch.

To try it: open `Scenes/FollowerSample.unity`, press Play, and tap **Space** to fan
the floor out into more columns.
