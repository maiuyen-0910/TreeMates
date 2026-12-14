using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace TreeMates
{
    public sealed class PrefabIntegrationTests
    {
        private IEnumerator Load()
        {
            GameSession.RequestLevel("level-01");
            SceneManager.LoadScene("Gameplay"); yield return null; yield return null;
        }
        [UnityTest] public IEnumerator SamePrefabsSupportAllTenLevels()
        {
            yield return Load(); var game=Object.FindObjectOfType<GameplayController>();
            for(int index=0;index<game.Catalog.levels.Length;index++)
            {
                game.LoadLevel(index); yield return null;
                var plants=Object.FindObjectsOfType<PlantRuntime>(); var slots=Object.FindObjectsOfType<SlotRuntime>();
                foreach(var p in plants)
                {
                    Assert.AreEqual(RigidbodyType2D.Kinematic,p.GetComponent<Rigidbody2D>().bodyType);
                    Assert.IsNotNull(p.GetComponent<SpriteRenderer>().sprite); Assert.IsNotNull(p.GetComponent<Collider2D>());
                    Assert.IsNotNull(p.GetComponent<PlantView>()); Assert.IsNotNull(p.GetComponent<PlantDragController>());
                    Assert.IsNull(p.CurrentSlot); Assert.AreEqual(PlantVisualState.Normal,p.GetComponent<PlantView>().State);
                }
                foreach(var slot in slots)
                {
                    Assert.IsTrue(slot.GetComponent<Collider2D>().isTrigger); Assert.IsNotNull(slot.GetComponent<SlotTrigger>());
                    Assert.IsNotNull(slot.GetComponent<SpriteRenderer>().sharedMaterial);
                }
                // Place every plant into a free, matching unlocked pot, regardless of array ordering.
                var placed = 0;
                foreach(var p in plants)
                {
                    var target=System.Array.Find(slots,s=>s.Definition.slotId==System.Array.Find(game.State.Definition.referenceSolution, entry=>entry.plantId==p.Definition.plantId).slotId);
                    Assert.IsNotNull(target);
                    var pointer = new PointerEventData(EventSystem.current)
                    {
                        position = game.WorldCamera.WorldToScreenPoint(p.transform.position)
                    };
                    var gesture = p.GetComponent<PlantDragController>();
                    gesture.OnPointerDown(pointer);
                    gesture.OnPointerUp(pointer);
                    target.GetComponent<SlotView>().OnPointerClick(pointer);
                    Assert.AreEqual(++placed, game.State.MovesUsed);
                    Assert.AreSame(p,target.Occupant); Assert.AreSame(target,p.CurrentSlot);
                    Assert.AreEqual(SlotVisualState.Occupied,target.GetComponent<SlotView>().State);
                }
                Assert.AreEqual(GameState.Won,game.State.Status);
                foreach (var plant in plants) Assert.AreEqual(PlantVisualState.Correct, plant.GetComponent<PlantView>().State);
                game.Restart(); foreach(var slot in slots) Assert.IsNull(slot.Occupant);
            }
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator PointerDragHighlightsAndCommitsPlacement()
        {
            yield return Load(); var game=Object.FindObjectOfType<GameplayController>();
            var plant=System.Array.Find(Object.FindObjectsOfType<PlantRuntime>(),p=>p.Index==0);
            var slot=System.Array.Find(Object.FindObjectsOfType<SlotRuntime>(),s=>s.Index==0);
            var drag=plant.GetComponent<PlantDragController>();
            var pointer=new PointerEventData(EventSystem.current) { position=game.WorldCamera.WorldToScreenPoint(plant.transform.position) };
            drag.OnPointerDown(pointer); Assert.IsFalse(plant.IsDragging);
            pointer.position=game.WorldCamera.WorldToScreenPoint(slot.transform.position); drag.OnDrag(pointer);
            Assert.IsTrue(plant.IsDragging);
            Assert.AreEqual(SlotVisualState.HighlightValid,slot.GetComponent<SlotView>().State);
            yield return new WaitForFixedUpdate();
            drag.OnEndDrag(pointer); Assert.IsFalse(plant.IsDragging); Assert.AreEqual(slot.Index,game.State.PositionOf(0));
            Assert.AreEqual(PlantVisualState.Correct,plant.GetComponent<PlantView>().State); Assert.AreEqual(1,game.State.MovesUsed);
            game.Restart();
            var wrong=System.Array.Find(Object.FindObjectsOfType<SlotRuntime>(),s=>s.Index==1);
            Assert.IsTrue(game.Placement.BeginDrag(plant));
            game.PreviewDrop(plant, wrong.transform.position);
            Assert.AreEqual(SlotVisualState.HighlightValid, wrong.GetComponent<SlotView>().State);
            Assert.IsTrue(game.TryDropWorld(0,wrong.transform.position)); Assert.AreEqual(PlantVisualState.Incorrect,plant.GetComponent<PlantView>().State); Assert.AreEqual(2,game.State.MovesUsed);
            Assert.AreEqual(game.SeatedPosition(wrong),plant.transform.position); Assert.IsFalse(game.State.ConditionOf(0));
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator PhysicsTriggerProvidesHoverFeedback()
        {
            yield return Load(); var game=Object.FindObjectOfType<GameplayController>();
            var plant=System.Array.Find(Object.FindObjectsOfType<PlantRuntime>(),p=>p.Index==0);
            var slot=System.Array.Find(Object.FindObjectsOfType<SlotRuntime>(),s=>s.Index==0);
            var pointer=new PointerEventData(EventSystem.current) { position=game.WorldCamera.WorldToScreenPoint(plant.transform.position) };
            Assert.IsTrue(game.Placement.BeginDrag(plant));
            plant.SetPosition(slot.transform.position); Physics2D.SyncTransforms(); yield return new WaitForFixedUpdate(); yield return null;
            Assert.AreEqual(SlotVisualState.HighlightValid,slot.GetComponent<SlotView>().State);
            plant.SetPosition(new Vector3(20,20,0)); Physics2D.SyncTransforms(); yield return new WaitForFixedUpdate(); yield return null;
            Assert.AreEqual(SlotVisualState.Normal,slot.GetComponent<SlotView>().State);
            plant.GetComponent<PlantDragController>().CancelDrag(); Assert.AreEqual(PlantVisualState.Normal,plant.GetComponent<PlantView>().State);
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest]
        public IEnumerator EveryCatalogLevelSupportsHintsReferenceWinResetAndMoveLimitLoss()
        {
            yield return Load();
            var controller = Object.FindObjectOfType<GameplayController>();
            var game = controller.Game;
            HintEvent lastHint = null;
            game.Events.HintProvided += value => lastHint = value;
            for (var levelIndex = 0; levelIndex < controller.Catalog.levels.Length; levelIndex++)
            {
                controller.LoadLevel(levelIndex);
                yield return null;
                var definition = game.Current.Definition;

                lastHint = null;
                Assert.IsTrue(game.RequestHint());
                Assert.IsNotNull(lastHint);
                var placement = lastHint.Placement;
                Assert.AreEqual(placement.TargetSlot, game.Current.PositionOf(placement.PlantIndex));
                Assert.AreEqual(0, game.Current.MovesUsed);
                var focus = System.Array.Find(Object.FindObjectsOfType<PlantRuntime>(), p => p.Index == placement.PlantIndex);
                Assert.IsTrue(focus.GetComponent<PlantView>().HintHighlighted);
                yield return new WaitForSecondsRealtime(.5f);
                Assert.AreEqual(controller.SeatedPosition(focus.CurrentSlot), focus.transform.position);
                Assert.IsFalse(focus.GetComponent<PlantView>().HintHighlighted);

                game.Restart();
                foreach (var entry in definition.referenceSolution)
                {
                    var plant = System.Array.FindIndex(definition.plants, value => value.plantId == entry.plantId);
                    var slot = System.Array.FindIndex(definition.slots, value => value.slotId == entry.slotId);
                    Assert.IsTrue(game.TryPlace(plant, slot), definition.levelId);
                }

                Assert.AreEqual(GameState.Won, game.Current.Status, definition.levelId);
                // Every placement costs a move (GDD 2.4); restarting keeps the moves already spent.
                Assert.AreEqual(definition.plants.Length, game.Current.MovesUsed);
                game.Restart();
                Assert.AreEqual(GameState.Playing, game.Current.Status);
                for (var move = definition.plants.Length; move < definition.moveLimit; move++)
                {
                    Assert.IsTrue(game.TryPlace(0, move % 2), definition.levelId);
                }

                Assert.AreEqual(definition.moveLimit, game.Current.MovesUsed);
                Assert.AreEqual(GameState.Lost, game.Current.Status, definition.levelId);
                game.Restart();
                Assert.AreEqual(definition.moveLimit, game.Current.MovesUsed);
                Assert.AreEqual(GameState.Lost, game.Current.Status);
                Assert.AreEqual(-1, game.Current.PositionOf(0));
            }

            LogAssert.NoUnexpectedReceived();
        }
    }
}
