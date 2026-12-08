using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TreeMates
{
    /// <summary>
    /// Draws the near / avoid wish icon (GDD 4): a plain disc of the wished plant colour inside a ring.
    /// Near = green ring with a small heart on its corner; avoid = red ring with a thin red cross over the
    /// disc, like a "no" road sign, so the colour still shows between the arms. Only the colour matters,
    /// so no colour-shape badge is drawn. Sizes come from GameTuning as fractions of the full icon size.
    /// </summary>
    internal static class RelationshipIcon
    {
        private static readonly Color Ink = PrototypeArt.Hex("5A3E2B");

        private struct Layer
        {
            public string Name;
            public Sprite Sprite;
            public Color Color;
            public Vector2 Offset;
            public Vector2 Size;
            public float Rotation;
        }

        /// <summary>Builds the icon from sprites. fullSize is the icon width in the parent's local units.</summary>
        internal static void World(Transform icon, PlantNeedType type, PlantColor color, float fullSize, int order)
        {
            var layers = Layers(type, color);
            for (var i = 0; i < layers.Count; i++)
            {
                var layer = layers[i];
                var part = PrototypeArt.Part(icon, layer.Name, layer.Sprite, layer.Color, layer.Offset * fullSize,
                    layer.Size * fullSize, order + i);
                part.transform.localRotation = Quaternion.Euler(0f, 0f, layer.Rotation);
            }
        }

        /// <summary>Builds the icon from UI images inside a new rect of the given pixel size.</summary>
        internal static RectTransform Ui(Transform parent, string name, PlantNeedType type, PlantColor color,
            Vector2 at, float size)
        {
            var root = UiSkin.Rect(parent, name, at, Vector2.one * size);
            foreach (var layer in Layers(type, color))
            {
                var image = TreeMatesArt.Picture(root, layer.Name, "", layer.Offset * size, layer.Size * size);
                image.sprite = layer.Sprite;
                image.color = layer.Color;
                var sliced = layer.Sprite.border.sqrMagnitude > 0f;
                image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
                // Square layers keep the art's aspect; the cross arms stretch to their bar size.
                image.preserveAspect = !sliced && Mathf.Approximately(layer.Size.x, layer.Size.y);
                image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, layer.Rotation);
            }

            return root;
        }

        private static List<Layer> Layers(PlantNeedType type, PlantColor color)
        {
            var tuning = GameTuning.Current;
            var near = type == PlantNeedType.Near;
            var circle = PrototypeArt.Shape("Circle");
            var outline = tuning.relationOutline * 2f;
            var layers = new List<Layer>
            {
                // The outer ink line keeps pale ring colours readable on the cream bubble.
                Disc("NeedIcon", circle, Ink, tuning.relationRingSize + outline),
                Disc("RelationRing", circle, near ? tuning.nearRingColor : tuning.avoidRingColor, tuning.relationRingSize),
                Disc("RelationColorLine", circle, Ink, tuning.relationColorSize + outline),
                Disc("RelationColor", circle, PrototypeArt.PlantTint(color), tuning.relationColorSize)
            };

            if (near)
            {
                var heart = Disc("RelationHeart", ArtLibrary.Load("Needs/near", () => PrototypeArt.Shape("Heart")),
                    Color.white, tuning.relationHeartSize);
                heart.Offset = tuning.relationHeartOffset;
                layers.Add(heart);
                return layers;
            }

            // Ink lines first, then the red arms on top, so the cross reads as one outlined shape.
            var rounded = PrototypeArt.Shape("Rounded");
            var length = tuning.relationCrossSize;
            var thickness = tuning.relationCrossThickness;
            foreach (var angle in new[] { 45f, -45f })
            {
                layers.Add(Bar("RelationCrossLine", rounded, Ink, length + outline, thickness + outline, angle));
            }

            foreach (var angle in new[] { 45f, -45f })
            {
                layers.Add(Bar("RelationCross", rounded, tuning.avoidRingColor, length, thickness, angle));
            }

            return layers;
        }

        private static Layer Disc(string name, Sprite sprite, Color color, float size)
        {
            return new Layer { Name = name, Sprite = sprite, Color = color, Size = Vector2.one * size };
        }

        private static Layer Bar(string name, Sprite sprite, Color color, float length, float thickness, float angle)
        {
            return new Layer
            {
                Name = name + (angle > 0f ? "A" : "B"),
                Sprite = sprite,
                Color = color,
                Size = new Vector2(length, thickness),
                Rotation = angle
            };
        }
    }
}
