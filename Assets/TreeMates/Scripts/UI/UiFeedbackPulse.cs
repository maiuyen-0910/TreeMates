using UnityEngine;

namespace TreeMates
{
    /// <summary>A retriggerable visual pulse with no coroutine or persistent animation state.</summary>
    [DisallowMultipleComponent]
    internal sealed class UiFeedbackPulse : MonoBehaviour
    {
        private Vector3 rest;
        private float elapsed;
        private float duration;

        internal static void Play(Transform target)
        {
            if (!target || !target.gameObject.activeInHierarchy || GameTuning.Current.reduceUiMotion)
            {
                return;
            }
            var pulse = target.GetComponent<UiFeedbackPulse>();
            if (!pulse)
            {
                pulse = target.gameObject.AddComponent<UiFeedbackPulse>();
            }
            if (!pulse.enabled || pulse.duration <= 0f)
            {
                pulse.rest = target.localScale;
            }
            pulse.elapsed = 0f;
            pulse.duration = Mathf.Max(.01f, GameTuning.Current.feedbackPulseSeconds);
            pulse.enabled = true;
        }

        private void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            if (elapsed >= duration || GameTuning.Current.reduceUiMotion)
            {
                enabled = false;
                return;
            }
            var peak = Mathf.Sin(Mathf.PI * (elapsed / duration));
            transform.localScale = rest * Mathf.LerpUnclamped(1f, GameTuning.Current.feedbackPulseScale, peak);
        }

        private void OnDisable()
        {
            if (duration > 0f)
            {
                transform.localScale = rest;
                duration = 0f;
            }
        }
    }
}
