using UnityEngine;
namespace TreeMates
{
    [CreateAssetMenu(fileName = "LevelCatalog", menuName = "TreeMates/Level Catalog")]
    public sealed class LevelCatalog : ScriptableObject
    {
        public LevelDefinition[] levels = new LevelDefinition[0];
        public ChapterDefinition[] chapters = System.Array.Empty<ChapterDefinition>();

        /// <summary>Finds the chapter of a level; prototype levels have no chapter.</summary>
        public ChapterDefinition FindChapter(LevelDefinition level)
        {
            return level != null && level.chapterIndex > 0 && level.chapterIndex <= chapters.Length
                ? chapters[level.chapterIndex - 1]
                : null;
        }
    }
}
