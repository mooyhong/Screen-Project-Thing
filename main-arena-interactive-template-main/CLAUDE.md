# Main Arena Interactive — notes for Claude

Unity 6000.0.58f2 (URP) template for games on an LED floor + LED wall, run from a PC monitor.
Read `README.md` first: screens, F3 page, floor input, scene switching, and how to start a new game.

## Rules

- Scenes switch **inside this project only** (`SceneSwitcher`). Never add anything that starts or switches to another game or exe.
- No lidar. No content from RobloxFloor or Loy Krathong.
- A new game is a scene in the Build Scene List plus a `FloorGame` subclass, in its own folder under `Assets/_Games/`.
- Game scenes hold content only: no camera, audio listener or EventSystem. Those live in `Assets/_Venue/Resources/VenueRig.prefab`, which is made before the first scene and kept for the whole run.
- Free a game's materials from references taken in `Awake`: when a scene closes, its renderers can be destroyed before `OnEnd` runs.
- Anything players stand on to fill uses `HoldMeter` (grace delay, then half-speed drain). Keep fill times under 3 s: the floor mutes a cell held longer.
- Keep the two `.asmdef` files inside `Assets/MoonCell LED Input V1.4` when updating that package.
- `venue_config.json` belongs to one PC and is ignored by git.

## Checking work

Unity: `D:\Unity Editor\6000.0.58f2\Editor\Unity.exe`. Batch mode needs the project closed in the Editor. Another Unity editor may be open on a different project: leave it alone.

- Tests: `-batchmode -projectPath <root> -runTests -testPlatform EditMode` (then `PlayMode`) `-testResults <xml> -logFile <log>`. No `-quit` with `-runTests`.
- Build: `-batchmode -quit -projectPath <root> -executeMethod LedVenue.EditorTools.VenueBuild.Build -logFile <log>`, into `Builds/`.
- Run the built exe with `-logFile <log>` and look for `Exception` and `is missing!`. A successful build alone proves little.
- Never copy `Library` from another copy of the project: a build made that way lost script references.

## Not checked yet

Three real screens (finding and pinning), a real LED floor or Floor Bridge, the kiosk, sound, `Build.bat`, and mouse steps in the Editor.
The floor size, 11.5 x 5.5 m, is worked out from pixels, not measured.
