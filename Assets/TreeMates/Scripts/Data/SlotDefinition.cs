using UnityEngine;
namespace TreeMates { [CreateAssetMenu(fileName="Slot",menuName="TreeMates/Slot")] public sealed class SlotDefinition : ScriptableObject { public string slotId; public Vector2Int gridPosition; public bool isLocked; }
}
