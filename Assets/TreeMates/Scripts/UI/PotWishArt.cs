using UnityEngine;

namespace TreeMates
{
    internal static class PotWishArt
    {
        internal const float GlowScale = 1.10f;
        internal static readonly Color GlowColor = PrototypeArt.Hex("FFE9A8");
        private static Material glowMaterial;

        internal static Material GlowMaterial
        {
            get
            {
                if (!glowMaterial)
                {
                    glowMaterial = new Material(Resources.Load<Shader>("PotWishSilhouette"))
                    {
                        hideFlags = HideFlags.HideAndDontSave
                    };
                }

                return glowMaterial;
            }
        }

        internal static void Grid(Transform parent, string name, PositionNeed position, Vector2 center, float width)
        {
            var grid = UiSkin.Rect(parent, name, center, Vector2.one * width);
            var sprite = ArtLibrary.Load("Pots/empty");
            var pitch = width / 3f;
            var size = Vector2.one * pitch * .88f;
            for (var row = 0; row < 3; row++)
            {
                for (var column = 0; column < 3; column++)
                {
                    var at = new Vector2(column - 1, 1 - row) * pitch;
                    if (MatchesExample(position, row, column))
                    {
                        var glow = TreeMatesArt.Picture(grid, $"PositionWishGlow_{row}_{column}", "", at, size * GlowScale);
                        glow.sprite = sprite;
                        glow.preserveAspect = true;
                        glow.color = GlowColor;
                        glow.material = GlowMaterial;
                    }

                    var pot = TreeMatesArt.Picture(grid, $"WishPot_{row}_{column}", "", at, size);
                    pot.sprite = sprite;
                    pot.preserveAspect = true;
                }
            }
        }

        private static bool MatchesExample(PositionNeed position, int row, int column)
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
    }
}
