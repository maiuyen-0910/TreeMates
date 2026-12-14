using System.Collections.Generic;
using UnityEngine;

namespace TreeMates
{
    internal static class PrototypeArt
    {
        private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        private static readonly Color[] Palette =
        {
            Hex("F4A3A8"), Hex("F7D978"), Hex("9CC8F0"), Hex("C7A8E8"), Hex("F8BC8A")
        };

        internal static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var value);
            return value;
        }

        internal static Color PlantTint(PlantColor color) => Palette[(int)color];

        internal static string Badge(PlantColor color)
        {
            switch (color)
            {
                case PlantColor.Yellow: return "Star";
                case PlantColor.Blue: return "Drop";
                case PlantColor.Purple: return "Heart";
                case PlantColor.Orange: return "Triangle";
                default: return "Circle";
            }
        }

        internal static Sprite Shape(string shape)
        {
            if (Sprites.TryGetValue(shape, out var sprite))
            {
                return sprite;
            }

            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = shape };
            var pixels = new Color[size * size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var point = new Vector2((x + .5f) / size * 2f - 1f, (y + .5f) / size * 2f - 1f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, Coverage(shape, point));
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, true);
            sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, size, 0, SpriteMeshType.FullRect);
            Sprites.Add(shape, sprite);
            return sprite;
        }

        internal static float FlowerDistance(Vector2 point)
        {
            var distance = .65f - point.magnitude;
            for (var i = 0; i < 6; i++)
            {
                var angle = Mathf.PI * (.5f + i / 3f);
                var petal = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * .54f;
                distance = Mathf.Max(distance, .44f - (point - petal).magnitude);
            }
            return distance;
        }

        internal static float Coverage(string shape, Vector2 point)
        {
            var x = Mathf.Abs(point.x);
            var y = point.y;
            switch (shape)
            {
                case "Forbidden":
                    var ring = .96f - point.magnitude;
                    return Mathf.Clamp01(40f * Mathf.Min(ring,
                        Mathf.Max(point.magnitude - .72f, .17f - Mathf.Abs(point.x + y))));
                case "WishMoon":
                    return Mathf.Clamp01(40f * Mathf.Min(.96f - point.magnitude,
                        (point - new Vector2(.43f,.32f)).magnitude - .84f));
                case "WishSun":
                    var angle8 = Mathf.Atan2(y, point.x) * 8f;
                    var ray = Mathf.Min(.98f - point.magnitude, Mathf.Min(point.magnitude - .69f, Mathf.Cos(angle8) - .62f));
                    return Mathf.Clamp01(40f * Mathf.Max(.55f - point.magnitude, ray));
                case "Flower":
                    return Mathf.Clamp01(FlowerDistance(point) * 40f);
                case "Square":
                    return 1f;
                case "Rounded":
                    return Mathf.Clamp01((.22f - new Vector2(Mathf.Max(x - .77f, 0), Mathf.Max(Mathf.Abs(y) - .77f, 0)).magnitude) * 40f);
                case "Canopy":
                    return Mathf.Clamp01(Mathf.Min(y + .10f, .98f - new Vector2(x, (y + .10f) * 1.1f).magnitude) * 40f);
                case "Trapezoid":
                    return Mathf.Clamp01(Mathf.Min(.9f - Mathf.Abs(y), .74f - y * .23f - x) * 40f);
                case "Triangle":
                    return Mathf.Clamp01(Mathf.Min(y + .82f, (.95f - y) * .56f - x) * 40f);
                case "Drop":
                    var width = y > 0 ? (.96f - y) * .76f : Mathf.Sqrt(Mathf.Max(0, .76f * .76f - y * y));
                    return Mathf.Clamp01(Mathf.Min(width - x, y + .76f) * 40f);
                case "Heart":
                    if (y < 0)
                    {
                        return Mathf.Clamp01(((y + .9f) * 1.03f - x) * 40f);
                    }
                    return Mathf.Clamp01((.49f - new Vector2(x - .42f, y - .30f).magnitude) * 40f);
                case "Star":
                    var sector = Mathf.PI * .2f;
                    var angle = Mathf.Repeat(Mathf.Atan2(point.x, point.y), sector * 2f);
                    angle = Mathf.Min(angle, sector * 2f - angle);
                    var corner = new Vector2(Mathf.Sin(sector), Mathf.Cos(sector)) * .46f;
                    var edge = corner - Vector2.up * .97f;
                    var radial = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * point.magnitude;
                    return Mathf.Clamp01((edge.y * radial.x - edge.x * (radial.y - .97f)) * 75f);
                case "Ring":
                    return Mathf.Clamp01(Mathf.Min(.97f - point.magnitude, point.magnitude - .68f) * 40f);
                case "Soft":
                    // A glow dot that fades out towards its edge (pollen, fireflies).
                    var glow = Mathf.Clamp01(1f - point.magnitude);
                    return glow * glow;
                default:
                    return Mathf.Clamp01((.98f - point.magnitude) * 40f);
            }
        }

        internal static SpriteRenderer Part(Transform parent, string name, string shape, Color color,
            Vector2 position, Vector2 size, int order)
        {
            return Part(parent, name, Shape(shape), color, position, size, order);
        }

        internal static SpriteRenderer Part(Transform parent, string name, Sprite sprite, Color color,
            Vector2 position, Vector2 size, int order)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent, false);
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            renderer.transform.localPosition = position;
            if (sprite.border.sqrMagnitude > 0f || Sprites.ContainsValue(sprite))
            {
                // Procedural parts are drawing primitives with explicitly authored dimensions.
                renderer.drawMode = SpriteDrawMode.Sliced;
                renderer.size = size;
            }
            else
            {
                var scale = Mathf.Min(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y);
                renderer.transform.localScale = Vector3.one * scale;
            }
            return renderer;
        }

        internal static SpriteRenderer Stroke(Transform parent, Color color, Vector2 start, Vector2 end,
            float thickness, int order)
        {
            var delta = end - start;
            var renderer = Part(parent, "Stroke", "Rounded", color, (start + end) * .5f,
                new Vector2(delta.magnitude + thickness * .5f, thickness), order);
            renderer.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            return renderer;
        }
    }
}
