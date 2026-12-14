namespace TreeMates
{
    public static class LevelKinds
    {
        /// <summary>Legacy ten-level prototype and demo only. Campaign kinds come from each board.</summary>
        public static LevelKind ForIndex(int index)
        {
            switch (index)
            {
                case 5:
                case 9:
                    return LevelKind.Bonus;
                default:
                    return LevelKind.Main;
            }
        }
    }
}
