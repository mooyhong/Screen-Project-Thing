using System;
using System.IO;
using System.Linq;
using MoonCellLEDInput;
using UnityEngine;

namespace LedVenue
{
    /// <summary>
    /// Loads this PC's venue_config.json (next to the game; the project folder in the Editor), puts it into the
    /// screens, the floor sensors and the sound, and saves changes. One build can go to any venue: copy the game,
    /// press F3, type the venue in, save.
    /// </summary>
    [DefaultExecutionOrder(BeforeFloorSensors)]
    [RequireComponent(typeof(LedInputSystem), typeof(VenueDisplays), typeof(SceneSwitcher))]
    public sealed class VenueConfig : MonoBehaviour
    {
        const int BeforeFloorSensors = -40;     // LedInputSystem opens its port in Start, so the settings go in first
        const string LogTag = "[Venue] ";
        const string FileName = "venue_config.json";
        const float SmallestFloorMetres = .5f;
        const float SecondsPerMinute = 60f;

        LedInputSystem sensors;
        VenueDisplays displays;
        SceneSwitcher scenes;
        FloorStage stage;
        MasterVolume sound;
        SceneCurtain curtain;
        int sensorPresses;
        float lastPressAt = float.NegativeInfinity;
        string startedWithInput;

        /// <summary>The settings went into the game (start, F3 page, admin screen).</summary>
        public event Action Applied;

        /// <summary>The settings in use. After changing them call <see cref="Apply"/>, and <see cref="Save"/> to keep them.</summary>
        public VenueSettings Settings { get; private set; } = new VenueSettings();

        /// <summary>Which display shows what right now.</summary>
        public ScreenRoles Roles { get; private set; }

        /// <summary>What the last load, save or apply did, for people.</summary>
        public string Status { get; private set; } = "";

        /// <summary>This PC's settings file.</summary>
        public static string FilePath => Path.GetFullPath(Path.Combine(Application.dataPath, "..", FileName));

        /// <summary>Where the floor is read from, how many presses came in and when the last one was.</summary>
        public string FloorInputStatus
        {
            get
            {
                string pending = startedWithInput == InputAddress ? "" : " (new port / source after a restart)";
                string last = float.IsNegativeInfinity(lastPressAt) ? "no step received yet" : $"last step {Time.unscaledTime - lastPressAt:0.0} s ago";
                return $"LED floor via {sensors.SourceDescription}{pending}, grid {sensors.GridCols}x{sensors.GridRows}: {sensorPresses} sensor presses, {last}";
            }
        }

        string InputAddress => $"{Settings.floorSensors.inputSource} {Settings.floorSensors.port} {Settings.floorSensors.bridgeUrl}";

        void Awake()
        {
            sensors = GetComponent<LedInputSystem>();
            displays = GetComponent<VenueDisplays>();
            scenes = GetComponent<SceneSwitcher>();
            stage = GetComponent<FloorStage>();
            sound = GetComponent<MasterVolume>();
            curtain = GetComponent<SceneCurtain>();
            Roles = ResolveRoles();
            sensors.OnRawSensorPress.AddListener(CountPress);
        }

        void Start()
        {
            if (File.Exists(FilePath)) Load();
            else Status = $"No {FileName} on this PC yet: the template's defaults are in use. Save to keep them.";
            string loaded = Status;
            Apply();
            startedWithInput = InputAddress;
            Status = loaded;
            Debug.Log($"{LogTag}{Status} Screens: {Roles.Summary}", this);
        }

        void OnDestroy() => sensors.OnRawSensorPress.RemoveListener(CountPress);

        /// <summary>Reads venue_config.json again. A file that can't be read leaves the settings as they are.</summary>
        /// <returns>True when it was read.</returns>
        public bool Load()
        {
            try
            {
                Settings = JsonUtility.FromJson<VenueSettings>(File.ReadAllText(FilePath)) ?? new VenueSettings();
                Status = $"Loaded {FilePath}.";
                return true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
            {
                Status = $"Could not read {FileName}: {e.Message}";
                Debug.LogWarning(LogTag + Status, this);
                return false;
            }
        }

        /// <summary>Writes the settings to venue_config.json.</summary>
        public void Save()
        {
            try
            {
                File.WriteAllText(FilePath, JsonUtility.ToJson(Settings, true));
                Status = $"Saved {DateTime.Now:HH:mm:ss}: {FilePath}";
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Status = $"Could not save {FileName}: {e.Message}";
                Debug.LogWarning(LogTag + Status, this);
            }
        }

        /// <summary>Puts the settings into the running game.</summary>
        public void Apply()
        {
            VenueSettings s = Settings;
            s.floorWidth = Mathf.Max(SmallestFloorMetres, s.floorWidth);
            s.floorDepth = Mathf.Max(SmallestFloorMetres, s.floorDepth);
            s.floorSensors.gridCols = Mathf.Max(1, s.floorSensors.gridCols);
            s.floorSensors.gridRows = Mathf.Max(1, s.floorSensors.gridRows);

            Roles = ResolveRoles();
            s.floorSensors.targetDisplay = Mathf.Max(0, Roles.Floor - 1);
            sensors.ApplyConfig(s.floorSensors, null);
            displays.Apply(Roles, s.FloorPixels, s.WallPixels);
            stage.SetFloor(new Vector2(s.floorWidth, s.floorDepth), new Vector2Int(s.floorSensors.gridCols, s.floorSensors.gridRows));
            curtain.SetDisplays(Roles.PublicDisplays);
            ApplyShow();
            Status = "Applied to the game (not saved yet).";
            Applied?.Invoke();
        }

        /// <summary>Sets the volume (0..1) and saves it.</summary>
        public void SetVolume(float volume)
        {
            Settings.masterVolume = volume;
            ApplyShowAndSave();
        }

        /// <summary>Mutes or unmutes and saves it.</summary>
        public void SetMuted(bool muted)
        {
            Settings.muted = muted;
            ApplyShowAndSave();
        }

        /// <summary>Sets the minutes each scene stays (0 = only by hand) and saves it.</summary>
        public void SetSceneMinutes(float minutes)
        {
            Settings.sceneMinutes = minutes;
            ApplyShowAndSave();
        }

        void ApplyShowAndSave()
        {
            ApplyShow();
            Save();
            Applied?.Invoke();
        }

        void ApplyShow()
        {
            Settings.masterVolume = Mathf.Clamp01(Settings.masterVolume);
            Settings.sceneMinutes = Mathf.Max(0f, Settings.sceneMinutes);
            sound.Set(Settings.masterVolume, Settings.muted);
            scenes.SetAutoRotateSeconds(Settings.sceneMinutes * SecondsPerMinute);
        }

        ScreenRoles ResolveRoles()
        {
            var monitors = Display.displays.Select(d => new Vector2Int(d.systemWidth, d.systemHeight)).ToArray();
            return ScreenRoles.Resolve(Settings, monitors, Application.isEditor);
        }

        void CountPress(int column, int row)
        {
            sensorPresses++;
            lastPressAt = Time.unscaledTime;
        }
    }
}
