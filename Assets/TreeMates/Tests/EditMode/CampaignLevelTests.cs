using System;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TreeMates
{
    public sealed class CampaignLevelTests
    {
        private static readonly int[] MinimumPots = { 2, 4, 6, 9, 16 };
        private static readonly int[] MaximumPots = { 9, 16, 20, 30, 49 };
        private static readonly int[] MinimumNeeds = { 1, 2, 3, 3, 4 };
        private static readonly int[] MaximumNeeds = { 2, 2, 3, 4, 5 };

        [Test]
        public void AllHundredLevelsValidateAndFollowChapterProgressionWithinOneMinute()
        {
            var stopwatch = Stopwatch.StartNew();
            var catalog = Resources.Load<LevelCatalog>("GameCatalog");
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.chapters.Length, Is.EqualTo(5));
            Assert.That(catalog.levels.Length, Is.EqualTo(100));
            Assert.That(catalog.levels.Select(level => level.levelId).Distinct().Count(), Is.EqualTo(100));

            var lastChallenge = double.PositiveInfinity;
            for (var chapter = 0; chapter < catalog.chapters.Length; chapter++)
            {
                var chapterAsset = catalog.chapters[chapter];
                Assert.That(chapterAsset.index, Is.EqualTo(chapter + 1));
                Assert.That(chapterAsset.levels.Length, Is.EqualTo(20));
                if (chapter >= 2)
                {
                    Assert.That(chapterAsset.levels.Any(HasInteriorHole), Is.True, chapterAsset.chapterId);
                }

                var mainScore = double.NegativeInfinity;
                var hardest = double.NegativeInfinity;
                for (var index = 1; index <= 20; index++)
                {
                    var level = chapterAsset.levels[index - 1];
                    Assert.That(level, Is.SameAs(catalog.levels[chapter * 20 + index - 1]));
                    CheckContent(level, chapter, index);

                    var result = LevelValidator.Validate(level);
                    Assert.That(result.IsValid, Is.True, $"{level.levelId}: {string.Join("; ", result.Errors)}");
                    Assert.That(result.MinimumMoves, Is.EqualTo(level.plants.Length), level.levelId);
                    Assert.That(level.referenceSolution.Length, Is.EqualTo(level.plants.Length), level.levelId);

                    var difficulty = LevelDifficulty.Analyze(level, 2000);
                    Assert.That(difficulty.Search.Solved, Is.True, level.levelId);
                    Assert.That(difficulty.Search.TimedOut, Is.False, level.levelId);
                    if (level.kind == LevelKind.Main)
                    {
                        Assert.That(difficulty.Score, Is.GreaterThanOrEqualTo(mainScore - 6), level.levelId);
                        mainScore = difficulty.Score;
                    }

                    if (level.kind == LevelKind.Bonus)
                    {
                        Assert.That(difficulty.Score, Is.LessThanOrEqualTo(mainScore), level.levelId);
                    }

                    if (index == 1)
                    {
                        Assert.That(difficulty.Score, Is.LessThan(lastChallenge), level.levelId);
                    }

                    if (index == 20)
                    {
                        Assert.That(difficulty.Score, Is.GreaterThan(hardest), level.levelId);
                        lastChallenge = difficulty.Score;
                    }

                    hardest = Math.Max(hardest, difficulty.Score);
                }
            }

            Assert.That(stopwatch.Elapsed.TotalSeconds, Is.LessThan(60));
        }

        [Test]
        public void ShopTutorialBoardsTeachPlacementSoilAndAOneMoveSwap()
        {
            var levels = Resources.Load<LevelCatalog>("GameCatalog").chapters[0].levels;
            Assert.That(levels[0].slots.Length, Is.EqualTo(2));
            Assert.That(levels[0].plants.Length, Is.EqualTo(2));
            Assert.That(levels[1].plants.All(plant => plant.needs.All(need => need.type == PlantNeedType.Position)));
            Assert.That(levels[2].environment, Is.EqualTo(EnvironmentType.Spray));
            var soil = levels[2].plants.SelectMany(plant => plant.needs).Where(need => need.type == PlantNeedType.Soil);
            Assert.That(soil.Select(need => need.soil).Distinct().Count(), Is.EqualTo(2));

            var swap = levels[3];
            var game = new GameManager();
            game.LoadLevel(swap);
            var targets = swap.referenceSolution.Select(placement =>
                Array.FindIndex(swap.slots, slot => slot.slotId == placement.slotId)).ToArray();
            var first = 0;
            var second = Array.FindIndex(swap.plants, plant => plant.needs[0].position != swap.plants[first].needs[0].position);
            Assert.That(second, Is.GreaterThan(0));
            for (var i = 0; i < targets.Length; i++)
            {
                var target = i == first ? targets[second] : i == second ? targets[first] : targets[i];
                Assert.That(game.TryPlace(i, target), Is.True);
            }

            Assert.That(game.Current.Status, Is.EqualTo(GameState.Playing));
            Assert.That(game.Current.MovesUsed, Is.EqualTo(targets.Length));
            Assert.That(game.TryPlace(first, targets[first]), Is.True);
            Assert.That(game.Current.Status, Is.EqualTo(GameState.Won));
            Assert.That(game.Current.MovesUsed, Is.EqualTo(targets.Length + 1));
        }

        [Test]
        public void SolverCountsAndCapsLayoutsOnFortyNinePotsAndReportsTimeout()
        {
            var level = ScriptableObject.CreateInstance<LevelDefinition>();
            level.boardWidth = 7;
            level.boardHeight = 7;
            level.slots = Enumerable.Range(0, 49).Select(i =>
            {
                var slot = ScriptableObject.CreateInstance<SlotDefinition>();
                slot.slotId = $"s{i}";
                slot.gridPosition = new Vector2Int(i % 7, i / 7);
                return slot;
            }).ToArray();
            level.plants = Enumerable.Range(0, 49).Select(i =>
            {
                var plant = ScriptableObject.CreateInstance<PlantDefinition>();
                plant.plantId = $"p{i}";
                return plant;
            }).ToArray();
            try
            {
                var result = LevelSolver.Solve(level, 50, timeoutMilliseconds: 2000);
                Assert.That(result.Solved, Is.True);
                Assert.That(result.TimedOut, Is.False);
                Assert.That(result.Solution.Length, Is.EqualTo(49));
                Assert.That(result.SolutionCount, Is.EqualTo(50));
                Assert.That(result.ReachedSolutionLimit, Is.True);
                var interrupted = LevelSolver.Solve(level, 50, timeoutMilliseconds: 0);
                Assert.That(interrupted.TimedOut, Is.True);
                Assert.That(interrupted.ReachedSolutionLimit, Is.False);
            }
            finally
            {
                foreach (var slot in level.slots)
                {
                    Object.DestroyImmediate(slot);
                }

                foreach (var plant in level.plants)
                {
                    Object.DestroyImmediate(plant);
                }

                Object.DestroyImmediate(level);
            }
        }

        private static bool HasInteriorHole(LevelDefinition level)
        {
            var used = level.slots.Select(slot => slot.gridPosition)
                .Concat(level.lampCells.Select(cell => cell.gridPosition))
                .Concat(level.sprayCells.Select(cell => cell.gridPosition)).ToArray();
            for (var x = 1; x < level.boardWidth - 1; x++)
            {
                for (var y = 1; y < level.boardHeight - 1; y++)
                {
                    if (!used.Contains(new Vector2Int(x, y)))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static void CheckContent(LevelDefinition level, int chapter, int index)
        {
            var id = $"c{chapter + 1}-l{index:00}";
            Assert.That(level.levelId, Is.EqualTo(id));
            Assert.That(level.chapterIndex, Is.EqualTo(chapter + 1), id);
            Assert.That(level.levelIndex, Is.EqualTo(index), id);
            var kind = index == 20 ? LevelKind.Challenge :
                new[] { 5, 9, 13, 17 }.Contains(index) ? LevelKind.Bonus : LevelKind.Main;
            Assert.That(level.kind, Is.EqualTo(kind), id);
            // GDD 2.4/2.6: every placement costs a move, so the limits count the plants plus spare moves.
            var plants = level.plants.Length;
            Assert.That(level.moveLimit, Is.EqualTo(plants + (kind == LevelKind.Bonus ? 18 : kind == LevelKind.Challenge ? 3 : 8)), id);
            Assert.That(level.threeStarMoves, Is.EqualTo(plants + 2), id);
            // 3 stars <= 2 stars <= move limit, so challenge levels cap two stars at their limit.
            Assert.That(level.twoStarMoves, Is.EqualTo(Mathf.Min(plants + 5, level.moveLimit)), id);
            Assert.That(level.threeStarMoves, Is.LessThanOrEqualTo(level.twoStarMoves), id);
            Assert.That(level.twoStarMoves, Is.LessThanOrEqualTo(level.moveLimit), id);
            Assert.That(level.slots.Length, Is.InRange(MinimumPots[chapter], MaximumPots[chapter]), id);
            var dimensionLimit = chapter < 3 ? 5 : chapter == 3 ? 6 : 7;
            Assert.That(Math.Max(level.boardWidth, level.boardHeight), Is.LessThanOrEqualTo(dimensionLimit), id);
            Assert.That(level.IsNight, Is.EqualTo(chapter > 0 && index >= 13), id);
            if (chapter == 0)
            {
                Assert.That(level.environment == EnvironmentType.Sun || level.environment == EnvironmentType.Spray, Is.True, id);
            }

            Assert.That(level.lampCells.Length > 0, Is.EqualTo(level.IsNight), id);
            Assert.That(level.sprayCells.Length > 0, Is.EqualTo(level.environment == EnvironmentType.Spray), id);
            var boardCells = level.slots.Select(slot => slot.gridPosition)
                .Concat(level.lampCells.Select(cell => cell.gridPosition))
                .Concat(level.sprayCells.Select(cell => cell.gridPosition)).ToArray();
            Assert.That(boardCells.Min(cell => cell.x), Is.Zero, id);
            Assert.That(boardCells.Min(cell => cell.y), Is.Zero, id);
            Assert.That(boardCells.Max(cell => cell.x), Is.EqualTo(level.boardWidth - 1), id);
            Assert.That(boardCells.Max(cell => cell.y), Is.EqualTo(level.boardHeight - 1), id);
            if (level.environment == EnvironmentType.Rain)
            {
                Assert.That(level.rainCovered.Length, Is.InRange(1, level.slots.Length - 1), id);
            }

            foreach (var plant in level.plants)
            {
                Assert.That(plant.needs.Count, Is.InRange(MinimumNeeds[chapter], MaximumNeeds[chapter]), id);
                foreach (var need in plant.needs)
                {
                    Assert.That(need.type != PlantNeedType.Near || chapter >= 1, Is.True, id);
                    Assert.That(need.type != PlantNeedType.Light || (chapter >= 1 && level.IsNight), Is.True, id);
                    Assert.That(need.type != PlantNeedType.Avoid || chapter >= 2, Is.True, id);
                    Assert.That(need.type != PlantNeedType.Alone || chapter >= 3, Is.True, id);
                    Assert.That(need.type != PlantNeedType.Soil || level.environment == EnvironmentType.Rain ||
                        level.environment == EnvironmentType.Spray, Is.True, id);
                }
            }
        }
    }
}
