using UnityEngine;

namespace TreeMates
{
    internal static class RelationshipIcon
    {
        internal static RectTransform Ui(Transform parent, string name, PlantNeedType type, PlantColor color,
            Vector2 at, float size)
        {
            var root = UiSkin.Rect(parent, name, at, Vector2.one * size);
            var dot = TreeMatesArt.Picture(root, "Color", "", Vector2.zero, Vector2.one * size);
            dot.sprite = PrototypeArt.Shape("Circle");
            dot.color = PrototypeArt.PlantTint(color);
            var badge = TreeMatesArt.Picture(root, "Relationship", "", new Vector2(-.41f,.33f) * size,
                Vector2.one * (.45f * size));
            var avoid = type == PlantNeedType.Avoid;
            badge.sprite = avoid ? PrototypeArt.Shape("Forbidden") : ArtLibrary.Load("Needs/near");
            badge.color = avoid ? PrototypeArt.Hex("DB332D") : Color.white;
            return root;
        }
    }
}
