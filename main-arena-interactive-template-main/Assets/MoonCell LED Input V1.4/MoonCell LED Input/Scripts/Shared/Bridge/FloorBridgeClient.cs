using System;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace MoonCellLEDInput
{
    /// <summary>
    /// Reads the LED floor through the Fortal Floor Bridge (the small Windows app that owns
    /// the floor's UDP port and serves touches on <c>ws://127.0.0.1:47800</c>), so this game
    /// and Fortal web games can share one floor.
    ///
    /// The bridge sends a cell's <c>down</c> once and its <c>up</c> when the floor stops
    /// repeating it. Consumers of <see cref="LedInputSystem"/> are built on the raw floor
    /// stream, which repeats every held cell a few times a second, so this client re-emits
    /// the held set on <see cref="RepeatIntervalSeconds"/> to give them the same stream.
    /// Cells arrive already offset by the bridge's own image-offset setting.
    /// </summary>
    public sealed class FloorBridgeClient : IFloorBridgeClient
    {
        /// <summary>The bridge's default WebSocket address.</summary>
        public const string DefaultUrl = "ws://127.0.0.1:47800";

        /// <summary>Default re-emit interval: the raw floor's ~6 Hz repeat.</summary>
        public const float DefaultRepeatIntervalSeconds = 1f / 6f;

        const int ControllerIndex = 0;
        const byte NoState = 0;
        const int ConnectTimeoutMs = 1500;
        const int ReceiveBufferBytes = 8 * 1024;
        const int FirstRetryDelayMs = 500;
        const int MaxRetryDelayMs = 5000;
        const int MaxBackoffDoublings = 4;
        const int DisposeWaitMs = 500;
        const int RawMessagesToLog = 3;
        const float MillisecondsPerSecond = 1000f;
        const string LogTag = "[LedInput:Bridge]";

        readonly Uri _uri;
        readonly FloorBridgeApi _api;
        readonly int _repeatMs;
        readonly object _heldLock = new object();
        readonly BridgeHeldCells _held = new BridgeHeldCells();
        readonly LedFrameQueue _queue = new LedFrameQueue(UdpSampleReceiver.DefaultMaxQueuedFrames);
        CancellationTokenSource _cts;
        Task _loop;
        Timer _repeatTimer;
        volatile bool _connected;
        volatile bool _failedAttempt;
        volatile int _cols = FloorBridgeMessage.Missing;
        volatile int _rows = FloorBridgeMessage.Missing;
        int _rawLogged;
        bool _loggedConnectFailure;

        /// <summary>Creates a client; call <see cref="Start"/> to connect.</summary>
        /// <param name="url">The bridge's WebSocket address (ws://…).</param>
        /// <param name="repeatIntervalSeconds">How often held cells are re-emitted. Keep it under the stuck blocker's hold-gap tolerance.</param>
        public FloorBridgeClient(string url, float repeatIntervalSeconds)
        {
            _uri = new Uri(string.IsNullOrWhiteSpace(url) ? DefaultUrl : url.Trim());
            _api = new FloorBridgeApi(_uri.ToString());
            RepeatIntervalSeconds = repeatIntervalSeconds > 0f ? repeatIntervalSeconds : DefaultRepeatIntervalSeconds;
            _repeatMs = Mathf.Max(1, Mathf.RoundToInt(RepeatIntervalSeconds * MillisecondsPerSecond));
        }

        /// <inheritdoc />
        public string Url => _uri.ToString();

        /// <summary>Seconds between re-emits of the held set.</summary>
        public float RepeatIntervalSeconds { get; }

        /// <inheritdoc />
        public bool IsConnected => _connected;

        /// <inheritdoc />
        public bool HasFailedAttempt => _failedAttempt;

        /// <inheritdoc />
        public int Cols => _cols;

        /// <inheritdoc />
        public int Rows => _rows;

        /// <inheritdoc />
        public void Start()
        {
            if (_cts != null) return;
            _cts = new CancellationTokenSource();
            CancellationToken token = _cts.Token;
            _repeatTimer = new Timer(_ => EmitHeld(), null, _repeatMs, _repeatMs);
            _loop = Task.Run(() => RunAsync(token));
        }

        /// <inheritdoc />
        public void RequestUdpRebindIfBlocked() => _ = Task.Run(_api.RebindUdpIfBlockedAsync);

        /// <inheritdoc />
        public bool TryDequeue(out LedFrame frame, float maxAgeSeconds) => _queue.TryDequeue(out frame, maxAgeSeconds);

        /// <inheritdoc />
        public int Flush() => _queue.Flush();

        /// <inheritdoc />
        public void Dispose()
        {
            if (_cts == null) return;
            _cts.Cancel();
            _repeatTimer?.Dispose();
            try { _loop?.Wait(DisposeWaitMs); } catch (AggregateException) { }
            _cts.Dispose();
            _cts = null;
            _api.Dispose();
            MarkDisconnected();
            _queue.Flush();
        }

        async Task RunAsync(CancellationToken token)
        {
            int attempt = 0;
            while (!token.IsCancellationRequested)
            {
                using (var ws = new ClientWebSocket())
                {
                    try
                    {
                        using (var connectCts = CancellationTokenSource.CreateLinkedTokenSource(token))
                        {
                            connectCts.CancelAfter(ConnectTimeoutMs);
                            await ws.ConnectAsync(_uri, connectCts.Token).ConfigureAwait(false);
                        }
                        await ReceiveAsync(ws, token).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException) when (token.IsCancellationRequested) { break; }
                    catch (Exception ex) { LogConnectFailure(ex); }
                }

                if (_connected) { attempt = 0; Debug.LogWarning($"{LogTag} lost the Floor Bridge at {Url}; reconnecting."); }
                else _failedAttempt = true;
                MarkDisconnected();

                try { await Task.Delay(RetryDelayMs(attempt++), token).ConfigureAwait(false); }
                catch (OperationCanceledException) { break; }
            }
        }

        async Task ReceiveAsync(ClientWebSocket ws, CancellationToken token)
        {
            var buffer = new byte[ReceiveBufferBytes];
            using (var message = new MemoryStream())
            {
                while (ws.State == WebSocketState.Open && !token.IsCancellationRequested)
                {
                    WebSocketReceiveResult result =
                        await ws.ReceiveAsync(new ArraySegment<byte>(buffer), token).ConfigureAwait(false);
                    if (result.MessageType == WebSocketMessageType.Close) return;

                    message.Write(buffer, 0, result.Count);
                    if (!result.EndOfMessage) continue;

                    if (result.MessageType == WebSocketMessageType.Text)
                        Handle(Encoding.UTF8.GetString(message.GetBuffer(), 0, (int)message.Length));
                    message.SetLength(0);
                }
            }
        }

        void Handle(string json)
        {
            if (Interlocked.Increment(ref _rawLogged) <= RawMessagesToLog)
                Debug.Log($"{LogTag} message: {json}");

            FloorBridgeMessage msg = FloorBridgeMessageParser.Parse(json);
            switch (msg.Kind)
            {
                case FloorBridgeMessageKind.Hello:
                    lock (_heldLock) _held.Clear();
                    _cols = msg.Cols;
                    _rows = msg.Rows;
                    if (!_connected)
                        Debug.Log($"{LogTag} connected to the Floor Bridge at {Url}, grid {msg.Cols}x{msg.Rows}.");
                    _connected = true;
                    _loggedConnectFailure = false;
                    return;

                case FloorBridgeMessageKind.Down:
                    if (!msg.IsCompleteDown) return;
                    var cell = new LedPoint(msg.Col, msg.Row);
                    lock (_heldLock) _held.Press(msg.Id, cell);
                    _queue.Enqueue(new LedFrame(ControllerIndex, NoState, new[] { cell })); // answer the step now
                    return;

                case FloorBridgeMessageKind.Up:
                    if (msg.Id == null) return;
                    lock (_heldLock) _held.Release(msg.Id);
                    return;
            }
        }

        void EmitHeld()
        {
            if (!_connected) return;
            LedPoint[] cells;
            lock (_heldLock)
            {
                if (_held.Count == 0) return;
                cells = _held.Snapshot();
            }
            _queue.Enqueue(new LedFrame(ControllerIndex, NoState, cells));
        }

        void MarkDisconnected()
        {
            _connected = false;
            lock (_heldLock) _held.Clear(); // no bridge = nobody known to be standing
        }

        void LogConnectFailure(Exception ex)
        {
            if (_connected)
            {
                // Mid-session: a dropped socket, or a message this client failed to handle.
                Debug.LogWarning($"{LogTag} connection error: {ex.GetBaseException()}");
                return;
            }
            if (_loggedConnectFailure) return;
            _loggedConnectFailure = true;
            // Mono reports a connect cut off by the timeout as a disposed socket, not as a cancellation.
            Exception root = ex.GetBaseException();
            string reason = root is ObjectDisposedException || root is OperationCanceledException
                ? "no answer" : root.Message;
            Debug.Log($"{LogTag} no Floor Bridge at {Url} ({reason}); will keep trying.");
        }

        static int RetryDelayMs(int attempt) =>
            Math.Min(MaxRetryDelayMs, FirstRetryDelayMs << Math.Min(attempt, MaxBackoffDoublings));
    }
}
