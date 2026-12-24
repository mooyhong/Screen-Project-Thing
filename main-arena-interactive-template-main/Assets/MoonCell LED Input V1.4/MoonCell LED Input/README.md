# MoonCell LED Input

Unity input system for the MoonCell interactive LED floor (STK3338-V sensors).
Turns floor steps into UnityEvents any class can subscribe to — no vendor SDK,
no middleware, one component.

```
Floor sensors → LED controller → UDP :<port> → UdpSampleReceiver → LedInputSystem → your game
```

---

## How it works

The LED controller streams UDP packets to its **transmission port** while
sensors are blocked. The port is a controller setting — `20001` on our floor,
but other units ship with `25000`, `25001` or whatever the installer chose, so
read it off the vendor config and match it in the **Port** field on the
component. The wire format was reverse-engineered from Wireshark captures and
verified against 15,578 labelled data points (100% match):

```
55 55 00 00 | len | card₁+7 | X X Ylo card₂+7 | X X Ylo card₃+7 | … | X X Ylo state | checksum
```

| Field | Meaning |
|---|---|
| `55 55` | Magic header |
| `len` | Payload bytes = 4 × touch count |
| `card` | **Image-space** card index. Header byte carries the 1st point's card; each record's 4th byte carries the **next** point's card |
| `X` (u16) | High byte = screen-row (0–4). Low byte = 16 + 32 × column-within-card (0–7) |
| `Ylo` | 8 + 16 × row-within-screen (0–15) |

Key facts the decode relies on:

- The floor is **22 × 5 screens** of **4 × 16 sensors** = **88 columns × 80 rows**.
- A receive card spans **two screens** (8 columns).
- ⚠ **Coordinates are in the controller's IMAGE space, offset included.** The
  Touch Configuration ▸ *Image offset* shifts every reported column by
  `offsetX / 32` and every row by `offsetY / 16` (a floor at desktop x=1920
  reports its leftmost column as image-column 60). Set **Image Offset X/Y** on
  the Unity component to the same values and the decode subtracts them, making
  the floor's top-left sensor always cell (0,0).
- `UdpSampleReceiver.Parse` walks the card chain and outputs ready-made floor
  cells: **col 0–87, row 0–79**, row 0 at the top.
- While a sensor stays blocked the controller **repeats it every ~10–170 ms**.
  There is **no release packet** — absence of repeats means the foot lifted.
- Multi-touch works: one packet can carry many points, and packets from
  different cards interleave on the same socket.

`LedInputSystem` drains every packet each frame and fires its events for every
reported point — a straight pass-through. Debounce or accumulate in game code,
where the design decisions live.

---

## Quick start

1. Create an empty GameObject, add **Led Input System**
   (`Scripts/Shared/LedInputSystem.cs`).
2. Defaults match our floor: port `20001`, grid `88 × 80`. Set **Port** to the
   controller's own transmission port — it varies per device (`25000`, `25001`
   … are common) and per install.
3. Set **Image Offset X / Y** to the controller's Touch Configuration ▸
   *Image offset* values (e.g. `0,0`, or `1920,0` when the LED extends right
   of a 1920-wide main monitor), and **Target Display** to the display the
   LED image renders on.
4. The PC must be on the controller's network and able to receive on that UDP
   port — see [Windows Firewall](#windows-firewall) below.
5. Close the vendor FloorLED program — it binds the same UDP port and steals
   the packets. Press Play, step on the floor.

To see what the floor is reporting, add **Led Sensor Probe** to the same scene —
it draws from `LedInputSystem`'s events and needs no configuration of its own.

> ⚠ `LedInputSystem` is the only component that opens a socket, and only one
> process can have the port: close the vendor **FloorLED** app before pressing
> Play, or one of them goes silently deaf.

---

## Windows Firewall

Nothing arrives until Windows lets the **inbound UDP** packets from the LED
floor reach the listening process. This bites twice — once for the Editor,
again for every built player — because the rule is per-executable.

> The port below is written as `<port>`: use the controller's actual
> transmission port. `20001` is what our floor uses; other units are set to
> `25000`, `25001`, or anything the installer picked. It must match the
> **Port** field on `LedInputSystem`.

**On first Play** Windows pops a *Windows Security Alert* for
`Unity.exe` / your build. Tick **Private networks** (and **Public** if the
floor's network is classified public — check `Settings ▸ Network & internet`)
and click **Allow access**. Dismissing it once writes a *block* rule that
silently kills all packets from then on.

If the prompt never appeared, was dismissed, or the build runs on a locked-down
machine, add the rules by hand in
`Windows Defender Firewall with Advanced Security ▸ Inbound Rules ▸ New Rule…`:

| Rule | Type | Setting |
|---|---|---|
| Port rule | **UDP**, specific local port `<port>` | the controller's transmission port, e.g. `20001` / `25000` / `25001` |
| Program rule | Path to `Unity.exe` (Editor) | e.g. `C:\Program Files\Unity\Hub\Editor\<version>\Editor\Unity.exe` |
| Program rule | Path to your built `.exe` | needed on the show machine |

Set each to **Allow the connection** and tick the profiles the floor's network
uses (Domain / **Private** / Public).

Same thing from an **admin** PowerShell:

```powershell
$port = 20001   # ← the controller's transmission port (25000, 25001, …)

New-NetFirewallRule -DisplayName "LED Floor UDP $port" -Direction Inbound `
    -Protocol UDP -LocalPort $port -Action Allow -Profile Any

New-NetFirewallRule -DisplayName "Unity Editor (LED Floor)" -Direction Inbound `
    -Program "C:\Program Files\Unity\Hub\Editor\6000.0.30f1\Editor\Unity.exe" `
    -Action Allow -Profile Any
```

Then check for a leftover **block** rule from a dismissed prompt — a block
always wins over an allow:

```powershell
Get-NetFirewallRule -Direction Inbound -Action Block |
    Where-Object DisplayName -like "*Unity*"
```

Third-party security suites (ESET, Kaspersky, Norton, corporate EDR) keep their
own firewall on top of Windows'. If packets still don't arrive after the rules
above, allow the port/app there too, or test with the suite paused.

---

## Using it from other classes

All scripts live in the **`MoonCellLEDInput`** namespace (so they can't clash
with any other LED/floor input package). Add `using MoonCellLEDInput;` wherever
you reference the types.

### Events

| Event | Signature | Payload |
|---|---|---|
| `OnRawSensorPress` | `(int col, int row)` | 0-based floor cell, same cells the probe lights yellow |
| `OnScreenSensorPress` | `(float x, float y)` | Cell centre in **screen pixels** of the target display, origin bottom-left |

Both fire for **every** repeat while a sensor is held (~6×/sec per sensor).

### Option A — wire in the Inspector

Add your handler methods to any MonoBehaviour, then drag that component into
the event slots on `LedInputSystem`. Handler signatures must match:

```csharp
public class MyGame : MonoBehaviour
{
    // No using needed for Inspector wiring — signatures just have to match.

    // → drag into OnRawSensorPress
    public void HandleCell(int col, int row)
    {
        Debug.Log($"stepped on cell {col},{row}");
    }

    // → drag into OnScreenSensorPress
    public void HandleScreen(float x, float y)
    {
        Debug.Log($"stepped at screen {x},{y}");
    }
}
```

### Option B — subscribe from code

```csharp
using MoonCellLEDInput;
using UnityEngine;

public class MyGame : MonoBehaviour
{
    [SerializeField] LedInputSystem ledInput;

    void OnEnable()
    {
        ledInput.OnRawSensorPress.AddListener(HandleCell);
        ledInput.OnScreenSensorPress.AddListener(HandleScreen);
    }

    void OnDisable()
    {
        ledInput.OnRawSensorPress.RemoveListener(HandleCell);
        ledInput.OnScreenSensorPress.RemoveListener(HandleScreen);
    }

    void HandleCell(int col, int row) { /* grid logic */ }
    void HandleScreen(float x, float y) { /* pointer logic */ }
}
```

### Screen pixels → world position

`OnScreenSensorPress` gives screen pixels. To place objects in the world,
convert through the camera **that renders to the same display**:

```csharp
public void SpawnAt(float x, float y)
{
    // ScreenToWorldPoint's z = distance IN FRONT of the camera, not world z.
    // z = 0 collapses every point to the camera's own position.
    float depth = Vector3.Dot(playPlane.position - cam.transform.position,
                              cam.transform.forward);
    Vector3 world = cam.ScreenToWorldPoint(new Vector3(x, y, depth));
    Instantiate(sparkPrefab, world, Quaternion.identity);
}
```

Keep `cam.targetDisplay` equal to the input system's **Target Display** —
pixel coordinates only agree when both ends talk about the same display.

### De-duplicating repeats (if a mechanic needs single presses)

```csharp
readonly HashSet<Vector2Int> _active = new();

void HandleCell(int col, int row)
{
    var cell = new Vector2Int(col, row);
    if (!_active.Add(cell)) return;   // already held — ignore repeat
    StartCoroutine(Release(cell));    // forget after the stream gap
}

IEnumerator Release(Vector2Int cell)
{
    yield return new WaitForSeconds(0.35f);
    _active.Remove(cell);
}
```

### Testing without the floor (mouse)

**Led Input Simulator** (`LedInputSimulator.cs`) lets you drive everything from
the mouse at a desk — no controller, no network. Drop it next to a
`LedInputSystem`, press Play, and hold the mouse button: the cell under the
cursor fires as a sensor press at the floor's ~6 Hz repeat, so the follower, the
probe and your game code all react exactly as they do to the real floor.

| Field | Default | What it does |
|---|---|---|
| `Button` | Left | Mouse button that stands in for a touch. |
| `Hold To Press` | on | Fire while held (a touch dragged across the floor). Off = one press per click. |
| `Repeat Hz` | `6` | Presses/sec while held, matching the floor. **Keep it here** — it's the honest cadence to test against. |
| `Contact Radius` | `1` | Cells around the cursor fired together, standing in for the spread of one contact. `1` = a 3×3 block, so adjacent sensors report at once (the case the dead-zone swallows); `0` = a single-cell pointer. |

It invokes the same events the real device does, so **nothing downstream changes** —
point your consumers at the same `LedInputSystem` as always. To run on the mouse
*alone*, leave that `LedInputSystem` **disabled** so it never opens the UDP socket;
its `CellToScreen` / grid still work, and the simulator supplies the input. Leave
it enabled and simulated presses just add on top of the live floor.

> The cursor is mapped through the input system's **Target Display**, so keep the
> Game view on that display or the cell lands in the wrong place.

### Dropping stale packets

The socket keeps receiving while `Update` is stopped — an unfocused build with
Run In Background off, a paused Editor, a long load. Because the floor sends no
release packet, that backlog would replay as presses nobody is making, all in a
single frame (the drain loop empties the queue every `Update`).

**Max Frame Age** (default 0.2 s) drops anything older than that unread, and the
receiver caps its queue at 240 frames so a stall can't grow without bound. The
component also flushes the backlog on regaining focus, and warns on start if Run
In Background is off. Set Max Frame Age to 0 to accept packets of any age.

### Blocking a stuck sensor

A sensor blocked by debris, water, a dropped bag — or a controller threshold set
too low — reports a press forever, and the floor never says it stopped. **Stuck-
sensor blocking** mutes such a cell temporarily: hold it for **Hold To Block
Duration** (3 s) and it stops firing events; once it goes quiet for **Release To
Unblock Duration** (1 s) it comes back on its own. Nothing to clear by hand.

Since there is no release packet, "still held" is inferred from the gap between
repeats. **Hold Gap Tolerance** (0.3 s) is the widest gap still counted as one
continuous hold, and it **must exceed the floor's repeat interval** — at 6 Hz the
gap is 0.167 s, so a tolerance of 0.15 would break every hold apart and mute
nothing at all. Past ~0.4 s, rapid repeated stepping on one cell starts merging
into a single hold and can trip the mute.

```csharp
if (ledInput.IsSensorBlocked(col, row)) { /* muted right now */ }

foreach (Vector2Int cell in ledInput.BlockedSensors) { /* … */ }

ledInput.ClearBlockedSensors();   // un-mute everything immediately
```

Watch out if a mechanic asks the player to **stand still on one cell for 3+
seconds** — that reads as stuck. Raise the duration or switch it off for that
scene.

> **Recommended:** with blocking enabled, set **调试模式 / Debugging mode → 开启
> (ON)** in `FloorScreenCfg.exe ▸ 箱体配置 (Box Configuration)` and press that
> row's **设置 (Set)**. It cuts down on redundant blocking — the controller and
> this component otherwise both mute cells, and you can't tell which layer
> dropped an input. Remember it is a per-write scope setting: use **所有接收卡
> (All Receive Card)** unless you mean to change one card only.

---

## Components

| Script | Role |
|---|---|
| `LedInputSystem` | The input device. Events + `CellToScreen()` helper. |
| `UdpSampleReceiver` | Socket + verified packet decode. Reusable: `Parse()` is static and works on raw bytes. |
| `StuckSensorBlocker` | Temporarily mutes a cell that reports a press for longer than any real step lasts. Plain C# state machine — the caller supplies the clock. |
| `LedInputSimulator` | Drives the events from the mouse for desk testing — no floor, no socket. See [Testing without the floor](#testing-without-the-floor-mouse). |
| `LedSensorProbe` | Debug visualiser — full-screen grid, pressed cells yellow, muted cells red. Draws only: it subscribes to `LedInputSystem` and owns no socket, so it shows exactly what game code receives. Safe to leave in the scene; disable when you don't need the picture. |
| `LedFloorGridView` | Renderer used by the probe. |
| `LedScreenMap` | Optional ScriptableObject remap for when the **physical** layout changes (screens swapped / mirrored) without reconfiguring the controller. |

### When the physical layout changes

1. `Assets ▸ Create ▸ LED Floor ▸ Screen Map`
2. Assign it to the **Screen Map** slot on `LedInputSystem` — the probe reads the
   remapped cells through its events, so there is nothing to set there.
3. In the asset's inspector the floor is drawn as a button grid laid out like
   the real world: **click two screens to swap them**, select one and
   **Flip X / Flip Y** for mirrored mounting. Blue = moved, `↔ ↕` = flipped,
   red box = a slot is empty or double-booked.
4. Verify with `LedSensorProbe` — step on screens and watch the yellow cells.

---

## Troubleshooting

| Symptom | Check |
|---|---|
| No events at all | **Port** matches the controller's transmission port? Same network as controller? That inbound UDP port **and** Unity.exe / the build allowed through Windows Firewall (see [Windows Firewall](#windows-firewall))? Is the vendor FloorLED app still running and stealing the port? |
| Worked in the Editor, dead in the build | Firewall rules are per-executable — the build needs its own inbound allow rule. |
| Worked yesterday, dead today | Network profile flipped to Public, or the "Allow access" prompt got dismissed and left a block rule. |
| Columns/rows shifted by a constant (or negative, e.g. `c:-60`) | **Image Offset X/Y** doesn't match the controller's Touch Configuration ▸ Image offset. −60 columns = 1920 px missing. |
| Positions wrong / mirrored | `Swap Axes` / `Invert X` / `Invert Y` on the component; per-screen issues → `LedScreenMap`. |
| Screen positions offset | Camera and input system must target the **same display**; in the editor, set the Game view to that display. |
| One cell fires constantly | Likely a bad sensor (vendor config shows bad-sensor counts per card — our floor has a known one at row 23, col 88). [Stuck-sensor blocking](#blocking-a-stuck-sensor) mutes it automatically; fix the hardware for a real cure. |
| Stuck-sensor blocking never mutes anything | **Hold Gap Tolerance** must exceed the floor's repeat interval (0.167 s at 6 Hz) or every hold chain breaks at the first blink. |
| A burst of presses right after alt-tabbing back | Backlog replay — see [Dropping stale packets](#dropping-stale-packets). Turn on Run In Background, and keep Max Frame Age non-zero. |
| Every sensor fires nonstop, vendor app shows them unpressed | Controller-side **阈值 / Threshold** is out of its 1–1000 range (0 makes every sensor read as touched). Fix it in `FloorScreenCfg.exe ▸ 箱体配置`, not in Unity. |
| Packet format reference | Full byte layout in `UdpSampleReceiver.cs` header comment. |
