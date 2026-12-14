using UnityEngine;
using UnityEngine.EventSystems;

namespace TreeMates
{
    [RequireComponent(typeof(PlantRuntime))]
    public sealed class PlantDragController : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IInitializePotentialDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
    {
        private const float HoldSeconds = .4f;
        private PlantRuntime plant;
        private Vector3 offset;
        private Vector2 pressedAt;
        private float pressedTime;
        private int? pointerId;
        private bool inspecting;
        private bool scrollingTray;
        private float scrollX;

        private void Awake() => plant = GetComponent<PlantRuntime>();

        /// <summary>Lets the controller distinguish a short tap from a drag.</summary>
        public void OnInitializePotentialDrag(PointerEventData data) => data.useDragThreshold = false;

        /// <summary>Reserves the pointer until the gesture is resolved.</summary>
        public void OnPointerDown(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left || !plant.CanInteract ||
                !Point(data, out var point) || !plant.Board.BeginPlantPress(this))
            {
                return;
            }

            pointerId = data.pointerId;
            pressedAt = data.position;
            pressedTime = Time.unscaledTime;
            scrollingTray = false;
            scrollX = data.position.x;
            offset = transform.position - point;
        }

        private void Update()
        {
            if (pointerId.HasValue && !plant.IsDragging && !inspecting && !scrollingTray &&
                plant.Board.SelectedPlant != plant && Time.unscaledTime - pressedTime >= HoldSeconds)
            {
                inspecting = true;
                plant.Board.ShowInspection(plant);
            }
        }

        /// <summary>Moves the plant only after crossing the drag threshold.</summary>
        public void OnDrag(PointerEventData data)
        {
            if (pointerId != data.pointerId)
            {
                return;
            }

            if (!plant.CanInteract)
            {
                CancelDrag();
                return;
            }

            if (scrollingTray)
            {
                plant.Board.ScrollTray(data.position.x - scrollX);
                scrollX = data.position.x;
                return;
            }

            if (!plant.IsDragging)
            {
                var threshold = EventSystem.current ? EventSystem.current.pixelDragThreshold : 10;
                if ((data.position - pressedAt).sqrMagnitude < threshold * threshold)
                {
                    return;
                }

                var displacement = data.position - pressedAt;
                if (!plant.CurrentSlot && plant.Board.CanScrollTray &&
                    Mathf.Abs(displacement.x) > Mathf.Abs(displacement.y) * 1.25f)
                {
                    EndInspection();
                    scrollingTray = true;
                    scrollX = data.position.x;
                    plant.Board.ScrollTray(displacement.x);
                    return;
                }

                EndInspection();
                plant.Board.ClearSelection();
                if (!plant.Board.Placement.BeginDrag(plant))
                {
                    CancelDrag();
                    return;
                }
            }

            if (Point(data, out var point))
            {
                plant.SetPosition(point + offset);
                plant.Board.PreviewDrop(plant, point);
            }
        }

        /// <summary>Resolves a tap or a drop once.</summary>
        public void OnPointerUp(PointerEventData data) => Release(data);

        /// <summary>Releases the pointer if the event module ends the drag first.</summary>
        public void OnEndDrag(PointerEventData data) => Release(data);

        /// <summary>Scrolls the waiting tray when the pointer is over a waiting plant.</summary>
        public void OnScroll(PointerEventData data)
        {
            if (!plant.CurrentSlot && plant.CanInteract && !plant.IsDragging)
            {
                plant.Board.ScrollTray(data.scrollDelta);
            }
        }

        private void Release(PointerEventData data)
        {
            if (pointerId != data.pointerId || data.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            var held = inspecting || (plant.Board.SelectedPlant != plant && Time.unscaledTime - pressedTime >= HoldSeconds);
            var threshold = EventSystem.current ? EventSystem.current.pixelDragThreshold : 10;
            if (!plant.IsDragging && !scrollingTray && (data.position - pressedAt).sqrMagnitude >= threshold * threshold)
            {
                OnDrag(data);
            }

            if (pointerId != data.pointerId)
            {
                return;
            }

            pointerId = null;
            EndInspection();
            plant.Board.EndPlantPress(this);
            if (plant.IsDragging)
            {
                if (plant.CanInteract && Point(data, out var point))
                {
                    plant.Board.Placement.TryResolve(plant, point);
                }
                else
                {
                    plant.Board.Placement.CancelActiveDrag();
                }
            }
            else if (plant.CanInteract && !held && !scrollingTray)
            {
                plant.Board.TapPlant(plant);
            }
        }

        /// <summary>Cancels both a pending press and an active drag.</summary>
        public void CancelDrag()
        {
            pointerId = null;
            if (plant == null || plant.Board == null)
            {
                return;
            }

            EndInspection();
            plant.Board.EndPlantPress(this);
            if (plant.Board.Placement.ActivePlant == plant)
            {
                plant.Board.Placement.CancelActiveDrag();
            }
        }

        private void EndInspection()
        {
            if (inspecting)
            {
                inspecting = false;
                plant.Board.HideInspection(plant);
            }
        }

        private bool Point(PointerEventData data, out Vector3 point)
        {
            point = default;
            var camera = data.pressEventCamera != null ? data.pressEventCamera : plant.Board.WorldCamera;
            if (camera == null)
            {
                return false;
            }

            var ray = camera.ScreenPointToRay(data.position);
            if (!new Plane(Vector3.forward, Vector3.zero).Raycast(ray, out var distance))
            {
                return false;
            }

            point = ray.GetPoint(distance);
            return true;
        }

        private void OnDisable() => CancelDrag();
    }
}
