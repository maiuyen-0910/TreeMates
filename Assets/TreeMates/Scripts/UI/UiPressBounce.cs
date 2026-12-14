using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TreeMates
{
    /// <summary>
    /// GDD 9 "Nút bấm": the button sinks a little while pressed and springs back when released.
    /// It only touches the scale while animating, so other effects (the reward pop) keep working.
    /// </summary>
    [DisallowMultipleComponent]
    internal sealed class UiPressBounce : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, ISubmitHandler
    {
        private Vector3 restScale = Vector3.one;
        private float amount;
        private float target;
        private bool animating;
        private Button button;
        private int? pointer;
        private float submitUntil;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || pointer.HasValue || !CanAnimate())
            {
                return;
            }
            pointer = eventData.pointerId;
            BeginPress();
        }

        public void OnSubmit(BaseEventData eventData)
        {
            if (!pointer.HasValue && CanAnimate())
            {
                BeginPress();
                submitUntil = Time.unscaledTime + GameTuning.Current.buttonPressSeconds;
            }
        }

        private bool CanAnimate()
        {
            if (!button)
            {
                button = GetComponent<Button>();
            }
            return button && button.IsInteractable() && !GameTuning.Current.reduceUiMotion;
        }

        private void BeginPress()
        {
            if (!animating)
            {
                restScale = transform.localScale;
            }

            target = 1f;
            animating = true;
        }

        public void OnPointerUp(PointerEventData eventData) => Release(eventData);

        public void OnPointerExit(PointerEventData eventData) => Release(eventData);

        private void Release(PointerEventData eventData)
        {
            if (pointer != eventData.pointerId)
            {
                return;
            }
            pointer = null;
            target = 0f;
        }

        private void Update()
        {
            if (!animating)
            {
                return;
            }

            var tuning = GameTuning.Current;
            if (!CanAnimate())
            {
                ResetPose();
                return;
            }
            if (!pointer.HasValue && Time.unscaledTime >= submitUntil)
            {
                target = 0f;
            }
            amount = Mathf.MoveTowards(amount, target, Time.unscaledDeltaTime / Mathf.Max(.01f, tuning.buttonPressSeconds));
            transform.localScale = restScale * Mathf.SmoothStep(1f, tuning.buttonPressScale, amount);
            if (amount <= 0f && target <= 0f)
            {
                transform.localScale = restScale;
                animating = false;
            }
        }

        private void OnDisable() => ResetPose();

        private void ResetPose()
        {
            if (animating)
            {
                transform.localScale = restScale;
            }

            amount = target = 0f;
            pointer = null;
            submitUntil = 0f;
            animating = false;
        }
    }
}
