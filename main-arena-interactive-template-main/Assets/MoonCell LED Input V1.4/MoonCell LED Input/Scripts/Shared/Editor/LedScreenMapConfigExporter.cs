using System.IO;
using UnityEditor;
using UnityEngine;

namespace MoonCellLEDInput
{
    /// <summary>
    /// Exports a visually-authored <see cref="LedScreenMap"/> to its own JSON file in the
    /// runtime Settings folder (named after the asset, e.g. <c>LedScreenMap.json</c>), then
    /// points <c>LedInputConfig.json</c>'s <see cref="LedInputConfigData.screenMapFile"/> at
    /// it — preserving every other value already in the config. The map lives in a separate
    /// file so it can be swapped or version-controlled on its own.
    ///
    /// The Settings folder is resolved exactly as <see cref="BaseConfigManager{TManager,TConfig}"/>
    /// does — the parent of <see cref="Application.dataPath"/>, i.e. the project root in the
    /// editor and the game root in a build — so editor exports and runtime loads agree.
    /// </summary>
    public static class LedScreenMapConfigExporter
    {
        const string ConfigFileName = "LedInputConfig.json";
        const string SettingsFolderName = "Settings";

        /// <summary>Absolute path of the config file the runtime loads.</summary>
        public static string ConfigPath =>
            Path.Combine(SettingsDirectory, ConfigFileName);

        static string SettingsDirectory =>
            Path.Combine(Directory.GetParent(Application.dataPath).FullName, SettingsFolderName);

        /// <summary>
        /// Writes <paramref name="map"/> to <c>Settings/{asset name}.json</c> and references
        /// it from LedInputConfig.json (creating the config from defaults when absent, else
        /// preserving its other fields). Reveals the map file. Layout problems are surfaced
        /// but do not block the export — you may be exporting a work-in-progress on purpose.
        /// </summary>
        public static void Export(LedScreenMap map)
        {
            if (map == null) return;

            var problems = map.Validate();
            if (problems.Count > 0 &&
                !EditorUtility.DisplayDialog(
                    "Export screen map with problems?",
                    "This layout has unresolved issues:\n\n" + string.Join("\n", problems) +
                    "\n\nExport anyway?",
                    "Export anyway", "Cancel"))
                return;

            Directory.CreateDirectory(SettingsDirectory);

            // 1. The map, in its own file named after the asset.
            string mapFileName = map.name + ".json";
            string mapPath = Path.Combine(SettingsDirectory, mapFileName);
            File.WriteAllText(mapPath, JsonUtility.ToJson(map.ToData(), true));

            // 2. Point the config at it, keeping every other field intact.
            string configPath = ConfigPath;
            LedInputConfigData config = null;
            if (File.Exists(configPath))
                config = JsonUtility.FromJson<LedInputConfigData>(File.ReadAllText(configPath));
            if (config == null)
                config = new LedInputConfigData();

            config.screenMapFile = mapFileName;
            File.WriteAllText(configPath, JsonUtility.ToJson(config, true));

            AssetDatabase.Refresh();

            Debug.Log($"[LedScreenMap] Exported '{map.name}' to {mapPath} and referenced it " +
                      $"from {configPath} (screenMapFile = \"{mapFileName}\").", map);
            EditorUtility.RevealInFinder(mapPath);
        }
    }
}
