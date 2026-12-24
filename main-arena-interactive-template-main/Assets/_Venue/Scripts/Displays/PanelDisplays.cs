using System.Collections.Generic;
using UnityEngine;

namespace LedVenue
{
    // Where the set-up page (F3) is shown: on every screen that shows a
    // picture, plus the panel's own monitor. On an LED output the panel stays inside the part of the output
    // the LED actually shows (the game camera's viewport there, drawn from the output's top-left).
    public static class PanelDisplays
    {
        static readonly List<int> list = new();

        // 1-based display numbers: `home` first, then every other display a game camera draws on.
        public static List<int> All(int home, Camera ignore = null)
        {
            list.Clear();
            list.Add(home);
            foreach (var c in Camera.allCameras)
            {
                if (!c || c == ignore || c.targetTexture) continue;
                int d = c.targetDisplay + 1;
                if (!Application.isEditor && d > Display.displays.Length) continue;
                if (!list.Contains(d)) list.Add(d);
            }
            return list;
        }

        // The part of display `d` (normalised, origin bottom-left like Camera.rect) the game cameras draw on;
        // the whole output when nothing else draws there.
        public static Rect Area(int d, Camera ignore = null)
        {
            bool any = false;
            float xMin = 1, yMin = 1, xMax = 0, yMax = 0;
            foreach (var c in Camera.allCameras)
            {
                if (!c || c == ignore || c.targetTexture || c.targetDisplay != d - 1) continue;
                var r = c.rect;
                xMin = Mathf.Min(xMin, r.xMin); yMin = Mathf.Min(yMin, r.yMin);
                xMax = Mathf.Max(xMax, r.xMax); yMax = Mathf.Max(yMax, r.yMax);
                any = true;
            }
            if (!any || xMax - xMin < .05f || yMax - yMin < .05f) return new Rect(0, 0, 1, 1);
            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        // Fits a RectTransform (a child of an overlay canvas) to that area.
        public static void Fit(RectTransform frame, Rect area)
        {
            frame.anchorMin = area.min; frame.anchorMax = area.max;
            frame.offsetMin = frame.offsetMax = Vector2.zero;
        }
    }
}
