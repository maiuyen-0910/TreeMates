using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TreeMates
{
    internal sealed class ApprovedArtImporter : AssetPostprocessor
    {
        private const string ArtRoot = "Assets/TreeMates/Resources/Art/";

        [Serializable]
        private sealed class SpriteMap
        {
            public Entry[] borders;
        }

        [Serializable]
        private sealed class Entry
        {
            public string name;
            public int[] border;
        }

        private static string mapContents;
        private static SpriteMap map;

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtRoot, StringComparison.Ordinal) ||
                assetPath.StartsWith(ArtRoot + "FigmaUI/", StringComparison.Ordinal) ||
                assetPath.StartsWith(ArtRoot + "FigmaScreens/", StringComparison.Ordinal) ||
                !assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var name = assetPath.Substring(ArtRoot.Length, assetPath.Length - ArtRoot.Length - 4);
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.maxTextureSize = name.StartsWith("Backgrounds/", StringComparison.Ordinal) ? 2048 : 1024;
            importer.spriteBorder = ReadBorder(name);
        }

        private static Vector4 ReadBorder(string name)
        {
            var file = Path.Combine(Application.dataPath, "../tools/art/sprite_map.json");
            var contents = File.ReadAllText(file);
            if (contents != mapContents)
            {
                map = JsonUtility.FromJson<SpriteMap>(contents);
                mapContents = contents;
            }

            foreach (var entry in map.borders)
            {
                if (entry.name == name)
                {
                    var border = entry.border;
                    return new Vector4(border[0], border[1], border[2], border[3]);
                }
            }

            return Vector4.zero;
        }
    }
}
