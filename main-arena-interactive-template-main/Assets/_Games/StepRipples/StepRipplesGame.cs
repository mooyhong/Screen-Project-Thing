using LedVenue;
using UnityEngine;

namespace Games
{
    /// <summary>
    /// The smallest useful game: a floor picture, a wall picture, and both answer every step. A step sends a ring over
    /// the floor and lights a column on the wall above it. Copy it to start your own.
    /// </summary>
    public sealed class StepRipplesGame : FloorGame
    {
        const int MostRipples = 32;                 // the same number as in StepRipplesFloor / StepRipplesWall.shader
        static readonly int RipplesId = Shader.PropertyToID("_Ripples");
        static readonly int ClockId = Shader.PropertyToID("_Clock");
        static readonly int FloorSizeId = Shader.PropertyToID("_FloorSize");

        [Tooltip("A Quad with the floor picture. It is stretched over the whole LED floor.")]
        [SerializeField] Renderer floorPicture;
        [Tooltip("A Quad with the wall picture. It is stretched over the whole LED wall.")]
        [SerializeField] Renderer wallPicture;
        [Tooltip("Distance of the wall picture from the wall camera, metres.")]
        [SerializeField, Min(1f)] float wallDistance = 20f;
        [Tooltip("Presses this close to a new ripple (metres) and this soon after it (seconds) belong to the same foot.")]
        [SerializeField, Min(0f)] float sameFootMetres = .4f;
        [SerializeField, Min(0f)] float sameFootSeconds = .5f;

        readonly Vector4[] ripples = new Vector4[MostRipples];    // xy = place on the floor 0..1, z = start time, w = 1 when used
        int nextRipple;
        Material floorMaterial, wallMaterial;

        // Held from the start: when the scene closes, the pictures may be gone before OnEnd frees their materials.
        void Awake()
        {
            floorMaterial = floorPicture.material;
            wallMaterial = wallPicture.material;
        }

        protected override void OnLayout()
        {
            Stage.FillFloor(floorPicture.transform);
            Stage.FillWall(wallPicture.transform, wallDistance);
            floorMaterial.SetVector(FloorSizeId, Stage.Size);
        }

        protected override void OnBegin() => ShowRipples();

        protected override void OnStep(FloorStep step)
        {
            if (IsSameFoot(step.Uv)) return;
            ripples[nextRipple] = new Vector4(step.Uv.x, step.Uv.y, Time.time, 1f);
            nextRipple = (nextRipple + 1) % MostRipples;
            ShowRipples();
        }

        // The shaders get the game's own clock, so a ripple's age never depends on how Unity counts _Time.
        void Update()
        {
            floorMaterial.SetFloat(ClockId, Time.time);
            wallMaterial.SetFloat(ClockId, Time.time);
        }

        protected override void OnEnd()
        {
            Destroy(floorMaterial);
            Destroy(wallMaterial);
        }

        // One foot covers several sensors, and each of them reports about six times a second.
        bool IsSameFoot(Vector2 uv)
        {
            foreach (Vector4 ripple in ripples)
            {
                if (ripple.w <= 0f || Time.time - ripple.z > sameFootSeconds) continue;
                Vector2 apart = Vector2.Scale(uv - (Vector2)ripple, Stage.Size);
                if (apart.magnitude < sameFootMetres) return true;
            }
            return false;
        }

        void ShowRipples()
        {
            floorMaterial.SetVectorArray(RipplesId, ripples);
            wallMaterial.SetVectorArray(RipplesId, ripples);
        }
    }
}
