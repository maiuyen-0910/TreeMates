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
        // Read the approved export independently of the Unity JSON importer. Descriptions may contain commas.
        private static readonly string[][] Plan = System.IO.File.ReadAllLines("tools/levels/Tree_Mate_60.csv")
            .Skip(1).Select(line => System.Text.RegularExpressions.Regex.Split(line, ",(?=(?:[^\"]*\"[^\"]*\")*[^\"]*$)"))
            .ToArray();

        [Test]
        public void AllSixtyLevelsValidateAndFollowChapterProgressionWithinOneMinute()
        {
            var stopwatch = Stopwatch.StartNew();
            var catalog = Resources.Load<LevelCatalog>("GameCatalog");
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.chapters.Length, Is.EqualTo(5));
            Assert.That(catalog.levels.Length, Is.EqualTo(60));
            Assert.That(catalog.levels.Select(level => level.levelId).Distinct().Count(), Is.EqualTo(60));

            Assert.That(Plan.Length, Is.EqualTo(60));
            Assert.That(Plan.Count(r => !string.IsNullOrEmpty(r[20])), Is.EqualTo(15));
            Assert.That(catalog.levels.SelectMany(l => l.plants).Count(p => p.needs.Count == 0), Is.EqualTo(57));
            Assert.That(catalog.levels.Sum(l => l.plants.Length), Is.EqualTo(643));
            Assert.That(catalog.levels.SelectMany(l => l.plants).Sum(p => p.needs.Count), Is.EqualTo(1365));
            Assert.That(catalog.levels.Count(l => l.kind == LevelKind.Bonus), Is.EqualTo(16));
            Assert.That(catalog.levels.Count(l => l.kind == LevelKind.Challenge), Is.EqualTo(5));
            Assert.That(catalog.levels.First(l => l.environment == EnvironmentType.Spray).levelId, Is.EqualTo("c2-l03"));
            Assert.That(catalog.levels.First(l => l.environment == EnvironmentType.Rain).levelId, Is.EqualTo("c3-l05"));
            Assert.That(catalog.levels.First(l => l.IsNight).levelId, Is.EqualTo("c4-l07"));
            string FirstWish(PlantNeedType type) => catalog.levels.First(l => l.plants.Any(p =>
                p.needs.Any(n => n.type == type))).levelId;
            Assert.That(FirstWish(PlantNeedType.Soil), Is.EqualTo("c2-l05"));
            Assert.That(FirstWish(PlantNeedType.Light), Is.EqualTo("c4-l07"));
            Assert.That(FirstWish(PlantNeedType.Position), Is.EqualTo("c1-l02"));
            Assert.That(FirstWish(PlantNeedType.Near), Is.EqualTo("c2-l01"));
            Assert.That(FirstWish(PlantNeedType.Avoid), Is.EqualTo("c3-l01"));
            Assert.That(catalog.levels.First(HasInteriorHole).levelId, Is.EqualTo("c3-l02"));
            string FirstPair(PlantNeedType type) => catalog.levels.First(l => l.plants.Any(p =>
                p.needs.Where(n => n.type == type).Select(n => n.color).Distinct().Count() >= 2)).levelId;
            Assert.That(FirstPair(PlantNeedType.Near), Is.EqualTo("c4-l01"));
            Assert.That(FirstPair(PlantNeedType.Avoid), Is.EqualTo("c5-l01"));

            for (var chapter = 0; chapter < catalog.chapters.Length; chapter++)
            {
                var chapterAsset = catalog.chapters[chapter];
                Assert.That(chapterAsset.index, Is.EqualTo(chapter + 1));
                Assert.That(chapterAsset.levels.Length, Is.EqualTo(12));
                if (chapter >= 2)
                {
                    Assert.That(chapterAsset.levels.Any(HasInteriorHole), Is.True, chapterAsset.chapterId);
                }

                var previousPeak = 0d;
                for (var index = 1; index <= 12; index++)
                {
                    var level = chapterAsset.levels[index - 1];
                    Assert.That(level, Is.SameAs(catalog.levels[chapter * 12 + index - 1]));
                    CheckContent(level, chapter, index);

                    var result = LevelValidator.Validate(level);
                    Assert.That(result.IsValid, Is.True, $"{level.levelId}: {string.Join("; ", result.Errors)}");
                    Assert.That(result.MinimumMoves, Is.EqualTo(level.plants.Length), level.levelId);
                    Assert.That(level.referenceSolution.Length, Is.EqualTo(level.plants.Length), level.levelId);

                    var difficulty = LevelDifficulty.Analyze(level, 2000);
                    Assert.That(difficulty.Search.Solved, Is.True, level.levelId);
                    Assert.That(difficulty.Search.TimedOut, Is.False, level.levelId);
                    var row = Plan[chapter * 12 + index - 1];
                    var score = double.Parse(row[24], System.Globalization.CultureInfo.InvariantCulture);
                    Assert.That(difficulty.Score, Is.EqualTo(score).Within(.001), level.levelId);
                    var before = double.Parse(row[23], System.Globalization.CultureInfo.InvariantCulture);
                    if (!string.IsNullOrEmpty(row[20]) || row[38] == "Vận dụng")
                    {
                        Assert.That(level.plants.Length, Is.LessThanOrEqualTo(6), level.levelId);
                        Assert.That(level.plants.Sum(p => p.needs.Count), Is.LessThanOrEqualTo(2), level.levelId);
                        Assert.That(difficulty.Score, Is.LessThanOrEqualTo(before + .001), level.levelId);
                    }
                    else if (level.chapterIndex == 4 && index >= 8 && index <= 10)
                    {
                        Assert.That(difficulty.Score, Is.LessThanOrEqualTo(before + .001), level.levelId);
                    }
                    else
                    {
                        Assert.That(difficulty.Score, Is.EqualTo(before).Within(.001), level.levelId);
                    }
                    Assert.That(difficulty.Search.SolutionCount, Is.EqualTo(int.Parse(row[25])), level.levelId);
                    if (index == 12)
                    {
                        Assert.That(level.kind, Is.EqualTo(LevelKind.Challenge));
                        Assert.That(difficulty.Score, Is.GreaterThan(previousPeak), level.levelId);
                        Assert.That(level.targetDifficulty, Is.GreaterThan(chapterAsset.levels.Take(11)
                            .Max(item => item.targetDifficulty)), level.levelId);
                    }
                    previousPeak = Math.Max(previousPeak, difficulty.Score);
                }
            }

            Assert.That(stopwatch.Elapsed.TotalSeconds, Is.LessThan(60));
        }

        [Test]
        public void TutorialBoardsTeachPlacementSoilAndAOneMoveSwap()
        {
            var levels = Resources.Load<LevelCatalog>("GameCatalog").chapters[0].levels;
            Assert.That(levels[0].slots.Length, Is.EqualTo(2));
            Assert.That(levels[0].plants.Length, Is.EqualTo(2));
            Assert.That(levels[1].plants.All(plant => plant.needs.All(need => need.type == PlantNeedType.Position)));
            var sprinkler = Resources.Load<LevelCatalog>("GameCatalog").chapters[1].levels[2];
            Assert.That(sprinkler.environment, Is.EqualTo(EnvironmentType.Spray));
            var soilLesson = Resources.Load<LevelCatalog>("GameCatalog").chapters[1].levels[4];
            var soil = soilLesson.plants.SelectMany(plant => plant.needs).Where(need => need.type == PlantNeedType.Soil);
            Assert.That(soil.Select(need => need.soil).Distinct().Count(), Is.EqualTo(2));

            var swap = levels[3];
            var game = new GameManager();
            game.LoadLevel(swap);
            var targets = swap.referenceSolution.Select(placement =>
                Array.FindIndex(swap.slots, slot => slot.slotId == placement.slotId)).ToArray();
            var first = 0;
            var second = Array.FindIndex(swap.plants, plant => plant.needs.Any(n => n.type == PlantNeedType.Position && n.position == PositionNeed.Bottom));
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
        public void FirstNeighbourLessonHasOneRequesterAndOneDistinctTarget()
        {
            var level = Resources.Load<LevelCatalog>("GameCatalog").chapters[1].levels[0];
            Assert.AreEqual(2, level.boardWidth);
            Assert.AreEqual(2, level.boardHeight);
            Assert.AreEqual(2, level.plants.Select(p => p.color).Distinct().Count());
            var subject = level.plants.Single(p => p.needs.Count > 0);
            var need = subject.needs.Single();
            Assert.AreEqual(PlantNeedType.Near, need.type);
            Assert.AreNotEqual(subject.color, need.color);
            Assert.AreEqual(1, level.plants.Count(p => p.color == need.color));
            Assert.IsFalse(NeedEvaluator.FitsPot(level, Array.IndexOf(level.plants, subject), 0));
        }

        [Test]
        public void WeatherLessonsKeepAVisibleContrastAndIntroduceLightAtNight()
        {
            var catalog = Resources.Load<LevelCatalog>("GameCatalog");
            foreach (var id in new[] { "c2-l03", "c2-l05", "c3-l05", "c4-l07" })
            {
                var level = catalog.levels.Single(l => l.levelId == id);
                Assert.AreEqual(id == "c2-l03" ? 6 : 4, level.slots.Length, id);
                var shown = level.slots.Select((slot, i) => new BoardConditions(level, i))
                    .Count(c => level.IsNight ? c.IsLit : c.IsWet);
                Assert.AreEqual(id == "c3-l05" || id == "c2-l03" ? 3 : 2, shown, id);
                var needs = level.plants.SelectMany(p => p.needs).ToArray();
                if (id == "c2-l03")
                {
                    Assert.That(needs.All(n => n.type == PlantNeedType.Position), id);
                }
                else
                {
                    Assert.AreEqual(2, needs.Length, id);
                    Assert.That(needs.All(n => n.type == (level.IsNight ? PlantNeedType.Light : PlantNeedType.Soil)), id);
                }
            }
        }

        [Test]
        public void OnlyTheFirstAdjacentColourBoardIntroducesThatRule()
        {
            var levels = Resources.Load<LevelCatalog>("GameCatalog").chapters[1].levels;
            for (var i = 0; i < levels.Length; i++)
            {
                var row = Plan[12 + i];
                Assert.AreEqual(i == 0 || i == 2 || i == 4, row[20].Length > 0, levels[i].levelId);
                if (i == 1 || i == 3 || i == 5)
                {
                    var need = levels[i].plants.SelectMany(p => p.needs).Single();
                    Assert.AreEqual(PlantNeedType.Near, need.type);
                    Assert.IsFalse(need.byShape);
                }
            }
        }

        [Test]
        public void SprinklerWatersTheMiddlePotAndBothDiagonalsOnly()
        {
            var board = Resources.Load<LevelCatalog>("GameCatalog").chapters[1].levels[2];
            var source = board.sprayCells.Single().gridPosition;
            Assert.AreEqual(6, board.slots.Length);
            var wet = board.slots.Where((pot, index) => new BoardConditions(board, index).IsWet)
                .Select(pot => pot.gridPosition - source).ToArray();
            CollectionAssert.AreEquivalent(new[] { new Vector2Int(-1, 1), new Vector2Int(0, 1),
                new Vector2Int(1, 1) }, wet);
        }

        [Test]
        public void ChapterFourTeachesLightOnceThenAppliesItBeforeRainAndSpray()
        {
            var chapter = Resources.Load<LevelCatalog>("GameCatalog").chapters[3];
            var boards = chapter.levels.Skip(6).ToArray();
            CollectionAssert.AreEqual(new[] { EnvironmentType.Night, EnvironmentType.Night,
                EnvironmentType.Rain, EnvironmentType.Spray, EnvironmentType.Sun, EnvironmentType.Night },
                boards.Select(l => l.environment));
            CollectionAssert.AreEqual(new[] { 4, 6, 12, 17, 16, 21 }, boards.Select(l => l.plants.Length));
            CollectionAssert.AreEquivalent(new[] { LightState.Lit, LightState.Dark },
                boards[0].plants.SelectMany(p => p.needs).Select(n => n.light));
            Assert.That(boards[1].plants.All(p => p.needs.Any(n => n.type == PlantNeedType.Light)));
            Assert.That(boards[1].plants.SelectMany(p => p.needs).Count(n => n.type == PlantNeedType.Near), Is.EqualTo(2));
            Assert.That(Plan[42][20], Is.Not.Empty);
            Assert.That(Plan.Skip(43).Take(5).All(r => string.IsNullOrEmpty(r[20])));
        }

        [Test]
        public void ChapterFourFinaleKeepsBothEdgeLampsAndAddsAnInteriorLampAtTheSameDifficulty()
        {
            var board = Resources.Load<LevelCatalog>("GameCatalog").chapters[3].levels[11];
            Assert.AreEqual("c4-l12", board.levelId);
            CollectionAssert.AreEquivalent(new[] { new Vector2Int(0, -1), new Vector2Int(4, -1),
                new Vector2Int(3, 2) }, board.lampCells.Select(l => l.gridPosition).ToArray());
            var lit = board.slots.Where((pot, index) => new BoardConditions(board, index).IsLit)
                .Select(pot => pot.gridPosition).ToArray();
            CollectionAssert.AreEquivalent(new[] { new Vector2Int(0, 0), new Vector2Int(1, 0),
                new Vector2Int(3, 0), new Vector2Int(4, 0),
                new Vector2Int(2, 1), new Vector2Int(3, 1), new Vector2Int(4, 1),
                new Vector2Int(2, 2), new Vector2Int(4, 2),
                new Vector2Int(2, 3), new Vector2Int(3, 3), new Vector2Int(4, 3) }, lit);
            Assert.AreEqual(21, board.plants.Length);
            Assert.AreEqual(63, board.plants.Sum(plant => plant.needs.Count));
            Assert.AreEqual(29, board.moveLimit);
            Assert.AreEqual(23, board.threeStarMoves);
            Assert.AreEqual(26, board.twoStarMoves);
            Assert.AreEqual(66, board.targetDifficulty);
            var result = LevelDifficulty.Analyze(board, 2000);
            Assert.IsFalse(result.Search.TimedOut);
            Assert.AreEqual(63d, result.Score, .001d);
        }

        [Test]
        public void GreenhouseUsesOnlySprayAndNightAtTheOriginalDifficulty()
        {
            var levels = Resources.Load<LevelCatalog>("GameCatalog").chapters[4].levels;
            var scores = new[] { 2d, 24, 51, 59.288, 32, 48, 24, 48, 59, 32, 57, 60 };
            var lamps = new[] { 0, 2, 3, 0, 3, 0, 0, 4, 3, 0, 4, 0 };
            Assert.AreEqual(6, levels.Count(level => level.environment == EnvironmentType.Spray));
            Assert.AreEqual(6, levels.Count(level => level.environment == EnvironmentType.Night));
            foreach (var level in levels)
            {
                var id = level.levelId;
                Assert.IsEmpty(level.rainCovered, id);
                Assert.AreEqual(lamps[level.levelIndex - 1], level.lampCells.Length, id);
                foreach (var lamp in level.lampCells)
                {
                    bool Reaches(Vector2Int pot, GridCellReference light)
                    {
                        var offset = pot - light.gridPosition;
                        return Math.Max(Math.Abs(offset.x), Math.Abs(offset.y)) == 1;
                    }

                    Assert.IsTrue(level.slots.Any(pot => Reaches(pot.gridPosition, lamp) &&
                        level.lampCells.Count(l => Reaches(pot.gridPosition, l)) == 1), id);
                }
                var cells = Enumerable.Range(0, level.slots.Length)
                    .Select(i => new BoardConditions(level, i)).ToArray();
                var affected = cells.Count(cell => level.IsNight ? cell.IsLit : cell.IsWet);
                Assert.That(affected, Is.InRange(1, cells.Length - 1), id);
                if (level.levelIndex > 1)
                {
                    var type = level.IsNight ? PlantNeedType.Light : PlantNeedType.Soil;
                    Assert.IsTrue(level.plants.Any(p => p.needs.Any(n => n.type == type)), id);
                }

                var difficulty = LevelDifficulty.Analyze(level, 2000);
                Assert.IsFalse(difficulty.Search.TimedOut, id);
                Assert.AreEqual(scores[level.levelIndex - 1], difficulty.Score, .001d, id);
            }
        }

        [TestCase(true, 3)]
        [TestCase(false, 1)]
        public void ExtraMovesRememberWhetherTheyWereAFreeLessonAfterResume(bool tutorial, int expectedStars)
        {
            var level = Resources.Load<LevelCatalog>("GameCatalog").chapters[0].levels[7];
            var game = new GameManager { Progress = new PlayerProgress { extraMoves = 1 } };
            game.LoadLevel(level);
            Assert.AreEqual(HelpResult.Applied, tutorial ? game.AddMovesForTutorial() : game.UseExtraMoves());
            Assert.AreEqual(HelpResult.Unavailable, game.UseExtraMoves());
            var saved = PlayerProgress.FromJson(game.Progress.ToJson());
            var resumed = new GameManager { Progress = saved };
            Assert.IsTrue(resumed.Resume(level));
            Assert.IsTrue(resumed.Current.Moves.BonusUsed);
            Assert.AreEqual(level.moveLimit + 3, resumed.Current.MoveLimit);
            Assert.AreEqual(tutorial ? 1 : 0, saved.extraMoves);
            for (var i = 0; i < level.referenceSolution.Length; i++)
            {
                var answer = level.referenceSolution[i];
                Assert.IsTrue(resumed.TryPlace(i, Array.FindIndex(level.slots, s => s.slotId == answer.slotId)));
            }
            Assert.AreEqual(expectedStars, resumed.Current.Stars);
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
            var row = Plan[chapter * 12 + index - 1];
            Assert.That(row[3], Is.EqualTo($"C{chapter + 1}-M{index:00}"));
            Assert.That(row[6], Is.EqualTo(new[] { "Thường", "Thưởng", "Thử thách" }[(int)level.kind]), id);
            Assert.That(row[7], Is.EqualTo(new[] { "Nắng", "Mưa", "Phun nước", "Đêm" }[(int)level.environment]), id);
            Assert.AreEqual(int.Parse(row[12]), level.boardHeight, id);
            Assert.AreEqual(int.Parse(row[13]), level.boardWidth, id);
            Assert.AreEqual(int.Parse(row[14]), level.boardWidth * level.boardHeight - level.slots.Length, id);
            Assert.AreEqual(int.Parse(row[14]) > 0, HasInteriorHole(level), id);
            Assert.AreEqual(int.Parse(row[15]), level.plants.Length, id);
            Assert.AreEqual(int.Parse(row[37]), level.plants.Count(p => p.needs.Count == 0), id);
            Assert.AreEqual(int.Parse(row[16]), level.plants.Sum(p => p.needs.Count), id);
            Assert.AreEqual(int.Parse(row[17]), level.plants.Max(p => p.needs.Count), id);
            Assert.AreEqual(int.Parse(row[21]), level.targetDifficulty, id);
            Assert.AreEqual(int.Parse(row[32]), level.moveLimit, id);
            Assert.AreEqual(int.Parse(row[33]), level.threeStarMoves, id);
            Assert.AreEqual(int.Parse(row[34]), level.twoStarMoves, id);
            Assert.That(level.threeStarMoves, Is.LessThanOrEqualTo(level.twoStarMoves), id);
            Assert.That(level.twoStarMoves, Is.LessThanOrEqualTo(level.moveLimit), id);
            var dimensionLimit = Math.Min(5,chapter + 3);
            Assert.LessOrEqual(Math.Max(level.boardWidth,level.boardHeight),dimensionLimit,id);
            Assert.That(level.lampCells.Length > 0, Is.EqualTo(level.IsNight), id);
            Assert.That(level.sprayCells.Length > 0, Is.EqualTo(level.environment == EnvironmentType.Spray), id);
            var boardCells = level.slots.Select(slot => slot.gridPosition).ToArray();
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
                Assert.That(plant.needs.Count, Is.InRange(int.Parse(row[37]) > 0 ? 0 : 1, int.Parse(row[17])), id);
                foreach (var need in plant.needs)
                {
                    Assert.That(need.type != PlantNeedType.Near || chapter >= 1, Is.True, id);
                    Assert.That(need.type != PlantNeedType.Light || (chapter >= 3 && level.IsNight), Is.True, id);
                    Assert.That(need.type != PlantNeedType.Avoid || chapter >= 2, Is.True, id);
                    Assert.That(need.type != PlantNeedType.Alone, Is.True, id);
                    Assert.That(need.type != PlantNeedType.Soil || level.environment == EnvironmentType.Rain ||
                        level.environment == EnvironmentType.Spray, Is.True, id);
                }
            }
        }
    }
}
