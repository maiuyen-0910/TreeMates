using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TreeMates
{
    public sealed class BoardLayoutTests
    {
        private const float Tolerance = .01f;
        private static readonly Vector2Int[] Sizes =
        {
            new Vector2Int(1080, 1920),
            new Vector2Int(720, 1280),
            new Vector2Int(1080, 2340),
            new Vector2Int(900, 2340),
            new Vector2Int(1080, 2400),
            new Vector2Int(1536, 2048)
        };

        private bool oldSkipIntro;
        private bool oldUnlock;
        private Vector2Int? oldSize;
        private Rect? oldSafeArea;
        private string savedProgress;

        [SetUp]
        public void SetUp()
        {
            oldSkipIntro = GameplayController.SkipIntroForTests;
            oldUnlock = DevSettings.Current.unlockAllLevels;
            oldSize = PortraitViewport.OutputSize;
            oldSafeArea = PortraitViewport.OutputSafeArea;
            PortraitViewport.OutputSafeArea = null;
            savedProgress = PlayerProgress.Shared.ToJson();
            PlayerProgress.Shared.ResetAll();
            GameSession.ConsumeRequestedLevel();
            GameplayController.SkipIntroForTests = true;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return SceneManager.LoadSceneAsync(GameSession.StartScene);
            GameplayController.SkipIntroForTests = oldSkipIntro;
            DevSettings.Current.unlockAllLevels = oldUnlock;
            PortraitViewport.OutputSize = oldSize;
            PortraitViewport.OutputSafeArea = oldSafeArea;
            JsonUtility.FromJsonOverwrite(savedProgress, PlayerProgress.Shared);
            PlayerProgress.Shared.Save();
        }

        [UnityTest]
        public IEnumerator SolvedCampaignBoardsFitTheFloorAtEveryAspect()
        {
            PortraitViewport.OutputSize = Sizes[0];
            GameSession.RequestLevel("c1-l01");
            yield return SceneManager.LoadSceneAsync(GameSession.GameplayScene);
            yield return null;
            var game = Object.FindObjectOfType<GameplayController>();
            Assert.That(game, Is.Not.Null);
            Assert.That(game.Catalog.levels.Length, Is.EqualTo(60));

            foreach (var level in game.Catalog.levels)
            {
                foreach (var (size, safeArea) in BoardViewports())
                {
                    PortraitViewport.OutputSafeArea = null;
                    PortraitViewport.OutputSize = size == Sizes[0] ? Sizes[1] : Sizes[0];
                    game.Game.LoadLevel(level);
                    yield return null;
                    // Reflow a loaded board before seating the reference solution.
                    PortraitViewport.OutputSize = size;
                    PortraitViewport.OutputSafeArea = safeArea;
                    yield return null;
                    yield return null;
                    Solve(game, level);
                    Physics2D.SyncTransforms();
                    AssertBoard(game, size);
                }
            }
        }

        private static System.Collections.Generic.IEnumerable<(Vector2Int, Rect?)> BoardViewports()
        {
            foreach (var size in Sizes)
            {
                yield return (size, null);
            }
            // Asymmetric camera cutout, gesture bar and side insets.
            yield return (new Vector2Int(1170, 2532), new Rect(0, 102, 1170, 2289));
            yield return (new Vector2Int(1080, 2280), new Rect(26, 65, 1040, 2105));
        }

        [UnityTest]
        public IEnumerator EachMapUsesItsChapterBackdropAndJoinsConsecutivePots()
        {
            DevSettings.Current.unlockAllLevels = true;
            PortraitViewport.OutputSize = Sizes[0];
            yield return SceneManager.LoadSceneAsync(GameSession.ChapterScene);
            yield return WaitFor("ChapterViewport");
            foreach (var chapter in Resources.Load<LevelCatalog>("GameCatalog").chapters)
            {
                Click("ChapterCard" + chapter.index);
                yield return WaitFor("LevelMap");
                AssertOverlay("ChapterCanvas", "PageBackground");
                var background = GameObject.Find("PageBackground").GetComponent<Image>();
                Assert.AreSame(Resources.Load<Sprite>("Art/Backgrounds/chapter" + chapter.index), background.sprite);
                Assert.AreEqual(Color.white, background.color);
                var path = GameObject.Find("GardenPath").GetComponent<RectTransform>();
                Assert.AreEqual(chapter.levels.Length - 1, path.childCount);
                for (var i = 1; i < chapter.levels.Length; i++)
                {
                    var link = path.Find("PathLink" + i).GetComponent<Image>();
                    Assert.IsFalse(link.raycastTarget);
                    var rect = link.rectTransform;
                    var start = rect.TransformPoint(Vector2.left * (rect.rect.width * .5f));
                    var end = rect.TransformPoint(Vector2.right * (rect.rect.width * .5f));
                    var from = GameObject.Find("LevelPot" + i).transform.position;
                    var to = GameObject.Find("LevelPot" + (i + 1)).transform.position;
                    Assert.Less(Vector3.Distance(start, from), Tolerance, link.name);
                    Assert.Less(Vector3.Distance(end, to), Tolerance, link.name);
                }
                Click("ChapterBackButton");
                yield return WaitFor("ChapterViewport");
            }
        }

        [UnityTest]
        public IEnumerator MenuChapterPickerAndMapKeepTheirSpriteProportions()
        {
            foreach (var size in Sizes)
            {
                PortraitViewport.OutputSize = size;
                yield return SceneManager.LoadSceneAsync(GameSession.StartScene);
                yield return null;
                AssertOverlay("MainMenuCanvas", "MenuBackground");
                Click("PlayButton");
                yield return WaitFor("ChaptersPage");
                AssertOverlay("ChapterCanvas", "PageBackground");
                Click("ChapterCard1");
                yield return WaitFor("LevelMap");
                AssertOverlay("ChapterCanvas", "PageBackground");
            }
        }

        [UnityTest]
        public IEnumerator NeedIconsKeepTheirSizeFromTwoToSevenCellsAndAvoidTheHeader()
        {
            // Bàn nhỏ nhất có ước muốn đất và bàn lớn nhất có ước muốn sáng/tối trong 60 màn.
            var needs = new[] { PlantNeedType.Soil, PlantNeedType.Light };
            var catalog = Resources.Load<LevelCatalog>("GameCatalog");
            int Side(LevelDefinition level) => Math.Max(level.boardWidth, level.boardHeight);
            bool Has(LevelDefinition level, PlantNeedType type) => level.plants.Any(plant => plant.needs.Exists(wish => wish.type == type));
            var smallest = catalog.levels.Where(level => Has(level, needs[0])).OrderBy(Side).First();
            var largest = catalog.levels.Where(level => Has(level, needs[1])).OrderByDescending(Side).First();
            var levels = new[] { smallest.levelId, largest.levelId };
            var sizes = new[] { Side(smallest), Side(largest) };
            foreach (var aspect in Sizes.Take(2))
            {
                PortraitViewport.OutputSize = aspect;
                for (var i = 0; i < levels.Length; i++)
                {
                    GameSession.RequestLevel(levels[i]);
                    yield return SceneManager.LoadSceneAsync(GameSession.GameplayScene);
                    yield return null;
                    var game = Object.FindObjectOfType<GameplayController>();
                    Assert.That(Side(game.State.Definition), Is.EqualTo(sizes[i]));
                    var need = needs[i];
                    var plant = Object.FindObjectsOfType<PlantRuntime>().First(
                        item => item.Definition.needs.Exists(wish => wish.type == need));
                    var top = Array.FindIndex(game.State.Definition.slots, slot => slot.gridPosition.y == 0 && !slot.isLocked);
                    Assert.That(game.Game.TryPlace(plant.Index, top), Is.True);
                    var camera = game.WorldCamera;
                    var pointer = new PointerEventData(EventSystem.current)
                    {
                        position = camera.WorldToScreenPoint(plant.transform.position),
                        button = PointerEventData.InputButton.Left
                    };
                    var input = plant.GetComponent<PlantDragController>();
                    input.OnPointerDown(pointer);
                    input.OnPointerUp(pointer);
                    Assert.That(game.SelectedPlant, Is.SameAs(plant));

                    var bubble = plant.GetComponent<PlantNeedBubble>().Panel;
                    var icon = bubble.Find("Need_" + need + "/NeedIcon").GetComponent<SpriteRenderer>();
                    var size = icon.bounds.size;
                    Assert.That(Mathf.Max(size.x, size.y), Is.InRange(.7f, 1.5f));
                    Assert.That(size.x / size.y, Is.EqualTo(icon.sprite.bounds.size.x / icon.sprite.bounds.size.y).Within(.01f));
                    var root = GameObject.Find("CampaignGameplayCanvas").transform.Find("SafeArea");
                    var header = HudWorldRect(root, "TopBar", camera, aspect);
                    var min = camera.ViewportToWorldPoint(Vector3.zero);
                    var max = camera.ViewportToWorldPoint(Vector3.one);
                    var view = Rect.MinMaxRect(min.x, min.y, max.x, header.yMin);
                    AssertBubbleFits(bubble, view);

                    if (i == 1)
                    {
                        var stripPosition = bubble.position;
                        plant.SetPosition(new Vector3(min.x + .15f, header.yMin - .15f));
                        yield return null;
                        Assert.AreEqual(stripPosition, bubble.position);
                        AssertBubbleFits(bubble, view);
                    }
                }
            }
        }

        private static void AssertBubbleFits(Transform bubble, Rect view)
        {
            foreach (var renderer in bubble.GetComponentsInChildren<SpriteRenderer>())
            {
                AssertContains(view, ToRect(renderer.bounds), renderer.name);
            }
        }

        [UnityTest]
        public IEnumerator ChapterListScrollsToShowTheEntireFinalCardAndOpensLevelTwelve()
        {
            DevSettings.Current.unlockAllLevels = false;
            yield return SceneManager.LoadSceneAsync(GameSession.ChapterScene);
            yield return WaitFor("ChapterViewport");
            Assert.That(GameObject.Find("ChapterCard5").GetComponent<Button>().interactable, Is.False);

            DevSettings.Current.unlockAllLevels = true;
            foreach (var size in Sizes.Take(2))
            {
                PortraitViewport.OutputSize = size;
                yield return SceneManager.LoadSceneAsync(GameSession.ChapterScene);
                yield return WaitFor("ChapterViewport");
                var scroll = GameObject.Find("ChapterViewport").GetComponent<ScrollRect>();
                var first = GameObject.Find("ChapterCard1");
                var last = GameObject.Find("ChapterCard5").GetComponent<RectTransform>();
                var input = EventSystem.current.GetComponent<InputSystemUIInputModule>();
                Assert.That(input.scrollWheel.action.bindings.Any(binding => binding.path == "<Mouse>/scroll"), Is.True);
                Assert.That(scroll.verticalNormalizedPosition, Is.EqualTo(1f).Within(.001f));

                var pointer = new PointerEventData(EventSystem.current)
                {
                    position = RectTransformUtility.WorldToScreenPoint(null, first.transform.position),
                    scrollDelta = Vector2.down * 10f,
                    button = PointerEventData.InputButton.Left
                };
                Assert.That(ExecuteEvents.ExecuteHierarchy(first, pointer, ExecuteEvents.scrollHandler), Is.EqualTo(scroll.gameObject));
                AssertLastCardFits(scroll, last);

                scroll.verticalNormalizedPosition = 1f;
                var dragTarget = ExecuteEvents.GetEventHandler<IDragHandler>(first);
                Assert.That(dragTarget, Is.EqualTo(scroll.gameObject));
                ExecuteEvents.Execute(dragTarget, pointer, ExecuteEvents.initializePotentialDrag);
                ExecuteEvents.Execute(dragTarget, pointer, ExecuteEvents.beginDragHandler);
                pointer.position += Vector2.up * (scroll.viewport.rect.height * scroll.viewport.lossyScale.y);
                ExecuteEvents.Execute(dragTarget, pointer, ExecuteEvents.dragHandler);
                ExecuteEvents.Execute(dragTarget, pointer, ExecuteEvents.endDragHandler);
                Assert.That(GameObject.Find("LevelMap"), Is.Null);
                AssertLastCardFits(scroll, last);

                ExecuteEvents.Execute(last.gameObject, pointer, ExecuteEvents.pointerClickHandler);
                yield return WaitFor("LevelMap");
                Assert.That(GameObject.Find("LevelPot13"), Is.Null);
                var lastPot = GameObject.Find("LevelPot12").GetComponent<Button>();
                Assert.That(lastPot.interactable, Is.True);
                Assert.That(lastPot.transform.Find("Lock"), Is.Null);
            }

            Click("LevelPot12");
            yield return WaitFor("CampaignGameplayCanvas");
            var game = Object.FindObjectOfType<GameplayController>();
            Assert.That(game.State.LevelId, Is.EqualTo("c5-l12"));
            Assert.That(game.Game.TryPlace(0, 0), Is.True);
            game.SaveAttempt();

            yield return SceneManager.LoadSceneAsync(GameSession.ChapterScene);
            yield return WaitFor("ChapterViewport");
            var activeScroll = GameObject.Find("ChapterViewport").GetComponent<ScrollRect>();
            var activeCard = GameObject.Find("ChapterCard5").GetComponent<RectTransform>();
            AssertLastCardFits(activeScroll, activeCard);
            activeScroll.OnScroll(new PointerEventData(EventSystem.current) { scrollDelta = Vector2.up * 10f });
            Assert.That(activeScroll.verticalNormalizedPosition, Is.EqualTo(1f).Within(.001f));
        }

        private static void AssertLastCardFits(ScrollRect scroll, RectTransform card)
        {
            Assert.That(scroll.verticalNormalizedPosition, Is.EqualTo(0f).Within(.001f));
            var corners = new Vector3[4];
            card.GetWorldCorners(corners);
            var min = scroll.viewport.InverseTransformPoint(corners[0]);
            var max = scroll.viewport.InverseTransformPoint(corners[2]);
            AssertContains(scroll.viewport.rect, Rect.MinMaxRect(min.x, min.y, max.x, max.y), card.name);
        }

        private static void Solve(GameplayController game, LevelDefinition level)
        {
            foreach (var answer in level.referenceSolution)
            {
                var plant = Array.FindIndex(level.plants, item => item.plantId == answer.plantId);
                var slot = Array.FindIndex(level.slots, item => item.slotId == answer.slotId);
                Assert.IsTrue(game.Game.TryPlace(plant, slot), $"{level.levelId}: {answer.plantId} -> {answer.slotId}");
            }

            Assert.That(game.State.Status, Is.EqualTo(GameState.Won), level.levelId);
        }

        private static void AssertBoard(GameplayController game, Vector2Int size)
        {
            var level = game.State.Definition;
            var context = $"{level.levelId}, {size.x}x{size.y}";
            var camera = game.WorldCamera;
            var background = GameObject.Find("TreeMatesGardenBackground").GetComponent<SpriteRenderer>();
            var tray = GameObject.Find("GardenFlowerTray").GetComponent<SpriteRenderer>();
            var floor = game.BoardArea;
            var viewSize = new Vector2(camera.aspect, 1f) * (2f * camera.orthographicSize);
            var view = new Rect((Vector2)camera.transform.position - viewSize * .5f, viewSize);
            AssertContains(ToRect(background.bounds), view, context);
            Assert.That(camera.rect, Is.EqualTo(new Rect(0, 0, 1, 1)), context);
            var safe = PortraitViewport.SafeArea;
            var origin = Vector2.Scale(camera.WorldToViewportPoint(Vector3.zero), size);
            Assert.That(Vector2.Distance(origin, safe.center), Is.LessThan(Tolerance), context);
            Assert.That(floor.center.x, Is.EqualTo(0f).Within(Tolerance), context);
            var expectedTop = Mathf.Lerp(background.bounds.max.y, background.bounds.min.y, game.Chapter.boardAreaTop);
            Assert.That(floor.yMax, Is.EqualTo(expectedTop - .24f).Within(Tolerance), context);
            Assert.LessOrEqual(floor.yMax, GameTuning.Current.maxFloorTop - .24f + Tolerance, context);
            var reserved = floor.yMin - tray.bounds.max.y;
            if (level.plants.Any(p => p.needs.Any(n => n.type != PlantNeedType.Position)))
            {
                var height = GameTuning.Current.wishStripHeight;
                Assert.That(reserved - .48f, Is.InRange(height * GameTuning.Current.minWishStripScale - Tolerance,
                    height + Tolerance), context);
            }
            else
            {
                Assert.That(reserved, Is.EqualTo(.24f).Within(Tolerance), context);
            }

            var pots = Object.FindObjectsOfType<SlotRuntime>();
            var plants = Object.FindObjectsOfType<PlantRuntime>();
            Assert.That(pots.Length, Is.EqualTo(level.slots.Length), context);
            Assert.That(plants.Length, Is.EqualTo(level.plants.Length), context);
            foreach (var plant in plants)
            {
                Assert.IsTrue(plant.CurrentSlot, context);
            }

            var fixtures = GameObject.Find("BoardFixtures");
            var pieces = pots.SelectMany(pot => pot.GetComponentsInChildren<SpriteRenderer>())
                .Concat(plants.SelectMany(plant => plant.GetComponentsInChildren<SpriteRenderer>()))
                .Concat(fixtures.GetComponentsInChildren<SpriteRenderer>())
                .Where(renderer => renderer.enabled && renderer.name != "HappyEffect").ToArray();
            var bounds = pieces[0].bounds;
            foreach (var piece in pieces)
            {
                AssertContains(floor, ToRect(piece.bounds), $"{context}, {piece.name}");
                bounds.Encapsulate(piece.bounds);
            }

            // The resting board is centered; the mesh bounds can shift slightly during plant sway.
            Assert.That(bounds.center.x, Is.EqualTo(floor.center.x).Within(.05f), context);
            Assert.That(bounds.center.y, Is.EqualTo(floor.center.y).Within(.05f), context);
            Assert.That(bounds.min.y, Is.GreaterThan(tray.bounds.max.y), context);

            var root = GameObject.Find("CampaignGameplayCanvas").transform.Find("SafeArea");
            var header = HudWorldRect(root, "TopBar", camera, size);
            Assert.That(bounds.max.y, Is.LessThan(header.yMin), context);
            foreach (var button in new[] { "RestartButton", "HintButton", "AddMovesButton" })
            {
                var control = HudWorldRect(root, button, camera, size);
                Assert.That(bounds.min.y, Is.GreaterThan(control.yMax), $"{context}, {button}");
                Assert.That(tray.bounds.min.y, Is.GreaterThan(control.yMax), $"{context}, {button} and tray");
            }

            AssertPitch(pots, level, context);
            foreach (var renderer in Object.FindObjectsOfType<SpriteRenderer>())
            {
                if (renderer.drawMode == SpriteDrawMode.Simple)
                {
                    var scale = renderer.transform.lossyScale;
                    Assert.That(Mathf.Abs(scale.x), Is.EqualTo(Mathf.Abs(scale.y)).Within(.001f), $"{context}, {renderer.name}");
                }
            }
            AssertImages(root.GetComponentInParent<Canvas>().gameObject);
        }

        private static void AssertPitch(SlotRuntime[] pots, LevelDefinition level, string context)
        {
            var cellSize = pots[0].GetComponent<BoxCollider2D>().bounds.size.x;
            Assert.That(cellSize, Is.GreaterThan(0).And.LessThanOrEqualTo(GameTuning.Current.maxCellSize + Tolerance), context);
            // GDD 8.3: tall boards may pack rows tighter, down to GameTuning.minRowPitch of the column pitch.
            var rowPitch = pots[0].GetComponent<BoxCollider2D>().bounds.size.y;
            Assert.That(rowPitch / cellSize, Is.InRange(GameTuning.Current.minRowPitch - .001f, 1f + .001f), context);
            var anchor = pots[0];
            var anchorCell = level.slots[anchor.Index].gridPosition;
            foreach (var pot in pots)
            {
                var touch = pot.GetComponent<BoxCollider2D>().bounds;
                Assert.That(touch.size.x, Is.EqualTo(cellSize).Within(Tolerance), context);
                Assert.That(touch.size.y, Is.EqualTo(rowPitch).Within(Tolerance), context);
                var delta = level.slots[pot.Index].gridPosition - anchorCell;
                var offset = pot.transform.position - anchor.transform.position;
                Assert.That(offset.x, Is.EqualTo(delta.x * cellSize).Within(Tolerance), context);
                Assert.That(offset.y, Is.EqualTo(-delta.y * rowPitch).Within(Tolerance), context);
            }
        }

        private static Rect HudWorldRect(Transform root, string name, Camera camera, Vector2Int size)
        {
            var rect = root.Find(name).GetComponent<RectTransform>();
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            var center = PortraitViewport.SafeArea.center;
            var scale = PortraitViewport.FitScale(PortraitViewport.SafeArea);
            var min = (Vector2)root.InverseTransformPoint(corners[0]) * scale + center;
            var max = (Vector2)root.InverseTransformPoint(corners[2]) * scale + center;
            var low = camera.ViewportToWorldPoint(new Vector3(min.x / size.x, min.y / size.y));
            var high = camera.ViewportToWorldPoint(new Vector3(max.x / size.x, max.y / size.y));
            return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
        }

        private static void AssertOverlay(string canvasName, string backgroundName)
        {
            Canvas.ForceUpdateCanvases();
            var canvas = GameObject.Find(canvasName);
            var root = canvas.GetComponent<RectTransform>();
            var image = root.Find(backgroundName).GetComponent<Image>();
            var corners = new Vector3[4];
            image.rectTransform.GetWorldCorners(corners);
            var min = root.InverseTransformPoint(corners[0]);
            var max = root.InverseTransformPoint(corners[2]);
            var size = (Vector2)PortraitViewport.Size;
            AssertContains(Rect.MinMaxRect(min.x, min.y, max.x, max.y), new Rect(-size * .5f, size), canvasName);
            Assert.That(image.rectTransform.rect.width / image.rectTransform.rect.height,
                Is.EqualTo(image.sprite.rect.width / image.sprite.rect.height).Within(.001f), backgroundName);
            AssertImages(canvas);
        }

        private static void AssertImages(GameObject canvas)
        {
            foreach (var image in canvas.GetComponentsInChildren<Image>())
            {
                var sprite = image.overrideSprite;
                if (!sprite || sprite.border.sqrMagnitude > 0f || image.preserveAspect)
                {
                    continue;
                }

                var rect = image.rectTransform.rect;
                var aspect = sprite.rect.width / sprite.rect.height;
                Assert.That(rect.width, Is.EqualTo(rect.height * aspect).Within(rect.height * aspect * .01f + .01f),
                    image.name);
            }
        }

        private static Rect ToRect(Bounds bounds) =>
            Rect.MinMaxRect(bounds.min.x, bounds.min.y, bounds.max.x, bounds.max.y);

        private static void AssertContains(Rect expected, Rect actual, string context)
        {
            Assert.That(actual.xMin, Is.GreaterThanOrEqualTo(expected.xMin - Tolerance), context);
            Assert.That(actual.yMin, Is.GreaterThanOrEqualTo(expected.yMin - Tolerance), context);
            Assert.That(actual.xMax, Is.LessThanOrEqualTo(expected.xMax + Tolerance), context);
            Assert.That(actual.yMax, Is.LessThanOrEqualTo(expected.yMax + Tolerance), context);
        }

        private static IEnumerator WaitFor(string name)
        {
            var deadline = Time.realtimeSinceStartup + 10f;
            while ((!GameObject.Find(name) || GameObject.Find("LeafTransition")) && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.IsTrue(GameObject.Find(name) && !GameObject.Find("LeafTransition"), name);
        }

        private static void Click(string name)
        {
            var button = GameObject.Find(name).GetComponent<Button>();
            Assert.IsTrue(button.interactable, name);
            button.onClick.Invoke();
        }
    }
}
