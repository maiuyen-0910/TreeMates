using System;
using System.Collections.Generic;
using UnityEngine;
namespace TreeMates
{
    public sealed class LevelLoader
    {
        private readonly LevelCatalog catalog;
        private readonly GameManager game;

        public LevelLoader(LevelCatalog catalog, GameManager game)
        {
            this.catalog = catalog;
            this.game = game ?? throw new ArgumentNullException(nameof(game));
        }

        public bool LoadById(string levelId)
        {
            if (catalog == null || catalog.levels == null)
            {
                Debug.LogError("[TreeMates][LevelLoader] LevelCatalog is missing.");
                return false;
            }
            var level = Array.Find(catalog.levels, item => item != null && item.levelId == levelId);
            if (level == null)
            {
                Debug.LogError("[TreeMates][LevelLoader] Unknown level ID: " + levelId);
                return false;
            }
            var result = LevelValidator.Validate(level);
            if (!result.IsValid || level.referenceSolution == null || level.referenceSolution.Length != level.plants.Length)
            {
                Debug.LogError("[TreeMates][LevelLoader] Invalid level " + levelId + ": " + string.Join("; ", result.Errors), level);
                return false;
            }
            game.LoadLevel(level);
            return true;
        }

        public bool ValidateAndLogCatalog()
        {
            var chapterCount = catalog?.chapters?.Length ?? 0;
            var firstId = catalog?.levels != null && catalog.levels.Length > 0 ? catalog.levels[0]?.levelId : null;
            var demo = firstId != null && firstId.StartsWith("demo-d", StringComparison.Ordinal);
            var expectedCount = chapterCount == 0 ? 10 : demo ? chapterCount : LevelCatalog.LevelsPerChapter * chapterCount;
            if (catalog == null || catalog.levels == null || catalog.levels.Length != expectedCount)
            {
                Debug.LogError($"[TreeMates][Validation] Catalog must contain exactly {expectedCount} levels.");
                return false;
            }
            bool allValid = true;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var level in catalog.levels)
            {
                if (level == null)
                {
                    Debug.LogError("[TreeMates][Validation] Catalog contains a missing level.");
                    allValid = false;
                    continue;
                }
                var result = LevelValidator.Validate(level);
                bool referenceValid = result.IsValid && level.referenceSolution != null && level.referenceSolution.Length == level.plants.Length;
                bool valid = ids.Add(level.levelId) && referenceValid;
                string message = "[TreeMates][Validation] " + level.levelId + " slots=" + (level.slots == null ? 0 : level.slots.Length) +
                                 " plants=" + (level.plants == null ? 0 : level.plants.Length) + " MoveLimit=" + level.moveLimit +
                                 " reference=" + (valid ? "VALID" : "INVALID");
                if (!result.IsValid) message += " errors=" + string.Join("; ", result.Errors);
                Debug.Log(valid ? message : "[TreeMates][Validation][ERROR] " + message, level);
                allValid &= valid;
            }
            return allValid;
        }
    }
}
