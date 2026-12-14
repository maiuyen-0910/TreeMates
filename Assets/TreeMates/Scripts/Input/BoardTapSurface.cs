using UnityEngine;
using UnityEngine.EventSystems;

namespace TreeMates
{
    public sealed class BoardTapSurface : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IScrollHandler
    {
        internal GameplayController Controller { private get; set; }
        private bool draggingTray;

        /// <summary>Starts a swipe when it originates on the tray.</summary>
        public void OnBeginDrag(PointerEventData data)
        {
            draggingTray = OnTray(data.pressPosition);
        }

        /// <summary>Scrolls the tray under a horizontal swipe.</summary>
        public void OnDrag(PointerEventData data)
        {
            if (draggingTray)
            {
                Controller.ScrollTray(data.delta.x);
            }
        }

        /// <summary>Scrolls the tray using a mouse wheel or trackpad.</summary>
        public void OnScroll(PointerEventData data)
        {
            if (OnTray(data.position))
            {
                Controller.ScrollTray(data.scrollDelta);
            }
        }

        private bool OnTray(Vector2 screen)
        {
            if (!Controller || !Controller.WorldCamera || !Controller.CanScrollTray)
            {
                return false;
            }
            var ray = Controller.WorldCamera.ScreenPointToRay(screen);
            return new Plane(Vector3.forward, Vector3.zero).Raycast(ray, out var distance) &&
                Controller.IsTrayDrop(ray.GetPoint(distance));
        }

        /// <summary>Handles taps on the tray or empty space behind all pieces.</summary>
        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || !Controller || !Controller.WorldCamera)
            {
                return;
            }

            var ray = Controller.WorldCamera.ScreenPointToRay(eventData.position);
            if (new Plane(Vector3.forward, Vector3.zero).Raycast(ray, out var distance))
            {
                Controller.TapBackground(ray.GetPoint(distance));
            }
        }
    }
}
