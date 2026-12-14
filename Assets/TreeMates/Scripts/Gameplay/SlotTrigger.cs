using UnityEngine;
namespace TreeMates
{
    [RequireComponent(typeof(SlotRuntime), typeof(Collider2D))]
    public sealed class SlotTrigger : MonoBehaviour
    {
        private SlotRuntime slot;
        private void Awake() { slot = GetComponent<SlotRuntime>(); }
        private void OnTriggerEnter2D(Collider2D other)
        {
            var plant = other.GetComponent<PlantRuntime>();
            if (plant != null && slot.Board != null) slot.Board.Placement.TriggerEntered(plant, slot);
        }
        private void OnTriggerExit2D(Collider2D other)
        {
            var plant = other.GetComponent<PlantRuntime>();
            if (plant != null && slot.Board != null) slot.Board.Placement.TriggerExited(plant, slot);
        }
    }
}
