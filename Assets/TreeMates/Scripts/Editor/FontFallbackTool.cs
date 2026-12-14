using TMPro;
using UnityEditor;
using UnityEngine;

namespace TreeMates
{
    /// <summary>Gives the dynamic Vietnamese fallback font a larger, empty atlas.</summary>
    public static class FontFallbackTool
    {
        private const string FallbackPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset";
        private const int AtlasSize = 1024;

        [MenuItem("TreeMates/Fonts/Reset Vietnamese fallback atlas")]
        public static void ResetFallbackAtlas()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FallbackPath);
            if (!font)
            {
                throw new System.InvalidOperationException("Missing fallback font asset at " + FallbackPath);
            }

            // The 512 atlas fills up with the full Vietnamese alphabet; glyphs are re-added on demand.
            var serialized = new SerializedObject(font);
            serialized.FindProperty("m_AtlasWidth").intValue = AtlasSize;
            serialized.FindProperty("m_AtlasHeight").intValue = AtlasSize;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            font.ClearFontAssetData();
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            Debug.Log($"{font.name}: atlas {font.atlasTexture.width}x{font.atlasTexture.height}, glyphs {font.glyphTable.Count}");
        }
    }
}
