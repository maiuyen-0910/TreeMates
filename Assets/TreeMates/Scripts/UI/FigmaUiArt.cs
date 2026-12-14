using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TreeMates
{
    /// <summary>Loads the imported Figma design-system sprites and applies their Selectable states.</summary>
    internal static class FigmaUiArt
    {
        private const string ResourceRoot = "Art/FigmaUI/";
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>(StringComparer.Ordinal);

        internal static Sprite Find(string logicalPath)
        {
            var resourcePath = ResourcePath(logicalPath);
            if (string.IsNullOrEmpty(resourcePath))
            {
                return null;
            }

            if (!Cache.TryGetValue(resourcePath, out var sprite))
            {
                sprite = Resources.Load<Sprite>(ResourceRoot + resourcePath);
                Cache.Add(resourcePath, sprite);
            }

            return sprite;
        }



        internal static void PrepareFrame(Image image, string skin)
        {
            if (!image || !TryGetStateKey(skin, out var folder, out var baseName))
            {
                return;
            }

            var normal = LoadState(folder, baseName, "normal");
            if (!normal)
            {
                return;
            }

            image.sprite = normal;
            image.type = normal.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            image.preserveAspect = image.type == Image.Type.Simple;

            var marker = image.GetComponent<FigmaUiFrameMarker>();
            if (!marker)
            {
                marker = image.gameObject.AddComponent<FigmaUiFrameMarker>();
            }

            marker.folder = folder;
            marker.baseName = baseName;
        }

        internal static void ApplyButtonState(Button button, Image image)
        {
            if (!button || !image)
            {
                return;
            }

            var marker = image.GetComponent<FigmaUiFrameMarker>();
            if (!marker)
            {
                return;
            }

            var normal = LoadState(marker.folder, marker.baseName, "normal");
            var hover = LoadState(marker.folder, marker.baseName, "hover");
            var pressed = LoadState(marker.folder, marker.baseName, "pressed");
            var selected = LoadState(marker.folder, marker.baseName, "selected");
            var disabled = LoadState(marker.folder, marker.baseName, "disabled");
            if (!normal || (!hover && !pressed && !selected && !disabled))
            {
                return;
            }

            var state = button.spriteState;
            state.highlightedSprite = hover ? hover : normal;
            state.pressedSprite = pressed ? pressed : normal;
            state.selectedSprite = selected ? selected : state.highlightedSprite;
            state.disabledSprite = disabled ? disabled : normal;
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = state;
        }

        private static Sprite LoadState(string folder, string baseName, string state)
        {
            var resourcePath = folder + "/" + baseName + "_" + state;
            if (!Cache.TryGetValue(resourcePath, out var sprite))
            {
                sprite = Resources.Load<Sprite>(ResourceRoot + resourcePath);
                Cache.Add(resourcePath, sprite);
            }

            return sprite;
        }

        private static string ResourcePath(string logicalPath)
        {
            if (string.IsNullOrEmpty(logicalPath))
            {
                return null;
            }

            var path = logicalPath.Replace('\\', '/').Trim('/');
            if (path.StartsWith("Icons/", StringComparison.Ordinal))
            {
                return "Icons/icons_" + path.Substring("Icons/".Length);
            }

            if (path.StartsWith("Needs/", StringComparison.Ordinal))
            {
                return "Needs/needs_" + path.Substring("Needs/".Length);
            }

            if (path == "Widgets/toggle_on")
            {
                return "Controls/control_toggle_on";
            }

            if (path == "Widgets/toggle_off")
            {
                return "Controls/control_toggle_off";
            }

            if (path == "Widgets/progress_empty")
            {
                return "Widgets/widgets_progress_empty_normal";
            }

            if (path == "Widgets/card_locked")
            {
                return "Widgets/widgets_card_disabled";
            }

            if (path.StartsWith("Widgets/", StringComparison.Ordinal))
            {
                var name = path.Substring("Widgets/".Length);
                var supported = name == "card" || name == "counter" || name == "journal" ||
                    name == "nameplate" || name == "speech" || name == "square" || name == "tray";
                return supported ? "Widgets/widgets_" + name + "_normal" : null;
            }

            if (path.StartsWith("Frames/", StringComparison.Ordinal))
            {
                var name = path.Substring("Frames/".Length);
                var supported = name == "badge" || name == "circle" || name == "circle_orange" ||
                    name == "cream" || name == "green" || name == "orange" || name == "pink" ||
                    name == "popup" || name == "title";
                return supported ? "Frames/frames_" + name + "_normal" : null;
            }

            if (path.StartsWith("Navigation/", StringComparison.Ordinal))
            {
                var name = path.Substring("Navigation/".Length);
                return "Navigation/" + (name.StartsWith("icon_", StringComparison.Ordinal) ||
                    name.StartsWith("navigation_", StringComparison.Ordinal) ? name : "icon_" + name);
            }

            if (path.StartsWith("Controls/", StringComparison.Ordinal))
            {
                return "Controls/" + path.Substring("Controls/".Length);
            }

            return null;
        }

        private static bool TryGetStateKey(string skin, out string folder, out string baseName)
        {
            folder = null;
            baseName = null;
            switch (skin)
            {
                case "Button/Primary":
                    folder = "Frames";
                    baseName = "frames_green";
                    break;
                case "Button/Secondary":
                    folder = "Frames";
                    baseName = "frames_cream";
                    break;
                case "Button/Danger":
                    folder = "Frames";
                    baseName = "frames_pink";
                    break;
                case "Button/Purchase":
                case "Control/MovesLow":
                    folder = "Frames";
                    baseName = "frames_orange";
                    break;
                case "Button/Circle":
                case "Button/Icon":
                    folder = "Frames";
                    baseName = "frames_circle";
                    break;
                case "Button/CircleOrange":
                    folder = "Frames";
                    baseName = "frames_circle_orange";
                    break;
                case "Card/Meta":
                case "Card/Chapter":
                case "Card/Resume":
                    folder = "Widgets";
                    baseName = "widgets_card";
                    break;
                case "Card/ActiveChip":
                    folder = "Widgets";
                    baseName = "widgets_nameplate";
                    break;
                case "Card/Gift":
                    folder = "Widgets";
                    baseName = "widgets_square";
                    break;
                default:
                    return false;
            }

            return true;
        }
    }

    internal sealed class FigmaUiFrameMarker : MonoBehaviour
    {
        internal string folder;
        internal string baseName;
    }
}
