namespace TreeMates
{
    public sealed class PlacementValidator
    {
        /// <summary>Checks whether a plant can be returned to the tray.</summary>
        public PlacementRejection ValidateReturnToTray(LevelRuntime level, int plant)
        {
            if (level == null || level.Status != GameState.Playing)
            {
                return PlacementRejection.NotPlaying;
            }

            if (plant < 0 || plant >= level.PlantCount)
            {
                return PlacementRejection.InvalidPlant;
            }

            return level.PositionOf(plant) < 0 ? PlacementRejection.Unchanged : PlacementRejection.None;
        }

        public PlacementRejection Validate(LevelRuntime level,int plant,int slot)
        {
            if(level==null || level.Status!=GameState.Playing) return PlacementRejection.NotPlaying;
            if(plant<0 || plant>=level.PlantCount) return PlacementRejection.InvalidPlant;
            if(slot<0 || slot>=level.SlotCount) return PlacementRejection.InvalidSlot;
            if(level.PositionOf(plant)==slot) return PlacementRejection.Unchanged;
            if(level.IsLocked(slot)) return PlacementRejection.Locked;
            // Environment affects conditions, not placement. Dropping on an occupied pot swaps plants.
            return PlacementRejection.None;
        }
    }
}
