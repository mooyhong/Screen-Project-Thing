using UnityEngine;

namespace LedVenue
{
    /// <summary>The loudness of the whole program: the venue's volume and mute, faded out while a scene switches.</summary>
    public sealed class MasterVolume : MonoBehaviour
    {
        float level = 1f;
        float fade = 1f;
        bool muted;

        /// <summary>Sets the venue's volume (0..1) and mute.</summary>
        public void Set(float volume, bool mute)
        {
            level = Mathf.Clamp01(volume);
            muted = mute;
            Apply();
        }

        /// <summary>Sets how much of the volume is heard during a scene switch: 1 = all, 0 = none.</summary>
        public void SetFade(float heard)
        {
            fade = Mathf.Clamp01(heard);
            Apply();
        }

        void Apply() => AudioListener.volume = muted ? 0f : level * fade;
    }
}
