using UnityEngine;
namespace TreeMates
{
    [RequireComponent(typeof(SlotView), typeof(Collider2D))]
    public sealed class SlotRuntime : MonoBehaviour
    {
        public SlotDefinition Definition { get; private set; }
        public PlantRuntime Occupant { get; internal set; }
        public int Index { get; private set; } = -1;
        public GameplayController Board { get; private set; }
        public void Initialize(SlotDefinition definition, GameplayController board, int index)
        {
            Definition = definition; Board = board; Index = index;
            GetComponent<SlotView>().Configure(definition);
        }
        public bool CanAccept(PlantRuntime plant)
        {
            return Board != null && Board.Placement != null && Board.Placement.CanPlace(plant, this);
        }
        public void Highlight(PlantRuntime plant)
        {
            GetComponent<SlotView>().SetState(CanAccept(plant) ? SlotVisualState.HighlightValid : SlotVisualState.HighlightInvalid);
        }
        public void ClearHighlight()
        {
            GetComponent<SlotView>().SetState(Occupant == null ? SlotVisualState.Normal : SlotVisualState.Occupied);
        }
    }
}
