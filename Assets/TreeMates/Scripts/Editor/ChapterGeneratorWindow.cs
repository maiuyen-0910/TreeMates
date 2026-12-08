using System;
using UnityEditor;
using UnityEngine;

namespace TreeMates
{
    internal sealed class ChapterGeneratorWindow : EditorWindow
    {
        private int chapter = 1;
        private int seed = ChapterLevelGenerator.DefaultSeed;
        private bool all;

        private void OnGUI()
        {
            all = EditorGUILayout.Toggle("All chapters", all);
            using (new EditorGUI.DisabledScope(all))
            {
                chapter = EditorGUILayout.IntSlider("Chapter", chapter, 1, 5);
            }

            seed = EditorGUILayout.IntField("Seed", seed);
            if (!GUILayout.Button("Generate") || !EditorUtility.DisplayDialog("Generate levels",
                    "Replace the generated level data for the selected chapters?", "Generate", "Cancel"))
            {
                return;
            }

            try
            {
                ChapterLevelAssets.Generate(all ? 1 : chapter, all ? 5 : chapter, seed);
                ShowNotification(new GUIContent("Levels generated"));
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("Generation failed", exception.Message, "OK");
            }
        }
    }
}
