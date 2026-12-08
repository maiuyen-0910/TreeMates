using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TreeMates
{
    public static class CatalogSetup
    {
        private const string Root = "Assets/TreeMates/ScriptableObjects/";

        [MenuItem("TreeMates/Data/Generate prototype levels")]
        public static void GenerateMenu()
        {
            Generate();
        }

        public static LevelCatalog Generate()
        {
            Directory.CreateDirectory(Root + "Plants");
            Directory.CreateDirectory(Root + "Slots");
            Directory.CreateDirectory(Root + "Levels");
            AssetDatabase.Refresh();
            var catalog = Asset<LevelCatalog>(Root + "Levels/LevelCatalog.asset");
            catalog.levels = new LevelDefinition[10];
            for (var levelIndex = 0; levelIndex < 10; levelIndex++)
            {
                catalog.levels[levelIndex] = CreateLevel(levelIndex);
            }

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            ValidateCatalog(catalog);
            return catalog;
        }

        private static LevelDefinition CreateLevel(int levelIndex)
        {
            var number = (levelIndex + 1).ToString("00");
            var level = Asset<LevelDefinition>(Root + "Levels/Level_" + number + ".asset");
            var counts = new[] { 2, 3, 4, 5, 6, 7, 8, 9, 9, 12 };
            var count = counts[levelIndex];
            var positions = BuildLayout(levelIndex, count);
            var wideBoard = levelIndex >= 8;
            var source = wideBoard ? new Vector2Int(1, 0) : Vector2Int.zero;

            level.levelId = "level-" + number;
            level.levelIndex = levelIndex + 1;
            level.kind = LevelKinds.ForIndex(level.levelIndex);
            level.displayName = "Màn " + (levelIndex + 1);
            level.environment = levelIndex < 2 ? EnvironmentType.Sun
                : levelIndex < 4 ? EnvironmentType.Spray
                : levelIndex < 6 ? EnvironmentType.Rain : EnvironmentType.Night;
            level.boardWidth = positions.Max(position => position.x) + 1;
            level.boardHeight = positions.Max(position => position.y) + 1;
            // GDD 2.4: one move per plant plus the spare moves.
            level.moveLimit = count + 8 + levelIndex % 5;
            level.threeStarMoves = count + 2;
            level.twoStarMoves = count + 5;
            level.lampCells = level.environment == EnvironmentType.Night
                ? new[] { Cell(source) } : Array.Empty<GridCellReference>();
            level.sprayCells = level.environment == EnvironmentType.Spray
                ? new[] { Cell(source) } : Array.Empty<GridCellReference>();
            level.rainCovered = level.environment == EnvironmentType.Rain
                ? new[] { Cell(positions[0]), Cell(positions[1]) } : Array.Empty<GridCellReference>();
            level.plants = new PlantDefinition[count];
            level.slots = new SlotDefinition[count];

            for (var index = 0; index < count; index++)
            {
                var slot = Asset<SlotDefinition>(Root + "Slots/Level_" + number + "_Slot_" + index + ".asset");
                slot.slotId = level.levelId + "-slot-" + index;
                slot.gridPosition = positions[index];
                slot.isLocked = false;
                EditorUtility.SetDirty(slot);
                level.slots[index] = slot;
            }

            for (var index = 0; index < count; index++)
            {
                var plant = Asset<PlantDefinition>(Root + "Plants/Level_" + number + "_Plant_" + index + ".asset");
                plant.plantId = level.levelId + "-plant-" + index;
                plant.displayName = "Cây " + (index + 1);
                plant.color = (PlantColor)(index % 5);
                var conditions = new BoardConditions(level, index);
                plant.needs = new List<PlantNeed>();
                if (levelIndex < 6)
                {
                    plant.needs.Add(new PlantNeed
                    {
                        type = PlantNeedType.Position,
                        position = conditions.IsTop ? PositionNeed.Top
                            : conditions.IsBottom ? PositionNeed.Bottom
                            : conditions.IsEdge ? PositionNeed.Edge : PositionNeed.Center
                    });
                }

                if (level.environment == EnvironmentType.Spray || level.environment == EnvironmentType.Rain)
                {
                    plant.needs.Add(new PlantNeed { type = PlantNeedType.Soil, soil = conditions.IsWet ? SoilState.Wet : SoilState.Dry });
                }

                if (level.environment == EnvironmentType.Night)
                {
                    plant.needs.Add(new PlantNeed { type = PlantNeedType.Light, light = conditions.IsLit ? LightState.Lit : LightState.Dark });
                    var avoided = Enumerable.Range(0, 5).First(color => !conditions.Neighbours.Any(slot => slot % 5 == color));
                    plant.needs.Add(new PlantNeed { type = PlantNeedType.Avoid, color = (PlantColor)avoided });
                }

                if (levelIndex >= 4 && conditions.Neighbours.Count > 0)
                {
                    plant.needs.Add(new PlantNeed { type = PlantNeedType.Near, color = (PlantColor)(conditions.Neighbours[0] % 5) });
                }

                EditorUtility.SetDirty(plant);
                level.plants[index] = plant;
            }

            level.referenceSolution = new ReferencePlacement[count];
            for (var index = 0; index < count; index++)
            {
                level.referenceSolution[index] = new ReferencePlacement(level.plants[index].plantId, level.slots[index].slotId);
            }

            EditorUtility.SetDirty(level);
            return level;
        }

        private static Vector2Int[] BuildLayout(int levelIndex, int count)
        {
            if (levelIndex < 2)
            {
                return Enumerable.Range(0, count).Select(index => new Vector2Int(index % 2, index / 2))
                    .Select(position => count == 2 ? new Vector2Int(0, position.x) : position).ToArray();
            }

            if (levelIndex >= 8)
            {
                return new[] { new Vector2Int(1, 1) }.Concat(Enumerable.Range(0, count - 1)
                    .Select(index => new Vector2Int(2 + index % 4, index / 4))).ToArray();
            }

            var offset = levelIndex < 4 || levelIndex >= 6 ? 1 : 0;
            return Enumerable.Range(offset, count).Select(index => new Vector2Int(index % 3, index / 3)).ToArray();
        }

        private static GridCellReference Cell(Vector2Int position)
        {
            return new GridCellReference { gridPosition = position };
        }

        private static T Asset<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
            {
                return asset;
            }

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        public static void ValidateCatalog(LevelCatalog catalog)
        {
            if (catalog == null || catalog.levels == null || catalog.levels.Length != 10)
            {
                throw new InvalidOperationException("Catalog must contain exactly ten levels.");
            }

            foreach (var level in catalog.levels)
            {
                var result = LevelValidator.Validate(level);
                if (!result.IsValid)
                {
                    throw new InvalidOperationException(level.name + ": " + string.Join("\n", result.Errors));
                }
            }
        }
    }
}
