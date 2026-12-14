using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.TestTools;
namespace TreeMates
{
    public sealed class GameplayFlowTests
    {
        private bool unlockAll;

        // These flows check real progression locks, so the playtest unlock flag stays off here.
        [SetUp] public void LockByProgress()
        {
            unlockAll = DevSettings.Current && DevSettings.Current.unlockAllLevels;
            if (DevSettings.Current) DevSettings.Current.unlockAllLevels = false;
        }

        [TearDown] public void RestoreUnlockFlag()
        {
            if (DevSettings.Current) DevSettings.Current.unlockAllLevels = unlockAll;
        }

        private IEnumerator Load()
        {
            PlayerProgress.Shared.ResetAll();
            PlayerProgress.Shared.seeds = 1000;
            GameSession.RequestLevel("level-01");
            SceneManager.LoadScene("Gameplay");
            yield return null;
            yield return null;
        }
        private static PlantRuntime Plant(int index) => System.Array.Find(Object.FindObjectsOfType<PlantRuntime>(),p=>p.Index==index);
        private static SlotRuntime Slot(int index) => System.Array.Find(Object.FindObjectsOfType<SlotRuntime>(),s=>s.Index==index);
        private static TMP_Text Status() => System.Array.Find(Object.FindObjectsOfType<TextMeshProUGUI>(),t=>t.name=="GameState");
        private static TMP_Text Label(string name) => System.Array.Find(Object.FindObjectsOfType<TextMeshProUGUI>(),t=>t.name==name);
        private static GameObject FindAny(string name)
        {
            foreach(var item in Object.FindObjectsOfType<Transform>(true)) if(item.name==name) return item.gameObject;
            return null;
        }
        [UnityTest] public IEnumerator PointerCommandsEmitOfficialEventsAndPresentCommittedState()
        {
            yield return Load(); var controller=Object.FindObjectOfType<GameplayController>(); var game=controller.Game;
            Assert.AreEqual("GameManager",controller.gameObject.name);
            Assert.IsNotNull(GameObject.Find("LevelManager")); Assert.IsNotNull(GameObject.Find("BoardRoot")); Assert.IsNotNull(GameObject.Find("WaitingArea"));
            Assert.IsNotNull(GameObject.Find("Main Camera")); Assert.IsNotNull(GameObject.Find("Canvas"));
            Assert.IsNotNull(Object.FindObjectOfType<EventSystem>()); Assert.IsNotNull(Object.FindObjectOfType<UnityEngine.InputSystem.UI.InputSystemUIInputModule>());
            Assert.IsNotNull(controller.GetComponent<GameplayEventLogger>()); Assert.IsNotNull(Object.FindObjectOfType<HUDView>());
            Assert.IsNotNull(Object.FindObjectOfType<MoveCounterView>()); Assert.IsNotNull(Object.FindObjectOfType<ConditionProgressView>());
            Assert.IsNotNull(Object.FindObjectOfType<GameStateView>()); Assert.IsNotNull(Object.FindObjectOfType<WinLossPanel>());
            Assert.IsNotNull(Object.FindObjectOfType<LevelNavigationUI>());
            foreach(var label in new[] { "LevelName", "MovesUsed", "MoveLimit", "ConditionsCompleted", "TotalConditions", "GameState" })
                Assert.IsNotNull(Label(label),"Missing TMP label: "+label);
            foreach(var button in new[] { "RestartButton", "HintButton", "NextLevelButton", "PreviousLevelButton", "SelectLevelButton", "LevelSelect", "LevelSelectPanel" }) Assert.IsNotNull(FindAny(button),"Missing navigation element: "+button);
            Assert.AreEqual(10,FindAny("LevelSelect").transform.childCount);
            Assert.IsFalse(FindAny("LevelSelectPanel").activeSelf,"Level Select is a modal, not permanent board content.");
            Assert.IsFalse(FindAny("PreviousLevelButton").activeSelf,"Previous Level is hidden on Level 1.");
            Assert.AreEqual(0,Object.FindObjectsOfType<Text>(true).Length,"Gameplay must not contain Legacy Text components.");
            int picked=0,attempted=0,committed=0,rejected=0,moves=0,conditions=0;
            game.Events.PlantPickedUp+=e=>picked++; game.Events.PlacementAttempted+=e=>attempted++; game.Events.PlacementCommitted+=e=>committed++;
            game.Events.PlacementRejected+=e=>rejected++; game.Events.MoveCountChanged+=e=>moves++; game.Events.ConditionStateChanged+=e=>conditions++;
            var plant=Plant(0); var target=Slot(0); var drag=plant.GetComponent<PlantDragController>();
            var pointer=new PointerEventData(EventSystem.current) { position=controller.WorldCamera.WorldToScreenPoint(plant.transform.position) };
            drag.OnPointerDown(pointer); Assert.AreEqual(0,picked); Assert.IsFalse(plant.IsDragging);
            pointer.position=controller.WorldCamera.WorldToScreenPoint(target.transform.position); drag.OnDrag(pointer); Assert.AreEqual(1,picked); Assert.IsTrue(plant.IsDragging); drag.OnPointerUp(pointer);
            Assert.AreEqual(1,attempted); Assert.AreEqual(1,committed); Assert.AreEqual(0,rejected); Assert.AreEqual(1,moves); Assert.AreEqual(1,conditions);
            Assert.AreSame(target,plant.CurrentSlot); Assert.AreSame(plant,target.Occupant); Assert.AreEqual(controller.SeatedPosition(target),plant.transform.position);
            Assert.IsFalse(controller.TryDropWorld(1,new Vector2(20,20))); Assert.AreEqual(2,attempted); Assert.AreEqual(1,rejected);
            Assert.AreEqual(1,game.Current.MovesUsed); Assert.AreEqual(1,moves); Assert.AreEqual(1,conditions); Assert.AreEqual(Strings.Format("state", Strings.Get("playing")),Status().text);
            Assert.AreEqual(Strings.Format("movesUsed", 1),Label("MovesUsed").text); Assert.AreEqual(Strings.Format("moveLimit", 10),Label("MoveLimit").text);
            Assert.AreEqual(Strings.Format("conditionsCompleted", 1),Label("ConditionsCompleted").text); Assert.AreEqual(Strings.Format("conditionsTotal", 2),Label("TotalConditions").text);
            GameObject.Find("HintButton").GetComponent<Button>().onClick.Invoke();
            Assert.AreEqual(1, game.Current.PositionOf(1));
            Assert.AreEqual(1, game.Current.MovesUsed);
            Assert.AreEqual(GameState.Won, game.Current.Status);
            Assert.AreEqual(30, game.Current.SeedsAwarded);
            Assert.AreEqual(Strings.Format("seedsBalance", 1000), Label("SeedsSummary").text);
            StringAssert.Contains(game.Current.SlotIdAt(1), Label("HintMessage").text);
            Assert.IsTrue(Plant(1).GetComponent<PlantView>().HintHighlighted);
            Assert.IsTrue(GameplayTestLogging.Messages.Exists(m=>m.Contains("PlacementCommitted") && m.Contains("level-01-plant-0")));
            Assert.IsTrue(GameplayTestLogging.Messages.Exists(m=>m.Contains("PlacementRejected") && m.Contains("InvalidSlot")));
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator FinalMoveVictoryLossAndDirectModelRestartUpdateWorldAndHud()
        {
            yield return Load(); var controller=Object.FindObjectOfType<GameplayController>();
            Assert.IsTrue(controller.LoadLevel("level-02"));
            var game=controller.Game;
            var limit = game.Current.MoveLimit;
            // Every placement costs a move (GDD 2.4): spend all but three, ending with plant 0 in pot 2.
            var detour = limit - 3;
            for (var move = 0; move < detour; move++)
            {
                Assert.IsTrue(game.TryPlace(0, (detour - 1 - move) % 2 == 0 ? 2 : 0));
            }

            Assert.AreEqual(limit - 3, game.Current.MovesUsed);
            Assert.IsTrue(game.TryPlace(1, 1));
            Assert.IsTrue(game.TryPlace(2, 0));
            Assert.IsTrue(game.TryPlace(0, 0));
            Assert.AreEqual(limit, game.Current.MovesUsed);
            Assert.AreEqual(GameState.Won, game.Current.Status);
            Assert.AreEqual(Strings.Format("state", Strings.Get("won")), Status().text);
            Assert.IsTrue(FindAny("VictoryPanel").activeSelf);
            Assert.IsFalse(FindAny("DefeatPanel").activeSelf);
            Assert.IsTrue(FindAny("NextLevelButton").activeSelf);
            Assert.IsFalse(FindAny("PreviousLevelButton").activeSelf);
            Assert.IsFalse(FindAny("HintButton").activeSelf);
            Assert.IsFalse(FindAny("SelectLevelButton").activeSelf);
            Assert.AreEqual(controller.SeatedPosition(Slot(2)), Plant(2).transform.position);
            Assert.IsTrue(controller.LoadLevel("level-02"));
            Assert.AreEqual(GameState.Playing, game.Current.Status);
            Assert.AreEqual(Strings.Format("movesUsed", 0), Label("MovesUsed").text);
            Assert.IsFalse(FindAny("VictoryPanel").activeSelf);
            Assert.IsTrue(FindAny("PreviousLevelButton").activeSelf);
            Assert.IsTrue(FindAny("HintButton").activeSelf);
            Assert.IsTrue(FindAny("SelectLevelButton").activeSelf);
            Assert.AreEqual(Strings.Format("conditionsCompleted", 0),Label("ConditionsCompleted").text); Assert.AreEqual(Strings.Format("conditionsTotal", 3),Label("TotalConditions").text);
            Assert.IsFalse(FindAny("NextLevelButton").activeSelf);
            for(int i=0;i<3;i++) { Assert.IsNull(Plant(i).CurrentSlot); Assert.AreEqual(PlantVisualState.Normal,Plant(i).GetComponent<PlantView>().State); }
            for(int i=0;i<limit;i++) Assert.IsTrue(game.TryPlace(0,i%2==0 ? 0 : 2));
            Assert.AreEqual(GameState.Lost,game.Current.Status); Assert.AreEqual(Strings.Format("state", Strings.Get("lost")),Status().text);
            Assert.IsTrue(FindAny("DefeatPanel").activeSelf); Assert.IsFalse(FindAny("NextLevelButton").activeSelf);
            Assert.IsFalse(FindAny("PreviousLevelButton").activeSelf); Assert.IsFalse(FindAny("HintButton").activeSelf); Assert.IsFalse(FindAny("SelectLevelButton").activeSelf);
            Assert.IsFalse(game.TryPlace(1,0)); FindAny("RestartButton").GetComponent<Button>().onClick.Invoke();
            Assert.AreEqual(limit,game.Current.MovesUsed); for(int i=0;i<game.Current.SlotCount;i++) Assert.IsNull(Slot(i).Occupant);
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator NextLevelAppearsAfterVictoryAndLoadsById()
        {
            yield return Load(); var controller=Object.FindObjectOfType<GameplayController>(); var game=controller.Game;
            Assert.IsFalse(FindAny("NextLevelButton").activeSelf);
            Assert.IsTrue(game.TryPlace(0,0)); Assert.IsTrue(game.TryPlace(1,1));
            Assert.AreEqual(GameState.Won,game.Current.Status); Assert.IsTrue(FindAny("NextLevelButton").activeSelf);
            FindAny("NextLevelButton").GetComponent<Button>().onClick.Invoke();
            Assert.AreEqual("level-02",game.Current.LevelId); Assert.AreEqual(3,game.Current.PlantCount); Assert.IsFalse(FindAny("NextLevelButton").activeSelf);
            Assert.IsTrue(FindAny("PreviousLevelButton").activeSelf); Assert.IsTrue(FindAny("LevelSelect").transform.GetChild(1).GetComponent<Button>().interactable);
            Assert.IsFalse(FindAny("LevelSelect").transform.GetChild(2).GetComponent<Button>().interactable);
            Assert.AreEqual(game.Current.Definition.displayName,Label("LevelName").text); Assert.AreEqual(Strings.Format("movesUsed", 0),Label("MovesUsed").text);
            Assert.IsFalse(FindAny("VictoryPanel").activeSelf);
            FindAny("SelectLevelButton").GetComponent<Button>().onClick.Invoke(); Assert.IsTrue(FindAny("LevelSelectPanel").activeSelf);
            FindAny("LevelSelect").transform.GetChild(1).GetComponent<Button>().onClick.Invoke(); Assert.AreEqual("level-02",game.Current.LevelId);
            FindAny("PreviousLevelButton").GetComponent<Button>().onClick.Invoke(); Assert.AreEqual("level-01",game.Current.LevelId); Assert.AreEqual(game.Current.Definition.displayName,Label("LevelName").text);
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator PauseAndModelRestartCancelDragWithoutChargingMoves()
        {
            yield return Load(); var controller=Object.FindObjectOfType<GameplayController>(); var game=controller.Game;
            var plant=Plant(0); var start=plant.transform.position;
            var pointer=new PointerEventData(EventSystem.current) { position=controller.WorldCamera.WorldToScreenPoint(start) };
            var drag=plant.GetComponent<PlantDragController>(); drag.OnPointerDown(pointer);
            pointer.position=controller.WorldCamera.WorldToScreenPoint(Slot(0).transform.position); drag.OnDrag(pointer);
            game.SetPaused(true); Assert.IsFalse(plant.IsDragging); Assert.AreEqual(start,plant.transform.position); Assert.AreEqual(Strings.Format("state", Strings.Get("paused")),Status().text);
            Assert.AreEqual(0,game.Current.MovesUsed); drag.OnPointerUp(pointer); game.SetPaused(false);
            pointer.position=controller.WorldCamera.WorldToScreenPoint(start); drag.OnPointerDown(pointer);
            pointer.position=controller.WorldCamera.WorldToScreenPoint(Slot(0).transform.position); drag.OnDrag(pointer);
            Assert.IsTrue(plant.IsDragging);
            game.Restart(); Assert.IsFalse(plant.IsDragging); Assert.IsNull(controller.Placement.ActivePlant); Assert.AreEqual(start,plant.transform.position);
            Assert.AreEqual(0,game.Current.MovesUsed);
            pointer.position=controller.WorldCamera.WorldToScreenPoint(start); drag.OnPointerDown(pointer);
            pointer.position = controller.WorldCamera.WorldToScreenPoint(Slot(0).transform.position);
            drag.OnDrag(pointer);
            Assert.IsTrue(plant.IsDragging, "Restart must release pointer ownership for a new pickup.");
            drag.CancelDrag();
            LogAssert.NoUnexpectedReceived();
        }
    }
}
