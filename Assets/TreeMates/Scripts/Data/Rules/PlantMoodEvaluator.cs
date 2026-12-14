namespace TreeMates
{
    public static class PlantMoodEvaluator
    {
        /// <summary>Returns the mood implied by placement and satisfied needs.</summary>
        public static PlantMood Get(int satisfied, int total, bool placed)
        {
            if (!placed)
            {
                return PlantMood.Waiting;
            }

            if (satisfied == total)
            {
                return PlantMood.Happy;
            }

            return satisfied == 0 ? PlantMood.Cry : PlantMood.Sad;
        }
    }
}
