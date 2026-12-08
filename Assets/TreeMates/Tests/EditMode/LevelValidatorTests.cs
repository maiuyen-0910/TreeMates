using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
namespace TreeMates
{
    public sealed class LevelValidatorTests
    {
        private readonly List<ScriptableObject> owned=new List<ScriptableObject>();
        private T Make<T>() where T:ScriptableObject { var value=ScriptableObject.CreateInstance<T>(); owned.Add(value); return value; }
        private LevelDefinition Level()
        {
            var l=Make<LevelDefinition>(); l.levelId="test"; l.boardWidth=1; l.boardHeight=2; l.moveLimit=2;
            l.plants=new[]{Make<PlantDefinition>(),Make<PlantDefinition>()};
            l.slots=new[]{Make<SlotDefinition>(),Make<SlotDefinition>()};
            for(int i=0;i<2;i++)
            {
                l.plants[i].plantId="p"+i;
                l.plants[i].needs.Add(new PlantNeed { type = PlantNeedType.Position, position = i == 0 ? PositionNeed.Top : PositionNeed.Bottom });
                l.slots[i].slotId="s"+i; l.slots[i].gridPosition=new Vector2Int(0,i);
            }
            return l;
        }
        [TearDown] public void Cleanup() { foreach(var value in owned) Object.DestroyImmediate(value); owned.Clear(); }
        [Test] public void ValidLevelHasComputedSolutionAndExactMinimum() { var r=LevelValidator.Validate(Level()); Assert.IsTrue(r.IsValid); Assert.AreEqual(2,r.MinimumMoves); Assert.AreEqual(2,r.Solution.Length); }
        [Test] public void MoveLimitBelowPlantCountRejected() { var l=Level(); l.moveLimit=1; var r=LevelValidator.Validate(l); Assert.IsFalse(r.IsValid); Assert.AreEqual(-1,r.MinimumMoves); }
        [Test] public void DuplicatePositionsRejected() { var l=Level(); l.slots[1].gridPosition=l.slots[0].gridPosition; Assert.IsFalse(LevelValidator.Validate(l).IsValid); }
        [Test] public void DuplicatePlantIdsRejected() { var l=Level(); l.plants[1].plantId=l.plants[0].plantId; Assert.IsFalse(LevelValidator.Validate(l).IsValid); }
        [Test] public void ZeroMoveLimitRejected() { var l=Level(); l.moveLimit=0; var r=LevelValidator.Validate(l); Assert.AreEqual(-1,r.MinimumMoves); Assert.IsFalse(r.IsValid); }
        [Test] public void PositionShortageHasNoSolution() { var l=Level(); l.plants[1].needs[0].position=PositionNeed.Top; var r=LevelValidator.Validate(l); Assert.IsFalse(r.IsValid); Assert.IsEmpty(r.Solution); Assert.AreEqual(-1,r.MinimumMoves); }
        [Test] public void LockedSlotCannotSatisfyPlant() { var l=Level(); l.slots[1].isLocked=true; Assert.IsFalse(LevelValidator.Validate(l).IsValid); }
        [Test] public void WrongReferenceRejected() { var l=Level(); l.referenceSolution=new[]{new ReferencePlacement("p0","s1"),new ReferencePlacement("p1","s0")}; Assert.IsFalse(LevelValidator.Validate(l).IsValid); }
        [Test] public void ReferenceUsesStableIdsWhenListsAreReordered() { var l=Level(); l.referenceSolution=LevelValidator.Validate(l).Solution; System.Array.Reverse(l.slots); System.Array.Reverse(l.plants); Assert.IsTrue(LevelValidator.Validate(l).IsValid); }
        [Test] public void NullAssetsAndOutOfBoardSlotsRejected() { var l=Level(); l.plants[0]=null; l.slots[0].gridPosition=new Vector2Int(9,9); Assert.IsFalse(LevelValidator.Validate(l).IsValid); }
        [Test] public void CatalogContainsTenDistinctValidLevels()
        {
            var c=AssetDatabase.LoadAssetAtPath<LevelCatalog>("Assets/TreeMates/ScriptableObjects/Levels/LevelCatalog.asset");
            Assert.IsNotNull(c); Assert.AreEqual(10,c.levels.Length); var ids=new HashSet<string>();
            for (var i = 0; i < c.levels.Length; i++)
            {
                var level = c.levels[i];
                Assert.IsTrue(ids.Add(level.levelId));
                var validation = LevelValidator.Validate(level);
                Assert.IsTrue(validation.IsValid, string.Join("\n", validation.Errors));
                Assert.AreEqual(level.slots.Length, level.plants.Length);
                Assert.AreEqual(level.plants.Length, level.referenceSolution.Length);
                Assert.AreEqual(i + 1, level.levelIndex);
                Assert.AreEqual(LevelKinds.ForIndex(i + 1), level.kind);
            }
        }
        [Test]
        public void LockedDropAndPausedDropDoNotConsumeMoves()
        {
            var level = Level();
            var game = new GameManager();
            game.LoadLevel(level);
            level.slots[0].isLocked = true;
            Assert.IsFalse(game.TryPlace(0, 0));
            game.SetPaused(true);
            Assert.AreEqual(GameState.Paused, game.Current.Status);
            Assert.IsFalse(game.TryPlace(1, 1));
            Assert.AreEqual(0, game.Current.MovesUsed);
            game.SetPaused(false);
            Assert.IsTrue(game.TryPlace(1, 1));
        }

        [Test]
        public void SolverFindsTwelvePotSolutionWithinOneSecond()
        {
            var level = Make<LevelDefinition>();
            level.boardWidth = 5;
            level.boardHeight = 3;
            level.environment = EnvironmentType.Night;
            level.lampCells = new[] { new GridCellReference { gridPosition = new Vector2Int(4, 0) } };
            level.plants = new PlantDefinition[12];
            level.slots = new SlotDefinition[12];
            for (var i = 0; i < 12; i++)
            {
                var slot = Make<SlotDefinition>();
                slot.slotId = "s" + i;
                slot.gridPosition = new Vector2Int(i % 4, i / 4);
                level.slots[i] = slot;
                var plant = Make<PlantDefinition>();
                plant.plantId = "p" + i;
                plant.color = (PlantColor)(i % 5);
                plant.needs.Add(new PlantNeed
                {
                    type = PlantNeedType.Light,
                    light = i == 3 || i == 7 ? LightState.Lit : LightState.Dark
                });
                plant.needs.Add(new PlantNeed { type = PlantNeedType.Near, color = (PlantColor)((i ^ 1) % 5) });
                plant.needs.Add(new PlantNeed { type = PlantNeedType.Avoid, color = plant.color });
                level.plants[i] = plant;
            }

            System.Array.Reverse(level.slots);
            var timer = System.Diagnostics.Stopwatch.StartNew();
            var result = LevelSolver.Solve(level);
            timer.Stop();
            Assert.IsTrue(result.Solved);
            Assert.AreEqual(12, result.Solution.Length);
            Assert.Less(timer.Elapsed.TotalSeconds, 1.0);
        }
    }
}
