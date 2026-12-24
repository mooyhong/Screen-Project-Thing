using UnityEngine;

namespace LedVenue
{
    /// <summary>
    /// Everything that is not a game: the floor and wall cameras, the LED floor sensors, the screens, the F3 page
    /// and the admin screen. It is made from Resources/VenueRig.prefab before the first scene opens and stays for
    /// the whole run, so switching scenes never re-opens the floor's port or moves a window, and any game scene can
    /// be played by itself in the Editor.
    /// </summary>
    public sealed class VenueRig : MonoBehaviour
    {
        /// <summary>The prefab's name in a Resources folder.</summary>
        public const string PrefabName = "VenueRig";
        const int FramesPerSecond = 60;     // uncapped, a venue PC would run flat out all day

        [SerializeField] FloorStage stage;
        [SerializeField] FloorInput floorInput;
        [SerializeField] SceneSwitcher scenes;
        [SerializeField] VenueConfig config;

        /// <summary>The rig of this run, or null when its prefab is missing.</summary>
        public static VenueRig Instance { get; private set; }

        /// <summary>The LED floor and wall as a place to draw.</summary>
        public FloorStage Stage => stage;

        /// <summary>The steps on the LED floor.</summary>
        public FloorInput FloorInput => floorInput;

        /// <summary>Switches between the game scenes of this project.</summary>
        public SceneSwitcher Scenes => scenes;

        /// <summary>The venue's settings (F3 page, venue_config.json).</summary>
        public VenueConfig Config => config;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void CreateFromPrefab()
        {
            if (Instance) return;
            var prefab = Resources.Load<VenueRig>(PrefabName);
            if (!prefab)
            {
                Debug.LogError($"[VenueRig] Resources/{PrefabName}.prefab is missing: no screens, no floor input.");
                return;
            }
            VenueRig rig = Instantiate(prefab);
            rig.name = PrefabName;
            DontDestroyOnLoad(rig.gameObject);
        }

        void Awake()
        {
            Instance = this;
            Application.runInBackground = true;   // the LEDs must go on while staff click on the PC monitor
            Application.targetFrameRate = FramesPerSecond;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }
    }
}
