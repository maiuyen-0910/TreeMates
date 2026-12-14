using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TreeMates
{
    public sealed class AudioIntegrationTests
    {
        private GameAudio audio;
        private FakeAudioBackend output;
        private string savedProgress;
        private bool skipIntro;
        private readonly List<ScriptableObject> assets = new List<ScriptableObject>();

        [SetUp]
        public void UseFakeAudio()
        {
            savedProgress = PlayerProgress.Shared.ToJson();
            skipIntro = GameplayController.SkipIntroForTests;
            audio = GameAudio.EnsureInitialized();
            output = new FakeAudioBackend();
            audio.SetBackend(output);
            PlayerProgress.Shared.settings.plantVoice = true;
            audio.RefreshMix();
        }

        [TearDown]
        public void RestoreProfile()
        {
            audio.Bind(null);
            foreach (var asset in assets) Object.DestroyImmediate(asset);
            assets.Clear();
            GameplayController.SkipIntroForTests = skipIntro;
            GameSession.ConsumeRequestedLevel();
            JsonUtility.FromJsonOverwrite(savedProgress, PlayerProgress.Shared);
            PlayerProgress.Shared.Save();
            audio.SetBackend(new FakeAudioBackend());
        }

        [UnityTest]
        public IEnumerator PlacementRoutesVoicesInOrderAndLimitsWiltAndHappy()
        {
            var game = new GameManager();
            audio.Bind(game);
            game.LoadLevel(MakeLevel());
            Assert.That(game.PickUp(0), Is.True);
            Assert.That(output.Shots.Last().Color, Is.EqualTo("red"));
            Assert.That(Count("S_pick"), Is.EqualTo(1));
            Assert.That(Count("V_Pick"), Is.EqualTo(1));
            Assert.That(game.TryPlace(1, 0), Is.True);
            Assert.That(game.TryPlace(2, 2), Is.True);
            Assert.That(game.TryPlace(3, 4), Is.True);
            Assert.That(Count("V_Cry"), Is.EqualTo(3));
            Assert.That(Count("S_wilt"), Is.EqualTo(3));
            // Tray pick sits in the middle; plants in the left (slot 0) and right (slot 2) columns pan out.
            Assert.That(output.Pans[0].Pan, Is.EqualTo(.5f));
            Assert.That(output.Pans.Select(item => item.Pan), Has.Member(0f).And.Member(1f));

            Assert.That(game.TryPlace(0, 1), Is.True);
            yield return new WaitForSecondsRealtime(.2f);

            var happy = output.Shots.Where(item => item.Path.EndsWith("/V_Happy")).ToArray();
            Assert.That(happy.Length, Is.EqualTo(2));
            Assert.That(happy[0].Color, Is.EqualTo("red"));
            Assert.That(happy[1].At - happy[0].At, Is.GreaterThanOrEqualTo(.075f));
            Assert.That(Count("S_bloom"), Is.EqualTo(4));

            Assert.That(game.TryPlace(0, 0), Is.True);
            Assert.That(Count("S_swap"), Is.EqualTo(1));
            Assert.That(Count("S_wilt"), Is.EqualTo(4));
            Assert.That(Count("S_drop"), Is.EqualTo(4));
            yield return new WaitForSecondsRealtime(.22f);
            Assert.That(Count("S_drop"), Is.EqualTo(5));
            Assert.That(game.TryPlace(0, -1), Is.False);
            Assert.That(game.TryPlace(0, 500), Is.False);
            Assert.That(Count("U_locked"), Is.EqualTo(1));
            Assert.That(game.ReturnToTray(0), Is.True);
            Assert.That(Count("S_return"), Is.EqualTo(2));
            yield return new WaitForSecondsRealtime(.35f);
            Assert.That(Count("S_move_low"), Is.EqualTo(1));
            game.Restart();
            Assert.That(Count("S_return"), Is.EqualTo(3));
            Assert.That(game.AddMoves(3), Is.True);
            Assert.That(Count("S_extra_moves"), Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator TerminalPlacementSuppressesSoloVoicesAndCoalescesReward()
        {
            var profile = new PlayerProgress { seeds = 100 };
            var game = new GameManager { Progress = profile };
            audio.Bind(game);
            game.LoadLevel(MakeLevel());
            game.TryPlace(1, 0);
            game.TryPlace(2, 2);
            game.TryPlace(3, 4);
            game.TryPlace(4, 5);
            game.TryPlace(5, 3);
            var before = Count("V_Happy");
            Assert.That(game.TryPlace(0, 1), Is.True);
            yield return new WaitForSecondsRealtime(.25f);
            Assert.That(game.Current.Status, Is.EqualTo(GameState.Won));
            Assert.That(output.Snapshots["snapshot:/Result"], Is.True);
            Assert.That(Count("S_win"), Is.EqualTo(1));
            Assert.That(output.Parameters["Tension"], Is.Zero);
            Assert.That(output.Parameters["Joy"], Is.Zero);
            Assert.That(output.Stops, Does.Contain(("event:/Music/Layer_Joy", false)));
            Assert.That(Count("V_Win"), Is.EqualTo(1));
            Assert.That(Count("V_Happy"), Is.EqualTo(before));
            Assert.That(Count("S_reward"), Is.EqualTo(1));
            Assert.That(Count("S_coin"), Is.Zero);
        }

        [Test]
        public void DisablingVoiceLeavesPickupSfxAndPauseSnapshot()
        {
            var game = new GameManager();
            audio.Bind(game);
            var level = MakeLevel();
            // GDD 2.4: the limit must allow one move per plant.
            level.moveLimit = level.plants.Length;
            game.LoadLevel(level);
            PlayerProgress.Shared.settings.plantVoice = false;
            audio.RefreshMix();

            game.PickUp(0);
            Assert.That(output.Volumes["Voice"], Is.Zero);
            Assert.That(Count("S_pick"), Is.EqualTo(1));
            Assert.That(Count("V_Pick"), Is.Zero);
            game.SetPaused(true);
            Assert.That(output.Snapshots["snapshot:/Pause"], Is.True);
            game.SetPaused(false);
            Assert.That(output.Snapshots["snapshot:/Pause"], Is.False);
            // Moving the same plant back and forth spends every move while the other plants wait in the tray.
            for (var move = 0; move < level.moveLimit; move++)
            {
                game.TryPlace(0, 1 - move % 2);
            }
            Assert.That(game.Current.Status, Is.EqualTo(GameState.Lost));
            Assert.That(Count("S_lose"), Is.EqualTo(1));
            Assert.That(output.Parameters["Tension"], Is.Zero);
            Assert.That(output.Parameters["Joy"], Is.Zero);
            Assert.That(output.Stops, Does.Contain(("event:/Music/Layer_Tension", false)));
        }

        [UnityTest]
        public IEnumerator MenuSharesMusicAcrossScenesAndSettingsApplyToVcas()
        {
            yield return SceneManager.LoadSceneAsync(GameSession.StartScene);
            yield return null;
            var menuStarts = output.Starts.Count(item => item.Path.EndsWith("/M1_Menu"));
            Assert.That(menuStarts, Is.EqualTo(1));

            var settings = GameObject.Find("SettingsButton").GetComponent<Button>();
            Press(settings);
            Assert.That(Count("U_tap"), Is.Zero);
            Assert.That(Count("U_popup_open"), Is.EqualTo(1));
            Assert.That(output.Snapshots["snapshot:/Popup"], Is.True);
            GameObject.Find("MasterSlider").GetComponent<Slider>().value = .7f;
            GameObject.Find("MusicSlider").GetComponent<Slider>().value = .34f;
            GameObject.Find("EffectsSlider").GetComponent<Slider>().value = .48f;
            Press(GameObject.Find("PlantVoiceToggle").GetComponent<Button>());
            Assert.That(output.Volumes["Master"], Is.EqualTo(.7f).Within(.001f));
            Assert.That(PlayerProgress.Shared.settings.masterVolume, Is.EqualTo(.7f).Within(.001f));
            Assert.That(output.Volumes["Music"], Is.EqualTo(.34f).Within(.001f));
            Assert.That(output.Volumes["Effects"], Is.EqualTo(.48f).Within(.001f));
            Assert.That(output.Volumes["Voice"], Is.Zero);
            Assert.That(Count("U_toggle"), Is.EqualTo(1));
            Press(GameObject.Find("CloseSettingsButton").GetComponent<Button>());
            Assert.That(Count("U_back"), Is.EqualTo(1));
            Assert.That(Count("U_popup_close"), Is.Zero);
            Assert.That(output.Snapshots["snapshot:/Popup"], Is.False);

            Assert.That(output.Labels["Space"], Is.EqualTo("menu"));
            Press(GameObject.Find("shopButton").GetComponent<Button>());
            Assert.That(output.Labels["Space"], Is.EqualTo("shop"));
            Press(GameObject.Find("PageBack").GetComponent<Button>());
            Assert.That(output.Labels["Space"], Is.EqualTo("menu"));

            yield return SceneManager.LoadSceneAsync(GameSession.ChapterScene);
            Assert.That(GameAudio.Instance, Is.SameAs(audio));
            Assert.That(output.Starts.Count(item => item.Path.EndsWith("/M1_Menu")), Is.EqualTo(menuStarts));
            Assert.That(output.Volumes["Music"], Is.EqualTo(.34f).Within(.001f));
        }

        [UnityTest]
        public IEnumerator SkippingRainStopsTheIntroLoopImmediately()
        {
            yield return LoadRainIntro();
            Assert.That(output.Parameters["Rain"], Is.Zero);
            yield return WaitForRain();
            var level = Object.FindObjectOfType<GameplayController>().State.Definition;
            Assert.That(Count("S_umbrella"), Is.EqualTo(level.rainCovered.Length));
            Assert.That(output.Snapshots["snapshot:/Intro"], Is.True);
            output.IntroStops.Clear();
            Press(GameObject.Find("SkipIntroButton").GetComponent<Button>());
            Assert.That(output.Parameters["Rain"], Is.Zero);
            Assert.That(output.Stops.Any(item => item.Path.EndsWith("/S_rain_loop") && item.Immediate), Is.True);
            Assert.That(output.IntroStops, Does.Contain(true));
            Assert.That(output.Snapshots["snapshot:/Intro"], Is.False);
            Assert.That(Count("S_rain_stop"), Is.Zero);
            Assert.That(Count("S_soil_wet"), Is.Zero);
        }

        [UnityTest]
        public IEnumerator RainParameterClearsAtTheEndOfRainAndWhenLeavingGameplay()
        {
            yield return LoadRainIntro();
            yield return WaitForRain();
            var deadline = Time.realtimeSinceStartup + 5f;
            while (Count("S_rain_stop") == 0 && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.That(Count("S_rain_stop"), Is.EqualTo(1));
            Assert.That(output.Parameters["Rain"], Is.Zero);
            Assert.That(output.Stops, Does.Contain(("event:/SFX/S_rain_loop", false)));

            yield return LoadRainIntro();
            yield return WaitForRain();
            Assert.That(output.Parameters["Rain"], Is.EqualTo(1f));
            yield return SceneManager.LoadSceneAsync(GameSession.StartScene);
            Assert.That(output.Parameters["Rain"], Is.Zero);
            Assert.That(output.Parameters["Night"], Is.Zero);
            Assert.That(output.Labels["Space"], Is.EqualTo("menu"));
        }

        private IEnumerator LoadRainIntro()
        {
            GameplayController.SkipIntroForTests = false;
            var catalog = Resources.Load<LevelCatalog>("GameCatalog");
            var level = catalog.levels.First(candidate => candidate.environment == EnvironmentType.Rain &&
                candidate.levelIndex > 1 && candidate.rainCovered.Length > 0);
            foreach (PlantNeedType type in System.Enum.GetValues(typeof(PlantNeedType)))
            {
                PlayerProgress.Shared.MarkSeen("TreeMates.Onboarding.CampaignNeed." + type);
            }
            GameSession.RequestLevel(level.levelId);
            output.Starts.RemoveAll(item => item.Path == "event:/SFX/S_rain_loop");
            yield return SceneManager.LoadSceneAsync(GameSession.GameplayScene);
        }

        private IEnumerator WaitForRain()
        {
            var deadline = Time.realtimeSinceStartup + 10f;
            while (!output.Starts.Any(item => item.Path == "event:/SFX/S_rain_loop") &&
                Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(output.Parameters["Rain"], Is.EqualTo(1f));
        }

        [UnityTest]
        public IEnumerator HintDropFollowsLandingAndVictoryUsesAwardedStars()
        {
            GameplayController.SkipIntroForTests = true;
            PlayerProgress.Shared.hints = 1;
            GameSession.RequestLevel("c1-l01");
            yield return SceneManager.LoadSceneAsync(GameSession.GameplayScene);
            yield return null;

            var controller = Object.FindObjectOfType<GameplayController>();
            Assert.That(controller.Game.RequestHint(), Is.True);
            Assert.That(Count("S_hint"), Is.EqualTo(1));
            Assert.That(Count("S_drop"), Is.Zero);
            yield return new WaitForSecondsRealtime(.6f);
            Assert.That(Count("S_drop"), Is.EqualTo(1));
            var level = controller.State;
            var solution = LevelSolver.SolveClosest(level.Definition, level.OccupancySnapshot()).Solution;
            for (var i = 0; i < level.PlantCount; i++)
            {
                if (level.PositionOf(i) >= 0) continue;
                var placement = solution.First(item => item.plantId == level.PlantIdAt(i));
                var slot = System.Array.FindIndex(level.Definition.slots, item => item.slotId == placement.slotId);
                Assert.That(controller.Game.TryPlace(i, slot), Is.True);
            }

            Assert.That(level.Status, Is.EqualTo(GameState.Won));
            var deadline = Time.realtimeSinceStartup + 6f;
            while (Count("S_star3") == 0 && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.That(output.Shots.Where(item => item.Path.Contains("/S_star")).Select(item => item.Path),
                Is.EqualTo(new[] { "event:/SFX/S_star1", "event:/SFX/S_star2", "event:/SFX/S_star3" }));
        }

        [Test]
        public void GameplayMusicUsesTheLevelContextAndDoesNotRestartSameTrack()
        {
            var catalog = Resources.Load<LevelCatalog>("GameCatalog");
            var game = new GameManager();
            audio.Bind(game);
            game.LoadLevel(catalog.chapters[4].levels[0]);
            output.Starts.Clear();

            game.LoadLevel(catalog.chapters[0].levels[0]);
            game.LoadLevel(catalog.chapters[0].levels[1]);
            game.LoadLevel(catalog.chapters[1].levels[0]);
            game.LoadLevel(catalog.chapters[3].levels[6]);
            game.LoadLevel(catalog.chapters[4].levels[0]);
            game.LoadLevel(catalog.chapters[4].levels[11]);

            var music = output.Starts.Where(item => item.Path.Contains(":/Music/")).ToArray();
            Assert.That(music.Select(item => item.Path.Split('/').Last()), Is.EqualTo(
                new[] { "M2_Shop", "M3_Outdoor", "M4_Night", "M5_Greenhouse", "M6_Challenge" }));
            Assert.That(music.All(item => item.Fade == 1f), Is.True);
        }

        [Test]
        public void SpaceAndNightFollowEachLevelAndClearOnUnbind()
        {
            var game = new GameManager();
            var catalog = Resources.Load<LevelCatalog>("GameCatalog");
            var spaces = new[] { "shop", "garden", "balcony", "market", "greenhouse" };
            audio.Bind(game);

            for (var chapter = 0; chapter < spaces.Length; chapter++)
            {
                game.LoadLevel(catalog.chapters[chapter].levels[0]);
                Assert.That(output.Labels["Space"], Is.EqualTo(spaces[chapter]));
                Assert.That(output.Parameters["Night"], Is.Zero);
            }

            game.LoadLevel(catalog.chapters[3].levels[6]);
            Assert.That(output.Labels["Space"], Is.EqualTo("market"));
            Assert.That(output.Parameters["Night"], Is.EqualTo(1f));
            audio.Bind(null);
            Assert.That(output.Labels["Space"], Is.EqualTo("menu"));
            Assert.That(output.Parameters["Night"], Is.Zero);
        }

        [Test]
        public void AdaptiveLayersFollowPlacementsPauseBonusAndRestart()
        {
            const string tension = "event:/Music/Layer_Tension";
            const string joy = "event:/Music/Layer_Joy";
            var game = new GameManager { PlayLevelIntros = true };
            audio.Bind(game);
            // Every placement costs a move (GDD 2.4): nine moves leave five (the default warning threshold) after the fourth placement.
            var level = MakeLevel();
            level.moveLimit = 9;
            game.LoadLevel(level);
            Assert.That(output.Parameters["Tension"], Is.Zero);
            Assert.That(output.Parameters["Joy"], Is.Zero);
            game.FinishLevelIntro(game.Current);

            Assert.That(game.TryPlace(0, 1), Is.True);
            Assert.That(game.Current.MovesUsed, Is.EqualTo(1));
            Assert.That(output.Parameters["Joy"], Is.EqualTo(1f / 6f));
            Assert.That(game.TryPlace(1, 0), Is.True);
            Assert.That(output.Parameters["Joy"], Is.EqualTo(2f / 6f));
            Assert.That(output.Starts.Count(item => item.Path == joy), Is.EqualTo(1));

            Assert.That(game.TryPlace(0, 2), Is.True);
            Assert.That(output.Parameters["Tension"], Is.Zero);
            Assert.That(game.TryPlace(0, 1), Is.True);
            Assert.That(output.Parameters["Tension"], Is.EqualTo(1f));
            Assert.That(output.Starts.Count(item => item.Path == tension), Is.EqualTo(1));

            game.SetPaused(true);
            Assert.That(output.Parameters["Tension"], Is.Zero);
            Assert.That(output.Parameters["Joy"], Is.Zero);
            Assert.That(output.Stops, Does.Contain((tension, false)));
            Assert.That(output.Stops, Does.Contain((joy, false)));
            game.SetPaused(false);
            Assert.That(output.Parameters["Tension"], Is.EqualTo(1f));
            Assert.That(output.Parameters["Joy"], Is.EqualTo(2f / 6f));

            Assert.That(game.AddMoves(3), Is.True);
            Assert.That(output.Parameters["Tension"], Is.Zero);
            Assert.That(output.Parameters["Joy"], Is.EqualTo(2f / 6f));
            game.Restart();
            Assert.That(output.Parameters["Tension"], Is.Zero);
            Assert.That(output.Parameters["Joy"], Is.Zero);
        }

        [UnityTest]
        public IEnumerator SliderTicksAreSpacedAndDisabledButtonsSoundLocked()
        {
            yield return SceneManager.LoadSceneAsync(GameSession.StartScene);
            yield return null;
            Press(GameObject.Find("SettingsButton").GetComponent<Button>());
            var slider = GameObject.Find("MusicSlider").GetComponent<Slider>();
            slider.value = .2f;
            slider.value = .3f;
            slider.value = .4f;
            Assert.That(Count("U_slider"), Is.EqualTo(1), "Repeats inside the gap are skipped.");
            yield return new WaitForSecondsRealtime(.12f);
            slider.value = .5f;
            Assert.That(Count("U_slider"), Is.EqualTo(2));

            var toggle = GameObject.Find("VibrationToggle").GetComponent<Button>();
            toggle.interactable = false;
            toggle.GetComponent<UIAudioFeedback>().OnPointerDown(new PointerEventData(EventSystem.current));
            Assert.That(Count("U_locked"), Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator DraggingTheWaitingTrayTicksAndBumpsAtTheEnd()
        {
            GameplayController.SkipIntroForTests = true;
            foreach (PlantNeedType type in System.Enum.GetValues(typeof(PlantNeedType)))
            {
                PlayerProgress.Shared.MarkSeen("TreeMates.Onboarding.CampaignNeed." + type);
            }
            GameSession.RequestLevel("c5-l12");
            yield return SceneManager.LoadSceneAsync(GameSession.GameplayScene);
            yield return null;
            var controller = Object.FindObjectOfType<GameplayController>();
            var scroll = typeof(GameplayController).GetMethod("ScrollTray",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, new[] { typeof(float) }, null);

            scroll.Invoke(controller, new object[] { -5000f });
            scroll.Invoke(controller, new object[] { -5000f });
            Assert.That(Count("U_scroll"), Is.EqualTo(1), "Reaching the last plant ticks once.");
            Assert.That(Count("U_locked"), Is.EqualTo(1), "Pushing past the end bumps once.");
        }

        private int Count(string code) =>output.Shots.Count(item => item.Path.EndsWith("/" + code));

        private static void Press(Button button)
        {
            var feedback = button.GetComponent<UIAudioFeedback>();
            if (feedback) feedback.OnPointerDown(new PointerEventData(EventSystem.current));
            button.onClick.Invoke();
        }

        private T Asset<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            assets.Add(asset);
            return asset;
        }

        private LevelDefinition MakeLevel()
        {
            var level = Asset<LevelDefinition>();
            level.levelId = "audio-test";
            level.boardWidth = 3;
            level.boardHeight = 2;
            level.chapterIndex = 1;
            // One move per plant plus two spare (GDD 2.4), so the sixth move leaves two.
            level.moveLimit = 8;
            level.plants = new PlantDefinition[6];
            level.slots = new SlotDefinition[6];
            for (var i = 0; i < 6; i++)
            {
                var slot = Asset<SlotDefinition>();
                slot.slotId = "slot" + i;
                slot.gridPosition = new Vector2Int(i % 3, i / 3);
                level.slots[i] = slot;

                var plant = Asset<PlantDefinition>();
                plant.plantId = "plant" + i;
                plant.color = i == 0 ? PlantColor.Red : PlantColor.Blue;
                if (i >= 1 && i <= 3)
                {
                    plant.needs.Add(new PlantNeed { type = PlantNeedType.Near, color = PlantColor.Red });
                }
                level.plants[i] = plant;
            }
            return level;
        }
    }
}
