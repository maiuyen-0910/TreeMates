using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TreeMates
{
    internal sealed class LevelEditorWindow : EditorWindow
    {
        private readonly char[,] grid = new char[7, 7];
        private readonly bool[,] covers = new bool[7, 7];
        private LevelDefinition asset;
        private LevelDefinition draft;
        private Vector2 scroll;
        private int selectedPlant;
        private int width;
        private int height;
        private string report;
        private MessageType reportType;

        [MenuItem("TreeMates/Levels/Level Editor")]
        private static void Open()
        {
            var window = GetWindow<LevelEditorWindow>("Level Editor");
            window.minSize = new Vector2(540, 420);
            if (Selection.activeObject is LevelDefinition level)
            {
                window.Load(level);
            }
        }

        private void OnDisable()
        {
            ChapterLevelGenerator.DestroyDraft(draft);
        }

        private void OnGUI()
        {
            var selection = (LevelDefinition)EditorGUILayout.ObjectField("Level", asset, typeof(LevelDefinition), false);
            if (selection != asset)
            {
                Load(selection);
            }

            if (draft == null)
            {
                return;
            }

            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUI.BeginChangeCheck();
            draft.displayName = EditorGUILayout.TextField("Display name", draft.displayName);
            draft.environment = (EnvironmentType)EditorGUILayout.EnumPopup("Environment", draft.environment);
            draft.moveLimit = EditorGUILayout.IntSlider("Move limit", draft.moveLimit, 1, 100);
            draft.threeStarMoves = Math.Max(0, EditorGUILayout.IntField("Three-star moves", draft.threeStarMoves));
            draft.twoStarMoves = Math.Max(draft.threeStarMoves, EditorGUILayout.IntField("Two-star moves", draft.twoStarMoves));
            width = EditorGUILayout.IntSlider("Width", width, 1, 7);
            height = EditorGUILayout.IntSlider("Height", height, 1, 7);
            DrawGrid();
            DrawPlants();
            if (EditorGUI.EndChangeCheck())
            {
                report = null;
            }

            EditorGUILayout.EndScrollView();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Run solver"))
                {
                    Check(false);
                }

                if (GUILayout.Button("Save"))
                {
                    Check(true);
                }

                if (GUILayout.Button("Reload"))
                {
                    Load(asset);
                }
            }

            if (!string.IsNullOrEmpty(report))
            {
                EditorGUILayout.HelpBox(report, reportType);
            }
        }

        private bool GreenhouseLamps => draft.chapterIndex == 5 && draft.IsNight && draft.targetDifficulty > 0;

        private void DrawBorderLamp(int x, int y)
        {
            var position = new Vector2Int(x, y);
            var on = Contains(draft.lampCells, position);
            if (GUILayout.Button(on ? "L" : ".", GUILayout.Width(39), GUILayout.Height(29)))
            {
                var current = draft.lampCells ?? Array.Empty<GridCellReference>();
                draft.lampCells = on
                    ? current.Where(cell => cell.gridPosition != position).ToArray()
                    : current.Append(ChapterLevelGenerator.Cell(position)).ToArray();
                GUI.changed = true;
            }
        }

        private void DrawGrid()
        {
            EditorGUILayout.LabelField("Click to cycle . / P / L / S. Rain cover is shown as P☂.");
            var border = GreenhouseLamps;
            for (var y = border ? -1 : 0; y < height; y++)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    for (var x = border ? -1 : 0; x < (border ? width + 1 : width); x++)
                    {
                        if (x < 0 || x == width || y < 0)
                        {
                            if (y < 0 && (x < 0 || x == width))
                            {
                                GUILayout.Space(43);
                            }
                            else
                            {
                                DrawBorderLamp(x, y);
                            }
                            continue;
                        }
                        var cell = grid[x, y];
                        var shelter = draft.environment == EnvironmentType.Rain && covers[x, y] && cell == 'P';
                        var label = shelter ? "P☂" : cell.ToString();
                        if (GUILayout.Button(label, GUILayout.Width(39), GUILayout.Height(29)))
                        {
                            grid[x, y] = cell == '.' ? 'P' : cell == 'P' ? 'L' : cell == 'L' ? 'S' : '.';
                            covers[x, y] = false;
                            GUI.changed = true;
                        }

                        if (draft.environment == EnvironmentType.Rain && cell == 'P')
                        {
                            covers[x, y] = GUILayout.Toggle(covers[x, y], "☂", GUILayout.Width(30));
                        }
                    }
                }
            }
        }

        private void DrawPlants()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"Plants ({draft.plants.Length})", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (draft.plants.Length > 0)
                {
                    var choices = draft.plants.Select((plant, i) => $"{i + 1}. {plant.color}").ToArray();
                    selectedPlant = EditorGUILayout.Popup(selectedPlant, choices);
                }

                using (new EditorGUI.DisabledScope(draft.plants.Length >= 49))
                {
                    if (GUILayout.Button("Add plant"))
                    {
                        var added = ScriptableObject.CreateInstance<PlantDefinition>();
                        added.plantId = $"{draft.levelId}-plant-{Guid.NewGuid():N}";
                        added.displayName = "";
                        added.tint = Color.white;
                        draft.plants = draft.plants.Concat(new[] { added }).ToArray();
                        selectedPlant = draft.plants.Length - 1;
                        GUI.changed = true;
                    }
                }

                if (draft.plants.Length > 0 && GUILayout.Button("Remove plant"))
                {
                    DestroyImmediate(draft.plants[selectedPlant]);
                    draft.plants = draft.plants.Where((plant, i) => i != selectedPlant).ToArray();
                    selectedPlant = Mathf.Clamp(selectedPlant, 0, draft.plants.Length - 1);
                    GUI.changed = true;
                }
            }

            if (draft.plants.Length == 0)
            {
                return;
            }

            var current = draft.plants[selectedPlant];
            current.displayName = EditorGUILayout.TextField("Plant name", current.displayName);
            current.color = (PlantColor)EditorGUILayout.EnumPopup("Color", current.color);
            for (var i = 0; i < current.needs.Count; i++)
            {
                var need = current.needs[i];
                using (new EditorGUILayout.HorizontalScope())
                {
                    need.type = (PlantNeedType)EditorGUILayout.EnumPopup(need.type);
                    switch (need.type)
                    {
                        case PlantNeedType.Soil:
                            need.soil = (SoilState)EditorGUILayout.EnumPopup(need.soil);
                            break;
                        case PlantNeedType.Position:
                            need.position = (PositionNeed)EditorGUILayout.EnumPopup(need.position);
                            break;
                        case PlantNeedType.Near:
                        case PlantNeedType.Avoid:
                            need.color = (PlantColor)EditorGUILayout.EnumPopup(need.color);
                            break;
                        case PlantNeedType.Light:
                            need.light = (LightState)EditorGUILayout.EnumPopup(need.light);
                            break;
                    }

                    if (GUILayout.Button("Remove", GUILayout.Width(75)))
                    {
                        current.needs.RemoveAt(i);
                        GUI.changed = true;
                        break;
                    }
                }
            }

            using (new EditorGUI.DisabledScope(current.needs.Count >= 5))
            {
                if (GUILayout.Button("Add wish"))
                {
                    current.needs.Add(new PlantNeed { type = PlantNeedType.Position });
                    GUI.changed = true;
                }
            }
        }

        private void Load(LevelDefinition level)
        {
            ChapterLevelGenerator.DestroyDraft(draft);
            asset = level;
            draft = null;
            report = null;
            selectedPlant = 0;
            if (level == null)
            {
                return;
            }

            draft = Instantiate(level);
            draft.slots = (level.slots ?? Array.Empty<SlotDefinition>()).Where(slot => slot != null)
                .Select(slot => Instantiate(slot)).ToArray();
            draft.plants = (level.plants ?? Array.Empty<PlantDefinition>()).Where(plant => plant != null)
                .Select(plant => Instantiate(plant)).ToArray();
            foreach (var plant in draft.plants)
            {
                plant.needs = (plant.needs ?? new List<PlantNeed>()).Where(need => need != null).ToList();
            }

            width = Mathf.Clamp(level.boardWidth, 1, 7);
            height = Mathf.Clamp(level.boardHeight, 1, 7);
            for (var y = 0; y < 7; y++)
            {
                for (var x = 0; x < 7; x++)
                {
                    var position = new Vector2Int(x, y);
                    grid[x, y] = draft.slots.Any(slot => slot.gridPosition == position) ? 'P' :
                        Contains(level.lampCells, position) ? 'L' : Contains(level.sprayCells, position) ? 'S' : '.';
                    covers[x, y] = Contains(level.rainCovered, position);
                }
            }
        }

        private static bool Contains(GridCellReference[] cells, Vector2Int position) =>
            cells != null && cells.Any(cell => cell != null && cell.gridPosition == position);

        private void ReadGrid()
        {
            var slots = new List<SlotDefinition>();
            var lamps = new List<GridCellReference>();
            var sprays = new List<GridCellReference>();
            var rain = new List<GridCellReference>();
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var position = new Vector2Int(x, y);
                    switch (grid[x, y])
                    {
                        case 'P':
                            var slot = Array.Find(draft.slots, item => item.gridPosition == position);
                            if (slot == null)
                            {
                                slot = CreateInstance<SlotDefinition>();
                                slot.slotId = $"{draft.levelId}-slot-{Guid.NewGuid():N}";
                                slot.gridPosition = position;
                            }

                            slot.name = $"Pot_{slots.Count}";
                            slots.Add(slot);
                            if (draft.environment == EnvironmentType.Rain && covers[x, y])
                            {
                                rain.Add(ChapterLevelGenerator.Cell(position));
                            }

                            break;
                        case 'L':
                            lamps.Add(ChapterLevelGenerator.Cell(position));
                            break;
                        case 'S':
                            sprays.Add(ChapterLevelGenerator.Cell(position));
                            break;
                    }
                }
            }

            foreach (var unused in draft.slots.Except(slots))
            {
                DestroyImmediate(unused);
            }

            if (GreenhouseLamps)
            {
                // Keep the border lamps and the first lamp used by the opening animation.
                var original = draft.lampCells ?? Array.Empty<GridCellReference>();
                foreach (var cell in original)
                {
                    var pos = cell.gridPosition;
                    if ((pos.y == -1 && pos.x >= 0 && pos.x < width) ||
                        (pos.y >= 0 && pos.y < height && (pos.x == -1 || pos.x == width)))
                    {
                        lamps.Add(cell);
                    }
                }

                lamps = lamps.OrderBy(cell =>
                {
                    var index = Array.FindIndex(original, old => old.gridPosition == cell.gridPosition);
                    return index >= 0 ? index : int.MaxValue;
                }).ToList();
            }
            draft.boardWidth = width;
            draft.boardHeight = height;
            draft.slots = slots.ToArray();
            draft.lampCells = lamps.ToArray();
            draft.sprayCells = sprays.ToArray();
            draft.rainCovered = rain.ToArray();
            for (var i = 0; i < draft.plants.Length; i++)
            {
                draft.plants[i].name = $"Plant_{i}";
            }
        }

        private void Check(bool save)
        {
            ReadGrid();
            draft.referenceSolution = Array.Empty<ReferencePlacement>();
            reportType = MessageType.Error;
            if (draft.IsNight != (draft.lampCells.Length > 0) ||
                (draft.environment == EnvironmentType.Spray) != (draft.sprayCells.Length > 0))
            {
                report = "Night requires lamps and Spray requires sprinklers. Remove fixtures for other environments.";
                return;
            }

            var validation = LevelValidator.Validate(draft);
            if (!validation.IsValid)
            {
                report = string.Join("\n", validation.Errors);
                return;
            }

            draft.referenceSolution = validation.Solution;
            var difficulty = LevelDifficulty.Analyze(draft);
            var count = difficulty.Search.SolutionCount;
            var status = difficulty.Search.TimedOut ? " (timed out, partial count)" :
                difficulty.Search.ReachedSolutionLimit ? "+" : "";
            reportType = difficulty.Search.TimedOut ? MessageType.Warning : MessageType.Info;
            report = $"Solvable. Solutions: {count}{status}. Score: {difficulty.Score:F2}. " +
                $"Minimum moves from the tray: {difficulty.EstimatedMinimumMoves}.";
            if (save)
            {
                ChapterLevelAssets.SaveDraft(draft, asset);
                AssetDatabase.SaveAssets();
                report = "Saved. " + report;
            }
        }
    }
}
