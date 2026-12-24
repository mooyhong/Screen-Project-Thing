using System;
using System.IO;
using UnityEngine;

namespace MoonCellLEDInput
{
    /// <summary>
    /// Loads and serves <see cref="LedInputConfigData"/> from
    /// <c>Settings/LedInputConfig.json</c>. Drop one on a GameObject in the boot scene; a
    /// consumer such as <see cref="LedInputSystem"/> then reads <see cref="GetConfig"/> in
    /// its own <c>Start</c> and overrides its Inspector fields when the config is present.
    ///
    /// With no manager in the scene, <see cref="GetConfig"/> returns null and the consumer
    /// keeps its Inspector values — the config layer is opt-in.
    /// </summary>
    public class LedInputConfigManager : BaseConfigManager<LedInputConfigManager, LedInputConfigData>
    {
        [Header("Apply to")]
        [Tooltip("The LedInputSystem this config drives. Leave empty to auto-find the one in the scene.")]
        [SerializeField] LedInputSystem target;

        /// <inheritdoc />
        protected override string DefaultFileName => "LedInputConfig";

        /// <summary>
        /// Loads the config (via <see cref="BaseConfigManager{TManager,TConfig}.Awake"/>) and
        /// then pushes it into the target <see cref="LedInputSystem"/>. Runs in Awake so the
        /// values are in place before any component's <c>Start</c> — the LED system reads its
        /// grid and binds its socket there.
        /// </summary>
        protected override void Awake()
        {
            base.Awake();
            if (Instance != this) return; // a duplicate destroyed itself in base.Awake
            ApplyToTarget();
        }

        void ApplyToTarget()
        {
            LedInputSystem system = target != null ? target : FindAnyObjectByType<LedInputSystem>();
            if (system == null)
            {
                Debug.LogWarning("[LedInputConfig] No LedInputSystem to apply config to; " +
                                 "assign one on the manager or add it to the scene.", this);
                return;
            }
            system.ApplyConfig(Config, LoadReferencedScreenMap());
        }

        /// <summary>
        /// The loaded configuration, or null when no manager is in the scene. Read it in a
        /// consumer's <c>Start</c> and fall back to Inspector values on null.
        /// </summary>
        public static LedInputConfigData GetConfig()
        {
            if (Instance == null)
            {
                Debug.LogError("LedInputConfigManager instance not found!");
                return null;
            }
            return Instance.Config;
        }

        /// <summary>
        /// Loads the screen-map file named by <see cref="LedInputConfigData.screenMapFile"/>
        /// from the same Settings folder, or null when it is unset, missing, or malformed —
        /// in which case the caller should treat the map as identity. Feed the result to
        /// <see cref="LedScreenMap.CreateFromData"/> for a live map.
        /// </summary>
        public static LedScreenMapData GetScreenMapData()
        {
            if (Instance == null)
            {
                Debug.LogError("LedInputConfigManager instance not found!");
                return null;
            }
            return Instance.LoadReferencedScreenMap();
        }

        LedScreenMapData LoadReferencedScreenMap()
        {
            string file = Config?.screenMapFile;
            if (string.IsNullOrWhiteSpace(file))
                return null; // no remap configured — identity

            string path = Path.Combine(SettingsDirectory, file);
            if (!File.Exists(path))
            {
                Debug.LogWarning($"[LedInputConfig] screenMapFile '{file}' not found at {path}; using identity.");
                return null;
            }

            try
            {
                var data = JsonUtility.FromJson<LedScreenMapData>(File.ReadAllText(path));
                if (data == null)
                    Debug.LogWarning($"[LedInputConfig] screenMapFile '{file}' is empty or malformed; using identity.");
                return data;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[LedInputConfig] Failed to read screenMapFile '{file}': {e.Message}");
                return null;
            }
        }
    }
}
