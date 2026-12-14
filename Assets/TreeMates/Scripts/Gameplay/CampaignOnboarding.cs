using System.Linq;
using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TreeMates
{
    internal sealed class CampaignOnboarding : MonoBehaviour
    {
        private const string Prefix = "TreeMates.Onboarding.";
        private static readonly Color TutorialShade = new Color(.09f, .065f, .045f, .73f);
        private const float SpotlightTouchRadius = .8f;
        private readonly Image[] shade = new Image[4];
        private GameplayController controller;
        private Canvas canvas;
        private LevelRuntime level;
        private RectTransform overlay;
        private RectTransform safeArea;
        private RectTransform speech;
        private RectTransform speechFrame;
        private RectTransform spotlight;
        private Texture2D spotlightTexture;
        private Texture2D handTexture;
        private float handNudge;
        private RectTransform hand;
        private RectTransform target;
        private Image blocker;
        private Transform focus;
        private Vector2 focusSize;
        private PlantRuntime inspected;
        private SlotRuntime[] watered;
        private Vector2Int sprinklerCell;
        private Image[,] guideDrops;
        private RectTransform otherDiagonal;
        private bool advanced;
        private bool skipped;

        internal void Initialize(GameplayController owner, Canvas introCanvas, LevelRuntime runtime)
        {
            controller = owner;
            canvas = introCanvas;
            level = runtime;
        }

        private string ChapterKey => Prefix + "Chapter." + level.Definition.chapterIndex;

        internal bool HasDialogue()
        {
            var definition = level.Definition;
            return canvas && controller.UsesCampaignUI && definition.levelIndex == 1 &&
                definition.kind == LevelKind.Main && definition.chapterIndex >= 1 &&
                definition.chapterIndex <= 5 && !Seen(ChapterKey);
        }

        internal IEnumerator PlayDialogue()
        {
            var chapter = level.Definition.chapterIndex;
            Open("ChapterDialogue");
            var backdrop = Art(overlay, "DialogueBackground", ArtLibrary.Background(chapter),
                Vector2.zero, Vector2.zero);
            backdrop.transform.SetAsFirstSibling();
            UiSkin.Stretch(backdrop.rectTransform);
            backdrop.preserveAspect = true;
            if (backdrop.sprite)
            {
                var cover = backdrop.gameObject.AddComponent<AspectRatioFitter>();
                cover.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                cover.aspectRatio = backdrop.sprite.rect.width / backdrop.sprite.rect.height;
            }
            SkipButton("SkipDialogueButton");

            var crop = UiSkin.Rect(safeArea, "DialogueNpc", new Vector2(-272, -164), new Vector2(522, 580));
            crop.gameObject.AddComponent<RectMask2D>();
            var panel = UiSkin.Frame(safeArea, "DialogueBubble", "Control/Speech", new Vector2(0, -724),
                new Vector2(1030, 384), UiSkin.Cream).rectTransform;
            var plate = UiSkin.Frame(safeArea, "DialogueNameplate", "Card/ActiveChip", new Vector2(-280, -536),
                new Vector2(330, 100), UiSkin.Green).rectTransform;
            var next = UiSkin.Button(panel, "DialogueNextButton", Strings.Get("next"), new Vector2(299, -77),
                new Vector2(306, CampaignLayout.TouchSize), UiSkin.Green, () => advanced = true, 54, trailingSpace: 122);
            Art(next.transform, "NextArrow", ArtLibrary.Load("Icons/play"), new Vector2(83, 0), Vector2.one * 48);

            for (var line = 1; line <= 2 && !skipped; line++)
            {
                var coLua = chapter != 4 && (line == 1 || chapter == 5);
                var portrait = ArtLibrary.Load(coLua ? "Characters/co_lua" : "Characters/chu_ma");
                if (portrait)
                {
                    var portraitHeight = 510f * portrait.rect.height / portrait.rect.width;
                    Art(crop, "Portrait", portrait, new Vector2(0, 280 - portraitHeight * .5f),
                        new Vector2(510, portraitHeight));
                }
                UiSkin.FramedLabel(plate, "Speaker", Strings.Get(coLua ? "coLua" : "chuMa"),
                    Vector2.zero, new Vector2(330, 82), 51);
                var label = Caption(panel, "DialogueText", Strings.Get($"chapterDialogue{chapter}_{line}"),
                    new Vector2(0, 69), new Vector2(866, 166), 66);
                label.alignment = TextAlignmentOptions.MidlineLeft;
                GameAudio.Instance?.PlayIntro(AudioEvents.U_npc_talk);
                advanced = false;
                yield return new WaitUntil(() => advanced || skipped);
            }

            if (skipped)
            {
                GameAudio.Instance?.StopIntroSounds();
            }
            Remember(ChapterKey);
            Close();
        }

        internal string Trial { get; private set; }

        internal IEnumerator PlayBoardLessons(PlantRuntime[] plants, SlotRuntime[] pots)
        {
            if (!HasBoardLessons(plants))
            {
                yield break;
            }

            var topic = Topic(level.LevelId);
            var started = Time.realtimeSinceStartup;
            if (topic == "night")
            {
                // Older profiles may already have seen one half of the combined lesson.
                if (!Seen(LessonKey))
                {
                    yield return Teach(topic, plants, pots);
                    Close();
                }

                var light = FindPlantWithNeed(plants, PlantNeedType.Light);
                if (!skipped && light && !Seen(NeedKey(PlantNeedType.Light)))
                {
                    yield return ExplainWish(light.Definition.color,
                        light.Definition.needs.Find(n => n.type == PlantNeedType.Light));
                }
                Remember(NeedKey(PlantNeedType.Light));
            }
            else if (WishFor(topic, out var type))
            {
                var plant = FindPlantWithNeed(plants, type);
                if (!plant)
                {
                    yield break;
                }
                yield return ExplainWish(plant.Definition.color, plant.Definition.needs.Find(n => n.type == type));
                Remember(NeedKey(type));
            }
            else
            {
                yield return Teach(topic, plants, pots);
            }

            if (!skipped && (topic == "hint" || topic == "extra_moves")) Trial = topic;
            Remember(LessonKey);
            Telemetry.Track("tutorial", row =>
            {
                row.level = level.LevelId;
                row.chapter = level.Definition.chapterIndex;
                row.levelNo = level.Definition.levelIndex;
                row.info = topic;
                row.result = skipped ? "skip" : "done";
                row.seconds = Mathf.Round((Time.realtimeSinceStartup - started) * 10f) / 10f;
            });
            Close();
        }

        public static string Topic(string levelId)
        {
            switch (levelId)
            {
                case "c1-l01": return "placement";
                case "c1-l02": return "position";
                case "c1-l03": return "preview";
                case "c1-l04": return "swap";
                case "c1-l05": return "reset";
                case "c1-l06": return "hint";
                case "c1-l08": return "extra_moves";
                case "c2-l01": return "near";
                case "c2-l03": return "sprinkler";
                case "c2-l05": return "soil";
                case "c3-l01": return "avoid";
                case "c3-l05": return "rain";
                case "c4-l01": return "near_two";
                case "c4-l07": return "night";
                case "c5-l01": return "avoid_two";
                default: return "";
            }
        }

        private static bool WishFor(string topic, out PlantNeedType type)
        {
            switch (topic)
            {
                case "near": type = PlantNeedType.Near; return true;
                case "avoid": type = PlantNeedType.Avoid; return true;
                default: type = default; return false;
            }
        }

        internal bool HasBoardLessons(PlantRuntime[] plants)
        {
            var topic = Topic(level.LevelId);
            if (!controller.UsesCampaignUI || !canvas || !controller.WorldCamera || topic.Length == 0)
            {
                return false;
            }
            if (topic == "night")
            {
                return !Seen(LessonKey) || !Seen(NeedKey(PlantNeedType.Light));
            }
            return !Seen(LessonKey) && (!WishFor(topic, out var type) || !Seen(NeedKey(type)));
        }

        private string LessonKey => Prefix + "Lesson." + level.LevelId +
            (level.LevelId == "c1-l06" ? ".hint" : level.LevelId == "c2-l03" ? ".wet" : "");

        private static PlantRuntime FindPlantWithNeed(PlantRuntime[] plants, PlantNeedType type)
        {
            return Array.Find(plants, item => item.Definition.needs.Exists(need => need.type == type));
        }

        private IEnumerator Teach(string lesson, PlantRuntime[] plants, SlotRuntime[] pots)
        {
            Open("CampaignTutorial");
            for (var i = 0; i < shade.Length; i++)
            {
                shade[i] = TreeMatesArt.Picture(safeArea, "SpotlightShade" + i, "", Vector2.zero, Vector2.zero);
                shade[i].color = TutorialShade;
            }

            spotlightTexture = MakeSpotlightTexture();
            spotlight = TexturePicture("Spotlight", spotlightTexture, Vector2.zero);
            target = CreateTutorialTarget("TutorialTarget");

            var bubbleSize = new Vector2(760, 302);
            speech = UiSkin.Rect(safeArea, "TutorialBubble", Vector2.zero, bubbleSize);
            speechFrame = UiSkin.Frame(speech, "SpeechFrame", "Control/Speech", Vector2.zero, bubbleSize,
                UiSkin.Cream).rectTransform;
            handTexture = MakeHandTexture();
            hand = TexturePicture("TutorialHand", handTexture, new Vector2(235, 191));
            StartCoroutine(AnimateHand(hand));
            SkipButton("SkipTutorialButton");

            switch (lesson)
            {
                case "placement":
                    yield return TeachPlacement(plants, pots);
                    break;
                case "position":
                    yield return TeachPosition(plants, pots);
                    break;
                case "soil":
                    yield return TeachSoil(pots);
                    break;
                case "preview":
                    var preview = FindPlantWithNeed(plants, PlantNeedType.Position);
                    if (preview)
                    {
                        Inspect(preview);
                        yield return PointTo(preview.transform, Vector2.one * 1.65f, Strings.Get("tutorialWish"));
                    }
                    break;
                case "near_two":
                case "avoid_two":
                    var type = lesson == "near_two" ? PlantNeedType.Near : PlantNeedType.Avoid;
                    var pair = Array.Find(plants, p => p.Definition.needs.Count(n => n.type == type) == 2);
                    if (pair)
                    {
                        Inspect(pair);
                        yield return PointTo(pair.transform, Vector2.one * 1.65f, Strings.Get("tutorial_" + lesson));
                    }
                    break;
                case "swap":
                    yield return TeachSwap(plants, pots);
                    break;
                case "reset":
                case "hint":
                case "extra_moves":
                    var buttonName = lesson == "reset" ? "RestartButton" :
                        lesson == "hint" ? "HintButton" : "AddMovesButton";
                    yield return PointTo(canvas.transform.Find("SafeArea/" + buttonName), Vector2.zero,
                        Strings.Get("tutorial_" + lesson));
                    break;
                case "move_limit":
                    var counter = canvas.transform.Find("SafeArea/TopBar/MovesPill");
                    yield return PointTo(counter, Vector2.zero, Strings.Format("tutorialMoves", level.MoveLimit));
                    break;
                case "sprinkler":
                    yield return TeachSprinkler(pots);
                    break;
                case "night":
                    var lamp = GameObject.Find("Lamp");
                    if (lamp)
                    {
                        yield return PointTo(lamp.transform, Vector2.one * controller.CellSize, Strings.Get("tutorialNight"));
                    }
                    break;
                case "rain":
                    var wet = Array.Find(pots, p => new BoardConditions(level.Definition, p.Index).IsWet);
                    var dry = Array.Find(pots, p => !new BoardConditions(level.Definition, p.Index).IsWet);
                    if (wet && dry)
                    {
                        yield return PointTo(wet.transform, Vector2.one, Strings.Get("tutorialRain"));
                        if (!skipped)
                        {
                            yield return PointTo(dry.transform, Vector2.one, Strings.Get("tutorialCover"));
                        }
                    }
                    break;
            }

            ClearInspection();
        }

        private IEnumerator TeachPlacement(PlantRuntime[] plants, SlotRuntime[] pots)
        {
            var plant = plants.Length > 0 ? plants[0] : null;
            var pot = plant ? SolutionPot(plant, pots) : null;
            if (!plant || !pot)
            {
                yield break;
            }

            yield return PointTo(plant.transform, Vector2.one * 1.65f, Strings.Get("tutorialSelect"));
            if (skipped)
            {
                yield break;
            }

            Inspect(plant);
            yield return PointTo(pot.transform, Vector2.one * 1.7f, Strings.Get("tutorialPot"));
            ClearInspection();
            if (skipped || !controller.Game.PlaceDuringTutorial(level, plant.Index, pot.Index))
            {
                yield break;
            }

            yield return PointTo(plant.transform, Vector2.one * 1.65f, Strings.Get("tutorialPlaced"));
        }

        private IEnumerator TeachPosition(PlantRuntime[] plants, SlotRuntime[] pots)
        {
            var plant = Array.Find(plants, item => item.Definition.needs.Exists(need => need.type == PlantNeedType.Position));
            if (!plant)
            {
                yield break;
            }

            yield return PointTo(plant.transform, Vector2.one * 1.65f, Strings.Get("tutorialPositionSelect"));
            if (skipped)
            {
                yield break;
            }

            Inspect(plant);
            var pot = SolutionPot(plant, pots);
            if (!pot || !pot.GetComponent<SlotView>().IsWishGlowing)
            {
                pot = Array.Find(pots, candidate => candidate.GetComponent<SlotView>().IsWishGlowing);
            }

            if (!pot)
            {
                yield break;
            }

            yield return PointTo(pot.transform, Vector2.one * 1.7f, Strings.Get("tutorialPositionPot"));
            ClearInspection();
            if (skipped)
            {
                yield break;
            }

            controller.Game.PlaceDuringTutorial(level, plant.Index, pot.Index);
            Remember(NeedKey(PlantNeedType.Position));
            var faces = new[] { "sad", "cry", "happy" };
            for (var i = 0; i < faces.Length; i++)
            {
                Art(speech, "Face" + i, ArtLibrary.Load("Faces/" + faces[i]),
                    new Vector2((i - 1) * 136, 64), Vector2.one * 75);
            }
            yield return PointTo(plant.transform, Vector2.one * 1.65f, Strings.Get("tutorialMood"), true);
        }

        private RectTransform CreateTutorialTarget(string name)
        {
            var rect = UiSkin.Rect(safeArea, name, Vector2.zero, Vector2.zero);
            var hit = rect.gameObject.AddComponent<TutorialTargetImage>();
            hit.color = Color.clear;
            hit.canvasRenderer.cullTransparentMesh = false;
            var button = UiSkin.AttachButton(hit, () => advanced = true);
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            return rect;
        }

        private IEnumerator TeachSprinkler(SlotRuntime[] pots)
        {
            // Only point at wet pots. The tap reveals the second part without placing a plant.
            var board = level.Definition;
            sprinklerCell = board.sprayCells[0].gridPosition;
            watered = pots.Where(p => new BoardConditions(board, p.Index).IsWet)
                .OrderBy(p => p.Definition.gridPosition.x).ToArray();
            var straight = Array.Find(watered, p => p.Definition.gridPosition.x == sprinklerCell.x);
            var diagonal = Array.FindLast(watered, p => p.Definition.gridPosition.x != sprinklerCell.x);
            if (!straight || !diagonal)
            {
                watered = null;
                yield break;
            }

            spotlight.gameObject.SetActive(false);
            var tuning = GameTuning.Current;
            guideDrops = new Image[watered.Length, tuning.sprinklerGuideDrops];
            for (var row = 0; row < watered.Length; row++)
            {
                for (var i = 0; i < guideDrops.GetLength(1); i++)
                {
                    var drop = Art(safeArea, $"SprinklerGuideDrop_{row}_{i}", PrototypeArt.Shape("Drop"),
                        Vector2.zero, Vector2.zero, false);
                    drop.raycastTarget = false;
                    drop.color = tuning.sprinklerGuideColor;
                    guideDrops[row, i] = drop;
                }
            }

            ShowWaterPaths(false);
            yield return PointTo(straight.transform, Vector2.one, Strings.Get("tutorialSprinkler"));
            if (!skipped)
            {
                ShowWaterPaths(true);
                yield return PointTo(diagonal.transform, Vector2.one, Strings.Get("tutorialSprinklerDiagonal"));
            }
        }

        private void ShowWaterPaths(bool diagonal)
        {
            if (diagonal)
            {
                otherDiagonal = CreateTutorialTarget("OtherWetPot");
            }
            for (var row = 0; row < watered.Length; row++)
            {
                var pot = watered[row];
                var visible = (pot.Definition.gridPosition.x != sprinklerCell.x) == diagonal;
                pot.GetComponent<SlotView>().SetWishGlow(visible, true);
                for (var i = 0; i < guideDrops.GetLength(1); i++)
                {
                    guideDrops[row, i].enabled = visible;
                }
            }
        }

        // Keep the can, all wet rims and the water paths visible when the viewport changes.
        private void PositionWaterPaths()
        {
            var camera = controller.WorldCamera;
            var screen = (Vector2)PortraitViewport.Size;
            var area = PortraitViewport.SafeArea;
            var scale = PortraitViewport.FitScale(area);
            Vector2 Project(Vector3 world) =>
                (Vector2.Scale(camera.WorldToViewportPoint(world), screen) - area.center) / scale;
            var center = Project(focus.position);
            var cell = controller.CellSize * screen.y / (2f * camera.orthographicSize * scale);
            var screenLow = -area.center / scale;
            var screenHigh = (screen - area.center) / scale;
            var source = Project(controller.GridPosition(sprinklerCell));
            var min = new Vector2(Project(watered[0].transform.position).x, center.y) - Vector2.one * cell * .5f;
            var max = new Vector2(Project(watered[watered.Length - 1].transform.position).x, source.y)
                + Vector2.one * cell * .5f;
            PlaceShade(0, screenLow, new Vector2(min.x, screenHigh.y));
            PlaceShade(1, new Vector2(max.x, screenLow.y), screenHigh);
            PlaceShade(2, new Vector2(min.x, screenLow.y), new Vector2(max.x, min.y));
            PlaceShade(3, new Vector2(min.x, max.y), new Vector2(max.x, screenHigh.y));

            var tuning = GameTuning.Current;
            var phase = tuning.reduceUiMotion ? .5f :
                Mathf.Repeat(Time.unscaledTime / tuning.sprinklerGuideSeconds, 1f);
            var size = Vector2.one * (cell * tuning.sprinklerGuideDropSize);
            var count = guideDrops.GetLength(1);
            for (var row = 0; row < watered.Length; row++)
            {
                if (!guideDrops[row, 0].enabled)
                {
                    continue;
                }
                var rim = Project(watered[row].transform.position) + Vector2.up * size.y;
                var start = source + Vector2.down * size.y;
                for (var i = 0; i < count; i++)
                {
                    var position = Vector2.Lerp(start, rim, (i + phase) / count);
                    TreeMatesArt.Place(guideDrops[row, i].rectTransform, position, size);
                }
            }

            TreeMatesArt.Place(target, center, Vector2.one * cell);
            speech.anchoredPosition = new Vector2(source.x, max.y + speech.rect.height * .5f);
            if (otherDiagonal)
            {
                TreeMatesArt.Place(otherDiagonal, Project(watered[0].transform.position), Vector2.one * cell);
            }
            var direction = otherDiagonal ? -1f : 1f;
            hand.localScale = new Vector3(direction, 1f, 1f);
            hand.anchoredPosition = center + Vector2.left * (direction * (cell * .35f + hand.rect.width * .5f - handNudge)) + Vector2.down * cell * .2f;
        }

        private IEnumerator TeachSoil(SlotRuntime[] pots)
        {
            var wet = Array.Find(pots, pot => new BoardConditions(level.Definition, pot.Index).IsWet);
            var dry = Array.Find(pots, pot => !new BoardConditions(level.Definition, pot.Index).IsWet);
            if (!wet || !dry)
            {
                yield break;
            }

            yield return PointTo(wet.transform, Vector2.one * 1.7f, Strings.Get("tutorialWet"));
            if (!skipped)
            {
                yield return PointTo(dry.transform, Vector2.one * 1.7f, Strings.Get("tutorialDry"));
            }
            if (!skipped)
            {
                Remember(NeedKey(PlantNeedType.Soil));
            }
        }

        private IEnumerator TeachSwap(PlantRuntime[] plants, SlotRuntime[] pots)
        {
            // Set up a swap through the player's own tray placements.
            var first = plants[0];
            var second = Array.Find(plants, plant =>
                plant.Definition.needs.Exists(need => need.type == PlantNeedType.Position &&
                    need.position == PositionNeed.Bottom));
            var firstPot = SolutionPot(first, pots);
            var secondPot = second ? SolutionPot(second, pots) : null;
            if (firstPot && secondPot && first != second && firstPot != secondPot)
            {
                yield return MovePlant(first, secondPot, secondPot.transform, "tutorialPot");
                if (!skipped)
                {
                    yield return MovePlant(second, firstPot, firstPot.transform, "tutorialPot");
                }
                if (!skipped)
                {
                    yield return MovePlant(first, firstPot, second.transform, "tutorialSwap");
                }
            }

        }

        private SlotRuntime SolutionPot(PlantRuntime plant, SlotRuntime[] pots)
        {
            var answer = Array.Find(level.Definition.referenceSolution, item => item.plantId == plant.Definition.plantId);
            return Array.Find(pots, item => item.Definition.slotId == answer?.slotId);
        }

        private IEnumerator MovePlant(PlantRuntime plant, SlotRuntime destination, Transform destinationFocus,
            string destinationKey)
        {
            yield return PointTo(plant.transform, Vector2.one * 1.45f, Strings.Get("tutorialSelect"));
            if (!skipped)
            {
                Inspect(plant);
                yield return PointTo(destinationFocus, Vector2.one * 1.45f, Strings.Get(destinationKey));
                ClearInspection();
                if (!skipped)
                {
                    controller.Game.PlaceDuringTutorial(level, plant.Index, destination.Index);
                }
            }
        }

        private IEnumerator PointTo(Transform item, Vector2 size, string message, bool withFaces = false)
        {
            focus = item;
            focusSize = size;
            var offset = new Vector2(0, withFaces ? -45 : 0);
            var label = Caption(speech, "TutorialText", message, offset,
                new Vector2(644, withFaces ? 100 : 172), 61);
            label.color = UiSkin.Ink;
            advanced = false;
            PositionSpotlight();
            yield return new WaitUntil(() => advanced || skipped);
        }

        private IEnumerator ExplainWish(PlantColor color, PlantNeed need)
        {
            Open("WishPopup");
            // GDD 4: pictures only (wish icon + a "met" card and a "not met" card), no sentence.
            var panel = WishExampleArt.Panel(safeArea);
            WishExampleArt.Build(panel, color, need);
            UiSkin.Button(panel, "WishDoneButton", Strings.Get("understood"), new Vector2(0, -435),
                new Vector2(708, 148), UiSkin.Green, () => advanced = true, 70);
            SkipButton("SkipTutorialButton");
            yield return new WaitUntil(() => advanced || skipped);
        }

        private void Open(string name)
        {
            advanced = false;
            skipped = false;
            overlay = LevelIntroView.CreateOverlayLayer(canvas, name);
            UiSkin.Stretch(overlay);
            blocker = TreeMatesArt.Picture(overlay, "OnboardingBlocker", "", Vector2.zero, Vector2.zero);
            blocker.color = new Color(.09f, .065f, .045f, .66f);
            blocker.raycastTarget = true;
            blocker.canvasRenderer.cullTransparentMesh = false;
            UiSkin.Stretch(blocker.rectTransform);
            safeArea = UiSkin.Rect(overlay, "OnboardingSafeArea", Vector2.zero, new Vector2(1080, 1920));
            if (EventSystem.current)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
            FitSafeArea();
        }

        private void LateUpdate()
        {
            if (overlay)
            {
                FitSafeArea();
                PositionSpotlight();
            }
        }

        private void SkipButton(string name)
        {
            var size = new Vector2(244, CampaignLayout.TouchSize);
            var button = UiSkin.Button(safeArea, name, Strings.Get("skipIntro"), Vector2.zero,
                size, UiSkin.Cream, () => skipped = true, 40);
            CampaignLayout.Anchor((RectTransform)button.transform, Vector2.one,
                -size * .5f - Vector2.one * CampaignLayout.Margin);
        }

        private void FitSafeArea()
        {
            if (canvas.TryGetComponent<CampaignCanvas>(out var campaign))
            {
                safeArea.sizeDelta = campaign.Root.sizeDelta;
                safeArea.anchoredPosition = campaign.Root.anchoredPosition;
                safeArea.localScale = campaign.Root.localScale;
                return;
            }

            var bounds = Screen.safeArea;
            var low = Local(overlay, bounds.min);
            var high = Local(overlay, bounds.max);
            safeArea.anchoredPosition = (low + high) * .5f;
            safeArea.localScale = Vector3.one * Mathf.Min((high.x - low.x) / 1080f, (high.y - low.y) / 1920f);
        }

        private void PositionSpotlight()
        {
            if (!focus)
            {
                return;
            }

            blocker.color = Color.clear;
            if (watered != null)
            {
                PositionWaterPaths();
                return;
            }
            Vector2 screenMin;
            Vector2 screenMax;
            if (focus is RectTransform rect)
            {
                screenMin = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.min));
                screenMax = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.max));
            }
            else
            {
                var camera = controller.WorldCamera;
                var slot = focus.GetComponent<SlotRuntime>();
                var size = slot ? Vector2.one * controller.CellSize : focusSize;
                screenMin = camera.WorldToScreenPoint(focus.position - (Vector3)size * .5f);
                screenMax = camera.WorldToScreenPoint(focus.position + (Vector3)size * .5f);
            }

            var low = Local(safeArea, screenMin);
            var high = Local(safeArea, screenMax);
            var center = (low + high) * .5f;
            var diameter = Mathf.Max(high.x - low.x, high.y - low.y) / SpotlightTouchRadius;
            var radius = diameter * .5f;
            var spotMin = center - Vector2.one * radius;
            var spotMax = center + Vector2.one * radius;

            // Fill the entire overlay, including the margins outside the fitted safe area.
            var screenLow = Local(safeArea, Vector2.zero);
            var screenHigh = Local(safeArea, new Vector2(Screen.width, Screen.height));
            PlaceShade(0, screenLow, new Vector2(spotMin.x, screenHigh.y));
            PlaceShade(1, new Vector2(spotMax.x, screenLow.y), screenHigh);
            PlaceShade(2, new Vector2(spotMin.x, screenLow.y), new Vector2(spotMax.x, spotMin.y));
            PlaceShade(3, new Vector2(spotMin.x, spotMax.y), new Vector2(spotMax.x, screenHigh.y));
            TreeMatesArt.Place(spotlight, center, Vector2.one * diameter);
            TreeMatesArt.Place(target, center, Vector2.one * diameter * SpotlightTouchRadius);

            var captionY = spotMax.y + 136f;
            var below = captionY > 740f;
            if (below)
            {
                captionY = spotMin.y - 136f;
            }

            // The speech art has a lower-left tail. Flip only the art when it sits below or left of the target.
            var tailDirection = center.x > 0f ? -1f : 1f;
            speechFrame.localScale = new Vector3(tailDirection, below ? -1f : 1f, 1f);
            speech.anchoredPosition = new Vector2(Mathf.Clamp(center.x + tailDirection * 210f, -160f, 160f),
                captionY);
            var handDirection = center.x - radius < -390f ? -1f : 1f;
            hand.localScale = new Vector3(handDirection, 1f, 1f);
            hand.anchoredPosition = center + new Vector2(-handDirection * (radius + 36f - handNudge), -18f);
        }

        private void PlaceShade(int index, Vector2 min, Vector2 max)
        {
            var size = Vector2.Max(Vector2.zero, max - min);
            TreeMatesArt.Place(shade[index].rectTransform, min + size * .5f, size);
        }

        private RectTransform TexturePicture(string name, Texture2D texture, Vector2 size)
        {
            var rect = UiSkin.Rect(safeArea, name, Vector2.zero, size);
            var picture = rect.gameObject.AddComponent<RawImage>();
            picture.texture = texture;
            picture.raycastTarget = false;
            return rect;
        }

        private IEnumerator AnimateHand(RectTransform pointer)
        {
            var elapsed = 0f;
            while (pointer && pointer.gameObject.activeInHierarchy && !GameTuning.Current.reduceUiMotion)
            {
                var phase = Mathf.Repeat(elapsed, .95f) / .95f;
                var tap = Mathf.Sin(Mathf.PI * Mathf.Clamp01(phase / .55f));
                handNudge = 14f * tap * tap;
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            handNudge = 0f;
        }

        private static Texture2D MakeSpotlightTexture()
        {
            var gold = PrototypeArt.Hex("FFD17B");
            return PaintTexture(192, 192, point =>
            {
                var radius = point.magnitude / 96f;
                var fade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.66f, .98f, radius));
                var halo = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Abs(radius - .75f) / .25f);
                var tint = Color.Lerp(gold, TutorialShade, fade);
                tint.a = Mathf.Max(.26f * halo, TutorialShade.a * fade);
                return tint;
            });
        }

        private static Texture2D MakeHandTexture()
        {
            var ink = PrototypeArt.Hex("573318");
            var gold = PrototypeArt.Hex("FFBF45");
            var white = PrototypeArt.Hex("FFF9EB");
            return PaintTexture(176, 144, point =>
            {
                var palm = Vector2.Distance(point, new Vector2(-30f, -12f)) - 33f;
                var thumb = Capsule(point, new Vector2(-29f, 5f), new Vector2(-5f, 11f), 14f);
                var finger = Capsule(point, new Vector2(-13f, -4f), new Vector2(55f, -15f), 12f);
                var knuckles = Capsule(point, new Vector2(-25f, -30f), new Vector2(8f, -27f), 17f);
                var glove = Mathf.Min(Mathf.Min(palm, thumb), Mathf.Min(finger, knuckles));

                var accent = Capsule(point, new Vector2(23f, 21f), new Vector2(10f, 31f), 3.5f);
                accent = Mathf.Min(accent, Capsule(point, new Vector2(37f, 28f), new Vector2(27f, 47f), 4f));
                accent = Mathf.Min(accent, Capsule(point, new Vector2(52f, 30f), new Vector2(50f, 52f), 4f));
                if (accent < 2.5f)
                {
                    var ray = Color.Lerp(white, gold, Mathf.Clamp01(-accent + .5f));
                    ray.a = Mathf.Clamp01(2.5f - accent);
                    return ray;
                }

                var color = Color.Lerp(ink, white, Mathf.Clamp01(-glove + .5f));
                color.a = Mathf.Clamp01(4.5f - glove);
                return color;
            });
        }

        private static float Capsule(Vector2 point, Vector2 start, Vector2 end, float radius)
        {
            var segment = end - start;
            var along = Mathf.Clamp01(Vector2.Dot(point - start, segment) / segment.sqrMagnitude);
            return Vector2.Distance(point, start + segment * along) - radius;
        }

        private static Texture2D PaintTexture(int width, int height, Func<Vector2, Color> sample)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[width * height];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    pixels[y * width + x] = sample(new Vector2(x + .5f - width * .5f, y + .5f - height * .5f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private void Inspect(PlantRuntime plant)
        {
            inspected = plant;
            plant.GetComponent<PlantView>().SetSelected(true);
            controller.ShowInspection(plant);
        }

        private void ClearInspection()
        {
            if (inspected)
            {
                inspected.GetComponent<PlantView>().SetSelected(false);
                controller.HideInspection(inspected);
                inspected = null;
            }
        }

        private void Close()
        {
            focus = null;
            if (watered != null)
            {
                foreach (var pot in watered)
                {
                    if (pot)
                    {
                        pot.GetComponent<SlotView>().SetWishGlow(false, false);
                    }
                }
                watered = null;
                otherDiagonal = null;
                guideDrops = null;
            }
            if (overlay)
            {
                overlay.gameObject.SetActive(false);
                Destroy(overlay.gameObject);
                overlay = null;
            }

            if (spotlightTexture)
            {
                Destroy(spotlightTexture);
                Destroy(handTexture);
                spotlightTexture = null;
                handTexture = null;
            }
        }

        private void OnDisable()
        {
            ClearInspection();
            Close();
        }

        private static Image Art(Transform parent, string name, Sprite sprite, Vector2 at, Vector2 size,
            bool preserveAspect = true)
        {
            var image = TreeMatesArt.Picture(parent, name, "", at, size);
            image.sprite = sprite;
            image.preserveAspect = preserveAspect;
            return image;
        }

        private static TMP_Text Caption(Transform parent, string name, string message, Vector2 at, Vector2 size, int font)
        {
            return UiSkin.Paragraph(parent, name, message, at, size, font);
        }

        private static Vector2 Local(RectTransform rect, Vector2 point)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, point, null, out var local);
            return local;
        }

        private static string NeedKey(PlantNeedType type) => Prefix + "CampaignNeed." + type;
        private bool Seen(string key) => controller.Game.Progress.HasSeen(key);
        private void Remember(string key) => controller.Game.Progress.MarkSeen(key);
    }

    internal sealed class TutorialTargetImage : Image
    {
        public override bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, eventCamera,
                    out var local))
            {
                return false;
            }

            var radius = rectTransform.rect.width * .5f;
            return local.sqrMagnitude <= radius * radius;
        }
    }
}
