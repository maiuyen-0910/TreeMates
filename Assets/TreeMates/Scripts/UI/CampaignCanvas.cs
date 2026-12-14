using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace TreeMates
{
    internal sealed class CampaignCanvas : MonoBehaviour
    {
        internal RectTransform Root { get; private set; }
        private Rect previousArea;
        private Vector2Int previousScreen;
        private Image background;
        private Canvas canvas;
        private CanvasScaler scaler;
        private float previousScale;

        internal static CampaignCanvas Create(string name, int order = 0)
        {
            if (!EventSystem.current)
            {
                var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }

            var host = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = host.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var layout = host.AddComponent<CampaignCanvas>();
            layout.canvas = canvas;
            layout.scaler = host.GetComponent<CanvasScaler>();
            layout.scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            layout.scaler.referenceResolution = CampaignLayout.ReferenceSize;
            layout.scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            layout.Root = UiSkin.Rect(host.transform, "SafeArea", Vector2.zero, CampaignLayout.ReferenceSize);
            layout.Fit();
            return layout;
        }

        private void LateUpdate()
        {
            if (PortraitViewport.SafeArea != previousArea || previousScreen != PortraitViewport.Size ||
                !Mathf.Approximately(previousScale, canvas.scaleFactor) ||
                scaler.enabled == PortraitViewport.OutputSize.HasValue)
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
            background.rectTransform.sizeDelta = source * (scale / previousScale);
        }

        private void Fit()
        {
            // Offscreen captures supply virtual pixels independently of the actual Game View.
            scaler.enabled = !PortraitViewport.OutputSize.HasValue;
            previousScale = Mathf.Max(.001f, canvas.scaleFactor);
            previousScreen = PortraitViewport.Size;
            previousArea = PortraitViewport.SafeArea;
            var screen = (Vector2)PortraitViewport.Size;
            Root.anchoredPosition = (previousArea.center - screen * .5f) / previousScale;
            var scale = PortraitViewport.FitScale(previousArea) / previousScale;
            Root.localScale = Vector3.one * scale;
            FitBackground();
        }
    }
}
