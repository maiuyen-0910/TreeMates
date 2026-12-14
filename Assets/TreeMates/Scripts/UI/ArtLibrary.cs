using System;
using System.Collections.Generic;
using UnityEngine;

namespace TreeMates
{
    public static class ArtLibrary
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private static Sprite progressFill;
        private static readonly string[] PlantNames = { "pink", "yellow", "blue", "purple", "orange" };

        internal static string SoilPath(SoilState soil) => soil == SoilState.Wet ? "Pots/soil_wet" : "Pots/soil_dry";

        /// <summary>Loads an approved sprite or returns a procedural fallback.</summary>
        public static Sprite Load(string name, Func<Sprite> fallback = null)
        {
            return Find(name) ?? fallback?.Invoke() ?? PrototypeArt.Shape("Square");
        }

        internal static bool PlaceApprovedArtwork(Transform parent, string name, string asset, Vector2 position, Vector2 size)
        {
            var sprite = Find("FigmaUI/ApprovedReplacements/" + asset, false);
            if (!sprite)
            {
                return false;
            }

            TreeMatesArt.Picture(parent, name, "", position, size).sprite = sprite;
            return true;
        }

        internal static Sprite Find(string name, bool warnIfMissing = true)
        {
            if (!Cache.TryGetValue(name, out var sprite))
            {
                sprite = FigmaUiArt.Find(name) ?? Resources.Load<Sprite>("Art/" + name);
                Cache.Add(name, sprite);
                if (!sprite && warnIfMissing)
                {
                    Debug.LogWarning("Missing Tree Mate art: Resources/Art/" + name);
                }
            }

            return sprite;
        }

        internal static Sprite Plant(PlantColor color, int tier = 1, bool colorShapes = true)
        {
            var path = "Plants/" + PlantNames[(int)color] + (tier > 1 ? "_t" + tier : "");
            return colorShapes ? Find(path) : Find(path + "_plain", warnIfMissing: false) ?? Find(path);
        }

        internal static string EffectPath(int tier, int particle = 0)
        {
            if (tier == 2)
            {
                return "Effects/petal";
            }
            return tier == 3 && particle == 0 ? "Effects/rainbow" : "Effects/heart";
        }

        internal static Sprite ProgressFill()
        {
            if (!progressFill)
            {
                var source = Find("Widgets/progress_full");
                var rect = source.rect;
                // The approved example contains a filled left segment and an empty right segment.
                rect.width *= .68f;
                progressFill = Sprite.Create(source.texture, rect, new Vector2(.5f, .5f), source.pixelsPerUnit,
                    0, SpriteMeshType.FullRect, source.border);
            }
            return progressFill;
        }

        internal static int CurrentChapter()
        {
            var catalog = Resources.Load<LevelCatalog>("GameCatalog");
            if (!catalog)
            {
                return 1;
            }

            using (var progress = new LevelProgressService(catalog, null))
            {
                for (var i = catalog.chapters.Length - 1; i >= 0; i--)
                {
                    if (progress.IsChapterUnlockedByProgress(catalog.chapters[i].index))
                    {
                        return catalog.chapters[i].index;
                    }
                }
            }

            return 1;
        }

        internal static Sprite Background(int chapter)
        {
            return Find("Backgrounds/chapter" + Mathf.Clamp(chapter, 1, 5));
        }
    }
}
