using System.Collections.Generic;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace MoonCellLEDInput
{
    /// <summary>
    /// A capped, thread-safe FIFO of <see cref="LedFrame"/>s with the same age filter as
    /// <see cref="UdpSampleReceiver"/>: a producer thread enqueues, the main thread dequeues.
    /// </summary>
    public sealed class LedFrameQueue
    {
        readonly object _lock = new object();
        readonly Queue<LedFrame> _queue = new Queue<LedFrame>();
        readonly int _maxFrames;

        /// <summary>Creates a queue that drops its oldest frame past <paramref name="maxFrames"/> (0 = unbounded).</summary>
        public LedFrameQueue(int maxFrames) { _maxFrames = maxFrames; }

        /// <summary>Adds a frame, discarding the oldest when over the cap.</summary>
        public void Enqueue(LedFrame frame)
        {
            lock (_lock)
            {
                _queue.Enqueue(frame);
                while (_maxFrames > 0 && _queue.Count > _maxFrames) _queue.Dequeue();
            }
        }

        /// <summary>Oldest frame fresher than <paramref name="maxAgeSeconds"/>; older ones are dropped. 0 = any age.</summary>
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
                }
            }
            frame = null;
            return false;
        }

        /// <summary>Discards every frame and returns how many there were.</summary>
        public int Flush()
        {
            lock (_lock)
            {
                int n = _queue.Count;
                _queue.Clear();
                return n;
            }
        }
    }
}
