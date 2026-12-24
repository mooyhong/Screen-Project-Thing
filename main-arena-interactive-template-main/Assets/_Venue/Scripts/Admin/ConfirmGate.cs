using System.Collections.Generic;

namespace LedVenue
{
    /// <summary>
    /// Second-click confirmation for actions that end a round or close the game: the first click arms the
    /// action, a second click within the window carries it out, so one stray click never does it.
    /// </summary>
    public sealed class ConfirmGate
    {
        readonly float windowSeconds;
        readonly Dictionary<string, float> armedUntil = new();

        /// <param name="windowSeconds">How long after the first click the second click still counts.</param>
        public ConfirmGate(float windowSeconds)
        {
            this.windowSeconds = windowSeconds;
        }

        /// <summary>How long after the first click the second click still counts.</summary>
        public float WindowSeconds => windowSeconds;

        /// <summary>Arms the action on the first click; true on a second click inside the window (and disarms it).</summary>
        public bool TryConfirm(string action, float now)
        {
            if (IsArmed(action, now))
            {
                armedUntil.Remove(action);
                return true;
            }
            armedUntil[action] = now + windowSeconds;
            return false;
        }

        /// <summary>True while the action waits for its second click.</summary>
        public bool IsArmed(string action, float now) => armedUntil.TryGetValue(action, out float until) && now <= until;
    }
}
