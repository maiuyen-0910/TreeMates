using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
namespace TreeMates
{
    public sealed class GameplayLogicTests
    {
        private readonly List<ScriptableObject> owned=new List<ScriptableObject>();
        private T Asset<T>() where T:ScriptableObject { var value=ScriptableObject.CreateInstance<T>(); owned.Add(value); return value; }
        [TearDown] public void Cleanup() { foreach(var value in owned) UnityEngine.Object.DestroyImmediate(value); owned.Clear(); }
        private GameManager Game(int limit = 3)
        {
            var game = new GameManager();
            game.LoadLevel(Definition(limit));
            return game;
        }

        private LevelDefinition Definition(int limit = 2, int count = 2)
        {
            var level = Asset<LevelDefinition>();
            level.levelId = "authored";
            level.boardWidth = count;
            level.boardHeight = 1;
            level.moveLimit = limit;
            level.environment = EnvironmentType.Rain;
            level.plants = new PlantDefinition[count];
            level.slots = new SlotDefinition[count];
            var covered = new List<GridCellReference>();
            for (var i = 0; i < count; i++)
            {
                var position = new Vector2Int(i, 0);
                var plant = Asset<PlantDefinition>();
                plant.plantId = "p" + i;
                plant.needs.Add(new PlantNeed { type = PlantNeedType.Soil, soil = i % 2 == 0 ? SoilState.Dry : SoilState.Wet });
                level.plants[i] = plant;
                var slot = Asset<SlotDefinition>();
                slot.slotId = "s" + i;
                slot.gridPosition = position;
                level.slots[i] = slot;
                if (i % 2 == 0)
                {
                    covered.Add(new GridCellReference { gridPosition = position });
                }
            }

            level.rainCovered = covered.ToArray();
            return level;
        }
        private static List<string> Trace(GameManager game)
        {
            var trace=new List<string>(); var e=game.Events;
            e.LevelLoaded+=v=>trace.Add("Loaded"); e.PlantPickedUp+=v=>trace.Add("Picked");
            e.PlacementAttempted+=v=>trace.Add("Attempted"); e.PlacementCommitted+=v=>trace.Add("Committed"); e.PlacementRejected+=v=>trace.Add("Rejected");
            e.MoveCountChanged+=v=>trace.Add("Moves"); e.ConditionStateChanged+=v=>trace.Add("Conditions");
            e.GameStateChanged+=v=>trace.Add("State"); e.LevelCompleted+=v=>trace.Add("Completed"); e.LevelFailed+=v=>trace.Add("Failed"); e.LevelRestarted+=v=>trace.Add("Restarted");
            return trace;
        }
        [Test] public void LoadStartsEveryPlantInWaitingAndPublishesInitialState()
        {
            var game=new GameManager(); var trace=Trace(game); game.LoadLevel(Definition());
            CollectionAssert.AreEqual(new[]{"Loaded","Moves","Conditions","State"},trace);
            Assert.AreEqual(GameState.Playing,game.Current.Status); Assert.AreEqual(0,game.Current.MovesUsed); Assert.AreEqual(1,game.Current.ConditionEvaluationCount);
            for(int i=0;i<game.Current.PlantCount;i++) { Assert.AreEqual(-1,game.Current.PositionOf(i)); Assert.IsFalse(game.Current.ConditionOf(i)); }
            for(int i=0;i<game.Current.SlotCount;i++) Assert.AreEqual(-1,game.Current.OccupantOf(i));
        }
        [Test]
        public void TrayPlacementAndMovingToAnEmptyPotEachCostOneMove()
        {
            var game = Game();
            var trace = Trace(game);
            PlacementEvent commit = null;
            game.Events.PlacementCommitted += value => commit = value;
            Assert.IsTrue(game.TryPlace(0, 0));
            CollectionAssert.AreEqual(new[] { "Attempted", "Committed", "Moves", "Conditions" }, trace);
            Assert.AreEqual(-1, commit.SourceSlot);
            Assert.AreEqual(1, game.Current.MovesUsed);
            Assert.IsTrue(game.Current.ConditionOf(0));
            Assert.IsTrue(game.TryPlace(0, 1));
            Assert.AreEqual(0, commit.SourceSlot);
            Assert.AreEqual(1, commit.TargetSlot);
            Assert.AreEqual(2, game.Current.MovesUsed);
            Assert.AreEqual(-1, game.Current.OccupantOf(0));
            Assert.IsFalse(game.Current.ConditionOf(0));
            Assert.AreEqual(3, game.Current.ConditionEvaluationCount);
        }
        [Test] public void RejectionPublishesReasonWithoutMutationOrConditionEvaluation()
        {
            var game=Game(); var trace=Trace(game); PlacementEvent rejection=null; game.Events.PlacementRejected+=v=>rejection=v;
            Assert.IsFalse(game.TryPlace(0,-1)); CollectionAssert.AreEqual(new[]{"Attempted","Rejected"},trace);
            Assert.AreEqual(PlacementRejection.InvalidSlot,rejection.Reason); Assert.AreEqual(0,game.Current.MovesUsed); Assert.AreEqual(1,game.Current.ConditionEvaluationCount);
            Assert.IsFalse(game.TryPlace(0,-1)); Assert.AreEqual(PlacementRejection.InvalidSlot,rejection.Reason);
            Assert.IsFalse(game.TryPlace(-1,0)); Assert.AreEqual(PlacementRejection.InvalidPlant,rejection.Reason);
            Assert.IsTrue(game.TryPlace(0,0)); Assert.IsFalse(game.TryPlace(0,0)); Assert.AreEqual(PlacementRejection.Unchanged,rejection.Reason); Assert.AreEqual(1,game.Current.MovesUsed);
        }
        [Test]
        public void TrayPlantDisplacesOccupantForOneMove()
        {
            var game = Game();
            PlacementEvent swap = null;
            game.Events.PlacementCommitted += value => swap = value;
            Assert.IsTrue(game.TryPlace(0, 0));
            Assert.IsTrue(game.TryPlace(1, 0));
            Assert.AreEqual(0, swap.DisplacedPlantIndex);
            Assert.AreEqual("p0", swap.DisplacedPlantId);
            Assert.AreEqual(-1, game.Current.PositionOf(0));
            Assert.AreEqual(0, game.Current.PositionOf(1));
            Assert.AreEqual(2, game.Current.MovesUsed);
        }

        [Test]
        public void ReturningPottedPlantCostsOneMoveAndReturningTrayPlantIsRejected()
        {
            var game = Game();
            Assert.IsFalse(game.ReturnToTray(0));
            Assert.AreEqual(0, game.Current.MovesUsed);
            Assert.IsTrue(game.TryPlace(0, 0));
            Assert.IsTrue(game.ReturnToTray(0));
            Assert.AreEqual(-1, game.Current.PositionOf(0));
            Assert.AreEqual(-1, game.Current.OccupantOf(0));
            Assert.AreEqual(PlantMood.Waiting, game.Current.MoodOf(0));
            Assert.IsFalse(game.ReturnToTray(0));
            Assert.AreEqual(2, game.Current.MovesUsed);
        }
        [TestCase(0)]
        [TestCase(1)]
        public void WrongPlacementCostsAMoveAndExhaustionLoses(int plant)
        {
            var game = Game(2);
            Assert.IsTrue(game.TryPlace(plant, 1 - plant));
            Assert.AreEqual(1, game.Current.MovesUsed);
            Assert.IsFalse(game.Current.ConditionOf(plant));
            Assert.AreEqual(GameState.Playing, game.Current.Status);
            Assert.IsTrue(game.ReturnToTray(plant));
            Assert.AreEqual(2, game.Current.MovesUsed);
            Assert.AreEqual(GameState.Lost, game.Current.Status);
            Assert.IsFalse(game.TryPlace(plant, plant));
        }
        [Test] public void CorrectingAMismatchCostsAnotherMoveAndCanStillWin()
        {
            var game=Game(4); Assert.IsTrue(game.TryPlace(1,0)); Assert.IsFalse(game.Current.ConditionOf(1));
            Assert.IsTrue(game.TryPlace(1,1)); Assert.IsTrue(game.Current.ConditionOf(1)); Assert.AreEqual(2,game.Current.MovesUsed);
            Assert.IsTrue(game.TryPlace(0,0)); Assert.AreEqual(GameState.Won,game.Current.Status); Assert.AreEqual(3,game.Current.MovesUsed);
        }
        [Test]
        public void HintCommitsOnePlantIntoItsOccupiedSolutionPotForFree()
        {
            var game = Game();
            Assert.IsTrue(game.TryPlace(1, 0));
            HintEvent hint = null;
            var hints = 0;
            game.Events.HintProvided += value =>
            {
                hint = value;
                hints++;
                Assert.AreEqual(value.Placement.TargetSlot, game.Current.PositionOf(value.Placement.PlantIndex));
            };
            Assert.IsTrue(game.RequestHint());
            Assert.AreEqual(1, hints);
            Assert.AreEqual("p0", hint.PlantId);
            Assert.AreEqual("s0", hint.SlotId);
            Assert.AreEqual(-1, game.Current.PositionOf(1));
            Assert.AreEqual(1, game.Current.MovesUsed);
            Assert.IsTrue(game.RequestHint());
            Assert.AreEqual(GameState.Won, game.Current.Status);
            Assert.AreEqual(1, game.Current.MovesUsed);
            Assert.IsFalse(game.RequestHint());
        }

        [Test]
        public void HintPreservesSatisfiedPlantWhenAnotherSolutionAllowsIt()
        {
            var game = new GameManager();
            game.LoadLevel(Definition(8, 4));
            Assert.IsTrue(game.TryPlace(0, 2));
            Assert.IsTrue(game.RequestHint());
            Assert.AreEqual(2, game.Current.PositionOf(0));
            Assert.AreEqual(1, game.Current.MovesUsed);
        }

        [Test]
        public void HintFallsBackWhenSatisfiedPlantBlocksEverySolution()
        {
            var level = Definition();
            level.plants[0].needs.Clear();
            var game = new GameManager();
            game.LoadLevel(level);
            Assert.IsTrue(game.TryPlace(0, 1));
            Assert.IsTrue(game.Current.ConditionOf(0));
            Assert.IsTrue(game.RequestHint());
            Assert.AreEqual(0, game.Current.PositionOf(0));
            Assert.AreEqual(1, game.Current.MovesUsed);
        }
        [Test]
        public void HintKeepsTheLargestCompatibleSubsetOfPlacedPlants()
        {
            var level = Definition(10, 5);
            foreach (var plant in level.plants)
            {
                plant.needs.Clear();
            }

            level.plants[4].needs.Add(new PlantNeed { type = PlantNeedType.Soil, soil = SoilState.Dry });
            level.rainCovered = new[] { level.rainCovered[0] };
            var game = new GameManager();
            game.LoadLevel(level);
            Assert.IsTrue(game.TryPlace(0, 0));
            Assert.IsTrue(game.TryPlace(1, 3));
            Assert.IsTrue(game.TryPlace(2, 4));

            HintEvent hint = null;
            game.Events.HintProvided += value => hint = value;
            Assert.IsTrue(game.RequestHint());
            Assert.AreEqual("p0", hint.PlantId);
            Assert.That(game.Current.PositionOf(0), Is.InRange(1, 2));
            Assert.AreEqual(3, game.Current.PositionOf(1));
            Assert.AreEqual(4, game.Current.PositionOf(2));
            Assert.AreEqual(3, game.Current.MovesUsed);
        }

        [Test]
        public void PlantCheersOnceEachTimeItBecomesHappy()
        {
            var level = Definition(5, 3);
            level.plants[0].needs.Clear();
            level.plants[0].needs.Add(new PlantNeed { type = PlantNeedType.Near, color = PlantColor.Yellow });
            level.plants[1].color = PlantColor.Yellow;
            level.plants[1].needs.Clear();
            var game = new GameManager();
            var cheered = new List<PlantMoodChangedEvent>();
            game.Events.PlantCheered += value =>
            {
                if (value.PlantId == level.plants[0].plantId)
                {
                    cheered.Add(value);
                }
            };
            game.LoadLevel(level);

            Assert.IsTrue(game.TryPlace(0, 0));
            Assert.IsEmpty(cheered);
            Assert.IsTrue(game.TryPlace(1, 1));
            Assert.That(cheered, Has.Count.EqualTo(1));
            Assert.AreEqual(PlantMood.Happy, cheered[0].Mood);
            // Leave the last plant in the tray so the level cannot be won mid-test.
            Assert.IsTrue(game.TryPlace(1, 2));
            Assert.AreEqual(PlantMood.Cry, game.Current.MoodOf(0));
            Assert.That(cheered, Has.Count.EqualTo(1));
            Assert.IsTrue(game.TryPlace(1, 1));
            Assert.That(cheered, Has.Count.EqualTo(2));
            game.Restart();
            Assert.That(cheered, Has.Count.EqualTo(2));
        }

        [Test]
        public void SwappingAFullWrongArrangementCanCompleteTheGarden()
        {
            var game = Game(3);
            Assert.IsTrue(game.TryPlace(0, 1));
            Assert.IsTrue(game.TryPlace(1, 0));
            Assert.IsTrue(game.TryPlace(0, 0));
            Assert.AreEqual(0, game.Current.PositionOf(0));
            Assert.AreEqual(1, game.Current.PositionOf(1));
            Assert.AreEqual(GameState.Won, game.Current.Status);
            Assert.AreEqual(3, game.Current.MovesUsed);
        }
        [Test] public void AllFourPlantArrangementsCanBeCorrectedWithinTheLevelMoveBudget()
        {
            var definition = Definition(11, 4);
            var solution = new[] { 0, 1, 2, 3 };
            for(int a=0;a<4;a++) for(int b=0;b<4;b++) for(int c=0;c<4;c++) for(int d=0;d<4;d++)
            {
                if(a==b || a==c || a==d || b==c || b==d || c==d) continue;
                var game = new GameManager();
                game.LoadLevel(definition);
                int[] layout={a,b,c,d};
                for(int plant=0;plant<4;plant++) Assert.IsTrue(game.TryPlace(plant,layout[plant]));
                for(int plant=0;plant<4 && game.Current.Status==GameState.Playing;plant++)
                    if(game.Current.PositionOf(plant)!=solution[plant]) Assert.IsTrue(game.TryPlace(plant,solution[plant]));
                Assert.AreEqual(GameState.Won,game.Current.Status,"Could not solve permutation "+string.Join(",",layout));
                Assert.LessOrEqual(game.Current.MovesUsed,11);
            }
        }
        [Test]
        public void WinningOnFinalMoveTakesPriorityAndTerminalEventsFireOnce()
        {
            var game = Game(3);
            game.TryPlace(0, 1);
            game.TryPlace(1, 0);
            var trace = Trace(game);
            var completed = 0;
            var failed = 0;
            game.Events.LevelCompleted += value => completed++;
            game.Events.LevelFailed += value => failed++;
            Assert.IsTrue(game.TryPlace(0, 0));
            CollectionAssert.AreEqual(new[] { "Attempted", "Committed", "Moves", "Conditions", "State", "Completed" }, trace);
            Assert.AreEqual(GameState.Won, game.Current.Status);
            Assert.AreEqual(3, game.Current.MovesUsed);
            Assert.IsFalse(game.ReturnToTray(0));
            Assert.IsFalse(game.PickUp(0));
            Assert.AreEqual(1, completed);
            Assert.AreEqual(0, failed);
        }
        [Test] public void ExhaustedMovesWithoutCompletionLoseExactlyOnce()
        {
            var game=Game(2); game.TryPlace(0,0); var trace=Trace(game); int failed=0; game.Events.LevelFailed+=v=>failed++;
            Assert.IsTrue(game.ReturnToTray(0)); CollectionAssert.AreEqual(new[]{"Attempted","Committed","Moves","Conditions","State","Failed"},trace);
            Assert.AreEqual(GameState.Lost,game.Current.Status); Assert.IsFalse(game.TryPlace(1,1)); Assert.AreEqual(2,game.Current.MovesUsed); Assert.AreEqual(1,failed);
        }
        [Test]
        public void ResetReturnsAllPlantsToTrayWithoutRefundingMoves()
        {
            var game = Game();
            game.TryPlace(0, 0);
            game.TryPlace(0, 1);
            var trace = Trace(game);
            game.Restart();
            CollectionAssert.AreEqual(new[] { "Moves", "Conditions", "Restarted" }, trace);
            Assert.AreEqual(GameState.Playing, game.Current.Status);
            Assert.AreEqual(2, game.Current.MovesUsed);
            Assert.AreEqual(-1, game.Current.PositionOf(0));
            Assert.AreEqual(-1, game.Current.OccupantOf(1));
            Assert.IsFalse(game.Current.ConditionOf(0));
        }
        [Test] public void PauseBlocksCommandsAndResumeNotifiesOnlyActualStateChanges()
        {
            var game=Game(); var trace=Trace(game); game.SetPaused(true); game.SetPaused(true);
            CollectionAssert.AreEqual(new[]{"State"},trace); Assert.IsFalse(game.PickUp(0)); Assert.IsFalse(game.TryPlace(0,0)); Assert.AreEqual(0,game.Current.MovesUsed);
            game.SetPaused(false); Assert.AreEqual(GameState.Playing,game.Current.Status); Assert.IsTrue(game.PickUp(0)); Assert.IsTrue(game.TryPlace(0,0));
        }
        [Test]
        public void RuntimeDoesNotMutateAuthoredLevelWhenSpendingMoves()
        {
            var definition = Definition();
            var game = new GameManager();
            game.LoadLevel(definition);
            Assert.IsTrue(game.TryPlace(0, 0));
            Assert.IsTrue(game.TryPlace(0, 1));
            Assert.AreEqual(2, definition.moveLimit);
            Assert.AreEqual(SoilState.Dry, definition.plants[0].needs[0].soil);
            Assert.AreEqual(new Vector2Int(0, 0), definition.slots[0].gridPosition);
        }
        [Test] public void EventRequestedRestartWaitsUntilPlacementNotificationsFinish()
        {
            var game=Game(); var trace=Trace(game); bool nestedSucceeded=true;
            game.Events.PlacementCommitted+=v=> { nestedSucceeded=game.TryPlace(1,1); game.Restart(); };
            Assert.IsTrue(game.TryPlace(0,0)); Assert.IsFalse(nestedSucceeded);
            CollectionAssert.AreEqual(new[]{"Attempted","Committed","Moves","Conditions","Moves","Conditions","Restarted"},trace);
            Assert.AreEqual(1,game.Current.MovesUsed); Assert.AreEqual(-1,game.Current.PositionOf(0));
        }
        [Test] public void ConditionEventSnapshotsRemainStableAfterRestart()
        {
            var game=Game(); ConditionStateEvent first=null; game.Events.ConditionStateChanged+=v=> { if(first==null) first=v; };
            game.TryPlace(0,0); game.Restart(); Assert.IsTrue(first.Conditions[0].IsSatisfied); Assert.IsFalse(game.Current.ConditionOf(0));
        }
        [Test] public void InvalidLevelLoadPreservesExistingSession()
        {
            var game=Game(); var original=game.Current; var definition=Definition(); definition.slots[1].gridPosition=definition.slots[0].gridPosition;
            Assert.Throws<ArgumentException>(()=>game.LoadLevel(definition)); Assert.AreSame(original,game.Current); Assert.IsTrue(game.TryPlace(0,0));
        }
        [Test] public void LogicAssemblyHasNoUiOrSceneAssemblyDependency()
        {
            foreach(var reference in typeof(GameManager).Assembly.GetReferencedAssemblies())
                Assert.IsFalse(reference.Name=="TreeMates.Runtime" || reference.Name=="Unity.TextMeshPro" || reference.Name=="Unity.ugui",reference.Name);
        }
    }
}
