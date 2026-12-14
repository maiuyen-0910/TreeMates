using UnityEngine;

namespace TreeMates
{
    /// <summary>Loads the complete 1080x1920 Figma screen references bundled with the project.</summary>
    internal static class FigmaScreenArt
    {
        private const string ResourceRoot = "Art/FigmaScreens/";

        internal static Sprite Load(string screenId)
        {
            return string.IsNullOrEmpty(screenId) ? null : Resources.Load<Sprite>(ResourceRoot + screenId);
        }

        internal static Sprite[] LoadAll()
        {
            return Resources.LoadAll<Sprite>(ResourceRoot);
        }
    }
}
