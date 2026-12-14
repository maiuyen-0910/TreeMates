using System;
using UnityEngine;

namespace TreeMates
{
    public sealed class LevelRuntime
    {
        private readonly string[] plantIds;
        private readonly string[] slotIds;
        private readonly int[] positions;
        private readonly int[] occupants;
        private bool[] conditions;
        private PlantMood[] moods;

        public LevelDefinition Definition { get; }
        public string LevelId { get; }
        public MoveCounter Moves { get; }
        public int MovesUsed => Moves.Count;
        public int MoveLimit => Moves.Limit;
        public int PlantCount => positions.Length;
        public int SlotCount => occupants.Length;
        public GameState Status { get; internal set; } = GameState.Playing;
        public bool IsComplete => Status == GameState.Won;
        public bool IsFailed => Status == GameState.Lost;
        public int Stars { get; internal set; }
        public int SeedsAwarded { get; internal set; }
        public bool HintUsed { get; internal set; }
        internal bool TutorialBonusUsed { get; set; }
        public int ConditionEvaluationCount { get; internal set; }

        internal LevelRuntime(LevelDefinition definition)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            Definition = definition;
            LevelId = definition.levelId;
            plantIds = Array.ConvertAll(definition.plants, plant => plant.plantId);
            slotIds = Array.ConvertAll(definition.slots, slot => slot.slotId);
            positions = new int[plantIds.Length];
            occupants = new int[slotIds.Length];
            conditions = new bool[plantIds.Length];
            moods = new PlantMood[plantIds.Length];
            Moves = new MoveCounter(definition.moveLimit);
            NormalizeIds();
            Reset();
        }

        public int PositionOf(int plant) => positions[plant];
        public int OccupantOf(int slot) => occupants[slot];
        public int[] OccupancySnapshot() => (int[])occupants.Clone();
        public bool ConditionOf(int plant) => conditions[plant];
        public PlantMood MoodOf(int plant) => moods[plant];
        public string PlantIdAt(int plant) => plantIds[plant];
        public string SlotIdAt(int slot) => slotIds[slot];
        public Vector2Int GridPositionOf(int slot) => Definition.slots[slot].gridPosition;
        public bool IsLocked(int slot) => Definition.slots[slot].isLocked;

        internal void Place(int plant, int slot)
        {
            var oldSlot = positions[plant];
            var displaced = occupants[slot];
            if (oldSlot >= 0)
            {
                occupants[oldSlot] = -1;
            }

            if (displaced >= 0 && displaced != plant)
            {
                positions[displaced] = oldSlot;
                if (oldSlot >= 0)
                {
                    occupants[oldSlot] = displaced;
                }
            }

            positions[plant] = slot;
            occupants[slot] = plant;
        }

        internal void ReturnToTray(int plant)
        {
            occupants[positions[plant]] = -1;
            positions[plant] = -1;
        }

        internal void SetConditions(bool[] values, PlantMood[] newMoods)
        {
            conditions = (bool[])values.Clone();
            moods = (PlantMood[])newMoods.Clone();
            ConditionEvaluationCount++;
        }

        internal bool TryRestore(UnfinishedLevel snapshot)
        {
            var limit = MoveLimit + (snapshot.bonusUsed ? PlayerProgress.ExtraMovesAmount : 0);
            if (snapshot.plantIds == null || snapshot.slotIds == null ||
                snapshot.plantIds.Length != PlantCount || snapshot.slotIds.Length != PlantCount ||
                snapshot.movesUsed < 0 || snapshot.movesUsed >= limit)
            {
                return false;
            }

            var assigned = new bool[PlantCount];
            for (var index = 0; index < PlantCount; index++)
            {
                var plant = Array.IndexOf(plantIds, snapshot.plantIds[index]);
                if (plant < 0 || assigned[plant])
                {
                    return false;
                }

                assigned[plant] = true;
                if (!string.IsNullOrEmpty(snapshot.slotIds[index]))
                {
                    var slot = Array.IndexOf(slotIds, snapshot.slotIds[index]);
                    if (slot < 0 || IsLocked(slot) || OccupantOf(slot) >= 0)
                    {
                        return false;
                    }

                    Place(plant, slot);
                }
            }

            Moves.Restore(snapshot.movesUsed, snapshot.bonusUsed);
            HintUsed = snapshot.hintUsed;
            TutorialBonusUsed = snapshot.bonusUsed && snapshot.tutorialBonusUsed;
            return true;
        }

        internal void Reset()
        {
            ResetBoard();
            Moves.Reset();
            HintUsed = false;
            TutorialBonusUsed = false;
        }

        internal void ResetBoard()
        {
            for (var index = 0; index < positions.Length; index++)
            {
                positions[index] = -1;
                moods[index] = PlantMood.Waiting;
            }

            for (var index = 0; index < occupants.Length; index++)
            {
                occupants[index] = -1;
            }

            Array.Clear(conditions, 0, conditions.Length);
            Status = GameState.Playing;
            Stars = 0;
            SeedsAwarded = 0;
            ConditionEvaluationCount = 0;
        }

        private void NormalizeIds()
        {
            for (var index = 0; index < plantIds.Length; index++)
            {
                if (string.IsNullOrEmpty(plantIds[index]))
                {
                    plantIds[index] = "plant-" + index;
                }
            }

            for (var index = 0; index < slotIds.Length; index++)
            {
                if (string.IsNullOrEmpty(slotIds[index]))
                {
                    slotIds[index] = "slot-" + index;
                }
            }
        }
    }
}
