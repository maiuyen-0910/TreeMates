using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TreeMates
{
    public sealed class LevelIntroTests
    {
        private static readonly string[] DemoLevels = { "demo-d1", "demo-d2", "demo-d3", "demo-d4", "demo-d5" };
        private const string LessonPref = "TreeMates.Onboarding.Lesson.";
        private const string DialoguePref = "TreeMates.Onboarding.Chapter.";
        private const string NeedPref = "TreeMates.Onboarding.CampaignNeed.";
        private string savedProgress;
        private bool previousSkipSetting;

        [SetUp]
        public void EnableIntros()
        {
            savedProgress = PlayerProgress.Shared.ToJson();
            previousSkipSetting = GameplayController.SkipIntroForTests;
            GameplayController.SkipIntroForTests = false;
            GameSession.ConsumeRequestedLevel();
            GameSession.RequestLevel(DemoLevels[0]);
            for (var chapter = 1; chapter <= 5; chapter++)
            {
                MarkSeen(DialoguePref + chapter);
            }

            for (var lesson = 1; lesson <= 4; lesson++)
            {
                PlayerProgress.Shared.seenOnboarding.Remove(LessonPref + "c1-l0" + lesson);
            }

            foreach (PlantNeedType type in System.Enum.GetValues(typeof(PlantNeedType)))
            {
                MarkSeen(NeedPref + type);
            }
        }

        [TearDown]
        public void RestoreIntroSetting()
        {
            GameplayController.SkipIntroForTests = previousSkipSetting;
            GameSession.ConsumeRequestedLevel();
            JsonUtility.FromJsonOverwrite(savedProgress, PlayerProgress.Shared);
            PlayerProgress.Shared.Save();
        }

        [UnityTest]
        public IEnumerator NaturalIntroFinishesAndRevealsBoard([ValueSource(nameof(DemoLevels))] string levelId)
        {
            yield return SceneManager.LoadSceneAsync(GameSession.GameplayScene);
            yield return null;
            var controller = Object.FindObjectOfType<GameplayController>();
            Assert.IsNotNull(controller);
            var finishes = 0;
            LevelRuntime started = null;
            LevelRuntime finished = null;
            controller.Game.Events.LevelIntroStarted += level => started = level;
            controller.Game.Events.LevelIntroFinished += level =>
            {
                finishes++;
                finished = level;
                Assert.IsFalse(controller.Game.IsIntroPlaying);
                AssertFinalBoard(level);
            };

            Assert.IsTrue(controller.LoadLevel(levelId));
            Assert.AreSame(controller.State, started);
            AssertLockedBoard(controller);
            var deadline = Time.realtimeSinceStartup + 15f;
            var sawNpc = false;
            var sawEffect = false;
            var sawSoilTransition = false;
            var effectName = EffectName(controller.State.Definition.environment);
            while (controller.Game.IsIntroPlaying && Time.realtimeSinceStartup < deadline)
            {
                sawNpc |= Object.FindObjectOfType<NpcView>() != null;
                sawEffect |= GameObject.Find(effectName) != null;
                if (controller.State.Definition.IsNight)
                {
                    AssertNoNightGlow();
                    sawSoilTransition |= Object.FindObjectsOfType<SlotRuntime>().Any(slot =>
                    {
                        var lit = new BoardConditions(controller.State.Definition, slot.Index).IsLit;
                        var color = Soil(slot).color;
                        return lit && color.r > Hex("AAA0B1").r && color.r < Hex("FFF1C4").r;
                    });
                }

                if (controller.State.Definition.environment == EnvironmentType.Spray)
                {
                    Assert.IsNull(GameObject.Find("RainDrop"));
                }

                // While drops still fall every covered pot shows its umbrella; they fade once the rain stops.
                var rainDrop = GameObject.Find("RainDrop");
                if (controller.State.Definition.environment == EnvironmentType.Rain &&
                    rainDrop != null && rainDrop.GetComponent<SpriteRenderer>().enabled)
                {
                    Assert.AreEqual(controller.State.Definition.rainCovered.Length, CountVisibleUmbrellas());
                }

                yield return null;
            }

            Assert.IsTrue(sawNpc);
            Assert.IsTrue(sawEffect, effectName);
            if (controller.State.Definition.IsNight)
            {
                Assert.IsTrue(sawSoilTransition);
            }

            Assert.AreEqual(1, finishes);
            Assert.AreSame(started, finished);
            AssertPlayable(controller);
        }

        [UnityTest]
        public IEnumerator SkipButtonRevealsBoardImmediately([ValueSource(nameof(DemoLevels))] string levelId)
        {
            yield return SceneManager.LoadSceneAsync(GameSession.GameplayScene);
            yield return null;
            var controller = Object.FindObjectOfType<GameplayController>();
            Assert.IsNotNull(controller);
            Assert.IsTrue(controller.LoadLevel(levelId));
            AssertLockedBoard(controller);
            // Let the replacement sequence start before clicking its actual UI button.
            yield return null;
            yield return null;

            var finishes = 0;
            controller.Game.Events.LevelIntroFinished += level =>
            {
                finishes++;
                Assert.AreSame(controller.State, level);
                AssertFinalBoard(level);
            };

            var control = GameObject.Find("SkipIntroButton");
            Assert.IsNotNull(control);
            Assert.AreEqual("Bỏ qua", control.GetComponentInChildren<TMP_Text>().text);
            control.GetComponent<Button>().OnPointerClick(new PointerEventData(EventSystem.current)
            {
                button = PointerEventData.InputButton.Left
            });
            Assert.AreEqual(1, finishes);
            AssertPlayable(controller);
            yield return null;
            Assert.AreEqual(1, finishes);
        }

        [UnityTest]
        public IEnumerator FirstCampaignLevelGuidesOnlyHighlightedTouchesAndPersistsCompletion()
        {
            yield return OpenCampaignLevel("c1-l01");
            TapControl("SkipIntroButton");
            yield return UntilVisible("TutorialTarget");
            var controller = Object.FindObjectOfType<GameplayController>();
            var plant = Object.FindObjectsOfType<PlantRuntime>().Single(item => item.Index == 0);
            var other = Object.FindObjectsOfType<PlantRuntime>().Single(item => item.Index == 1);
            var pot = Object.FindObjectsOfType<SlotRuntime>().Single(item => item.Index == 0);
            var wrongPot = Object.FindObjectsOfType<SlotRuntime>().Single(item => item.Index == 1);

            Assert.AreEqual(Strings.Get("tutorialSelect"), Caption());
            var target = (RectTransform)GameObject.Find("TutorialTarget").transform;
            var corner = RectTransformUtility.WorldToScreenPoint(null, target.TransformPoint(target.rect.max * .9f));
            Assert.AreEqual("OnboardingBlocker", Raycast(corner).gameObject.name);
            var otherPosition = controller.WorldCamera.WorldToScreenPoint(other.transform.position);
            Assert.AreEqual("OnboardingBlocker", Raycast(otherPosition).gameObject.name);
            Assert.IsFalse(controller.Game.TryPlace(plant.Index, pot.Index));
            TapControl("TutorialTarget");
            yield return Until(() => Caption() == Strings.Get("tutorialPot"));
            Assert.IsFalse(plant.GetComponent<PlantNeedBubble>().IsVisible);
            Assert.IsTrue(pot.GetComponent<SlotView>().IsWishGlowing);
            Assert.IsTrue(wrongPot.GetComponent<SlotView>().IsWishGlowing);
            var wrongPosition = controller.WorldCamera.WorldToScreenPoint(wrongPot.transform.position);
            Assert.AreEqual("OnboardingBlocker", Raycast(wrongPosition).gameObject.name);
            Assert.AreEqual(-1, controller.State.PositionOf(plant.Index));

            TapControl("TutorialTarget");
            yield return Until(() => controller.State.PositionOf(plant.Index) == pot.Index);
            Assert.AreEqual(1, controller.State.MovesUsed);
            Assert.AreEqual(PlantMood.Happy, plant.GetComponent<PlantView>().Mood);
            Assert.IsTrue(controller.Game.IsIntroPlaying);
            TapControl("TutorialTarget");
            yield return Until(() => !controller.Game.IsIntroPlaying);
            Assert.IsTrue(PlayerProgress.Shared.HasSeen(LessonPref + "c1-l01"));
            Assert.IsTrue(controller.Game.TryPlace(other.Index, wrongPot.Index));

            Assert.IsTrue(controller.LoadLevel("c1-l01"));
            yield return UntilVisible("SkipIntroButton");
            TapControl("SkipIntroButton");
            Assert.IsFalse(controller.Game.IsIntroPlaying);
            Assert.IsNull(GameObject.Find("CampaignTutorial"));
        }

        [UnityTest]
        public IEnumerator SkippingTheFirstLessonDoesNotPlaceAPlant()
        {
            yield return OpenCampaignLevel("c1-l01");
            TapControl("SkipIntroButton");
            yield return UntilVisible("SkipTutorialButton");
            TapControl("SkipTutorialButton");
            var controller = Object.FindObjectOfType<GameplayController>();
            yield return Until(() => !controller.Game.IsIntroPlaying);
            Assert.AreEqual(-1, controller.State.PositionOf(0));
            Assert.IsTrue(PlayerProgress.Shared.HasSeen(LessonPref + "c1-l01"));
        }

        [UnityTest]
        public IEnumerator PositionAndSoilLessonsSuppressTheirWishPopups()
        {
            var progress = PlayerProgress.Shared;
            progress.seenOnboarding.Remove(NeedPref + PlantNeedType.Position);
            progress.seenOnboarding.Remove(NeedPref + PlantNeedType.Soil);
            yield return OpenCampaignLevel("c1-l02");
            TapControl("SkipIntroButton");
            yield return UntilVisible("TutorialTarget");
            var controller = Object.FindObjectOfType<GameplayController>();
            var plant = Object.FindObjectsOfType<PlantRuntime>()
                .Single(item => item.Index == 0);
            var pots = Object.FindObjectsOfType<SlotRuntime>();
            Assert.AreEqual(Strings.Get("tutorialPositionSelect"), Caption());
            Assert.AreEqual("TutorialTarget", Raycast(controller.WorldCamera.WorldToScreenPoint(plant.transform.position)).gameObject.name);
            Assert.IsFalse(pots.Any(pot => pot.GetComponent<SlotView>().IsWishGlowing));
            TapControl("TutorialTarget");
            yield return Until(() => Caption() == Strings.Get("tutorialPositionPot"));
            Assert.IsFalse(plant.GetComponent<PlantNeedBubble>().IsVisible);
            var highlighted = pots.Single(pot =>
                Raycast(controller.WorldCamera.WorldToScreenPoint(pot.transform.position)).gameObject.name == "TutorialTarget");
            Assert.IsTrue(highlighted.GetComponent<SlotView>().IsWishGlowing);
            TapControl("TutorialTarget");
            yield return Until(() => Caption() == Strings.Get("tutorialMood"));
            Assert.AreEqual(highlighted.Index, controller.State.PositionOf(plant.Index));
            Assert.AreEqual(1, controller.State.MovesUsed);
            Assert.IsFalse(pots.Any(pot => pot.GetComponent<SlotView>().IsWishGlowing));
            TapControl("TutorialTarget");
            yield return Until(() => !controller.Game.IsIntroPlaying);
            Assert.IsTrue(progress.HasSeen(NeedPref + PlantNeedType.Position));

            progress.seenOnboarding.Remove(LessonPref + "c2-l05");
            Assert.IsTrue(controller.LoadLevel("c2-l05"));
            yield return UntilVisible("SkipIntroButton");
            TapControl("SkipIntroButton");
            yield return Until(() => Caption() == Strings.Get("tutorialWet"));
            TapControl("TutorialTarget");
            yield return Until(() => Caption() == Strings.Get("tutorialDry"));
            TapControl("TutorialTarget");
            yield return Until(() => !controller.Game.IsIntroPlaying);
            Assert.IsTrue(progress.HasSeen(NeedPref + PlantNeedType.Soil));
        }

        [UnityTest]
        public IEnumerator SwapLessonChargesEachPlacementWithoutAnotherLesson()
        {
            yield return OpenCampaignLevel("c1-l04");
            TapControl("SkipIntroButton");
            yield return UntilVisible("TutorialTarget");
            var controller = Object.FindObjectOfType<GameplayController>();
            for (var step = 0; step < 4; step++)
            {
                TapControl("TutorialTarget");
                yield return null;
                yield return null;
            }
            Assert.AreEqual(2, controller.State.MovesUsed);
            Assert.AreEqual(2, controller.State.PositionOf(0));
            Assert.AreEqual(0, controller.State.PositionOf(2));
            TapControl("TutorialTarget");
            yield return Until(() => Caption() == Strings.Get("tutorialSwap"));
            TapControl("TutorialTarget");
            yield return Until(() => !controller.Game.IsIntroPlaying);
            Assert.AreEqual(3, controller.State.MovesUsed);
            Assert.AreEqual(0, controller.State.PositionOf(0));
            Assert.AreEqual(2, controller.State.PositionOf(2));
            Assert.IsNull(GameObject.Find("TutorialTarget"));
        }

        [UnityTest]
        public IEnumerator ClockRunsWithoutConsentAndStopsDuringIntroAndPause()
        {
            Telemetry.SetConsent(false);
            PlayerProgress.Shared.seenOnboarding.Remove(LessonPref + "c1-l08");
            yield return OpenCampaignLevel("c1-l08");
            TapControl("SkipIntroButton");
            yield return UntilVisible("TutorialTarget");
            var game = Object.FindObjectOfType<GameplayController>().Game;
            Assert.IsNull(GameObject.Find("TimeSummary"));
            var controller = Object.FindObjectOfType<GameplayController>();
            yield return new WaitForSecondsRealtime(1.1f);
            Assert.AreEqual(0, controller.ElapsedPlaySeconds);
            TapControl("TutorialTarget");
            yield return Until(() => !game.IsIntroPlaying);
            yield return Until(() => controller.ElapsedPlaySeconds != 0);
            game.SetPaused(true);
            var held = controller.ElapsedPlaySeconds;
            yield return new WaitForSecondsRealtime(1.1f);
            Assert.AreEqual(held, controller.ElapsedPlaySeconds);
            game.SetPaused(false);
            yield return Until(() => controller.ElapsedPlaySeconds != held);
            Assert.IsFalse(Telemetry.Active);
        }

        [UnityTest]
        public IEnumerator BoosterTutorialsGiveOneFreeTrial()
        {
            yield return OpenCampaignLevel("c1-l09");
            TapControl("SkipIntroButton");
            var controller = Object.FindObjectOfType<GameplayController>();
            var profile = PlayerProgress.Shared;
            foreach (var id in new[] { "c1-l06", "c1-l08" })
            {
                profile.seenOnboarding.Remove(LessonPref + id + (id == "c1-l06" ? ".hint" : id == "c2-l03" ? ".wet" : ""));
                Assert.IsTrue(controller.LoadLevel(id));
                yield return UntilVisible("SkipIntroButton");
                TapControl("SkipIntroButton");
                yield return UntilVisible("TutorialTarget");
                var seeds = profile.seeds;
                var hints = profile.hints;
                var moves = profile.extraMoves;
                var limit = controller.State.MoveLimit;
                TapControl("TutorialTarget");
                yield return Until(() => !controller.Game.IsIntroPlaying);
                Assert.AreEqual(seeds, profile.seeds);
                Assert.AreEqual(hints, profile.hints);
                Assert.AreEqual(moves, profile.extraMoves);
                if (id == "c1-l06")
                {
                    Assert.IsTrue(controller.State.HintUsed);
                    Assert.AreEqual(0, controller.State.MovesUsed);
                    Assert.AreEqual(1, controller.State.OccupancySnapshot().Count(i => i >= 0));
                }
                else
                {
                    Assert.AreEqual(limit + 3, controller.State.MoveLimit);
                    Assert.IsTrue(controller.State.Moves.BonusUsed);
                }
            }
        }

        [UnityTest]
        public IEnumerator GardenIntroStaysOnTheFloorAndClearOfTheHud()
        {
            yield return OpenCampaignLevel("c2-l07");
            var game = Object.FindObjectOfType<GameplayController>();
            foreach (var id in new[] { "c2-l07", "c2-l08", "c2-l10", "c2-l12", "c5-l12" })
            {
                if (id != game.State.LevelId)
                {
                    Assert.IsTrue(game.LoadLevel(id));
                }
                yield return UntilVisible(game.State.Definition.environment == EnvironmentType.Sun ? "SunRays" : "SprayArcDrop");
                Canvas.ForceUpdateCanvases();
                var corners = new Vector3[4];
                GameObject.Find("SeedCounter").GetComponent<RectTransform>().GetWorldCorners(corners);
                var counterBottom = corners[0].y;
                GameObject.Find("SkipIntroButton").GetComponent<RectTransform>().GetWorldCorners(corners);
                Assert.Less(corners[1].y, counterBottom, id);

                var farmer = GameObject.Find("IntroNpc").transform.Find("CharacterArt").GetComponent<SpriteRenderer>().bounds;
                Assert.LessOrEqual(farmer.max.y, game.BoardArea.yMax, id);
                Assert.GreaterOrEqual(farmer.min.x, game.BoardArea.xMin, id);
                foreach (var slot in Object.FindObjectsOfType<SlotRuntime>())
                {
                    var pot = slot.transform.Find("PotBody").GetComponent<SpriteRenderer>().bounds;
                    Assert.IsFalse(farmer.Intersects(pot), id);
                }
                TapControl("SkipIntroButton");
                Assert.IsFalse(game.Game.IsIntroPlaying, id);
            }
        }

        [UnityTest]
        public IEnumerator PracticeLevelsStartWithAnUntouchedTrayAndNoTutorial()
        {
            yield return OpenCampaignLevel("c1-l09");
            TapControl("SkipIntroButton");
            var controller = Object.FindObjectOfType<GameplayController>();
            var progress = PlayerProgress.Shared;
            progress.seenOnboarding.Remove(NeedPref + PlantNeedType.Near);
            foreach (var id in new[] { "c2-l02", "c2-l04", "c2-l06", "c3-l02" })
            {
                progress.seenOnboarding.Remove(LessonPref + id);
                Assert.IsTrue(controller.LoadLevel(id));
                yield return UntilVisible("SkipIntroButton");
                TapControl("SkipIntroButton");
                Assert.IsFalse(controller.Game.IsIntroPlaying, id);
                Assert.IsNull(GameObject.Find("CampaignTutorial"), id);
                Assert.IsNull(GameObject.Find("WishPopup"), id);
                Assert.AreEqual(0, controller.State.MovesUsed);
                Assert.IsTrue(controller.State.OccupancySnapshot().All(i => i < 0));
                Assert.IsFalse(progress.HasSeen(LessonPref + id));
                Assert.IsTrue(controller.Game.TryPlace(0, 0), id);
            }
        }

        [UnityTest]
        public IEnumerator PreviousFourPotSprinklerSaveOpensTheNewLessonWithProgressIntact()
        {
            yield return OpenCampaignLevel("c1-l09");
            TapControl("SkipIntroButton");
            var controller = Object.FindObjectOfType<GameplayController>();
            var progress = PlayerProgress.Shared;
            var seeds = progress.seeds;
            JsonUtility.FromJsonOverwrite("{\"unfinished\":{\"levelId\":\"c2-l03\"," +
                "\"plantIds\":[\"c2-l03-plant-0\",\"c2-l03-plant-1\",\"c2-l03-plant-2\",\"c2-l03-plant-3\"]," +
                "\"slotIds\":[\"c2-l03-slot-0\",\"\",\"\",\"\"],\"movesUsed\":1}}", progress);
            Assert.IsTrue(controller.Resume());
            Assert.AreEqual("c2-l03", controller.State.LevelId);
            Assert.AreEqual(6, controller.State.PlantCount);
            Assert.AreEqual(0, controller.State.MovesUsed);
            Assert.AreEqual(seeds, progress.seeds);
            yield return UntilVisible("SkipIntroButton");
            TapControl("SkipIntroButton");
            if (controller.Game.IsIntroPlaying)
            {
                yield return UntilVisible("SkipTutorialButton");
                TapControl("SkipTutorialButton");
            }
            yield return Until(() => !controller.Game.IsIntroPlaying);
        }

        [UnityTest]
        public IEnumerator SprinklerPointsOnlyAtWateredPotsAndDoesNotSpendMoves()
        {
            const string id = "c2-l03";
            MarkSeen(LessonPref + id);
            PlayerProgress.Shared.seenOnboarding.Remove(LessonPref + id + ".wet");
            yield return OpenCampaignLevel(id);
            TapControl("SkipIntroButton");
            yield return UntilVisible("TutorialTarget");
            var controller = Object.FindObjectOfType<GameplayController>();
            var pots = Object.FindObjectsOfType<SlotRuntime>();
            Assert.AreEqual(6, pots.Length);
            foreach (var step in new[] { 1, 2 })
            {
                var key = step == 1 ? "tutorialSprinkler" : "tutorialSprinklerDiagonal";
                yield return Until(() => Caption() == Strings.Get(key));
                Canvas.ForceUpdateCanvases();
                var aimed = pots.Single(p => p.Definition.gridPosition == new Vector2Int(step, 0));
                var screen = controller.WorldCamera.WorldToScreenPoint(aimed.transform.position);
                Assert.AreEqual("TutorialTarget", Raycast(screen).gameObject.name);
                if (step == 2)
                {
                    var left = pots.Single(p => p.Definition.gridPosition == Vector2Int.zero);
                    Assert.AreEqual("OtherWetPot", Raycast(controller.WorldCamera.WorldToScreenPoint(left.transform.position)).gameObject.name);
                }
                foreach (var pot in pots)
                {
                    var cell = pot.Definition.gridPosition;
                    var shouldGlow = cell.y == 0 && ((cell.x == 1) == (step == 1));
                    Assert.AreEqual(shouldGlow, pot.GetComponent<SlotView>().IsWishGlowing, cell.ToString());
                    if (cell.y != 0)
                    {
                        var dry = controller.WorldCamera.WorldToScreenPoint(pot.transform.position);
                        Assert.AreNotEqual("TutorialTarget", Raycast(dry).gameObject.name);
                    }
                }
                Assert.AreEqual(step * GameTuning.Current.sprinklerGuideDrops,
                    Object.FindObjectsOfType<Image>().Count(i => i.name.StartsWith("SprinklerGuideDrop_") && i.enabled));
                TapControl(step == 1 ? "TutorialTarget" : "OtherWetPot");
            }
            yield return Until(() => !controller.Game.IsIntroPlaying);
            Assert.AreEqual(0, controller.State.MovesUsed);
            Assert.IsFalse(pots.Any(p => p.GetComponent<SlotView>().IsWishGlowing));
            Assert.IsNull(GameObject.Find("SprinklerGuideDrop_0_0"));
            Assert.IsTrue(PlayerProgress.Shared.HasSeen(LessonPref + id + ".wet"));
        }

        [UnityTest]
        public IEnumerator DedicatedLessonsAppearOnceAndOnlyOnAssignedBoards()
        {
            yield return OpenCampaignLevel("c1-l09");
            var controller = Object.FindObjectOfType<GameplayController>();
            TapControl("SkipIntroButton");
            Assert.IsFalse(controller.Game.IsIntroPlaying);
            foreach (var id in new[] { "c1-l03", "c1-l05", "c1-l06", "c1-l08", "c2-l03",
                "c2-l05", "c3-l05", "c4-l01", "c4-l07", "c5-l01" })
            {
                PlayerProgress.Shared.seenOnboarding.Remove(LessonPref + id + (id == "c1-l06" ? ".hint" : id == "c2-l03" ? ".wet" : ""));
                Assert.IsTrue(controller.LoadLevel(id));
                yield return UntilVisible("SkipIntroButton");
                TapControl("SkipIntroButton");
                yield return UntilVisible("TutorialTarget");
                Assert.IsTrue(controller.Game.IsIntroPlaying, id);
                if (id == "c1-l06")
                {
                    Assert.AreEqual(Strings.Get("tutorial_hint"), Caption());
                }
                if (id == "c1-l08")
                {
                    Assert.AreEqual(Strings.Get("tutorial_extra_moves"), Caption());
                }
                TapControl("SkipTutorialButton");
                yield return Until(() => !controller.Game.IsIntroPlaying);
                Assert.IsTrue(PlayerProgress.Shared.HasSeen(LessonPref + id + (id == "c1-l06" ? ".hint" : id == "c2-l03" ? ".wet" : "")));
                Assert.IsTrue(controller.LoadLevel(id));
                yield return UntilVisible("SkipIntroButton");
                TapControl("SkipIntroButton");
                Assert.IsFalse(controller.Game.IsIntroPlaying, id);
            }
        }

        [UnityTest]
        public IEnumerator WishPopupUsesTheEncounteredValueAndPersistsByType()
        {
            var progress = PlayerProgress.Shared;
            progress.seenOnboarding.Remove(NeedPref + PlantNeedType.Soil);
            progress.seenOnboarding.Remove(NeedPref + PlantNeedType.Position);
            progress.seenOnboarding.Remove(NeedPref + PlantNeedType.Near);
            progress.seenOnboarding.Remove(NeedPref + PlantNeedType.Avoid);
            progress.seenOnboarding.Remove(NeedPref + PlantNeedType.Light);
            yield return OpenCampaignLevel("c1-l09");
            TapControl("SkipIntroButton");
            Assert.IsNull(GameObject.Find("WishPopup"));
            var controller = Object.FindObjectOfType<GameplayController>();
            foreach (var example in new[]
            {
                new[] { "c2-l01", "", "Near" },
                new[] { "c3-l01", "", "Avoid" }
            })
            {
                progress.seenOnboarding.Remove(LessonPref + example[0]);
                Assert.IsTrue(controller.LoadLevel(example[0]));
                // Wait for the skip button to be laid out before tapping it.
                yield return UntilVisible("SkipIntroButton");
                TapControl("SkipIntroButton");
                yield return UntilVisible("WishDoneButton");
                // GDD 4: pictures only - the wish icon, a "met" card (smiling) and a "not met" card (crying).
                Assert.IsNull(GameObject.Find("WishText"));
                var illustration = GameObject.Find("WishIllustration").transform;
                var good = illustration.Find("WishGoodCard");
                var bad = illustration.Find("WishBadCard");
                Assert.AreSame(Resources.Load<Sprite>("Art/Faces/happy"),
                    good.Find("ExamplePlant/Face").GetComponent<Image>().sprite, example[0]);
                Assert.AreSame(Resources.Load<Sprite>("Art/Faces/cry"),
                    bad.Find("ExamplePlant/Face").GetComponent<Image>().sprite, example[0]);
                Assert.IsNotNull(good.Find("WishGoodMark"));
                Assert.IsNotNull(bad.Find("WishBadMark"));
                Assert.AreEqual(example[2] != "Position", illustration.Find("WishIcon") != null, example[0]);
                if (example[2] == "Near" || example[2] == "Avoid")
                {
                    Assert.IsNotNull(good.Find("NeighbourWished"));
                    Assert.IsNotNull(bad.Find("NeighbourWished"));
                }
                Assert.IsFalse(controller.Game.TryPlace(0, 0));
                TapControl("WishDoneButton");
                yield return Until(() => !controller.Game.IsIntroPlaying);
                Assert.IsTrue(progress.HasSeen(NeedPref + example[2]));
                Assert.IsTrue(controller.LoadLevel(example[0]));
                // Wait for the skip button to be laid out before tapping it.
                yield return UntilVisible("SkipIntroButton");
                TapControl("SkipIntroButton");
                Assert.IsFalse(controller.Game.IsIntroPlaying);
                Assert.IsNull(GameObject.Find("WishPopup"));
            }
        }

        [UnityTest]
        public IEnumerator ChapterFourLightsExplainAndIlluminateTheFinale()
        {
            PlayerProgress.Shared.seenOnboarding.Remove(DialoguePref + "4");
            PlayerProgress.Shared.seenOnboarding.Remove(LessonPref + "c4-l07");
            PlayerProgress.Shared.seenOnboarding.Remove(NeedPref + PlantNeedType.Light);
            MarkSeen(LessonPref + "c4-l01");
            yield return OpenCampaignLevel("c4-l01", "DialogueNextButton");
            var controller = Object.FindObjectOfType<GameplayController>();
            TapControl("DialogueNextButton");
            yield return Until(() => Speech() == Strings.Get("chapterDialogue4_2"));
            var line = GameObject.Find("DialogueText").GetComponent<TMP_Text>();
            line.ForceMeshUpdate();
            Assert.IsFalse(line.isTextTruncated);
            TapControl("DialogueNextButton");
            yield return UntilVisible("SkipIntroButton");
            TapControl("SkipIntroButton");
            yield return Until(() => !controller.Game.IsIntroPlaying);
            Assert.IsTrue(controller.LoadLevel("c4-l07"));
            yield return UntilVisible("SkipIntroButton");
            TapControl("SkipIntroButton");
            yield return Until(() => Caption() == Strings.Get("tutorialNight"));
            var text = GameObject.Find("TutorialText").GetComponent<TMP_Text>();
            text.ForceMeshUpdate();
            Assert.IsFalse(text.isTextTruncated);
            var lamp = GameObject.Find("Lamp");
            Assert.IsNotNull(lamp);
            var lampPosition = controller.WorldCamera.WorldToScreenPoint(lamp.transform.position);
            Assert.AreEqual("TutorialTarget", Raycast(lampPosition).gameObject.name);
            TapControl("TutorialTarget");
            yield return UntilVisible("WishDoneButton");
            Assert.IsNull(GameObject.Find("CampaignTutorial"));
            Assert.IsNotNull(GameObject.Find("WishIllustration"));
            Assert.IsNotNull(GameObject.Find("WishIcon"));
            TapControl("WishDoneButton");
            yield return Until(() => !controller.Game.IsIntroPlaying);
            Assert.IsTrue(PlayerProgress.Shared.HasSeen(NeedPref + PlantNeedType.Light));
            Assert.AreEqual(0, controller.State.MovesUsed);
            AssertFinalBoard(controller.State);
            foreach (var id in new[] { "c4-l07", "c4-l08", "c4-l10" })
            {
                Assert.IsTrue(controller.LoadLevel(id));
                yield return UntilVisible("SkipIntroButton");
                TapControl("SkipIntroButton");
                yield return Until(() => !controller.Game.IsIntroPlaying);
                Assert.IsNull(GameObject.Find("WishPopup"));
                Assert.IsNull(GameObject.Find("CampaignTutorial"));
                AssertFinalBoard(controller.State);
            }
            Assert.IsTrue(controller.LoadLevel("c4-l12"));
            yield return UntilVisible("SkipIntroButton");
            yield return Until(() => !controller.Game.IsIntroPlaying, 12f);
            AssertFinalBoard(controller.State);
            Assert.AreEqual(3, CountActiveFixtures("PoweredLamp"));
            Assert.AreEqual(12, Object.FindObjectsOfType<SlotView>().Count(p => !p.HasDarkOverlay));
            Assert.AreEqual(29, controller.State.Moves.Remaining);
        }

        [UnityTest]
        public IEnumerator ResizedChapterFourSavesRestartOnlyTheOldBoardAndResumeNewAttempts()
        {
            yield return OpenCampaignLevel("c4-l08");
            TapControl("SkipIntroButton");
            var controller = Object.FindObjectOfType<GameplayController>();
            var progress = PlayerProgress.Shared;
            var seeds = progress.seeds;
            var boards = new[]
            {
                (id: "c4-l08", oldCount: 12, newCount: 6),
                (id: "c4-l09", oldCount: 17, newCount: 12),
                (id: "c4-l10", oldCount: 4, newCount: 17)
            };
            foreach (var board in boards)
            {
                var snapshot = JsonUtility.FromJson<UnfinishedLevel>("{}");
                snapshot.levelId = board.id;
                snapshot.plantIds = Enumerable.Range(0, board.oldCount).Select(i => $"{board.id}-plant-{i}").ToArray();
                snapshot.slotIds = Enumerable.Repeat(string.Empty, board.oldCount).ToArray();
                snapshot.slotIds[0] = board.id + "-slot-0";
                snapshot.movesUsed = 1;
                JsonUtility.FromJsonOverwrite("{\"unfinished\":" + JsonUtility.ToJson(snapshot) + "}", progress);
                Assert.IsTrue(controller.Resume(), board.id);
                yield return UntilVisible("SkipIntroButton");
                TapControl("SkipIntroButton");
                yield return Until(() => !controller.Game.IsIntroPlaying);
                Assert.AreEqual(board.id, controller.State.LevelId);
                Assert.AreEqual(board.newCount, controller.State.PlantCount);
                Assert.AreEqual(0, controller.State.MovesUsed);
                Assert.AreEqual(seeds, progress.seeds);

                Assert.IsTrue(controller.Game.TryPlace(0, 0));
                controller.SaveAttempt();
                Assert.IsTrue(controller.Resume(), board.id);
                Assert.AreEqual(board.id, controller.State.LevelId);
                Assert.AreEqual(1, controller.State.MovesUsed);
                Assert.AreEqual(0, controller.State.PositionOf(0));
                Assert.AreEqual(seeds, progress.seeds);
            }
        }

        [UnityTest]
        public IEnumerator OlderNightLessonShowsOnlyTheMissingLightWishAndSkipClosesBothSteps()
        {
            const string id = "c4-l07";
            var progress = PlayerProgress.Shared;
            MarkSeen(LessonPref + id);
            progress.seenOnboarding.Remove(NeedPref + PlantNeedType.Light);
            yield return OpenCampaignLevel(id);
            var controller = Object.FindObjectOfType<GameplayController>();
            TapControl("SkipIntroButton");
            yield return UntilVisible("WishDoneButton");
            Assert.IsNull(GameObject.Find("TutorialTarget"));
            TapControl("SkipTutorialButton");
            yield return Until(() => !controller.Game.IsIntroPlaying);
            Assert.IsTrue(progress.HasSeen(NeedPref + PlantNeedType.Light));

            progress.seenOnboarding.Remove(LessonPref + id);
            progress.seenOnboarding.Remove(NeedPref + PlantNeedType.Light);
            Assert.IsTrue(controller.LoadLevel(id));
            yield return UntilVisible("SkipIntroButton");
            TapControl("SkipIntroButton");
            yield return UntilVisible("TutorialTarget");
            TapControl("SkipTutorialButton");
            yield return Until(() => !controller.Game.IsIntroPlaying);
            Assert.IsTrue(progress.HasSeen(NeedPref + PlantNeedType.Light));
            Assert.IsTrue(progress.HasSeen(LessonPref + id));
            Assert.IsNull(GameObject.Find("WishPopup"));
            Assert.AreEqual(0, controller.State.MovesUsed);
        }

        [UnityTest]
        public IEnumerator ChapterDialoguePrecedesWeatherAndCanAdvanceOrSkip()
        {
            PlayerProgress.Shared.seenOnboarding.Remove(DialoguePref + "2");
            yield return OpenCampaignLevel("c2-l01", "DialogueNextButton");
            var controller = Object.FindObjectOfType<GameplayController>();
            Assert.AreEqual(Strings.Get("chapterDialogue2_1"), Speech());
            Assert.IsNull(GameObject.Find("IntroWeather"));
            Assert.IsNull(GameObject.Find("SkipIntroButton"));
            Assert.IsTrue(controller.Game.IsIntroPlaying);
            TapControl("DialogueNextButton");
            yield return Until(() => Speech() == Strings.Get("chapterDialogue2_2"));
            Assert.AreEqual(Strings.Get("chuMa"), GameObject.Find("Speaker").GetComponent<TMP_Text>().text);
            Assert.IsNull(GameObject.Find("IntroWeather"));
            TapControl("SkipDialogueButton");
            yield return UntilVisible("SkipIntroButton");
            Assert.IsNull(GameObject.Find("ChapterDialogue"));
            Assert.IsNotNull(GameObject.Find("IntroWeather"));
            Assert.IsTrue(PlayerProgress.Shared.HasSeen(DialoguePref + "2"));
            TapControl("SkipIntroButton");

            Assert.IsTrue(controller.LoadLevel("c2-l01"));
            yield return UntilVisible("SkipIntroButton");
            Assert.IsNull(GameObject.Find("ChapterDialogue"));
        }

        private static IEnumerator OpenCampaignLevel(string id, string ready = "SkipIntroButton")
        {
            GameSession.RequestLevel(id);
            yield return SceneManager.LoadSceneAsync(GameSession.GameplayScene);
            yield return UntilVisible(ready);
        }

        [UnityTest]
        public IEnumerator HoldingAnUnselectedPlantShowsNeedsUntilRelease()
        {
            GameSession.RequestLevel("demo-d1");
            yield return SceneManager.LoadSceneAsync(GameSession.GameplayScene);
            yield return UntilVisible("SkipIntroButton");
            TapControl("SkipIntroButton");
            var controller = Object.FindObjectOfType<GameplayController>();
            var plant = Object.FindObjectsOfType<PlantRuntime>().Single(item => item.Index == 0);
            var bubble = plant.GetComponent<PlantNeedBubble>();
            var position = (Vector2)controller.WorldCamera.WorldToScreenPoint(plant.transform.position);
            var hit = Raycast(position);
            Assert.AreSame(plant.gameObject, hit.gameObject);
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = position,
                pointerPressRaycast = hit,
                button = PointerEventData.InputButton.Left
            };

            ExecuteEvents.Execute(hit.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            Assert.IsFalse(bubble.IsVisible);
            yield return Until(() => bubble.IsVisible);
            Assert.IsNull(controller.SelectedPlant);
            var icon = bubble.Panel.Find("Need_Soil");
            Assert.IsNull(icon.Find("SatisfiedCheckStart"));
            Assert.AreEqual(PlantNeedBubble.UnsatisfiedAlpha, icon.Find("NeedIcon").GetComponent<SpriteRenderer>().color.a, .001f);

            ExecuteEvents.Execute(hit.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            Assert.IsFalse(bubble.IsVisible);
            Assert.IsNull(controller.SelectedPlant);
            Assert.AreEqual(0, controller.State.MovesUsed);

            Assert.IsTrue(controller.Game.TryPlace(0, 0));
            var view = plant.GetComponent<PlantView>();
            yield return null;
            Assert.AreEqual(PlantMood.Happy, view.Mood);
            Assert.IsTrue(plant.GetComponentsInChildren<SpriteRenderer>()
                .Any(renderer => renderer.name == "HappyEffect" && renderer.enabled));

            var seated = (Vector2)controller.WorldCamera.WorldToScreenPoint(plant.transform.position);
            hit = Raycast(seated);
            Assert.AreSame(plant.gameObject, hit.gameObject);
            pointer.position = seated;
            pointer.pointerPressRaycast = hit;
            ExecuteEvents.Execute(hit.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            yield return Until(() => bubble.IsVisible);
            Assert.IsNull(icon.Find("SatisfiedCheckStart"));
            Assert.AreEqual(1f, icon.Find("NeedIcon").GetComponent<SpriteRenderer>().color.a, .001f);
            ExecuteEvents.Execute(hit.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            Assert.IsFalse(bubble.IsVisible);
            Assert.IsNull(controller.SelectedPlant);
        }

        private static void MarkSeen(string key) => PlayerProgress.Shared.MarkSeen(key);

        private static string Speech() => GameObject.Find("DialogueText")?.GetComponent<TMP_Text>().text;

        private static string Caption() => GameObject.Find("TutorialText")?.GetComponent<TMP_Text>().text;

        private static IEnumerator UntilVisible(string name) => Until(() => GameObject.Find(name) != null);

        private static IEnumerator Until(System.Func<bool> condition, float timeoutSeconds = 5f)
        {
            var deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (!condition() && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.IsTrue(condition(), "Timed out waiting for the onboarding UI.");
            yield return null;
        }

        private static RaycastResult Raycast(Vector2 position)
        {
            var results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, results);
            Assert.IsNotEmpty(results);
            return results[0];
        }

        private static void TapControl(string name)
        {
            Canvas.ForceUpdateCanvases();
            var control = GameObject.Find(name);
            Assert.IsNotNull(control, name);
            var rect = control.GetComponent<RectTransform>();
            var position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            var hit = Raycast(position);
            Assert.AreSame(control, hit.gameObject);
            ExecuteEvents.Execute(hit.gameObject, new PointerEventData(EventSystem.current)
            {
                position = position,
                button = PointerEventData.InputButton.Left
            }, ExecuteEvents.pointerClickHandler);
        }

        private static void AssertLockedBoard(GameplayController controller)
        {
            Assert.IsTrue(controller.Game.IsIntroPlaying);
            Assert.IsFalse(controller.Game.PickUp(0));
            Assert.IsFalse(controller.Game.TryPlace(0, 0));
            Assert.IsFalse(controller.Game.RequestHint());
            Assert.IsFalse(controller.Game.AddMoves(3));
            var pot = Object.FindObjectsOfType<SlotRuntime>().First(slot => slot.Index == 0);
            var plant = Object.FindObjectsOfType<PlantRuntime>().First(candidate => candidate.Index == 0);
            Assert.IsFalse(plant.CanInteract);
            Assert.IsFalse(controller.Placement.BeginDrag(plant));
            Assert.IsFalse(controller.TryDropWorld(0, pot.transform.position));
            Assert.AreEqual(-1, controller.State.PositionOf(0));
            Assert.AreEqual(0, controller.State.MovesUsed);

            foreach (var slot in Object.FindObjectsOfType<SlotRuntime>())
            {
                Assert.AreEqual(controller.State.Definition.IsNight ? Hex("AAA0B1") : Color.white, Soil(slot).color);
                Assert.IsFalse(slot.GetComponent<SlotView>().HasDarkOverlay);
                Assert.IsNull(slot.transform.Find("NightGlow"));
            }

            Assert.AreEqual(0, CountVisibleUmbrellas());
            Assert.AreEqual(0, CountActiveFixtures("PoweredLamp"));
            Assert.AreEqual(0, CountActiveFixtures("PoweredSprinkler"));
        }

        private static void AssertFinalBoard(LevelRuntime level)
        {
            var pots = Object.FindObjectsOfType<SlotRuntime>();
            Assert.AreEqual(level.SlotCount, pots.Length);
            foreach (var pot in pots)
            {
                var conditions = new BoardConditions(level.Definition, pot.Index);
                var soil = Soil(pot);
                Assert.AreSame(Resources.Load<Sprite>("Art/Pots/soil_dry"), soil.sprite, pot.name);
                Assert.AreEqual(conditions.IsLit ? Hex("FFF1C4") : Color.white, soil.color, pot.name);
                var wetSoil = soil.transform.Find("WetSoilSpread");
                Assert.AreEqual(conditions.IsWet, wetSoil != null, pot.name);
                if (wetSoil)
                {
                    var wetRenderer = wetSoil.GetComponent<SpriteRenderer>();
                    Assert.IsTrue(wetRenderer.enabled, pot.name);
                    Assert.AreSame(Resources.Load<Sprite>("Art/Pots/soil_wet"), wetRenderer.sprite, pot.name);
                }
                var dark = level.Definition.IsNight && !conditions.IsLit;
                Assert.AreEqual(dark, pot.GetComponent<SlotView>().HasDarkOverlay);
                var overlay = pot.transform.Find("NightOverlay");
                Assert.AreEqual(dark, overlay && overlay.GetComponent<SpriteRenderer>().enabled);
                Assert.IsNull(pot.transform.Find("NightGlow"));
            }

            AssertNoNightGlow();
            var board = pots[0].transform.parent;
            foreach (Transform child in board)
            {
                if (child.gameObject.activeSelf)
                {
                    Assert.IsTrue(child.GetComponent<SlotRuntime>() != null || child.name == "BoardFixtures", child.name);
                }
            }

            // GDD 3: umbrellas only cover pots while it rains; none stays on the revealed board.
            Assert.AreEqual(0, CountVisibleUmbrellas());
            var lamps = level.Definition.lampCells?.Length ?? 0;
            var sprinklers = level.Definition.sprayCells?.Length ?? 0;
            Assert.AreEqual(level.Definition.IsNight ? lamps : 0, CountActiveFixtures("PoweredLamp"));
            Assert.AreEqual(level.Definition.environment == EnvironmentType.Spray ? sprinklers : 0,
                CountActiveFixtures("PoweredSprinkler"));
        }

        private static void AssertNoNightGlow()
        {
            Assert.IsFalse(Object.FindObjectsOfType<Transform>(true)
                .Any(item => item.name == "LampHalo" || item.name == "NightGlow"));
        }

        private static int CountActiveFixtures(string name) =>
            Object.FindObjectsOfType<Transform>().Count(item => item.name == name);

        private static int CountVisibleUmbrellas() =>
            Object.FindObjectsOfType<SpriteRenderer>().Count(sprite => sprite.enabled &&
                sprite.name == "UmbrellaCanopy" && sprite.transform.parent.name == "RainUmbrella");

        private static void AssertPlayable(GameplayController controller)
        {
            Assert.IsFalse(controller.Game.IsIntroPlaying);
            Assert.IsNull(GameObject.Find("SkipIntroButton"));
            Assert.IsTrue(controller.Game.PickUp(0));
            Assert.IsTrue(controller.Game.TryPlace(0, 0));
            Assert.AreEqual(0, controller.State.PositionOf(0));
            Assert.AreEqual(1, controller.State.MovesUsed);
        }

        private static SpriteRenderer Soil(SlotRuntime pot) =>
            pot.transform.Find("Soil").GetComponent<SpriteRenderer>();

        private static Color Hex(string rgb)
        {
            Assert.IsTrue(ColorUtility.TryParseHtmlString("#" + rgb, out var color));
            return color;
        }

        private static string EffectName(EnvironmentType environment)
        {
            switch (environment)
            {
                case EnvironmentType.Rain:
                    return "RainDrop";
                case EnvironmentType.Spray:
                    return "SprayArcDrop";
                case EnvironmentType.Night:
                    return "PoweredLamp";
                default:
                    return "SunRays";
            }
        }
    }
}
