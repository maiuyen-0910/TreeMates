using System;
using UnityEngine;
namespace TreeMates
{
    public sealed class PlacementResolver : MonoBehaviour
    {
        public event Action<PlantRuntime> PlantPickedUp;
        public PlantRuntime ActivePlant { get; private set; }
        private GameplayController board;
        private SlotRuntime[] slots = new SlotRuntime[0];
        private Vector3 previousPosition;
        private SlotRuntime hovered;
        public void Initialize(GameplayController owner, SlotRuntime[] instances)
        {
            if(board!=null) board.Game.Events.PlantPickedUp-=ForwardPicked;
            ClearSession(); board = owner; slots = instances;
            board.Game.Events.PlantPickedUp+=ForwardPicked;
        }
        public bool BeginDrag(PlantRuntime plant)
        {
            if (plant == null || !plant.CanInteract || plant.Board != board || ActivePlant != null) return false;
            hovered = plant.CurrentSlot;
            ActivePlant = plant; previousPosition = plant.transform.position; plant.IsDragging = true;
            plant.GetComponent<PlantView>().SetState(PlantVisualState.Dragging);
            if (board.Game.PickUp(plant.Index))
            {
                plant.GetComponent<PlantView>().ShowNeeds(plant);
                board.RefreshPositionWishes();
                return true;
            }
            ClearSession(); board.RestoreViews(); return false;
        }
        public bool CanPlace(PlantRuntime plant, SlotRuntime slot)
        {
            if(plant==null || slot==null || plant.Board!=board || slot.Board!=board || !plant.CanInteract) return false;
            var reason=board.Game.Placements.Validate(board.State,plant.Index,slot.Index);
            return reason==PlacementRejection.None || reason==PlacementRejection.Unchanged;
        }
        private SlotRuntime At(Vector2 point)
        {
            Physics2D.SyncTransforms();
            foreach (var slot in slots) if (slot != null && slot.GetComponent<Collider2D>().OverlapPoint(point)) return slot;
            return null;
        }
        public void Preview(PlantRuntime plant, Vector2 point)
        {
            if (!plant || ActivePlant != plant) return;
            ClearHighlights();
            var slot = board.IsWishStrip(point) ? null : At(point);
            if (slot && !CanPlace(plant, slot)) slot = null;
            if (slot != null) slot.Highlight(plant);
            if (slot != hovered)
            {
                hovered = slot;
                plant.GetComponent<PlantNeedBubble>().Preview(plant, slot ? slot.Index : -1);
                if (slot != null) GameAudio.Instance?.Tick(AudioEvents.S_hover);
            }
        }
        public void TriggerEntered(PlantRuntime plant, SlotRuntime slot)
        {
            if (ActivePlant == plant && plant.IsDragging && plant.CanInteract) slot.Highlight(plant);
        }
        public void TriggerExited(PlantRuntime plant, SlotRuntime slot)
        {
            if (ActivePlant == plant) slot.ClearHighlight();
        }
        public bool TryResolve(PlantRuntime plant, Vector2 point)
        {
            if (plant == null || board == null || (ActivePlant != null && ActivePlant != plant)) return false;
            if (board.IsWishStrip(point))
            {
                if (ActivePlant == plant) CancelActiveDrag();
                return false;
            }
            var slot = At(point);
            if (ActivePlant == plant)
            {
                EndActiveDrag();
            }
            plant.IsDragging=false;
            if (slot == null && board.IsTrayDrop(point))
            {
                return board.Game.ReturnToTray(plant.Index);
            }

            return board.Game.TryPlace(plant.Index, slot == null ? -1 : slot.Index);
        }
        private void ForwardPicked(PlacementEvent value)
        {
            if(ActivePlant!=null && ActivePlant.Index==value.PlantIndex) PlantPickedUp?.Invoke(ActivePlant);
        }
        public void ClearSession()
        {
            EndActiveDrag();
            ClearHighlights();
        }

        public void CancelActiveDrag()
        {
            var plant = ActivePlant;
            EndActiveDrag();
            if (plant)
            {
                plant.SetPosition(previousPosition);
            }
            ClearHighlights();
            if (plant != null && board != null && board.isActiveAndEnabled)
            {
                board.RestoreViews();
                GameAudio.Instance?.Play(AudioEvents.S_deselect);
            }
        }
        private void EndActiveDrag()
        {
            if (ActivePlant)
            {
                var view = ActivePlant.GetComponent<PlantView>();
                view.PreviewFace(view.Mood);
                view.HideNeeds();
                ActivePlant.IsDragging = false;
                ActivePlant = null;
                board.RefreshPositionWishes();
            }
        }

        private void ClearHighlights() { foreach (var slot in slots) if (slot != null) slot.ClearHighlight(); }
        private void OnDisable() { ClearSession(); }
        private void OnDestroy() { if(board!=null) board.Game.Events.PlantPickedUp-=ForwardPicked; }
    }
}
