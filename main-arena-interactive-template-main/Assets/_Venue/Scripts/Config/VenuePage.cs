using System;
using System.Collections.Generic;
using System.Globalization;
using MoonCellLEDInput;
using UnityEngine;
using UnityEngine.UI;

namespace LedVenue
{
    /// <summary>
    /// The set-up page (F3): the screens, the LED sizes, the floor sensors and the show, all kept in
    /// venue_config.json. It shows on the PC monitor and on every screen with a picture, so whoever stands in front
    /// of an LED can read it; every copy edits the same settings.
    /// </summary>
    [RequireComponent(typeof(VenueConfig), typeof(ScreenIdentifier), typeof(OperatorConsole))]
    public sealed class VenuePage : MonoBehaviour
    {
        const int SortingOrder = 600;       // over the operator bar (450) and the admin screen (470)
        const float PanelWidth = 750f, PanelMargin = 10f;
        const float RowHeight = 28f, LabelWidth = 190f, ContentWidth = 700f, Indent = 8f;
        const float NoteHeight = 56f, HeaderHeight = 30f;
        const float RowsBottom = 86f, RowsTop = 40f, ButtonsY = 48f, ButtonHeight = 28f, ButtonGap = 8f;
        const float ToggleCharWidth = 7.2f, LabelCharWidth = 6.6f, TogglePadding = 26f;
        const float WheelSpeed = 40f;
        const int TitleSize = 15, HeaderSize = 14, TextSize = 13, SmallSize = 12;
        const float Wide = 200f, Medium = 70f, Narrow = 56f;    // field widths
        static readonly Color PanelColor = new Color(.04f, .05f, .08f, .97f);
        static readonly Color ButtonColor = new Color(.22f, .24f, .3f);
        static readonly Color OnColor = new Color(.2f, .45f, .9f);
        static readonly Color InputColor = new Color(.12f, .13f, .18f);
        static readonly Color ShadeColor = new Color(0f, 0f, 0f, .25f);
        static readonly Color HeaderColor = new Color(.55f, .75f, 1f);
        static readonly Color DimColor = new Color(.73f, .74f, .8f);

        /// <summary>One copy of the page on one display.</summary>
        sealed class Copy
        {
            public Canvas Canvas;
            public RectTransform Frame, Panel, Rows;
            public Text Status;
        }

        /// <summary>One value on a row: a text box, or a switch when <see cref="Flip"/> is set.</summary>
        sealed class Field
        {
            public string Label;
            public float Width;
            public Func<string> Get;
            public Action<string> Set;
            public Func<bool> IsOn;
            public Action Flip;
        }

        readonly Dictionary<int, Copy> copies = new();
        VenueConfig venue;
        ScreenIdentifier identifier;
        OperatorConsole console;
        RectTransform rows;         // the copy being filled
        float rowY;
        bool needsRefill;

        /// <summary>True while the page is up.</summary>
        public bool IsOpen { get; private set; }

        void Awake()
        {
            venue = GetComponent<VenueConfig>();
            identifier = GetComponent<ScreenIdentifier>();
            console = GetComponent<OperatorConsole>();
            venue.Applied += MarkForRefill;
        }

        void OnDestroy() => venue.Applied -= MarkForRefill;

        /// <summary>Opens or closes the page.</summary>
        public void Toggle()
        {
            IsOpen = !IsOpen;
            MarkForRefill();
        }

        void MarkForRefill() => needsRefill = true;

        void Update()
        {
            if (!IsOpen)
            {
                foreach (Copy copy in copies.Values) copy.Canvas.gameObject.SetActive(false);
                return;
            }
            bool hasPc = venue.Roles.IsConnected(venue.Roles.Pc);
            List<int> shownOn = PanelDisplays.All(hasPc ? venue.Roles.Pc : 1);
            foreach (int number in shownOn)
                if (!copies.ContainsKey(number)) { copies.Add(number, NewCopy(number)); needsRefill = true; }
            foreach (var (number, copy) in copies)
            {
                copy.Canvas.gameObject.SetActive(shownOn.Contains(number));
                PanelDisplays.Fit(copy.Frame, PanelDisplays.Area(number));
                float barHeight = hasPc && number == venue.Roles.Pc ? console.BarHeight : 0f;
                VenueUi.Anchor(copy.Panel, new Vector2(1f, 0f), Vector2.one,
                    new Vector2(-PanelWidth - PanelMargin, PanelMargin), new Vector2(-PanelMargin, -PanelMargin - barHeight));
                copy.Status.text = venue.Status + "\n" + venue.FloorInputStatus;
            }
            if (!needsRefill) return;
            needsRefill = false;
            foreach (Copy copy in copies.Values) FillRows(copy);
        }

        Copy NewCopy(int displayNumber)
        {
            var copy = new Copy { Canvas = VenueUi.NewOverlay(transform, $"Venue page (Display {displayNumber})", displayNumber, SortingOrder) };
            copy.Frame = new GameObject("Frame", typeof(RectTransform)).GetComponent<RectTransform>();
            copy.Frame.SetParent(copy.Canvas.transform, false);
            copy.Panel = VenueUi.NewBox(copy.Frame, "Panel", PanelColor);

            Text title = VenueUi.NewText(copy.Panel, "F3 · Venue set-up (this PC's venue_config.json)", TitleSize, FontStyle.Bold);
            VenueUi.Anchor(title.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(Indent, -RowsTop), new Vector2(-Indent, -Indent));

            RectTransform view = VenueUi.NewBox(copy.Panel, "Viewport", ShadeColor);
            view.gameObject.AddComponent<RectMask2D>();
            VenueUi.Anchor(view, Vector2.zero, Vector2.one, new Vector2(Indent, RowsBottom), new Vector2(-Indent, -RowsTop));
            copy.Rows = new GameObject("Rows", typeof(RectTransform)).GetComponent<RectTransform>();
            copy.Rows.SetParent(view, false);
            copy.Rows.anchorMin = new Vector2(0f, 1f);
            copy.Rows.anchorMax = Vector2.one;
            copy.Rows.pivot = new Vector2(.5f, 1f);
            var scroll = copy.Panel.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = view;
            scroll.content = copy.Rows;
            scroll.horizontal = false;
            scroll.scrollSensitivity = WheelSpeed;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            float x = Indent;
            AddButton(copy.Panel, "Apply", 90f, ref x, venue.Apply);
            AddButton(copy.Panel, "Save + apply", 120f, ref x, () => { venue.Apply(); venue.Save(); });
            AddButton(copy.Panel, "Reload file", 110f, ref x, () => { if (venue.Load()) venue.Apply(); });
            AddButton(copy.Panel, "Identify screens", 140f, ref x, identifier.Show);
            AddButton(copy.Panel, "Close (F3)", 110f, ref x, Toggle);
            copy.Status = VenueUi.NewText(copy.Panel, "", SmallSize);
            VenueUi.Anchor(copy.Status.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(Indent, Indent), new Vector2(-Indent, ButtonsY - Indent));
            return copy;
        }

        // ---------------------------------------------------------------- the settings, row by row
        void FillRows(Copy copy)
        {
            rows = copy.Rows;
            for (int i = rows.childCount - 1; i >= 0; i--) Destroy(rows.GetChild(i).gameObject);
            rowY = Indent;
            VenueSettings s = venue.Settings;
            LedInputConfigData input = s.floorSensors;

            Header("Screens  (game display numbers · 0 = none)");
            Note("Now: " + venue.Roles.Summary);
            Row("Display numbers", Number("PC / admin", Narrow, () => s.pcOut, v => s.pcOut = v), Number("LED floor", Narrow, () => s.floorOut, v => s.floorOut = v),
                Number("LED wall", Narrow, () => s.wallOut, v => s.wallOut = v), Number("Kiosk", Narrow, () => s.kioskOut, v => s.kioskOut = v));
            Note("These are the GAME's numbers, not the ones in Windows' Display settings: Display 1 is always the Windows main display. " +
                 "\"Identify screens\" shows each number on its own screen.");
            Row("Find screens by size", Switch("At every start (the numbers above are the fallback)", () => s.findScreensByResolution, v => s.findScreensByResolution = v));
            Row("LED floor pixels (0 = all)", Number("W", Medium, () => s.ledFloorW, v => s.ledFloorW = v), Number("H", Medium, () => s.ledFloorH, v => s.ledFloorH = v));
            Row("LED wall pixels (0 = all)", Number("W", Medium, () => s.ledWallW, v => s.ledWallW = v), Number("H", Medium, () => s.ledWallH, v => s.ledWallH = v));
            Row("PC monitor size", Number("W", Medium, () => s.pcScreenW, v => s.pcScreenW = v), Number("H", Medium, () => s.pcScreenH, v => s.pcScreenH = v));
            Row("Size Windows sees", Number("Floor W", Narrow, () => s.floorScreenW, v => s.floorScreenW = v), Number("H", Narrow, () => s.floorScreenH, v => s.floorScreenH = v),
                Number("Wall W", Narrow, () => s.wallScreenW, v => s.wallScreenW = v), Number("H", Narrow, () => s.wallScreenH, v => s.wallScreenH = v));
            Note("Only when an LED processor's input is bigger than its LED (0 = same as the LED pixels). Make the PC monitor the Windows " +
                 "main display, so the game's loading flash never lands on an LED.");
            Row("LED windows", Switch("Always on top of other programs (after a restart)", () => s.ledWindowsOnTop, v => s.ledWindowsOnTop = v));

            Header("LED floor");
            Row("Size in metres", Number("Width", Medium, () => s.floorWidth, v => s.floorWidth = v), Number("Depth", Medium, () => s.floorDepth, v => s.floorDepth = v));
            Row("Read from", Words("Auto / Udp / Bridge", Medium, () => input.inputSource.ToString(), v => { if (Enum.TryParse(v.Trim(), true, out LedInputSource source)) input.inputSource = source; }),
                Number("UDP port", Medium, () => input.port, v => input.port = v));
            Row("Floor Bridge", Words("Address", Wide, () => input.bridgeUrl, v => input.bridgeUrl = v));
            Row("Sensor grid", Number("Columns", Medium, () => input.gridCols, v => input.gridCols = v), Number("Rows", Medium, () => input.gridRows, v => input.gridRows = v));
            Row("Controller image offset", Number("X px", Medium, () => input.imageOffsetX, v => input.imageOffsetX = v), Number("Y px", Medium, () => input.imageOffsetY, v => input.imageOffsetY = v));
            Row("Steps in the wrong place?", Switch("Swap X/Y", () => input.swapAxes, v => input.swapAxes = v),
                Switch("Flip X", () => input.invertX, v => input.invertX = v), Switch("Flip Y", () => input.invertY, v => input.invertY = v));
            Row("Mute stuck sensors", Switch("On", () => input.blockStuckSensors, v => input.blockStuckSensors = v),
                Number("after seconds held", Medium, () => input.holdToBlockDuration, v => input.holdToBlockDuration = v));
            Note("Auto reads the Fortal Floor Bridge while it runs, otherwise the UDP port. Changing source, port or image offset needs a restart. " +
                 "The line at the bottom counts presses: 0 while someone steps means another program holds the port, or the floor sends elsewhere.");

            Header("Show");
            Row("Each scene stays", Number("Minutes (0 = only by hand)", Medium, () => s.sceneMinutes, v => s.sceneMinutes = v));
            Row("Sound", Number("Volume 0-1", Medium, () => s.masterVolume, v => s.masterVolume = v), Switch("Mute", () => s.muted, v => s.muted = v));
            rows.sizeDelta = new Vector2(0f, rowY + Indent);
        }

        static Field Number(string label, float width, Func<int> get, Action<int> set) => Words(label, width,
            () => get().ToString(CultureInfo.InvariantCulture),
            text => { if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)) set(value); });

        static Field Number(string label, float width, Func<float> get, Action<float> set) => Words(label, width,
            () => get().ToString("0.###", CultureInfo.InvariantCulture),
            text => { if (float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float value)) set(value); });

        static Field Words(string label, float width, Func<string> get, Action<string> set) =>
            new Field { Label = label, Width = width, Get = get, Set = set };

        static Field Switch(string label, Func<bool> isOn, Action<bool> set) =>
            new Field { Label = label, IsOn = isOn, Flip = () => set(!isOn()) };

        // ---------------------------------------------------------------- parts
        void Header(string words)
        {
            Text text = VenueUi.NewText(rows, words, HeaderSize, FontStyle.Bold);
            text.color = HeaderColor;
            VenueUi.Place(text.rectTransform, Indent, rowY + Indent, ContentWidth, HeaderHeight);
            rowY += HeaderHeight;
        }

        void Note(string words)
        {
            Text text = VenueUi.NewText(rows, words, SmallSize, FontStyle.Italic);
            text.color = DimColor;
            VenueUi.Place(text.rectTransform, Indent, rowY + Indent, ContentWidth, NoteHeight - Indent);
            rowY += NoteHeight;
        }

        void Row(string label, params Field[] fields)
        {
            Text name = VenueUi.NewText(rows, label, TextSize);
            name.alignment = TextAnchor.MiddleLeft;
            VenueUi.Place(name.rectTransform, Indent, rowY, LabelWidth, RowHeight);
            float x = Indent + LabelWidth;
            foreach (Field field in fields) x += field.Flip != null ? AddSwitch(field, x) : AddTextBox(field, x);
            rowY += RowHeight;
        }

        float AddSwitch(Field field, float x)
        {
            bool isOn = field.IsOn();
            float width = TogglePadding + field.Label.Length * ToggleCharWidth;
            RectTransform box = VenueUi.NewBox(rows, "Switch " + field.Label, isOn ? OnColor : ButtonColor);
            VenueUi.Place(box, x, rowY + 2f, width, RowHeight - 4f);
            AddCentredWords(box, (isOn ? "[x] " : "[  ] ") + field.Label, SmallSize);
            box.gameObject.AddComponent<Button>().onClick.AddListener(() => { field.Flip(); MarkForRefill(); });
            return width + ButtonGap;
        }

        float AddTextBox(Field field, float x)
        {
            float labelWidth = Indent + field.Label.Length * LabelCharWidth;
            Text label = VenueUi.NewText(rows, field.Label, SmallSize);
            label.color = DimColor;
            label.alignment = TextAnchor.MiddleLeft;
            VenueUi.Place(label.rectTransform, x, rowY, labelWidth, RowHeight);

            RectTransform box = VenueUi.NewBox(rows, "Input " + field.Label, InputColor);
            VenueUi.Place(box, x + labelWidth, rowY + 2f, field.Width, RowHeight - 4f);
            Text words = VenueUi.NewText(box, "", TextSize);
            words.supportRichText = false;
            words.alignment = TextAnchor.MiddleLeft;
            VenueUi.Anchor(words.rectTransform, Vector2.zero, Vector2.one, new Vector2(5f, 0f), new Vector2(-5f, 0f));
            var input = box.gameObject.AddComponent<InputField>();
            input.textComponent = words;
            input.text = field.Get();
            input.onEndEdit.AddListener(text => { field.Set(text); MarkForRefill(); });
            return labelWidth + field.Width + ButtonGap;
        }

        static void AddButton(RectTransform panel, string label, float width, ref float x, Action click)
        {
            RectTransform box = VenueUi.NewBox(panel, "Button " + label, ButtonColor);
            VenueUi.Anchor(box, Vector2.zero, Vector2.zero, new Vector2(x, ButtonsY), new Vector2(x + width, ButtonsY + ButtonHeight));
            AddCentredWords(box, label, TextSize);
            box.gameObject.AddComponent<Button>().onClick.AddListener(() => click());
            x += width + ButtonGap;
        }

        static void AddCentredWords(RectTransform box, string words, int size)
        {
            Text text = VenueUi.NewText(box, words, size);
            text.alignment = TextAnchor.MiddleCenter;
            VenueUi.Fill(text.rectTransform);
        }
    }
}
