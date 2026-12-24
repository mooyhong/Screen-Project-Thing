namespace MoonCellLEDInput
{
    /// <summary>A connection to the Fortal Floor Bridge that yields floor frames.</summary>
    public interface IFloorBridgeClient : ILedFrameSource
    {
        /// <summary>The bridge's WebSocket address.</summary>
        string Url { get; }

        /// <summary>True once the bridge has said hello on the live socket.</summary>
        bool IsConnected { get; }

        /// <summary>True once any connection attempt has ended without a hello (bridge not running).</summary>
        bool HasFailedAttempt { get; }

        /// <summary>Bridge grid width from its last hello, or <see cref="FloorBridgeMessage.Missing"/>.</summary>
        int Cols { get; }

        /// <summary>Bridge grid height from its last hello, or <see cref="FloorBridgeMessage.Missing"/>.</summary>
        int Rows { get; }

        /// <summary>Starts connecting (and reconnecting forever) in the background.</summary>
        void Start();

        /// <summary>
        /// Call right after this game released the floor's UDP port: if the bridge failed to
        /// bind it (because the game held it), asks the bridge to bind again. Runs in the
        /// background.
        /// </summary>
        void RequestUdpRebindIfBlocked();
    }
}
