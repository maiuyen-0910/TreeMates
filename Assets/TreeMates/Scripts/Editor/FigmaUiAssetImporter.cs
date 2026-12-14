using System.IO;
using UnityEditor;
using UnityEngine;

namespace TreeMates.Editor
{
    /// <summary>Imports the Figma UI handoff as pixel-faithful Unity sprites.</summary>
    public sealed class FigmaUiAssetImporter : AssetPostprocessor
    {
        private const string UiRoot = "Assets/TreeMates/Resources/Art/FigmaUI/";
        private const string ScreensRoot = "Assets/TreeMates/Resources/Art/FigmaScreens/";

        private void OnPreprocessTexture()
        {
            var isUiAsset = assetPath.StartsWith(UiRoot, System.StringComparison.OrdinalIgnoreCase);
            var isScreenAsset = assetPath.StartsWith(ScreensRoot, System.StringComparison.OrdinalIgnoreCase);
            if (!isUiAsset && !isScreenAsset)
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = isScreenAsset || assetPath.Contains("/OverlaysV3/") ||
                assetPath.Contains("/MenuV3/") || assetPath.Contains("/ApprovedMenu/") ||
                assetPath.Contains("/ApprovedScreens/") ||
                assetPath.EndsWith("/pills_v3.png") ? 2048 : 1024;
            importer.spriteBorder = isScreenAsset
                ? Vector4.zero
                : BorderFor(Path.GetFileNameWithoutExtension(assetPath));
        }

        [MenuItem("TreeMates/Art/Import Figma UI handoff")]
        private static void ReimportFigmaUi()
        {
            var guids = new System.Collections.Generic.HashSet<string>();
            foreach (var root in new[] { UiRoot, ScreensRoot })
            {
                foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { root.TrimEnd('/') }))
                {
                    guids.Add(guid);
                }
            }

            foreach (var guid in guids)
            {
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
            }

            AssetDatabase.Refresh();
            Debug.Log($"TreeMates: imported {guids.Count} Figma UI sprites.");
        }

        private static Vector4 BorderFor(string name)
        {
            if (name.StartsWith("frames_cream", System.StringComparison.Ordinal)) return new Vector4(68, 72, 68, 68);
            if (name.StartsWith("frames_green", System.StringComparison.Ordinal)) return new Vector4(68, 72, 68, 68);
            if (name.StartsWith("frames_orange", System.StringComparison.Ordinal)) return new Vector4(70, 74, 70, 70);
            if (name.StartsWith("frames_pink", System.StringComparison.Ordinal)) return new Vector4(70, 74, 70, 70);
            if (name == "frames_popup_normal") return new Vector4(146, 156, 146, 146);
            if (name == "frames_title_normal") return new Vector4(63, 67, 63, 63);
            if (name.StartsWith("widgets_card_", System.StringComparison.Ordinal)) return new Vector4(90, 96, 90, 90);
            if (name == "widgets_counter_normal") return new Vector4(90, 96, 90, 90);
            if (name.StartsWith("widgets_nameplate_", System.StringComparison.Ordinal)) return new Vector4(55, 59, 55, 55);
            if (name == "widgets_progress_empty_normal") return new Vector4(48, 52, 48, 48);
            if (name.StartsWith("widgets_square_", System.StringComparison.Ordinal)) return new Vector4(138, 147, 138, 138);
            if (name == "widgets_tray_normal") return new Vector4(88, 93, 88, 88);
            if (name == "widgets_speech_normal") return new Vector4(119, 126, 119, 119);
            if (name == "control_progress_track") return new Vector4(35, 30, 35, 30);
            return Vector4.zero;
        }
    }
}
