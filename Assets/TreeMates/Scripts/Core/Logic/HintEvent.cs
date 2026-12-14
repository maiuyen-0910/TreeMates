namespace TreeMates
{
    public sealed class HintEvent
    {
        public PlacementEvent Placement { get; }
        public string LevelId => Placement.LevelId;
        public string PlantId => Placement.PlantId;
        public string SlotId => Placement.TargetSlotId;
        public string PlantName { get; }

        internal HintEvent(PlacementEvent placement, string plantName)
        {
            Placement = placement;
            PlantName = plantName;
        }
    }
}
