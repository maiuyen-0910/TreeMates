using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TreeMates
{
    /// <summary>Ticks while the player drags or wheels a scroll list.</summary>
    [RequireComponent(typeof(ScrollRect))]
    public sealed class ScrollAudio : MonoBehaviour, IBeginDragHandler, IEndDragHandler, IScrollHandler
    {
        private ScrollRect scroll;
        private Vector2 lastPosition;
        private bool dragging;
        private float armedUntil = float.NegativeInfinity;

        private void OnEnable()
        {
            scroll = GetComponent<ScrollRect>();
            scroll.onValueChanged.AddListener(Moved);
        }

        private void OnDisable()
        {
            if (scroll)
            {
                scroll.onValueChanged.RemoveListener(Moved);
            }
            dragging = false;
            armedUntil = float.NegativeInfinity;
        }

        /// <summary>Starts ticking for a drag, with one tick right away.</summary>
        public void OnBeginDrag(PointerEventData data)
        {
            dragging = true;
            Arm();
        }

        /// <summary>Allows a final, short audio window while the list settles.</summary>
        public void OnEndDrag(PointerEventData data)
        {
            dragging = false;
            armedUntil = Time.unscaledTime + GameTuning.Current.scrollTickWindow;
        }

        /// <summary>Starts ticking for a mouse wheel or trackpad.</summary>
        public void OnScroll(PointerEventData data) => Arm();

        private void Arm()
        {
            if (!scroll.content)
            {
                return;
            }
            armedUntil = Time.unscaledTime + GameTuning.Current.scrollTickWindow;
            lastPosition = scroll.content.anchoredPosition;
            GameAudio.Instance?.Tick(AudioEvents.U_scroll, .12f);
        }

        private void Moved(Vector2 position)
        {
            // Programmatic jumps to the current chapter stay silent.
            if ((!dragging && Time.unscaledTime > armedUntil) || !scroll.content)
            {
                return;
            }

            var current = scroll.content.anchoredPosition;
            if (Vector2.Distance(current, lastPosition) >= GameTuning.Current.scrollTickDistance)
            {
                lastPosition = current;
                GameAudio.Instance?.Tick(AudioEvents.U_scroll, .12f);
            }
        }
    }
}
