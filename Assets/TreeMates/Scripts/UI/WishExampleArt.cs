using System;
using UnityEngine;

namespace TreeMates
{
    /// <summary>
    /// Picture-only wish explanation (GDD 4, "Popup Ước muốn"): the wish icon as in the bubble, then a
    /// green card where the middle plant smiles (wish met) and a pink card where it cries (wish not met).
    /// No sentence describes the wish. Layout numbers come from GameTuning.
    /// </summary>
    internal static class WishExampleArt
    {
        private const float PotWidth = .88f;

        /// <summary>Builds the "Ước muốn" panel with its title; the caller adds the content and button.</summary>
        internal static RectTransform Panel(Transform parent)
        {
            var panel = UiSkin.Frame(parent, "WishPanel", "Popup/Frame", new Vector2(0, -35),
                new Vector2(918, 1130), UiSkin.Cream).rectTransform;
            var title = UiSkin.Frame(panel, "WishTitlePill", "Popup/Title/Wish", new Vector2(0, 552),
                new Vector2(618, 164), PrototypeArt.Hex("C5E99F")).rectTransform;
            UiSkin.FramedLabel(title, "Title", Strings.Get("wishTitle"), Vector2.zero, new Vector2(574, 146), 78);
            return panel;
        }

        /// <summary>Opens a self-contained picture popup on top of a page (used by the How to play page).</summary>
        internal static GameObject Open(Transform root, PlantColor color, PlantNeed need, Action closed = null)
        {
            var overlay = UiSkin.Image(root, "WishExamplePopup", "", Vector2.zero, Vector2.zero,
                new Color(0f, 0f, 0f, .45f));
            UiSkin.Stretch(overlay.rectTransform);
            overlay.preserveAspect = false;
            overlay.raycastTarget = true;
            // Pages such as How to play draw on their own sorting canvas; stay above all of them.
            var top = 0;
            foreach (var canvas in root.GetComponentsInChildren<Canvas>())
            {
                top = Mathf.Max(top, canvas.sortingOrder);
            }

            var layer = overlay.gameObject.AddComponent<Canvas>();
            layer.overrideSorting = true;
            layer.sortingOrder = top + 10;
            overlay.gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            var panel = Panel(overlay.transform);
            Build(panel, color, need);
            UiSkin.Button(panel, "WishDoneButton", Strings.Get("understood"), new Vector2(0, -435),
                new Vector2(708, 148), UiSkin.Green, () =>
                {
                    UnityEngine.Object.Destroy(overlay.gameObject);
                    closed?.Invoke();
                }, 70);
            return overlay.gameObject;
        }

        /// <summary>Adds the wish icon and the two example cards to a wish panel.</summary>
        internal static RectTransform Build(Transform panel, PlantColor color, PlantNeed need)
        {
            var tuning = GameTuning.Current;
            var root = UiSkin.Rect(panel, "WishIllustration", Vector2.zero, new Vector2(918, 1130));
            WishIcon(root, need, new Vector2(0, tuning.wishIconY), tuning.wishIconSize);
            var half = (tuning.wishCardSize.x + tuning.wishCardGap) * .5f;
            Card(root, "WishGoodCard", color, need, true, new Vector2(-half, tuning.wishCardY));
            Card(root, "WishBadCard", color, need, false, new Vector2(half, tuning.wishCardY));
            return root;
        }

        private static void WishIcon(Transform parent, PlantNeed need, Vector2 at, float size)
        {
            switch (need.type)
            {
                case PlantNeedType.Near:
                case PlantNeedType.Avoid:
                    RelationshipIcon.Ui(parent, "WishIcon", need.type, need.color, at, size);
                    break;
                case PlantNeedType.Soil:
                    Art(parent, "WishIcon", ArtLibrary.SoilPath(need.soil), at, new Vector2(size * 1.6f, size * .85f));
                    break;
                case PlantNeedType.Light:
                    Art(parent, "WishIcon", need.light == LightState.Lit ? "Needs/lit" : "Needs/dark", at, Vector2.one * size);
                    break;
                case PlantNeedType.Alone:
                    Art(parent, "WishIcon", "Needs/alone", at, Vector2.one * size);
                    break;
            }
        }

        private static void Card(Transform parent, string name, PlantColor color, PlantNeed need, bool good, Vector2 at)
        {
            var tuning = GameTuning.Current;
            var card = UiSkin.Frame(parent, name, "Card/Meta", at, tuning.wishCardSize,
                good ? tuning.wishGoodCardColor : tuning.wishBadCardColor).transform;
            var face = good ? "happy" : "cry";
            var example = new Vector2(0, tuning.wishExampleY);
            switch (need.type)
            {
                case PlantNeedType.Soil:
                    var soil = good ? need.soil : need.soil == SoilState.Wet ? SoilState.Dry : SoilState.Wet;
                    SinglePot(card, color, face, example, ArtLibrary.SoilPath(soil), null);
                    break;
                case PlantNeedType.Light:
                    var lit = good == (need.light == LightState.Lit);
                    SinglePot(card, color, face, example, ArtLibrary.SoilPath(SoilState.Dry), lit);
                    break;
                case PlantNeedType.Position:
                    PositionGrid(card, color, face, example, need.position, good);
                    break;
                default:
                    NeighbourGrid(card, color, face, example, need, good);
                    break;
            }

            if (good)
            {
                Art(card, "WishGoodMark", "Icons/check", new Vector2(0, tuning.wishMarkY), Vector2.one * tuning.wishMarkSize);
            }
            else
            {
                Art(card, "WishBadMark", "Needs/avoid", new Vector2(0, tuning.wishMarkY), Vector2.one * (tuning.wishMarkSize * .9f));
            }
        }

        private static void SinglePot(Transform card, PlantColor color, string face, Vector2 at, string soil, bool? lit)
        {
            var unit = GameTuning.Current.wishExampleSize * .62f;
            var dark = lit == false;
            var shade = dark ? new Color(.5f, .5f, .62f) : Color.white;
            var pot = Art(card, "ExamplePot", "Pots/empty", at + new Vector2(0, -.065f * unit), new Vector2(1.08f, .99f) * unit);
            pot.color = shade;
            var dirt = Art(card, "ExampleSoil", soil, at + new Vector2(0, .185f * unit), new Vector2(.76f, .285f) * unit);
            dirt.color = shade;
            Plant(card, "ExamplePlant", color, face, at + new Vector2(0, .55f * unit), unit * .95f);
            if (lit.HasValue)
            {
                Art(card, "ExampleLamp", lit.Value ? "Pots/lamp_on" : "Pots/lamp_off",
                    at + new Vector2(-.62f * unit, .1f * unit), Vector2.one * (unit * .55f));
            }
        }

        private static void PositionGrid(Transform card, PlantColor color, string face, Vector2 at, PositionNeed position,
            bool good)
        {
            var subject = SubjectCell(position, good);
            Grid(card, at, false, (row, column) => Fits(position, row, column));
            Plant(card, "ExamplePlant", color, face, CellCenter(at, subject.x, subject.y), PlantSize());
        }

        private static void NeighbourGrid(Transform card, PlantColor color, string face, Vector2 at, PlantNeed need,
            bool good)
        {
            Grid(card, at, true, null);
            var other = OtherColor(color, need.color);
            var side = new Vector2Int(1, 2);
            var corner = new Vector2Int(0, 2);
            var opposite = new Vector2Int(1, 0);
            switch (need.type)
            {
                case PlantNeedType.Near:
                    Neighbour(card, at, "Wished", need.color, good ? side : corner);
                    break;
                case PlantNeedType.Avoid:
                    Neighbour(card, at, "Wished", need.color, good ? corner : side);
                    if (good)
                    {
                        Neighbour(card, at, "Other", other, side);
                    }
                    break;
                default:
                    Neighbour(card, at, "Other", other, side);
                    if (!good)
                    {
                        Neighbour(card, at, "Second", OtherColor(color, other), opposite);
                    }
                    break;
            }

            Plant(card, "ExamplePlant", color, face, CellCenter(at, 1, 1), PlantSize());
        }

        private static void Neighbour(Transform card, Vector2 at, string name, PlantColor color, Vector2Int cell)
        {
            Plant(card, "Neighbour" + name, color, "waiting", CellCenter(at, cell.x, cell.y), PlantSize());
        }

        private static void Grid(Transform card, Vector2 at, bool fadeCorners, Func<int, int, bool> glow)
        {
            var tuning = GameTuning.Current;
            var pitch = tuning.wishExampleSize / 3f;
            var size = Vector2.one * (pitch * PotWidth);
            var sprite = ArtLibrary.Load("Pots/empty");
            for (var row = 0; row < 3; row++)
            {
                for (var column = 0; column < 3; column++)
                {
                    var center = CellCenter(at, row, column);
                    if (glow != null && glow(row, column))
                    {
                        // Stronger than the in-game glow so it still reads on the pale card.
                        var halo = TreeMatesArt.Picture(card, $"PositionWishGlow_{row}_{column}", "", center,
                            size * tuning.wishExampleGlowScale);
                        halo.sprite = sprite;
                        halo.preserveAspect = true;
                        halo.color = tuning.wishExampleGlowColor;
                        halo.material = PotWishArt.GlowMaterial;
                    }

                    var pot = TreeMatesArt.Picture(card, $"WishPot_{row}_{column}", "", center, size);
                    pot.sprite = sprite;
                    pot.preserveAspect = true;
                    if (fadeCorners && row != 1 && column != 1)
                    {
                        // GDD 4: diagonal pots never count as "next to".
                        pot.color = new Color(1f, 1f, 1f, tuning.neighbourCornerAlpha);
                    }
                }
            }
        }

        private static Vector2 CellCenter(Vector2 at, int row, int column)
        {
            var pitch = GameTuning.Current.wishExampleSize / 3f;
            return at + new Vector2(column - 1, 1 - row) * pitch;
        }

        private static float PlantSize()
        {
            return GameTuning.Current.wishExampleSize / 3f * GameTuning.Current.neighbourPlantScale;
        }

        private static void Plant(Transform parent, string name, PlantColor color, string face, Vector2 potCenter, float size)
        {
            // The flower sits in the pot: its base overlaps the pot rim.
            var item = UiSkin.Rect(parent, name, potCenter + Vector2.up * (size * .2f), Vector2.one * size);
            var colorShapes = PlayerProgress.Shared?.settings.colorShapes ?? true;
            var flower = TreeMatesArt.Picture(item, "Flower", "", Vector2.zero, Vector2.one * size);
            flower.sprite = ArtLibrary.Plant(color, 1, colorShapes);
            flower.preserveAspect = true;
            Art(item, "Face", "Faces/" + face, Vector2.up * (size * .066f), Vector2.one * (size * .34f));
        }

        private static UnityEngine.UI.Image Art(Transform parent, string name, string path, Vector2 at, Vector2 size)
        {
            var image = TreeMatesArt.Picture(parent, name, "", at, size);
            image.sprite = ArtLibrary.Load(path);
            image.preserveAspect = true;
            return image;
        }

        private static PlantColor OtherColor(PlantColor first, PlantColor second)
        {
            foreach (PlantColor color in Enum.GetValues(typeof(PlantColor)))
            {
                if (color != first && color != second)
                {
                    return color;
                }
            }

            return first;
        }

        private static bool Fits(PositionNeed position, int row, int column)
        {
            var center = row == 1 && column == 1;
            switch (position)
            {
                case PositionNeed.Edge: return !center;
                case PositionNeed.Center: return center;
                case PositionNeed.Top: return row == 0;
                case PositionNeed.Bottom: return row == 2;
                default: return false;
            }
        }

        // x = row, y = column of the middle plant in the good / bad example.
        private static Vector2Int SubjectCell(PositionNeed position, bool good)
        {
            switch (position)
            {
                case PositionNeed.Center: return good ? new Vector2Int(1, 1) : new Vector2Int(1, 0);
                case PositionNeed.Top: return good ? new Vector2Int(0, 1) : new Vector2Int(2, 1);
                case PositionNeed.Bottom: return good ? new Vector2Int(2, 1) : new Vector2Int(0, 1);
                default: return good ? new Vector2Int(1, 0) : new Vector2Int(1, 1);
            }
        }
    }
}
