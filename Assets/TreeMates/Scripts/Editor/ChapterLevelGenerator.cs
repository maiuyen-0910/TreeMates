using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TreeMates
{
    internal static class ChapterLevelGenerator
    {
        private const string PlanPath = "tools/levels/Tree_Mate_60.json";

        // JsonUtility populates these fields from the approved tray order and solved boards.
#pragma warning disable CS0649
        [Serializable]
        private sealed class Campaign
        {
            public LevelRow[] levels;
        }

        [Serializable]
        private sealed class LevelRow
        {
            public string id;
            public LevelKind kind;
            public EnvironmentType environment;
            public string[] grid;
            public Vector2Int[] fixtures;
            public int moveLimit;
            public int threeStarMoves;
            public int twoStarMoves;
            public int targetDifficulty;
            public double score;
            public PlantRow[] plants;
        }

        [Serializable]
        private sealed class PlantRow
        {
            public PlantColor color;
            public int slot;
            public List<PlantNeed> needs;
        }
#pragma warning restore CS0649

        internal static LevelDefinition[] Generate(int chapter)
        {
            var rows = JsonUtility.FromJson<Campaign>(File.ReadAllText(PlanPath)).levels;
            const int count = LevelCatalog.LevelsPerChapter;
            if (rows == null || rows.Length != 5 * count)
            {
                throw new InvalidDataException($"Expected {5 * count} levels in {PlanPath}");
            }

            var result = new LevelDefinition[count];
            try
            {
                for (var i = 0; i < count; i++)
                {
                    var row = rows[(chapter - 1) * count + i];
                    var id = $"c{chapter}-l{i + 1:00}";
                    if (row.id != id || row.grid.Length == 0 ||
                        row.grid.Any(line => line.Length != row.grid[0].Length || line.Any(c => c != '.' && c != 'P')) ||
                        (row.environment == EnvironmentType.Sun && row.fixtures.Length != 0))
                    {
                        throw new InvalidDataException($"Invalid level data for {id}");
                    }

                    var board = result[i] = CreateBoard(chapter, i + 1, row);
                    for (var j = 0; j < row.plants.Length; j++)
                    {
                        var plant = row.plants[j];
                        if (plant.slot < 0 || plant.slot >= board.slots.Length)
                        {
                            throw new InvalidDataException($"Invalid reference pot for plant {j} in {id}");
                        }
                        AddPlant(board, j, plant.slot, plant.color, plant.needs);
                    }

                    var difficulty = LevelDifficulty.Analyze(board, 2000);
                    if (!difficulty.Search.Solved || difficulty.Search.TimedOut ||
                        Math.Abs(difficulty.Score - row.score) > .001)
                    {
                        throw new InvalidDataException($"{id}: expected score {row.score}, got {difficulty.Score}");
                    }
                }
                return result;
            }
            catch
            {
                foreach (var draft in result)
                {
                    DestroyDraft(draft);
                }
                throw;
            }
        }

        private static LevelDefinition CreateBoard(int chapter, int index, LevelRow row)
        {
            var grid = row.grid;
            var level = ScriptableObject.CreateInstance<LevelDefinition>();
            level.levelId = $"c{chapter}-l{index:00}";
            level.name = level.levelId;
            level.displayName = "";
            level.chapterIndex = chapter;
            level.levelIndex = index;
            level.kind = row.kind;
            level.environment = row.environment;
            level.boardWidth = grid[0].Length;
            level.boardHeight = grid.Length;
            var pots = new List<SlotDefinition>();
            for (var y = 0; y < grid.Length; y++)
            {
                for (var x = 0; x < grid[y].Length; x++)
                {
                    var position = new Vector2Int(x, y);
                    if (grid[y][x] == 'P')
                    {
                        var slot = ScriptableObject.CreateInstance<SlotDefinition>();
                        slot.name = $"Pot_{pots.Count}";
                        slot.slotId = $"{level.levelId}-slot-{pots.Count}";
                        slot.gridPosition = position;
                        pots.Add(slot);
                    }
                }
            }

            level.slots = pots.ToArray();
            var cells = row.fixtures.Select(Cell).ToArray();
            switch (row.environment)
            {
                case EnvironmentType.Spray:
                    level.sprayCells = cells;
                    break;
                case EnvironmentType.Rain:
                    level.rainCovered = cells;
                    break;
                case EnvironmentType.Night:
                    level.lampCells = cells;
                    break;
            }

            level.moveLimit = row.moveLimit;
            level.threeStarMoves = row.threeStarMoves;
            level.twoStarMoves = row.twoStarMoves;
            level.targetDifficulty = row.targetDifficulty;
            level.plants = new PlantDefinition[row.plants.Length];
            level.referenceSolution = new ReferencePlacement[row.plants.Length];
            return level;
        }

        private static void AddPlant(LevelDefinition level, int plant, int slot, PlantColor color, List<PlantNeed> needs)
        {
            var definition = ScriptableObject.CreateInstance<PlantDefinition>();
            definition.name = $"Plant_{plant}";
            definition.plantId = $"{level.levelId}-plant-{plant}";
            definition.displayName = "";
            definition.color = color;
            definition.needs = needs;
            definition.tint = Color.white;
            level.plants[plant] = definition;
            level.referenceSolution[plant] = new ReferencePlacement(definition.plantId, level.slots[slot].slotId);
        }

        internal static GridCellReference Cell(Vector2Int position) =>
            new GridCellReference { gridPosition = position };

        internal static void DestroyDraft(LevelDefinition level)
        {
            if (level == null)
            {
                return;
            }

            foreach (var slot in level.slots)
            {
                Object.DestroyImmediate(slot);
            }

            foreach (var plant in level.plants)
            {
                if (plant != null)
                {
                    Object.DestroyImmediate(plant);
                }
            }

            Object.DestroyImmediate(level);
        }
    }
}
