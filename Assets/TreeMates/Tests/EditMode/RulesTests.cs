using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace TreeMates
{
    public sealed class RulesTests
    {
        private readonly List<ScriptableObject> assets = new List<ScriptableObject>();

        // Release the temporary assets even when an assertion fails.
        [TearDown]
        public void DestroyAssets()
        {
            foreach (var asset in assets)
            {
                Object.DestroyImmediate(asset);
            }

            assets.Clear();
        }

        // Check both wet and dry pots for each soil preference.
        [TestCase(SoilState.Wet, 0, 1)]
        [TestCase(SoilState.Dry, 1, 0)]
        public void SoilNeedMatchesPotMoisture(SoilState soil, int matchingSlot, int otherSlot)
        {
            var level = CreateLevel(EnvironmentType.Rain, new Vector2Int(0, 0), new Vector2Int(1, 0));
            level.rainCovered = new[] { Cell(1, 0) };
            AssertNeedMatchesSlots(level, new PlantNeed { type = PlantNeedType.Soil, soil = soil }, matchingSlot, otherSlot);
        }

        // Check each position preference against one matching and one other pot.
        [TestCase(PositionNeed.Edge, 0, 1)]
        [TestCase(PositionNeed.Center, 1, 0)]
        [TestCase(PositionNeed.Top, 0, 1)]
        [TestCase(PositionNeed.Bottom, 2, 1)]
        public void PositionNeedMatchesPotLocation(PositionNeed position, int matchingSlot, int otherSlot)
        {
            // A plus shape: pot 1 is the only pot inside the frame of the pots (GDD 4).
            var level = CreateLevel(EnvironmentType.Sun, new Vector2Int(1, 0), new Vector2Int(1, 1), new Vector2Int(1, 2),
                new Vector2Int(0, 1), new Vector2Int(2, 1));
            AssertNeedMatchesSlots(level, new PlantNeed { type = PlantNeedType.Position, position = position }, matchingSlot, otherSlot);
        }

        // Check both lit and dark pots for each light preference.
        [TestCase(LightState.Lit, 0, 1)]
        [TestCase(LightState.Dark, 1, 0)]
        public void LightNeedMatchesPotLighting(LightState light, int matchingSlot, int otherSlot)
        {
            var level = CreateLevel(EnvironmentType.Night, new Vector2Int(1, 1), new Vector2Int(2, 2));
            level.lampCells = new[] { Cell(0, 0) };
            AssertNeedMatchesSlots(level, new PlantNeed { type = PlantNeedType.Light, light = light }, matchingSlot, otherSlot);
        }

        // Move the target plant between an orthogonal pot and a diagonal pot.
        [TestCase(PlantNeedType.Near, true)]
        [TestCase(PlantNeedType.Avoid, false)]
        public void RelationshipNeedsUseOrthogonalNeighbours(PlantNeedType type, bool satisfiedWithNeighbour)
        {
            var level = CreateLevel(EnvironmentType.Sun,
                new Vector2Int(1, 1), new Vector2Int(2, 1), new Vector2Int(2, 2));
            level.plants[0].color = PlantColor.Blue;
            level.plants[1].color = PlantColor.Blue;
            level.plants[2].color = PlantColor.Yellow;
            var need = new PlantNeed { type = type, color = PlantColor.Blue };

            Assert.That(NeedEvaluator.EvaluateNeed(need, 0, level, new[] { 0, 1, -1 }), Is.EqualTo(satisfiedWithNeighbour));
            Assert.That(NeedEvaluator.EvaluateNeed(need, 0, level, new[] { 0, -1, 1 }), Is.EqualTo(!satisfiedWithNeighbour));
            Assert.That(NeedEvaluator.EvaluateNeed(need, 0, level, new[] { 0, 2, -1 }),
                Is.EqualTo(type == PlantNeedType.Avoid));
        }

        // The diagonal plant is present in each case and never counts toward Alone.
        [TestCase(-1, -1, true)]
        [TestCase(1, -1, true)]
        [TestCase(-1, 2, true)]
        [TestCase(1, 2, false)]
        public void AloneAllowsAtMostOneOrthogonalNeighbour(int east, int south, bool expected)
        {
            var level = CreateLevel(EnvironmentType.Sun,
                new Vector2Int(1, 1), new Vector2Int(2, 1), new Vector2Int(1, 2), new Vector2Int(2, 2));
            var need = new PlantNeed { type = PlantNeedType.Alone };

            Assert.That(NeedEvaluator.EvaluateNeed(need, 0, level, new[] { 0, east, south, 3 }),
                Is.EqualTo(expected));
        }

        // Compare covered and exposed pots in rain and sun.
        [TestCase(EnvironmentType.Sun, false)]
        [TestCase(EnvironmentType.Rain, true)]
        public void OnlyExposedPotsInRainAreWet(EnvironmentType environment, bool exposedIsWet)
        {
            var level = CreateLevel(environment, new Vector2Int(0, 0), new Vector2Int(2, 2));
            if (environment == EnvironmentType.Rain)
            {
                level.rainCovered = new[] { Cell(0, 0) };
            }

            Assert.That(new BoardConditions(level, 0).IsWet, Is.False);
            Assert.That(new BoardConditions(level, 1).IsWet, Is.EqualTo(exposedIsWet));
        }

        // Check every neighbour of a central sprinkler or lamp and a pot two cells away.
        [TestCase(EnvironmentType.Spray)]
        [TestCase(EnvironmentType.Night)]
        public void CentralSourceReachesAllEightNeighbours(EnvironmentType environment)
        {
            var level = CreateLevel(environment,
                new Vector2Int(1, 1), new Vector2Int(2, 1), new Vector2Int(3, 1),
                new Vector2Int(1, 2), new Vector2Int(3, 2),
                new Vector2Int(1, 3), new Vector2Int(2, 3), new Vector2Int(3, 3),
                new Vector2Int(4, 2));
            var source = new[] { Cell(2, 2) };
            if (environment == EnvironmentType.Spray)
            {
                level.sprayCells = source;
            }
            else
            {
                level.lampCells = source;
            }

            for (var slot = 0; slot < level.slots.Length; slot++)
            {
                var inRange = slot < 8;
                var conditions = new BoardConditions(level, slot);
                Assert.That(conditions.IsWet, Is.EqualTo(inRange && environment == EnvironmentType.Spray),
                    level.slots[slot].gridPosition.ToString());
                Assert.That(conditions.IsLit, Is.EqualTo(inRange && environment == EnvironmentType.Night),
                    level.slots[slot].gridPosition.ToString());
            }
        }

        // Check the three in-bounds neighbours of a corner lamp.
        [Test]
        public void CornerLampLightsItsInBoundsNeighbours()
        {
            var level = CreateLevel(EnvironmentType.Night,
                new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(2, 0));
            level.lampCells = new[] { Cell(0, 0) };

            AssertLitPots(level, true, true, true, false);
        }

        // Check each lamp's exclusive area, their overlap and a pot outside both.
        [Test]
        public void TwoLampsLightTheUnionOfTheirAreas()
        {
            var level = CreateLevel(EnvironmentType.Night,
                new Vector2Int(0, 2), new Vector2Int(2, 2), new Vector2Int(4, 2), new Vector2Int(2, 3));
            level.lampCells = new[] { Cell(1, 1), Cell(3, 1) };

            AssertLitPots(level, true, true, true, false);
        }

        // Check row extrema across columns with gaps and empty border rows.
        [Test]
        public void TopAndBottomUseOccupiedRowsAcrossTheWholeBoard()
        {
            var level = CreateLevel(EnvironmentType.Sun,
                new Vector2Int(2, 2), new Vector2Int(3, 1), new Vector2Int(0, 3), new Vector2Int(0, 1));

            for (var slot = 0; slot < level.slots.Length; slot++)
            {
                var conditions = new BoardConditions(level, slot);
                Assert.That(conditions.IsTop, Is.EqualTo(slot == 1 || slot == 3), $"Top at slot {slot}");
                Assert.That(conditions.IsBottom, Is.EqualTo(slot == 2), $"Bottom at slot {slot}");
            }
        }

        // Check all mood branches, including a potted plant with no needs.
        [TestCase(0, 2, false, PlantMood.Waiting)]
        [TestCase(2, 2, true, PlantMood.Happy)]
        [TestCase(1, 2, true, PlantMood.Sad)]
        [TestCase(0, 2, true, PlantMood.Cry)]
        [TestCase(0, 0, true, PlantMood.Happy)]
        public void MoodReflectsPlacementAndSatisfiedNeeds(int satisfied, int total, bool placed, PlantMood expected)
        {
            Assert.That(PlantMoodEvaluator.Get(satisfied, total, placed), Is.EqualTo(expected));
        }

        // Win at the star thresholds and verify that the award is published once.
        [TestCase(2, false, 3)]
        [TestCase(4, false, 3)]
        [TestCase(5, false, 2)]
        [TestCase(7, false, 2)]
        [TestCase(8, false, 1)]
        [TestCase(2, true, 1)]
        public void WinningAwardsExpectedStarsOnce(int moves, bool useBonus, int expectedStars)
        {
            var level = CreateLevel(EnvironmentType.Sun, new Vector2Int(0, 0), new Vector2Int(0, 1));
            level.threeStarMoves = 4;
            level.twoStarMoves = 7;
            level.plants[0].needs.Add(Position(PositionNeed.Edge));
            var game = new GameManager();
            var awards = new List<StarsAwardedEvent>();
            game.Events.StarsAwarded += awards.Add;
            game.LoadLevel(level);
            if (useBonus)
            {
                Assert.That(game.AddMoves(3), Is.True);
                Assert.That(game.Current.MoveLimit, Is.EqualTo(level.moveLimit + 3));
            }

            // Every placement and return costs a move (GDD 2.4); detour so plant 0 ends in pot 0.
            if (moves == 2)
            {
                Assert.That(game.TryPlace(0, 0), Is.True);
            }
            else
            {
                Assert.That(game.TryPlace(0, 1), Is.True);
                var detour = moves - 2;
                var toggles = detour % 2 == 1 ? detour : detour - 2;
                for (var i = 0; i < toggles; i++)
                {
                    Assert.That(game.TryPlace(0, i % 2 == 0 ? 0 : 1), Is.True);
                }

                if (detour % 2 == 0)
                {
                    Assert.That(game.ReturnToTray(0), Is.True);
                    Assert.That(game.TryPlace(0, 0), Is.True);
                }
            }

            Assert.That(awards, Is.Empty);
            Assert.That(game.TryPlace(1, 1), Is.True);
            Assert.That(game.Current.Status, Is.EqualTo(GameState.Won));
            Assert.That(game.Current.MoodOf(1), Is.EqualTo(PlantMood.Happy));
            Assert.That(game.Current.MovesUsed, Is.EqualTo(moves));
            Assert.That(game.Current.Stars, Is.EqualTo(expectedStars));
            Assert.That(game.AddMoves(3), Is.False);
            Assert.That(game.ReturnToTray(0), Is.False);
            Assert.That(awards, Has.Count.EqualTo(1));
            Assert.That(awards[0].Stars, Is.EqualTo(expectedStars));
            Assert.That(awards[0].LevelId, Is.EqualTo(level.levelId));
        }

        [Test]
        public void BonusResumesLostBoardAndCapsWinningAward()
        {
            var level = CreateLevel(EnvironmentType.Sun, new Vector2Int(0, 0), new Vector2Int(0, 1));
            level.moveLimit = 2;
            level.threeStarMoves = 2;
            level.twoStarMoves = 2;
            var game = new GameManager();
            game.LoadLevel(level);
            game.SetPaused(true);
            Assert.That(game.AddMoves(3), Is.False);
            game.SetPaused(false);

            Assert.That(game.TryPlace(0, 0), Is.True);
            Assert.That(game.TryPlace(0, 1), Is.True);
            var board = game.Current;
            Assert.That(board.Status, Is.EqualTo(GameState.Lost));

            var bonuses = new List<MovesAddedEvent>();
            var states = new List<GameStateEvent>();
            var awards = new List<StarsAwardedEvent>();
            game.Events.MovesAdded += bonuses.Add;
            game.Events.GameStateChanged += states.Add;
            game.Events.StarsAwarded += awards.Add;

            Assert.That(game.AddMoves(3), Is.True);
            Assert.That(game.Current, Is.SameAs(board));
            Assert.That(board.Status, Is.EqualTo(GameState.Playing));
            Assert.That(board.MoveLimit, Is.EqualTo(5));
            Assert.That(board.MovesUsed, Is.EqualTo(2));
            Assert.That(board.PositionOf(0), Is.EqualTo(1));
            Assert.That(bonuses, Has.Count.EqualTo(1));
            Assert.That(bonuses[0].Amount, Is.EqualTo(3));
            Assert.That(states, Has.Count.EqualTo(1));
            Assert.That(states[0].Previous, Is.EqualTo(GameState.Lost));
            Assert.That(states[0].Current, Is.EqualTo(GameState.Playing));
            Assert.That(game.AddMoves(3), Is.False);

            Assert.That(game.TryPlace(1, 0), Is.True);
            Assert.That(board.Status, Is.EqualTo(GameState.Won));
            Assert.That(board.Stars, Is.EqualTo(1));
            Assert.That(awards, Has.Count.EqualTo(1));
            Assert.That(awards[0].Stars, Is.EqualTo(1));
        }

        // Observe zero, partial and full satisfaction counts, including a plant in the tray.
        [Test]
        public void PlantMoodChangedReportsSatisfiedAndTotalNeedsPerPlant()
        {
            var level = CreateLevel(EnvironmentType.Sun, new Vector2Int(1, 0), new Vector2Int(1, 1), new Vector2Int(1, 2),
                new Vector2Int(0, 1), new Vector2Int(2, 1));
            level.boardHeight = 3;
            level.plants[0].needs.Add(Position(PositionNeed.Edge));
            level.plants[0].needs.Add(Position(PositionNeed.Top));
            level.plants[1].needs.Add(Position(PositionNeed.Bottom));
            var game = new GameManager();
            game.LoadLevel(level);
            var events = new List<PlantMoodChangedEvent>();
            game.Events.PlantMoodChanged += events.Add;
            Assert.That(game.Current.MoodOf(0), Is.EqualTo(PlantMood.Waiting));

            Assert.That(game.TryPlace(0, 1), Is.True);
            Assert.That(events, Has.Count.EqualTo(level.plants.Length));
            AssertMoodEvent(events, level.plants[0].plantId, PlantMood.Cry, 0, 2);
            AssertMoodEvent(events, level.plants[1].plantId, PlantMood.Waiting, 0, 1);

            events.Clear();
            Assert.That(game.TryPlace(0, 0), Is.True);
            AssertMoodEvent(events, level.plants[0].plantId, PlantMood.Happy, 2, 2);

            events.Clear();
            Assert.That(game.TryPlace(0, 2), Is.True);
            AssertMoodEvent(events, level.plants[0].plantId, PlantMood.Sad, 1, 2);
        }

        // Require a solver error when both plants need the only top pot.
        [Test]
        public void ValidatorReportsUnsolvableLevel()
        {
            var level = CreateLevel(EnvironmentType.Sun, new Vector2Int(0, 0), new Vector2Int(0, 1));
            level.plants[0].needs.Add(Position(PositionNeed.Top));
            level.plants[1].needs.Add(Position(PositionNeed.Top));

            AssertValidationError(level, "Level has no valid solution.");
        }

        // Reject soil and light needs in each disallowed environment.
        [TestCase(EnvironmentType.Sun, PlantNeedType.Soil, "Soil need is invalid")]
        [TestCase(EnvironmentType.Night, PlantNeedType.Soil, "Soil need is invalid")]
        [TestCase(EnvironmentType.Sun, PlantNeedType.Light, "Light need is invalid")]
        [TestCase(EnvironmentType.Rain, PlantNeedType.Light, "Light need is invalid")]
        [TestCase(EnvironmentType.Spray, PlantNeedType.Light, "Light need is invalid")]
        public void ValidatorRejectsNeedsOutsideTheirEnvironment(EnvironmentType environment, PlantNeedType type, string error)
        {
            var level = CreateLevel(environment, new Vector2Int(0, 0));
            level.plants[0].needs.Add(new PlantNeed { type = type });

            AssertValidationError(level, error);
        }

        // Reject a plant that has a sixth need.
        [Test]
        public void ValidatorRejectsMoreThanFiveNeeds()
        {
            var level = CreateLevel(EnvironmentType.Sun, new Vector2Int(0, 0));
            for (var index = 0; index < 6; index++)
            {
                level.plants[0].needs.Add(Position(PositionNeed.Edge));
            }

            AssertValidationError(level, "Plant needs must contain at most 5 entries");
        }

        // Reject a board with a different number of pots and plants.
        [Test]
        public void ValidatorRejectsMismatchedPotAndPlantCounts()
        {
            var level = CreateLevel(EnvironmentType.Sun, new Vector2Int(0, 0), new Vector2Int(1, 0));
            level.plants = new[] { level.plants[0] };

            AssertValidationError(level, "The number of pots must equal the number of plants.");
        }

        [TestCase(7, 7, true)]
        [TestCase(8, 7, false)]
        [TestCase(7, 8, false)]
        public void ValidatorEnforcesBoardSizeLimit(int width, int height, bool valid)
        {
            var level = CreateLevel(EnvironmentType.Sun, Vector2Int.zero);
            level.boardWidth = width;
            level.boardHeight = height;

            Assert.That(LevelValidator.Validate(level).IsValid, Is.EqualTo(valid));
        }

        [Test]
        public void ValidatorRejectsPotsTouchingOnlyAtCorners()
        {
            var level = CreateLevel(EnvironmentType.Sun, Vector2Int.zero, Vector2Int.one);

            AssertValidationError(level, "Pots must form one group connected by edges.");
        }

        [Test]
        public void ValidatorAcceptsAOnePotLevelWithAnAloneNeed()
        {
            var level = CreateLevel(EnvironmentType.Sun, Vector2Int.zero);
            level.plants[0].needs.Add(new PlantNeed { type = PlantNeedType.Alone });

            Assert.That(LevelValidator.Validate(level).IsValid, Is.True);
        }

        // A full row allows Alone at either end, but never in the middle.
        [TestCase(0, true)]
        [TestCase(1, false)]
        [TestCase(2, true)]
        public void SolverRestrictsAloneToPotsWithAtMostOneNeighbour(int slot, bool expected)
        {
            var level = CreateLevel(EnvironmentType.Sun, Vector2Int.zero, Vector2Int.right,
                new Vector2Int(2, 0));
            level.plants[0].needs.Add(new PlantNeed { type = PlantNeedType.Alone });

            Assert.That(LevelSolver.Solve(level, 1, new[] { slot, -1, -1 }).Solved, Is.EqualTo(expected));
        }

        [Test]
        public void PrototypeLevelKindsFollowTheTenLevelSchedule()
        {
            for (var index = 1; index <= 10; index++)
            {
                var expected = index == 5 || index == 9 ? LevelKind.Bonus : LevelKind.Main;
                Assert.That(LevelKinds.ForIndex(index), Is.EqualTo(expected), $"Level {index}");
            }
        }

        [TestCase(PlantNeedType.Near)]
        [TestCase(PlantNeedType.Avoid)]
        public void OnlyLaterChaptersUsePlacedColoursToGuidePots(PlantNeedType type)
        {
            var level = CreateLevel(EnvironmentType.Sun, Vector2Int.zero, Vector2Int.right,
                Vector2Int.up, Vector2Int.one);
            level.plants[0].color = PlantColor.Yellow;
            level.plants[1].color = PlantColor.Purple;
            level.plants[0].needs.Add(new PlantNeed { type = type, color = PlantColor.Purple });
            var empty = new[] { -1, -1, -1, -1 };
            var placed = new[] { 1, -1, -1, -1 };
            for (var chapter = 1; chapter <= 5; chapter++)
            {
                level.chapterIndex = chapter;
                for (var slot = 0; slot < 4; slot++)
                {
                    Assert.AreEqual(chapter >= 3, NeedEvaluator.FitsPot(level, 0, slot, empty));
                    var match = type == PlantNeedType.Near ? slot == 1 || slot == 2 : slot == 3;
                    Assert.AreEqual(chapter >= 3 && match, NeedEvaluator.FitsPot(level, 0, slot, placed));
                }
            }
            Assert.AreEqual(type == PlantNeedType.Avoid, NeedEvaluator.WouldBeHappyAt(level, empty, 0, 0));
            level.slots[3].isLocked = true;
            Assert.IsFalse(NeedEvaluator.FitsPot(level, 0, 3, empty));
            CollectionAssert.AreEqual(new[] { 1, -1, -1, -1 }, placed);
        }

        [Test]
        public void GuideIgnoresSelfAndChecksSwapsWithMatchingColours()
        {
            var level = CreateLevel(EnvironmentType.Sun, Vector2Int.zero, Vector2Int.right,
                Vector2Int.up, Vector2Int.one);
            level.chapterIndex = 3;
            level.plants[0].color = level.plants[1].color = PlantColor.Yellow;
            level.plants[0].needs.Add(new PlantNeed { type = PlantNeedType.Near, color = PlantColor.Yellow });
            Assert.IsTrue(NeedEvaluator.FitsPot(level, 0, 3, new[] { 0, -1, -1, -1 }));
            var occupied = new[] { 0, 1, -1, -1 };
            Assert.IsTrue(NeedEvaluator.FitsPot(level, 0, 1, occupied));
            Assert.IsFalse(NeedEvaluator.FitsPot(level, 0, 2, occupied));
            level.plants[0].needs[0].type = PlantNeedType.Avoid;
            Assert.IsFalse(NeedEvaluator.FitsPot(level, 0, 1, occupied));
            Assert.IsTrue(NeedEvaluator.FitsPot(level, 0, 2, occupied));
            CollectionAssert.AreEqual(new[] { 0, 1, -1, -1 }, occupied);
        }

        [Test]
        public void GuideIntersectsPotWishesAndEachAvailableColour()
        {
            var level = CreateLevel(EnvironmentType.Rain, Vector2Int.zero, Vector2Int.right,
                Vector2Int.up, Vector2Int.one);
            level.chapterIndex = 5;
            level.rainCovered = new[] { Cell(0, 1) };
            level.plants[1].color = PlantColor.Red;
            level.plants[2].color = PlantColor.Blue;
            var needs = level.plants[0].needs;
            needs.Add(new PlantNeed { type = PlantNeedType.Soil, soil = SoilState.Wet });
            needs.Add(new PlantNeed { type = PlantNeedType.Near, color = PlantColor.Red });
            needs.Add(new PlantNeed { type = PlantNeedType.Avoid, color = PlantColor.Blue });
            var redOnly = new[] { 1, -1, -1, -1 };
            Assert.IsTrue(NeedEvaluator.FitsPot(level, 0, 1, redOnly));
            Assert.IsFalse(NeedEvaluator.FitsPot(level, 0, 2, redOnly));
            Assert.IsFalse(NeedEvaluator.FitsPot(level, 0, 3, redOnly));
            Assert.IsFalse(NeedEvaluator.FitsPot(level, 0, 1, new[] { 1, -1, -1, 2 }));
            Assert.IsTrue(NeedEvaluator.FitsPot(level, 0, 1, new[] { 1, -1, 2, -1 }));
        }

        private LevelDefinition CreateLevel(EnvironmentType environment, params Vector2Int[] positions)
        {
            var level = CreateAsset<LevelDefinition>();
            level.levelId = "rules-test";
            level.environment = environment;
            level.boardWidth = 5;
            level.boardHeight = 5;
            level.moveLimit = 8;
            level.slots = new SlotDefinition[positions.Length];
            level.plants = new PlantDefinition[positions.Length];
            for (var index = 0; index < positions.Length; index++)
            {
                var pot = CreateAsset<SlotDefinition>();
                pot.slotId = $"pot-{index}";
                pot.gridPosition = positions[index];
                level.slots[index] = pot;

                var plant = CreateAsset<PlantDefinition>();
                plant.plantId = $"plant-{index}";
                level.plants[index] = plant;
            }

            return level;
        }

        private T CreateAsset<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            assets.Add(asset);
            return asset;
        }

        private static GridCellReference Cell(int x, int y)
        {
            return new GridCellReference { gridPosition = new Vector2Int(x, y) };
        }

        private static PlantNeed Position(PositionNeed position)
        {
            return new PlantNeed { type = PlantNeedType.Position, position = position };
        }

        private static void AssertNeedMatchesSlots(LevelDefinition level, PlantNeed need, int matchingSlot, int otherSlot)
        {
            Assert.That(NeedEvaluator.EvaluateNeed(need, matchingSlot, level, null), Is.True);
            Assert.That(NeedEvaluator.EvaluateNeed(need, otherSlot, level, null), Is.False);
        }

        private static void AssertLitPots(LevelDefinition level, params bool[] expected)
        {
            for (var slot = 0; slot < expected.Length; slot++)
            {
                Assert.That(new BoardConditions(level, slot).IsLit, Is.EqualTo(expected[slot]),
                    level.slots[slot].gridPosition.ToString());
            }
        }

        private static void AssertMoodEvent(List<PlantMoodChangedEvent> events, string plantId,
            PlantMood mood, int satisfied, int total)
        {
            var matches = events.FindAll(item => item.PlantId == plantId);
            Assert.That(matches, Has.Count.EqualTo(1));
            Assert.That(matches[0].Mood, Is.EqualTo(mood));
            Assert.That(matches[0].SatisfiedCount, Is.EqualTo(satisfied));
            Assert.That(matches[0].NeedCount, Is.EqualTo(total));
        }

        private static void AssertValidationError(LevelDefinition level, string expected)
        {
            var result = LevelValidator.Validate(level);
            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Errors, Has.Some.StartsWith(expected));
        }
    }
}
