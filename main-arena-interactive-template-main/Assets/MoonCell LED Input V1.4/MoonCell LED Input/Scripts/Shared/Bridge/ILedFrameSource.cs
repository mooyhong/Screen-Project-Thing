using System;

namespace MoonCellLEDInput
{
    /// <summary>
    /// Something that produces decoded floor <see cref="LedFrame"/>s for the main thread:
    /// the floor's own UDP stream (<see cref="UdpSampleReceiver"/>) or the Fortal Floor
    /// Bridge's WebSocket (<see cref="FloorBridgeClient"/>). Every source repeats each held
    /// cell a few times a second, so consumers see the same stream either way.
    /// </summary>
    public interface ILedFrameSource : IDisposable
    {
        /// <summary>
        /// Dequeues the oldest frame fresher than <paramref name="maxAgeSeconds"/>,
        /// discarding older ones. 0 (or less) accepts any age.
        /// </summary>
        bool TryDequeue(out LedFrame frame, float maxAgeSeconds);

        /// <summary>Discards every queued frame and returns how many were dropped.</summary>
        int Flush();
    }
}
