namespace MoonCellLEDInput
{
    /// <summary>Where <see cref="LedInputSystem"/> reads the floor from.</summary>
    public enum LedInputSource
    {
        /// <summary>
        /// The Fortal Floor Bridge when it runs, else the floor's UDP port directly. The UDP
        /// socket is closed whenever the bridge is connected, so the two never fight over
        /// the port. Zero so configs written before this setting existed get it.
        /// </summary>
        Auto = 0,

        /// <summary>Only the floor's UDP port (the bridge, if running, must be closed).</summary>
        Udp = 1,

        /// <summary>Only the Fortal Floor Bridge's WebSocket; never binds the UDP port.</summary>
        Bridge = 2,
    }
}
