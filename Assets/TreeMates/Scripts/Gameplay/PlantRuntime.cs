using UnityEngine;
namespace TreeMates
{
    [RequireComponent(typeof(PlantView), typeof(Rigidbody2D))]
    public sealed class PlantRuntime : MonoBehaviour
    {
        public PlantDefinition Definition { get; private set; }
        public GameplayController Board { get; private set; }
        public int Index { get; private set; } = -1;
        public SlotRuntime CurrentSlot { get; internal set; }
        public bool IsDragging { get; internal set; }
        public bool CanInteract => Board != null && Board.State != null && !Board.Game.IsIntroPlaying && Board.State.Status == GameState.Playing;
        public void Initialize(PlantDefinition definition, GameplayController board, int index)
        {
            Definition = definition; Board = board; Index = index;
            GetComponent<PlantView>().Configure(definition);
        }
        public void SetPosition(Vector3 position)
        {
            GetComponent<Rigidbody2D>().position = position;
            transform.position = position;
        }
    }
}
