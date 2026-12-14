using System;

namespace TreeMates
{
    public sealed class LevelProgressService : IDisposable
    {
        private readonly LevelCatalog catalog;
        private readonly GameplayEvents events;
        private readonly PlayerProgress progress;

        public event Action ProgressChanged;
        public int Count => catalog?.levels?.Length ?? 0;

        /// <summary>Exposes catalog progress through the existing level chooser API.</summary>
        public LevelProgressService(LevelCatalog levelCatalog, GameplayEvents gameplayEvents, PlayerProgress player = null)
        {
            catalog = levelCatalog;
            events = gameplayEvents;
            progress = player ?? PlayerProgress.Shared;
            if (events != null)
            {
                events.LevelCompleted += OnCompleted;
            }
        }

        /// <summary>Checks the previous level or the previous chapter's final level.</summary>
        public bool IsUnlocked(int index)
        {
            if (index < 0 || index >= Count || catalog.levels[index] == null)
            {
                return false;
            }

            if (DevSettings.UnlockAllLevels || IsCompleted(index))
            {
                return true;
            }

            var level = catalog.levels[index];
            if (level.chapterIndex <= 0 || level.levelId == "demo-d" + level.chapterIndex)
            {
                return index == 0 || IsCompleted(index - 1);
            }

            if (level.levelIndex == 1)
            {
                return IsChapterUnlocked(level.chapterIndex);
            }

            return HasCompleted(level.chapterIndex, level.levelIndex - 1);
        }

        /// <summary>Checks whether a chapter's first level is available.</summary>
        public bool IsChapterUnlocked(int chapter)
        {
            return IsChapterAvailable(chapter, DevSettings.UnlockAllLevels);
        }

        /// <summary>Checks chapter access earned through recorded wins.</summary>
        public bool IsChapterUnlockedByProgress(int chapter) => IsChapterAvailable(chapter, false);

        private bool IsChapterAvailable(int chapter, bool unlockAll)
        {
            if (chapter <= 0 || Count == 0 || Array.FindIndex(catalog.levels,
                level => level != null && level.chapterIndex == chapter && level.levelIndex == 1) < 0)
            {
                return false;
            }

            if (unlockAll)
            {
                return true;
            }

            var demoIndex = Array.FindIndex(catalog.levels, level => level != null && level.levelId == "demo-d" + chapter);
            if (demoIndex >= 0)
            {
                return demoIndex == 0 || IsCompleted(demoIndex) || IsCompleted(demoIndex - 1);
            }

            return chapter == 1 || HasCompleted(chapter - 1, LevelCatalog.LevelsPerChapter);
        }

        private bool HasCompleted(int chapter, int index)
        {
            return Array.Exists(catalog.levels, level => level != null && level.chapterIndex == chapter &&
                level.levelIndex == index && progress.BestStars(level.levelId) > 0);
        }

        /// <summary>Checks whether the player has won this level.</summary>
        public bool IsCompleted(int index) => BestStars(index) > 0;

        /// <summary>Returns the best star count recorded for this level.</summary>
        public int BestStars(int index)
        {
            return index >= 0 && index < Count && catalog.levels[index] != null
                ? progress.BestStars(catalog.levels[index].levelId)
                : 0;
        }

        private void OnCompleted(LevelRuntime level) => ProgressChanged?.Invoke();

        /// <summary>Unsubscribes from completion notifications.</summary>
        public void Dispose()
        {
            if (events != null)
            {
                events.LevelCompleted -= OnCompleted;
            }
        }
    }
}
