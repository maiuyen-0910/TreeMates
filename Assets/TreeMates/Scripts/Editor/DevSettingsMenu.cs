using UnityEditor;

namespace TreeMates
{
    internal static class DevSettingsMenu
    {
        private const string UnlockMenu = "TreeMates/Debug/Unlock all levels";

        [MenuItem(UnlockMenu)]
        private static void ToggleUnlock()
        {
            var settings = DevSettings.Current;
            Undo.RecordObject(settings, "Toggle campaign playtest access");
            settings.unlockAllLevels = !settings.unlockAllLevels;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Selects Resources/GameTuning.asset so its numbers show in the Inspector.</summary>
        [MenuItem("TreeMates/Chỉnh thông số game (Inspector)")]
        private static void SelectTuning()
        {
            var tuning = AssetDatabase.LoadAssetAtPath<GameTuning>("Assets/TreeMates/Resources/GameTuning.asset");
            Selection.activeObject = tuning;
            EditorGUIUtility.PingObject(tuning);
        }

        [MenuItem(UnlockMenu, true)]
        private static bool ValidateUnlock()
        {
            Menu.SetChecked(UnlockMenu, DevSettings.UnlockAllLevels);
            return DevSettings.Current;
        }
    }
}
