using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TreeMates
{
    internal static class ChapterLevelGenerator
    {
        internal const int DefaultSeed = 90127;
        internal const int MaximumMainDrop = 6;

        private static readonly int[] MinimumPots = { 2, 4, 6, 9, 16 };
        private static readonly int[] MaximumPots = { 9, 16, 20, 30, 48 };
        private static readonly int[] Dimensions = { 4, 5, 5, 6, 7 };
        private static readonly int[] MinimumNeeds = { 1, 2, 3, 3, 4 };
        private static readonly Vector2Int[] Directions =
        {
            Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right
        };

        internal static LevelDefinition[] Generate(int chapter, int seed)
        {
            var levels = new List<LevelDefinition>();
            var previousMain = double.NegativeInfinity;
            var hardest = double.NegativeInfinity;
            try
            {
                for (var index = 1; index <= 20; index++)
                {
                    var random = new System.Random(unchecked(seed + chapter * 1009 + index * 7919));
                    var level = chapter == 1 && index <= 4
                        ? Tutorial(index)
                        : SelectCandidate(chapter, index, random, previousMain, hardest);
                    levels.Add(level);
                    var difficulty = Analyze(level);
                    hardest = Math.Max(hardest, difficulty.Score);
                    if (level.kind == LevelKind.Main)
                    {
                        previousMain = difficulty.Score;
                    }
                }

                return levels.ToArray();
            }
            catch
            {
                foreach (var level in levels)
                {
                    DestroyDraft(level);
                }

                throw;
            }
        }

        internal static LevelDifficulty Analyze(LevelDefinition level)
        {
            // The node limit makes candidate acceptance independent of wall-clock speed.
            return LevelDifficulty.Analyze(level, int.MaxValue, 3000);
        }

        private static LevelDefinition SelectCandidate(int chapter, int index, System.Random random,
            double previousMain, double hardest)
        {
            var kind = LevelKinds.ForIndex(index);
            var progress = (index - 1) / 19.0;
            var max = MaximumPots[chapter - 1];
            var min = MinimumPots[chapter - 1];
            var pots = min + (int)Math.Round((max - min) * progress);
            if (kind == LevelKind.Bonus)
            {
                pots = Math.Max(min, pots - Math.Max(1, (max - min) / 5));
            }

            var extraNeeds = chapter != 2 && chapter != 3 && kind != LevelKind.Bonus
                ? (int)Math.Round(pots * progress) : 0;
            var target = pots * MinimumNeeds[chapter - 1] + extraNeeds + (kind == LevelKind.Challenge ? 9 : 2);
            if (kind == LevelKind.Bonus)
            {
                target = Math.Min(target, (int)Math.Floor(previousMain));
            }
            LevelDefinition best = null;
            var bestDistance = double.PositiveInfinity;
            var environment = EnvironmentFor(chapter, index);
            for (var attempt = 0; attempt < 24 && bestDistance > .01; attempt++)
            {
                var candidatePots = kind == LevelKind.Bonus ? Math.Max(min, pots - attempt / 6) : pots;
                var grid = MakeGrid(chapter, candidatePots, environment, kind, random, attempt);
                var draft = CreateBoard(chapter, index, environment, grid);
                if (environment == EnvironmentType.Rain)
                {
                    draft.rainCovered = draft.slots.Where((slot, i) => i % 4 == 0)
                        .Select(slot => Cell(slot.gridPosition)).ToArray();
                }

                if (!TryFillPlants(draft, random, extraNeeds, attempt))
                {
                    DestroyDraft(draft);
                    continue;
                }

                var difficulty = Analyze(draft);
                var distance = Math.Abs(difficulty.Score - target);
                if (!difficulty.Search.Solved || difficulty.Search.TimedOut || distance >= bestDistance ||
                    (kind == LevelKind.Main && difficulty.Score < previousMain - MaximumMainDrop) ||
                    (kind == LevelKind.Bonus && difficulty.Score > previousMain) ||
                    (kind == LevelKind.Challenge && difficulty.Score <= hardest))
                {
                    DestroyDraft(draft);
                    continue;
                }

                DestroyDraft(best);
                best = draft;
                bestDistance = distance;
            }

            return best ?? throw new InvalidOperationException($"No candidate met the difficulty target for {chapter}-{index}.");
        }

        private static EnvironmentType EnvironmentFor(int chapter, int index)
        {
            if (chapter > 1 && index >= 13)
            {
                return EnvironmentType.Night;
            }

            if (chapter == 1)
            {
                return index == 5 || index == 9 ? EnvironmentType.Sun : EnvironmentType.Spray;
            }

            if (chapter >= 4 && index > 1)
            {
                return index % 3 == 0 ? EnvironmentType.Spray : EnvironmentType.Rain;
            }

            return index % 3 == 1 ? EnvironmentType.Sun :
                index % 3 == 2 ? EnvironmentType.Rain : EnvironmentType.Spray;
        }

        private static string[] MakeGrid(int chapter, int count, EnvironmentType environment, LevelKind kind,
            System.Random random, int attempt)
        {
            var fixture = environment == EnvironmentType.Night ? 'L' :
                environment == EnvironmentType.Spray ? 'S' : '.';
            var max = Dimensions[chapter - 1];
            var useHole = chapter >= 3 && count >= 8 && count + 1 + (fixture == '.' ? 0 : 1) <= max * max;
            var area = count + (fixture == '.' ? 0 : 1) + (useHole ? 1 : 0);
            var width = Math.Min(max, (int)Math.Ceiling(Math.Sqrt(area)));
            var height = (area + width - 1) / width;
            if (attempt % 3 == 1 || (kind == LevelKind.Bonus && attempt % 2 == 0))
            {
                var swap = width;
                width = height;
                height = swap;
            }

            var grid = Enumerable.Range(0, height).Select(y => Enumerable.Repeat('P', width).ToArray()).ToArray();
            if (fixture != '.')
            {
                grid[0][0] = fixture;
            }

            if (useHole)
            {
                grid[height / 2][width / 2] = '.';
            }

            var remaining = width * height - area;
            while (remaining > 0)
            {
                var positions = Pots(grid).Where(cell => cell.x == 0 || cell.y == 0 ||
                    cell.x == width - 1 || cell.y == height - 1);
                var candidates = kind == LevelKind.Bonus
                    ? positions.OrderBy(cell => cell.y).ThenByDescending(cell => cell.x).ToArray()
                    : positions.OrderBy(cell => random.Next()).ToArray();
                if (chapter >= 4 && fixture == '.' && width > 2 && remaining == width * height - area)
                {
                    candidates = candidates.OrderBy(cell => cell == new Vector2Int(1, 0) ? 0 : 1).ToArray();
                }

                var removed = false;
                foreach (var cell in candidates)
                {
                    grid[cell.y][cell.x] = '.';
                    if (Connected(grid, count + remaining - 1))
                    {
                        remaining--;
                        removed = true;
                        break;
                    }

                    grid[cell.y][cell.x] = 'P';
                }

                if (!removed)
                {
                    throw new InvalidOperationException("Could not trim a connected shape.");
                }
            }

            var mirrorX = random.Next(2) == 0;
            var mirrorY = random.Next(2) == 0;
            if (mirrorY)
            {
                Array.Reverse(grid);
            }

            var rows = grid.Select(row => new string(mirrorX ? row.Reverse().ToArray() : row)).ToArray();
            var occupied = rows.SelectMany((row, y) => row.Select((cell, x) => (cell, x, y)))
                .Where(item => item.cell != '.').ToArray();
            var left = occupied.Min(item => item.x);
            var top = occupied.Min(item => item.y);
            var tightWidth = occupied.Max(item => item.x) - left + 1;
            return rows.Skip(top).Take(occupied.Max(item => item.y) - top + 1)
                .Select(row => row.Substring(left, tightWidth)).ToArray();
        }

        private static IEnumerable<Vector2Int> Pots(char[][] grid)
        {
            for (var y = 0; y < grid.Length; y++)
            {
                for (var x = 0; x < grid[y].Length; x++)
                {
                    if (grid[y][x] == 'P')
                    {
                        yield return new Vector2Int(x, y);
                    }
                }
            }
        }

        private static bool Connected(char[][] grid, int count)
        {
            var pots = new HashSet<Vector2Int>(Pots(grid));
            var pending = new Queue<Vector2Int>();
            var first = pots.First();
            pending.Enqueue(first);
            pots.Remove(first);
            var visited = 0;
            while (pending.Count > 0)
            {
                var cell = pending.Dequeue();
                visited++;
                foreach (var direction in Directions)
                {
                    var neighbour = cell + direction;
                    if (pots.Remove(neighbour))
                    {
                        pending.Enqueue(neighbour);
                    }
                }
            }

            return visited == count;
        }

        private static bool TryFillPlants(LevelDefinition level, System.Random random, int extraNeeds, int attempt)
        {
            var count = level.slots.Length;
            var layout = ShuffledIndices(count, random);
            var colors = Enumerable.Range(0, count)
                .Select(i => (PlantColor)random.Next(attempt < 12 ? 5 : 3)).ToArray();
            var availableColors = colors.Distinct().OrderBy(color => color).ToArray();
            var extras = new HashSet<int>(ShuffledIndices(count, random).Take(extraNeeds));
            level.plants = new PlantDefinition[count];
            level.referenceSolution = new ReferencePlacement[count];
            for (var i = 0; i < count; i++)
            {
                var slot = layout[i];
                var board = new BoardConditions(level, slot);
                var neighbours = new HashSet<PlantColor>(board.Neighbours.Select(other => colors[other]));
                var desired = MinimumNeeds[level.chapterIndex - 1] + (extras.Contains(i) ? 1 : 0);
                var pool = SatisfiedNeeds(level, board, neighbours, availableColors).ToArray();
                var needs = ShuffledIndices(pool.Length, random).Select(index => pool[index])
                    .OrderBy(need => Priority(level, need, attempt)).Take(desired).ToList();
                if (needs.Count != desired)
                {
                    return false;
                }

                AddPlant(level, i, slot, colors[slot], needs);
            }

            return true;
        }

        private static int Priority(LevelDefinition level, PlantNeed need, int attempt)
        {
            if (need.type == PlantNeedType.Light || need.type == PlantNeedType.Soil ||
                need.type == PlantNeedType.Alone)
            {
                return 0;
            }

            if (level.chapterIndex == 2 && need.type == PlantNeedType.Near)
            {
                return 0;
            }

            if (level.kind == LevelKind.Bonus || attempt >= 10)
            {
                return need.type == PlantNeedType.Avoid ? 1 : 2;
            }

            return 1;
        }

        private static IEnumerable<PlantNeed> SatisfiedNeeds(LevelDefinition level, BoardConditions board,
            HashSet<PlantColor> neighbours, PlantColor[] availableColors)
        {
            if (level.environment == EnvironmentType.Rain || level.environment == EnvironmentType.Spray)
            {
                yield return new PlantNeed { type = PlantNeedType.Soil, soil = board.IsWet ? SoilState.Wet : SoilState.Dry };
            }

            if (level.IsNight)
            {
                yield return new PlantNeed { type = PlantNeedType.Light, light = board.IsLit ? LightState.Lit : LightState.Dark };
            }

            yield return Position(board.IsEdge ? PositionNeed.Edge : PositionNeed.Center);
            if (board.IsTop)
            {
                yield return Position(PositionNeed.Top);
            }

            if (board.IsBottom)
            {
                yield return Position(PositionNeed.Bottom);
            }

            if (level.chapterIndex >= 4 && board.Neighbours.Count <= 1)
            {
                yield return new PlantNeed { type = PlantNeedType.Alone };
            }

            if (level.chapterIndex < 2)
            {
                yield break;
            }

            foreach (var color in availableColors)
            {
                if (neighbours.Contains(color))
                {
                    yield return new PlantNeed { type = PlantNeedType.Near, color = color };
                }
                else if (level.chapterIndex >= 3)
                {
                    yield return new PlantNeed { type = PlantNeedType.Avoid, color = color };
                }
            }
        }

        private static LevelDefinition Tutorial(int index)
        {
            var spray = index == 3;
            var grid = spray ? new[] { "SPP", ".PP" } : index == 1 ? new[] { "P", "P" } : new[] { "PP", "PP" };
            var level = CreateBoard(1, index, spray ? EnvironmentType.Spray : EnvironmentType.Sun, grid);
            level.plants = new PlantDefinition[level.slots.Length];
            level.referenceSolution = new ReferencePlacement[level.slots.Length];
            for (var i = 0; i < level.slots.Length; i++)
            {
                var board = new BoardConditions(level, i);
                var need = spray
                    ? new PlantNeed { type = PlantNeedType.Soil, soil = board.IsWet ? SoilState.Wet : SoilState.Dry }
                    : Position(index == 1 ? PositionNeed.Edge :
                        board.IsTop ? PositionNeed.Top : PositionNeed.Bottom);
                var needs = new List<PlantNeed> { need };
                if (index == 2 && i == 0)
                {
                    needs.Add(Position(PositionNeed.Edge));
                }

                AddPlant(level, i, i, (PlantColor)i, needs);
            }

            return level;
        }

        private static PlantNeed Position(PositionNeed position) =>
            new PlantNeed { type = PlantNeedType.Position, position = position };

        private static int[] ShuffledIndices(int count, System.Random random)
        {
            var indices = Enumerable.Range(0, count).ToArray();
            for (var i = count - 1; i > 0; i--)
            {
                var other = random.Next(i + 1);
                var value = indices[i];
                indices[i] = indices[other];
                indices[other] = value;
            }

            return indices;
        }

        internal static LevelDefinition CreateBoard(int chapter, int index, EnvironmentType environment, string[] grid)
        {
            var level = ScriptableObject.CreateInstance<LevelDefinition>();
            level.levelId = $"c{chapter}-l{index:00}";
            level.name = level.levelId;
            level.displayName = "";
            level.chapterIndex = chapter;
            level.levelIndex = index;
            level.kind = LevelKinds.ForIndex(index);
            level.environment = environment;
            level.boardWidth = grid[0].Length;
            level.boardHeight = grid.Length;
            var pots = new List<SlotDefinition>();
            var lamps = new List<GridCellReference>();
            var sprays = new List<GridCellReference>();
            for (var y = 0; y < grid.Length; y++)
            {
                for (var x = 0; x < grid[y].Length; x++)
                {
                    var position = new Vector2Int(x, y);
                    switch (grid[y][x])
                    {
                        case 'P':
                            var slot = ScriptableObject.CreateInstance<SlotDefinition>();
                            slot.name = $"Pot_{pots.Count}";
                            slot.slotId = $"{level.levelId}-slot-{pots.Count}";
                            slot.gridPosition = position;
                            pots.Add(slot);
                            break;
                        case 'L':
                            lamps.Add(Cell(position));
                            break;
                        case 'S':
                            sprays.Add(Cell(position));
                            break;
                    }
                }
            }

            level.slots = pots.ToArray();
            level.lampCells = lamps.ToArray();
            level.sprayCells = sprays.ToArray();
            // GDD 2.4: one move per plant (one plant per pot) plus the spare moves of this kind of level.
            var spare = level.kind == LevelKind.Bonus ? 18 : level.kind == LevelKind.Challenge ? 3 : 8;
            level.moveLimit = pots.Count + spare;
            level.threeStarMoves = pots.Count + 2;
            level.twoStarMoves = Math.Min(pots.Count + 5, level.moveLimit);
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
