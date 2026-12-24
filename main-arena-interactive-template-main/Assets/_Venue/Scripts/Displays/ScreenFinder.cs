using System;
using System.Collections.Generic;
using UnityEngine;

namespace LedVenue
{
    /// <summary>Which monitor is what, told from the monitors' sizes. Numbers are the game's (1 = Display 1), 0 = not found.</summary>
    public readonly struct FoundScreens
    {
        /// <summary>Creates a result.</summary>
        public FoundScreens(int floor, int wall, int pc)
        {
            Floor = floor;
            Wall = wall;
            Pc = pc;
        }

        /// <summary>The LED floor's display.</summary>
        public int Floor { get; }

        /// <summary>The LED wall's display.</summary>
        public int Wall { get; }

        /// <summary>The PC monitor's display.</summary>
        public int Pc { get; }
    }

    /// <summary>
    /// Finds the LED floor, the LED wall and the PC monitor by their sizes. Unity numbers the Windows main display 1
    /// and the rest in Windows' own order, which changes when a cable is moved; the sizes do not.
    /// </summary>
    /// <remarks>
    /// Exact sizes win over shapes, so a monitor that is exactly the wall is never taken as the floor. The PC monitor
    /// is the one of exactly its size, otherwise the most 16:9 one left over.
    /// </remarks>
    public static class ScreenFinder
    {
        const float LedAspectTolerance = .08f;      // relative difference in shape still counted as "this LED"
        const float PcAspect = 16f / 9f;
        const int NotFound = 0;

        /// <summary>Looks through the monitors.</summary>
        /// <param name="monitors">Every monitor's size, in the game's display order.</param>
        /// <param name="floorSize">The size the LED floor's output reports.</param>
        /// <param name="wallSize">The size the LED wall's output reports.</param>
        /// <param name="pcSize">The PC monitor's size.</param>
        public static FoundScreens Find(IReadOnlyList<Vector2Int> monitors, Vector2Int floorSize, Vector2Int wallSize, Vector2Int pcSize)
        {
            var free = new List<int>();
            for (int i = 0; i < monitors.Count; i++)
                if (monitors[i].x > 0 && monitors[i].y > 0) free.Add(i + 1);

            int floor = TakeExact(monitors, free, floorSize);
            int wall = TakeExact(monitors, free, wallSize);
            if (floor == NotFound) floor = TakeByShape(monitors, free, floorSize);
            if (wall == NotFound) wall = TakeByShape(monitors, free, wallSize);
            int pc = TakeExact(monitors, free, pcSize);
            if (pc == NotFound) pc = TakeByShape(monitors, free, PcAspect, float.MaxValue);
            return new FoundScreens(floor, wall, pc);
        }

        static int TakeExact(IReadOnlyList<Vector2Int> monitors, List<int> free, Vector2Int size)
        {
            int index = free.FindIndex(number => monitors[number - 1] == size);
            return Take(free, index);
        }

        static int TakeByShape(IReadOnlyList<Vector2Int> monitors, List<int> free, Vector2Int size) =>
            size.x > 0 && size.y > 0 ? TakeByShape(monitors, free, Aspect(size), LedAspectTolerance) : NotFound;

        static int TakeByShape(IReadOnlyList<Vector2Int> monitors, List<int> free, float aspect, float tolerance)
        {
            int best = -1;
            float smallest = tolerance;
            for (int i = 0; i < free.Count; i++)
            {
                float difference = Math.Abs(Aspect(monitors[free[i] - 1]) - aspect) / aspect;
                if (difference > smallest) continue;
                smallest = difference;
                best = i;
            }
            return Take(free, best);
        }

        static int Take(List<int> free, int index)
        {
            if (index < 0) return NotFound;
            int number = free[index];
            free.RemoveAt(index);
            return number;
        }

        static float Aspect(Vector2Int size) => size.x / (float)size.y;
    }
}
