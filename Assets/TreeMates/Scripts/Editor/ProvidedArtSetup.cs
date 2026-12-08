using System;
using UnityEditor;
using UnityEngine;

namespace TreeMates
{
    [InitializeOnLoad]
    internal static class ProvidedArtSetup
    {
        private const string Root = "Assets/TreeMates/Resources/TreeMatesGameArt/";
        private static string SetupKey => "TreeMates.ProvidedArtSetup.v3." + Application.dataPath;
        private static bool running;

        static ProvidedArtSetup() { EditorApplication.delayCall += ApplyIfNeeded; }

        [MenuItem("TreeMates/Art/Import and Apply Provided Art")]
        private static void ApplyFromMenu() { ApplyIfNeeded(true); }

        private static void ApplyIfNeeded() { ApplyIfNeeded(false); }

        private static void ApplyIfNeeded(bool force)
        {
            if (running) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            { EditorApplication.delayCall += () => ApplyIfNeeded(force); return; }
            if (!force && EditorPrefs.GetBool(SetupKey, false)) return;
            running = true;
            try
            {
                ConfigureSprites();
                AssignPlantSprites();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                EditorPrefs.SetBool(SetupKey, true);
                Debug.Log("[TreeMates] Provided ART imported; flower sprites are assigned to all level plant assets.");
            }
            catch (Exception exception)
            {
                EditorPrefs.DeleteKey(SetupKey);
                Debug.LogException(exception);
            }
            finally { running = false; }
        }

        private static void ConfigureSprites()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root.TrimEnd('/') }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) continue;
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.spritePixelsPerUnit = 100f;
                importer.maxTextureSize = 2048;
                importer.filterMode = FilterMode.Bilinear;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings); settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                string name = System.IO.Path.GetFileNameWithoutExtension(path);
                float border = name == "Panel_Board" ? 67f : name == "Panel_FlowerTray" ? 40f
                    : name == "Panel_Stats" ? 35f : name == "Panel_Instructions" ? 54f
                    : name == "Button_Square" ? 66f : name == "Button_Play" ? 49f : name == "Button_Settings" ? 43f : 0f;
                if(name=="Panel_Result") border=path.Contains("/WIN/") ? 76f : 74f;
                importer.spriteBorder = Vector4.one * border;
                EditorUtility.SetDirty(importer);
                importer.SaveAndReimport();
            }
        }

        private static void AssignPlantSprites()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:PlantDefinition", new[] { "Assets/TreeMates/ScriptableObjects/Plants" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var plant = AssetDatabase.LoadAssetAtPath<PlantDefinition>(path);
                if (plant == null) continue;
                char letter = GetPlantLetter(plant);
                if (letter < 'A' || letter > 'E') continue;
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "Flowers/Flower_" + letter + ".png");
                if (sprite == null) continue;
                plant.sprite = sprite;
                plant.tint = Color.white;
                EditorUtility.SetDirty(plant);
            }
        }

        private static char GetPlantLetter(PlantDefinition plant)
        {
            switch (plant.name)
            {
                case "Aloe": return 'A';
                case "Cactus": return 'B';
                case "Fern": return 'C';
                case "Ivy": return 'D';
                case "Mint": return 'E';
            }
            if (!string.IsNullOrEmpty(plant.plantId))
            {
                char last = char.ToUpperInvariant(plant.plantId[plant.plantId.Length - 1]);
                if (last >= 'A' && last <= 'E') return last;
            }
            return '\0';
        }
    }
}
