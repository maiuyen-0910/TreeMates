namespace TreeMates
{
    public sealed class ConditionEvaluator
    {
        internal ConditionStateEvent Evaluate(LevelRuntime level)
        {
            var values = new bool[level.PlantCount];
            var moods = new PlantMood[level.PlantCount];
            var states = new PlantConditionState[level.PlantCount];
            var occupancy = level.OccupancySnapshot();
            var all = true;
            for (var plant = 0; plant < level.PlantCount; plant++)
            {
                var slot = level.PositionOf(plant);
                var count = 0;
                var placed = slot >= 0;
                if (placed)
                {
                    foreach (var need in level.Definition.plants[plant].needs)
                    {
                        if (NeedEvaluator.EvaluateNeed(need, slot, level.Definition, occupancy)) count++;
                    }
                }

                values[plant] = placed && count == level.Definition.plants[plant].needs.Count;
                moods[plant] = PlantMoodEvaluator.Get(count, level.Definition.plants[plant].needs.Count, placed);
                all &= values[plant];
                states[plant] = new PlantConditionState(level.PlantIdAt(plant), placed, values[plant]);
            }

            level.SetConditions(values, moods);
            return new ConditionStateEvent(level, states, all);
        }
    }
}
