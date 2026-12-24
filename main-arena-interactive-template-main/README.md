# Main Arena Interactive

A Unity template for games on an **LED floor + LED wall**, run by staff from a **PC monitor**.
The screens, the floor sensors, the set-up page and the admin screen are ready; you add game scenes.

Unity **6000.0.58f2**, URP. Made from the venue code of RobloxFloor, without its games.

## Try it

1. Open the project and open `Assets/_Games/StepRipples/StepRipples.unity`.
2. Open three Game views and set their display dropdowns to **Display 1** (admin), **Display 2** (LED floor), **Display 3** (LED wall).
3. Press Play and hold the left mouse button on the Display 2 view: that is a step on the floor.

| Sample | What it shows |
|---|---|
| Step Ripples | The smallest game: a floor picture, a wall picture, both answer every step |
| Hold Pad | A "stand here to fill" pad that forgives lost steps, and a level on the wall |

## Start a new game

1. **File > New Scene > Empty**. Save it as `Assets/_Games/MyGame/MyGame.unity`. Don't add a camera, an audio listener or an EventSystem: the rig has them.
2. Write one class and put it on an object in that scene:

   ```csharp
   using LedVenue;
   using UnityEngine;

   public sealed class MyGame : FloorGame
   {
       protected override void OnBegin() { }                 // the scene opened
       protected override void OnStep(FloorStep step)        // someone pressed the floor
       {
           Debug.Log($"{step.Position} on a {Stage.Size} m floor");
       }
       protected override void OnEnd() { }                   // another scene is opening
   }
   ```

3. **File > Build Profiles > Scene List**: add the scene. Its place in the list is its number key, and it gets its button on the admin screen by itself.
4. Take the samples out of the list, and delete their folders, when you don't need them.
5. For a new project made from this one, change **Project Settings > Player > Product Name** (it names the build and the admin screen).

Things to know:

- The floor lies around the world's origin. **1 unit = 1 metre**, +X is right, +Z is towards the wall.
- `Stage.FillFloor(quad)` and `Stage.FillWall(quad, distance)` stretch a Quad over a whole LED. Do that in `OnLayout`, which also runs when the F3 page changes the sizes.
- Objects on layer **FloorOnly** are not drawn on the wall, **WallOnly** not on the floor. Any other layer shows on both.
- The floor sends **no "foot up"**. A foot that stays down repeats `OnStep` about 6 times a second, and covers several cells.
- For anything players must stand on to fill, use `HoldMeter`: it waits 0.75 s after a foot is lost, then drains at half speed.
- A cell held for more than **3 s** is muted as a stuck sensor (F3 page). Keep fill times under that, or raise it.

## Switching scenes

Scenes switch **inside this project only**; nothing ever starts another program. A switch fades the LEDs and the sound to black, swaps the scene and fades in. The rig stays, so the floor's port and the windows are never re-opened.

- Keys **1-9, 0**, the admin screen's scene buttons, or `VenueRig.Instance.Scenes.SwitchTo(index)`
- By itself every few minutes: *SCENE +1 MIN* on the admin screen, or *Show* on the F3 page. Off by default.

| Key | |
|---|---|
| 1-9, 0 | Game scene |
| F3 | Set-up page |
| M | Mute |

## The screens

| Screen | Default size | Default display |
|---|---|---|
| PC monitor: admin screen | 1920 x 1080 | 1 |
| LED floor | 2944 x 1408 | 2 |
| LED wall | 8192 x 2160 | 3 |
| Kiosk: your own picture or video | – | 0 = off |

- **Make the PC monitor the Windows main display.** The game opens there, so its loading flash never lands on an LED.
- At every start a build finds the screens **by their size**, so moved cables don't matter. A screen it can't find keeps its number from the F3 page.
- The LED floor and wall stay above other programs. The PC monitor never does, and nothing is pinned on a single monitor.
- With one monitor a build shows only the admin screen; **TECH TOOLS** there shows live previews of the floor and wall.
- The kiosk's picture or video is set on *Kiosk screen* in `Assets/_Venue/Resources/VenueRig.prefab`.

## The F3 page

Everything about one venue: display numbers, LED pixels, floor sensors, sound, scene time. **Save + apply** writes `venue_config.json` next to the game (the project folder in the Editor). That file belongs to one PC, so git ignores it; without it the defaults in `VenueSettings.cs` are used.

**Check at the venue:** the floor's size in metres (11.5 x 5.5) was not measured. It was worked out from its pixels at about 3.9 mm each.

## Floor input

- Steps come from the MoonCell LED floor. **Auto** reads the Fortal Floor Bridge while it runs, otherwise **UDP port 20001**.
- Default grid: **92 x 88** sensors (32 x 16 pixels each on a 2944 x 1408 floor).
- No steps? The line at the bottom of the F3 page counts presses. If it stays at 0, close other programs that use the port, and check where the floor sends.
- Steps in the wrong place? Match *Controller image offset* to the floor controller, then try *Swap X/Y* and the flips.
- There is no lidar input in this template.

## Build

**LED Venue > Build for Windows**, or `Build.bat` with the project closed. The game lands in `Builds/Main Arena Interactive/`; copy that whole folder to the venue PC. If Unity is installed elsewhere, set `UNITY_EXE` before running `Build.bat`.

## Where things are

| Folder | |
|---|---|
| `Assets/_Games` | The games, one folder each |
| `Assets/_Venue/Resources/VenueRig.prefab` | Cameras, input, screens and admin: made before the first scene, kept for the whole run |
| `Assets/_Venue/Scripts/Stage` | What games use: `FloorGame`, `FloorStage`, `FloorStep`, `HoldMeter` |
| `Assets/_Venue/Scripts/Config` | `venue_config.json` and the F3 page |
| `Assets/_Venue/Scripts/Displays`, `Windows` | Finding screens, placing and pinning windows |
| `Assets/_Venue/Scripts/Admin`, `Scenes`, `Input` | Admin screen, scene switching, floor steps and keys |
| `Assets/_Venue/Tests` | **Window > General > Test Runner** |
| `Assets/MoonCell LED Input V1.4` | The floor sensor package. Its two `.asmdef` files were added here: keep them when you update it |
