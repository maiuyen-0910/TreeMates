using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace TreeMates
{
    public sealed class DemoCoverageTests
    {
        private LevelCatalog catalog;

        [SetUp]
        public void LoadCatalog()
        {
            catalog = Resources.Load<LevelCatalog>("DemoCatalog");
            Assert.IsNotNull(catalog);
            Assert.AreEqual(5, catalog.chapters.Length);
            Assert.AreEqual(5, catalog.levels.Length);
        }

        [TestCase(1, "Tiệm cây", EnvironmentType.Spray, 3, 3, 2)]
        [TestCase(2, "Vườn", EnvironmentType.Rain, 3, 4, 2)]
        [TestCase(3, "Ban công", EnvironmentType.Night, 4, 4, 3)]
        [TestCase(4, "Chợ hoa", EnvironmentType.Sun, 4, 5, 3)]
        [TestCase(5, "Nhà kính", EnvironmentType.Night, 5, 5, 5)]
        public void AuthoredChapterMatchesBriefAndHasAValidSolution(int chapterIndex, string name,
            EnvironmentType environment, int width, int height, int maximumNeeds)
        {
            var chapter = catalog.chapters[chapterIndex - 1];
            var level = catalog.levels[chapterIndex - 1];
            Assert.IsNotNull(chapter);
            Assert.IsNotNull(level);
            Assert.AreEqual($"demo-chapter-{chapterIndex}", chapter.chapterId);
            Assert.AreEqual(chapterIndex, chapter.index);
            Assert.AreEqual(name, chapter.displayName);
            CollectionAssert.AreEqual(new[] { level }, chapter.levels);
            Assert.AreEqual($"Demo_D{chapterIndex}", level.name);
            Assert.AreEqual($"demo-d{chapterIndex}", level.levelId);
            Assert.AreEqual(chapterIndex, level.chapterIndex);
            Assert.AreEqual(1, level.levelIndex);
            Assert.AreEqual(LevelKind.Main, level.kind);
            Assert.AreEqual(environment, level.environment);
            Assert.AreEqual(environment == EnvironmentType.Night, level.IsNight);
            Assert.AreEqual(width, level.boardWidth);
            Assert.AreEqual(height, level.boardHeight);
            // GDD 2.4: one move per plant plus the spare moves.
            Assert.That(level.moveLimit - level.plants.Length, Is.InRange(8, 14));
            Assert.AreEqual(level.plants.Length + 2, level.threeStarMoves);
            Assert.AreEqual(level.plants.Length + 5, level.twoStarMoves);
            Assert.AreEqual(level.slots.Length, level.plants.Length);
            Assert.AreEqual(level.slots.Length, level.referenceSolution.Length);
            Assert.That(level.plants.Select(plant => plant.color).Distinct().Count(), Is.GreaterThanOrEqualTo(3));
            var mostNeeds = level.plants.Max(plant => plant.needs.Count);
            Assert.That(mostNeeds, Is.InRange(chapterIndex == 5 ? 4 : 1, maximumNeeds));
            var result = LevelValidator.Validate(level);
            Assert.IsTrue(result.IsValid, string.Join("\n", result.Errors));
            Assert.IsTrue(LevelSolver.Solve(level, 1).Solved);
        }

        [Test]
        public void DemoCoversAllEnvironmentNeedAndColorVariants()
        {
            CollectionAssert.AreEquivalent(Enum.GetValues(typeof(EnvironmentType)),
                catalog.levels.Select(level => level.environment).Distinct().ToArray());
            var plants = catalog.levels.SelectMany(level => level.plants).ToArray();
            CollectionAssert.AreEquivalent(Enum.GetValues(typeof(PlantColor)),
                plants.Select(plant => plant.color).Distinct().ToArray());
            var needs = plants.SelectMany(plant => plant.needs).ToArray();
            CollectionAssert.AreEquivalent(Enum.GetValues(typeof(PlantNeedType)),
                needs.Select(need => need.type).Distinct().ToArray());
            CollectionAssert.AreEquivalent(Enum.GetValues(typeof(PositionNeed)),
                needs.Where(need => need.type == PlantNeedType.Position).Select(need => need.position).Distinct().ToArray());
            CollectionAssert.AreEquivalent(Enum.GetValues(typeof(SoilState)),
                needs.Where(need => need.type == PlantNeedType.Soil).Select(need => need.soil).Distinct().ToArray());
            CollectionAssert.AreEquivalent(Enum.GetValues(typeof(LightState)),
                needs.Where(need => need.type == PlantNeedType.Light).Select(need => need.light).Distinct().ToArray());

            var spray = catalog.levels[0];
            var rain = catalog.levels[1];
            var balcony = catalog.levels[2];
            var market = catalog.levels[3];
            Assert.AreEqual(1, spray.sprayCells.Length);
            Assert.That(rain.rainCovered.Length, Is.InRange(2, 3));
            Assert.AreEqual(2, balcony.lampCells.Length);
            Assert.Less(balcony.slots.Length + balcony.lampCells.Length, balcony.boardWidth * balcony.boardHeight);
            Assert.IsNotEmpty(catalog.levels[4].lampCells);
            CollectionAssert.IsSubsetOf(new[] { PositionNeed.Edge, PositionNeed.Center }, Positions(spray));
            CollectionAssert.IsSubsetOf(new[] { PositionNeed.Top, PositionNeed.Bottom }, Positions(market));
            CollectionAssert.AreEquivalent(Enum.GetValues(typeof(SoilState)),
                spray.plants.SelectMany(plant => plant.needs).Where(need => need.type == PlantNeedType.Soil)
                    .Select(need => need.soil).Distinct().ToArray());
            CollectionAssert.AreEquivalent(Enum.GetValues(typeof(LightState)),
                balcony.plants.SelectMany(plant => plant.needs).Where(need => need.type == PlantNeedType.Light)
                    .Select(need => need.light).Distinct().ToArray());
            CollectionAssert.IsSubsetOf(new[] { PlantNeedType.Soil, PlantNeedType.Near, PlantNeedType.Position }, Types(rain));
            CollectionAssert.IsSubsetOf(new[] { PlantNeedType.Light, PlantNeedType.Avoid }, Types(balcony));
            CollectionAssert.IsSubsetOf(new[] { PlantNeedType.Avoid, PlantNeedType.Near, PlantNeedType.Alone }, Types(market));
        }

        private static PositionNeed[] Positions(LevelDefinition level) =>
            level.plants.SelectMany(plant => plant.needs).Where(need => need.type == PlantNeedType.Position)
                .Select(need => need.position).ToArray();

        private static PlantNeedType[] Types(LevelDefinition level) =>
            level.plants.SelectMany(plant => plant.needs).Select(need => need.type).ToArray();
    }
}
