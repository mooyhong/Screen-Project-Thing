using UnityEngine;
using System;
using System.IO;

namespace MoonCellLEDInput
{
    /// <summary>
    /// Singleton MonoBehaviour that round-trips a plain <typeparamref name="TConfig"/>
    /// data class to <c>{gameRoot}/Settings/{fileName}.json</c> via <see cref="JsonUtility"/>.
    ///
    /// Drop a subclass on a GameObject in the boot scene: on <see cref="Awake"/> it loads
    /// the JSON (creating a default file when none exists) and exposes it through
    /// <see cref="Config"/>. Consumers read the config in their own <c>Start</c> and treat
    /// their Inspector values as fallbacks — see the subclass's static <c>GetConfig</c>.
    ///
    /// Ported from the LED Paper Arena config system so Moon Cell installations can be
    /// re-tuned on site by editing JSON, without a rebuild.
    /// </summary>
    public abstract class BaseConfigManager<TManager, TConfig> : MonoBehaviour
        where TManager : BaseConfigManager<TManager, TConfig>
        where TConfig : class, new()
    {
        /// <summary>The live manager, or null when none is in the scene.</summary>
        public static TManager Instance { get; private set; }

        [Tooltip("File name (without extension) under the Settings folder. Blank = the subclass default.")]
        public string fileName;
        [Tooltip("Folder next to the shipping game that holds the JSON files.")]
        public string settingsFolderName = "Settings";
        [Tooltip("Log load/save paths.")]
        public bool debugMode = false;

        /// <summary>The loaded configuration. Never null after <see cref="Awake"/>.</summary>
        public TConfig Config;
        private string filePath;

        /// <summary>
        /// Absolute path of the folder holding the JSON files — next to the game in a build,
        /// the project root in the editor. Use it to resolve sibling files a config references
        /// by name.
        /// </summary>
        public string SettingsDirectory => GetSettingsDirectory();

        /// <summary>File name used when <see cref="fileName"/> is left blank.</summary>
        protected abstract string DefaultFileName { get; }

        protected virtual void Awake()
        {
            if (Instance != null)
            {
                Destroy(gameObject);
                return;
            }

            Instance = (TManager)this;
            DontDestroyOnLoad(gameObject);

            if (string.IsNullOrEmpty(fileName))
                fileName = DefaultFileName;

            filePath = Path.Combine(GetSettingsDirectory(), $"{fileName}.json");
            LoadConfig();
        }

        protected virtual void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        /// <summary>
        /// Resolves the settings folder that sits next to the shipping game (e.g. {gameRoot}/Settings).
        /// In a standalone build the game root is the parent of the *_Data folder that
        /// <see cref="Application.dataPath"/> points to; in the Editor it resolves to the project folder.
        /// </summary>
        private string GetSettingsDirectory()
        {
            string gameRoot = Directory.GetParent(Application.dataPath)?.FullName ?? Application.dataPath;
            return Path.Combine(gameRoot, settingsFolderName);
        }

        /// <summary>Writes <see cref="Config"/> back to its JSON file, creating the folder if needed.</summary>
        public void SaveConfig()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(filePath));
                string json = JsonUtility.ToJson(Config, true);
                File.WriteAllText(filePath, json);
                if (debugMode)
                    Debug.Log($"{fileName} Saved to: {filePath}");
            }
            catch (IOException e)
            {
                Debug.LogWarning($"Failed to save {fileName} to {filePath}: {e.Message}");
            }
            catch (UnauthorizedAccessException e)
            {
                Debug.LogWarning($"No write access for {fileName} at {filePath}: {e.Message}");
            }
        }

        /// <summary>Loads the JSON file into <see cref="Config"/>, writing a default file when none exists.</summary>
        public void LoadConfig()
        {
            if (debugMode)
                Debug.Log($"Load {fileName} from: {filePath}");

            if (File.Exists(filePath))
            {
                string json = File.ReadAllText(filePath);
                Config = JsonUtility.FromJson<TConfig>(json);
            }
            else
            {
                if (debugMode)
                    Debug.Log($"No {fileName} file exists, creating default...");

                Config = new TConfig();
                SaveConfig();
            }
        }
    }
}
