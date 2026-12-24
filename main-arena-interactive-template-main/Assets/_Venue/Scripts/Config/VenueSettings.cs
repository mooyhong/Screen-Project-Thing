using System;
using MoonCellLEDInput;
using UnityEngine;

namespace LedVenue
{
    /// <summary>
    /// One venue's settings, exactly as they are written in venue_config.json. The values here are the template's
    /// defaults, used until a PC has its own file. The fields are public because their names are the file's keys.
    /// </summary>
    [Serializable]
    public sealed class VenueSettings
    {
        [Header("Screens: the game's display numbers (1 = Display 1), 0 = none")]
        public int pcOut = 1;
        public int floorOut = 2;
        public int wallOut = 3;
        public int kioskOut;

        /// <summary>At every start, tell the screens apart by their sizes, so the numbers above are only a fallback.</summary>
        public bool findScreensByResolution = true;

        /// <summary>Keep the LED floor and wall above other programs. The PC monitor never is.</summary>
        public bool ledWindowsOnTop = true;

        [Header("The LEDs' own pixels, drawn from the output's top-left (0 = the whole output)")]
        public int ledFloorW = 2944;
        public int ledFloorH = 1408;
        public int ledWallW = 8192;
        public int ledWallH = 2160;

        [Header("What each output reports to Windows, when that is bigger than its LED (0 = the LED's pixels)")]
        public int floorScreenW;
        public int floorScreenH;
        public int wallScreenW;
        public int wallScreenH;

        [Header("The PC monitor")]
        public int pcScreenW = 1920;
        public int pcScreenH = 1080;

        [Header("Show")]
        /// <summary>Minutes each scene stays before the next one opens by itself (0 = only by hand).</summary>
        public float sceneMinutes;
        public float masterVolume = .8f;
        public bool muted;

        [Header("The LED floor in metres. NOT MEASURED: worked out from 2944 x 1408 pixels at 3.9 mm each")]
        public float floorWidth = 11.5f;
        public float floorDepth = 5.5f;

        /// <summary>The LED floor's sensors: where they are read from, their grid and orientation, stuck-sensor muting.</summary>
        public LedInputConfigData floorSensors = new LedInputConfigData { gridCols = 92, gridRows = 88 };

        /// <summary>The size the LED floor's output reports to Windows.</summary>
        public Vector2Int FloorOutputSize => OutputSize(floorScreenW, floorScreenH, FloorPixels);

        /// <summary>The size the LED wall's output reports to Windows.</summary>
        public Vector2Int WallOutputSize => OutputSize(wallScreenW, wallScreenH, WallPixels);

        /// <summary>The PC monitor's size.</summary>
        public Vector2Int PcScreenSize => new Vector2Int(pcScreenW, pcScreenH);

        /// <summary>The LED floor's own pixels.</summary>
        public Vector2Int FloorPixels => new Vector2Int(ledFloorW, ledFloorH);

        /// <summary>The LED wall's own pixels.</summary>
        public Vector2Int WallPixels => new Vector2Int(ledWallW, ledWallH);

        static Vector2Int OutputSize(int width, int height, Vector2Int ledPixels) =>
            width > 0 && height > 0 ? new Vector2Int(width, height) : ledPixels;
    }
}
