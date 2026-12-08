using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TreeMates
{
    /// <summary>Ticks while the player drags or wheels a scroll list.</summary>
    [RequireComponent(typeof(ScrollRect))]
    public sealed class ScrollAudio : MonoBehaviour, IBeginDragHandler, IScrollHandler
    {
        private const float Step = 150f;
        private ScrollRect scroll;
        private float lastY;
        private bool armed;

        private void Start()
        {
            scroll = GetComponent<ScrollRect>();
            scroll.onValueChanged.AddListener(Moved);
        }

        /// <summary>Starts ticking for a drag, with one tick right away.</summary>
        public void OnBeginDrag(PointerEventData data) => Arm();

        /// <summary>Starts ticking for a mouse wheel or trackpad.</summary>
        public void OnScroll(PointerEventData data) => Arm();

        private void Arm()
        {
            armed = true;
            var content = GetComponent<ScrollRect>().content;
            lastY = content ? content.anchoredPosition.y : 0f;
            GameAudio.Instance?.Tick(AudioEvents.U_scroll, .12f);
        }

        private void Moved(Vector2 position)
        {
            // Programmatic jumps to the current chapter stay silent.
            if (!armed || !scroll.content)
            {
                return;
            }

            var y = scroll.content.anchoredPosition.y;
            if (Mathf.Abs(y - lastY) >= Step)
            {
                lastY = y;
                GameAudio.Instance?.Tick(AudioEvents.U_scroll);
            }
        }
    }
}
