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
            var strip = plant.GetComponent<PlantNeedBubble>();
            Assert.IsTrue(plant.Definition.needs.All(n => n.type == PlantNeedType.Position));
            Assert.IsFalse(strip.IsVisible);
            yield return MouseEvent(mouse,Screen(game,Slot(1).transform.position),true);
            Assert.IsFalse(strip.IsVisible);
            AssertHappyGlows(game, plant);
            yield return MouseEvent(mouse,Screen(game,slot.transform.position),true);
            Assert.AreEqual(SlotVisualState.HighlightValid,slot.GetComponent<SlotView>().State);
            yield return MouseEvent(mouse,Screen(game,slot.transform.position),false);
            Assert.AreSame(slot,plant.CurrentSlot); Assert.AreEqual(game.SeatedPosition(slot),plant.transform.position); Assert.AreEqual(1,game.State.MovesUsed); Assert.AreEqual(1,picked);
            Assert.IsFalse(strip.IsVisible);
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
        public IEnumerator TapShowsPositionGlowAndPlacesFromTrayForOneMove()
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
            Assert.AreEqual(plant.Definition.needs.Count(n => n.type != PlantNeedType.Position), bubble.IconCount);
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
        public IEnumerator LongPressShowsPositionGlowOnlyUntilRelease()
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
        public IEnumerator FreePlantLightsEveryPotIncludingOccupiedAndClearsWhenDeselected()
        {
            GameSession.RequestLevel("c1-l03");
            yield return SceneManager.LoadSceneAsync("Gameplay");
            var game = Object.FindObjectOfType<GameplayController>();
            game.Game.PlayLevelIntros = false;
            Assert.IsTrue(game.LoadLevel("c1-l03"));
            yield return null;
            Assert.IsTrue(game.Game.TryPlace(0, 0));
            var free = Plant(1);
            Assert.IsEmpty(free.Definition.needs);
            TapPlant(game, free);
            yield return null;
            var pots = Object.FindObjectsOfType<SlotView>();
            Assert.AreEqual(4, pots.Length);
            Assert.IsTrue(pots.All(p => p.IsWishGlowing));
            Assert.IsTrue(pots.All(p => p.transform.Find("PositionWishGlow").GetComponent<SpriteRenderer>().color.a == 1f));
            TapPlant(game, free);
            AssertNoPositionGlows();
            TapPlant(game, Plant(2));
            Assert.AreEqual(2, pots.Count(p => p.IsWishGlowing));
            Assert.AreEqual(1, game.State.MovesUsed);
        }

        [UnityTest]
        public IEnumerator NeighbourGuidesFollowPlacedColoursWithoutChangingEarlierChapters()
        {
            var skip = GameplayController.SkipIntroForTests;
            GameplayController.SkipIntroForTests = true;
            try
            {
                GameSession.RequestLevel("c3-l01");
                yield return SceneManager.LoadSceneAsync("Gameplay");
                var game = Object.FindObjectOfType<GameplayController>();
                yield return null;
                TapPlant(game, Plant(0));
                AssertGlowingSlots(0, 1, 2, 3);
                Assert.IsTrue(game.Game.TryPlace(1, 0));
                AssertGlowingSlots(3);
                Assert.IsTrue(game.Game.TryPlace(1, 1));
                AssertGlowingSlots(2);
                Assert.IsTrue(game.Game.ReturnToTray(1));
                AssertGlowingSlots(0, 1, 2, 3);
                TapPlant(game, Plant(0));
                AssertNoPositionGlows();

                Assert.IsTrue(game.LoadLevel("c4-l01"));
                yield return null;
                TapPlant(game, Plant(0));
                AssertGlowingSlots(0, 1, 2, 3);
                Assert.IsTrue(game.Game.TryPlace(1, 1));
                AssertGlowingSlots(0, 3);
                Assert.IsTrue(game.Game.TryPlace(2, 2));
                AssertGlowingSlots(0, 3);
                Assert.IsTrue(game.Game.TryPlace(2, 3));
                AssertNoPositionGlows();
                TapPlant(game, Plant(0));
                AssertNoPositionGlows();

                Assert.IsTrue(game.LoadLevel("c2-l01"));
                yield return null;
                TapPlant(game, Plant(System.Array.FindIndex(game.State.Definition.plants, p => p.needs.Count > 0)));
                AssertNoPositionGlows();
                Assert.AreEqual(0, game.State.MovesUsed);
            }
            finally
            {
                GameplayController.SkipIntroForTests = skip;
            }
        }

        private static void AssertGlowingSlots(params int[] expected)
        {
            var actual = Object.FindObjectsOfType<SlotRuntime>()
                .Where(pot => pot.GetComponent<SlotView>().IsWishGlowing).Select(pot => pot.Index);
            CollectionAssert.AreEquivalent(expected, actual);
        }

        [UnityTest]
        public IEnumerator PositionGlowsMatchAllWishesWithoutChangingSoil()
        {
            GameSession.RequestLevel("c5-l07");
            yield return SceneManager.LoadSceneAsync("Gameplay");
            var game = Object.FindObjectOfType<GameplayController>();
            game.Game.PlayLevelIntros = false;
            Assert.IsTrue(game.LoadLevel("c5-l07"));
            yield return null;

            var pots = Object.FindObjectsOfType<SlotRuntime>();
            // Chọn theo dữ liệu màn: một cây muốn đất ẩm, một cây muốn đất khô có ước muốn vị trí
            // mà thêm "hàng trên" vẫn còn chỗ hợp nhưng ít chỗ hơn.
            var definition = game.State.Definition;
            var empty = game.State.OccupancySnapshot();
            var top = new PlantNeed { type = PlantNeedType.Position, position = PositionNeed.Top };
            int HappyPots(int index) => pots.Count(pot => NeedEvaluator.WouldBeHappyAt(definition, empty, index, pot.Index));
            bool WantsSoil(int index, SoilState soil) =>
                definition.plants[index].needs.Exists(need => need.type == PlantNeedType.Soil && need.soil == soil);
            int HappyWithTop(int index)
            {
                definition.plants[index].needs.Add(top);
                try { return HappyPots(index); }
                finally { definition.plants[index].needs.Remove(top); }
            }

            var plantIndex = Enumerable.Range(0, definition.plants.Length).First(index =>
                WantsSoil(index, SoilState.Dry) &&
                definition.plants[index].needs.Exists(need => need.type == PlantNeedType.Position && need.position != PositionNeed.Top) &&
                HappyPots(index) > 1 && HappyPots(index) < pots.Length && HappyWithTop(index) > 0 &&
                HappyWithTop(index) < HappyPots(index));
            var plant = Plant(plantIndex);
            var soils = pots.Select(pot => pot.transform.Find("Soil").GetComponent<SpriteRenderer>()).ToArray();
            var tints = soils.Select(soil => soil.color).ToArray();
            var other = Plant(Enumerable.Range(0, definition.plants.Length)
                .First(index => index != plantIndex && WantsSoil(index, SoilState.Wet) && HappyPots(index) > 0));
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

            var seat = pots.First(pot => NeedEvaluator.WouldBeHappyAt(definition, empty, plantIndex, pot.Index));
            Assert.IsTrue(game.Game.TryPlace(plant.Index, seat.Index));
            TapPlant(game, plant);
            Assert.IsTrue(seat.GetComponent<SlotView>().IsWishGlowing);
            Assert.IsNull(plant.GetComponent<PlantNeedBubble>().Panel.Find("Need_Soil/SatisfiedCheckStart"));
            Assert.AreEqual(PlantMood.Happy, game.State.MoodOf(plant.Index));
            TapPlant(game, plant);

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

            Assert.IsTrue(game.LoadLevel("c5-l07"));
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

#if UNITY_EDITOR
        [UnityTest, Timeout(240000)]
        public IEnumerator WishStripCancelsDropWithoutChargingOrChangingPot()
        {
            GameSession.RequestLevel("c2-l07");
            yield return SceneManager.LoadSceneAsync("Gameplay");
            var game = Object.FindObjectOfType<GameplayController>();
            game.Game.PlayLevelIntros = false;
            Assert.IsTrue(game.LoadLevel("c2-l07"));
            yield return null;
            var plant = Plant(0);
            Assert.IsTrue(game.Game.TryPlace(0,0));
            Assert.IsTrue(game.Placement.BeginDrag(plant));
            var strip = plant.GetComponent<PlantNeedBubble>();
            var point = strip.Panel.position;
            plant.SetPosition(point);
            yield return null;
            Assert.AreEqual(point, strip.Panel.position);
            Assert.IsFalse(game.Placement.TryResolve(plant,point));
            Assert.AreEqual(0, game.State.PositionOf(0));
            Assert.AreEqual(1, game.State.MovesUsed);
            Assert.IsFalse(plant.IsDragging);
            Assert.IsFalse(strip.IsVisible);
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator EveryCampaignWishMatchesTheBoard()
        {
            var previous = PlayerProgress.UseTemporaryProfile;
            var skip = GameplayController.SkipIntroForTests;
            PlayerProgress.UseTemporaryProfile = true;
            GameplayController.SkipIntroForTests = true;
            try
            {
                GameSession.RequestLevel("c1-l01");
                yield return SceneManager.LoadSceneAsync("Gameplay");
                var controller = Object.FindObjectOfType<GameplayController>();
                var catalog = Resources.Load<LevelCatalog>("GameCatalog");
                Assert.AreEqual(60, catalog.levels.Length);
                int plants = 0, wishes = 0, positions = 0, max = 0, doubles = 0, onlyPosition = 0;
                var glowChecks = 0;
                foreach (var board in catalog.levels)
                {
                    Assert.IsTrue(controller.LoadLevel(board.levelId), board.levelId);
                    yield return null;
                    var level = controller.State;
                    if (board.levelId == "c2-l04")
                    {
                        Assert.IsTrue(controller.Game.TryPlace(0, 0));
                        CheckBubble(Plant(0), level);
                        Assert.AreEqual(PlantMood.Cry, level.MoodOf(0));
                        controller.Game.Restart();
                    }
                    var targets = Object.FindObjectsOfType<SlotRuntime>().OrderBy(t => t.Index).ToArray();
                    var pieces = Object.FindObjectsOfType<PlantRuntime>(true).Where(p => p.Board == controller)
                        .OrderBy(p => p.Index).ToArray();
                    foreach (var pair in board.referenceSolution)
                    {
                        int p = System.Array.FindIndex(board.plants, a => a.plantId == pair.plantId);
                        int s = System.Array.FindIndex(board.slots, a => a.slotId == pair.slotId);
                        var piece = pieces[p];
                        var before = level.OccupancySnapshot();
                        var moves = level.MovesUsed;
                        Assert.IsTrue(controller.Placement.BeginDrag(piece), pair.plantId);
                        var constraints = piece.Definition.needs.Count(n => n.type == PlantNeedType.Position);
                        if (constraints > 1) doubles++;
                        if (piece.Definition.needs.Count == 0)
                        {
                            foreach (var pot in targets)
                            {
                                Assert.IsTrue(pot.GetComponent<SlotView>().IsWishGlowing, pair.plantId);
                                var ring = pot.transform.Find("PositionWishGlow").GetComponent<SpriteRenderer>();
                                Assert.AreEqual(1f, ring.color.a, pair.plantId);
                            }
                        }
                        foreach (var pot in targets)
                        {
                            glowChecks++;
                            Assert.AreEqual(PositionWishMoodTests.ExpectedGlow(board, before, p, pot.Index),
                                pot.GetComponent<SlotView>().IsWishGlowing, pair.plantId + " pot " + pot.Index);
                        }
                        if (constraints > 0)
                        {
                            if (constraints == piece.Definition.needs.Count)
                            {
                                onlyPosition++;
                                Assert.IsFalse(piece.GetComponent<PlantNeedBubble>().IsVisible);
                            }
                            foreach (var pot in targets)
                            {
                                controller.PreviewDrop(piece, pot.transform.position);
                                Assert.AreEqual(NeedEvaluator.WouldBeHappyAt(board, before, p, pot.Index),
                                    piece.transform.Find("PlantArt/HappyFace").gameObject.activeSelf, pair.plantId);
                            }
                        }
                        var point = targets[s].transform.position;
                        controller.PreviewDrop(piece, point);
                        var predicted = ReadWishStates(piece);
                        Assert.AreEqual(NeedEvaluator.WouldBeHappyAt(board, before, p, s),
                            piece.transform.Find("PlantArt/HappyFace").gameObject.activeSelf, pair.plantId);
                        CollectionAssert.AreEqual(before, level.OccupancySnapshot());
                        Assert.AreEqual(moves, level.MovesUsed);
                        Assert.IsTrue(controller.Placement.TryResolve(piece, point), pair.plantId);
                        Assert.AreEqual(s, level.PositionOf(p));
                        AssertPrediction(piece, predicted, level);

                    }
                    Assert.IsTrue(level.IsComplete, board.levelId);
                    var views = Object.FindObjectsOfType<PlantRuntime>(true).Where(p => p.Board == controller).ToArray();
                    Assert.AreEqual(level.PlantCount, views.Length, board.levelId);
                    foreach (var plant in views)
                    {
                        CheckBubble(plant, level);
                        plants++;
                        wishes += plant.Definition.needs.Count;
                        positions += plant.Definition.needs.Count(n => n.type == PlantNeedType.Position);
                        max = Mathf.Max(max, plant.Definition.needs.Count);
                    }
                }
                Assert.AreEqual(643, plants);
                Assert.AreEqual(1365, wishes);
                Debug.Log($"Wish audit: 60 levels, {plants} plants, {wishes} wishes, {glowChecks} glow checks, {positions} positions, max {max}, double {doubles}, onlyPosition {onlyPosition}");
            }
            finally
            {
                GameplayController.SkipIntroForTests = skip;
                PlayerProgress.UseTemporaryProfile = previous;
            }
        }

        private static bool[] ReadWishStates(PlantRuntime piece)
        {
            var bubble = piece.GetComponent<PlantNeedBubble>();
            Assert.AreEqual(piece.Definition.needs.Count(n => n.type != PlantNeedType.Position), bubble.IconCount, piece.Definition.plantId);
            if (bubble.IconCount == 0) return new bool[0];
            return bubble.Panel.Cast<Transform>().Where(c => c.name.StartsWith("Need_"))
                .Select(c => c.Find("NeedIcon").GetComponent<SpriteRenderer>().color.a > .99f).ToArray();
        }

        private static void AssertPrediction(PlantRuntime piece, bool[] predicted, LevelRuntime level)
        {
            var occupancy = level.OccupancySnapshot();
            var slot = level.PositionOf(piece.Index);
            Assert.AreEqual(NeedEvaluator.Evaluate(piece.Definition, slot, level.Definition, occupancy),
                level.MoodOf(piece.Index) == PlantMood.Happy);
            CollectionAssert.AreEqual(piece.Definition.needs.Where(n => n.type != PlantNeedType.Position).Select(n =>
                NeedEvaluator.EvaluateNeed(n, slot, level.Definition, occupancy)).ToArray(), predicted,
                piece.Definition.plantId);
        }

        [UnityTest]
        public IEnumerator PreviewSwapAndReplaceMatchesCommittedBoard()
        {
            GameSession.RequestLevel("c2-l07");
            yield return SceneManager.LoadSceneAsync("Gameplay");
            var game = Object.FindObjectOfType<GameplayController>();
            game.Game.PlayLevelIntros = false;
            Assert.IsTrue(game.LoadLevel("c2-l07"));
            yield return null;
            Assert.IsTrue(game.Game.TryPlace(0,0));
            Assert.IsTrue(game.Game.TryPlace(1,1));
            foreach (var index in new[] {0,2})
            {
                var plant = Plant(index);
                var level = game.State;
                var before = level.OccupancySnapshot();
                var moves = level.MovesUsed;
                Assert.IsTrue(game.Placement.BeginDrag(plant));
                var point = Slot(1).transform.position;
                game.PreviewDrop(plant, point);
                game.PreviewDrop(plant, plant.GetComponent<PlantNeedBubble>().Panel.position);
                Assert.IsFalse(ReadWishStates(plant).Any(v => v));
                game.PreviewDrop(plant, point);
                var predicted = ReadWishStates(plant);
                CollectionAssert.AreEqual(before, level.OccupancySnapshot());
                Assert.AreEqual(moves, level.MovesUsed);
                Assert.IsTrue(game.Placement.TryResolve(plant, point));
                AssertPrediction(plant, predicted, level);
            }
        }

        private static void CheckBubble(PlantRuntime plant, LevelRuntime level)
        {
            var bubble = plant.GetComponent<PlantNeedBubble>();
            var needs = plant.Definition.needs;
            bubble.SendMessage("Show", plant);
            int count = needs.Count(n => n.type != PlantNeedType.Position);
            Assert.AreEqual(count, bubble.IconCount, plant.Definition.plantId);
            Assert.AreEqual(count > 0, bubble.IsVisible);
            var occupancy = level.OccupancySnapshot();
            var items = count == 0 ? new Transform[0] : bubble.Panel.Cast<Transform>()
                .Where(c => c.name.StartsWith("Need_")).ToArray();
            Assert.AreEqual(count, items.Length);
            if (count > 0)
            {
                Assert.IsEmpty(bubble.Panel.GetComponentsInChildren<TMP_Text>(true));
                var tray = GameObject.Find("GardenFlowerTray").GetComponent<SpriteRenderer>().bounds;
                foreach (var r in bubble.Panel.GetComponentsInChildren<SpriteRenderer>())
                {
                    Assert.Greater(r.bounds.min.y, tray.max.y, level.LevelId);
                    Assert.Less(r.bounds.max.y, plant.Board.BoardArea.yMin, level.LevelId);
                }
            }
            int satisfied = 0, shown = 0;
            foreach (var need in needs)
            {
                var expected = NeedEvaluator.EvaluateNeed(need, level.PositionOf(plant.Index), level.Definition, occupancy);
                if (expected) satisfied++;
                if (need.type == PlantNeedType.Position) continue;
                var icon = items[shown++];
                Assert.AreEqual("Need_" + need.type, icon.name);
                Assert.IsNull(icon.Find("SatisfiedCheckStart"));
                var sprite = icon.Find("NeedIcon").GetComponent<SpriteRenderer>().sprite;
                if (need.type == PlantNeedType.Soil)
                    Assert.AreSame(ArtLibrary.Load(need.soil == SoilState.Wet ? "Pots/soil_wet" : "Pots/soil_dry"), sprite);
                if (need.type == PlantNeedType.Near || need.type == PlantNeedType.Avoid)
                {
                    Assert.AreEqual("Circle", sprite.texture.name);
                    Assert.IsNotNull(icon.Find("Relationship"));
                }
                Assert.AreEqual(expected, icon.Find("NeedIcon").GetComponent<SpriteRenderer>().color.a > .99f, plant.Definition.plantId);
            }
            Assert.AreEqual(level.MoodOf(plant.Index), PlantMoodEvaluator.Get(satisfied, needs.Count, true));
            bubble.SendMessage("Hide");
        }
#endif

        private static void AssertSoilIcon(PlantRuntime plant, string spriteName)
        {
            var bubble = plant.GetComponent<PlantNeedBubble>();
            Assert.IsTrue(bubble.IsVisible);
            Assert.AreEqual(plant.Definition.needs.Count(n => n.type != PlantNeedType.Position), bubble.IconCount);
            Assert.IsNull(bubble.Panel.Find("Need_Position"));
            var icon = bubble.Panel.Find("Need_Soil/NeedIcon").GetComponent<SpriteRenderer>();
            Assert.AreSame(ArtLibrary.Load("Pots/" + spriteName), icon.sprite);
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
