using UnityEngine;

namespace TreeMates
{
    /// <summary>Temporary settings for campaign playtesting.</summary>
    public sealed class DevSettings : ScriptableObject
    {
        private static DevSettings current;

        public bool unlockAllLevels;

        public static DevSettings Current => current ? current : (current = Resources.Load<DevSettings>("DevSettings"));
        public static bool UnlockAllLevels => Current && Current.unlockAllLevels;
    }
}
