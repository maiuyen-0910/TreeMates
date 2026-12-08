namespace TreeMates
{
    public sealed class LevelResult
    {
        public string LevelId { get; }
        public string DisplayName { get; }
        public GameState State { get; }
        public int MovesUsed { get; }
        public int MoveLimit { get; }
        public int Stars { get; }
        public int SeedsAwarded { get; }
        public int ConditionsCompleted { get; }
        public int TotalConditions { get; }
        /// <summary>Captures the level result and its awarded stars.</summary>
        public LevelResult(LevelRuntime level, int? stars = null)
        {
            LevelId=level.LevelId; DisplayName=level.Definition==null ? level.LevelId : level.Definition.displayName;
            State=level.Status; MovesUsed=level.MovesUsed; MoveLimit=level.MoveLimit; TotalConditions=level.PlantCount;
            int completed=0; for(int i=0;i<level.PlantCount;i++) if(level.ConditionOf(i)) completed++;
            ConditionsCompleted=completed;
            Stars = stars ?? level.Stars;
            SeedsAwarded = level.SeedsAwarded;
        }
    }
    public static class GameSession
    {
        public const string SplashScene = "Bootstrap";
        public const string StartScene="StartMenu";
        public const string ChapterScene = "ChapterSelect";
        public const string GameplayScene="Gameplay";
        public const string ResultsScene="Results";
        private static string requestedLevelId;
        private static bool resumeRequested;
        internal static string RequestedLevelId => requestedLevelId;
        public static LevelResult Result { get; private set; }
        /// <summary>Queues a fresh attempt for the selected level.</summary>
        public static void RequestLevel(string id)
        {
            requestedLevelId = id;
            resumeRequested = false;
        }

        /// <summary>Queues the saved board for restoration when Gameplay opens.</summary>
        public static bool RequestResume()
        {
            if (!PlayerProgress.Shared.TryGetUnfinished(out var snapshot))
            {
                return false;
            }

            requestedLevelId = snapshot.levelId;
            resumeRequested = true;
            return true;
        }

        internal static bool ConsumeResumeRequest()
        {
            var requested = resumeRequested;
            resumeRequested = false;
            return requested;
        }
        public static string ConsumeRequestedLevel()
        {
            var id = requestedLevelId;
            requestedLevelId = null;
            resumeRequested = false;
            return id;
        }
        public static void CaptureResult(LevelRuntime level, int? stars = null)
        {
            Result = new LevelResult(level, stars);
        }
    }
}
