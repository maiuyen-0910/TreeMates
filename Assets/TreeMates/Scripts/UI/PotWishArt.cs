using UnityEngine;

namespace TreeMates
{
    internal static class PotWishArt
    {
        internal const float GlowScale = 1.16f;
        internal static readonly Color GlowColor = PrototypeArt.Hex("FFE36A");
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
    }
}
