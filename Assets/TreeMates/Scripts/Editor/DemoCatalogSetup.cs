using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TreeMates
{
    public static class DemoCatalogSetup
    {
        private const string Source = "Assets/TreeMates/Scripts/Editor/DemoBoards.json";
        private const string Levels = "Assets/TreeMates/ScriptableObjects/Demo";
        private const string Catalog = "Assets/TreeMates/Resources/DemoCatalog.asset";

        [Serializable]
        private sealed class DemoSource
        {
            public BoardSource[] boards = Array.Empty<BoardSource>();
        }

        [Serializable]
        private sealed class BoardSource
        {
            public string name = "";
            public string environment = "";
            public string day = "";
            public string night = "";
            public int moveLimit = 8;
            public string[] grid = Array.Empty<string>();
            public CoverSource[] covers = Array.Empty<CoverSource>();
            public string[] plants = Array.Empty<string>();
        }

        [Serializable]
        private sealed class CoverSource
        {
            public int x = 0;
            public int y = 0;
        }

        /// <summary>Regenerates the playable demo assets from the authored boards.</summary>
        [MenuItem("TreeMates/Data/Generate demo levels")]
        public static void GenerateMenu()
        {
            var source = AssetDatabase.LoadAssetAtPath<TextAsset>(Source);
            var boards = JsonUtility.FromJson<DemoSource>(source.text).boards;
            if (!AssetDatabase.IsValidFolder(Levels))
            {
                AssetDatabase.CreateFolder("Assets/TreeMates/ScriptableObjects", "Demo");
            }

            var catalog = GetOrCreate<LevelCatalog>(Catalog);
            catalog.levels = new LevelDefinition[boards.Length];
            catalog.chapters = new ChapterDefinition[boards.Length];
            for (var i = 0; i < boards.Length; i++)
            {
                var board = boards[i];
                var index = i + 1;
                var level = CreateLevel(board, index);
                var chapter = GetOrCreate<ChapterDefinition>($"{Levels}/Demo_Chapter{index}.asset");
                chapter.chapterId = $"demo-chapter-{index}";
                chapter.index = index;
                chapter.displayName = board.name;
                ColorUtility.TryParseHtmlString("#" + board.day, out chapter.dayBackground);
                ColorUtility.TryParseHtmlString("#" + board.night, out chapter.nightBackground);
                chapter.levels = new[] { level };
                catalog.levels[i] = level;
                catalog.chapters[i] = chapter;
                EditorUtility.SetDirty(chapter);
            }

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
        }

        private static LevelDefinition CreateLevel(BoardSource board, int index)
        {
            var path = $"{Levels}/Demo_D{index}.asset";
            var level = GetOrCreate<LevelDefinition>(path);
            var children = AssetDatabase.LoadAllAssetsAtPath(path).Where(AssetDatabase.IsSubAsset)
                .ToDictionary(asset => asset.name);
            var cells = board.grid.SelectMany((row, y) => row.Select((kind, x) =>
                (kind, position: new Vector2Int(x, y)))).ToArray();
            // Plant entries follow the pot cells in row order to specify the reference layout.
            var pots = cells.Where(cell => cell.kind == 'P').Select(cell => cell.position).ToArray();
            if (pots.Length != board.plants.Length)
            {
                throw new InvalidOperationException($"{path} must have one plant per pot.");
            }

            level.levelId = $"demo-d{index}";
            level.displayName = $"Chương {index} · {board.name}";
            level.chapterIndex = index;
            level.levelIndex = 1;
            level.kind = LevelKinds.ForIndex(level.levelIndex);
            level.environment = Parse<EnvironmentType>(board.environment);
            level.boardWidth = board.grid[0].Length;
            level.boardHeight = board.grid.Length;
            // GDD 2.4: one move per plant plus the spare moves written in DemoBoards.json.
            level.moveLimit = pots.Length + board.moveLimit;
            level.threeStarMoves = pots.Length + 2;
            level.twoStarMoves = pots.Length + 5;
            level.lampCells = cells.Where(cell => cell.kind == 'L').Select(cell => Cell(cell.position)).ToArray();
            level.sprayCells = cells.Where(cell => cell.kind == 'S').Select(cell => Cell(cell.position)).ToArray();
            level.rainCovered = board.covers.Select(cover => Cell(new Vector2Int(cover.x, cover.y))).ToArray();
            level.slots = new SlotDefinition[pots.Length];
            level.plants = new PlantDefinition[pots.Length];
            level.referenceSolution = new ReferencePlacement[pots.Length];
            for (var i = 0; i < pots.Length; i++)
            {
                var slot = GetChild<SlotDefinition>(level, children, $"Pot_{i}");
                slot.slotId = $"{level.levelId}-slot-{i}";
                slot.gridPosition = pots[i];
                slot.isLocked = false;
                level.slots[i] = slot;
                EditorUtility.SetDirty(slot);

                var plant = GetChild<PlantDefinition>(level, children, $"Plant_{i}");
                var fields = board.plants[i].Split(' ');
                plant.plantId = $"{level.levelId}-plant-{i}";
                plant.displayName = $"Cây {i + 1}";
                plant.color = Parse<PlantColor>(fields[0]);
                plant.needs = fields.Skip(1).Select(ReadNeed).ToList();
                plant.tint = Color.white;
                level.plants[i] = plant;
                EditorUtility.SetDirty(plant);

                level.referenceSolution[i] = new ReferencePlacement(plant.plantId, slot.slotId);
            }

            var result = LevelValidator.Validate(level);
            if (!result.IsValid)
            {
                throw new InvalidOperationException($"{path}: {string.Join("\n", result.Errors)}");
            }

            EditorUtility.SetDirty(level);
            return level;
        }

        private static PlantNeed ReadNeed(string specification)
        {
            var fields = specification.Split(':');
            var need = new PlantNeed { type = Parse<PlantNeedType>(fields[0]) };
            switch (need.type)
            {
                case PlantNeedType.Soil:
                    need.soil = Parse<SoilState>(fields[1]);
                    break;
                case PlantNeedType.Position:
                    need.position = Parse<PositionNeed>(fields[1]);
                    break;
                case PlantNeedType.Near:
                case PlantNeedType.Avoid:
                    need.color = Parse<PlantColor>(fields[1]);
                    break;
                case PlantNeedType.Light:
                    need.light = Parse<LightState>(fields[1]);
                    break;
            }

            return need;
        }

        private static T Parse<T>(string value) where T : Enum => (T)Enum.Parse(typeof(T), value);

        private static GridCellReference Cell(Vector2Int position) =>
            new GridCellReference { gridPosition = position };

        private static T GetOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                asset.name = Path.GetFileNameWithoutExtension(path);
                AssetDatabase.CreateAsset(asset, path);
            }

            return asset;
        }

        private static T GetChild<T>(LevelDefinition owner, Dictionary<string, UnityEngine.Object> children,
            string name) where T : ScriptableObject
        {
            if (children.TryGetValue(name, out var existing))
            {
                return (T)existing;
            }

            var asset = ScriptableObject.CreateInstance<T>();
            asset.name = name;
            AssetDatabase.AddObjectToAsset(asset, owner);
            return asset;
        }
    }
}
