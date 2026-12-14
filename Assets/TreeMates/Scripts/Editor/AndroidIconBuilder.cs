using System.IO;
using UnityEditor;
using UnityEngine;

namespace TreeMates
{
    public static class AndroidIconBuilder
    {
        private const int Size = 512;
        private const string Output = "Assets/TreeMates/BuildAssets";
        private const string Plant = "Assets/TreeMates/Resources/Art/Plants/pink.png";
        private static readonly Color Cream = new Color32(255, 246, 229, 255);

        /// <summary>
        /// The launcher icon is now the final artwork, written straight
        /// into BuildAssets. This old generator would overwrite it with the pink flower, so it only runs on purpose.
        /// </summary>
        [MenuItem("TreeMates/Build/Regenerate Android Icons (old pink flower)")]
        public static void Generate()
        {
            if (!EditorUtility.DisplayDialog("Android icon",
                    "This replaces the approved app icon with the old pink flower icon. Continue?", "Replace", "Cancel"))
            {
                return;
            }

            var flower = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            var icon = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            try
            {
                if (!flower.LoadImage(File.ReadAllBytes(Plant)))
                {
                    throw new InvalidDataException("Could not read launcher artwork: " + Plant);
                }

                Directory.CreateDirectory(Output);
                WriteIcon(icon, flower, "app_icon_512.png", 390, true);
                WriteIcon(icon, flower, "app_icon_foreground.png", 280, false);
                WriteIcon(icon, flower, "app_icon_background.png", 0, false);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }
            finally
            {
                Object.DestroyImmediate(flower);
                Object.DestroyImmediate(icon);
            }
        }

        private static void WriteIcon(Texture2D icon, Texture2D flower, string fileName,
            int flowerHeight, bool rounded)
        {
            if (flowerHeight == 0)
            {
                var background = new Color[Size * Size];
                for (int i = 0; i < background.Length; i++)
                {
                    background[i] = Cream;
                }

                icon.SetPixels(background);
            }
            else
            {
                PaintFlower(icon, flower, flowerHeight, rounded);
            }

            icon.Apply();
            File.WriteAllBytes(Path.Combine(Output, fileName), icon.EncodeToPNG());
        }

        private static void PaintFlower(Texture2D icon, Texture2D flower, int height, bool rounded)
        {
            var width = Mathf.RoundToInt((float)flower.width * height / flower.height);
            var pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    var u = (x + 0.5f - (Size - width) / 2) / width;
                    var v = (y + 0.5f - (Size - height) / 2) / height;
                    var color = Color.clear;
                    if (u >= 0f && u < 1f && v >= 0f && v < 1f)
                    {
                        color = flower.GetPixelBilinear(u, v);
                    }

                    if (rounded)
                    {
                        var edgeX = Mathf.Max(0f, Mathf.Abs(x + 0.5f - Size / 2f) - 160f);
                        var edgeY = Mathf.Max(0f, Mathf.Abs(y + 0.5f - Size / 2f) - 160f);
                        color = Color.Lerp(Cream, color, color.a);
                        color.a = Mathf.Clamp01(96.5f - new Vector2(edgeX, edgeY).magnitude);
                    }

                    pixels[y * Size + x] = color;
                }
            }

            icon.SetPixels(pixels);
        }
    }
}
