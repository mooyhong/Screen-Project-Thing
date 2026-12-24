using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace MoonCellLEDInput
{

    /// <summary>
    /// The LED floor as an input device. Drop on a GameObject, hook the events in
    /// the Inspector (or via <c>AddListener</c>), press Play — no visualiser needed.
    ///
    /// Events are a straight pass-through of the sensor stream: the floor repeats
    /// every blocked sensor a few times per second until the foot lifts, and each
    /// repeat fires the events again. There is no release packet and no held-state
    /// tracking here — debounce or accumulate in game code where the design lives.
    ///
    /// Only fresh packets fire: anything older than <c>Max Frame Age</c> is dropped
    /// unread, because with no release packet a late frame is indistinguishable from
    /// a press. See <see cref="UdpSampleReceiver.TryDequeue(out LedFrame, float)"/>.
    ///
    /// A cell that reports for longer than any real step lasts is temporarily muted —
    /// see <see cref="StuckSensorBlocker"/> and the Stuck-sensor blocking settings.
    ///
    /// <see cref="OnRawSensorPress"/> carries the 0-based (column, row) floor cell —
    /// the same cells the probe lights yellow. <see cref="OnScreenSensorPress"/>
    /// carries the cell centre converted to screen pixels (Unity convention, origin
    /// bottom-left), ready for <c>Camera.ScreenPointToRay</c> or UI hit-testing.
    ///
    /// This is the only component that opens a socket. <see cref="LedSensorProbe"/>
    /// draws from these events, so the two belong in the same scene; what still
    /// fights over the port is the vendor FloorLED app, which must be closed.
    ///
    /// The Fortal Floor Bridge also owns the floor's UDP port. With
    /// <see cref="LedInputSource.Auto"/> (the default) this component reads the floor
    /// through the bridge's WebSocket whenever the bridge runs, and binds the UDP port
    /// itself only while it doesn't — see <see cref="LedFrameSourceSelector"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public class LedInputSystem : MonoBehaviour
    {
        /// <summary>Sensor event carrying a 0-based floor cell (column, row).</summary>
        [Serializable] public class RawSensorEvent : UnityEvent<int, int> { }

        /// <summary>Sensor event carrying a screen-pixel position (x, y).</summary>
        [Serializable] public class ScreenSensorEvent : UnityEvent<float, float> { }

        // A fallback only: a missing bridge is normally detected within one connect timeout. Long enough
        // to outlast the hitch of entering Play mode / loading the scene, which counts as unscaled time.
        const float DefaultBridgeProbeSeconds = 5f;

        [Header("Network")]
        [Tooltip("Where the floor is read from. Auto: the Fortal Floor Bridge when it runs, " +
                 "else the UDP port below (closed again whenever the bridge comes up). " +
                 "Udp: only the port. Bridge: only the bridge's WebSocket.")]
        [SerializeField] LedInputSource inputSource = LedInputSource.Auto;

        [Tooltip("UDP port the controller streams to.")]
        [SerializeField, Min(1)] int port = 20001;

        [Tooltip("The Fortal Floor Bridge's WebSocket. Its own settings page (same address " +
                 "over http) holds its UDP port and image offset.")]
        [SerializeField] string bridgeUrl = FloorBridgeClient.DefaultUrl;

        [Tooltip("Seconds between re-sends of every held cell while reading the bridge, " +
                 "which reports a press only once. Matches the raw floor's ~6 Hz repeat; " +
                 "MUST stay under Hold Gap Tolerance.")]
        [SerializeField, Min(0.02f)] float bridgeRepeatInterval = FloorBridgeClient.DefaultRepeatIntervalSeconds;

        [Tooltip("Auto only: longest wait for the bridge at start before binding the UDP port.")]
        [SerializeField, Min(0f)] float bridgeProbeSeconds = DefaultBridgeProbeSeconds;

        [Tooltip("Drop packets older than this before firing events (seconds). The floor " +
                 "sends no release packet, so a frame delivered late reads as a press " +
                 "nobody is making — the classic symptom is minutes of events from cells " +
                 "the vendor FloorLED app shows as unpressed, replayed after Unity stopped " +
                 "reading (lost focus, paused Editor, long load). ~0.2 s keeps a 6 Hz " +
                 "stream intact. 0 = accept any age.")]
        [SerializeField, Min(0f)] float maxFrameAge = 0.2f;

        [Tooltip("Discard the whole backlog when the app regains focus or unpauses, " +
                 "instead of feeding it through the age filter one frame at a time.")]
        [SerializeField] bool flushOnFocusRegained = true;

        [Header("Controller image offset (px)")]
        [Tooltip("MUST match the controller's Touch Configuration ▸ Image offset X. " +
                 "The controller reports coordinates in its image space, offset included " +
                 "— e.g. offset 1920 shifts every column by 1920/32 = 60. 0 when the LED " +
                 "image starts at the desktop origin.")]
        [SerializeField, Min(0)] int imageOffsetX = 0;
        [Tooltip("MUST match Touch Configuration ▸ Image offset Y. Rows shift by offsetY/16.")]
        [SerializeField, Min(0)] int imageOffsetY = 0;

        [Header("Grid size (in sensor cells)")]
        [Tooltip("Floor width in cells = screen columns × 4. 22 × 4 = 88.")]
        [SerializeField, Min(1)] int gridCols = 88;
        [Tooltip("Floor height in cells = screen rows × 16. 5 × 16 = 80.")]
        [SerializeField, Min(1)] int gridRows = 80;

        [Header("Stuck-sensor blocking")]
        [Tooltip("Temporarily mute a cell that reports a press for longer than any real " +
                 "step lasts — debris, water, a dropped bag, or a hardware threshold set " +
                 "too low. The mute lifts on its own once the cell goes quiet.\n\n" +
                 "Recommended when this is on: set Debugging mode (调试模式) to ON in " +
                 "FloorScreenCfg ▸ Box Configuration, so the controller and this component " +
                 "aren't both muting cells.")]
        [SerializeField] bool blockStuckSensors = true;

        [Tooltip("Seconds a cell must report continuously before it is muted. Keep it well " +
                 "above the longest deliberate stand on one cell. 0 mutes on the second report.")]
        [SerializeField, Min(0f)] float holdToBlockDuration = 3f;

        [Tooltip("Seconds of silence a muted cell needs before it is let back in.")]
        [SerializeField, Min(0f)] float releaseToUnblockDuration = 1f;

        [Tooltip("Longest gap between two reports still counted as one continuous hold. " +
                 "The floor blinks each held sensor every ~10–170 ms and sends no release " +
                 "packet, so this is what bridges the blink. MUST exceed the floor's repeat " +
                 "interval: at 6 Hz the gap is 0.167 s, so 0.15 would break every hold apart " +
                 "and mute nothing, ever. Raising it past ~0.4 s starts merging rapid " +
                 "repeated stepping on one cell into a single hold.")]
        [SerializeField, Min(0f)] float holdGapTolerance = 0.3f;

        [Tooltip("Log a line whenever a cell is muted or let back in.")]
        [SerializeField] bool logBlocking = true;

        [Header("Bad-sensor marking")]
        [Tooltip("Run a bad-sensor check automatically on Start. Clear the floor of feet " +
                 "before launch — every cell that reports during the check window is marked " +
                 "bad and ignored for the session. Meant for hold-position games where a " +
                 "real foot and a misfiring sensor both stay down for minutes, so stuck-" +
                 "sensor muting cannot tell them apart.")]
        [SerializeField] bool detectBadSensor = false;

        [Tooltip("Length in seconds of the bad-sensor check window — the one run on Start " +
                 "when Detect Bad Sensor is on, and the default for BeginBadSensorCheck() " +
                 "called with no argument. Every cell that reports inside the window is " +
                 "marked bad and ignored from then on; unlike stuck-sensor muting, a bad " +
                 "cell does not come back on its own.")]
        [SerializeField, Min(0f)] float badSensorDetectionDuration = 2f;

        [Tooltip("Log a line whenever a cell is marked bad or cleared.")]
        [SerializeField] bool logBadSensors = true;

        [Header("Layout")]
        [Tooltip("Optional screen remap for when the physical layout differs from what " +
                 "the controller reports. Empty = identity.")]
        [SerializeField] LedScreenMap screenMap;

        [Header("Orientation")]
        [Tooltip("Swap columns and rows — use if the floor reads rotated 90°.")]
        [SerializeField] bool swapAxes = false;
        [SerializeField] bool invertX = false;
        [SerializeField] bool invertY = false;

        [Header("Screen conversion")]
        [Tooltip("Display whose resolution OnScreenSensorPress maps onto. 0 = Display 1, …")]
        [SerializeField, Min(0)] int targetDisplay = 1;
        [Tooltip("Actual floor UI canvas. Its pixel rectangle takes priority over the focused Editor Game View.")]
        [SerializeField] Canvas coordinateCanvas;
        public Canvas CoordinateCanvas => coordinateCanvas;

        public void UseCoordinateCanvas(Canvas canvas)
        {
            if (!canvas) return;
            var root = canvas.rootCanvas;
            if (root.targetDisplay == targetDisplay && root.renderMode != RenderMode.WorldSpace)
                coordinateCanvas = root;
        }

        [Header("Events")]
        [SerializeField] RawSensorEvent onRawSensorPress = new RawSensorEvent();
        [SerializeField] ScreenSensorEvent onScreenSensorPress = new ScreenSensorEvent();

        LedFrameSourceSelector _sources;
        string _sourceDescription = "not started";
        bool _startupBadSensorCheckDone;
        readonly StuckSensorBlocker _blocker = new StuckSensorBlocker();
        readonly BadSensorRegistry _badSensors = new BadSensorRegistry();

        /// <summary>Fires for every reported sensor hit: (column, row), 0-based. Repeats while held.</summary>
        public RawSensorEvent OnRawSensorPress => onRawSensorPress;

        /// <summary>Fires for every reported sensor hit: cell centre in screen pixels. Repeats while held.</summary>
        public ScreenSensorEvent OnScreenSensorPress => onScreenSensorPress;

        /// <summary>Assembled floor width in sensor cells.</summary>
        public int GridCols => gridCols;

        /// <summary>Assembled floor height in sensor cells.</summary>
        public int GridRows => gridRows;

        /// <summary>Display index the screen-pixel events are mapped onto.</summary>
        public int TargetDisplay => targetDisplay;

        /// <summary>Which source(s) this component may read.</summary>
        public LedInputSource InputSource => inputSource;

        /// <summary>One line on what the floor is being read from right now.</summary>
        public string SourceDescription => _sourceDescription;

        /// <summary>
        /// Chooses the floor source and bridge address. Takes effect only before
        /// <see cref="Start"/> opens the sources (call it from Awake or earlier).
        /// </summary>
        /// <param name="source">Auto, Udp or Bridge.</param>
        /// <param name="url">The bridge's WebSocket; blank keeps the current one.</param>
        public void ConfigureSource(LedInputSource source, string url)
        {
            inputSource = source;
            if (!string.IsNullOrWhiteSpace(url)) bridgeUrl = url.Trim();
        }

        /// <summary>Cells currently muted by stuck-sensor blocking. Empty when it is off.</summary>
        public IReadOnlyCollection<Vector2Int> BlockedSensors => _blocker.BlockedCells;

        /// <summary>True while this cell is muted and firing no events.</summary>
        public bool IsSensorBlocked(int col, int row) => _blocker.IsBlocked(new Vector2Int(col, row));

        /// <summary>Un-mutes everything at once, without waiting out the release timers.</summary>
        public void ClearBlockedSensors() => _blocker.Clear();

        /// <summary>Cells marked bad and permanently ignored. Empty until a check finds one.</summary>
        public IReadOnlyCollection<Vector2Int> BadSensors => _badSensors.BadCells;

        /// <summary>True while this cell is marked bad and firing no events.</summary>
        public bool IsSensorBad(int col, int row) => _badSensors.IsBad(new Vector2Int(col, row));

        /// <summary>True while a bad-sensor check window is open and recording.</summary>
        public bool IsCheckingBadSensors => _badSensors.IsChecking(Time.unscaledTime);

        /// <summary>
        /// Opens a calibration window: every cell that reports for the next
        /// <paramref name="checkDuration"/> seconds is marked bad and ignored from then
        /// on. Clear the floor of feet before calling — anything that fires with nobody
        /// standing on it can only be misbehaving hardware. Marks add to what is already
        /// bad; call <see cref="ClearBadSensors"/> first to start clean.
        /// </summary>
        /// <param name="checkDuration">Window length in seconds.</param>
        public void BeginBadSensorCheck(float checkDuration) =>
            _badSensors.BeginCheck(Time.unscaledTime, checkDuration);

        /// <summary>Opens a bad-sensor check window of the configured default duration.</summary>
        public void BeginBadSensorCheck() => BeginBadSensorCheck(badSensorDetectionDuration);

        /// <summary>Closes an open bad-sensor check window early, keeping whatever was marked.</summary>
        public void EndBadSensorCheck() => _badSensors.EndCheck();

        /// <summary>Takes one cell off the bad-list, letting its presses through again.</summary>
        public bool UnmarkBadSensor(int col, int row) => _badSensors.Unmark(new Vector2Int(col, row));

        /// <summary>Clears the whole bad-list, letting every marked cell report again.</summary>
        public void ClearBadSensors() => _badSensors.Clear();

        /// <summary>Converts a 0-based floor cell to its centre in screen pixels (origin bottom-left).</summary>
        public Vector2 CellToScreen(int col, int row) => CellToScreen((float)col, row);

        /// <summary>
        /// Same mapping for a fractional cell — for a position averaged between cells,
        /// which lands off-centre and must not be rounded back onto the grid.
        /// </summary>
        public Vector2 CellToScreen(float col, float row)
        {
            Rect pixels = GetInputPixelRect();
            return new Vector2(pixels.xMin + (col + 0.5f) * pixels.width / gridCols,
                               pixels.yMax - (row + 0.5f) * pixels.height / gridRows); // row 0 = top of the floor
        }

        /// <summary>
        /// The inverse of <see cref="CellToScreen(int, int)"/>: the floor cell that
        /// contains a screen-pixel position (origin bottom-left), or (-1,-1) when the
        /// point falls outside the grid. For hit-testing and for feeding simulated input.
        /// </summary>
        public Vector2Int ScreenToCell(Vector2 screen)
        {
            Rect pixels = GetInputPixelRect();
            int col = Mathf.FloorToInt((screen.x - pixels.xMin) / pixels.width * gridCols);
            int row = Mathf.FloorToInt((pixels.yMax - screen.y) / pixels.height * gridRows); // row 0 = top of the floor
            return col < 0 || col >= gridCols || row < 0 || row >= gridRows
                ? new Vector2Int(-1, -1)
                : new Vector2Int(col, row);
        }

        void Start()
        {
            ApplyBlockerSettings();

            _blocker.SensorBlocked += cell =>
            {
                if (logBlocking) Debug.Log($"[LedInput] muted stuck sensor (c{cell.x},r{cell.y}) " +
                                           $"after {holdToBlockDuration}s held", this);
            };
            _blocker.SensorUnblocked += cell =>
            {
                if (logBlocking) Debug.Log($"[LedInput] un-muted sensor (c{cell.x},r{cell.y})", this);
            };

            _badSensors.SensorMarkedBad += cell =>
            {
                if (logBadSensors) Debug.Log($"[LedInput] marked bad sensor (c{cell.x},r{cell.y}) " +
                                             $"during check", this);
            };
            _badSensors.SensorUnmarked += cell =>
            {
                if (logBadSensors) Debug.Log($"[LedInput] cleared bad sensor (c{cell.x},r{cell.y})", this);
            };

            OpenSources();

            if (!Application.runInBackground)
                Debug.LogWarning("[LedInput] Run In Background is off: the socket keeps " +
                                 "receiving while the app is unfocused but Update stops, so a " +
                                 "backlog builds. Turn it on in Player Settings for an " +
                                 "installation build.", this);
        }

        /// <summary>Runs the start-up bad-sensor check once, when the first floor source goes live.</summary>
        void BeginStartupBadSensorCheckOnce()
        {
            if (!detectBadSensor || _startupBadSensorCheckDone) return;
            _startupBadSensorCheckDone = true;
            BeginBadSensorCheck();
            Debug.Log($"[LedInput] bad-sensor check running for {badSensorDetectionDuration}s " +
                      $"— keep the floor clear of feet", this);
        }

        void OpenSources()
        {
            if (inputSource != LedInputSource.Udp && bridgeRepeatInterval >= holdGapTolerance)
                Debug.LogWarning($"[LedInput] Bridge Repeat Interval {bridgeRepeatInterval}s is not under " +
                                 $"Hold Gap Tolerance {holdGapTolerance}s: every held cell will read as " +
                                 "separate taps while reading the Floor Bridge.", this);

            var bridge = new FloorBridgeClient(bridgeUrl, bridgeRepeatInterval);
            _sources = new LedFrameSourceSelector(inputSource, bridge, OpenUdpReceiver, bridgeProbeSeconds);
            _sources.SourceChanged += OnSourceChanged;
            _sourceDescription = inputSource == LedInputSource.Udp
                ? $"floor UDP {port}" : $"looking for the Floor Bridge at {bridge.Url}";
            _sources.Start(Time.unscaledTime);
        }

        /// <summary>Binds the floor's UDP port; null (with an error logged) when it is taken.</summary>
        ILedFrameSource OpenUdpReceiver()
        {
            var receiver = new UdpSampleReceiver();
            receiver.SetImageOffset(imageOffsetX, imageOffsetY);
            if (receiver.TryListen(0, port, out string error))
            {
                Debug.Log($"[LedInput] listening on UDP {port}, grid {gridCols}x{gridRows}, " +
                          $"image offset ({imageOffsetX},{imageOffsetY}), " +
                          $"max frame age {(maxFrameAge > 0f ? maxFrameAge + "s" : "off")}");
                return receiver;
            }

            receiver.Dispose();
            if (inputSource == LedInputSource.Auto)
                Debug.LogWarning($"[LedInput] UDP {port} is taken ({error}) — the Floor Bridge starting up, or the " +
                                 "vendor FloorLED app. Still looking for the bridge; retrying the port shortly.", this);
            else
                Debug.LogError($"[LedInput] bind failed on UDP {port}: {error}", this);
            return null;
        }

        void OnSourceChanged(string description)
        {
            _sourceDescription = _sources.UsingUdp && !_sources.UsingBridge ? $"floor UDP {port}" : description;
            Debug.Log($"[LedInput] reading the floor from: {_sourceDescription}", this);
            if (_sources.UsingBridge || _sources.UsingUdp) BeginStartupBadSensorCheckOnce();

            IFloorBridgeClient bridge = _sources.Bridge;
            if (_sources.UsingBridge && bridge.Cols > 0 && (bridge.Cols != gridCols || bridge.Rows != gridRows))
                Debug.LogWarning($"[LedInput] Floor Bridge grid is {bridge.Cols}x{bridge.Rows} but this game expects " +
                                 $"{gridCols}x{gridRows}: match the bridge's image offset / px per sensor, or the grid " +
                                 "here, or steps will land in the wrong place.", this);
        }

        void OnDestroy()
        {
            _sources?.Dispose();
            _sources = null;
        }

        void OnApplicationFocus(bool hasFocus) { if (hasFocus) FlushBacklog("focus regained"); }

        void OnApplicationPause(bool isPaused) { if (!isPaused) FlushBacklog("unpaused"); }

        void FlushBacklog(string reason)
        {
            if (!flushOnFocusRegained || _sources == null) return;

            int dropped = _sources.Flush();
            if (dropped > 0)
                Debug.Log($"[LedInput] dropped {dropped} queued frame(s) on {reason}", this);
        }

        void OnValidate() { if (Application.isPlaying) ApplyBlockerSettings(); }

        /// <summary>
        /// Applies an externally-loaded configuration, overriding the Inspector fields.
        /// <see cref="LedInputConfigManager"/> calls this from its <c>Awake</c>, before this
        /// component's <see cref="Start"/> binds the socket and reads the grid. LedInputSystem
        /// stays unaware of where the config comes from — it only exposes this receiver so its
        /// fields can stay private. With no manager in the scene, nothing calls it and the
        /// Inspector values stand (the config layer is opt-in).
        /// </summary>
        /// <param name="cfg">Loaded scalar settings; the call is a no-op when null.</param>
        /// <param name="mapData">Optional screen map; applied only when non-null and enabled.</param>
        public void ApplyConfig(LedInputConfigData cfg, LedScreenMapData mapData)
        {
            if (cfg == null) return;

            inputSource = cfg.inputSource;
            port = cfg.port;
            if (!string.IsNullOrWhiteSpace(cfg.bridgeUrl)) bridgeUrl = cfg.bridgeUrl.Trim();
            maxFrameAge = cfg.maxFrameAge;
            flushOnFocusRegained = cfg.flushOnFocusRegained;
            imageOffsetX = cfg.imageOffsetX;
            imageOffsetY = cfg.imageOffsetY;
            gridCols = cfg.gridCols;
            gridRows = cfg.gridRows;
            blockStuckSensors = cfg.blockStuckSensors;
            holdToBlockDuration = cfg.holdToBlockDuration;
            releaseToUnblockDuration = cfg.releaseToUnblockDuration;
            holdGapTolerance = cfg.holdGapTolerance;
            logBlocking = cfg.logBlocking;
            detectBadSensor = cfg.detectBadSensor;
            badSensorDetectionDuration = cfg.badSensorDetectionDuration;
            logBadSensors = cfg.logBadSensors;
            swapAxes = cfg.swapAxes;
            invertX = cfg.invertX;
            invertY = cfg.invertY;
            targetDisplay = cfg.targetDisplay;

            // A referenced screen-map file (when enabled) replaces the Inspector-assigned asset.
            if (mapData != null && mapData.enabled)
                screenMap = LedScreenMap.CreateFromData(mapData);
        }

        void ApplyBlockerSettings()
        {
            _blocker.HoldToBlockDuration = holdToBlockDuration;
            _blocker.ReleaseToUnblockDuration = releaseToUnblockDuration;
            _blocker.HoldGapTolerance = holdGapTolerance;

            if (!blockStuckSensors) _blocker.Clear(); // don't resume against stale timers
        }

        void Update()
        {
            if (_sources == null) return;
            _sources.Tick(Time.unscaledTime);

            // Every pending packet matters — receive cards stream independently.
            while (_sources.TryDequeue(out LedFrame frame, maxFrameAge))
            {
                // Stamp each packet with its own arrival instant: several can drain in one
                // Update, and hold/release timing must not collapse them into one moment.
                float arrivedAt = Time.unscaledTime - frame.AgeSeconds;

                foreach (LedPoint p in frame.Points)
                {
                    Vector2Int cell = Orient(p);
                    if (cell.x < 0 || cell.x >= gridCols || cell.y < 0 || cell.y >= gridRows)
                        continue; // phantom margin or corrupt point

                    // Bad-sensor filtering first: a cell marked bad is ignored outright, and
                    // never feeds the stuck-blocker's timers for hardware we already reject.
                    if (!_badSensors.RegisterPress(cell, arrivedAt))
                        continue; // marked bad, or being marked bad this check window

                    if (blockStuckSensors && !_blocker.RegisterPress(cell, arrivedAt))
                        continue; // muted: a stuck sensor still talking

                    onRawSensorPress.Invoke(cell.x, cell.y);
                    Vector2 s = CellToScreen(cell.x, cell.y);
                    onScreenSensorPress.Invoke(s.x, s.y);
                }
            }

            // A release is the absence of packets, so only the clock can end a mute.
            if (blockStuckSensors) _blocker.ReleaseExpired(Time.unscaledTime);
        }

        Vector2Int Orient(LedPoint p)
        {
            // Screen remap first (controller space), then whole-floor orientation.
            Vector2Int cell = screenMap != null
                ? screenMap.MapCell(p.Col, p.Row)
                : new Vector2Int(p.Col, p.Row);

            int col = cell.x, row = cell.y;
            if (swapAxes) (col, row) = (row, col);
            if (invertX) col = gridCols - 1 - col;
            if (invertY) row = gridRows - 1 - row;
            return new Vector2Int(col, row);
        }

        public Rect GetInputPixelRect()
        {
            if (coordinateCanvas && coordinateCanvas.targetDisplay == targetDisplay)
            {
                Rect pixels = coordinateCanvas.pixelRect;
                if (pixels.width > 0 && pixels.height > 0) return pixels;
            }
            if (targetDisplay >= 0 && targetDisplay < Display.displays.Length)
            {
                Display d = Display.displays[targetDisplay];
                if (d.renderingWidth > 0 && d.renderingHeight > 0)
                    return new Rect(0, 0, d.renderingWidth, d.renderingHeight);
            }
            return new Rect(0, 0, Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
        }
    }
}
