using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TreeMates
{
    [InitializeOnLoad]
    public static class ScreenCaptureTool
    {
        private const string RunKey = "TreeMates.ScreenCaptureTool";
        private static int Width => PortraitViewport.OutputSize?.x ?? 1080;
        private static int Height => PortraitViewport.OutputSize?.y ?? 1920;
        private static bool CapturingLayouts => SessionState.GetBool(RunKey + ".Layouts", false);
        private const double TimeoutSeconds = 300;
        private static readonly Stack<IEnumerator> Steps = new Stack<IEnumerator>();
        private static string currentShot;
        private static bool started;
        private static bool skipIntroBeforeCapture;
        private static bool unlockBeforeCapture;
        private static string Output => Path.GetFullPath(CapturingLayouts ? "Logs/TreeMates/layouts" : "Logs/TreeMates/screens");

        static ScreenCaptureTool()
        {
            if (SessionState.GetBool(RunKey, false))
            {
                Attach();
            }
        }

        /// <summary>Runs the screenshot suite in Play Mode and exits the Editor with its result.</summary>
        public static void CaptureAll() => StartCapture(false);

        /// <summary>Captures solved boards, menu and map at the phone output sizes.</summary>
        public static void CaptureLayouts() => StartCapture(true);

        private static void StartCapture(bool layouts)
        {
            try
            {
                Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Start with the Editor outside Play Mode.");
                Require(SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null,
                    "A graphics device is required. Omit -nographics.");

                SessionState.SetBool(RunKey + ".Layouts", layouts);
                Directory.CreateDirectory(Output);
                EditorSceneManager.playModeStartScene = null;
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                PlayerProgress.UseTemporaryProfile = true;
                SessionState.SetBool(RunKey, true);
                SessionState.SetString(RunKey + ".StartedUtc", DateTime.UtcNow.ToString("O"));
                Attach();
                EditorApplication.isPlaying = true;
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private static void Attach()
        {
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                var exitCode = SessionState.GetInt(RunKey + ".ExitCode", -1);
                if (exitCode < 0)
                {
                    Fail(new InvalidOperationException("Play Mode stopped before the screenshot suite completed."));
                }
                else
                {
                    Exit(exitCode);
                }
            }
        }

        private static void Tick()
        {
            try
            {
                if (SessionState.GetInt(RunKey + ".ExitCode", -1) >= 0)
                {
                    if (!EditorApplication.isPlayingOrWillChangePlaymode)
                    {
                        Exit(SessionState.GetInt(RunKey + ".ExitCode", 1));
                    }
                    return;
                }

                var start = DateTime.Parse(SessionState.GetString(RunKey + ".StartedUtc", ""),
                    null, System.Globalization.DateTimeStyles.RoundtripKind);
                Require((DateTime.UtcNow - start).TotalSeconds < TimeoutSeconds, "The screenshot suite timed out.");
                if (!EditorApplication.isPlaying)
                {
                    return;
                }

                if (!started)
                {
                    Require(!SessionState.GetBool(RunKey + ".StartedPlay", false),
                        "The scripts reloaded during screenshot capture.");
                    SessionState.SetBool(RunKey + ".StartedPlay", true);
                    started = true;
                    skipIntroBeforeCapture = GameplayController.SkipIntroForTests;
                    GameplayController.SkipIntroForTests = true;
                    unlockBeforeCapture = DevSettings.Current.unlockAllLevels;
                    DevSettings.Current.unlockAllLevels = false;
                    PortraitViewport.OutputSize = new Vector2Int(1080, 1920);
                    Steps.Push(CapturingLayouts ? RunLayouts() : Run());
                }

                // Advance nested routines from the Editor loop. End-of-frame coroutine callbacks
                // and Game View backbuffer captures are unavailable in Editor batch mode.
                while (Steps.Count > 0)
                {
                    var step = Steps.Peek();
                    if (!step.MoveNext())
                    {
                        Steps.Pop();
                    }
                    else if (step.Current is IEnumerator nested)
                    {
                        Steps.Push(nested);
                    }
                    else
                    {
                        return;
                    }
                }

                Debug.Log($"[ScreenCaptureTool] Finished writing PNGs to {Output}");
                Finish(0);
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private static IEnumerator Run()
        {
            var catalog = Resources.Load<LevelCatalog>("GameCatalog");
            Require(catalog && catalog.chapters.Length >= 3, "GameCatalog must contain the first three chapters.");
            var progress = PlayerProgress.Shared;

            yield return Shot("S01_splash", "LoadingBar", LoadScene(GameSession.SplashScene), .65);
            RecordWins(catalog.chapters[0], 6);
            progress.seeds = 120;
            // Wait for the menu intro (logo drop, buttons popping in) to finish.
            yield return Shot("S02_menu", "MainMenuCanvas", LoadScene(GameSession.StartScene),
                GameTuning.Current.menuIntroSeconds + 5 * GameTuning.Current.menuButtonStagger + .5);
            yield return Shot("S11_cai_dat", "AudioSettingsPanel", ClickButton("SettingsButton"));
            yield return Shot("S12_bat_dau_lai", "ResetProfilePopup", ClickButton("ResetProfileButton"));
            Click("KeepProfileButton");
            yield return Shot("S24_cach_choi", "HowToPlayPage", ClickButton("SettingsHelpButton"));
            yield return Shot("S24b_cach_choi_vi_du", "WishBadMark", ClickButton("HelpRow4"));
            Click("WishDoneButton");
            Click("HelpDoneButton");
            Click("CloseSettingsButton");
            yield return Shot("S14_sap", "ShopPage", ClickButton("shopButton"));
            Click("PageBack");
            yield return Shot("S03_chon_chuong", "ChaptersPage", ClickButton("PlayButton"));
            yield return Shot("S04_ban_do_c1", "LevelMap", ClickButton("ChapterCard1"));

            RecordWins(catalog.chapters[0], LevelCatalog.LevelsPerChapter);
            RecordWins(catalog.chapters[1], 9);
            progress.seeds = 120;
            Click("ChapterBackButton");
            yield return Shot("S04_ban_do_c2", "LevelMap", ClickButton("ChapterCard2"));

            yield return Shot("S05_gameplay_ngay", "CampaignGameplayCanvas", PrepareBoard("c1-l07", 2));
            // GDD 9: the next plant glides in, bounces and kicks up soil dust.
            yield return Shot("S05b_cay_vao_chau", "FxDust", PlaceReferencePlant(2), .1);
            // Cây vừa vui thả cánh hoa: rơi bằng vật lý thật và nằm trên đất trong chậu.
            yield return Shot("S05c_canh_hoa_roi_chau", "CheerPetal", null, 1.0);
            yield return Shot("S05d_canh_hoa_nhieu_mau", "CheerPetal", PlaceManyColors("c4-l10"), 1.0);
            yield return Shot("S06_dang_chon_cay", "CampaignGameplayCanvas", SelectPositionPlant("c2-l07"));
            yield return Shot("S07_gameplay_dem", "CampaignGameplayCanvas", PrepareBoard("c4-l08", 2, night: true));
            yield return Shot("S06b_chon_cay_dem", "CampaignGameplayCanvas", SelectPositionPlant("c4-l08", night: true));
            yield return Shot("S06c_bong_bong_to", "WishStrip", SelectLargeBubble(topRow: false));
            yield return Shot("S06d_bong_bong_hang_tren", "WishStrip", SelectLargeBubble(topRow: true));

            progress.ResetAll();
            progress.seeds = 120;
            // GDD 9 "Thắng màn": every plant bounces, then the popup opens.
            yield return Shot("S08_thang", "VictoryPopup", WinLevel("c1-l01"), 1.3);
            yield return Shot("S09_het_luot", "DefeatPopup", LoseLevel());
            yield return LoadLevel("c1-l07");
            yield return Shot("S10_tam_dung", "PausePopup", ClickButton("HomeButton"));

            progress.seeds = 0;
            progress.hints = 0;
            yield return LoadLevel("c1-l07");
            yield return Shot("S15_chua_du_hat_giong", "NotEnoughSeedsPopup", ClickButton("HintButton"));

            RecordWins(catalog.chapters[0], LevelCatalog.LevelsPerChapter - 1);
            yield return WinLevel("c1-l12");
            yield return WaitFor("VictoryPopup");
            yield return Shot("S23_thu_thach_xong", "ChallengeRewardPopup", ClickButton("NextLevelButton"));
            // GDD S23: after "Nhận" the gifts fly into the seed counter and the Hint / +3 moves buttons.
            yield return Shot("S23b_qua_bay_vao", "RewardFlight", ClickButton("ClaimButton"), .6);
            yield return Shot("S20_chuong_moi", "ChapterUnlockedPopup", WaitSeconds(0));
            yield return Shot("S21_tiep_tuc", "ResumePopup", OpenResumePopup());

            progress.ResetAll();
            yield return WinLevel("c1-l05");
            yield return WaitFor("VictoryPopup");
            yield return Shot("S22_qua_thuong", "BonusRewardPopup", ClickButton("NextLevelButton"));
            yield return Shot("S22b_qua_bay_vao", "RewardFlight", ClickButton("ClaimButton"), .55);
            yield return WaitFor("LevelTitlePill");
            yield return WaitSeconds(2);

            RecordWins(catalog.chapters[0], LevelCatalog.LevelsPerChapter);
            RecordWins(catalog.chapters[1], LevelCatalog.LevelsPerChapter - 1);
            yield return WinLevel("c2-l12");
            yield return WaitFor("VictoryPopup");
            Click("NextLevelButton");
            yield return WaitFor("ClaimButton");
            Click("ClaimButton");
            yield return WaitFor("GoChapterButton");
            yield return Shot("Mau_moi", "NewAppearancePopup", ClickButton("GoChapterButton"));
            yield return Shot("S25_so_cay", "PlantBookPage", ClickButton("ViewNewAppearanceButton"));

            yield return LoadScene(GameSession.StartScene);
            yield return WaitFor("journalButton");
            progress.ReadJournalPage(1);
            yield return Shot("S16_nhat_ky", "JournalPage", ClickButton("journalButton"));
            Click("PageBack");
            yield return Shot("S26_thanh_tich", "AchievementsPage", ClickButton("achievementsButton"));

            GameplayController.SkipIntroForTests = false;
            yield return Shot("S17_thoai_mo_chuong", "DialogueNextButton", LoadLevel("c2-l01", intro: true));
            progress.MarkSeen("TreeMates.Onboarding.CampaignNeed.Position");
            progress.MarkSeen("TreeMates.Onboarding.CampaignNeed.Soil");
            yield return WaitFor("SkipDialogueButton");
            Click("SkipDialogueButton");
            yield return WaitFor("SkipIntroButton");
            yield return Shot("S18_uoc_muon", "WishDoneButton", ClickButton("SkipIntroButton"));
            Click("WishDoneButton");

            yield return LoadLevel("c1-l01", intro: true);
            yield return WaitFor("SkipDialogueButton");
            Click("SkipDialogueButton");
            yield return WaitFor("SkipIntroButton");
            yield return Shot("S19_huong_dan_1_1", "TutorialTarget", ClickButton("SkipIntroButton"));

            progress.seenOnboarding.Remove("TreeMates.Onboarding.CampaignNeed.Position");
            yield return Shot("S18_uoc_muon_vi_tri", "TutorialTarget", SkipWeather("c1-l02"));
            progress.seenOnboarding.Remove("TreeMates.Onboarding.CampaignNeed.Soil");
            progress.MarkSeen("TreeMates.Onboarding.CampaignNeed.Position");
            yield return Shot("S18_uoc_muon_dat", "TutorialTarget", SkipWeather("c2-l05"));

            // GDD 4: neighbour wishes explained with the 3x3 "next to" picture (avoid).
            foreach (var need in new[] { "Soil", "Light", "Near", "Position" })
            {
                progress.MarkSeen("TreeMates.Onboarding.CampaignNeed." + need);
            }

            progress.MarkSeen("TreeMates.Onboarding.Chapter.3");
            progress.MarkSeen("TreeMates.Onboarding.Chapter.4");
            progress.seenOnboarding.Remove("TreeMates.Onboarding.CampaignNeed.Avoid");
            yield return Shot("S18_uoc_muon_tranh", "WishBadMark", SkipWeather("c3-l01"));
            progress.MarkSeen("TreeMates.Onboarding.CampaignNeed.Avoid");

            progress.seenOnboarding.Remove("TreeMates.Onboarding.Lesson.c1-l02");
            yield return SkipWeather("c1-l02");
            yield return WaitFor("TutorialTarget");
            yield return Shot("S19_huong_dan_1_2", "PositionWishGlow", ClickButton("TutorialTarget"));

            // GDD 3: big umbrellas cover pots only while it rains, then disappear.
            yield return Shot("S07b_mua_che_o", "RainDrop", LoadLevel("c3-l05", intro: true), 1.0);
            Require(Array.Exists(Object.FindObjectsOfType<SlotView>(), slot => slot.HasVisibleUmbrella),
                "No umbrella is shown during the rain in 'c3-l05'.");
            yield return Shot("S07c_tanh_mua", "CampaignGameplayCanvas", WaitSeconds(3.5));
            Require(!Array.Exists(Object.FindObjectsOfType<SlotView>(), slot => slot.HasVisibleUmbrella),
                "An umbrella is still shown after the rain in 'c3-l05'.");

            yield return Shot("S03b_chon_chuong_cuoi", "ChapterCard5", ScrollToChapterFive());
            yield return Shot("S04_ban_do_c5_mo_khoa", "LevelMap", ClickButton("ChapterCard5"));
        }

        private static IEnumerator RunLayouts()
        {
            var sizes = new[] { new Vector2Int(1080, 1920), new Vector2Int(1080, 2400), new Vector2Int(1536, 2048) };
            var levels = new[] { "c1-l12", "c1-l01", "c2-l10", "c3-l10", "c4-l08", "c5-l12" };
            foreach (var size in sizes)
            {
                PortraitViewport.OutputSize = size;
                var suffix = $"_{size.x}x{size.y}.png";
                foreach (var level in levels)
                {
                    currentShot = level + suffix;
                    yield return LoadLevel(level);
                    var controller = Controller();
                    PlaceReferencePlants(controller, controller.State.Definition.referenceSolution.Length);
                    Require(controller.State.Status == GameState.Won, $"The reference solution did not win '{level}'.");
                    // Capture in this frame, before the victory animation and popup.
                    RenderPng(Path.Combine(Output, currentShot));
                }

                if (size.y == 1920)
                {
                    continue;
                }

                yield return LoadScene(GameSession.StartScene);
                yield return WaitFor("PlayButton");
                currentShot = "Menu" + suffix;
                RenderPng(Path.Combine(Output, currentShot));
                Click("PlayButton");
                yield return WaitFor("ChapterCard1");
                Click("ChapterCard1");
                yield return WaitFor("LevelMap");
                currentShot = "Map" + suffix;
                RenderPng(Path.Combine(Output, currentShot));
            }
        }

        // Add one Shot call for each additional screen, supplying its setup and a ready object.
        private static IEnumerator Shot(string fileName, string readyObject, IEnumerator setup, double settle = .45)
        {
            currentShot = fileName;
            Debug.Log($"[ScreenCaptureTool] Preparing {fileName}");
            yield return setup;
            yield return WaitFor(readyObject);
            var until = EditorApplication.timeSinceStartup + settle;
            while (EditorApplication.timeSinceStartup < until)
            {
                yield return null;
            }

            Require(GameObject.Find(readyObject), $"'{readyObject}' closed before capture.");
            var path = Path.Combine(Output, fileName + ".png");
            RenderPng(path);
            Debug.Log($"[ScreenCaptureTool] Wrote {path}");
        }

        private static IEnumerator LoadScene(string scene)
        {
            Require(Application.CanStreamedLevelBeLoaded(scene), $"Scene '{scene}' is missing from Build Settings.");
            var loading = SceneManager.LoadSceneAsync(scene);
            while (!loading.isDone)
            {
                yield return null;
            }
        }

        private static IEnumerator WaitFor(string objectName)
        {
            var deadline = EditorApplication.timeSinceStartup + 12;
            while ((!GameObject.Find(objectName) || GameObject.Find("LeafTransition")) &&
                EditorApplication.timeSinceStartup < deadline)
            {
                yield return null;
            }

            Require(GameObject.Find(objectName) && !GameObject.Find("LeafTransition"),
                $"Timed out waiting for '{objectName}' in '{SceneManager.GetActiveScene().name}'.");
        }

        private static IEnumerator WaitSeconds(double seconds)
        {
            var until = EditorApplication.timeSinceStartup + seconds;
            while (EditorApplication.timeSinceStartup < until)
            {
                yield return null;
            }
        }

        private static IEnumerator ClickButton(string name)
        {
            Click(name);
            yield return null;
        }

        private static void Click(string name)
        {
            var target = GameObject.Find(name);
            var button = target ? target.GetComponent<Button>() : null;
            Require(button && button.IsInteractable(), $"Button '{name}' is missing or disabled.");
            button.onClick.Invoke();
        }

        private static void RecordWins(ChapterDefinition chapter, int count)
        {
            var progress = PlayerProgress.Shared;
            for (var index = 0; index < count; index++)
            {
                var level = chapter.levels[index];
                if (progress.BestStars(level.levelId) == 0)
                {
                    progress.RecordVictory(level, 3 - index % 3, false);
                }
            }
        }

        private static IEnumerator LoadLevel(string id, bool intro = false)
        {
            GameSession.RequestLevel(id);
            yield return LoadScene(GameSession.GameplayScene);
            yield return WaitFor("CampaignGameplayCanvas");
            var controller = Controller();
            Require(controller.State != null && controller.State.LevelId == id && controller.Game.IsIntroPlaying == intro,
                $"Gameplay did not initialize level '{id}'.");
        }

        private static GameplayController Controller()
        {
            var controller = Object.FindObjectOfType<GameplayController>();
            Require(controller, "GameplayController is missing.");
            return controller;
        }

        private static IEnumerator PrepareBoard(string id, int placed, bool night = false)
        {
            yield return LoadLevel(id);
            var controller = Controller();
            Require(controller.State.Definition.IsNight == night, $"Level '{id}' has the wrong environment.");
            PlaceReferencePlants(controller, placed);
            Require(controller.State.Status == GameState.Playing, $"Level '{id}' finished during board setup.");
        }

        private static void PlaceReferencePlants(GameplayController controller, int count)
        {
            var definition = controller.State.Definition;
            Require(count <= definition.referenceSolution.Length, $"Too few reference placements in '{definition.levelId}'.");
            for (var i = 0; i < count; i++)
            {
                var placement = definition.referenceSolution[i];
                var plant = Array.FindIndex(definition.plants, item => item.plantId == placement.plantId);
                var slot = Array.FindIndex(definition.slots, item => item.slotId == placement.slotId);
                Require(controller.Game.TryPlace(plant, slot), $"Reference placement {i + 1} failed in '{definition.levelId}'.");
            }
        }

        // Đặt cây theo lời giải mẫu (trừ cây cuối để chưa thắng) để nhiều cây màu khác nhau cùng vui và thả cánh hoa.
        private static IEnumerator PlaceManyColors(string id)
        {
            yield return LoadLevel(id);
            var controller = Controller();
            PlaceReferencePlants(controller, controller.State.Definition.referenceSolution.Length - 1);
            Require(controller.State.Status == GameState.Playing, $"Level '{id}' finished during board setup.");
            yield return null;
        }

        private static IEnumerator PlaceReferencePlant(int index)
        {
            var controller = Controller();
            var definition = controller.State.Definition;
            Require(index < definition.referenceSolution.Length, $"Too few reference placements in '{definition.levelId}'.");
            var placement = definition.referenceSolution[index];
            var plant = Array.FindIndex(definition.plants, item => item.plantId == placement.plantId);
            var slot = Array.FindIndex(definition.slots, item => item.slotId == placement.slotId);
            Require(controller.Game.TryPlace(plant, slot), $"Reference placement {index + 1} failed in '{definition.levelId}'.");
            yield return null;
        }

        private static IEnumerator SkipWeather(string id)
        {
            yield return LoadLevel(id, intro: true);
            yield return WaitFor("SkipIntroButton");
            Click("SkipIntroButton");
        }

        private static IEnumerator SelectPositionPlant(string id, bool night = false)
        {
            yield return LoadLevel(id);
            var controller = Controller();
            Require(controller.State.Definition.IsNight == night, $"Level '{id}' has the wrong environment.");
            var plant = Array.Find(Object.FindObjectsOfType<PlantRuntime>(),
                item => !item.CurrentSlot && item.CanInteract &&
                    item.Definition.needs.Exists(need => NeedEvaluator.IsPotWish(need.type)) &&
                    item.Definition.needs.Exists(need => need.type != PlantNeedType.Position) &&
                    item.GetComponent<Collider2D>().enabled);
            Require(plant, $"No selectable plant with both wish displays in '{id}'.");
            SelectPlant(controller, plant);
            Require(Array.Exists(Object.FindObjectsOfType<SlotView>(), slot => slot.IsWishGlowing),
                $"No pot satisfies the selected plant's position wishes in '{id}'.");
            yield return null;
        }

        private static IEnumerator SelectLargeBubble(bool topRow)
        {
            yield return LoadLevel(topRow ? "c5-l12" : "c3-l08");
            var controller = Controller();
            var plants = Object.FindObjectsOfType<PlantRuntime>();
            PlantRuntime plant;
            if (topRow)
            {
                var slots = controller.State.Definition.slots;
                var top = Array.FindIndex(slots, slot => slot.gridPosition.y == 0 && !slot.isLocked);
                plant = Array.Find(plants, item => item.Index == 0);
                Require(plant && controller.Game.TryPlace(plant.Index, top), "Could not seat a plant on the top row.");
            }
            else
            {
                plant = Array.Find(plants, item => item.CanInteract &&
                    item.Definition.needs.Count == 3);
            }

            SelectPlant(controller, plant);
            yield return null;
        }

        private static IEnumerator ScrollToChapterFive()
        {
            DevSettings.Current.unlockAllLevels = true;
            yield return LoadScene(GameSession.ChapterScene);
            yield return WaitFor("ChapterViewport");
            var scroll = GameObject.Find("ChapterViewport").GetComponent<ScrollRect>();
            scroll.verticalNormalizedPosition = 0f;
        }

        private static void SelectPlant(GameplayController controller, PlantRuntime plant)
        {
            Require(plant, "No selectable plant was found.");
            var input = plant.GetComponent<PlantDragController>();
            Require(input, "The plant has no pointer input handler.");
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = controller.WorldCamera.WorldToScreenPoint(plant.transform.position),
                button = PointerEventData.InputButton.Left
            };
            input.OnPointerDown(pointer);
            input.OnPointerUp(pointer);
            Require(controller.SelectedPlant == plant, "The tap did not select the plant.");
            Require(plant.GetComponent<PlantNeedBubble>().IsVisible ==
                (plant.Definition.needs.Count > 0),
                "The selected plant's wish strip has the wrong visibility.");
        }

        private static IEnumerator WinLevel(string id)
        {
            yield return LoadLevel(id);
            var controller = Controller();
            PlaceReferencePlants(controller, controller.State.Definition.referenceSolution.Length);
            Require(controller.State.Status == GameState.Won, $"The reference solution did not win '{id}'.");
        }

        private static IEnumerator LoseLevel()
        {
            yield return LoadLevel("c1-l01");
            var controller = Controller();
            var limit = controller.State.MoveLimit;
            // Every placement costs a move (GDD 2.4).
            for (var i = 0; i < limit; i++)
            {
                Require(controller.Game.TryPlace(0, i % 2), "Could not spend a move on the loss fixture.");
            }

            Require(controller.State.Status == GameState.Lost, "The loss fixture did not run out of moves.");
        }

        private static IEnumerator OpenResumePopup()
        {
            var catalog = Resources.Load<LevelCatalog>("GameCatalog");
            for (var i = 0; i < 3; i++)
            {
                RecordWins(catalog.chapters[i], LevelCatalog.LevelsPerChapter);
            }
            RecordWins(catalog.chapters[3], 7);
            yield return LoadLevel("c4-l08");
            var controller = Controller();
            var movesToSpend = controller.State.MoveLimit - 4;
            for (var i = 0; i < movesToSpend; i++)
            {
                Require(controller.Game.TryPlace(0, i % 2), "Could not prepare the unfinished night level.");
            }

            Require(controller.State.Moves.Remaining == 4, "The resume fixture must have four moves remaining.");
            controller.SaveAttempt();
            yield return LoadScene(GameSession.StartScene);
            yield return WaitFor("PlayButton");
            Click("PlayButton");
        }

        private static void RenderPng(string path)
        {
            var image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            var view = new GameObject("Screenshot UI camera", typeof(Camera));
            var camera = view.GetComponent<Camera>();
            var target = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.ARGB32);
            var previousTarget = RenderTexture.active;
            var restoreUi = new Stack<Action>();
            try
            {
                RenderTexture.active = target;
                GL.Clear(true, true, Color.black);
                var gameplay = Object.FindObjectOfType<GameplayController>();
                var world = gameplay ? gameplay.WorldCamera : Camera.main;
                if (world)
                {
                    RenderWorld(world, target);
                }

                // Draw former overlay canvases over the world using their existing sorting orders.
                // Place the camera away from world geometry and use the entire portrait safe area.
                camera.enabled = false;
                camera.transform.position = new Vector3(0, 0, -1000);
                camera.farClipPlane = 10;
                camera.clearFlags = CameraClearFlags.Depth;
                camera.targetTexture = target;
                foreach (var canvas in Object.FindObjectsOfType<Canvas>())
                {
                    if (canvas.isRootCanvas && canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                    {
                        RouteOverlay(canvas, camera, restoreUi);
                    }
                }

                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                File.WriteAllBytes(path, image.EncodeToPNG());
            }
            finally
            {
                while (restoreUi.Count > 0)
                {
                    restoreUi.Pop()();
                }

                camera.targetTexture = null;
                RenderTexture.active = previousTarget;
                camera.targetTexture = null;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(view);
                Object.Destroy(image);
            }
        }

        private static void RenderWorld(Camera camera, RenderTexture target)
        {
            var texture = camera.targetTexture;
            var viewport = camera.rect;
            var aspect = camera.aspect;
            try
            {
                camera.targetTexture = target;
                camera.rect = new Rect(0, 0, 1, 1);
                camera.aspect = (float)Width / Height;
                camera.Render();
            }
            finally
            {
                camera.targetTexture = texture;
                camera.rect = viewport;
                camera.aspect = aspect;
            }
        }

        private static void RouteOverlay(Canvas canvas, Camera camera, Stack<Action> restore)
        {
            var oldCamera = canvas.worldCamera;
            var oldDistance = canvas.planeDistance;
            restore.Push(() =>
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera = oldCamera;
                canvas.planeDistance = oldDistance;
            });

            canvas.worldCamera = camera;
            canvas.planeDistance = 1;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            foreach (var rect in canvas.GetComponentsInChildren<RectTransform>())
            {
                if (rect != canvas.transform.Find("SafeArea") && rect.name != "OnboardingSafeArea")
                {
                    continue;
                }

                var oldPosition = rect.anchoredPosition;
                var oldScale = rect.localScale;
                restore.Push(() =>
                {
                    rect.anchoredPosition = oldPosition;
                    rect.localScale = oldScale;
                });
                rect.anchoredPosition = Vector2.zero;
                rect.localScale = Vector3.one * PortraitViewport.FitScale(PortraitViewport.SafeArea);
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private static void Fail(Exception exception)
        {
            Debug.LogError($"[ScreenCaptureTool] Failed at '{currentShot ?? "startup"}'. {exception}");
            Finish(1);
        }

        private static void Finish(int exitCode)
        {
            EditorApplication.update -= Tick;
            // Keep the temporary profile active through gameplay shutdown callbacks.
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                SessionState.SetInt(RunKey + ".ExitCode", exitCode);
                EditorApplication.isPlaying = false;
                return;
            }

            Exit(exitCode);
        }

        private static void Exit(int exitCode)
        {
            EditorApplication.update -= Tick;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            SessionState.EraseBool(RunKey);
            SessionState.EraseBool(RunKey + ".StartedPlay");
            SessionState.EraseBool(RunKey + ".Layouts");
            PortraitViewport.OutputSize = null;
            SessionState.EraseString(RunKey + ".StartedUtc");
            SessionState.EraseInt(RunKey + ".ExitCode");
            if (started)
            {
                GameplayController.SkipIntroForTests = skipIntroBeforeCapture;
                DevSettings.Current.unlockAllLevels = unlockBeforeCapture;
            }

            PlayerProgress.UseTemporaryProfile = false;
            EditorApplication.Exit(exitCode);
        }
    }
}
