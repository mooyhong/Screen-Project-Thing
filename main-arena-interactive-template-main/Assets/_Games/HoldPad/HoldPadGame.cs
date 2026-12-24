using LedVenue;
using UnityEngine;

namespace Games
{
    /// <summary>
    /// The "stand here to fill" sample: a pad on the floor fills while someone stands on it, the wall shows the level,
    /// and a full pad jumps somewhere else. The fill never resets when a foot is lost for a moment (see <see cref="HoldMeter"/>).
    /// </summary>
    public sealed class HoldPadGame : FloorGame
    {
        const float NeverStepped = float.NegativeInfinity;
        const float PictureHeight = 0f, PadHeight = .1f;
        static readonly int FillId = Shader.PropertyToID("_Fill");
        static readonly int FlashId = Shader.PropertyToID("_Flash");

        [Header("Pictures (Quads)")]
        [SerializeField] Renderer floorPicture;
        [SerializeField] Renderer pad;
        [SerializeField] Renderer wallPicture;
        [Tooltip("Distance of the wall picture from the wall camera, metres.")]
        [SerializeField, Min(1f)] float wallDistance = 20f;

        [Header("The pad")]
        [Tooltip("Metres across.")]
        [SerializeField, Min(.2f)] float padSize = 1.4f;
        [Tooltip("Seconds of standing to fill it. Keep it under the floor's stuck-sensor time (F3 page, 3 s), or a still foot is muted before the pad is full.")]
        [SerializeField, Min(.1f)] float fillSeconds = 2f;
        [Tooltip("Seconds without a press before the pad counts as empty. The floor repeats a held cell about every .17 s.")]
        [SerializeField, Min(.05f)] float contactSeconds = .35f;
        [Tooltip("Wait after leaving before the fill starts to drain, seconds.")]
        [SerializeField, Range(.5f, 1f)] float graceSeconds = HoldMeter.DefaultGraceSeconds;
        [Tooltip("Drain speed as a share of the fill speed.")]
        [SerializeField, Range(0f, 1f)] float decayRatio = HoldMeter.DefaultDecayRatio;
        [Tooltip("Seconds the wall flashes when the pad is full.")]
        [SerializeField, Min(.1f)] float flashSeconds = 1.2f;

        HoldMeter meter;
        float lastPressAt = NeverStepped;
        float flash;
        Material padMaterial, wallMaterial;

        // Held from the start: when the scene closes, the pictures may be gone before OnEnd frees their materials.
        void Awake()
        {
            padMaterial = pad.material;
            wallMaterial = wallPicture.material;
        }

        /// <summary>How full the pad is, 0..1.</summary>
        public float Fill => meter?.Fill ?? 0f;

        /// <summary>How many pads have been filled since the scene opened.</summary>
        public int PadsFilled { get; private set; }

        /// <summary>The pad's centre on the floor.</summary>
        public Vector3 PadPosition => pad.transform.position;

        protected override void OnLayout()
        {
            Stage.FillFloor(floorPicture.transform, PictureHeight);
            Stage.FillWall(wallPicture.transform, wallDistance);
            pad.transform.localScale = new Vector3(padSize, padSize, 1f);
            PlacePad(Vector2.one * .5f);
        }

        protected override void OnBegin() => meter = new HoldMeter(fillSeconds, graceSeconds, decayRatio);

        protected override void OnStep(FloorStep step)
        {
            Vector3 apart = step.Position - PadPosition;
            apart.y = 0f;
            if (apart.magnitude <= padSize * .5f) lastPressAt = Time.time;
        }

        void Update()
        {
            if (meter == null) return;
            meter.Tick(Time.time - lastPressAt <= contactSeconds, Time.deltaTime);
            if (meter.IsFull) MoveOn();
            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime / flashSeconds);
            padMaterial.SetFloat(FillId, meter.Fill);
            wallMaterial.SetFloat(FillId, meter.Fill);
            wallMaterial.SetFloat(FlashId, flash);
        }

        protected override void OnEnd()
        {
            Destroy(padMaterial);
            Destroy(wallMaterial);
        }

        void MoveOn()
        {
            PadsFilled++;
            flash = 1f;
            meter.Clear();
            lastPressAt = NeverStepped;
            PlacePad(new Vector2(Random.value, Random.value));
        }

        // `place` is 0..1 over the part of the floor where the whole pad fits.
        void PlacePad(Vector2 place)
        {
            Vector2 margin = new Vector2(padSize / Stage.Size.x, padSize / Stage.Size.y) * .5f;
            Vector2 uv = new Vector2(Mathf.Lerp(margin.x, 1f - margin.x, place.x), Mathf.Lerp(margin.y, 1f - margin.y, place.y));
            pad.transform.SetPositionAndRotation(Stage.UvToWorld(uv) + Vector3.up * PadHeight, Quaternion.Euler(90f, 0f, 0f));
        }
    }
}
