using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
namespace TreeMates
{
    public sealed class ScreenNavigationTests
    {
        private static IEnumerator Frames() { yield return null; yield return null; yield return null; }
        private static GameObject Element(string name)
        { foreach(var item in Object.FindObjectsOfType<Transform>(true)) if(item.name==name) return item.gameObject; return null; }
        private static void Solve(GameplayController controller)
        {
            foreach(var placement in controller.State.Definition.referenceSolution)
            {
                int plant=-1,slot=-1;
                for(int i=0;i<controller.State.PlantCount;i++) if(controller.State.PlantIdAt(i)==placement.plantId) plant=i;
                for(int i=0;i<controller.State.SlotCount;i++) if(controller.State.SlotIdAt(i)==placement.slotId) slot=i;
                Assert.IsTrue(controller.Game.TryPlace(plant,slot));
            }
        }
        [UnityTest] public IEnumerator VictoryOpensSeparateResultsAndNextLoadsCatalogSuccessor()
        {
            GameSession.RequestLevel("level-01"); SceneManager.LoadScene(GameSession.GameplayScene); yield return Frames();
            var controller=Object.FindObjectOfType<GameplayController>(); Solve(controller); yield return Frames();
            Assert.AreEqual(GameSession.ResultsScene,SceneManager.GetActiveScene().name); Assert.IsNull(Object.FindObjectOfType<GameplayController>());
            Assert.AreEqual(GameState.Won,GameSession.Result.State); Assert.AreEqual(2,GameSession.Result.MovesUsed);
            Assert.AreEqual("Tuyệt vời!",Element("ResultTitle").GetComponent<TMP_Text>().text);
            Assert.IsTrue(Element("ResultNextButton").activeSelf);
            Assert.AreEqual(3, GameSession.Result.Stars);
            yield return new WaitForSecondsRealtime(1.3f);
            Assert.IsNotNull(Element("AwardedStar1"));
            Assert.IsNotNull(Element("AwardedStar2"));
            Assert.IsNotNull(Element("AwardedStar3"));
            Element("ResultNextButton").GetComponent<Button>().onClick.Invoke(); yield return Frames();
            controller=Object.FindObjectOfType<GameplayController>(); Assert.AreEqual("level-02",controller.State.LevelId); Assert.AreEqual(0,controller.State.MovesUsed);
            Element("HomeButton").GetComponent<Button>().onClick.Invoke(); yield return Frames();
            Assert.AreEqual(GameSession.StartScene,SceneManager.GetActiveScene().name); LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator DefeatAtTheMoveLimitCanReplayTheSameLevel()
        {
            GameSession.RequestLevel("level-01"); SceneManager.LoadScene(GameSession.GameplayScene); yield return Frames();
            var controller=Object.FindObjectOfType<GameplayController>();
            var limit = controller.State.MoveLimit;
            // Every placement costs a move (GDD 2.4); the last one lands in pot 1.
            for(int move=0;move<limit;move++) Assert.IsTrue(controller.Game.TryPlace(1,(limit-1-move)%2==0 ? 1 : 0));
            Assert.AreEqual(GameState.Lost,controller.State.Status); Assert.IsTrue(controller.State.ConditionOf(1),"A correct flower can still be part of a loss when the full garden is incomplete at the move limit.");
            yield return Frames();
            Assert.AreEqual(GameSession.GameplayScene, SceneManager.GetActiveScene().name);
            Assert.IsTrue(Element("DefeatPanel").activeInHierarchy);
            Element("ReplayButton").GetComponent<Button>().onClick.Invoke(); yield return Frames();
            controller=Object.FindObjectOfType<GameplayController>(); Assert.AreEqual("level-01",controller.State.LevelId); Assert.AreEqual(0,controller.State.MovesUsed);
            Assert.AreEqual(-1,controller.State.PositionOf(1)); Assert.AreEqual(GameState.Playing,controller.State.Status); LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator DefeatBonusClosesPopupAndResumesTheSameBoard()
        {
            GameSession.RequestLevel("level-01");
            SceneManager.LoadScene(GameSession.GameplayScene);
            yield return Frames();

            var controller = Object.FindObjectOfType<GameplayController>();
            var board = controller.State;
            var limit = board.MoveLimit;
            for (var move = 0; move < limit; move++)
            {
                Assert.IsTrue(controller.Game.TryPlace(1, move % 2));
            }

            Assert.AreEqual(GameState.Lost, board.Status);
            yield return Frames();
            var panel = Element("DefeatPanel");
            Assert.IsTrue(panel.activeInHierarchy);
            var bonus = Element("ResultAddMovesButton").GetComponent<Button>();
            Assert.IsTrue(bonus.isActiveAndEnabled && bonus.IsInteractable());
            var occupiedSlot = board.PositionOf(1);
            bonus.OnPointerClick(new PointerEventData(EventSystem.current));
            yield return Frames();

            Assert.AreEqual(GameSession.GameplayScene, SceneManager.GetActiveScene().name);
            Assert.IsFalse(panel.activeSelf);
            Assert.AreSame(board, controller.State);
            Assert.AreEqual(GameState.Playing, board.Status);
            Assert.AreEqual(limit, board.MovesUsed);
            Assert.AreEqual(limit + 3, board.MoveLimit);
            Assert.AreEqual(occupiedSlot, board.PositionOf(1));
            Assert.IsTrue(controller.Game.TryPlace(1, 1 - occupiedSlot));
            Assert.AreEqual(limit + 1, board.MovesUsed);
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator FinalCatalogVictoryHasNoNextAndHomeReturnsToStart()
        {
            GameSession.RequestLevel("level-10"); SceneManager.LoadScene(GameSession.GameplayScene); yield return Frames();
            Solve(Object.FindObjectOfType<GameplayController>()); yield return Frames();
            Assert.AreEqual(GameSession.ResultsScene,SceneManager.GetActiveScene().name); Assert.IsFalse(Element("ResultNextButton").activeSelf);
            Element("ResultHomeButton").GetComponent<Button>().onClick.Invoke(); yield return Frames();
            Assert.AreEqual(GameSession.StartScene,SceneManager.GetActiveScene().name); Assert.IsNotNull(Element("PlayButton")); LogAssert.NoUnexpectedReceived();
        }
    }
}
