using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace LedVenue
{
    /// <summary>
    /// Small live copies of the LED floor and the LED wall under the operator bar, so whoever runs the show sees every
    /// screen from the PC. Each LED camera is copied every frame into a second camera that draws into a small picture.
    /// </summary>
    [RequireComponent(typeof(VenueDisplays), typeof(VenueConfig), typeof(FloorStage))]
    public sealed class ScreenPreviews : MonoBehaviour
    {
        const int HiddenDisplay = 7;        // a display no venue has: the copies only draw into their pictures
        const float LabelHeight = 22f, Gap = 12f, FrameWidth = 2f;
        const int LabelFontSize = 15;

        /// <summary>The previews are wanted (the bar's "Screens" button).</summary>
        public bool Wanted { get; set; } = true;

        /// <summary>True while the admin screen covers the operator monitor: nothing is drawn, <see cref="Wanted"/> is kept.</summary>
        public bool Suspended { get; set; }
        [Tooltip("Width of each preview picture in pixels.")]
        [SerializeField, Range(64, 4096)] int previewWidth = 1600;

        VenueDisplays displays;
        VenueConfig venue;
        FloorStage stage;
        OperatorConsole console;
        Canvas canvas;
        RectTransform root;
        Slot floor, wall;

        class Slot
        {
            public string title;
            public Camera copy;
            public RenderTexture texture;
            public RawImage image;
            public Text label;
            public RectTransform frame;
        }

        void Awake()
        {
            displays = GetComponent<VenueDisplays>();
            venue = GetComponent<VenueConfig>();
            stage = GetComponent<FloorStage>();
            console = GetComponent<OperatorConsole>();
        }

        void LateUpdate()
        {
            ScreenRoles roles = venue.Roles;
            bool on = Wanted && !Suspended && roles.IsConnected(roles.Pc);
            if (on && !canvas) Build();
            SetActive(on);
            if (!on) return;
            canvas.targetDisplay = roles.Pc - 1;
            Fill(floor, stage.FloorCamera, displays.FloorPixels, Title("FLOOR", roles, roles.Floor));
            Fill(wall, stage.WallCamera, displays.WallPixels, Title("WALL", roles, roles.Wall));
            Layout(roles.Pc);
        }

        static string Title(string what, ScreenRoles roles, int number) =>
            roles.IsConnected(number) ? $"{what} · Display {number}" : $"{what} · not connected";

        void SetActive(bool on)
        {
            if (canvas && canvas.gameObject.activeSelf != on) canvas.gameObject.SetActive(on);
            foreach (var s in new[] { floor, wall })
                if (s != null && s.copy) s.copy.enabled = on;
        }

        // Copies the LED camera's view into the slot's own camera and picture.
        void Fill(Slot s, Camera source, Vector2Int ledPixels, string title)
        {
            s.label.text = title;
            float aspect = ledPixels.x > 0 && ledPixels.y > 0 ? ledPixels.x / (float)ledPixels.y : source.aspect;
            int w = previewWidth;
            int h = Mathf.Clamp(Mathf.RoundToInt(w / Mathf.Max(aspect, .1f)), 16, 4096);
            if (!s.texture || s.texture.width != w || s.texture.height != h)
            {
                if (s.texture) { s.texture.Release(); Destroy(s.texture); }
                s.texture = new RenderTexture(w, h, 24) { name = "Preview " + s.title };
                s.texture.Create();
            }
            if (!s.copy)
            {
                s.copy = new GameObject("Preview camera " + s.title).AddComponent<Camera>();
                s.copy.transform.SetParent(transform, false);
            }
            var keepTexture = s.texture;
            s.copy.CopyFrom(source);
            s.copy.projectionMatrix = source.projectionMatrix;   // the floor's custom fit, the wall's lens
            s.copy.targetTexture = keepTexture;
            s.copy.rect = new Rect(0, 0, 1, 1);
            s.copy.targetDisplay = HiddenDisplay;
            s.copy.depth = source.depth - 5;
            s.copy.enabled = true;
            var from = source.GetUniversalAdditionalCameraData();
            var to = s.copy.GetUniversalAdditionalCameraData();
            if (from && to)
            {
                to.renderPostProcessing = from.renderPostProcessing;
                to.antialiasing = from.antialiasing;
                to.volumeLayerMask = from.volumeLayerMask;
                to.volumeTrigger = source.transform;
                to.renderShadows = from.renderShadows;
            }
            s.image.texture = s.texture; s.image.color = Color.white;
        }

        // Wall over floor, as they stand in the room, both as large as fits and keeping their shapes.
        void Layout(int target)
        {
            bool isEditor = Application.isEditor;
            float screenWidth = isEditor ? Screen.width : Display.displays[target - 1].renderingWidth;
            float screenHeight = isEditor ? Screen.height : Display.displays[target - 1].renderingHeight;
            float top = console.BarHeight + Gap, width = screenWidth - Gap * 2f;
            float floorAspect = floor.texture.width / (float)floor.texture.height;
            float wallAspect = wall.texture.width / (float)wall.texture.height;
            float room = screenHeight - top - Gap * 2f - LabelHeight * 2f;
            float shrink = Mathf.Min(1f, room / (width / floorAspect + width / wallAspect));
            float w = width * shrink, x = (screenWidth - w) * .5f;
            float wallHeight = w / wallAspect;
            Place(wall, x, top, w, wallHeight);
            Place(floor, x, top + LabelHeight + wallHeight + Gap, w, w / floorAspect);
        }

        static void Place(Slot s, float x, float y, float w, float h)
        {
            s.label.rectTransform.anchoredPosition = new Vector2(x, -y);
            s.label.rectTransform.sizeDelta = new Vector2(w, LabelHeight);
            s.frame.anchoredPosition = new Vector2(x - FrameWidth, -(y + LabelHeight) + FrameWidth);
            s.frame.sizeDelta = new Vector2(w + FrameWidth * 2f, h + FrameWidth * 2f);
            s.image.rectTransform.anchoredPosition = new Vector2(x, -(y + LabelHeight));
            s.image.rectTransform.sizeDelta = new Vector2(w, h);
        }

        void Build()
        {
            var go = new GameObject("Screen previews", typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 440;    // under the control bar (450) and the F3 page
            root = go.GetComponent<RectTransform>();
            floor = NewSlot("floor");
            wall = NewSlot("wall");
        }

        Slot NewSlot(string title)
        {
            var s = new Slot { title = title };
            s.frame = MakeGraphic<Image>("Frame " + title).rectTransform;
            s.frame.GetComponent<Image>().color = new Color(.2f, .37f, 1f, .6f);
            s.image = MakeGraphic<RawImage>("Picture " + title);
            s.label = MakeGraphic<Text>("Label " + title);
            s.label.font = VenueUi.Font; s.label.fontSize = LabelFontSize; s.label.color = new Color(.75f, .8f, .9f); s.label.alignment = TextAnchor.LowerLeft;
            return s;
        }

        T MakeGraphic<T>(string name) where T : Graphic
        {
            var g = new GameObject(name, typeof(RectTransform), typeof(T)).GetComponent<T>();
            var rt = g.rectTransform; rt.SetParent(root, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
            g.raycastTarget = false;
            return g;
        }

        void OnDestroy()
        {
            foreach (var s in new[] { floor, wall })
            {
                if (s == null) continue;
                if (s.copy) Destroy(s.copy.gameObject);
                if (s.texture) { s.texture.Release(); Destroy(s.texture); }
            }
        }
    }
}
