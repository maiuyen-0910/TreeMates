using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TreeMates.Editor
{
    /// <summary>Shows every imported full-screen Figma reference inside the Unity Editor.</summary>
    internal sealed class FigmaUiScreenGallery : EditorWindow
    {
        private const string ScreenRoot = "Assets/TreeMates/Resources/Art/FigmaScreens";
        private const float ThumbnailWidth = 210f;
        private const float ThumbnailHeight = 373f;
        private Vector2 scroll;
        private string[] paths = Array.Empty<string>();

        [MenuItem("TreeMates/UI/Open Figma screen gallery")]
        private static void Open()
        {
            var window = GetWindow<FigmaUiScreenGallery>("TreeMates Figma UI");
            window.minSize = new Vector2(700f, 500f);
            window.Refresh();
            window.Show();
        }

        private void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label("TreeMates · Figma UI v3", EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Refresh", EditorStyles.toolbarButton, GUILayout.Width(70f)))
                {
                    Refresh();
                }
            }

            if (paths.Length == 0)
            {
                EditorGUILayout.HelpBox("Chưa có sprite FigmaScreens. Mở project để Unity import asset rồi bấm Refresh.",
                    MessageType.Info);
                return;
            }

            scroll = EditorGUILayout.BeginScrollView(scroll);
            var columns = Mathf.Max(1, Mathf.FloorToInt(position.width / (ThumbnailWidth + 24f)));
            for (var first = 0; first < paths.Length; first += columns)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    for (var column = 0; column < columns && first + column < paths.Length; column++)
                    {
                        DrawScreen(paths[first + column]);
                    }
                }
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawScreen(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            using (new EditorGUILayout.VerticalScope("box", GUILayout.Width(ThumbnailWidth + 16f)))
            {
                var rect = GUILayoutUtility.GetRect(ThumbnailWidth, ThumbnailHeight, GUILayout.ExpandWidth(false));
                if (sprite)
                {
                    GUI.DrawTexture(rect, sprite.texture, ScaleMode.ScaleToFit, true);
                }

                EditorGUILayout.LabelField(Path.GetFileNameWithoutExtension(path), EditorStyles.miniBoldLabel,
                    GUILayout.Width(ThumbnailWidth));
                if (GUILayout.Button("Select asset", GUILayout.Width(ThumbnailWidth)))
                {
                    Selection.activeObject = sprite;
                    EditorGUIUtility.PingObject(sprite);
                }
            }
        }

        private void Refresh()
        {
            paths = AssetDatabase.FindAssets("t:Sprite", new[] { ScreenRoot })
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                .ToArray();
            Repaint();
        }
    }
}
