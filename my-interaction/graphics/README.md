# Aurora Village

Step on the ice to launch a firework. A spark travels from your foot to the top of the floor, then rises over the Christmas village at the same horizontal position.

**First time here?** Download the project and open `my-interaction/graphics/demo.html`. Click the blue ice. This is the quickest way to test the animation and music without installing anything.

## Get the project

1. On GitHub, select **main → Code → Download ZIP**. In Windows, right-click the ZIP and select **Extract All**. If you already use Fork, check out `main` and pull the latest changes instead.
2. Open the extracted repository and then **my-interaction**. Keep **graphics** and **Logic** side by side. The server loads files from both folders.
3. Choose one mode below. The browser demo and previews work without Unity, Blender or physical sensors.

| What you want to test | What to open inside `my-interaction` |
| --- | --- |
| Quick demo on one screen | `graphics/demo.html` |
| Operator dashboard with live previews | `Logic/Preview.bat` |
| Separate floor and wall windows | `Logic/TestDisplays.bat` |
| Automatic Windows display placement | `Logic/Setup.bat` once, then `Logic/Start.bat` |

## 1. Quick demo

Double-click **graphics → demo.html** and open it in Edge or Chrome. Click the blue floor or press **1–9**. You should see a ripple, a rising spark and a firework over the village. Click once to enable music if the browser blocks playback. Press **M** to mute or unmute.

Close the demo before testing the other modes. It runs independently and can play its own copy of the music.

## 2. Admin dashboard on one monitor

For the Windows launchers, install [64-bit Python 3.11](https://www.python.org/downloads/windows/) with **Add Python to PATH** enabled. Open the **Logic** folder, click the File Explorer address bar, type `cmd` and press Enter. Run `python --version` to check that Windows can find Python.

1. Double-click **Preview.bat** in **Logic**. Leave the command window open.
2. If the browser does not open, visit [the admin dashboard](http://127.0.0.1:8765/admin.html).
3. Click **Test step**, then click different positions on the floor preview. Check that the wall preview responds and the firework counter increases.
4. Try **Pause inputs**, **Resume inputs**, **Mute** and the volume slider. Click **Reset** twice within three seconds to clear the counters and active effects.

**To stop the server**, select its command window and press **Ctrl+C**. If Windows asks whether to terminate the batch job, type **Y** and press Enter. Closing the browser alone leaves the server running.

## 3. Separate floor and wall

**Run only one launcher at a time.** The versions of `Preview.bat`, `TestDisplays.bat` and `Start.bat` in this repository all use the same ports.

1. Stop any previous server. Double-click **Logic → TestDisplays.bat** and leave the command window open.
2. The browser should open [the floor](http://127.0.0.1:8765/floor.html) and [the wall](http://127.0.0.1:8765/wall.html). If either is missing, use those links. Drag one tab into a separate window if necessary.
3. Use the **same browser and profile** for both windows. Both addresses must begin with `http://127.0.0.1:8765/`. Opening the HTML files directly from File Explorer skips the server that supplies the input script.
4. Keep both windows visible. Click the blue ice, first on the left and then on the right. Each rocket should cross onto the corresponding side of the wall. Press **F** in each window for fullscreen.

### Test admin, floor and wall together

Start **Preview.bat only**. Leave the dashboard open and use these two links in the same browser profile.

- [Floor with mouse input and mirrored sensor events](http://127.0.0.1:8765/floor.html?mirror=1)
- [Wall](http://127.0.0.1:8765/wall.html)

Keep `?mirror=1` on this floor window. The dashboard's floor preview already reads the sensor stream. Opening a second sensor reader can launch two fireworks per step.

### Simulate LED sensors

With **Preview.bat** running and inputs enabled, open a second Command Prompt in **Logic**. Run the following command.

```bat
python simulate.py
```

With no other inputs, the counters should increase by **18 cell presses and 3 fireworks**. The simulator sends repeated reports from neighboring cells to mimic three footsteps. This tests the local relay and input grouping without physical hardware.

## 4. Windows venue setup

1. Use a writable local folder and install the [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/en-us/microsoft-edge/webview2/) if missing. Connect the screens, choose **Extend** in Windows, make the operator monitor primary and set each display to **100%** scaling.
2. Double-click **Logic → Setup.bat** once with internet access. Wait for the setup completion message. This installs the windowing dependency in a local Python environment.
3. Stop any preview server. Double-click **Logic → Start.bat**. With one monitor, only the dashboard and its previews appear.
4. Click **Identify screens**. Numbers appear for eight seconds. Check the assignments and canvas sizes below.
5. If assignments are wrong, open **Setup** or press **F3**. Use the display numbers shown by the app. For manual assignment, turn off automatic matching. Save, quit and relaunch. To restore defaults, close the app and rename `Logic/screens.json` if present.
6. Click **Quit** twice within three seconds to close the venue windows.

| Output | Target size | Default display |
| --- | --- | --- |
| Operator | 1920 × 1080 | 1 |
| LED floor | 2944 × 1408 | 2 |
| LED wall | 8192 × 2160 | 3 |

The launcher checks exact sizes first, then aspect ratios within 8%. The floor and wall start at the top-left corner. Oversized outputs leave unused space black. Smaller windows scale the picture proportionally.

### Connect physical footsteps

The Windows launcher displays the visuals. A separate input source must supply the steps. **Relay open** only confirms the browser connection to the local server.

1. In the Main Arena Unity project, copy [AuroraStepRelay.cs](my-interaction/Logic/AuroraStepRelay.cs) into `Assets/_Games/Aurora/`. Create an empty scene and attach the script to one empty GameObject as the scene's only `FloorGame`.
2. Configure the venue rig for the floor controller or Fortal bridge. Run the scene in the Unity Editor on the same PC, allow it to run in the background and disable automatic scene switching. Leave the physical display outputs to the Aurora launcher.
3. Check all four corners, then try simultaneous steps. Confirm that the top of the floor faces the wall and that footsteps align with the effects. Verify the Unity adapter and display performance on the actual venue PC before use.

An alternative local input program can send ASCII `column,row` to UDP `127.0.0.1:47801`. The grid starts at the upper left at `0,0` and ends at `91,87`. Repeat held cells about every 170 ms. The app groups nearby reports within 0.24 m and releases the contact after 310 ms of silence.

## Troubleshooting

| Symptom | What to check |
| --- | --- |
| Command window closes immediately | Open Command Prompt in **Logic** and run `python serve.py --pair` to see the error. For the dashboard use `python serve.py`. |
| Port already in use or WinError 10048 | Stop the previous launcher with **Ctrl+C**. The app uses TCP 8765 and UDP 47801. |
| Floor appears but clicks do nothing | Check the address starts with `http://127.0.0.1:8765/`. Click the blue area, resume inputs and refresh both windows with **Ctrl+F5**. |
| Missing page or script | Use the complete `main` branch. Check that `graphics/floor.html` and `Logic/input.js` are under the same `my-interaction` folder. |
| No sound or doubled music | Close the standalone demo and duplicate tabs. Click inside the active floor or dashboard, unmute and check the Windows audio output. |
| Large black areas | The venue screens are much wider than a typical laptop window. Use the demo or admin previews to see both at once. |

## Project layout

Use `main` to run the full experience. The `graphics` and `logic` branches are for separate development. The editable Blender scene is in `my-interaction/graphics/Blender/`.
