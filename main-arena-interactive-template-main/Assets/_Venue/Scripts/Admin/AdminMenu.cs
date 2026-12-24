using System;
using UnityEngine;

namespace LedVenue
{
    /// <summary>
    /// The staff admin screen on the PC monitor, worked with the mouse: pick or restart a game scene, sound, scene time,
    /// identify the screens, the F3 set-up page, the technician tools and quit. It sits on the same monitor as the
    /// operator console (<see cref="OperatorConsole"/>) and covers it; "TECH TOOLS" hides it to reach the console and
    /// its previews, whose "Admin" button brings it back. With no PC monitor plugged in there is no admin screen, so
    /// nothing of it can reach the LEDs. Every click is written to the log ("[AdminMenu] ...").
    /// </summary>
    [RequireComponent(typeof(VenueConfig), typeof(OperatorConsole), typeof(StartupDisplay))]
    [RequireComponent(typeof(VenuePage), typeof(ScreenIdentifier), typeof(SceneSwitcher))]
    public sealed class AdminMenu : MonoBehaviour
    {
        const string LogTag = "[AdminMenu] ";
        const string TitleSuffix = "  ·  ADMIN";
        const string BuiltinFontName = "LegacyRuntime.ttf";
        // Restart and quit wait for a second click this long, so a stray click never does them.
        const float ConfirmSeconds = 3f;
        const float StatusIntervalSeconds = .25f;
        const float FpsSmoothing = .05f;
        const float MinFrameSeconds = .0001f;
        const float VolumeStep = .1f;
        const float ActionButtonWidth = 300f;
        const float StartFps = 60f;
        const int MinutesPerHour = 60;
        // SCENE −/+ change how long each scene stays, in whole minutes; 0 = the scenes only change by hand.
        const float SceneMinutesStep = 1f;
        const float MaxSceneMinutes = 60f;
        // The number keys reach ten scenes; the row shows the same ten.
        const int MostSceneButtons = 10;

        SceneSwitcher scenes;
        OperatorConsole console;
        VenuePage page;
        ScreenIdentifier identifier;
        VenueConfig venue;
        StartupDisplay startup;
        AdminMenuView view;
        readonly ConfirmGate confirm = new ConfirmGate(ConfirmSeconds);
        bool techTools;
        string lastAction = "";
        float nextStatusAt;
        float fps = StartFps;

        /// <summary>True while the admin screen is up on the PC monitor.</summary>
        public bool Shown { get; private set; }

        void Awake()
        {
            scenes = GetComponent<SceneSwitcher>();
            console = GetComponent<OperatorConsole>();
            page = GetComponent<VenuePage>();
            identifier = GetComponent<ScreenIdentifier>();
            venue = GetComponent<VenueConfig>();
            startup = GetComponent<StartupDisplay>();
        }

        /// <summary>Brings the admin screen back over the technician console.</summary>
        public void ShowAdmin()
        {
            techTools = false;
            Report("Admin screen");
        }

        void Update()
        {
            fps = Mathf.Lerp(fps, 1f / Mathf.Max(MinFrameSeconds, Time.unscaledDeltaTime), FpsSmoothing);

            // The admin screen follows the PC monitor (none plugged in: no admin screen).
            int display = venue.Roles.Pc;
            Shown = venue.Roles.IsConnected(display) && !techTools;
            console.AdminCovering = Shown;
            if (Shown && view == null) Build();
            if (view == null) return;
            view.SetVisible(Shown);
            if (!Shown) return;

            view.SetTargetDisplay(display - 1);
            view.RefreshToggles();
            if (Time.unscaledTime < nextStatusAt) return;
            nextStatusAt = Time.unscaledTime + StatusIntervalSeconds;
            WriteStatus();
        }

        // ---------------------------------------------------------------- the buttons
        void Build()
        {
            view = new AdminMenuView(transform, Application.productName.ToUpperInvariant() + TitleSuffix, Resources.GetBuiltinResource<Font>(BuiltinFontName));

            view.AddSection("SCENES");
            int count = Mathf.Min(scenes.Names.Count, MostSceneButtons);
            float width = AdminMenuView.ButtonWidthFor(count, ActionButtonWidth);
            for (int i = 0; i < count; i++)
            {
                int place = i;
                view.AddButton(scenes.Names[place].ToUpperInvariant(), width, () => OpenScene(place), () => scenes.Current == place);
            }
            view.EndSection();

            view.AddSection("SHOW");
            view.AddButton("NEXT SCENE", ActionButtonWidth, NextScene);
            AddConfirmButton("RESTART SCENE", RestartScene);
            view.AddButton("SCENE  −1 MIN", ActionButtonWidth, () => ChangeSceneMinutes(-SceneMinutesStep));
            view.AddButton("SCENE  +1 MIN", ActionButtonWidth, () => ChangeSceneMinutes(SceneMinutesStep));
            view.EndSection();

            view.AddSection("SOUND");
            view.AddButton("MUTE", ActionButtonWidth, ToggleMute, () => venue.Settings.muted);
            view.AddButton("VOLUME  −", ActionButtonWidth, () => ChangeVolume(-VolumeStep));
            view.AddButton("VOLUME  +", ActionButtonWidth, () => ChangeVolume(VolumeStep));
            view.EndSection();

            view.AddSection("SYSTEM");
            view.AddButton("IDENTIFY SCREENS", ActionButtonWidth, IdentifyScreens);
            view.AddButton("SETUP  (F3)", ActionButtonWidth, ToggleSetupPage, () => page.IsOpen);
            view.AddButton("TECH TOOLS", ActionButtonWidth, ShowTechTools);
            AddConfirmButton("QUIT GAME", QuitGame);
            view.EndSection();
        }

        // A red button that needs a second click within ConfirmSeconds; it lights up while armed.
        void AddConfirmButton(string label, Action run)
        {
            view.AddButton(label, ActionButtonWidth, () => Confirmed(label, run), () => confirm.IsArmed(label, Time.unscaledTime), danger: true);
        }

        void Confirmed(string label, Action run)
        {
            if (!confirm.TryConfirm(label, Time.unscaledTime))
            {
                Report($"Click {label} again within {confirm.WindowSeconds:0} s to confirm");
                return;
            }
            run();
        }

        // ---------------------------------------------------------------- what they do
        void OpenScene(int place) =>
            Report(scenes.SwitchTo(place) ? $"Scene: {scenes.Names[place]}" : "Still switching, click again in a moment");

        void NextScene() => Report(scenes.Next() ? "Next scene" : "Still switching, click again in a moment");

        void RestartScene() => Report(scenes.Restart()
            ? $"Restarted scene {scenes.CurrentName}"
            : "Can't restart now (still switching, or this scene is not in the Scene List)");

        // Mute, volume and scene time are kept in venue_config.json, so the next start keeps them.
        void ToggleMute()
        {
            venue.SetMuted(!venue.Settings.muted);
            Report(venue.Settings.muted ? "Sound muted (saved)" : "Sound on (saved)");
        }

        void ChangeVolume(float step)
        {
            venue.SetVolume(venue.Settings.masterVolume + step);
            Report($"Volume {venue.Settings.masterVolume:P0} (saved)");
        }

        void ChangeSceneMinutes(float step)
        {
            float minutes = Mathf.Clamp(Mathf.Round(venue.Settings.sceneMinutes + step), 0f, MaxSceneMinutes);
            venue.SetSceneMinutes(minutes);
            Report(minutes > 0f ? $"Each scene stays {minutes:0} min (saved)" : "Scenes change only by hand (saved)");
        }

        void IdentifyScreens()
        {
            identifier.Show();
            Report("Identify screens: every screen shows its number");
        }

        void ToggleSetupPage()
        {
            page.Toggle();
            Report(page.IsOpen ? "Setup page (F3) open" : "Setup page (F3) closed");
        }

        void ShowTechTools()
        {
            techTools = true;
            Report("Tech tools (operator console); its Admin button comes back here");
        }

        void QuitGame()
        {
            Report("Quit game");
            Application.Quit();
        }

        // ---------------------------------------------------------------- status
        void Report(string action)
        {
            lastAction = $"{DateTime.Now:HH:mm:ss}  {action}";
            Debug.Log(LogTag + action, this);
            nextStatusAt = 0f;
        }

        void WriteStatus()
        {
            string next = scenes.NextSceneIn >= 0f
                ? $"  ·  next scene in {Clock(scenes.NextSceneIn)}  ·  each scene {Clock(scenes.AutoRotateSeconds)}"
                : "  ·  scenes change only by hand";
            string sound = venue.Settings.muted ? "MUTED" : $"{venue.Settings.masterVolume:P0}";
            view.SetStatus(
                $"Scene {scenes.CurrentName}{next}\n" +
                $"Sound {sound}  ·  {fps:0} fps  ·  up {Clock(Time.realtimeSinceStartup)}  ·  {DateTime.Now:HH:mm}\n" +
                $"{venue.FloorInputStatus}\n" +
                $"{StartupState()}\n" +
                lastAction);
            view.SetFooter("Screens:  " + venue.Roles.Summary);
        }

        string StartupState()
        {
            if (Application.isEditor) return $"Editor: this admin screen previews on Display {venue.Roles.Pc}";
            if (!startup.Placed) return "Placing the game windows…";
            return startup.MainWindowIsPcScreen
                ? "Main window on the PC screen: the loading flash stays off the LEDs"
                : "Main window is NOT on the PC screen: make the PC monitor the Windows main display (see Player.log)";
        }

        // h:mm:ss, or m:ss under an hour.
        static string Clock(float seconds)
        {
            var time = TimeSpan.FromSeconds(Mathf.Max(0f, seconds));
            return time.TotalMinutes >= MinutesPerHour ? time.ToString(@"h\:mm\:ss") : time.ToString(@"m\:ss");
        }
    }
}
