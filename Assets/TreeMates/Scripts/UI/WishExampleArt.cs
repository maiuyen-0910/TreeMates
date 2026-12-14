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

        internal static void LightIcon(Transform parent, string name, bool lit, Vector2 at, float size)
        {
            var icon = TreeMatesArt.Picture(parent, name, "", at, Vector2.one * size);
            icon.sprite = PrototypeArt.Shape(lit ? "WishSun" : "WishMoon");
            icon.color = PrototypeArt.Hex(lit ? "F69B14" : "535497");
        }

        internal static void SoilIcon(Transform parent, string name, SoilState soil, Vector2 at, float size)
        {
            Art(parent, name, ArtLibrary.SoilPath(soil), at, Vector2.one * size);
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
                    SoilIcon(parent, "WishIcon", need.soil, at, size);
                    break;
                case PlantNeedType.Light:
                    LightIcon(parent, "WishIcon", need.light == LightState.Lit, at, size);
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
                    GlowPot(card, "ExamplePot", example, GameTuning.Current.wishExampleSize * .56f, good);
                    Plant(card, "ExamplePlant", color, face, example + Vector2.up * 75f, 160f);
                    break;
                default:
                    Neighbours(card, color, face, example, need, good);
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

        internal static void GlowPot(Transform parent, string name, Vector2 at, float size, bool lit)
        {
            if (lit)
            {
                var halo = Art(parent, "PotHalo", "Pots/empty", at, Vector2.one * size * PotWishArt.GlowScale);
                halo.material = PotWishArt.GlowMaterial;
                halo.color = PotWishArt.GlowColor;
            }
            Art(parent, name, "Pots/empty", at, Vector2.one * size);
        }

        private static void Neighbours(Transform card, PlantColor color, string face, Vector2 at, PlantNeed need,
            bool good)
        {
            var span = GameTuning.Current.wishExampleSize;
            bool adjacent = good == (need.type == PlantNeedType.Near);
            var left = at + new Vector2(-.24f, adjacent ? -.13f : -.31f) * span;
            var right = at + new Vector2(.24f, adjacent ? -.13f : .12f) * span;
            var lift = Vector2.up * span * .17f;
            GlowPot(card, "ExamplePot", left, span * .4f, false);
            GlowPot(card, "NeighbourPot", right, span * .4f, false);
            Plant(card, "ExamplePlant", color, face, left + lift, span * .42f);
            Plant(card, "NeighbourWished", need.color, "waiting", right + lift, span * .42f);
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

    }
}
