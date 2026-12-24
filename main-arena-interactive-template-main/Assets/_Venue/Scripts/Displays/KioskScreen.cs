using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace LedVenue
{
    // The kiosk screen: an extra monitor that shows your own picture or video, looping. The F3 page gives it a display.
    // Assign an Image, a Video Clip, or a video file name in StreamingAssets in the Inspector.
    // If several are set, the video wins. With nothing assigned the screen stays the background colour.
    [DisallowMultipleComponent]
    public class KioskScreen : MonoBehaviour
    {
        public enum Fit { FitInside, FillAndCrop, Stretch }

        [Header("Screen")]
        public Color background = Color.black;
        public Fit fit = Fit.FitInside;

        [Header("Content (the video is used if both are set)")]
        public Texture image;
        public VideoClip videoClip;
        [Tooltip("Optional: a video file placed in Assets/StreamingAssets, e.g. \"kiosk.mp4\". Used when no Video Clip is assigned. Easy to swap after a build.")]
        public string streamingVideoFile = "";
        [Tooltip("Play the video's own sound. Off by default so it does not mix with the game audio.")]
        public bool playVideoSound;

        int display = 1;
        Camera screenCamera;
        RawImage picture;
        AspectRatioFitter fitter;
        VideoPlayer player;
        RenderTexture videoTexture;
        Canvas canvas;
        bool shown = true;

        // Move the kiosk to another monitor (1 = Display 1).
        public void SetDisplay(int number)
        {
            display = Mathf.Max(1, number);
            if (screenCamera) screenCamera.targetDisplay = display - 1;
            if (canvas) canvas.targetDisplay = display - 1;
        }

        // Hidden while the venue has no kiosk screen.
        public void SetShown(bool on)
        {
            shown = on;
            if (screenCamera) screenCamera.enabled = on;
            if (canvas) canvas.enabled = on;
            if (player) { if (on) player.Play(); else player.Pause(); }
        }

        void Start() { Build(); Show(); SetShown(shown); }

        void Build()
        {
            int target = Mathf.Max(0, display - 1);
            // A camera of its own so the display is driven even with nothing on it.
            screenCamera = new GameObject("Kiosk camera").AddComponent<Camera>();
            screenCamera.transform.SetParent(transform, false);
            screenCamera.targetDisplay = target;
            screenCamera.clearFlags = CameraClearFlags.SolidColor;
            screenCamera.backgroundColor = background;
            screenCamera.cullingMask = 0;
            screenCamera.depth = -50;
            screenCamera.orthographic = true;

            var canvasObject = new GameObject("Kiosk canvas", typeof(Canvas), typeof(CanvasScaler));
            canvasObject.transform.SetParent(transform, false);
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.targetDisplay = target;
            canvas.sortingOrder = 100;

            var pictureObject = new GameObject("Kiosk picture", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
            pictureObject.transform.SetParent(canvasObject.transform, false);
            var rect = pictureObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            picture = pictureObject.GetComponent<RawImage>();
            picture.color = Color.white;
            picture.enabled = false;
            fitter = pictureObject.GetComponent<AspectRatioFitter>();
        }

        void Show()
        {
            string url = string.IsNullOrWhiteSpace(streamingVideoFile) ? "" : System.IO.Path.Combine(Application.streamingAssetsPath, streamingVideoFile.Trim());
            if (videoClip || url.Length > 0)
            {
                player = gameObject.AddComponent<VideoPlayer>();
                player.playOnAwake = false;
                player.isLooping = true;
                player.renderMode = VideoRenderMode.RenderTexture;
                player.audioOutputMode = playVideoSound ? VideoAudioOutputMode.Direct : VideoAudioOutputMode.None;
                if (videoClip) player.clip = videoClip; else { player.source = VideoSource.Url; player.url = url; }
                player.prepareCompleted += OnVideoReady;
                player.errorReceived += (source, message) => Debug.LogWarning("[KioskScreen] Video could not play: " + message);
                player.Prepare();
            }
            else if (image)
            {
                ShowTexture(image, image.width, image.height);
            }
        }

        void OnVideoReady(VideoPlayer source)
        {
            int width = (int)Mathf.Max(16, source.width), height = (int)Mathf.Max(16, source.height);
            videoTexture = new RenderTexture(width, height, 0) { name = "Kiosk video" };
            source.targetTexture = videoTexture;
            ShowTexture(videoTexture, width, height);
            if (shown) source.Play();
        }

        void ShowTexture(Texture texture, int width, int height)
        {
            picture.texture = texture;
            picture.enabled = true;
            fitter.aspectRatio = width / (float)Mathf.Max(1, height);
            fitter.aspectMode = fit == Fit.FitInside ? AspectRatioFitter.AspectMode.FitInParent
                              : fit == Fit.FillAndCrop ? AspectRatioFitter.AspectMode.EnvelopeParent
                              : AspectRatioFitter.AspectMode.None;
        }

        void OnDestroy()
        {
            if (player) player.Stop();
            if (videoTexture) { videoTexture.Release(); Destroy(videoTexture); }
        }
    }
}
