using System;
using System.Collections.Generic;
using UnityEngine;

namespace TreeMates
{
    public sealed class LevelValidationResult
    {
        public List<string> Errors { get; } = new List<string>();
        public bool IsValid => Errors.Count == 0;
        public int MinimumMoves { get; internal set; } = -1;
        public ReferencePlacement[] Solution { get; internal set; } = new ReferencePlacement[0];
    }

    public static class LevelValidator
    {
        /// <summary>Checks the authored board and verifies that it has a solution.</summary>
        public static LevelValidationResult Validate(LevelDefinition level)
        {
            var result = new LevelValidationResult();
            if (level == null)
            {
                result.Errors.Add("Level is missing.");
                return result;
            }

            if (string.IsNullOrWhiteSpace(level.levelId))
            {
                result.Errors.Add("Level ID is empty.");
            }

            if (level.boardWidth < 1 || level.boardWidth > 7 || level.boardHeight < 1 || level.boardHeight > 7)
            {
                result.Errors.Add("Board dimensions must be between 1 and 7.");
            }

            if (level.slots == null || level.plants == null || level.slots.Length != level.plants.Length)
            {
                result.Errors.Add("The number of pots must equal the number of plants.");
            }

            if (level.moveLimit < 1)
            {
                result.Errors.Add("Move limit must be positive.");
            }
            else if (level.plants != null && level.moveLimit < level.plants.Length)
            {
                // GDD 2.4: every placement costs a move, so each plant needs at least one.
                result.Errors.Add("Move limit must allow one move per plant.");
            }

            var positions = new HashSet<Vector2Int>();
            var slotIds = new HashSet<string>(StringComparer.Ordinal);
            if (level.slots != null)
            {
                foreach (var slot in level.slots)
                {
                    if (slot == null)
                    {
                        result.Errors.Add("Missing slot asset.");
                        continue;
                    }

                    if (!positions.Add(slot.gridPosition))
                    {
                        result.Errors.Add("Duplicate slot position: " + slot.gridPosition);
                    }

                    if (string.IsNullOrWhiteSpace(slot.slotId) || !slotIds.Add(slot.slotId))
                    {
                        result.Errors.Add("Empty or duplicate slot ID: " + slot.slotId);
                    }

                    if (slot.gridPosition.x < 0 || slot.gridPosition.x >= level.boardWidth || slot.gridPosition.y < 0 || slot.gridPosition.y >= level.boardHeight)
                    {
                        result.Errors.Add("Slot outside board: " + slot.slotId);
                    }
                }
            }

            if (positions.Count > 0 && !ArePotsConnected(positions))
            {
                result.Errors.Add("Pots must form one group connected by edges.");
            }

            var plantIds = new HashSet<string>(StringComparer.Ordinal);
            if (level.plants != null)
            {
                foreach (var plant in level.plants)
                {
                    if (plant == null)
                    {
                        result.Errors.Add("Missing plant asset.");
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(plant.plantId) || !plantIds.Add(plant.plantId))
                    {
                        result.Errors.Add("Empty or duplicate plant ID: " + plant.plantId);
                    }

                    if (plant.needs == null || plant.needs.Count > 5)
                    {
                        result.Errors.Add("Plant needs must contain at most 5 entries: " + plant.plantId);
                    }

                    if (plant.needs == null)
                    {
                        continue;
                    }

                    foreach (var need in plant.needs)
                    {
                        if (need == null)
                        {
                            result.Errors.Add("Null plant need: " + plant.plantId);
                            continue;
                        }

                        if (need.type == PlantNeedType.Soil && level.environment != EnvironmentType.Rain && level.environment != EnvironmentType.Spray)
                        {
                            result.Errors.Add("Soil need is invalid in this environment: " + plant.plantId);
                        }

                        if (need.type == PlantNeedType.Light && level.environment != EnvironmentType.Night)
                        {
                            result.Errors.Add("Light need is invalid outside Night: " + plant.plantId);
                        }
                    }
                }
            }

            ValidateCells(level, level.lampCells, positions, result, "lamp");
            ValidateCells(level, level.sprayCells, positions, result, "spray");
            ValidateCells(level, level.rainCovered, positions, result, "rain-covered");
            if (level.lampCells != null && level.sprayCells != null)
            {
                foreach (var lamp in level.lampCells)
                {
                    foreach (var spray in level.sprayCells)
                    {
                        if (lamp != null && spray != null && lamp.gridPosition == spray.gridPosition)
                        {
                            result.Errors.Add("Lamp and spray cells overlap.");
                        }
                    }
                }
            }

            if (result.Errors.Count == 0)
            {
                var solved = LevelSolver.Solve(level, 1);
                // Every plant is placed once from the tray, one move each (GDD 2.4).
                result.MinimumMoves = solved.Solved ? level.plants.Length : -1;
                result.Solution = solved.Solution;
                if (!solved.Solved)
                {
                    result.Errors.Add(solved.TimedOut ? "Solver timed out before finding a solution." :
                        "Level has no valid solution.");
                }
            }
            if (result.IsValid && level.referenceSolution != null && level.referenceSolution.Length > 0)
            {
                ValidateReference(level, result);
            }

            return result;
        }

        private static bool ArePotsConnected(HashSet<Vector2Int> positions)
        {
            var directions = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            var visited = new HashSet<Vector2Int>();
            var pending = new Queue<Vector2Int>();
            foreach (var start in positions)
            {
                visited.Add(start);
                pending.Enqueue(start);
                break;
            }

            while (pending.Count > 0)
            {
                var pot = pending.Dequeue();
                foreach (var direction in directions)
                {
                    var neighbour = pot + direction;
                    if (positions.Contains(neighbour) && visited.Add(neighbour))
                    {
                        pending.Enqueue(neighbour);
                    }
                }
            }

            return visited.Count == positions.Count;
        }

        private static void ValidateReference(LevelDefinition level, LevelValidationResult result)
        {
            var occupancy = new int[level.slots.Length];
            var usedPlants = new HashSet<int>();
            var usedSlots = new HashSet<int>();
            if (level.referenceSolution.Length != occupancy.Length)
            {
                result.Errors.Add("Reference solution must cover every plant and pot.");
                return;
            }

            foreach (var placement in level.referenceSolution)
            {
                var plant = Array.FindIndex(level.plants, item => item.plantId == placement?.plantId);
                var slot = Array.FindIndex(level.slots, item => item.slotId == placement?.slotId);
                if (plant < 0 || slot < 0 || level.slots[slot].isLocked ||
                    !usedPlants.Add(plant) || !usedSlots.Add(slot))
                {
                    result.Errors.Add("Reference solution contains an invalid or duplicate placement.");
                    return;
                }

                occupancy[slot] = plant;
            }

            for (var slot = 0; slot < occupancy.Length; slot++)
            {
                if (!NeedEvaluator.Evaluate(level.plants[occupancy[slot]], slot, level, occupancy))
                {
                    result.Errors.Add("Reference solution does not satisfy every plant.");
                    return;
                }
            }
        }

        private static void ValidateCells(LevelDefinition level, GridCellReference[] cells, HashSet<Vector2Int> slots, LevelValidationResult result, string label)
        {
            if (cells == null)
            {
                return;
            }

            var firstRow = level.targetDifficulty > 0 && label != "rain-covered" ? -1 : 0;
            var sideLamps = level.chapterIndex == 5 && level.IsNight && level.targetDifficulty > 0 && label == "lamp";
            foreach (var cell in cells)
            {
                // In the greenhouse a lamp may sit one cell beyond either side, aligned with a pot row.
                var side = sideLamps && cell != null && cell.gridPosition.y >= 0 ? 1 : 0;
                if (cell == null || cell.gridPosition.x < -side || cell.gridPosition.x >= level.boardWidth + side ||
                    cell.gridPosition.y < firstRow || cell.gridPosition.y >= level.boardHeight)
                {
                    result.Errors.Add("Invalid " + label + " cell.");
                    continue;
                }

                if (label == "rain-covered" ? !slots.Contains(cell.gridPosition) : slots.Contains(cell.gridPosition))
                {
                    result.Errors.Add("Invalid pot position for " + label + " cell.");
                }
            }
        }
    }
}
