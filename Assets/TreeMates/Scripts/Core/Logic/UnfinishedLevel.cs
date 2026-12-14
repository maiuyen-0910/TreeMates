using System;

namespace TreeMates
{
    [Serializable]
    public sealed class UnfinishedLevel
    {
        public string levelId;
        public string[] plantIds;
        public string[] slotIds;
        public int movesUsed;
        public bool bonusUsed;
        public bool tutorialBonusUsed;
        public bool hintUsed;

        internal UnfinishedLevel(LevelRuntime level)
        {
            levelId = level.LevelId;
            plantIds = new string[level.PlantCount];
            slotIds = new string[level.PlantCount];
            for (var plant = 0; plant < level.PlantCount; plant++)
            {
                plantIds[plant] = level.PlantIdAt(plant);
                var slot = level.PositionOf(plant);
                slotIds[plant] = slot < 0 ? string.Empty : level.SlotIdAt(slot);
            }

            movesUsed = level.MovesUsed;
            bonusUsed = level.Moves.BonusUsed;
            tutorialBonusUsed = level.TutorialBonusUsed;
            hintUsed = level.HintUsed;
        }
    }
}
