using UnityEngine;

namespace TreeMates
{
    /// <summary>Shares the portrait frame between world and overlay layouts.</summary>
    public static class PortraitViewport
    {
        /// <summary>Supplies a virtual output surface for layout tests and offscreen captures.</summary>
        public static Vector2Int? OutputSize { get; set; }
        /// <summary>Overrides virtual insets for layout verification and offscreen capture.</summary>
        public static Rect? OutputSafeArea { get; set; }

        public static Vector2Int Size => OutputSize ?? new Vector2Int(Screen.width, Screen.height);
        public static Rect SafeArea => OutputSize.HasValue
            ? OutputSafeArea ?? new Rect(Vector2.zero, Size)
            : Screen.safeArea;

        /// <summary>Returns the number of output pixels per design pixel.</summary>
        public static float FitScale(Rect area) =>
            Mathf.Max(.001f, Mathf.Min(area.width / 1080f, area.height / 1920f));
    }
}
