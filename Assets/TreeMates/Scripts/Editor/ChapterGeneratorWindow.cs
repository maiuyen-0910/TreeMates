using System;
using UnityEditor;
using UnityEngine;

namespace TreeMates
{
    internal sealed class ChapterGeneratorWindow : EditorWindow
    {
        private int chapter = 1;
        private bool all;

        private void OnGUI()
        {
            all = EditorGUILayout.Toggle("All chapters", all);
            using (new EditorGUI.DisabledScope(all))
            {
                chapter = EditorGUILayout.IntSlider("Chapter", chapter, 1, 5);
            }

            EditorGUILayout.HelpBox("Source: tools/levels/Tree_Mate_60.json", MessageType.Info);
            if (!GUILayout.Button("Import approved levels") || !EditorUtility.DisplayDialog("Import levels",
                    "Replace the level data for the selected chapters?", "Import", "Cancel"))
            {
                return;
            }

            try
            {
                ChapterLevelAssets.Generate(all ? 1 : chapter, all ? 5 : chapter);
                ShowNotification(new GUIContent("Levels imported"));
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("Import failed", exception.Message, "OK");
            }
        }
    }
}
