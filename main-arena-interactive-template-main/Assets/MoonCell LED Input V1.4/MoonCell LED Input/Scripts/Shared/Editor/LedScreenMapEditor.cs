using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MoonCellLEDInput
{

    /// <summary>
    /// Visual inspector for <see cref="LedScreenMap"/>. Draws the floor as a grid of
    /// buttons laid out the way it looks in the real world; each button shows which
    /// controller-reported screen sits there.
    ///
    /// Workflow when the physical layout changes:
    ///  1. Click the two screens that traded places → they swap.
    ///  2. Select a screen and use Flip X / Flip Y if it was mounted mirrored.
    ///  3. Watch the live validation box — it flags holes and double-bookings.
    /// </summary>
    [CustomEditor(typeof(LedScreenMap))]
    public class LedScreenMapEditor : Editor
    {
        static readonly Color SelectedTint = new Color(1f, 0.8f, 0.3f);
        static readonly Color MovedTint = new Color(0.6f, 0.85f, 1f);
        static readonly Color BrokenTint = new Color(1f, 0.45f, 0.45f);

        Vector2Int _selected = new Vector2Int(-1, -1);

        /// <inheritdoc />
        public override void OnInspectorGUI()
        {
            var map = (LedScreenMap)target;

            DrawDefaultInspector();

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(
                "Grid below = the floor as it looks in the REAL world. Each button shows " +
                "the controller-reported screen (col,row) sitting at that spot.\n" +
                "Click two screens to swap them. Select one, then Flip X/Y for mirrored " +
                "mounting. Blue = moved from its reported spot, ↔/↕ = flipped.",
                MessageType.Info);

            DrawGrid(map);
            DrawSelectionTools(map);
            DrawFooter(map);
        }

        void DrawGrid(LedScreenMap map)
        {
            float width = (EditorGUIUtility.currentViewWidth - 40f) / map.ScreenCols;
            var button = new GUIStyle(EditorStyles.miniButton)
            {
                fontSize = 8,
                padding = new RectOffset(0, 0, 2, 2),
            };

            for (int py = 0; py < map.ScreenRows; py++)
            {
                EditorGUILayout.BeginHorizontal();
                for (int px = 0; px < map.ScreenCols; px++)
                {
                    var physical = new Vector2Int(px, py);
                    Vector2Int src = map.SourceAt(physical);
                    bool broken = src.x < 0;
                    bool moved = !broken && src != physical;
                    bool selected = physical == _selected;

                    string label = broken ? "!" : $"{src.x + 1},{src.y + 1}";
                    if (!broken)
                    {
                        if (map.GetFlipX(src.x, src.y)) label += "↔";
                        if (map.GetFlipY(src.x, src.y)) label += "↕";
                    }

                    GUI.backgroundColor = broken ? BrokenTint
                                        : selected ? SelectedTint
                                        : moved ? MovedTint
                                        : Color.white;

                    if (GUILayout.Button(new GUIContent(label,
                            broken ? "No screen maps here — fix with Reset or more swaps."
                                   : $"Controller screen ({src.x + 1},{src.y + 1}) shown at physical ({px + 1},{py + 1})"),
                            button, GUILayout.Width(width), GUILayout.Height(22)))
                        OnCellClicked(map, physical);
                }
                EditorGUILayout.EndHorizontal();
            }
            GUI.backgroundColor = Color.white;
        }

        void OnCellClicked(LedScreenMap map, Vector2Int physical)
        {
            if (_selected.x < 0)
            {
                _selected = physical; // first click: select
                return;
            }
            if (_selected == physical)
            {
                _selected = new Vector2Int(-1, -1); // same cell: deselect
                return;
            }

            Undo.RecordObject(map, "Swap LED Screens");
            map.SwapPhysical(_selected, physical);
            EditorUtility.SetDirty(map);
            _selected = new Vector2Int(-1, -1);
        }

        void DrawSelectionTools(LedScreenMap map)
        {
            if (_selected.x < 0) return;

            Vector2Int src = map.SourceAt(_selected);
            EditorGUILayout.Space(4);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(
                src.x < 0 ? $"Selected empty slot ({_selected.x + 1},{_selected.y + 1})"
                          : $"Selected: screen ({src.x + 1},{src.y + 1}) at physical ({_selected.x + 1},{_selected.y + 1}) — click another to swap",
                EditorStyles.miniLabel);

            using (new EditorGUI.DisabledScope(src.x < 0))
            {
                if (GUILayout.Button("Flip X", GUILayout.Width(52)))
                {
                    Undo.RecordObject(map, "Flip LED Screen X");
                    map.ToggleFlipX(_selected);
                    EditorUtility.SetDirty(map);
                }
                if (GUILayout.Button("Flip Y", GUILayout.Width(52)))
                {
                    Undo.RecordObject(map, "Flip LED Screen Y");
                    map.ToggleFlipY(_selected);
                    EditorUtility.SetDirty(map);
                }
            }
            if (GUILayout.Button("Deselect", GUILayout.Width(64)))
                _selected = new Vector2Int(-1, -1);
            EditorGUILayout.EndHorizontal();
        }

        void DrawFooter(LedScreenMap map)
        {
            EditorGUILayout.Space(4);

            List<string> problems = map.Validate();
            if (problems.Count > 0)
                EditorGUILayout.HelpBox(string.Join("\n", problems), MessageType.Error);

            if (GUILayout.Button("Reset To Identity (controller layout)"))
            {
                Undo.RecordObject(map, "Reset LED Screen Map");
                map.ResetIdentity();
                EditorUtility.SetDirty(map);
                _selected = new Vector2Int(-1, -1);
            }

            EditorGUILayout.Space(4);
            EditorGUILayout.HelpBox(
                "Export writes this layout into Settings/LedInputConfig.json (other config " +
                "fields are preserved), so the build loads it without opening Unity.",
                MessageType.None);
            if (GUILayout.Button("Export To LedInputConfig.json"))
                LedScreenMapConfigExporter.Export(map);
        }
    }
}