using UnityEngine;
using UnityEngine.UI;

namespace TreeMates
{
    internal static class CampaignLayout
    {
        internal static readonly Vector2 ReferenceSize = new Vector2(1080f, 1920f);
        internal const float Margin = 32f;
        internal const float Gap = 16f;
        internal const int TouchSize = 120;
        internal const int ActionSize = 170;
        internal const int MenuActionSize = 208;
        internal const float PrimaryHeight = 150f;
        internal const float ContentWidth = 1080f - 2f * Margin;

        internal static void Anchor(RectTransform rect, Vector2 anchor, Vector2 offset)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = offset;
        }

        internal static RectTransform TopBar(RectTransform root, string name)
        {
            var bar = UiSkin.Rect(root, name, Vector2.zero, new Vector2(ContentWidth, TouchSize));
            Anchor(bar, new Vector2(.5f, 1f), Vector2.down * (Margin + TouchSize * .5f));
            return bar;
        }

        internal static void SpaceEvenly(RectTransform child, int index, int count)
        {
            Anchor(child, new Vector2((index + .5f) / count, .5f), Vector2.zero);
        }

        internal static ScrollRect VerticalScroll(RectTransform parent, string name, string contentName, float height)
        {
            var image = UiSkin.Image(parent, name, "", Vector2.zero, Vector2.zero, Color.clear);
            var viewport = image.rectTransform;
            UiSkin.Stretch(viewport);
            viewport.offsetMin = new Vector2(Margin, Margin);
            viewport.offsetMax = new Vector2(-Margin, -Margin - TouchSize - Gap);
            image.raycastTarget = true;
            image.gameObject.AddComponent<RectMask2D>();
            var scroll = image.gameObject.AddComponent<ScrollRect>();
            image.gameObject.AddComponent<ScrollAudio>();
            var content = UiSkin.Rect(viewport, contentName, Vector2.zero, new Vector2(ContentWidth, height));
            content.pivot = new Vector2(.5f, 1f);
            Anchor(content, new Vector2(.5f, 1f), Vector2.zero);
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.inertia = !GameTuning.Current.reduceUiMotion;
            scroll.scrollSensitivity = TouchSize;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            return scroll;
        }
    }
}
