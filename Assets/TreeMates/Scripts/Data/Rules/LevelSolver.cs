using System;
using System.Diagnostics;
using System.Linq;

namespace TreeMates
{
    public static class LevelSolver
    {
        /// <summary>Finds layouts up to the requested count, with optional fixed plants and time budget.</summary>
        public static SolverResult Solve(LevelDefinition level, int maximumSolutions = 2, int[] fixedPositions = null,
            int timeoutMilliseconds = 500, int maximumNodes = int.MaxValue)
        {
            return Run(level, maximumSolutions, fixedPositions, null, timeoutMilliseconds, maximumNodes);
        }

        /// <summary>Finds a layout retaining as many current placements as the search budget permits.</summary>
        public static SolverResult SolveClosest(LevelDefinition level, int[] currentOccupants)
        {
            return Run(level, 1, null, currentOccupants, 500, int.MaxValue);
        }

        private static SolverResult Run(LevelDefinition level, int limit, int[] fixedPositions, int[] preferred,
            int timeoutMilliseconds, int maximumNodes)
        {
            var count = level?.plants?.Length ?? 0;
            if (count == 0 || count > 49 || count != level.slots?.Length || limit < 1 ||
                level.slots.Any(slot => slot == null || slot.isLocked) ||
                level.plants.Any(plant => plant == null || plant.needs == null || plant.needs.Any(need => need == null)) ||
                (preferred != null && preferred.Length != count) ||
                (fixedPositions != null && (fixedPositions.Length != count ||
                    fixedPositions.Any(slot => slot < -1 || slot >= count))))
            {
                return new SolverResult();
            }

            return new Search(level, limit, fixedPositions, preferred, timeoutMilliseconds, maximumNodes).Run();
        }

        private sealed class Search
        {
            private readonly LevelDefinition level;
            private readonly int limit;
            private readonly int[] preferred;
            private readonly int timeoutMilliseconds;
            private readonly int maximumNodes;
            private readonly Stopwatch clock = Stopwatch.StartNew();
            private readonly SolverResult result = new SolverResult();
            private readonly BoardConditions[] board;
            private readonly int[] occupants;
            private readonly int[] reference;
            private readonly ulong[] candidates;
            private readonly ulong[] colors = new ulong[5];
            private readonly ulong[] forbidden;
            private readonly int[][] nearColors;
            private readonly ulong[] options;
            private int bestMatches = -1;
            private int nodes;

            internal Search(LevelDefinition level, int limit, int[] fixedPositions, int[] preferred,
                int timeoutMilliseconds, int maximumNodes)
            {
                this.level = level;
                this.limit = limit;
                this.preferred = preferred;
                this.timeoutMilliseconds = timeoutMilliseconds;
                this.maximumNodes = maximumNodes;
                var count = level.plants.Length;
                board = Enumerable.Range(0, count).Select(slot => new BoardConditions(level, slot)).ToArray();
                occupants = Enumerable.Repeat(-1, count).ToArray();
                reference = Enumerable.Repeat(-1, count).ToArray();
                candidates = new ulong[count];
                forbidden = new ulong[count];
                nearColors = new int[count][];
                options = new ulong[count * count];

                for (var plant = 0; plant < count; plant++)
                {
                    var color = (int)level.plants[plant].color;
                    if (color >= 0 && color < colors.Length)
                    {
                        colors[color] |= Bit(plant);
                    }
                }

                for (var plant = 0; plant < count; plant++)
                {
                    var definition = level.plants[plant];
                    nearColors[plant] = definition.needs.Where(need => need.type == PlantNeedType.Near)
                        .Select(need => (int)need.color).Distinct().ToArray();
                    foreach (var need in definition.needs)
                    {
                        var color = (int)need.color;
                        if (need.type == PlantNeedType.Avoid && color >= 0 && color < colors.Length)
                        {
                            forbidden[plant] |= colors[color];
                        }
                    }

                    for (var slot = 0; slot < count; slot++)
                    {
                        if ((fixedPositions == null || fixedPositions[plant] < 0 || fixedPositions[plant] == slot) &&
                            definition.needs.All(need => CanUsePot(need, board[slot])))
                        {
                            candidates[slot] |= Bit(plant);
                        }
                    }
                }

                // Avoid must be obeyed by both neighbours, regardless of placement order.
                var outgoing = (ulong[])forbidden.Clone();
                for (var plant = 0; plant < count; plant++)
                {
                    for (var other = 0; other < count; other++)
                    {
                        if ((outgoing[other] & Bit(plant)) != 0)
                        {
                            forbidden[plant] |= Bit(other);
                        }
                    }
                }

                if (level.referenceSolution != null)
                {
                    foreach (var placement in level.referenceSolution)
                    {
                        var slot = Array.FindIndex(level.slots, item => item.slotId == placement?.slotId);
                        if (slot >= 0)
                        {
                            reference[slot] = Array.FindIndex(level.plants, item => item.plantId == placement?.plantId);
                        }
                    }
                }
            }

            internal SolverResult Run()
            {
                if (preferred != null && IsValidReference())
                {
                    bestMatches = reference.Where((plant, slot) => preferred[slot] == plant).Count();
                    Record(reference);
                }

                Visit(0, (1UL << occupants.Length) - 1, 0);
                result.ReachedSolutionLimit = preferred == null && result.SolutionCount == limit;
                return result;
            }

            private bool IsValidReference()
            {
                if (reference.Any(plant => plant < 0) || reference.Distinct().Count() != reference.Length)
                {
                    return false;
                }

                for (var slot = 0; slot < reference.Length; slot++)
                {
                    if (!NeedEvaluator.Evaluate(level.plants[reference[slot]], slot, level, reference))
                    {
                        return false;
                    }
                }

                return true;
            }

            private bool CanUsePot(PlantNeed need, BoardConditions conditions)
            {
                switch (need.type)
                {
                    case PlantNeedType.Alone:
                        return conditions.Neighbours.Count <= NeedEvaluator.AloneMaxNeighbours;
                    case PlantNeedType.Near:
                        return conditions.Neighbours.Count > 0;
                    case PlantNeedType.Avoid:
                        return true;
                    default:
                        return NeedEvaluator.EvaluateNeed(need, conditions, level, null);
                }
            }

            private void Visit(int depth, ulong remaining, int matches)
            {
                if (++nodes > maximumNodes || clock.ElapsedMilliseconds >= timeoutMilliseconds)
                {
                    result.TimedOut = true;
                    return;
                }

                if (remaining == 0)
                {
                    if ((preferred == null || matches > bestMatches) && FinalNeedsSatisfied())
                    {
                        Record(occupants);
                        bestMatches = matches;
                    }
                    return;
                }

                var offset = depth * occupants.Length;
                var target = -1;
                var fewest = int.MaxValue;
                var upperBound = matches;
                ulong reachable = 0;
                for (var slot = 0; slot < occupants.Length; slot++)
                {
                    if (occupants[slot] >= 0)
                    {
                        continue;
                    }

                    var viable = candidates[slot] & remaining;
                    foreach (var neighbour in board[slot].Neighbours)
                    {
                        if (occupants[neighbour] >= 0)
                        {
                            viable &= ~forbidden[occupants[neighbour]];
                        }
                    }

                    if (viable == 0)
                    {
                        return;
                    }

                    options[offset + slot] = viable;
                    reachable |= viable;
                    if (preferred != null && preferred[slot] >= 0 && preferred[slot] < occupants.Length &&
                        (viable & Bit(preferred[slot])) != 0)
                    {
                        upperBound++;
                    }

                    var size = CountBits(viable);
                    if (size < fewest || (size == fewest &&
                        board[slot].Neighbours.Count > board[target].Neighbours.Count))
                    {
                        target = slot;
                        fewest = size;
                    }
                }

                if (reachable != remaining || (preferred != null && upperBound <= bestMatches))
                {
                    return;
                }

                for (var slot = 0; slot < occupants.Length; slot++)
                {
                    var plant = occupants[slot];
                    if (plant >= 0 && !NearPossible(slot, plant, offset))
                    {
                        return;
                    }
                }

                var choices = options[offset + target];
                var first = preferred != null ? preferred[target] : reference[target];
                while (choices != 0)
                {
                    var plant = first >= 0 && first < occupants.Length && (choices & Bit(first)) != 0
                        ? first : FirstBit(choices);
                    choices &= ~Bit(plant);
                    if (!NearPossible(target, plant, offset))
                    {
                        continue;
                    }

                    occupants[target] = plant;
                    Visit(depth + 1, remaining & ~Bit(plant), matches +
                        (preferred != null && preferred[target] == plant ? 1 : 0));
                    occupants[target] = -1;
                    if (result.TimedOut || (preferred == null && result.SolutionCount >= limit))
                    {
                        return;
                    }
                }
            }

            private bool FinalNeedsSatisfied()
            {
                for (var slot = 0; slot < occupants.Length; slot++)
                {
                    if (!NearPossible(slot, occupants[slot], 0))
                    {
                        return false;
                    }
                }

                return true;
            }

            private bool NearPossible(int slot, int plant, int offset)
            {
                foreach (var color in nearColors[plant])
                {
                    if (color < 0 || color >= colors.Length)
                    {
                        return false;
                    }

                    var found = false;
                    foreach (var neighbour in board[slot].Neighbours)
                    {
                        var other = occupants[neighbour];
                        var available = other >= 0 ? Bit(other) : options[offset + neighbour] & ~Bit(plant) & ~forbidden[plant];
                        if ((colors[color] & available) != 0)
                        {
                            found = true;
                            break;
                        }
                    }

                    if (!found)
                    {
                        return false;
                    }
                }

                return true;
            }

            private void Record(int[] layout)
            {
                if (preferred != null || !result.Solved)
                {
                    result.Solution = new ReferencePlacement[layout.Length];
                    for (var slot = 0; slot < layout.Length; slot++)
                    {
                        var plant = layout[slot];
                        result.Solution[plant] = new ReferencePlacement(level.plants[plant].plantId, level.slots[slot].slotId);
                    }
                }

                result.SolutionCount = preferred == null ? result.SolutionCount + 1 : 1;
            }

            private static ulong Bit(int index) => 1UL << index;

            private static int FirstBit(ulong mask)
            {
                var index = 0;
                while ((mask & 1) == 0)
                {
                    mask >>= 1;
                    index++;
                }

                return index;
            }

            private static int CountBits(ulong mask)
            {
                var count = 0;
                while (mask != 0)
                {
                    mask &= mask - 1;
                    count++;
                }

                return count;
            }
        }
    }
}
