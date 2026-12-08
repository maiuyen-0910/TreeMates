using NUnit.Framework;
using UnityEngine;

namespace TreeMates
{
    public sealed class BoardStateTests
    {
        private LevelDefinition definition;

        private BoardState Board(int limit = 3)
        {
            definition = ScriptableObject.CreateInstance<LevelDefinition>();
            definition.levelId = "board";
            definition.boardWidth = 1;
            definition.boardHeight = 2;
            definition.moveLimit = limit;
            definition.plants = new PlantDefinition[2];
            definition.slots = new SlotDefinition[2];
            for (var i = 0; i < 2; i++)
            {
                var plant = ScriptableObject.CreateInstance<PlantDefinition>();
                plant.plantId = "p" + i;
                plant.needs.Add(new PlantNeed
                {
                    type = PlantNeedType.Position,
                    position = i == 0 ? PositionNeed.Top : PositionNeed.Bottom
                });
                definition.plants[i] = plant;
                var slot = ScriptableObject.CreateInstance<SlotDefinition>();
                slot.slotId = "s" + i;
                slot.gridPosition = new Vector2Int(0, i);
                definition.slots[i] = slot;
            }

            return new BoardState(definition);
        }

        [TearDown]
        public void Cleanup()
        {
            foreach (var plant in definition.plants)
            {
                Object.DestroyImmediate(plant);
            }

            foreach (var slot in definition.slots)
            {
                Object.DestroyImmediate(slot);
            }

            Object.DestroyImmediate(definition);
        }

        [Test]
        public void InvalidAndSameSlotDropsDoNotConsumeMoves()
        {
            var board = Board();
            Assert.IsFalse(board.TryPlace(0, -1));
            Assert.IsTrue(board.TryPlace(0, 0));
            Assert.IsFalse(board.TryPlace(0, 0));
            Assert.AreEqual(1, board.MovesUsed);
            Assert.IsTrue(board.TryPlace(1, 0));
            Assert.AreEqual(2, board.MovesUsed);
            Assert.AreEqual(-1, board.PositionOf(0));
            Assert.AreEqual(0, board.PositionOf(1));
        }

        [Test]
        public void CompletionOnLastMoveWins()
        {
            var board = Board(3);
            Assert.IsTrue(board.TryPlace(0, 1));
            Assert.IsTrue(board.TryPlace(1, 0));
            Assert.IsTrue(board.TryPlace(0, 0));
            Assert.IsTrue(board.IsComplete);
            Assert.IsFalse(board.IsFailed);
        }

        [Test]
        public void EveryPlacementCostsAMoveAndOccupiedSlotSwaps()
        {
            var board = Board();
            Assert.IsTrue(board.TryPlace(0, 1));
            Assert.IsTrue(board.TryPlace(1, 0));
            Assert.AreEqual(2, board.MovesUsed);
            Assert.IsTrue(board.TryPlace(1, 1));
            Assert.AreEqual(3, board.MovesUsed);
            Assert.AreEqual(0, board.PositionOf(0));
            Assert.AreEqual(1, board.PositionOf(1));
        }

        [Test]
        public void ExhaustionLocksBoardAndResetRestoresWaitingAreaWithoutRefund()
        {
            var board = Board(2);
            Assert.IsTrue(board.TryPlace(0, 0));
            Assert.IsTrue(board.TryPlace(0, 1));
            Assert.IsTrue(board.IsFailed);
            Assert.IsFalse(board.TryPlace(1, 0));
            board.Reset();
            Assert.AreEqual(2, board.MovesUsed);
            Assert.AreEqual(-1, board.PositionOf(0));
            Assert.IsTrue(board.IsFailed);
        }

        [Test]
        public void ZeroInitialMoveBudgetIsRejected()
        {
            Assert.Throws<System.ArgumentException>(() => Board(0));
        }
    }
}
