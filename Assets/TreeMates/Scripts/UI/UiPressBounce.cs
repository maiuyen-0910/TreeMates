using UnityEngine;
using UnityEngine.EventSystems;

namespace TreeMates
{
    /// <summary>
    /// GDD 9 "Nút bấm": the button sinks a little while pressed and springs back when released.
    /// It only touches the scale while animating, so other effects (the reward pop) keep working.
    /// </summary>
    [DisallowMultipleComponent]
    internal sealed class UiPressBounce : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private Vector3 restScale = Vector3.one;
        private float amount;
        private float target;
        private bool animating;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!animating)
            {
                restScale = transform.localScale;
            }

            target = 1f;
            animating = true;
        }

        public void OnPointerUp(PointerEventData eventData) => target = 0f;

        public void OnPointerExit(PointerEventData eventData) => target = 0f;

        private void Update()
        {
            if (!animating)
            {
                return;
            }

            var tuning = GameTuning.Current;
            amount = Mathf.MoveTowards(amount, target, Time.unscaledDeltaTime / Mathf.Max(.01f, tuning.buttonPressSeconds));
            transform.localScale = restScale * Mathf.Lerp(1f, tuning.buttonPressScale, amount);
            if (amount <= 0f && target <= 0f)
            {
                transform.localScale = restScale;
                animating = false;
            }
        }

        private void OnDisable()
        {
            if (animating)
            {
                transform.localScale = restScale;
            }

            amount = target = 0f;
            animating = false;
        }
    }
}
