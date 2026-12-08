using UnityEngine;
using UnityEngine.InputSystem;
namespace TreeMates
{
    public sealed class InputCancellation : MonoBehaviour
    {
        [SerializeField] private InputActionReference cancel;
        [SerializeField] private PlacementResolver resolver;
        private InputAction action;
        private void OnEnable()
        {
            if (cancel == null || cancel.action == null) return;
            // Own an independent action lifetime; do not disable the UI module's shared action.
            action = cancel.action.Clone(); action.performed += OnCancel; action.Enable();
        }
        private void OnCancel(InputAction.CallbackContext context) { Cancel(); }
        private void Cancel()
        {
            if (resolver == null) return;
            resolver.GetComponent<GameplayController>()?.CancelPointer();
        }
        private void OnApplicationFocus(bool focused) { if (!focused) Cancel(); }
        private void OnApplicationPause(bool paused) { if (paused) Cancel(); }
        private void OnDisable()
        {
            Cancel();
            if (action != null) { action.performed -= OnCancel; action.Dispose(); action = null; }
        }
    }
}
