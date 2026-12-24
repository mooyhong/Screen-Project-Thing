using UnityEngine;

namespace MoonCellLEDInput
{
    /// <summary>
    /// On-disk configuration for <see cref="LedInputSystem"/>. Mirrors the fields exposed
    /// in its Inspector (minus the UnityEvents, which stay scene-wired) so an installation
    /// can be re-tuned by editing <c>Settings/LedInputConfig.json</c> instead of rebuilding.
    ///
    /// Loaded and saved by <see cref="LedInputConfigManager"/>. Field names double as the
    /// JSON keys, so keep them stable. Defaults here match <see cref="LedInputSystem"/>'s
    /// Inspector defaults, so a freshly generated file reproduces the shipped behaviour.
    /// </summary>
    [System.Serializable]
    public class LedInputConfigData
    {
        [Header("Network")]
        [Tooltip("Auto: the Fortal Floor Bridge when it runs, else the UDP port. Udp / Bridge: only that one.")]
        public LedInputSource inputSource = LedInputSource.Auto;

        [Tooltip("UDP port the controller streams to.")]
        public int port = 20001;

        [Tooltip("The Fortal Floor Bridge's WebSocket.")]
        public string bridgeUrl = FloorBridgeClient.DefaultUrl;

        [Tooltip("Drop packets older than this before firing events (seconds). 0 = accept any age.")]
        public float maxFrameAge = 0.2f;

        [Tooltip("Discard the whole backlog when the app regains focus or unpauses.")]
        public bool flushOnFocusRegained = true;

        [Header("Controller image offset (px)")]
        [Tooltip("MUST match the controller's Touch Configuration ▸ Image offset X.")]
        public int imageOffsetX = 0;

        [Tooltip("MUST match Touch Configuration ▸ Image offset Y.")]
        public int imageOffsetY = 0;

        [Header("Grid size (in sensor cells)")]
        [Tooltip("Floor width in cells = screen columns × 4. 22 × 4 = 88.")]
        public int gridCols = 88;

        [Tooltip("Floor height in cells = screen rows × 16. 5 × 16 = 80.")]
        public int gridRows = 80;

        [Header("Stuck-sensor blocking")]
        [Tooltip("Temporarily mute a cell that reports a press for longer than any real step lasts.")]
        public bool blockStuckSensors = true;

        [Tooltip("Seconds a cell must report continuously before it is muted.")]
        public float holdToBlockDuration = 3f;

        [Tooltip("Seconds of silence a muted cell needs before it is let back in.")]
        public float releaseToUnblockDuration = 1f;

        [Tooltip("Longest gap between two reports still counted as one continuous hold. Must exceed the floor's repeat interval.")]
        public float holdGapTolerance = 0.3f;

        [Tooltip("Log a line whenever a cell is muted or let back in.")]
        public bool logBlocking = true;

        [Header("Bad-sensor marking")]
        [Tooltip("Run a bad-sensor check automatically on Start. Clear the floor of feet " +
                 "before launch — every cell that reports during the check window is marked " +
                 "bad and ignored for the session.")]
        public bool detectBadSensor = false;

        [Tooltip("Length in seconds of the Start-up bad-sensor check window. Also the " +
                 "default for BeginBadSensorCheck() called with no argument.")]
        public float badSensorDetectionDuration = 2f;

        [Tooltip("Log a line whenever a cell is marked bad or cleared.")]
        public bool logBadSensors = true;

        [Header("Layout")]
        [Tooltip("File name (in this same Settings folder) of the screen-map JSON, e.g. " +
                 "\"LedScreenMap.json\". Blank = no remap (identity). The map lives in its own " +
                 "file so it can be swapped or version-controlled without touching this config; " +
                 "load it via LedInputConfigManager.GetScreenMapData().")]
        public string screenMapFile = "";

        [Header("Orientation")]
        [Tooltip("Swap columns and rows — use if the floor reads rotated 90°.")]
        public bool swapAxes = false;
        public bool invertX = false;
        public bool invertY = false;

        [Header("Screen conversion")]
        [Tooltip("Display whose resolution OnScreenSensorPress maps onto. 0 = Display 1, …")]
        public int targetDisplay = 1;
    }
}
