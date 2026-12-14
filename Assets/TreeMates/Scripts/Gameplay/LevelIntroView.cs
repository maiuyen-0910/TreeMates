using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TreeMates
{
    public sealed class LevelIntroView : MonoBehaviour
    {
        private GameplayController controller;
        private LevelRuntime level;
        private SlotRuntime[] pots;
        private PlantRuntime[] plants;
        private Canvas canvas;
        private Transform fixtures;
        private NpcView npc;
        private Transform weather;
        private RectTransform skipArea;
        private CampaignOnboarding onboarding;
        private bool ended;
        private bool environmentFinished;

        internal void Play(GameplayController owner, LevelRuntime runtime, PlantRuntime[] levelPlants,
            SlotRuntime[] slots, Transform boardFixtures)
        {
            controller = owner;
            level = runtime;
            pots = slots;
            plants = levelPlants;
            canvas = owner.IntroCanvas;
            fixtures = boardFixtures;
            onboarding = gameObject.AddComponent<CampaignOnboarding>();
            onboarding.Initialize(owner, canvas, runtime);
            if (!onboarding.HasDialogue())
            {
                CreateSkipButton();
            }
            StartCoroutine(PlaySequence());
        }

        private void Complete()
        {
            if (ended)
            {
                return;
            }

            Discard();
            controller.Game.FinishLevelIntro(level);
        }

        private void RevealEnvironment()
        {
            foreach (var pot in pots)
            {
                pot.GetComponent<SlotView>().RevealEnvironment();
            }

            if (level.Definition.IsNight)
            {
                ShowPoweredFixtures("PoweredLamp");
            }
            else if (level.Definition.environment == EnvironmentType.Spray)
            {
                ShowPoweredFixtures("PoweredSprinkler");
            }
        }

        private void FinishWeather()
        {
            if (environmentFinished)
            {
                return;
            }

            environmentFinished = true;
            RevealEnvironment();
            RemoveSkipButton();
            if (weather)
            {
                weather.gameObject.SetActive(false);
                Destroy(weather.gameObject);
            }

            if (npc)
            {
                npc.gameObject.SetActive(false);
                Destroy(npc.gameObject);
            }

            if (!onboarding.HasBoardLessons(plants))
            {
                Complete();
                return;
            }

            StartCoroutine(PlayBoardLessons());
        }

        private IEnumerator PlayBoardLessons()
        {
            yield return onboarding.PlayBoardLessons(plants, pots);
            var trial = onboarding.Trial;
            Complete();
            if (controller.State != level) yield break;
            if (trial == "hint") controller.Game.TutorialHint();
            if (trial == "extra_moves") controller.Game.AddMovesForTutorial();
        }

        internal void Discard()
        {
            ended = true;
            if (!environmentFinished) GameAudio.Instance?.StopIntro();
            StopAllCoroutines();
            RemoveSkipButton();
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        private void RemoveSkipButton()
        {
            if (skipArea)
            {
                skipArea.gameObject.SetActive(false);
                Destroy(skipArea.gameObject);
                skipArea = null;
            }
        }

        private IEnumerator PlaySequence()
        {
            // Let all intro-start observers see the locked board before animation begins.
            yield return null;
            if (onboarding.HasDialogue())
            {
                yield return onboarding.PlayDialogue();
                CreateSkipButton();
            }
            weather = new GameObject("IntroWeather").transform;
            weather.SetParent(transform, false);
            npc = new GameObject("IntroNpc").AddComponent<NpcView>();
            npc.transform.SetParent(transform, false);
            npc.transform.localScale = Vector3.one * Mathf.Clamp(controller.CellSize, 1.25f, 1.85f);
            var environment = level.Definition.environment;
            npc.Configure(environment == EnvironmentType.Spray || environment == EnvironmentType.Night);
            npc.HoldTool(level.Definition.environment);
            GameAudio.Instance?.StartAmbience(level.Definition);
            npc.transform.position = new Vector3(ViewPoint(0f, .5f).x - 1f, 4.45f);

            switch (environment)
            {
                case EnvironmentType.Rain:
                    yield return Rain();
                    break;
                case EnvironmentType.Spray:
                    yield return Spray();
                    break;
                case EnvironmentType.Night:
                    yield return Night();
                    break;
                default:
                    yield return Sun();
                    break;
            }

            FinishWeather();
        }

        private IEnumerator Sun()
        {
            var shade = WeatherTint(new Color(.35f, .27f, .15f, .23f), -80);
            yield return WalkTo(() => new Vector2(-2.7f, 4.45f), .58f);
            var sun = new GameObject("SunRays").transform;
            sun.SetParent(weather, false);
            sun.position = ViewPoint(.82f, .82f);
            var gold = new Color(1f, .83f, .42f, .65f);
            for (var i = 0; i < 7; i++)
            {
                var angle = i * Mathf.PI * 2f / 7f;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                PrototypeArt.Stroke(sun, gold, direction * .33f, direction * .86f, .13f, 13);
            }

            PrototypeArt.Part(sun, "SunDisc", "Circle", gold, Vector2.zero, new Vector2(.65f, .65f), 13);
            yield return Tween(.5f, t => SetAlpha(shade, .23f * (1f - t)));
            yield return Tween(.85f, t =>
            {
                sun.localRotation = Quaternion.Euler(0f, 0f, 30f * t);
                npc.RaiseArm(Mathf.Sin(t * Mathf.PI));
            });
        }

        private IEnumerator Rain()
        {
            var covered = level.Definition.rainCovered ?? Array.Empty<GridCellReference>();
            if (covered.Length == 0)
            {
                yield return WalkTo(() => new Vector2(-2.7f, 4.45f), .75f);
            }

            foreach (var cell in covered)
            {
                var potIndex = Array.FindIndex(level.Definition.slots, slot => slot.gridPosition == cell.gridPosition);
                if (potIndex < 0)
                {
                    continue;
                }

                var pot = pots[potIndex];
                yield return WalkTo(() => pot.transform.position + new Vector3(-.65f, .18f), .82f / covered.Length);
                yield return Tween(Mathf.Min(.18f, .6f / covered.Length), npc.RaiseArm);
                pot.GetComponent<SlotView>().ShowUmbrella();
                GameAudio.Instance?.PlayIntro(AudioEvents.S_umbrella);
                npc.RaiseArm(0f);
            }

            npc.HoldTool(EnvironmentType.Sun);
            var shade = WeatherTint(new Color(.24f, .28f, .39f, .42f), 30);
            var clouds = new SpriteRenderer[7];
            for (var i = 0; i < clouds.Length; i++)
            {
                clouds[i] = PrototypeArt.Part(weather, "RainCloud", "Circle", PrototypeArt.Hex("777D94"),
                    ViewPoint(i / 6f, .91f + .025f * Mathf.Sin(i)), new Vector2(3.5f, 1.35f), 31);
            }

            var tuning = GameTuning.Current;
            var drops = new SpriteRenderer[tuning.rainDropCount];
            for (var i = 0; i < drops.Length; i++)
            {
                var drop = PrototypeArt.Part(weather, "RainDrop", "Drop", new Color(.72f, .85f, 1f, .84f),
                    Vector2.zero, new Vector2(.075f, .31f), 32);
                drop.transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
                drops[i] = drop;
            }

            GameAudio.Instance?.StartRain();
            yield return Tween(tuning.rainSeconds, t =>
            {
                for (var i = 0; i < drops.Length; i++)
                {
                    var y = Mathf.Repeat(i * .618034f - t * 2.1f, 1f);
                    var x = Mathf.Repeat(i * .414214f + y * .12f, 1f);
                    drops[i].transform.position = ViewPoint(x, y);
                }
            });
            GameAudio.Instance?.StopRain();
            GameAudio.Instance?.PlayIntro(AudioEvents.S_rain_stop);
            foreach (var drop in drops)
            {
                drop.enabled = false;
            }

            yield return Tween(tuning.rainClearSeconds, t =>
            {
                SetAlpha(shade, .42f * (1f - t));
                foreach (var cloud in clouds)
                {
                    SetAlpha(cloud, 1f - t);
                }

                // Umbrellas only cover pots while it rains (GDD 3).
                foreach (var pot in pots)
                {
                    pot.GetComponent<SlotView>().FadeUmbrellas(t);
                }
            });

            var wetPots = new List<SlotView>();
            foreach (var pot in pots)
            {
                var view = pot.GetComponent<SlotView>();
                if (view.HasWetSoil)
                {
                    wetPots.Add(view);
                }
            }

            if (wetPots.Count > 0)
            {
                GameAudio.Instance?.PlayIntro(AudioEvents.S_soil_wet);
            }
            yield return Tween(.8f, t =>
            {
                for (var i = 0; i < wetPots.Count; i++)
                {
                    var delay = .3f * i / Mathf.Max(1, wetPots.Count - 1);
                    wetPots[i].SpreadWetSoil(Mathf.Clamp01((t * .8f - delay) / .5f));
                }
            });
        }

        private IEnumerator Spray()
        {
            var sources = level.Definition.sprayCells ?? Array.Empty<GridCellReference>();
            yield return WalkTo(() => FirstFixturePosition(sources) + new Vector2(-.7f, .3f), .85f);
            yield return Tween(.25f, npc.RaiseArm);
            ShowPoweredFixtures("PoweredSprinkler");
            GameAudio.Instance?.PlayIntro(AudioEvents.S_spray);
            var jets = new List<(SpriteRenderer Drop, Vector2Int Start, Vector2Int End, float Delay)>();
            foreach (var source in sources)
            {
                for (var dy = -1; dy <= 1; dy++)
                {
                    for (var dx = -1; dx <= 1; dx++)
                    {
                        var cell = source.gridPosition + new Vector2Int(dx, dy);
                        if ((dx == 0 && dy == 0) || cell.x < 0 || cell.y < 0 ||
                            cell.x >= level.Definition.boardWidth || cell.y >= level.Definition.boardHeight)
                        {
                            continue;
                        }

                        for (var i = 0; i < 4; i++)
                        {
                            var drop = PrototypeArt.Part(weather, "SprayArcDrop", "Drop", PrototypeArt.Hex("9CDCF2"),
                                Vector2.zero, new Vector2(.10f, .16f), 15);
                            drop.enabled = false;
                            jets.Add((drop, source.gridPosition, cell, i * .14f));
                        }
                    }
                }
            }

            yield return Tween(1f, t =>
            {
                foreach (var jet in jets)
                {
                    var progress = (t - jet.Delay) / .58f;
                    jet.Drop.enabled = progress >= 0f && progress <= 1f;
                    if (jet.Drop.enabled)
                    {
                        var arc = Mathf.Sin(progress * Mathf.PI) * controller.CellSize * .52f;
                        var start = (Vector2)controller.GridPosition(jet.Start) + Vector2.up * .2f;
                        var end = (Vector2)controller.GridPosition(jet.End) + Vector2.up * .14f;
                        jet.Drop.transform.position = Vector2.Lerp(start, end, progress) + Vector2.up * arc;
                    }
                }
            });
            GameAudio.Instance?.PlayIntro(AudioEvents.S_soil_wet);
        }

        private IEnumerator Night()
        {
            var lamps = level.Definition.lampCells ?? Array.Empty<GridCellReference>();
            var toggle = new GameObject("LampSwitch").transform;
            toggle.SetParent(weather, false);
            PositionSwitch();
            PrototypeArt.Part(toggle, "SwitchPlate", "Rounded", PrototypeArt.Hex("D2B48C"),
                Vector2.zero, new Vector2(.25f, .34f), 19);
            var lever = PrototypeArt.Part(toggle, "SwitchLever", "Rounded", PrototypeArt.Hex("76788A"),
                Vector2.down * .06f, new Vector2(.105f, .15f), 20);
            yield return WalkTo(() =>
            {
                PositionSwitch();
                return FirstFixturePosition(lamps) + new Vector2(-.72f, .02f);
            }, .85f);
            yield return Tween(.6f, t =>
            {
                PositionSwitch();
                npc.RaiseArm(Mathf.Floor(t * 3f) / 3f);
            });
            lever.color = PrototypeArt.Hex("FFE9A8");
            lever.transform.localPosition = Vector2.up * .06f;
            GameAudio.Instance?.PlayIntro(AudioEvents.S_lamp_on);
            ShowPoweredFixtures("PoweredLamp");
            yield return Tween(.7f, t =>
            {
                PositionSwitch();
                foreach (var pot in pots)
                {
                    pot.GetComponent<SlotView>().BrightenSoil(t);
                }
            });

            void PositionSwitch()
            {
                toggle.position = FirstFixturePosition(lamps) + new Vector2(-.38f, .74f);
            }
        }

        private Vector2 FirstFixturePosition(GridCellReference[] cells) =>
            cells.Length > 0 ? (Vector2)controller.GridPosition(cells[0].gridPosition) : new Vector2(-2f, 4.2f);

        private void ShowPoweredFixtures(string visual)
        {
            foreach (Transform fixture in fixtures)
            {
                var powered = fixture.Find(visual);
                if (powered)
                {
                    var unpowered = fixture.Find("UnpoweredLamp");
                    if (unpowered)
                    {
                        unpowered.gameObject.SetActive(false);
                    }
                    powered.gameObject.SetActive(true);
                }
            }
        }

        private IEnumerator WalkTo(Func<Vector2> target, float duration)
        {
            var start = npc.transform.position;
            yield return Tween(duration, t =>
            {
                npc.transform.position = Vector3.Lerp(start, target(), t);
                npc.Walk(t);
            });
        }

        private SpriteRenderer WeatherTint(Color color, int order)
        {
            var from = ViewPoint(0f, 0f);
            var to = ViewPoint(1f, 1f);
            return PrototypeArt.Part(weather, "WeatherTint", "Square", color,
                (from + to) * .5f, to - from, order);
        }

        private Vector2 ViewPoint(float x, float y)
        {
            var camera = controller.WorldCamera;
            if (!camera)
            {
                return new Vector2(Mathf.Lerp(-5.4f, 5.4f, x), Mathf.Lerp(-7.2f, 7.2f, y));
            }

            return camera.ViewportToWorldPoint(new Vector3(x, y, -camera.transform.position.z));
        }

        private static IEnumerator Tween(float duration, Action<float> update)
        {
            for (var elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                update(elapsed / duration);
                yield return null;
            }

            update(1f);
        }

        private static void SetAlpha(SpriteRenderer sprite, float alpha)
        {
            var color = sprite.color;
            color.a = alpha;
            sprite.color = color;
        }

        internal static RectTransform CreateOverlayLayer(Canvas parent, string name)
        {
            var layer = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            var rect = (RectTransform)layer.transform;
            rect.SetParent(parent.transform, false);
            // Keep intro controls above the HUD and the world-space board raycaster.
            var overlayCanvas = layer.GetComponent<Canvas>();
            overlayCanvas.overrideSorting = true;
            overlayCanvas.sortingLayerID = parent.sortingLayerID;
            overlayCanvas.sortingOrder = parent.sortingOrder + 1;
            return rect;
        }

        private void CreateSkipButton()
        {
            if (!canvas)
            {
                return;
            }

            if (controller.UsesCampaignUI)
            {
                skipArea = CreateOverlayLayer(canvas, "IntroSafeArea");
                UpdateSafeArea();
                UiSkin.Button(skipArea, "SkipIntroButton", Strings.Get("skipIntro"), new Vector2(356, 660),
                    new Vector2(244, 120), UiSkin.Cream, SkipWeather, 42);
                return;
            }

            skipArea = CreateOverlayLayer(canvas, "IntroSafeArea");
            UpdateSafeArea();

            var control = new GameObject("SkipIntroButton", typeof(RectTransform), typeof(Image), typeof(Button));
            control.transform.SetParent(skipArea, false);
            var rect = (RectTransform)control.transform;
            rect.anchorMin = Vector2.right;
            rect.anchorMax = Vector2.right;
            rect.pivot = Vector2.right;
            rect.anchoredPosition = new Vector2(-28f, 28f);
            rect.sizeDelta = new Vector2(212f, 120f);
            var image = control.GetComponent<Image>();
            UiSkin.StyleFrame(image, "Button/Secondary", UiSkin.Cream, 48);
            var button = control.GetComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() =>
            {
                GameAudio.Instance?.Play(AudioEvents.U_back);
                SkipWeather();
            });

            var label = new GameObject("Label", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            label.transform.SetParent(control.transform, false);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = Vector2.zero;
            var sample = GameplayLayout.Element(canvas.transform, "LevelName");
            if (sample && sample.TryGetComponent<TMP_Text>(out var title))
            {
                label.font = title.font;
            }

            label.color = PrototypeArt.Hex("5A3E2B");
            label.fontSize = 40f;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            label.text = Strings.Get("skipIntro");
        }

        private void SkipWeather()
        {
            StopAllCoroutines();
            GameAudio.Instance?.StopIntro();
            FinishWeather();
        }

        private void LateUpdate() => UpdateSafeArea();

        private void UpdateSafeArea()
        {
            if (!skipArea || Screen.width == 0 || Screen.height == 0)
            {
                return;
            }

            if (controller.UsesCampaignUI)
            {
                var root = canvas.GetComponent<CampaignCanvas>().Root;
                skipArea.anchoredPosition = root.anchoredPosition;
                skipArea.sizeDelta = root.sizeDelta;
                skipArea.localScale = root.localScale;
                return;
            }

            var area = Screen.safeArea;
            var size = new Vector2(Screen.width, Screen.height);
            skipArea.anchorMin = area.min / size;
            skipArea.anchorMax = area.max / size;
            skipArea.offsetMin = Vector2.zero;
            skipArea.offsetMax = Vector2.zero;
        }
    }
}
