using UnityEngine;
using UnityEngine.UI;

namespace TreeMates
{
    internal sealed class CampaignCanvas : MonoBehaviour
    {
        internal RectTransform Root { get; private set; }
        private Rect previousArea;
        private Vector2Int previousScreen;
        private Image background;

        internal static CampaignCanvas Create(string name, int order = 0)
        {
            var host = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            var canvas = host.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var layout = host.AddComponent<CampaignCanvas>();
            layout.Root = UiSkin.Rect(host.transform, "SafeArea", Vector2.zero, new Vector2(1080, 1920));
            layout.Fit();
            return layout;
        }

        private void LateUpdate()
        {
            if (PortraitViewport.SafeArea != previousArea || previousScreen != PortraitViewport.Size)
            {
                Fit();
            }
        }

        internal void Cover(Image image)
        {
            background = image;
            image.raycastTarget = true;
            if (!image.GetComponent<TapAudio>())
            {
                image.gameObject.AddComponent<TapAudio>();
            }
            FitBackground();
        }

        private void FitBackground()
        {
            if (!background || !background.sprite)
            {
                return;
            }

            var source = background.sprite.rect.size;
            var output = PortraitViewport.Size;
            var scale = Mathf.Max(output.x / source.x, output.y / source.y);
            background.rectTransform.sizeDelta = source * scale;
        }

        private void Fit()
        {
            previousScreen = PortraitViewport.Size;
            previousArea = PortraitViewport.SafeArea;
            var screen = (Vector2)PortraitViewport.Size;
            Root.anchoredPosition = previousArea.center - screen * .5f;
            var scale = PortraitViewport.FitScale(previousArea);
            Root.localScale = Vector3.one * scale;
            FitBackground();
        }
    }
}
