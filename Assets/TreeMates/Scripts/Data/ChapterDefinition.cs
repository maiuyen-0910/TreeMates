using UnityEngine;

namespace TreeMates
{
    [CreateAssetMenu(fileName = "Chapter", menuName = "TreeMates/Chapter")]
    public sealed class ChapterDefinition : ScriptableObject
    {
        public string chapterId;
        [Range(1, 5)] public int index;
        public string displayName;
        public LevelDefinition[] levels = System.Array.Empty<LevelDefinition>();
        public Color dayBackground;
        public Color nightBackground;
        [Range(0f, .65f)] public float boardAreaTop = .32f;

        public string Title => $"Chương {index} · {displayName}";
    }
}
