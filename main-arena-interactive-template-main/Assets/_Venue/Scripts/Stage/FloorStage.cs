using System;
using UnityEngine;

namespace LedVenue
{
    /// <summary>
    /// Where a game draws: the LED floor as a flat rectangle around the world's origin (1 unit = 1 metre,
    /// +X right, +Z towards the wall) and the LED wall as whatever the wall camera sees. Also turns sensor cells
    /// into places on that floor. The sizes come from the F3 page.
    /// </summary>
    public sealed class FloorStage : MonoBehaviour
    {
        const float QuadFacingDownDegrees = 90f;   // a Quad faces -Z; turned like this it faces up at the floor camera
        const float Half = .5f;

        [Tooltip("The camera that draws the LED floor, looking straight down.")]
        [SerializeField] Camera floorCamera;
        [Tooltip("The camera that draws the LED wall.")]
        [SerializeField] Camera wallCamera;

        /// <summary>The floor or wall changed size (F3 page): refit whatever fills them.</summary>
        public event Action LayoutChanged;

        /// <summary>The camera that draws the LED floor.</summary>
        public Camera FloorCamera => floorCamera;

        /// <summary>The camera that draws the LED wall.</summary>
        public Camera WallCamera => wallCamera;

        /// <summary>The floor's size in metres: X = left to right, Y = towards the wall.</summary>
        public Vector2 Size { get; private set; } = Vector2.one;

        /// <summary>The floor's sensor cells: columns, rows.</summary>
        public Vector2Int Grid { get; private set; } = Vector2Int.one;

        /// <summary>Sets the floor's size and sensor grid. Called by <see cref="VenueConfig"/>.</summary>
        public void SetFloor(Vector2 sizeMetres, Vector2Int grid)
        {
            Size = sizeMetres;
            Grid = grid;
            LayoutChanged?.Invoke();
        }

        /// <summary>True when the cell is on the floor.</summary>
        public bool Contains(Vector2Int cell) => cell.x >= 0 && cell.x < Grid.x && cell.y >= 0 && cell.y < Grid.y;

        /// <summary>The cell's centre on the floor picture, 0..1 from the bottom-left corner.</summary>
        public Vector2 CellToUv(Vector2Int cell) =>
            new Vector2((cell.x + Half) / Grid.x, 1f - (cell.y + Half) / Grid.y);

        /// <summary>A place on the floor picture (0..1 from the bottom-left corner) in the world.</summary>
        public Vector3 UvToWorld(Vector2 uv) => new Vector3((uv.x - Half) * Size.x, 0f, (uv.y - Half) * Size.y);

        /// <summary>The cell under a world position; may be off the floor (see <see cref="Contains"/>).</summary>
        public Vector2Int WorldToCell(Vector3 world) => new Vector2Int(
            Mathf.FloorToInt((world.x / Size.x + Half) * Grid.x),
            Mathf.FloorToInt((Half - world.z / Size.y) * Grid.y));

        /// <summary>Lays a Quad flat so it covers the whole LED floor.</summary>
        /// <param name="quad">A Unity Quad.</param>
        /// <param name="height">Height above the floor plane; higher quads draw over lower ones.</param>
        public void FillFloor(Transform quad, float height = 0f)
        {
            quad.SetPositionAndRotation(Vector3.up * height, Quaternion.Euler(QuadFacingDownDegrees, 0f, 0f));
            quad.localScale = new Vector3(Size.x, Size.y, 1f);
        }

        /// <summary>Stands a Quad in front of the wall camera so it covers the whole LED wall.</summary>
        /// <param name="quad">A Unity Quad.</param>
        /// <param name="distance">Distance from the wall camera, metres; nearer quads draw over farther ones.</param>
        public void FillWall(Transform quad, float distance)
        {
            Transform eye = wallCamera.transform;
            float height = 2f * distance * Mathf.Tan(wallCamera.fieldOfView * Half * Mathf.Deg2Rad);
            quad.SetPositionAndRotation(eye.position + eye.forward * distance, eye.rotation);
            quad.localScale = new Vector3(height * wallCamera.aspect, height, 1f);
        }
    }
}
