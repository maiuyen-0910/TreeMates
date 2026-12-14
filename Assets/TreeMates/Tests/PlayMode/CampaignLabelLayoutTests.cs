using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TreeMates
{
    public sealed class CampaignLabelLayoutTests
    {
        private bool previousUnlock;
        private bool previousSkipIntro;

#if UNITY_EDITOR
        private bool previousTemporaryProfile;
#else
        private string savedProfile;
#endif

        [SetUp]
        public void StartTemporaryProfile()
        {
            previousUnlock = DevSettings.Current.unlockAllLevels;
            DevSettings.Current.unlockAllLevels = false;
            previousSkipIntro = GameplayController.SkipIntroForTests;
            GameplayController.SkipIntroForTests = true;
#if UNITY_EDITOR
            previousTemporaryProfile = PlayerProgress.UseTemporaryProfile;
            PlayerProgress.UseTemporaryProfile = true;
#else
            savedProfile = PlayerProgress.Shared.ToJson();
#endif
            PlayerProgress.Shared.ResetAll();
            Telemetry.SetConsent(false);
        }

        [UnityTearDown]
        public IEnumerator RestoreProfile()
        {
            // Let gameplay finish its shutdown callbacks while the temporary profile is still active.
            yield return SceneManager.LoadSceneAsync(GameSession.StartScene);
            DevSettings.Current.unlockAllLevels = previousUnlock;
            GameplayController.SkipIntroForTests = previousSkipIntro;
#if UNITY_EDITOR
            PlayerProgress.UseTemporaryProfile = previousTemporaryProfile;
#else
            PlayerProgress.Shared.ResetAll();
            JsonUtility.FromJsonOverwrite(savedProfile, PlayerProgress.Shared);
            PlayerProgress.Shared.Save();
#endif
        }

        [UnityTest]
        public IEnumerator NotchAndSystemBarLeaveCampaignControlsInsideTheSafeArea()
        {
            var oldSize = PortraitViewport.OutputSize;
            var oldArea = PortraitViewport.OutputSafeArea;
            try
            {
                PortraitViewport.OutputSize = new Vector2Int(1080, 2340);
                PortraitViewport.OutputSafeArea = new Rect(24, 96, 1032, 2112);
                yield return SceneManager.LoadSceneAsync(GameSession.StartScene);
                yield return WaitFor("PlayButton");
                AssertInSafeArea("PlayButton", "SettingsButton", "journalButton");
                Click("SettingsButton");
                yield return null;
                AssertInSafeArea("CloseSettingsButton", "ResetProfileButton", "AboutButton");
                Click("CloseSettingsButton");
                Click("shopButton");
                yield return null;
                AssertInSafeArea("ShopPageBody", "PageBack", "BuyHintButton");
                Click("PageBack");
                Click("PlayButton");
                yield return WaitFor("ChaptersPage");
                AssertInSafeArea("ChapterBackButton", "ChapterViewport");
                Click("ChapterCard1");
                yield return WaitFor("LevelMap");
                AssertInSafeArea("LevelViewport", "LevelPot1");
                Click("LevelPot1");
                yield return WaitFor("TopBar");
                AssertInSafeArea("HomeButton", "HelpButton", "RestartButton", "HintButton", "AddMovesButton");
                Click("HomeButton");
                yield return null;
                AssertInSafeArea("PausePopupBody", "ContinueButton", "PauseMapButton");
            }
            finally
            {
                PortraitViewport.OutputSize = oldSize;
                PortraitViewport.OutputSafeArea = oldArea;
            }
        }

        private static void AssertInSafeArea(params string[] names)
        {
            Canvas.ForceUpdateCanvases();
            foreach (var name in names)
            {
                var target = GameObject.Find(name);
                Assert.That(target, Is.Not.Null, name);
                var rect = (RectTransform)target.transform;
                var canvas = rect.GetComponentInParent<Canvas>().rootCanvas.transform;
                var corners = new Vector3[4];
                rect.GetWorldCorners(corners);
                var center = (Vector2)PortraitViewport.Size * .5f;
                AssertInside(PortraitViewport.SafeArea, (Vector2)canvas.InverseTransformPoint(corners[0]) + center,
                    (Vector2)canvas.InverseTransformPoint(corners[2]) + center, name, 1f);
            }
        }

        [UnityTest]
        public IEnumerator VisibleLabelsFitCampaignScreensAndResultPopups()
        {
            var catalog = Resources.Load<LevelCatalog>("GameCatalog");
            Assert.That(catalog, Is.Not.Null);
            var progress = PlayerProgress.Shared;
            for (var i = 0; i < 6; i++)
            {
                progress.RecordVictory(catalog.chapters[0].levels[i], 3 - i % 3, false);
            }
            // 120 is baked into the reference menu artwork. Exercise the live counter.
            progress.seeds = 121;
            yield return SceneManager.LoadSceneAsync(GameSession.SplashScene);
            yield return WaitFor("LoadingBar");
            CheckLabels("Splash");

            yield return WaitFor("PlayButton");
            CheckLabels("Menu");
            Click("PlayButton");
            yield return WaitFor("ChaptersPage");
            CheckLabels("Chapter selection", "ActiveChapter/Label", "LockReasonPill/LockReason");
            Click("ChapterCard1");
            yield return WaitFor("LevelMap");
            CheckLabels("Level map");

            Assert.That(GameObject.Find("LevelPot8").GetComponent<Button>().interactable, Is.False);
            Click("LevelPot7");
            yield return WaitFor("TopBar");
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(GameSession.GameplayScene));
            Assert.That(Controller().State.LevelId, Is.EqualTo("c1-l07"));
            Assert.That(Controller().State.Definition.IsNight, Is.False);
            PlaceReferencePlants(Controller(), 2);
            CheckGameplayLabels("Day gameplay");
            yield return LoadLevel("c4-l10");
            Assert.That(Controller().State.Definition.IsNight, Is.True);
            PlaceReferencePlants(Controller(), 2);
            CheckGameplayLabels("Night gameplay");

            yield return LoadLevel("c1-l01");
            var controller = Controller();
            PlaceReferencePlants(controller, controller.State.Definition.referenceSolution.Length);
            Assert.That(controller.State.Status, Is.EqualTo(GameState.Won));
            yield return WaitFor("VictoryPopup");
            CheckLabels("Victory", "NextLevelButton/Label", "ReplayButton/Label", "ResultHomeButton/Label");

            progress.extraMoves = 0;
            yield return LoadLevel("c1-l08");
            controller = Controller();
            var limit = controller.State.MoveLimit;
            for (var i = 0; i < limit; i++)
            {
                Assert.That(controller.Game.TryPlace(0, i % 2), Is.True, $"Loss setup move {i}");
            }
            Assert.That(controller.State.Status, Is.EqualTo(GameState.Lost));
            yield return WaitFor("DefeatPopup");
            CheckLabels("Defeat", "ResultAddMovesButton/Label", "ReplayButton/Label", "ResultHomeButton/Label");

            yield return LoadLevel("c1-l07");
            Click("HomeButton");
            yield return WaitFor("PausePopup");
            CheckLabels("Pause", "TitleStrip/Title");
            foreach (var button in new[] { "ContinueButton", "ReplayButton", "PauseSettingsButton", "PauseMapButton" })
            {
                var action = GameObject.Find(button);
                Assert.That(action.GetComponent<Button>().interactable, Is.True, button);
                var label = action.GetComponentInChildren<TMP_Text>();
                if (label)
                {
                    Assert.That(label.text, Is.Not.Empty, button);
                }
                else
                {
                    Assert.That(action.GetComponent<Image>().sprite, Is.Not.Null, button);
                }
            }
            Assert.That(Controller().State.Status, Is.EqualTo(GameState.Paused));
            Assert.That(GameObject.Find("RestartButton").GetComponent<Button>().interactable, Is.False);
            Click("ContinueButton");
            Assert.That(Controller().State.Status, Is.EqualTo(GameState.Playing));
            Assert.That(GameObject.Find("RestartButton").GetComponent<Button>().interactable, Is.True);
        }

        [UnityTest]
        public IEnumerator DefeatOffersReplayWhenExtraMovesWereAlreadyUsed()
        {
            PlayerProgress.Shared.extraMoves = 1;
            yield return LoadLevel("c1-l08");
            var controller = Controller();
            Click("AddMovesButton");
            Assert.That(controller.State.Moves.BonusUsed, Is.True);

            var limit = controller.State.MoveLimit;
            for (var i = 0; i < limit; i++)
            {
                Assert.That(controller.Game.TryPlace(0, i % 2), Is.True);
            }

            yield return WaitFor("DefeatPopup");
            Assert.That(GameObject.Find("ResultAddMovesButton"), Is.Null);
            Assert.That(GameObject.Find("ReplayButton").GetComponent<Button>().interactable, Is.True);
            Click("ReplayButton");
            Assert.That(controller.State.LevelId, Is.EqualTo("c1-l08"));
            Assert.That(controller.State.Moves.BonusUsed, Is.False);
        }

        [UnityTest]
        public IEnumerator MetaPagesFitLabelsAndKeepProgressInSync()
        {
            var catalog = Resources.Load<LevelCatalog>("GameCatalog");
            var progress = PlayerProgress.Shared;
            progress.seeds = PlayerProgress.HintPrice;
            yield return SceneManager.LoadSceneAsync(GameSession.StartScene);
            yield return WaitFor("shopButton");

            Click("shopButton");
            CheckLabels("Shop", "PageTitlePill/Label", "BundleCard/BundleName",
                "BuyHintButton/Label", "BuyMovesButton/Label", "BuyBundleButton/Label");
            Assert.That(GameObject.Find("BuyBundleButton").GetComponent<Button>().interactable, Is.False);
            Click("BuyHintButton");
            Assert.That(progress.hints, Is.EqualTo(1));
            Assert.That(progress.seeds, Is.Zero);
            var buy = GameObject.Find("BuyHintButton").GetComponent<Button>();
            Assert.That(buy.interactable, Is.False);
            buy.onClick.Invoke();
            Assert.That(GameObject.Find("NotEnoughSeedsPopup"), Is.Null);
            Assert.That(progress.hints, Is.EqualTo(1));
            var expires = Time.realtimeSinceStartup + 5f;
            yield return new WaitUntil(() => buy.interactable || Time.realtimeSinceStartup >= expires);
            Click("BuyHintButton");
            yield return WaitFor("NotEnoughSeedsPopup");
            Assert.That(progress.hints, Is.EqualTo(1));
            CheckLabels("Shop insufficient seeds", "LaterButton/Label");
            Click("LaterButton");
            Click("PageBack");

            Click("SettingsButton");
            CheckLabels("Settings", "TitleStrip/Title", "colorShapesRow/Name",
                "LanguagePill/Label", "ResetProfileButton/Label", "SettingsHelpButton/Label");
            Click("AboutButton");
            CheckLabels("About", "Credit0/Label", "Credit1/Label", "Credit2/Label");
            Click("AboutPopupBody/Close");
            Click("SettingsHelpButton");
            CheckLabels("How to play", "TitleStrip/Title", "HelpRow6/Description", "HelpDoneButton/Label");
            // GDD S24: wish rows are pictures only and open the met / not met example cards.
            Assert.IsNull(GameObject.Find("HelpRow3").transform.Find("Description"));
            Click("HelpRow3");
            var cards = GameObject.Find("WishExamplePopup");
            Assert.IsNotNull(cards);
            Assert.IsNotNull(cards.transform.Find("WishPanel/WishIllustration/WishBadCard/NeighbourWished"));
            Click("WishDoneButton");
            yield return null;
            Assert.IsNull(GameObject.Find("WishExamplePopup"));
            var example = GameObject.Find("PositionExample").transform;
            Assert.AreSame(ArtLibrary.Load("Pots/empty"), example.GetComponent<Image>().sprite);
            Assert.IsNotNull(example.parent.Find("PotHalo"));
            Assert.AreEqual(0, example.childCount);
            Click("HelpDoneButton");
            Click("ResetProfileButton");
            CheckLabels("Reset profile", "KeepProfileButton/Label", "ConfirmResetButton/Label");
            Click("KeepProfileButton");
            Click("CloseSettingsButton");

            Click("plantBookButton");
            CheckLabels("Plant book (locked)", "ModelsHeading/Label", "EffectTile3/TileName");
            Assert.That(GameObject.Find("ModelTile2").GetComponent<Button>(), Is.Null);
            var beforeShop = progress.ToJson();
            Click("MyShopButton");
            CheckLabels("My shop", "MyShopPageBody/MyShopHeading", "MyShopBackToBook/Label");
            Assert.That(GameObject.Find("CurrentModels").transform.childCount, Is.EqualTo(progress.appearances.Length));
            Click("MyShopBackToBook");
            Assert.That(progress.ToJson(), Is.EqualTo(beforeShop));
            GameObject.Find("PlantBookPageBody/Close").GetComponent<Button>().onClick.Invoke();

            Click("journalButton");
            CheckLabels("Empty journal", "PagePaper/EmptyJournal", "PagePaper/UnlockReason");
            Assert.That(progress.readJournalPages, Is.Empty);
            Click("PageBack");

            progress.RecordVictory(catalog.chapters[0].levels[11], 3, false);
            progress.RecordVictory(catalog.chapters[1].levels[11], 2, false);
            Assert.That(progress.appearances[0].model, Is.EqualTo(2));
            Assert.That(progress.appearances[0].effect, Is.EqualTo(2));
            yield return SceneManager.LoadSceneAsync(GameSession.StartScene);
            yield return WaitFor("plantBookButton");
            Assert.That(GameObject.Find("plantBookButton/NewDot"), Is.Not.Null);
            Click("plantBookButton");
            Assert.That(progress.HasNewAppearance, Is.False);
            Assert.That(GameObject.Find("plantBookButton/NewDot"), Is.Null);
            CheckLabels("Plant book (unlocked)", "ModelTile2/TileName", "EffectTile1/TileName");
            Click("ModelTile1");
            Assert.That(progress.appearances[0].model, Is.EqualTo(1));
            Click("EffectTile2");
            Assert.That(GameObject.Find("Joy0"), Is.Not.Null);
            Assert.That(progress.appearances[0].effect, Is.EqualTo(2));
            GameObject.Find("PlantBookPageBody/Close").GetComponent<Button>().onClick.Invoke();

            Click("achievementsButton");
            CheckLabels("Achievements", "TitleStrip/Title", "AchievementChapter1/ChapterName",
                "TotalStarsCard/TotalStars", "HintlessCard/Label");
            Assert.That(GameObject.Find("TotalStars").GetComponent<TMP_Text>().text, Is.EqualTo("5/180"));
            Assert.That(GameObject.Find("HintlessCard/Label").GetComponent<TMP_Text>().text, Does.EndWith("2"));
            GameObject.Find("AchievementsPageBody/Close").GetComponent<Button>().onClick.Invoke();

            Assert.That(GameObject.Find("journalButton/NewDot"), Is.Not.Null);
            Click("journalButton");
            CheckLabels("Journal (unlocked)", "PagePaper/Entry", "JournalTab1/Label");
            CollectionAssert.Contains(progress.readJournalPages, 1);
            Click("NextJournalPage");
            CollectionAssert.Contains(progress.readJournalPages, 2);
            Assert.That(GameObject.Find("journalButton/NewDot"), Is.Null);
            Click("NextJournalPage");
            CheckLabels("Journal (locked)", "PagePaper/UnlockReason", "JournalTab3/Label");
            CollectionAssert.DoesNotContain(progress.readJournalPages, 3);
            Click("PageBack");

            Click("SettingsButton");
            Click("ResetProfileButton");
            Click("ConfirmResetButton");
            Assert.That(progress.BestStars(catalog.chapters[0].levels[11].levelId), Is.Zero);
            Assert.That(progress.hints, Is.Zero);
            Assert.That(progress.unlockedJournalPages, Is.Empty);
            Assert.That(progress.UnlockedAppearanceTier, Is.EqualTo(1));
            yield return WaitFor("LoadingBar");
            if (Telemetry.NeedsConsent)
            {
                yield return WaitFor("ConsentNo");
                Click("ConsentNo");
            }
            yield return WaitFor("CampaignGameplayCanvas");
            Assert.That(Controller().State.LevelId, Is.EqualTo(catalog.levels[0].levelId));
        }

        [UnityTest]
        public IEnumerator RapidResultClickAndSceneExitDoNotLeaveAnimationsBehind()
        {
            yield return LoadLevel("c1-l01");
            var controller = Controller();
            PlaceReferencePlants(controller, controller.State.Definition.referenceSolution.Length);
            yield return WaitFor("VictoryPopup");
            Assert.That(GameObject.Find("RewardFlight"), Is.Not.Null);
            var progress = PlayerProgress.Shared;
            var awarded = progress.seeds;
            var map = GameObject.Find("ResultHomeButton").GetComponent<Button>();
            map.onClick.Invoke();
            map.onClick.Invoke();
            yield return WaitFor("LevelMap");
            Assert.That(GameObject.Find("LevelPot2").GetComponent<Button>().interactable, Is.True);
            Assert.That(progress.seeds, Is.EqualTo(awarded));
            Assert.That(GameObject.Find("RewardFlight"), Is.Null);

            var tuning = GameTuning.Current;
            var previous = tuning.reduceUiMotion;
            try
            {
                tuning.reduceUiMotion = true;
                yield return SceneManager.LoadSceneAsync(GameSession.StartScene);
                yield return WaitFor("PlayButton");
                Assert.That(GameObject.Find("MenuLeaves"), Is.Null);
                Click("SettingsButton");
                Click("CloseSettingsButton");
                Click("PlayButton");
                yield return WaitFor("ChaptersPage");
                Assert.That(GameObject.Find("AudioSettingsPanelClosingShade"), Is.Null);
                Assert.That(GameObject.Find("LeafTransition"), Is.Null);
            }
            finally
            {
                tuning.reduceUiMotion = previous;
            }
        }

        [UnityTest]
        public IEnumerator MissingSavedLevelOffersRecoveryWithoutClearingProgress()
        {
            var progress = PlayerProgress.Shared;
            progress.seeds = 42;
            JsonUtility.FromJsonOverwrite("{\"unfinished\":{\"levelId\":\"not-in-catalog\"}}", progress);
            yield return SceneManager.LoadSceneAsync(GameSession.StartScene);
            yield return WaitFor("PlayButton");
            Click("PlayButton");
            yield return WaitFor("ErrorPopup");
            CheckLabels("Missing level", "ErrorPopupBody/ErrorMessage", "ErrorAction/Label");
            Click("ErrorAction");
            yield return WaitFor("ChaptersPage");
            Assert.That(progress.seeds, Is.EqualTo(42));
            Assert.That(progress.TryGetUnfinished(out var saved), Is.True);
            Assert.That(saved.levelId, Is.EqualTo("not-in-catalog"));

            JsonUtility.FromJsonOverwrite("{\"unfinished\":{\"levelId\":\"c1-l01\",\"movesUsed\":1}}", progress);
            Click("ChapterBackButton");
            yield return WaitFor("PlayButton");
            Click("PlayButton");
            Click("ResumePlayButton");
            yield return WaitFor("ErrorPopup");
            Assert.That(GameObject.Find("ErrorMessage").GetComponent<TMP_Text>().text,
                Is.EqualTo(Strings.Get("uiResumeUnavailable")));
            Click("ErrorAction");
            yield return WaitFor("ChaptersPage");
            Assert.That(progress.TryGetUnfinished(out saved), Is.True);
            Assert.That(saved.levelId, Is.EqualTo("c1-l01"));
            Assert.That(saved.movesUsed, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator NewAppearancePopupFollowsChapterUnlock()
        {
            var catalog = Resources.Load<LevelCatalog>("GameCatalog");
            var progress = PlayerProgress.Shared;
            progress.RecordVictory(catalog.chapters[0].levels[11], 3, false);
            yield return LoadLevel("c2-l12");
            var controller = Controller();
            PlaceReferencePlants(controller, controller.State.Definition.referenceSolution.Length);
            Assert.That(controller.State.Status, Is.EqualTo(GameState.Won));
            yield return WaitFor("VictoryPopup");
            Click("NextLevelButton");
            Click("ClaimButton");
            yield return WaitFor("ChapterUnlockedPopup");
            Assert.That(GameObject.Find("NewAppearancePopup"), Is.Null);
            Click("GoChapterButton");
            yield return WaitFor("NewAppearancePopup");
            CheckLabels("New appearance", "ViewNewAppearanceButton/Label", "LaterAppearanceButton/Label");
            Click("LaterAppearanceButton");
            Assert.That(progress.HasNewAppearance, Is.True);
            yield return WaitFor("LevelMap");
        }

        [UnityTest]
        public IEnumerator GameplayUsesSelectedModelAndUpdatesColorShapeInPlace()
        {
            var catalog = Resources.Load<LevelCatalog>("GameCatalog");
            var progress = PlayerProgress.Shared;
            progress.RecordVictory(catalog.chapters[1].levels[11], 2, false);
            progress.RecordVictory(catalog.chapters[3].levels[11], 3, false);
            Assert.That(progress.UnlockedAppearanceTier, Is.EqualTo(3));
            foreach (var appearance in progress.appearances)
            {
                Assert.That(appearance.model, Is.EqualTo(3));
                appearance.model = 2;
            }

            yield return LoadLevel("c1-l07");
            var heads = Object.FindObjectsOfType<PlantView>();
            Assert.That(heads, Is.Not.Empty);
            var head = heads[0].transform.Find("PlantArt/Head").GetComponent<SpriteRenderer>();
            var originalSprite = head.sprite;
            var modelName = originalSprite.name;
            Assert.That(modelName, Does.EndWith("_t2"));

            Click("HelpButton");
            CheckLabels("Gameplay help", "HelpDoneButton/Label");
            Assert.That(Controller().State.Status, Is.EqualTo(GameState.Paused));
            Click("HelpDoneButton");
            Assert.That(Controller().State.Status, Is.EqualTo(GameState.Playing));

            Click("SeedCounter");
            Assert.That(Controller().State.Status, Is.EqualTo(GameState.Paused));
            var previousHints = progress.hints;
            Click("BuyHintButton");
            Assert.That(progress.hints, Is.EqualTo(previousHints + 1));
            Click("PageBack");
            Assert.That(Controller().State.Status, Is.EqualTo(GameState.Playing));

            Click("HomeButton");
            Click("PauseSettingsButton");
            Click("ColorShapesToggle");
            yield return null;
            Assert.That(progress.settings.colorShapes, Is.False);
            var plainSprite = Resources.Load<Sprite>("Art/Plants/" + modelName + "_plain");
            Assert.That(head.sprite, Is.SameAs(plainSprite ? plainSprite : originalSprite));
            Click("ColorShapesToggle");
            yield return null;
            Assert.That(head.sprite.name, Is.EqualTo(modelName));
        }

        [UnityTest]
        public IEnumerator OnboardingLabelsFitDialogueWishAndTutorialFrames()
        {
            GameplayController.SkipIntroForTests = false;
            var progress = PlayerProgress.Shared;
            progress.MarkSeen("TreeMates.Onboarding.CampaignNeed.Position");
            progress.MarkSeen("TreeMates.Onboarding.CampaignNeed.Soil");
            progress.MarkSeen("TreeMates.Onboarding.Chapter.1");

            yield return LoadLevel("c2-l01");
            yield return WaitFor("DialogueNextButton");
            CheckLabels("Chapter dialogue", "DialogueBubble/DialogueText", "DialogueNameplate/Speaker",
                "DialogueNextButton/Label", "SkipDialogueButton/Label");
            Click("DialogueNextButton");
            yield return null;
            yield return null;
            CheckLabels("Second dialogue line", "DialogueNameplate/Speaker", "DialogueBubble/DialogueText");
            Click("SkipDialogueButton");
            yield return WaitFor("SkipIntroButton");
            Click("SkipIntroButton");
            yield return WaitFor("WishDoneButton");
            CheckLabels("Wish popup", "WishTitlePill/Title", "WishDoneButton/Label");

            yield return LoadLevel("c1-l01");
            Click("SkipIntroButton");
            yield return WaitFor("TutorialTarget");
            CheckLabels("Tutorial spotlight", "TutorialBubble/TutorialText", "SkipTutorialButton/Label");
            Click("TutorialTarget");
            yield return null;
            yield return null;
            CheckLabels("Tutorial pot", "TutorialBubble/TutorialText");
            Click("TutorialTarget");
            yield return null;
            yield return null;
            CheckLabels("Tutorial wish bubble", "TutorialBubble/TutorialText");
            Click("TutorialTarget");
        }

        private static IEnumerator LoadLevel(string id)
        {
            GameSession.RequestLevel(id);
            yield return SceneManager.LoadSceneAsync(GameSession.GameplayScene);
            yield return WaitFor("CampaignGameplayCanvas");
            Assert.That(Controller().State.LevelId, Is.EqualTo(id));
        }

        private static GameplayController Controller() => Object.FindObjectOfType<GameplayController>();

        private static void PlaceReferencePlants(GameplayController controller, int count)
        {
            var level = controller.State.Definition;
            Assert.That(level.referenceSolution.Length, Is.GreaterThanOrEqualTo(count));
            for (var i = 0; i < count; i++)
            {
                var placement = level.referenceSolution[i];
                var plant = Array.FindIndex(level.plants, item => item.plantId == placement.plantId);
                var slot = Array.FindIndex(level.slots, item => item.slotId == placement.slotId);
                Assert.That(controller.Game.TryPlace(plant, slot), Is.True, $"{level.levelId} placement {i + 1}");
            }
        }

        private static IEnumerator WaitFor(string name)
        {
            var deadline = Time.realtimeSinceStartup + 12f;
            while ((!GameObject.Find(name) || GameObject.Find("LeafTransition")) && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.That(GameObject.Find(name), Is.Not.Null, $"{SceneManager.GetActiveScene().name}/{name}");
            Assert.That(GameObject.Find("LeafTransition"), Is.Null, $"Transition still covers {name}");
        }

        private static void Click(string name)
        {
            var target = GameObject.Find(name);
            Assert.That(target, Is.Not.Null, name);
            var button = target.GetComponent<Button>();
            Assert.That(button && button.IsInteractable(), Is.True, name);
            button.onClick.Invoke();
        }

        private static void CheckGameplayLabels(string screen)
        {
            CheckLabels(screen, "RestartButton/Label", "HintButton/Label", "AddMovesButton/Label");
        }

        private static void CheckLabels(string screen, params string[] requiredLabels)
        {
            Canvas.ForceUpdateCanvases();
            var checkedLabels = new HashSet<string>();
            foreach (var text in Object.FindObjectsOfType<TMP_Text>())
            {
                if (!text.isActiveAndEnabled || string.IsNullOrWhiteSpace(text.text) ||
                    text.canvasRenderer.cull || text.canvasRenderer.GetInheritedAlpha() <= 0f)
                {
                    continue;
                }

                var labelPath = $"{text.transform.parent.name}/{text.name}";
                checkedLabels.Add(labelPath);
                var context = $"{screen}/{labelPath} ('{text.text}')";
                text.ForceMeshUpdate();
                Assert.That(text.isTextOverflowing, Is.False, $"{context} overflows its TMP box");
                var bounds = text.textBounds;
                // Diacritics may overhang the invisible TMP box by a few units; the visible frame check below stays strict.
                AssertInside(text.rectTransform.rect, bounds.min, bounds.max, context, 4f);

                var parent = text.transform.parent as RectTransform;
                if (parent)
                {
                    var min = parent.InverseTransformPoint(text.transform.TransformPoint(bounds.min));
                    var max = parent.InverseTransformPoint(text.transform.TransformPoint(bounds.max));
                    AssertInside(SafeFrame(parent, min, max), min, max, $"{context} inside its parent");
                }
            }

            Assert.That(checkedLabels, Is.Not.Empty, $"{screen} has no visible TMP labels");
            foreach (var label in requiredLabels)
            {
                Assert.That(checkedLabels, Does.Contain(label), $"{screen}/{label} was not checked");
            }
        }

        private static Rect SafeFrame(RectTransform parent, Vector3 min, Vector3 max)
        {
            var frame = parent.rect;
            var image = parent.GetComponent<Image>();
            if (!image || (!image.sprite && !parent.GetComponent<Button>()))
            {
                return frame;
            }

            var sprite = image.sprite ? image.sprite.name : "";
            var isPill = sprite == "counter" || sprite == "title" ||
                parent.name == "ActiveChapter" || parent.name == "MovesPill" || parent.name == "SeedCounter" ||
                parent.name == "DialogueNameplate" ||
                parent.name == "LockReasonPill" || parent.name == "RewardCounter" ||
                parent.name == "TitleStrip" || parent.name.EndsWith("TitlePill", StringComparison.Ordinal);
            if (parent.GetComponent<Button>() && parent.name != "SeedCounter" &&
                !parent.name.StartsWith("LevelPot", StringComparison.Ordinal) &&
                !parent.name.StartsWith("ModelTile", StringComparison.Ordinal) &&
                !parent.name.StartsWith("EffectTile", StringComparison.Ordinal) &&
                parent.GetComponentInParent<ScrollRect>() == null)
            {
                isPill = true;
            }
            var isCircle = sprite == "circle" || sprite == "circle_orange" || parent.name == "InventoryBadge" ||
                parent.name == "Plus" || parent.name == "Close" ||
                (isPill && Mathf.Approximately(frame.width, frame.height));
            const float outlineInset = 10f;
            var inset = isPill ? frame.height * .5f + outlineInset : 0f;
            if (isCircle)
            {
                var radius = Mathf.Min(frame.width, frame.height) * .5f;
                var distance = Mathf.Max(Mathf.Abs(min.y - frame.center.y), Mathf.Abs(max.y - frame.center.y));
                var halfChord = Mathf.Sqrt(Mathf.Max(0f, radius * radius - distance * distance));
                inset = frame.width * .5f - halfChord * .75f;
            }

            return Rect.MinMaxRect(frame.xMin + inset, frame.yMin, frame.xMax - inset, frame.yMax);
        }

        private static void AssertInside(Rect rect, Vector3 min, Vector3 max, string context, float tolerance = .5f)
        {
            Assert.That(min.x, Is.GreaterThanOrEqualTo(rect.xMin - tolerance), $"{context}: left edge");
            Assert.That(max.x, Is.LessThanOrEqualTo(rect.xMax + tolerance), $"{context}: right edge");
            Assert.That(min.y, Is.GreaterThanOrEqualTo(rect.yMin - tolerance), $"{context}: bottom edge");
            Assert.That(max.y, Is.LessThanOrEqualTo(rect.yMax + tolerance), $"{context}: top edge");
        }
    }
}
