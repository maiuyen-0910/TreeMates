namespace TreeMates
{
    public static class LevelKinds
    {
        /// <summary>Returns the kind assigned to an index within a chapter.</summary>
        public static LevelKind ForIndex(int index)
        {
            switch (index)
            {
                case 5:
                case 9:
                case 13:
                case 17:
                    return LevelKind.Bonus;
                case 20:
                    return LevelKind.Challenge;
                default:
                    return LevelKind.Main;
            }
        }
    }
}
