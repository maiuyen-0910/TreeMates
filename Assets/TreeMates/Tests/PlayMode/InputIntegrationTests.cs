using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace TreeMates
{
    public sealed class InputIntegrationTests
    {
        private InputSettings.BackgroundBehavior previousBackground;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode previousEditorInput;
#endif
        [SetUp] public void Setup()
        {
            previousBackground=InputSystem.settings.backgroundBehavior;
#if UNITY_EDITOR
            previousEditorInput=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            // Batch-mode has no focused Game view. Only tests bypass focus filtering.
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        }
        private readonly List<InputDevice> devices=new List<InputDevice>();
        private T Device<T>() where T:InputDevice { var d=InputSystem.AddDevice<T>(); devices.Add(d); return d; }
        [TearDown] public void Cleanup() { foreach(var d in devices) if(d.added) InputSystem.RemoveDevice(d); devices.Clear(); InputSystem.settings.backgroundBehavior=previousBackground;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode=previousEditorInput;
#endif
        }
        private IEnumerator Load() { GameSession.RequestLevel("level-01"); SceneManager.LoadScene("Gameplay"); yield return null; yield return null; Physics2D.SyncTransforms(); }
        private static PlantRuntime Plant(int i) => System.Array.Find(Object.FindObjectsOfType<PlantRuntime>(),p=>p.Index==i);
        private static SlotRuntime Slot(int i) => System.Array.Find(Object.FindObjectsOfType<SlotRuntime>(),s=>s.Index==i);
        private static Vector2 Screen(GameplayController g,Vector3 p) => g.WorldCamera.WorldToScreenPoint(p);
        private IEnumerator MouseEvent(Mouse mouse,Vector2 point,bool pressed)
        {
            InputSystem.QueueStateEvent(mouse,new MouseState { position=point, buttons=(ushort)(pressed ? 1 : 0) });
            yield return null; yield return null;
        }
        private IEnumerator TouchEvent(Touchscreen touch,int id,Vector2 point,UnityEngine.InputSystem.TouchPhase phase)
        {
            InputSystem.QueueStateEvent(touch,new TouchState { touchId=id,position=point,phase=phase }); yield return null; yield return null;
        }
        [UnityTest] public IEnumerator MouseMotionStartsDragAndReleaseSnaps()
        {
            yield return Load(); var game=Object.FindObjectOfType<GameplayController>(); var mouse=Device<Mouse>(); var plant=Plant(0); var slot=Slot(0);
            var module=Object.FindObjectOfType<InputSystemUIInputModule>(); Assert.AreEqual("Point",module.point.action.name); Assert.AreEqual("Press",module.leftClick.action.name);
            Assert.IsTrue(module.point.action.enabled,"Point action disabled"); Assert.IsTrue(module.leftClick.action.enabled,"Press action disabled");
            var hits=new List<RaycastResult>(); EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position=Screen(game,plant.transform.position) },hits);
            Assert.IsTrue(hits.Exists(h=>h.gameObject==plant.gameObject),"Plant collider not hit at "+Screen(game,plant.transform.position)+" screen="+UnityEngine.Screen.width+"x"+UnityEngine.Screen.height+" hits="+string.Join(",",hits));
            int picked=0; game.Placement.PlantPickedUp+=p=>picked++;
            yield return MouseEvent(mouse,Screen(game,plant.transform.position),false);
            yield return MouseEvent(mouse,Screen(game,plant.transform.position),true);
            Assert.IsTrue(mouse.leftButton.isPressed,"Device press missing");
            Assert.AreEqual(0,picked); Assert.IsFalse(plant.IsDragging);
            yield return MouseEvent(mouse,Screen(game,slot.transform.position),true);
            Assert.AreEqual(1,picked); Assert.IsTrue(plant.IsDragging);
            AssertHappyGlows(game, plant);
            Assert.AreEqual(SlotVisualState.HighlightValid,slot.GetComponent<SlotView>().State);
            yield return MouseEvent(mouse,Screen(game,slot.transform.position),false);
            Assert.AreSame(slot,plant.CurrentSlot); Assert.AreEqual(game.SeatedPosition(slot),plant.transform.position); Assert.AreEqual(1,game.State.MovesUsed); Assert.AreEqual(1,picked);
            AssertNoPositionGlows();
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator TouchDragIgnoresSecondFingerAndSnaps()
        {
            yield return Load(); var game=Object.FindObjectOfType<GameplayController>(); var touch=Device<Touchscreen>(); var plant=Plant(0); var slot=Slot(0);
            int picked=0; game.Placement.PlantPickedUp+=p=>picked++;
            yield return TouchEvent(touch,1,Screen(game,plant.transform.position),UnityEngine.InputSystem.TouchPhase.Began);
            Assert.IsFalse(plant.IsDragging); Assert.AreEqual(0,picked);
            yield return TouchEvent(touch,2,Screen(game,Plant(1).transform.position),UnityEngine.InputSystem.TouchPhase.Began);
            Assert.AreEqual(0,picked); Assert.IsFalse(Plant(1).IsDragging);
            yield return TouchEvent(touch,1,Screen(game,slot.transform.position),UnityEngine.InputSystem.TouchPhase.Moved);
            yield return TouchEvent(touch,2,Screen(game,Plant(1).transform.position),UnityEngine.InputSystem.TouchPhase.Ended);
            Assert.IsTrue(plant.IsDragging);
            AssertHappyGlows(game, plant);
            yield return TouchEvent(touch,1,Screen(game,slot.transform.position),UnityEngine.InputSystem.TouchPhase.Ended);
            Assert.AreSame(slot,plant.CurrentSlot); Assert.AreEqual(1,game.State.MovesUsed); Assert.AreEqual(1,picked);
            AssertNoPositionGlows();
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator CancelActionReturnsToPreviousPositionWithoutMove()
        {
            yield return Load(); var game=Object.FindObjectOfType<GameplayController>(); var mouse=Device<Mouse>(); var keyboard=Device<Keyboard>();
            var plant=Plant(0); var start=plant.transform.position;
            yield return MouseEvent(mouse,Screen(game,start),false); yield return MouseEvent(mouse,Screen(game,start),true);
            yield return MouseEvent(mouse,Screen(game,Slot(0).transform.position),true);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Escape)); yield return null; yield return null;
            Assert.IsFalse(plant.IsDragging); Assert.IsNull(game.Placement.ActivePlant); Assert.AreEqual(start,plant.transform.position); Assert.AreEqual(0,game.State.MovesUsed);
            yield return MouseEvent(mouse,Screen(game,Slot(1).transform.position),false);
            Assert.AreEqual(0,game.State.MovesUsed); LogAssert.NoUnexpectedReceived();
        }
        [UnityTest]
        public IEnumerator TapShowsNeedsAndPlacesFromTrayForOneMove()
        {
            yield return Load();
            var game = Object.FindObjectOfType<GameplayController>();
            var mouse = Device<Mouse>();
            var plant = Plant(0);
            var view = plant.GetComponent<PlantView>();
            var bubble = plant.GetComponent<PlantNeedBubble>();
            var waitingColor = view.HeadColor;
            var origin = Screen(game, plant.transform.position);

            yield return MouseEvent(mouse, origin, false);
            yield return MouseEvent(mouse, origin, true);
            yield return MouseEvent(mouse, origin + Vector2.right, false);
            Assert.AreSame(plant, game.SelectedPlant);
            Assert.IsFalse(bubble.IsVisible);
            Assert.AreEqual(0, bubble.IconCount);
            AssertHappyGlows(game, plant);

            var slot = Slot(0);
            var destination = Screen(game, slot.transform.position);
            yield return MouseEvent(mouse, destination, false);
            yield return MouseEvent(mouse, destination, true);
            yield return MouseEvent(mouse, destination, false);
            Assert.AreSame(slot, plant.CurrentSlot);
            Assert.IsFalse(bubble.IsVisible);
            Assert.AreEqual(1, game.State.MovesUsed);
            Assert.AreEqual(PlantMood.Happy, view.Mood);
            Assert.AreNotEqual(waitingColor, view.HeadColor);

            var seated = Screen(game, plant.transform.position);
            yield return MouseEvent(mouse, seated, false);
            yield return MouseEvent(mouse, seated, true);
            yield return MouseEvent(mouse, seated, false);
            Assert.AreSame(plant, game.SelectedPlant);
            Assert.IsFalse(bubble.IsVisible);
            AssertHappyGlows(game, plant);
            Assert.IsTrue(slot.GetComponent<SlotView>().IsWishGlowing);
            var tray = Screen(game, new Vector3(3.8f, -3.55f));
            yield return MouseEvent(mouse, tray, false);
            yield return MouseEvent(mouse, tray, true);
            yield return MouseEvent(mouse, tray, false);
            Assert.IsNull(plant.CurrentSlot);
            Assert.AreEqual(2, game.State.MovesUsed);
        }

        [UnityTest]
        public IEnumerator LongPressShowsNeedsOnlyUntilRelease()
        {
            yield return Load();
            var game = Object.FindObjectOfType<GameplayController>();
            var mouse = Device<Mouse>();
            var plant = Plant(0);
            var bubble = plant.GetComponent<PlantNeedBubble>();
            var point = Screen(game, plant.transform.position);
            yield return MouseEvent(mouse, point, false);
            yield return MouseEvent(mouse, point, true);
            yield return new WaitForSecondsRealtime(.45f);
            Assert.IsFalse(bubble.IsVisible);
            AssertHappyGlows(game, plant);
            Assert.IsNull(game.SelectedPlant);
            yield return MouseEvent(mouse, point, false);
            Assert.IsFalse(bubble.IsVisible);
            AssertNoPositionGlows();
            Assert.IsNull(game.SelectedPlant);
        }

        // GDD 2.3: pots glow wherever they meet the plant's pot wishes (soil, light, position).
        private static void AssertHappyGlows(GameplayController game, PlantRuntime plant)
        {
            var pots = Object.FindObjectsOfType<SlotRuntime>();
            var occupancy = game.State.OccupancySnapshot();
            var expected = pots.Where(pot =>
                NeedEvaluator.WouldBeHappyAt(game.State.Definition, occupancy, plant.Index, pot.Index));
            Assert.IsNotEmpty(expected);
            CollectionAssert.AreEquivalent(expected, pots.Where(pot => pot.GetComponent<SlotView>().IsWishGlowing));
        }

        private static void AssertNoPositionGlows()
        {
            Assert.IsFalse(Object.FindObjectsOfType<SlotView>().Any(pot => pot.IsWishGlowing));
        }

        [UnityTest]
        public IEnumerator PositionGlowsMatchAllWishesWithoutChangingSoil()
        {
            GameSession.RequestLevel("c1-l11");
            yield return SceneManager.LoadSceneAsync("Gameplay");
            var game = Object.FindObjectOfType<GameplayController>();
            game.Game.PlayLevelIntros = false;
            Assert.IsTrue(game.LoadLevel("c1-l11"));
            yield return null;

            var plant = Plant(3);
            var pots = Object.FindObjectsOfType<SlotRuntime>();
            var soils = pots.Select(pot => pot.transform.Find("Soil").GetComponent<SpriteRenderer>()).ToArray();
            var tints = soils.Select(soil => soil.color).ToArray();
            var other = Plant(2);
            TapPlant(game, other);
            AssertSoilIcon(other, "soil_wet");
            AssertHappyGlows(game, other);

            TapPlant(game, plant);
            AssertHappyGlows(game, plant);
            AssertSoilIcon(plant, "soil_dry");
            var edgeCount = pots.Count(pot => pot.GetComponent<SlotView>().IsWishGlowing);
            Assert.That(edgeCount, Is.InRange(1, pots.Length - 1));
            CollectionAssert.AreEqual(tints, soils.Select(soil => soil.color));

            TapPlant(game, plant);
            AssertNoPositionGlows();
            CollectionAssert.AreEqual(tints, soils.Select(soil => soil.color));

            var seat = pots.Single(pot => pot.Index == 0);
            Assert.IsTrue(game.Game.TryPlace(plant.Index, seat.Index));
            TapPlant(game, plant);
            Assert.IsTrue(seat.GetComponent<SlotView>().IsWishGlowing);
            var check = plant.transform.Find("NeedBubble/Need_Soil/SatisfiedCheckStart").GetComponent<SpriteRenderer>();
            Assert.IsTrue(check.enabled);
            Assert.AreSame(Resources.Load<Sprite>("Art/Icons/check"), check.sprite);
            TapPlant(game, plant);

            var top = new PlantNeed { type = PlantNeedType.Position, position = PositionNeed.Top };
            plant.Definition.needs.Add(top);
            try
            {
                TapPlant(game, plant);
                AssertHappyGlows(game, plant);
                AssertSoilIcon(plant, "soil_dry");
                Assert.Less(pots.Count(pot => pot.GetComponent<SlotView>().IsWishGlowing), edgeCount);
                CollectionAssert.AreEqual(tints, soils.Select(soil => soil.color));
            }
            finally
            {
                plant.Definition.needs.Remove(top);
            }

            Assert.IsTrue(game.LoadLevel("c1-l11"));
            yield return null;
            AssertNoPositionGlows();
            LogAssert.NoUnexpectedReceived();
        }

        private static void TapPlant(GameplayController game, PlantRuntime plant)
        {
            var input = plant.GetComponent<PlantDragController>();
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = Screen(game, plant.transform.position),
                button = PointerEventData.InputButton.Left
            };
            input.OnPointerDown(pointer);
            input.OnPointerUp(pointer);
        }

        private static void AssertSoilIcon(PlantRuntime plant, string spriteName)
        {
            var bubble = plant.GetComponent<PlantNeedBubble>();
            Assert.IsTrue(bubble.IsVisible);
            Assert.AreEqual(plant.Definition.needs.Count(need => need.type != PlantNeedType.Position), bubble.IconCount);
            Assert.IsNull(plant.transform.Find("NeedBubble/Need_Position"));
            var icon = plant.transform.Find("NeedBubble/Need_Soil/NeedIcon").GetComponent<SpriteRenderer>();
            Assert.AreSame(Resources.Load<Sprite>("Art/Pots/" + spriteName), icon.sprite);
        }

        [UnityTest]
        public IEnumerator NightPotsFollowBoardConditions()
        {
            yield return Load();
            var game = Object.FindObjectOfType<GameplayController>();
            foreach (var level in game.Catalog.levels)
            {
                if (level.environment != EnvironmentType.Night)
                {
                    continue;
                }

                Assert.IsTrue(game.LoadLevel(level.levelId));
                yield return null;
                var darkCount = 0;
                foreach (var slot in Object.FindObjectsOfType<SlotRuntime>())
                {
                    var dark = !new BoardConditions(level, slot.Index).IsLit;
                    Assert.AreEqual(dark, slot.GetComponent<SlotView>().HasDarkOverlay);
                    if (dark)
                    {
                        darkCount++;
                        Assert.IsNotNull(slot.transform.Find("NightOverlay"));
                    }
                }

                Assert.Greater(darkCount, 0);
                var background = GameObject.Find("TreeMatesGardenBackground").GetComponent<SpriteRenderer>();
                // Approved chapter backgrounds are tinted night-blue instead of replaced by a flat dark fill.
                Assert.AreEqual(new Color32(104, 115, 157, 255), (Color32)background.color);
                yield break;
            }

            Assert.Fail("The catalog has no Night level.");
        }

        [UnityTest]
        public IEnumerator BonusButtonAddsThreeRemainingMovesOnce()
        {
            yield return Load();
            var game = Object.FindObjectOfType<GameplayController>();
            var button = GameObject.Find("AddMovesButton").GetComponent<Button>();
            var label = GameObject.Find("MovesSummary").GetComponent<TMP_Text>();
            var remaining = game.State.Moves.Remaining;
            Assert.IsTrue(button.interactable);
            button.onClick.Invoke();
            Assert.AreEqual(remaining + 3, game.State.Moves.Remaining);
            Assert.AreEqual("Lượt còn lại " + (remaining + 3), label.text);
            Assert.IsFalse(button.interactable);
            button.onClick.Invoke();
            Assert.AreEqual(remaining + 3, game.State.Moves.Remaining);
        }

        [UnityTest] public IEnumerator WrongPlacementCanBeCorrectedBySwappingWithAnotherFlower()
        {
            yield return Load(); var game=Object.FindObjectOfType<GameplayController>(); Assert.IsTrue(game.LoadLevel("level-02"));
            var plant=Plant(0); var start=plant.transform.position;
            Assert.IsTrue(game.TryDropWorld(0, Slot(2).transform.position));
            Assert.AreEqual(game.SeatedPosition(Slot(2)), plant.transform.position);
            Assert.AreEqual(1, game.State.MovesUsed);
            Assert.AreEqual(PlantVisualState.Incorrect, plant.GetComponent<PlantView>().State);
            Assert.IsFalse(game.State.ConditionOf(0));

            Assert.IsTrue(game.TryDropWorld(0, start));
            Assert.AreEqual(-1, game.State.PositionOf(0));
            Assert.AreEqual(2, game.State.MovesUsed);
            Assert.AreEqual(start, plant.transform.position);

            Assert.IsTrue(game.TryDropWorld(0, Slot(0).transform.position));
            Assert.IsTrue(game.TryDropWorld(1, Slot(2).transform.position));
            Assert.IsTrue(game.TryDropWorld(2, Slot(1).transform.position));
            Assert.AreEqual(5, game.State.MovesUsed);
            Assert.IsFalse(game.State.ConditionOf(1));
            Assert.IsFalse(game.State.ConditionOf(2));
            Assert.IsTrue(game.TryDropWorld(1, Slot(1).transform.position));
            Assert.AreEqual(GameState.Won, game.State.Status);
            Assert.AreEqual(6, game.State.MovesUsed);
            Assert.AreEqual(1, game.State.PositionOf(1));
            Assert.AreEqual(2, game.State.PositionOf(2));
            LogAssert.NoUnexpectedReceived();
        }
    }
}
