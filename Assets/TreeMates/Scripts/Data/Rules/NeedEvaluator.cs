namespace TreeMates
{
    public static class NeedEvaluator
    {
        internal const int AloneMaxNeighbours = 1;

        /// <summary>Checks all needs for a plant seated in the specified pot.</summary>
        public static bool Evaluate(PlantDefinition plant, int slot, LevelDefinition level, int[] occupancy = null)
        {
            foreach (var need in plant.needs)
            {
                if (!EvaluateNeed(need, slot, level, occupancy))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Wishes about the pot itself (soil, light, position); they never change during a level.</summary>
        public static bool IsPotWish(PlantNeedType type)
        {
            return type == PlantNeedType.Soil || type == PlantNeedType.Light || type == PlantNeedType.Position;
        }

        /// <summary>Tests a glow candidate. A colour still in the tray does not constrain the preview.</summary>
        public static bool FitsPot(LevelDefinition level, int plant, int slot, int[] occupancy = null)
        {
            if (level == null || slot < 0 || slot >= level.slots.Length || plant < 0 ||
                plant >= level.plants.Length || level.slots[slot].isLocked ||
                (occupancy != null && occupancy.Length != level.slots.Length))
            {
                return false;
            }

            var needs = level.plants[plant].needs;
            if (needs.Count == 0)
            {
                return true;
            }

            var conditions = new BoardConditions(level, slot);
            var hasGuide = false;
            int[] preview = null;
            foreach (var need in needs)
            {
                if (IsPotWish(need.type))
                {
                    if (!EvaluateNeed(need, conditions, level, null))
                    {
                        return false;
                    }
                    hasGuide = true;
                }
                else if (level.chapterIndex >= 3 &&
                    (need.type == PlantNeedType.Near || need.type == PlantNeedType.Avoid))
                {
                    hasGuide = true;
                    if (occupancy == null || !HasOtherPlantOfColour(level, occupancy, plant, need.color))
                    {
                        continue;
                    }

                    // A tray placement must not suggest removing the very neighbour being checked.
                    var occupant = occupancy[slot];
                    if (occupant >= 0 && level.plants[occupant].color == need.color &&
                        System.Array.IndexOf(occupancy, plant) < 0)
                    {
                        return false;
                    }

                    preview ??= PreviewPlacement(occupancy, plant, slot);
                    if (!EvaluateNeed(need, conditions, level, preview))
                    {
                        return false;
                    }
                }
            }

            return hasGuide;
        }

        private static bool HasOtherPlantOfColour(LevelDefinition level, int[] occupancy, int plant, PlantColor color)
        {
            foreach (var index in occupancy)
            {
                if (index >= 0 && index != plant && level.plants[index].color == color)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Returns whether a plant would be happy right after being placed in a pot.
        /// An occupant swaps into the plant's old pot, or goes to the tray when the plant comes from the tray.
        /// </summary>
        public static bool WouldBeHappyAt(LevelDefinition level, int[] occupancy, int plant, int slot)
        {
            if (level == null || occupancy == null || slot < 0 || slot >= occupancy.Length ||
                plant < 0 || plant >= level.plants.Length || level.slots[slot].isLocked)
            {
                return false;
            }

            return Evaluate(level.plants[plant], slot, level, PreviewPlacement(occupancy, plant, slot));
        }

        private static int[] PreviewPlacement(int[] occupancy, int plant, int slot)
        {
            var trial = (int[])occupancy.Clone();
            var from = System.Array.IndexOf(trial, plant);
            if (from >= 0 && from != slot)
            {
                trial[from] = trial[slot];
            }

            trial[slot] = plant;
            return trial;
        }

        /// <summary>Checks one need using the current pot occupancy.</summary>
        public static bool EvaluateNeed(PlantNeed need, int slot, LevelDefinition level, int[] occupancy)
        {
            return EvaluateNeed(need, new BoardConditions(level, slot), level, occupancy);
        }

        internal static bool EvaluateNeed(PlantNeed need, BoardConditions conditions, LevelDefinition level, int[] occupancy)
        {
            switch (need.type)
            {
                case PlantNeedType.Soil:
                    return need.soil == SoilState.Wet ? conditions.IsWet : !conditions.IsWet;
                case PlantNeedType.Position:
                    return need.position == PositionNeed.Edge && conditions.IsEdge
                        || need.position == PositionNeed.Center && !conditions.IsEdge
                        || need.position == PositionNeed.Top && conditions.IsTop
                        || need.position == PositionNeed.Bottom && conditions.IsBottom;
                case PlantNeedType.Light:
                    return need.light == LightState.Lit ? conditions.IsLit : !conditions.IsLit;
                case PlantNeedType.Near:
                    return HasAdjacentColor(level, conditions, need.color, occupancy);
                case PlantNeedType.Avoid:
                    return !HasAdjacentColor(level, conditions, need.color, occupancy);
                case PlantNeedType.Alone:
                    return HasAtMostOneAdjacentPlant(conditions, occupancy);
                default:
                    return false;
            }
        }

        private static bool HasAdjacentColor(LevelDefinition level, BoardConditions conditions, PlantColor color, int[] occupancy)
        {
            if (occupancy == null)
            {
                return false;
            }

            foreach (var neighbour in conditions.Neighbours)
            {
                var plant = occupancy[neighbour];
                if (plant >= 0 && plant < level.plants.Length && level.plants[plant].color == color)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasAtMostOneAdjacentPlant(BoardConditions conditions, int[] occupancy)
        {
            if (occupancy == null)
            {
                return true;
            }

            var adjacentPlants = 0;
            foreach (var neighbour in conditions.Neighbours)
            {
                if (occupancy[neighbour] >= 0)
                {
                    adjacentPlants++;
                    if (adjacentPlants > AloneMaxNeighbours)
                    {
                        return false;
                    }
                }
            }

            return true;
        }
    }
}
