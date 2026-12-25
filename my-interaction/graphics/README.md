# Aurora Village | Main Arena edition

## Run
Unzip to a writable folder. All paths below are relative to the combined version.

* For a quick demo open demo.html directly. Click or touch the ice. Both pictures use the actual screen proportions at a common preview width.
* For an operator preview run Preview.bat or python serve.py and use http://127.0.0.1:8765/admin.html. Close with Ctrl+C in the terminal. Only run one admin session. Opening admin.html as a file will not work.
* For Windows 10/11 use 64-bit Python 3.11 with python on PATH and the Edge WebView2 Runtime. Run Setup.bat once with internet access. It creates a local virtual environment and installs pywebview. Set the Windows desktop to Extend with the operator monitor as primary and 100% scaling on all displays. Close preview mode before opening Start.bat. The launcher uses local TCP 8765 and UDP 47801.
* Start.bat opens borderless outputs and a separate operator window. It never changes Windows display settings. On one monitor it shows only the operator window with live previews. Alt+F4 closes the active window. Quit in the operator window closes the show. If settings prevent access, close the app and rename screens.json to restore defaults.

## Assignment
Admin targets 1920 × 1080, LED floor 2944 × 1408, LED wall 8192 × 2160. Windows primary is 1, others ordered by desktop position. Exact LED sizes are matched first, then the closest aspect ratio within 8%. The remaining 1920 × 1080 or closest 16:9 display is admin. Unmatched LED roles use configured numbers if still free. With no matches, saved numbers are used and LEDs have priority on conflicts. One display always shows admin. Check Identify screens for eight seconds. Setup or F3 changes mappings, automatic matching, topmost LEDs and the sizes reported by processors. Save then relaunch. Size overrides affect matching only. They do not alter the two LED pixel grids. Delete screens.json to reset.

On the real outputs content starts at the top left. Larger outputs have black unused space. Smaller outputs scale uniformly to fit. Check the operator status lines for actual canvas sizes and FPS. Verify Windows scale, GPU capabilities, processor input mapping, seams and corner alignment at the venue. The browser previews do not measure LED refresh rate. The admin stays off the LED screens. If only two LED displays are present with no spare monitor the two assigned LEDs run without admin.

## Operator
Click the floor preview or Test step. The top edge touches the wall. Test the four corners and simultaneous steps. Test step also simulates one cell press. Keys 1–9 on a focused floor simulate steps. Pause inputs prevents new launches while active ones finish. Reset and Quit require a second click within three seconds. M toggles sound from the admin page. Interact with the operator controls once to enable audio. Chime volume and mute are saved locally. This is a single waiting scene, with no scene playlist or kiosk. It runs independently of Unity's scene switcher. The floor is stationary with a ripple after seven quiet seconds. One color and horizontal coordinate follow each shot across the seam. Shot travel assumes 5.5 m floor depth at 6 m/s.

## Input
The operator's relay indicator describes the local event stream. It cannot confirm the physical controller is connected. Run python simulate.py in a second terminal for three simulated footsteps (18 cell reports). Follow the press counter to verify arrival. Do not open duplicate floor or admin tabs. A separate demo is isolated from the live display bus.

For the Main Arena project copy AuroraStepRelay.cs to Assets/_Games/Aurora/. Attach it to an empty object in a new empty scene as its sole FloorGame. Configure VenueRig for the sensors using the supplied venue guide. Run that scene in the Editor in the background, disable automatic scene changes and leave the physical LED outputs to the Windows launcher. Avoid a second full-screen Unity build competing for the same outputs. Test the adapter against the installed LedVenue assembly before the show. Unity remains responsible for controller orientation, bad and stuck sensors, and raw MoonCell UDP or Fortal input. The HTML app does not decode either proprietary protocol.

Alternatively send ASCII column,row datagrams to 127.0.0.1:47801 from a local process, repeating held cells every 170 ms. The floor also accepts window.floorStep(column,row). Coordinates start at (0,0) at the upper left and end at (91,87) at the lower right. A contact groups cells within 0.24 m and ends after 310 ms of silence. Closely touching shoes may merge. Check actual floor measurements against the assumed 11.5 × 5.5 m.

## Source and assets
The ready-to-run ZIP contains the combined files. Run python export_branches.py in the extracted folder to create branch-export with two paste-ready source folders. The separate Git bundle preserves ui-graphics and logic with a combined tag. To restore it, in the folder containing the bundle run

    git clone -b ui-graphics AuroraVenue.bundle source
    cd source
    git branch logic origin/logic
    git switch --detach combined

To publish manually use the contents of each branch at the root of its matching GitHub branch. For a fresh remote use git remote add github YOUR_URL then git push github ui-graphics logic refs/tags/combined. Do not upload .venv or screens.json.

Blender/AuroraVenue.blend includes the full stage. Render frame 10 and export as a high-quality JPEG to village.jpg at 8192 × 2160. Play frames 1–96 to see the wave. From the combined project root run blender -b Blender/AuroraVenue.blend -P Blender/frames.py to regenerate the 14 wave crops. If moving Santa, adjust frames.py and the #wave CSS rectangle together. For checks run python -m unittest test_venue and node check.cjs.
