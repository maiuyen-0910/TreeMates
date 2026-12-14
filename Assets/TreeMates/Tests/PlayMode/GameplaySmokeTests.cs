using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TreeMates
{
    public sealed class GameplaySmokeTests
    {
        private bool previousUnlock;
        private string savedProgress;

        [SetUp]
        public void ClearCampaignProgress()
        {
            previousUnlock = DevSettings.Current.unlockAllLevels;
            DevSettings.Current.unlockAllLevels = false;
            savedProgress = PlayerProgress.Shared.ToJson();
            PlayerProgress.Shared.ResetAll();
            Telemetry.SetConsent(false);
            GameSession.ConsumeRequestedLevel();
        }

        [TearDown]
        public void RestoreCampaignProgress()
        {
            DevSettings.Current.unlockAllLevels = previousUnlock;
            JsonUtility.FromJsonOverwrite(savedProgress, PlayerProgress.Shared);
            PlayerProgress.Shared.Save();
            GameSession.ConsumeRequestedLevel();
        }

        [UnityTest]
        public IEnumerator SplashOpensLevelOneOnFirstLaunchAndMenuOnLaterLaunch()
        {
            yield return SceneManager.LoadSceneAsync(GameSession.SplashScene);
            yield return null;
            Assert.IsNotNull(GameObject.Find("SplashCanvas"));
            yield return WaitForScene(GameSession.GameplayScene);
            var controller = Object.FindObjectOfType<GameplayController>();
            Assert.That(controller.Catalog, Is.SameAs(Resources.Load<LevelCatalog>("GameCatalog")));
            Assert.AreEqual("c1-l01", controller.State.LevelId);
            Assert.AreEqual(2, Object.FindObjectsOfType<PlantView>().Length);
            Assert.AreEqual(2, Object.FindObjectsOfType<SlotView>().Length);
            Assert.IsNotNull(Object.FindObjectOfType<InputSystemUIInputModule>());

            yield return SceneManager.LoadSceneAsync(GameSession.SplashScene);
            yield return WaitForScene(GameSession.StartScene);
            Assert.IsNotNull(GameObject.Find("PlayButton"));
        }

        [UnityTest]
        public IEnumerator MenuOpensChaptersMapAndLevelOneThenVictoryContinuesToLevelTwo()
        {
            yield return SceneManager.LoadSceneAsync(GameSession.StartScene);
            yield return null;
            Click("PlayButton");
            yield return WaitForScene(GameSession.ChapterScene);
            Assert.AreEqual(5, GameObject.Find("ChapterCards").transform.childCount);
            Assert.IsTrue(Button("ChapterCard1").interactable);
            Assert.IsFalse(Button("ChapterCard2").interactable);
            Click("ChapterCard1");
            Assert.IsNotNull(GameObject.Find("LevelMap"));
            Assert.IsTrue(Button("LevelPot1").interactable);
            Assert.IsFalse(Button("LevelPot2").interactable);

            Click("LevelPot1");
            yield return WaitForScene(GameSession.GameplayScene);
            var controller = Object.FindObjectOfType<GameplayController>();
            Assert.AreEqual("c1-l01", controller.State.LevelId);
            Solve(controller);
            yield return WaitForObject("VictoryPopup");
            Assert.AreEqual(30, PlayerProgress.Shared.seeds);
            Assert.AreEqual(Strings.Format("plusNumber", 30), GameObject.Find("SeedsAwarded").GetComponent<TMP_Text>().text);
            Assert.AreEqual(3, controller.Progress.BestStars(0));
            Click("NextLevelButton");
            yield return null;
            Assert.AreEqual("c1-l02", controller.State.LevelId);
            Assert.That(controller.State.MovesUsed, Is.Zero);
            Assert.IsFalse(controller.Progress.IsChapterUnlocked(2));
        }

        [UnityTest]
        public IEnumerator ResumePopupRestoresPlacementAndCanAbandonAnotherAttempt()
        {
            yield return LoadCampaignLevel("c1-l01");
            var controller = Object.FindObjectOfType<GameplayController>();
            var solution = controller.State.Definition.referenceSolution[0];
            Assert.IsTrue(controller.Game.TryPlace(
                Array.FindIndex(controller.State.Definition.plants, item => item.plantId == solution.plantId),
                Array.FindIndex(controller.State.Definition.slots, item => item.slotId == solution.slotId)));
            var occupied = controller.State.OccupancySnapshot();
            Click("HomeButton");
            Assert.AreEqual(GameState.Paused, controller.State.Status);
            Click("PauseMapButton");
            yield return WaitForScene(GameSession.ChapterScene);
            Click("ChapterBackButton");
            Click("ChapterBackButton");
            yield return WaitForScene(GameSession.StartScene);
            Click("PlayButton");
            Assert.IsNotNull(GameObject.Find("ResumePopup"));
            Assert.AreEqual(Strings.Format("shortLevelTitle", 1, 1), GameObject.Find("ResumeLevel").GetComponent<TMP_Text>().text);
            Click("ResumePlayButton");
            yield return WaitForScene(GameSession.GameplayScene);

            controller = Object.FindObjectOfType<GameplayController>();
            CollectionAssert.AreEqual(occupied, controller.State.OccupancySnapshot());
            Assert.IsFalse(controller.Game.IsIntroPlaying);
            yield return SceneManager.LoadSceneAsync(GameSession.StartScene);
            yield return null;
            Click("PlayButton");
            Click("AbandonButton");
            yield return WaitForScene(GameSession.ChapterScene);
            Assert.IsFalse(PlayerProgress.Shared.TryGetUnfinished(out _));
        }

        [UnityTest]
        public IEnumerator HintWithEmptyBagAndNoSeedsShowsShortfallWithoutChangingBoard()
        {
            yield return LoadCampaignLevel("c1-l06");
            var controller = Object.FindObjectOfType<GameplayController>();
            var occupancy = controller.State.OccupancySnapshot();
            Click("HintButton");
            Assert.IsNotNull(GameObject.Find("NotEnoughSeedsPopup"));
            Assert.AreEqual(Strings.Format("needSeedsFor", PlayerProgress.HintPrice, Strings.Get("hint")),
                GameObject.Find("MissingSeedsMessage").GetComponent<TMP_Text>().text);
            Assert.IsNull(GameObject.Find("AdButton"));
            CollectionAssert.AreEqual(occupancy, controller.State.OccupancySnapshot());
            Click("LaterButton");
            Assert.AreEqual(GameState.Playing, controller.State.Status);
        }

        [UnityTest]
        public IEnumerator DefeatBonusChargesSeedsAndResumesTheSameCampaignBoard()
        {
            PlayerProgress.Shared.seeds = PlayerProgress.ExtraMovesPrice;
            yield return LoadCampaignLevel("c1-l08");
            var controller = Object.FindObjectOfType<GameplayController>();
            var board = controller.State;
            var limit = board.MoveLimit;
            for (var i = 0; i < limit; i++)
            {
                Assert.IsTrue(controller.Game.TryPlace(0, i % 2));
            }

            Assert.AreEqual(GameState.Lost, board.Status);
            Assert.IsNotNull(GameObject.Find("DefeatPopup"));
            Assert.IsNull(GameObject.Find("AdButton"));
            var placements = board.OccupancySnapshot();
            Click("ResultAddMovesButton");
            Assert.AreSame(board, controller.State);
            Assert.AreEqual(GameState.Playing, board.Status);
            Assert.AreEqual(limit + PlayerProgress.ExtraMovesAmount, board.MoveLimit);
            Assert.AreEqual(0, PlayerProgress.Shared.seeds);
            CollectionAssert.AreEqual(placements, board.OccupancySnapshot());
            Assert.IsNull(GameObject.Find("DefeatPopup"));
        }

        [UnityTest]
        public IEnumerator BonusGiftIsDisplayedAndCreditedOnlyOnFirstWin()
        {
            yield return LoadCampaignLevel("c1-l05");
            var controller = Object.FindObjectOfType<GameplayController>();
            Solve(controller);
            yield return WaitForObject("VictoryPopup");
            Click("ReplayButton");
            Assert.IsNotNull(GameObject.Find("BonusRewardPopup"));
            Assert.AreEqual(80, PlayerProgress.Shared.seeds);
            // GDD S22: the bar shows the gift only once it has flown in.
            Assert.AreEqual("30", SeedLabel());
            Click("ClaimButton");
            Assert.IsNotNull(GameObject.Find("RewardFlight"));
            Assert.AreEqual(5, Object.FindObjectsOfType<Image>().Count(image => image.name == "FlyingSeed"));
            yield return WaitForGone("RewardFlight");
            Assert.AreEqual("80", SeedLabel());
            Assert.AreEqual("c1-l05", controller.State.LevelId);

            Solve(controller);
            yield return WaitForObject("VictoryPopup");
            Assert.AreEqual(Strings.Format("plusNumber", 0), GameObject.Find("SeedsAwarded").GetComponent<TMP_Text>().text);
            Click("NextLevelButton");
            Assert.IsNull(GameObject.Find("BonusRewardPopup"));
            Assert.AreEqual("c1-l06", controller.State.LevelId);
            Assert.AreEqual(80, PlayerProgress.Shared.seeds);
        }

        [UnityTest]
        public IEnumerator ChallengeGiftUnlocksNextChapterAndOpensItsMap()
        {
            var chapter = Resources.Load<LevelCatalog>("GameCatalog").chapters[0];
            for (var i = 0; i < chapter.levels.Length - 1; i++)
            {
                PlayerProgress.Shared.RecordVictory(chapter.levels[i], 3, false);
            }
            var before = PlayerProgress.Shared.seeds;
            yield return LoadCampaignLevel("c1-l12");
            var controller = Object.FindObjectOfType<GameplayController>();
            Assert.IsFalse(controller.Progress.IsChapterUnlocked(2));
            Solve(controller);
            yield return WaitForObject("VictoryPopup");
            Assert.IsTrue(controller.Progress.IsChapterUnlocked(2));
            Assert.IsFalse(controller.Progress.IsChapterUnlocked(3));
            Click("NextLevelButton");
            Assert.IsNotNull(GameObject.Find("ChallengeRewardPopup"));
            Assert.AreEqual(before + 130, PlayerProgress.Shared.seeds);
            Assert.AreEqual(1, PlayerProgress.Shared.hints);
            Assert.AreEqual(1, PlayerProgress.Shared.extraMoves);
            Assert.Contains(1, PlayerProgress.Shared.unlockedJournalPages);

            Assert.AreEqual((before + 30).ToString(), SeedLabel());
            Assert.IsFalse(Badge("HintButton").activeSelf);
            Click("ClaimButton");
            Assert.IsNotNull(GameObject.Find("FlyingHint"));
            Assert.IsNotNull(GameObject.Find("FlyingMoves"));
            Assert.IsNull(GameObject.Find("ChapterUnlockedPopup"));
            yield return WaitForObject("ChapterUnlockedPopup");
            Assert.AreEqual((before + 130).ToString(), SeedLabel());
            Assert.IsTrue(Badge("HintButton").activeSelf);
            Assert.IsTrue(Badge("AddMovesButton").activeSelf);
            Click("GoChapterButton");
            yield return WaitForScene(GameSession.ChapterScene);
            Assert.IsNotNull(GameObject.Find("LevelMap"));
            Assert.IsTrue(Button("LevelPot1").interactable);
            Assert.IsFalse(Button("LevelPot2").interactable);
            Assert.AreEqual(Strings.Format("chapterTitle", 2, Strings.Get("chapterGarden")),
                GameObject.Find("ChapterTitle").GetComponent<TMP_Text>().text);
        }

        [UnityTest]
        public IEnumerator PlaytestAccessSkipsTheChapterNoticeAndStillGrantsChallengeRewards()
        {
            DevSettings.Current.unlockAllLevels = true;
            yield return LoadCampaignLevel("c1-l12");
            var controller = Object.FindObjectOfType<GameplayController>();
            Solve(controller);
            yield return WaitForObject("VictoryPopup");
            Click("NextLevelButton");
            Assert.IsNotNull(GameObject.Find("ChallengeRewardPopup"));
            Assert.AreEqual(100 + controller.State.Stars * 10, PlayerProgress.Shared.seeds);
            Assert.AreEqual(1, PlayerProgress.Shared.hints);
            Assert.AreEqual(1, PlayerProgress.Shared.extraMoves);
            Assert.Contains(1, PlayerProgress.Shared.unlockedJournalPages);

            Click("ClaimButton");
            Assert.IsNull(GameObject.Find("ChapterUnlockedPopup"));
            yield return WaitForScene(GameSession.ChapterScene);
            Assert.IsNotNull(GameObject.Find("LevelMap"));
            Assert.IsTrue(Button("LevelPot12").interactable);
        }

        private static IEnumerator LoadCampaignLevel(string id)
        {
            GameSession.RequestLevel(id);
            yield return SceneManager.LoadSceneAsync(GameSession.GameplayScene);
            yield return null;
        }

        private static Button Button(string name)
        {
            var control = GameObject.Find(name);
            Assert.IsNotNull(control, name);
            return control.GetComponent<Button>();
        }

        private static void Click(string name)
        {
            Button(name).OnPointerClick(new PointerEventData(EventSystem.current));
        }

        private static void Solve(GameplayController controller)
        {
            var definition = controller.State.Definition;
            foreach (var placement in definition.referenceSolution)
            {
                var plant = Array.FindIndex(definition.plants, item => item.plantId == placement.plantId);
                var slot = Array.FindIndex(definition.slots, item => item.slotId == placement.slotId);
                if (controller.State.PositionOf(plant) != slot)
                {
                    Assert.IsTrue(controller.Game.TryPlace(plant, slot), definition.levelId);
                }
            }

            Assert.AreEqual(GameState.Won, controller.State.Status);
        }

        private static IEnumerator WaitForScene(string scene)
        {
            var timeout = Time.realtimeSinceStartup + 8f;
            while ((SceneManager.GetActiveScene().name != scene || GameObject.Find("LeafTransition")) &&
                Time.realtimeSinceStartup < timeout)
            {
                yield return null;
            }

            yield return null;
            Assert.AreEqual(scene, SceneManager.GetActiveScene().name);
            Assert.IsNull(GameObject.Find("LeafTransition"));
        }

        private static string SeedLabel() =>
            GameObject.Find("CampaignGameplayCanvas").GetComponentsInChildren<TMP_Text>()
                .First(label => label.name == "SeedsSummary").text;

        private static GameObject Badge(string button) => Button(button).transform.Find("InventoryBadge").gameObject;

        private static IEnumerator WaitForGone(string name)
        {
            var timeout = Time.realtimeSinceStartup + 6f;
            while (GameObject.Find(name) && Time.realtimeSinceStartup < timeout)
            {
                yield return null;
            }
            Assert.IsNull(GameObject.Find(name), name);
        }

        private static IEnumerator WaitForObject(string name)
        {
            var timeout = Time.realtimeSinceStartup + 6f;
            while (!GameObject.Find(name) && Time.realtimeSinceStartup < timeout)
            {
                yield return null;
            }
            Assert.IsNotNull(GameObject.Find(name), name);
        }
    }
}
