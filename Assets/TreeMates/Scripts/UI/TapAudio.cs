using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TreeMates
{
    /// <summary>Soft feedback for taps on panels and backgrounds that are not controls.</summary>
    public sealed class TapAudio : MonoBehaviour, IPointerClickHandler
    {
        /// <summary>Plays a tick unless a slider already answered the press.</summary>
        public void OnPointerClick(PointerEventData data)
        {
            var hit = data.pointerPressRaycast.gameObject;
            if (!data.dragging && !(hit && hit.GetComponentInParent<Slider>()))
            {
                GameAudio.Instance?.Tick(AudioEvents.U_scroll);
            }
        }
    }
}
