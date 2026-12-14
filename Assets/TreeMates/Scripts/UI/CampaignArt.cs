using System;
using System.Collections.Generic;
using UnityEngine;

namespace TreeMates
{
    internal static class CampaignArt
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private static readonly Color Leaf = PrototypeArt.Hex("7DB65F");
        private static readonly Color Clay = PrototypeArt.Hex("B7744F");
        private static readonly Color DarkClay = PrototypeArt.Hex("8A5236");
        private static readonly Color Wood = PrototypeArt.Hex("E3B685");

        internal static Sprite Icon(string icon)
        {
            return ApprovedIcon(icon) ?? FallbackIcon(icon);
        }

        internal static Sprite FallbackIcon(string icon)
        {
            return TreeMatesArt.LoadCampaignSprite("Icon/" + icon) ??
                Paint("Icon/" + icon, p => IconColor(icon, p));
        }

        internal static Sprite ApprovedIcon(string icon)
        {
            switch (icon)
            {
                case "PinkFlower": return ArtLibrary.Plant(PlantColor.Red);
                case "BlueFlower": return ArtLibrary.Plant(PlantColor.Blue);
                case "Happy": return ArtLibrary.Plant(PlantColor.Yellow);
                case "Sad": return ArtLibrary.Plant(PlantColor.Orange);
                case "Npc": return ArtLibrary.Find("Characters/co_lua");
                case "Pot":
                case "LockedPot": return ArtLibrary.Find("Pots/empty");
                case "Shop": return ArtLibrary.Find("Navigation/icon_nav_stall");
                case "PlantBook": return ArtLibrary.Find("Navigation/icon_nav_collection");
                case "Journal": return ArtLibrary.Find("Navigation/icon_nav_journal");
                case "Book": return ArtLibrary.Find("Widgets/journal");
                case "Star": return ArtLibrary.Find("Icons/star_full");
                case "EmptyStar": return ArtLibrary.Find("Icons/star_empty");
                case "Unlocked": return ArtLibrary.Find("Icons/unlock");
                case "Gear": return ArtLibrary.Find("Icons/settings");
                // GDD 2.7: +3 moves uses the hourglass like the other round buttons; "+3 lượt" is its caption.
                case "Moves": return ArtLibrary.Find("Icons/hourglass");
                case "Pause":
                case "Restart":
                case "Hint":
                case "Back":
                case "Play":
                case "Map":
                case "Lock":
                case "Seed": return ArtLibrary.Find("Icons/" + icon.ToLowerInvariant());
                default: return null;
            }
        }

        internal static Sprite Scene(int chapter, Color ground, bool night = false)
        {
            var wall = PrototypeArt.Hex(night ? "494767" : "FFF2DC");
            var floor = night ? PrototypeArt.Hex("635475") : Color.Lerp(PrototypeArt.Hex("E7BC94"), ground, .18f);
            return Paint("Scene/" + chapter + "/" + (Color32)ground + "/" + night,
                p => SceneColor(wall, floor, p), 288, 512);
        }

        // One trail strip per distinct spacing, shared by all five maps.
        internal static Sprite MapLink(int length, int width, Color sand)
        {
            var edge = Color.Lerp(UiSkin.Ink, sand, .19f);
            var rim = Color.Lerp(sand, Color.white, .45f);
            var shadow = Color.Lerp(sand, edge, .27f);
            var key = $"Map/Link/{length}/{width}/{(Color32)sand}";
            return Paint(key, p =>
            {
                var y = Mathf.Abs(p.y);
                var fill = Color.Lerp(sand, rim, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.58f, .73f, y)));
                fill = Color.Lerp(fill, shadow, Mathf.InverseLerp(.72f, .86f, y));
                var steps = Mathf.Round(length / (width * .7f));
                var dot = new Vector2((Mathf.Repeat(p.x * steps * .5f + .5f, 1f) - .5f) * 1.4f, p.y);
                fill = Color.Lerp(fill, rim, Mathf.InverseLerp(.23f, .16f, dot.magnitude));
                return Color.Lerp(fill, edge, Mathf.InverseLerp(.84f, .9f, y));
            }, length, width);
        }

        internal static Sprite Tray => ArtLibrary.Load("Widgets/tray", () => UiSkin.FrameSprite(Wood, 36));

        private static Sprite Paint(string key, Func<Vector2, Color> paint, int width = 128, int? height = null)
        {
            if (Cache.TryGetValue(key, out var sprite))
            {
                return sprite;
            }

            var rows = height ?? width;
            var texture = new Texture2D(width, rows, TextureFormat.RGBA32, false);
            var pixels = new Color32[width * rows];
            for (var y = 0; y < rows; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var point = new Vector2((x + .5f) / width, (y + .5f) / rows) * 2f - Vector2.one;
                    pixels[y * width + x] = paint(point);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            sprite = Sprite.Create(texture, new Rect(0, 0, width, rows), Vector2.one * .5f);
            Cache.Add(key, sprite);
            return sprite;
        }

        private static float Disk(Vector2 p, float x, float y, float w, float h) =>
            1f - new Vector2((p.x - x) / w, (p.y - y) / h).magnitude;

        private static float Box(Vector2 p, float x, float y, float w, float h) =>
            Mathf.Min(w - Mathf.Abs(p.x - x), h - Mathf.Abs(p.y - y));

        private static Color Edge(float d, Color fill, float thickness = .065f)
        {
            var color = Color.Lerp(UiSkin.Ink, fill, Mathf.Clamp01((d - thickness) * 110f));
            color.a = Mathf.Clamp01(d * 110f);
            return color;
        }

        private static Color Pot(Vector2 p, bool locked)
        {
            var body = Mathf.Min(.63f - Mathf.Abs(p.y + .35f), .64f + p.y * .24f - Mathf.Abs(p.x));
            var rim = Box(p, 0, -.06f, .71f, .14f);
            var left = Disk(p, -.21f, .47f, .33f, .18f);
            var right = Disk(p, .25f, .58f, .35f, .21f);
            var stem = Box(p, .02f, .29f, .06f, .37f);
            var dirt = Disk(p, 0, .06f, .68f, .15f);
            if (dirt > 0)
            {
                return Edge(dirt, DarkClay);
            }
            if (rim > 0)
            {
                return Edge(rim, locked ? UiSkin.Gray : PrototypeArt.Hex("C98B66"));
            }
            if (body > 0)
            {
                return Edge(body, locked ? Color.gray : Clay);
            }
            return Edge(Mathf.Max(stem, Mathf.Max(right, left)), locked ? UiSkin.Gray : Leaf);
        }

        private static Color Flower(Vector2 p, PlantColor color, bool sad)
        {
            var petals = PrototypeArt.PlantTint(color);
            var badgePoint = new Vector2(p.x, p.y - .73f);
            var badge = PrototypeArt.Coverage(PrototypeArt.Badge(color), badgePoint / .17f);
            if (badge > 0f)
            {
                var fill = PrototypeArt.Coverage(PrototypeArt.Badge(color), badgePoint / .125f);
                return Color.Lerp(UiSkin.Ink, Color.Lerp(petals, Color.white, .37f), fill);
            }

            var head = PrototypeArt.FlowerDistance(new Vector2(p.x / .70f, (p.y - .22f) / .55f));
            if (head > 0f)
            {
                var side = Mathf.Sign(p.x);
                var eyes = Disk(p, side * .18f, .27f, .06f, .083f);
                var mouth = Disk(p, 0, sad ? .09f : .135f, .09f, .061f);
                var cheeks = Disk(p, side * .29f, .15f, .09f, .049f);
                if (Mathf.Max(eyes, mouth) > 0)
                {
                    return UiSkin.Ink;
                }
                if (cheeks > 0)
                {
                    return PrototypeArt.Hex("EE8F9B");
                }
                return Edge(head, petals);
            }

            return Pot(new Vector2(p.x * 1.65f, (p.y + .54f) * 2.6f - .43f), false);
        }

        private static Color IconColor(string icon, Vector2 p)
        {
            var x = Mathf.Abs(p.x);
            var y = p.y;
            switch (icon)
            {
                case "Pot": return Pot(p, false);
                case "LockedPot": return Pot(p, true);
                case "Happy": return Flower(p, PlantColor.Yellow, false);
                case "Sad": return Flower(p, PlantColor.Orange, true);
                case "BlueFlower": return Flower(p, PlantColor.Blue, false);
                case "PinkFlower": return Flower(p, PlantColor.Red, false);
                case "Npc":
                    var hat = Mathf.Max(Disk(p, 0, .56f, .66f, .13f), Disk(p, 0, .66f, .43f, .26f));
                    if (hat > 0)
                    {
                        return Edge(hat, UiSkin.Gold);
                    }
                    var head = Disk(p, 0, .27f, .41f, .36f);
                    if (head > 0)
                    {
                        if (Disk(p, Mathf.Sign(p.x) * .13f, .30f, .04f, .055f) > 0)
                        {
                            return UiSkin.Ink;
                        }
                        if (Disk(p, 0, .16f, .07f, .055f) > 0)
                        {
                            return UiSkin.Ink;
                        }
                        return Edge(head, PrototypeArt.Hex("FFD4A8"));
                    }
                    return Edge(Disk(p, 0, -.53f, .58f, .63f), Leaf);
                case "Star":
                case "EmptyStar":
                    var angle = Mathf.Abs(Mathf.DeltaAngle(0, Mathf.Atan2(p.x, p.y) * Mathf.Rad2Deg)) % 72f;
                    angle = Mathf.Min(angle, 72f - angle) * Mathf.Deg2Rad;
                    var starRadius = .93f / (Mathf.Cos(angle) + 1.92f * Mathf.Sin(angle));
                    return Edge(starRadius - p.magnitude, icon == "Star" ? UiSkin.Gold : UiSkin.Cream);
                case "Seed":
                    return Edge(Mathf.Max(Box(p, 0, -.28f, .075f, .51f),
                        Mathf.Max(Disk(p, -.38f, .35f, .43f, .27f), Disk(p, .38f, .49f, .43f, .29f))), Leaf);
                case "Bag":
                    return Edge(Mathf.Max(Disk(p, 0, -.21f, .79f, .59f), Box(p, 0, .39f, .46f, .16f)), UiSkin.Orange);
                case "Lock":
                case "Unlocked":
                    var shackleX = icon == "Unlocked" ? .27f : 0f;
                    var ring = Mathf.Min(Disk(p, shackleX, .31f, .43f, .58f),
                        -Disk(p, shackleX, .31f, .28f, .41f));
                    var body = Box(p, 0, -.24f, .62f, .46f);
                    if (Disk(p, 0, -.22f, .10f, .15f) > 0)
                    {
                        return UiSkin.Ink;
                    }
                    return Edge(Mathf.Max(body, ring), UiSkin.Gold);
                case "Moon":
                    return Edge(Mathf.Min(Disk(p, 0, 0, .88f, .88f), -Disk(p, .43f, .44f, .71f, .73f)), UiSkin.Gold);
                case "Crown":
                    return Edge(Mathf.Min(.72f - x, Mathf.Min(y + .54f, .40f - y + .22f * Mathf.Cos(p.x * 8f))), UiSkin.Gold);
                case "Arrow":
                    return Edge(Mathf.Max(Box(p, 0, .30f, .24f, .48f),
                        Mathf.Min(y + .85f, Mathf.Min(.04f - y, (y + .85f) * .83f - x))), UiSkin.Orange);
                case "Back":
                    return Edge(Mathf.Max(Box(p, .22f, 0, .54f, .17f),
                        Mathf.Min(p.x + .85f, Mathf.Min(.08f - p.x, (p.x + .85f) * .78f - Mathf.Abs(y)))), UiSkin.Orange);
                case "Leaf":
                    var leaf = Mathf.Min(Disk(p, -.05f, .33f, 1.04f, .98f), Disk(p, .05f, -.33f, 1.04f, .98f));
                    return Edge(leaf, Box(p, 0, 0, .68f, .022f) > 0 ? UiSkin.Green : Leaf);
                case "Play":
                    return Edge(Mathf.Min(p.x + .59f, (.79f - p.x) * .61f - Mathf.Abs(y)), Color.white);
                case "Map":
                    var paper = Box(p, 0, 0, .83f, .62f);
                    var fold = Mathf.Abs(x - .29f) < .035f;
                    return Edge(paper, fold ? DarkClay : UiSkin.Gold);
                case "Moves":
                    return Edge(Box(p, 0, 0, .77f, .65f),
                        Box(p, -.25f, 0, .085f, .31f) > 0 || Box(p, -.25f, 0, .29f, .085f) > 0
                            ? UiSkin.Cream : Leaf);
                case "Pause":
                    return Edge(Box(new Vector2(x, y), .30f, 0, .14f, .68f), UiSkin.Orange);
                case "Hint":
                    return Edge(Mathf.Max(Disk(p, 0, .29f, .61f, .57f), Box(p, 0, -.46f, .23f, .27f)), UiSkin.Gold);
                case "Restart":
                    var arc = Mathf.Min(Disk(p, 0, 0, .77f, .77f), -Disk(p, 0, 0, .52f, .52f));
                    return Edge(Mathf.Max(Mathf.Min(arc, p.x + .13f - y), Box(p, -.41f, .43f, .24f, .16f)), UiSkin.Orange);
                case "Shop":
                    var awning = Box(p, 0, .42f, .84f, .22f);
                    if (awning > 0)
                    {
                        return Edge(awning, Mathf.FloorToInt((p.x + 1f) * 3f) % 2 == 0 ? Leaf : UiSkin.Cream);
                    }
                    return Edge(Box(p, 0, -.14f, .67f, .50f), Wood);
                case "Book":
                case "Journal":
                    return Edge(Mathf.Max(Box(p, -.39f, 0, .40f, .67f), Box(p, .39f, 0, .40f, .67f)),
                        icon == "Book" ? Leaf : Wood);
                case "Gear":
                    var teeth = .74f + Mathf.Cos(Mathf.Atan2(y, p.x) * 8) * .12f;
                    return Edge(Mathf.Min(teeth - p.magnitude, p.magnitude - .29f), UiSkin.Orange);
                default:
                    return Edge(Disk(p, 0, 0, .72f, .72f), UiSkin.Orange);
            }
        }

        private static Color SceneColor(Color wall, Color floor, Vector2 p)
        {
            var floorWeight = 1f - Mathf.SmoothStep(0f, 1f, (p.y - .18f) / .025f);
            var seam = 1f - Mathf.SmoothStep(0f, .045f, Mathf.Abs(Mathf.Repeat((p.y + 1f) * 6f, 1f) - .5f));
            var boards = Color.Lerp(floor, UiSkin.Ink, seam * .07f);
            return Color.Lerp(wall, boards, floorWeight);
        }
    }
}
