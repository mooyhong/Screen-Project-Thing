using System;
using UnityEngine;

namespace MoonCellLEDInput
{
    /// <summary>
    /// Picks which floor source feeds <see cref="LedInputSystem"/> and keeps the two from
    /// fighting over the floor's UDP port. In <see cref="LedInputSource.Auto"/> the bridge is
    /// tried first; the UDP port is bound only once the bridge has failed to answer (or
    /// <c>bridgeProbeSeconds</c> passed), and it is closed again the moment the bridge says
    /// hello. A UDP socket opened with ReuseAddress beside the bridge's would silently
    /// steal some of its packets, so the two are never open together.
    /// </summary>
    public sealed class LedFrameSourceSelector : IDisposable
    {
        const float UdpRetrySeconds = 5f;

        readonly LedInputSource _mode;
        readonly IFloorBridgeClient _bridge;
        readonly Func<ILedFrameSource> _openUdp;
        readonly float _bridgeProbeSeconds;
        ILedFrameSource _udp;
        float _probeFrom = float.NaN; // set by the first Tick: a scene-load hitch must not count as waiting
        float _nextUdpAttemptAt;
        bool _bridgeWasConnected;

        /// <summary>Creates a selector; call <see cref="Start"/> to open the sources.</summary>
        /// <param name="mode">Which source(s) may be used.</param>
        /// <param name="bridge">The bridge connection (unused in <see cref="LedInputSource.Udp"/>).</param>
        /// <param name="openUdp">Binds the floor's UDP port; returns null when the bind fails.</param>
        /// <param name="bridgeProbeSeconds">In Auto, the longest wait for the bridge before binding UDP.</param>
        public LedFrameSourceSelector(LedInputSource mode, IFloorBridgeClient bridge,
                                      Func<ILedFrameSource> openUdp, float bridgeProbeSeconds)
        {
            _mode = mode;
            _bridge = bridge;
            _openUdp = openUdp;
            _bridgeProbeSeconds = bridgeProbeSeconds;
        }

        /// <summary>Raised on the main thread with a one-line description whenever the live source changes.</summary>
        public event Action<string> SourceChanged;

        /// <summary>True while frames come from the bridge.</summary>
        public bool UsingBridge => _mode != LedInputSource.Udp && _bridge.IsConnected;

        /// <summary>True while the floor's UDP port is bound.</summary>
        public bool UsingUdp => _udp != null;

        /// <summary>The bridge connection, for its grid size and address.</summary>
        public IFloorBridgeClient Bridge => _bridge;

        /// <summary>Opens the sources the mode allows.</summary>
        /// <param name="now">Current unscaled time.</param>
        public void Start(float now)
        {
            if (_mode != LedInputSource.Udp) _bridge.Start();
            if (_mode == LedInputSource.Udp) OpenUdp(now);
        }

        /// <summary>Switches sources as the bridge comes and goes. Call every frame.</summary>
        /// <param name="now">Current unscaled time.</param>
        public void Tick(float now)
        {
            if (_mode == LedInputSource.Udp)
            {
                if (_udp == null && now >= _nextUdpAttemptAt) OpenUdp(now);
                return;
            }

            bool bridgeUp = _bridge.IsConnected;
            if (bridgeUp != _bridgeWasConnected)
            {
                _bridgeWasConnected = bridgeUp;
                SourceChanged?.Invoke(bridgeUp ? $"Floor Bridge {_bridge.Url}" : $"waiting for the Floor Bridge at {_bridge.Url}");
            }

            if (_mode == LedInputSource.Bridge) return;

            if (bridgeUp) { CloseUdp(); return; }

            if (float.IsNaN(_probeFrom)) _probeFrom = now;
            bool bridgeGaveUp = _bridge.HasFailedAttempt || now - _probeFrom >= _bridgeProbeSeconds;
            if (_udp == null && bridgeGaveUp && now >= _nextUdpAttemptAt) OpenUdp(now);
        }

        /// <summary>Next fresh frame from whichever source is live.</summary>
        public bool TryDequeue(out LedFrame frame, float maxAgeSeconds)
        {
            if (_mode != LedInputSource.Udp && _bridge.TryDequeue(out frame, maxAgeSeconds)) return true;
            if (_udp != null && _udp.TryDequeue(out frame, maxAgeSeconds)) return true;
            frame = null;
            return false;
        }

        /// <summary>Drops every queued frame from every source; returns how many.</summary>
        public int Flush() => (_mode != LedInputSource.Udp ? _bridge.Flush() : 0) + (_udp?.Flush() ?? 0);

        /// <summary>Closes everything.</summary>
        public void Dispose()
        {
            CloseUdp();
            _bridge.Dispose();
        }

        void OpenUdp(float now)
        {
            _udp = _openUdp();
            if (_udp == null) { _nextUdpAttemptAt = now + UdpRetrySeconds; return; }
            SourceChanged?.Invoke("floor UDP (no Floor Bridge)");
        }

        void CloseUdp()
        {
            if (_udp == null) return;
            _udp.Dispose();
            _udp = null;
            Debug.Log("[LedInput] Floor Bridge is up: closed the floor's UDP port so the bridge gets every packet.");
            _bridge.RequestUdpRebindIfBlocked(); // it may have failed to bind while the game held the port
        }
    }
}
