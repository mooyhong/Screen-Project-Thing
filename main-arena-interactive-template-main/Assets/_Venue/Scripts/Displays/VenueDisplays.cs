using UnityEngine;

namespace LedVenue
{
    /// <summary>
    /// Sends the floor camera, the wall camera and the kiosk to their displays, draws each LED picture on exactly the
    /// LED's own pixels, and keeps the whole floor on the LED floor whatever its shape.
    /// </summary>
    [RequireComponent(typeof(FloorStage))]
    public sealed class VenueDisplays : MonoBehaviour
    {
        const float Half = .5f;
        const float SmallestShare = .0001f;
        const float SmallestOutputPixels = 2f;
        static readonly Rect WholeOutput = new Rect(0f, 0f, 1f, 1f);

        [Tooltip("The extra screen for your own picture or video. It is hidden while the F3 page gives it no display.")]
        [SerializeField] KioskScreen kiosk;

        FloorStage stage;
        Vector2Int floorPixels, wallPixels;

        /// <summary>The LED floor's own pixels (zero = the whole output).</summary>
        public Vector2Int FloorPixels => floorPixels;

        /// <summary>The LED wall's own pixels (zero = the whole output).</summary>
        public Vector2Int WallPixels => wallPixels;

        void Awake() => stage = GetComponent<FloorStage>();

        /// <summary>Puts every picture on its display.</summary>
        public void Apply(ScreenRoles roles, Vector2Int ledFloorPixels, Vector2Int ledWallPixels)
        {
            floorPixels = ledFloorPixels;
            wallPixels = ledWallPixels;
            ActiveDisplays.Activate(roles.Highest);
            Send(stage.FloorCamera, roles, roles.Floor);
            Send(stage.WallCamera, roles, roles.Wall);
            bool showKiosk = roles.IsConnected(roles.Kiosk);
            if (showKiosk) kiosk.SetDisplay(roles.Kiosk);
            kiosk.SetShown(showKiosk);
            FitCameras();
        }

        // Every frame: an output's size is only right once its window is open, and Game views can be resized.
        void LateUpdate() => FitCameras();

        static void Send(Camera camera, ScreenRoles roles, int displayNumber)
        {
            camera.enabled = roles.IsConnected(displayNumber);
            if (camera.enabled) camera.targetDisplay = displayNumber - 1;
        }

        void FitCameras()
        {
            Camera floor = stage.FloorCamera;
            Vector2 half = stage.Size * Half;
            floor.rect = LedRect(floor, floorPixels);
            floor.orthographicSize = half.y;
            // Exactly the floor's metres on exactly the LED, even when the two shapes differ a little.
            floor.projectionMatrix = Matrix4x4.Ortho(-half.x, half.x, -half.y, half.y, floor.nearClipPlane, floor.farClipPlane);

            Camera wall = stage.WallCamera;
            wall.rect = LedRect(wall, wallPixels);
            if (wallPixels.x > 0 && wallPixels.y > 0) wall.aspect = wallPixels.x / (float)wallPixels.y;
            else wall.ResetAspect();
        }

        // The part of the output an LED of `pixels` shows: one output pixel per LED pixel from the top-left corner,
        // where LED processors start reading; scaled down (same shape) when the output is smaller than the LED.
        static Rect LedRect(Camera camera, Vector2Int pixels)
        {
            if (pixels.x <= 0 || pixels.y <= 0) return WholeOutput;
            float outputWidth = camera.pixelWidth / Mathf.Max(SmallestShare, camera.rect.width);
            float outputHeight = camera.pixelHeight / Mathf.Max(SmallestShare, camera.rect.height);
            if (outputWidth < SmallestOutputPixels || outputHeight < SmallestOutputPixels) return WholeOutput;
            float scale = Mathf.Min(1f, outputWidth / pixels.x, outputHeight / pixels.y);
            float width = Mathf.Clamp01(Mathf.Round(pixels.x * scale) / outputWidth);
            float height = Mathf.Clamp01(Mathf.Round(pixels.y * scale) / outputHeight);
            return new Rect(0f, 1f - height, width, height);
        }
    }
}
