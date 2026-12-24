using UnityEngine;

namespace LedVenue
{
    /// <summary>
    /// The fill of a "stand here" area (hold pads, ready spots, capture zones). Leaving the area never empties it at
    /// once: the fill waits a short grace delay, then drains slower than it fills, and stepping back in carries on
    /// from where it is. Sensors flicker and tracked positions jump, so players who stand still look absent for moments.
    /// </summary>
    public sealed class HoldMeter
    {
        /// <summary>Default wait before the fill starts to drain, in seconds.</summary>
        public const float DefaultGraceSeconds = .75f;
        /// <summary>Default drain speed as a share of the fill speed.</summary>
        public const float DefaultDecayRatio = .5f;
        const float ShortestFillSeconds = .01f;

        readonly float fillPerSecond;
        readonly float graceSeconds;
        readonly float decayRatio;
        float awaySeconds;

        /// <param name="fillSeconds">Time to fill from empty to full.</param>
        /// <param name="graceSeconds">Wait after leaving before the fill starts to drain.</param>
        /// <param name="decayRatio">Drain speed as a share of the fill speed.</param>
        public HoldMeter(float fillSeconds, float graceSeconds = DefaultGraceSeconds, float decayRatio = DefaultDecayRatio)
        {
            fillPerSecond = 1f / Mathf.Max(ShortestFillSeconds, fillSeconds);
            this.graceSeconds = Mathf.Max(0f, graceSeconds);
            this.decayRatio = Mathf.Max(0f, decayRatio);
        }

        /// <summary>How full it is, 0..1.</summary>
        public float Fill { get; private set; }

        /// <summary>True once it is completely full.</summary>
        public bool IsFull => Fill >= 1f;

        /// <summary>Moves the fill on by one frame.</summary>
        /// <param name="occupied">True while someone stands in the area.</param>
        /// <param name="deltaSeconds">The frame's length.</param>
        public void Tick(bool occupied, float deltaSeconds)
        {
            if (occupied)
            {
                awaySeconds = 0f;
                Fill = Mathf.Min(1f, Fill + fillPerSecond * deltaSeconds);
                return;
            }
            float drainingBefore = Mathf.Max(0f, awaySeconds - graceSeconds);
            awaySeconds += deltaSeconds;
            float drainingNow = Mathf.Max(0f, awaySeconds - graceSeconds);
            Fill = Mathf.Max(0f, Fill - fillPerSecond * decayRatio * (drainingNow - drainingBefore));
        }

        /// <summary>Empties it, for a new round.</summary>
        public void Clear()
        {
            Fill = 0f;
            awaySeconds = 0f;
        }
    }
}
