using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LedVenue
{
    /// <summary>
    /// The technician's view of the PC monitor, under the admin screen ("TECH TOOLS" opens it): a bar with the game
    /// scenes, the set-up page, sound and the frame rate, and live previews of the LED floor and wall below it.
    /// Nothing of it reaches the LEDs.
    /// </summary>
    [RequireComponent(typeof(VenueConfig), typeof(SceneSwitcher), typeof(ScreenPreviews))]
    public sealed class OperatorConsole : MonoBehaviour
    {
        const int SortingOrder = 450;           // under the admin screen (470) and the F3 page (600)
        const float LayoutWidth = 1920f, SmallestScale = .55f, LargestScale = 1.5f;
        const float BarLayoutHeight = 64f, BarGap = 8f;
        const float ButtonTop = 6f, ButtonHeight = 32f, ButtonGap = 4f, GroupGap = 10f, StatusTop = 42f, StatusHeight = 20f;
        const float SceneButtonWidth = 120f, ButtonWidth = 84f, SmallButtonWidth = 60f;
        const int MostSceneButtons = 10;
        const int ButtonFontSize = 14, StatusFontSize = 15;
        const float VolumeStep = .1f;
        const float FpsSmoothing = .05f, StartFps = 60f, ShortestFrameSeconds = .0001f;
        const int CameraDepth = -62;            // behind everything else on that monitor
        static readonly Color BackColor = new Color(.03f, .035f, .05f);
        static readonly Color BarColor = new Color(.06f, .07f, .1f, .98f);
        static readonly Color ButtonColor = new Color(.16f, .18f, .24f);
        static readonly Color ButtonOnColor = new Color(.2f, .37f, 1f);
        static readonly Color StatusColor = new Color(.75f, .8f, .9f);

        readonly List<(Image image, Func<bool> isOn)> toggles = new();
        VenueConfig venue;
        SceneSwitcher scenes;
        ScreenPreviews previews;
        VenuePage page;
        AdminMenu admin;
        Canvas canvas;
        Camera backCamera;
        RectTransform bar;
        Text status;
        float fps = StartFps;

        /// <summary>
        /// Set by the admin screen while it covers this monitor: the bar and the previews are hidden (and the
        /// previews stop drawing). The console's camera keeps the monitor dark under it.
        /// </summary>
        public bool AdminCovering { get; set; }

        /// <summary>The height the bar takes at the top of the PC monitor in pixels (0 while hidden), for what is shown below it.</summary>
        public float BarHeight { get; private set; }

        void Awake()
        {
            venue = GetComponent<VenueConfig>();
            scenes = GetComponent<SceneSwitcher>();
            previews = GetComponent<ScreenPreviews>();
            page = GetComponent<VenuePage>();
            admin = GetComponent<AdminMenu>();
        }

        void Update()
        {
            fps = Mathf.Lerp(fps, 1f / Mathf.Max(ShortestFrameSeconds, Time.unscaledDeltaTime), FpsSmoothing);
            int display = venue.Roles.Pc;
            bool connected = venue.Roles.IsConnected(display);
            if (connected && !canvas) Build();
            if (!canvas) return;

            bool visible = connected && !AdminCovering;
            previews.Suspended = !visible;
            canvas.gameObject.SetActive(visible);
            backCamera.enabled = connected;
            BarHeight = 0f;
            if (!connected) return;
            backCamera.targetDisplay = canvas.targetDisplay = display - 1;
            if (!visible) return;

            // Fit the bar to the screen's width (a notebook screen is narrower than the layout).
            float width = Application.isEditor ? Screen.width : Display.displays[display - 1].renderingWidth;
            float scale = Mathf.Clamp(width / LayoutWidth, SmallestScale, LargestScale);
            bar.localScale = new Vector3(scale, scale, 1f);
            BarHeight = BarLayoutHeight * scale + BarGap;
            foreach (var (image, isOn) in toggles) image.color = isOn() ? ButtonOnColor : ButtonColor;
            status.text = $"{fps:0} fps   ·   {venue.FloorInputStatus}   ·   {DateTime.Now:HH:mm}";
        }

        void Build()
        {
            backCamera = new GameObject("Operator screen camera").AddComponent<Camera>();
            backCamera.transform.SetParent(transform, false);
            backCamera.clearFlags = CameraClearFlags.SolidColor;
            backCamera.backgroundColor = BackColor;
            backCamera.cullingMask = 0;
            backCamera.depth = CameraDepth;

            canvas = VenueUi.NewOverlay(transform, "Operator console", venue.Roles.Pc, SortingOrder);
            bar = VenueUi.NewBox(canvas.transform, "Bar", BarColor);
            VenueUi.Place(bar, 0f, 0f, LayoutWidth, BarLayoutHeight);

            float x = BarGap;
            AddButton("Admin", ButtonWidth, ref x, admin.ShowAdmin);
            x += GroupGap;
            for (int i = 0; i < scenes.Names.Count && i < MostSceneButtons; i++)
            {
                int place = i;
                AddButton(scenes.Names[place], SceneButtonWidth, ref x, () => scenes.SwitchTo(place), () => scenes.Current == place);
            }
            x += GroupGap;
            AddButton("Setup F3", ButtonWidth, ref x, page.Toggle, () => page.IsOpen);
            AddButton("Screens", ButtonWidth, ref x, () => previews.Wanted = !previews.Wanted, () => previews.Wanted);
            x += GroupGap;
            // Sound is kept in venue_config.json for the next start.
            AddButton("Mute", SmallButtonWidth, ref x, () => venue.SetMuted(!venue.Settings.muted), () => venue.Settings.muted);
            AddButton("Vol -", SmallButtonWidth, ref x, () => venue.SetVolume(venue.Settings.masterVolume - VolumeStep));
            AddButton("Vol +", SmallButtonWidth, ref x, () => venue.SetVolume(venue.Settings.masterVolume + VolumeStep));

            status = VenueUi.NewText(bar, "", StatusFontSize);
            status.color = StatusColor;
            VenueUi.Place(status.rectTransform, BarGap, StatusTop, LayoutWidth - BarGap * 2f, StatusHeight);
        }

        void AddButton(string label, float width, ref float x, Action click, Func<bool> isOn = null)
        {
            RectTransform box = VenueUi.NewBox(bar, "Button " + label, ButtonColor);
            VenueUi.Place(box, x, ButtonTop, width, ButtonHeight);
            Text words = VenueUi.NewText(box, label, ButtonFontSize);
            words.alignment = TextAnchor.MiddleCenter;
            VenueUi.Fill(words.rectTransform);
            box.gameObject.AddComponent<Button>().onClick.AddListener(() => click());
            if (isOn != null) toggles.Add((box.GetComponent<Image>(), isOn));
            x += width + ButtonGap;
        }
    }
}
