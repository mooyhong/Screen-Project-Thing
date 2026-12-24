using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;
using Stopwatch = System.Diagnostics.Stopwatch; // aliased: a plain using would make Debug ambiguous

namespace MoonCellLEDInput
{

    /// <summary>One touched sensor cell, already decoded to floor coordinates.</summary>
    public readonly struct LedPoint
    {
        /// <summary>0-based floor column (0..87 on a 22-screen-wide floor).</summary>
        public int Col { get; }

        /// <summary>0-based floor row (0..79 on a 5-screen-tall floor).</summary>
        public int Row { get; }

        /// <summary>Creates a decoded cell.</summary>
        public LedPoint(int col, int row) { Col = col; Row = row; }

        /// <inheritdoc />
        public override string ToString() => $"(c{Col},r{Row})";
    }

    /// <summary>
    /// One floor packet: every touch active this scan, tagged with the controller
    /// it came from. The floor streams the full set of active points ~6x/sec while
    /// pressed, so a frame replaces the previous one rather than adding to it.
    /// </summary>
    public sealed class LedFrame
    {
        /// <summary>Index into the controller list (which UDP listener).</summary>
        public int ControllerIndex { get; }

        /// <summary>Raw header byte[5]: the first point's image-space card index.</summary>
        public byte State { get; }

        /// <summary>Active touches this frame (may be empty).</summary>
        public IReadOnlyList<LedPoint> Points { get; }

        /// <summary>
        /// Monotonic capture stamp (<see cref="Stopwatch.GetTimestamp"/> units) taken on
        /// the receive thread the moment the datagram was decoded. Compare against
        /// <see cref="Stopwatch.GetTimestamp"/> — never against <c>Time.time</c>, which
        /// stops advancing while the app is paused or unfocused.
        /// </summary>
        public long ReceivedTicks { get; }

        /// <summary>Seconds since this frame arrived. Safe to read from any thread.</summary>
        public float AgeSeconds =>
            (float)((Stopwatch.GetTimestamp() - ReceivedTicks) / (double)Stopwatch.Frequency);

        /// <summary>Creates a frame stamped with the current time.</summary>
        public LedFrame(int controllerIndex, byte state, IReadOnlyList<LedPoint> points)
            : this(controllerIndex, state, points, Stopwatch.GetTimestamp()) { }

        /// <summary>Creates a frame with an explicit capture stamp (for replaying captures).</summary>
        public LedFrame(int controllerIndex, byte state, IReadOnlyList<LedPoint> points, long receivedTicks)
        {
            ControllerIndex = controllerIndex;
            State = state;
            Points = points;
            ReceivedTicks = receivedTicks;
        }
    }

    /// <summary>
    /// Listens on a UDP port per controller and queues decoded <see cref="LedFrame"/>s
    /// for the main thread.
    ///
    /// Wire format (Mooncell floor controller, verified against 18 labelled captures
    /// — see the pcap analysis in the session notes):
    /// <code>
    /// [0:2]  magic 0x55 0x55
    /// [2:4]  reserved (0)
    /// [4]    payload bytes = 4 × point count
    /// [5]    IMAGE-SPACE card index of the FIRST point (a card = 2 screens = 8 cols)
    /// then per point, 4 bytes:
    ///   [+0] X u16 LE — high byte = screen-row (0..4),
    ///        low byte = 16 + 32 × column-within-card (0..7)
    ///   [+2] Y low   = 8 + 16 × row-within-screen (0..15)
    ///   [+3] NEXT point's card index (chain); on the LAST point: state/tracking bits
    /// [end]  checksum byte, zero-padded to an 18-byte minimum
    /// </code>
    ///
    /// IMPORTANT: coordinates are in the controller's IMAGE space, which includes
    /// the "Image offset" configured in the vendor Touch Configuration. A floor
    /// whose image starts at desktop x=1920 reports its leftmost column as image
    /// column 60 (1920 px ÷ 32 px per column). Call <see cref="SetImageOffset"/>
    /// with the SAME offset the controller uses and decoding subtracts it, so the
    /// floor's top-left sensor is always cell (0,0).
    ///
    /// Floor cell:  col = card×8 + (Xlow−16)/32 − offsetX/32
    ///              row = Xhigh×16 + (Ylow−8)/16 − offsetY/16
    /// Touches on different cards arrive in separate packets (or chained via the
    /// per-point card byte), interleaved on the same socket.
    /// </summary>
    public sealed class UdpSampleReceiver : ILedFrameSource
    {
        const int HeaderBytes = 6;
        const int BytesPerPoint = 4;
        const byte Magic = 0x55;
        const int ColsPerCard = 8;     // one receive card spans two 4-col screens
        const int XFirstCenter = 16;   // in-card X of a card's first sensor column
        const int XPerCol = 32;        // raw units (= screen px) per sensor column
        const int YFirstCenter = 8;    // in-screen Y of a screen's first sensor row
        const int YPerRow = 16;        // raw units (= screen px) per sensor row
        const int RowsPerScreen = 16;

        /// <summary>Default queue cap: ~40 s of one controller's ~6 Hz stream.</summary>
        public const int DefaultMaxQueuedFrames = 240;

        readonly object _lock = new object();
        readonly Queue<LedFrame> _queue = new Queue<LedFrame>();
        readonly List<UdpClient> _clients = new List<UdpClient>();
        readonly List<Thread> _threads = new List<Thread>();
        volatile bool _running;
        int _offsetCols;
        int _offsetRows;
        int _maxQueuedFrames = DefaultMaxQueuedFrames;
        int _overflowDropped;
        int _staleDropped;

        /// <summary>
        /// Sets the controller's configured image offset in PIXELS (Touch
        /// Configuration ▸ Image offset). Call before <see cref="TryListen"/>.
        /// (0,0) when the LED image starts at the desktop origin; (1920,0) when
        /// it extends to the right of a 1920-wide main monitor.
        /// </summary>
        public void SetImageOffset(int offsetXPixels, int offsetYPixels)
        {
            _offsetCols = offsetXPixels / XPerCol;
            _offsetRows = offsetYPixels / YPerRow;
        }

        /// <summary>Number of sockets currently bound and listening.</summary>
        public int ListenerCount => _clients.Count;

        /// <summary>
        /// Hard cap on queued frames; the oldest are discarded once it is exceeded.
        /// The receive thread never stops, so without a cap a consumer that stalls —
        /// an unfocused player with Run In Background off, a paused Editor, a long
        /// level load — builds a backlog it later replays as phantom presses.
        /// 0 = unbounded (not recommended).
        /// </summary>
        public int MaxQueuedFrames
        {
            get { lock (_lock) return _maxQueuedFrames; }
            set { lock (_lock) _maxQueuedFrames = Mathf.Max(0, value); }
        }

        /// <summary>Frames dropped because the queue hit <see cref="MaxQueuedFrames"/>.</summary>
        public int OverflowDroppedFrames { get { lock (_lock) return _overflowDropped; } }

        /// <summary>Frames dropped by the max-age argument of <see cref="TryDequeue(out LedFrame, float)"/>.</summary>
        public int StaleDroppedFrames { get { lock (_lock) return _staleDropped; } }

        /// <summary>Frames waiting to be consumed.</summary>
        public int QueuedFrameCount { get { lock (_lock) return _queue.Count; } }

        /// <summary>
        /// Binds a socket for one controller and starts its receive thread.
        /// Returns false and fills <paramref name="error"/> when the port is unavailable.
        /// </summary>
        public bool TryListen(int controllerIndex, int udpPort, out string error)
        {
            error = null;
            UdpClient client;
            try
            {
                client = new UdpClient();
                client.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                try { client.EnableBroadcast = true; } catch { }
                client.Client.Bind(new IPEndPoint(IPAddress.Any, udpPort));
            }
            catch (SocketException ex)
            {
                error = ex.Message;
                return false;
            }

            _running = true;
            _clients.Add(client);

            var thread = new Thread(() => ReceiveLoop(client, controllerIndex))
            {
                IsBackground = true,
                Name = $"LedFloor-UDP-{udpPort}",
            };
            _threads.Add(thread);
            thread.Start();
            return true;
        }

        /// <summary>
        /// Drains the queue and returns only the newest frame, collapsing any backlog.
        /// Fine for a visualiser; input consumers should <see cref="TryDequeue"/> every
        /// frame instead, because packets from different receive cards interleave.
        /// </summary>
        public bool TryDrainLatest(out LedFrame latest)
        {
            latest = null;
            lock (_lock)
                while (_queue.Count > 0) latest = _queue.Dequeue();
            return latest != null;
        }

        /// <summary>Dequeues one pending frame, however old. False when the queue is empty.</summary>
        public bool TryDequeue(out LedFrame frame) => TryDequeue(out frame, 0f);

        /// <summary>
        /// Dequeues the oldest frame that is still fresher than
        /// <paramref name="maxAgeSeconds"/>, discarding anything older on the way.
        /// A touch stream is only meaningful while it is current: the floor sends no
        /// release packet, so a frame replayed late reads as a press nobody is making.
        /// Pass 0 (or less) to disable the filter.
        /// </summary>
        public bool TryDequeue(out LedFrame frame, float maxAgeSeconds)
        {
            long cutoff = maxAgeSeconds > 0f
                ? Stopwatch.GetTimestamp() - (long)(maxAgeSeconds * Stopwatch.Frequency)
                : long.MinValue;

            lock (_lock)
            {
                while (_queue.Count > 0)
                {
                    LedFrame candidate = _queue.Dequeue();
                    if (candidate.ReceivedTicks >= cutoff) { frame = candidate; return true; }
                    _staleDropped++;
                }
            }
            frame = null;
            return false;
        }

        /// <summary>
        /// Discards every queued frame. Call when the consumer knows it stopped reading —
        /// on regaining focus, on unpause — so the backlog is dropped rather than replayed.
        /// Returns how many frames were thrown away.
        /// </summary>
        public int Flush()
        {
            lock (_lock)
            {
                int n = _queue.Count;
                _queue.Clear();
                return n;
            }
        }

        /// <summary>Stops every listener and closes every socket.</summary>
        public void Dispose()
        {
            _running = false;
            foreach (var c in _clients) { try { c.Close(); } catch { } }
            foreach (var t in _threads) { try { t.Join(200); } catch { } }
            _clients.Clear();
            _threads.Clear();
            Flush(); // never hand a stale backlog to whatever runs next
        }

        /// <summary>
        /// Parses one datagram into decoded floor cells, or null if it isn't a valid
        /// floor packet. <paramref name="offsetCols"/>/<paramref name="offsetRows"/>
        /// are the controller's image offset in CELLS (pixels ÷ 32 and ÷ 16).
        /// Points whose bytes don't form a plausible cell come out out-of-range —
        /// callers range-check. Exposed so tools can decode captured bytes without
        /// a socket.
        /// </summary>
        public static LedFrame Parse(byte[] d, int length, int controllerIndex,
                                     int offsetCols = 0, int offsetRows = 0)
        {
            if (d == null || length < HeaderBytes) return null;
            if (d[0] != Magic || d[1] != Magic) return null;

            int payload = d[4];
            if (payload % BytesPerPoint != 0) return null;

            int count = payload / BytesPerPoint;
            if (length < HeaderBytes + count * BytesPerPoint) return null;

            var points = new LedPoint[count];
            int card = d[5];
            for (int i = 0; i < count; i++)
            {
                int o = HeaderBytes + i * BytesPerPoint;
                int x = d[o] | (d[o + 1] << 8);
                int yLow = d[o + 2];

                int colInCard = FloorDiv((x & 0xFF) - XFirstCenter, XPerCol);
                int rowInScreen = FloorDiv(yLow - YFirstCenter, YPerRow);
                int col = card * ColsPerCard + colInCard - offsetCols;
                int row = (x >> 8) * RowsPerScreen + rowInScreen - offsetRows;
                points[i] = new LedPoint(col, row);

                // Byte 4 of each record prefixes the NEXT point's card; on the last
                // record it carries state/tracking bits instead (unused here).
                card = d[o + 3];
            }
            return new LedFrame(controllerIndex, d[5], points);
        }

        static int FloorDiv(int a, int b) => a >= 0 ? a / b : (a - b + 1) / b;

        void ReceiveLoop(UdpClient client, int controllerIndex)
        {
            var ep = new IPEndPoint(IPAddress.Any, 0);
            while (_running)
            {
                try
                {
                    byte[] d = client.Receive(ref ep);
                    var frame = Parse(d, d.Length, controllerIndex, _offsetCols, _offsetRows);
                    if (frame == null) continue;

                    lock (_lock)
                    {
                        _queue.Enqueue(frame);
                        while (_maxQueuedFrames > 0 && _queue.Count > _maxQueuedFrames)
                        {
                            _queue.Dequeue();
                            _overflowDropped++;
                        }
                    }
                }
                catch (ObjectDisposedException) { break; }
                catch (SocketException) { break; }
                catch (Exception ex) { Debug.LogWarning($"[LedFloor] recv error: {ex.Message}"); break; }
            }
        }
    }
}