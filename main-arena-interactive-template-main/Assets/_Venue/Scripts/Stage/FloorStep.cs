using UnityEngine;

namespace LedVenue
{
    /// <summary>One press on the LED floor. A foot that stays down is reported again several times a second.</summary>
    public readonly struct FloorStep
    {
        /// <summary>Creates a step.</summary>
        public FloorStep(Vector2Int cell, Vector2 uv, Vector3 position)
        {
            Cell = cell;
            Uv = uv;
            Position = position;
        }

        /// <summary>The sensor cell: column from the left, row from the top.</summary>
        public Vector2Int Cell { get; }

        /// <summary>The cell's centre on the floor picture, 0..1 from the bottom-left corner.</summary>
        public Vector2 Uv { get; }

        /// <summary>The cell's centre in the world, on the floor plane (1 unit = 1 metre).</summary>
        public Vector3 Position { get; }
    }
}
