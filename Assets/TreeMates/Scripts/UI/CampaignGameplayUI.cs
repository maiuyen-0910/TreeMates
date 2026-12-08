using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TreeMates
{
    internal sealed class CampaignGameplayUI : MonoBehaviour
    {
        internal const float HeaderBottomWorld = 8.28f;
        private GameplayController controller;
        private RectTransform root;
        private UiPopup dialog;
        private UiPopup notice;
        private Coroutine victory;
        private TMP_Text title;
        private TMP_Text moves;
        private Image movesPill;
        private bool lowMoves;
        private TMP_Text seeds;
        private TMP_Text hintBadge;
        private TMP_Text movesBadge;
        private Button bonus;
        private Button hint;
        private Button pause;
        private Button help;
        private Button reset;
        // GDD S22/S23: a first-win gift is already saved, but the top bar shows it only as it flies in.
        private int pendingSeeds;
        private int pendingHints;
        private int pendingMoves;
        private Coroutine giftFlight;
        private GameObject giftLayer;
        // GDD S08: the level's own seeds fly from the victory popup into the bar, shown only as they land.
        private int pendingLevelSeeds;
        private Coroutine seedFlight;
        private GameObject seedLayer;
        // GDD 2.7: "+3" flies from the button up into the moves pill; the pill counts it on arrival.
        private int pendingAddedMoves;
        private Coroutine movesFlight;
        private GameObject movesLayer;
        private Vector3? movesFrom;
        internal Canvas Canvas { get; private set; }
        private static bool AdsEnabled => PlayerProgress.AdsEnabled;

        internal void Bind(GameplayController owner, Canvas legacy)
        {
            controller = owner;
            legacy.gameObject.SetActive(false);
            var layout = CampaignCanvas.Create("CampaignGameplayCanvas", 10);
            Canvas = layout.GetComponent<Canvas>();
            root = layout.Root;
            var header = UiSkin.Rect(root, "TopBar", new Vector2(0, HeaderBottomWorld * 100f + 50f), new Vector2(1056, 100));
            pause = StartScreenUI.IconButton(header, "HomeButton", "Pause", new Vector2(-478, 0), Pause, 100);
            var titlePill = UiSkin.Frame(header, "LevelTitlePill", "Control/LevelTitle",
                Vector2.zero, new Vector2(390, 90), UiSkin.Cream, 50);
            title = UiSkin.Label(titlePill.transform, "LevelName", "", Vector2.zero, new Vector2(370, 92), 49);
            movesPill = UiSkin.Frame(header, "MovesPill", "Control/Moves", Vector2.zero,
                new Vector2(230, 90), UiSkin.Cream, 50);
            moves = UiSkin.Label(movesPill.transform, "MovesSummary", "", Vector2.zero, new Vector2(210, 92), 45);
            var seedSize = GameTuning.Current.gameplaySeedCounterSize;
            seeds = StartScreenUI.SeedCounter(header, Vector2.zero, owner.Game.Progress.seeds, OpenShop,
                width: Mathf.RoundToInt(seedSize.x), height: Mathf.RoundToInt(seedSize.y));
            help = UiSkin.Button(header, "HelpButton", Strings.Get("helpIcon"), new Vector2(478, 0),
                Vector2.one * 100, UiSkin.Cream, OpenHelp);

            reset = UiSkin.Circle(root, "RestartButton", "resetBoard", "Restart", new Vector2(-288, -754),
                UiSkin.Cream, owner.Restart, 240);
            hint = UiSkin.Circle(root, "HintButton", "hint", "Hint", new Vector2(0, -754), UiSkin.Cream,
                () => UseHelp(true), 240);
            bonus = UiSkin.Circle(root, "AddMovesButton", "addMoves", "Moves", new Vector2(288, -754),
                UiSkin.Orange, () => UseHelp(false), 240);
            hintBadge = UiSkin.Badge(hint.transform);
            movesBadge = UiSkin.Badge(bonus.transform);
            UpdateInventory(owner.Game.Progress.hints, owner.Game.Progress.extraMoves);

            var events = owner.Game.Events;
            events.LevelLoaded += OnLevel;
            events.LevelRestarted += OnLevel;
            events.MoveCountChanged += OnMoves;
            events.GameStateChanged += OnState;
            events.LevelIntroFinished += OnIntroFinished;
            events.LevelFailed += Defeat;
            events.LevelCompleted += OnVictory;
            events.InventoryChanged += UpdateInventory;
            events.SeedsChanged += UpdateSeeds;
            events.MovesAdded += OnMovesAdded;
        }

        private void OnDestroy()
        {
            if (controller == null)
            {
                return;
            }
            var events = controller.Game.Events;
            events.LevelLoaded -= OnLevel;
            events.LevelRestarted -= OnLevel;
            events.MoveCountChanged -= OnMoves;
            events.GameStateChanged -= OnState;
            events.LevelIntroFinished -= OnIntroFinished;
            events.LevelFailed -= Defeat;
            events.LevelCompleted -= OnVictory;
            events.InventoryChanged -= UpdateInventory;
            events.SeedsChanged -= UpdateSeeds;
            events.MovesAdded -= OnMovesAdded;
            if (Canvas)
            {
                Destroy(Canvas.gameObject);
            }
        }

        private void OnLevel(LevelRuntime level)
        {
            if (victory != null)
            {
                StopCoroutine(victory);
                victory = null;
            }
            if (dialog)
            {
                dialog.Close();
                dialog = null;
            }
            if (notice)
            {
                notice.Close();
                notice = null;
            }
            StopGiftFlight();
            SettleSeedFlight();
            StopMovesFlight();
            title.text = StartScreenUI.LevelTitle(level.Definition);
            Refresh();
        }

        private void OnMoves(MoveCountEvent value) => Refresh();
        private void OnIntroFinished(LevelRuntime level) => Refresh();

        private void OnState(GameStateEvent value)
        {
            if (value.Previous == GameState.Lost && value.Current == GameState.Playing && dialog)
            {
                dialog.Close();
                dialog = null;
            }
            Refresh();
        }

        private void Refresh()
        {
            var level = controller.State;
            if (level == null)
            {
                return;
            }
            var playing = level.Status == GameState.Playing && !controller.Game.IsIntroPlaying;
            pause.interactable = help.interactable = hint.interactable = reset.interactable = playing;
            bonus.interactable = playing && !level.Moves.BonusUsed;
            // Moves bought with +3 are shown once the flying "+3" reaches the pill.
            var shown = Mathf.Max(0, level.Moves.Remaining - pendingAddedMoves);
            moves.text = Strings.Format("remainingShort", shown);
            LayoutHeader();
            var isLow = shown <= 2;
            if (isLow != lowMoves)
            {
                lowMoves = isLow;
                UiSkin.StyleFrame(movesPill, lowMoves ? "Control/MovesLow" : "Control/Moves",
                    lowMoves ? UiSkin.Orange : UiSkin.Cream, 50);
            }
        }

        private void LayoutHeader()
        {
            const float gap = 8f;
            const float titleFont = 49f;
            const float movesFont = 45f;
            var pauseRect = (RectTransform)pause.transform;
            var helpRect = (RectTransform)help.transform;
            var seedRect = (RectTransform)seeds.transform.parent;
            var left = pauseRect.anchoredPosition.x + pauseRect.rect.width * .5f + gap;
            var right = helpRect.anchoredPosition.x - helpRect.rect.width * .5f - gap;
            var padding = UiSkin.PillPadding(((RectTransform)title.transform.parent).rect.height);
            var availableTextWidth = right - left - seedRect.rect.width - 2f * (gap + padding);
            var titleWidth = UiSkin.PreferredLabelWidth(title, titleFont);
            var movesWidth = UiSkin.PreferredLabelWidth(moves, movesFont);
            var scale = Mathf.Min(1f, availableTextWidth / (titleWidth + movesWidth));
            var titlePillWidth = titleWidth * scale + padding;
            var movesPillWidth = movesWidth * scale + padding;
            left += Mathf.Max(0f, (availableTextWidth - titleWidth - movesWidth) * .5f);
            // Shrink the fonts by the same factor as the slots; auto-size alone ignores accent overhang.
            PlaceHeaderPill(title, titleFont * scale, titlePillWidth, left);
            left += titlePillWidth + gap;
            PlaceHeaderPill(moves, movesFont * scale, movesPillWidth, left);
            left += movesPillWidth + gap;
            seedRect.anchoredPosition = Vector2.right * (left + seedRect.rect.width * .5f);
        }

        private static void PlaceHeaderPill(TMP_Text label, float font, float width, float left)
        {
            var pill = (RectTransform)label.transform.parent;
            pill.sizeDelta = new Vector2(width, pill.sizeDelta.y);
            pill.anchoredPosition = Vector2.right * (left + width * .5f);
            UiSkin.FitFrameEnds(pill.GetComponent<Image>());
            UiSkin.FitLabel(label, font, Vector2.zero, new Vector2(width, pill.rect.height - 14f),
                UiSkin.LabelFrame.Pill);
        }

        private void UpdateSeeds(int value) =>
            seeds.text = Mathf.Max(0, value - pendingSeeds - pendingLevelSeeds).ToString();

        private RectTransform SeedCounter => (RectTransform)seeds.transform.parent;

        private Transform SeedIcon => SeedCounter.Find("Seed") ?? SeedCounter;

        // Finish this level's seed flight at once (the player moved on) and put the counter back under popups.
        private void SettleSeedFlight()
        {
            if (seedFlight != null)
            {
                StopCoroutine(seedFlight);
                seedFlight = null;
            }
            UiFlight.Remove(seedLayer);
            seedLayer = null;
            pendingLevelSeeds = 0;
            SeedCounter.localScale = Vector3.one;
            UiFlight.Lift(SeedCounter, false);
            ShowEconomy();
        }

        private void StopMovesFlight()
        {
            if (movesFlight != null)
            {
                StopCoroutine(movesFlight);
                movesFlight = null;
            }
            UiFlight.Remove(movesLayer);
            movesLayer = null;
            movesFrom = null;
            if (pendingAddedMoves != 0)
            {
                pendingAddedMoves = 0;
                Refresh();
            }
            movesPill.rectTransform.localScale = Vector3.one;
        }

        private void OnMovesAdded(MovesAddedEvent value)
        {
            var from = movesFrom ?? bonus.transform.position;
            StopMovesFlight();
            pendingAddedMoves = value.Amount;
            var flight = UiFlight.Single("Moves", from, movesPill.transform, movesPill.rectTransform, 0f, 1f, () =>
            {
                pendingAddedMoves = 0;
                Refresh();
            }, Strings.Format("plusNumber", value.Amount));
            movesFlight = StartCoroutine(UiFlight.Play(root, new System.Collections.Generic.List<UiFlight.Item> { flight },
                false, layer => movesLayer = layer, () =>
                {
                    movesFlight = null;
                    movesLayer = null;
                }));
        }

        private void UpdateInventory(int hints, int extraMoves)
        {
            GardenHUD.ShowBadge(hintBadge, Mathf.Max(0, hints - pendingHints));
            GardenHUD.ShowBadge(movesBadge, Mathf.Max(0, extraMoves - pendingMoves));
        }

        private void ShowEconomy()
        {
            var progress = controller.Game.Progress;
            UpdateSeeds(progress.seeds);
            UpdateInventory(progress.hints, progress.extraMoves);
        }

        private void StopGiftFlight()
        {
            if (giftFlight != null)
            {
                StopCoroutine(giftFlight);
                giftFlight = null;
            }
            if (giftLayer)
            {
                Destroy(giftLayer);
                giftLayer = null;
            }
            foreach (var target in GiftTargets())
            {
                target.localScale = Vector3.one;
            }
            pendingSeeds = pendingHints = pendingMoves = 0;
            ShowEconomy();
        }

        private RectTransform[] GiftTargets() => new[]
        {
            (RectTransform)seeds.transform.parent, (RectTransform)hintBadge.transform.parent,
            (RectTransform)movesBadge.transform.parent
        };

        private void Pause()
        {
            if (controller.State?.Status != GameState.Playing || controller.Game.IsIntroPlaying)
            {
                return;
            }
            controller.Game.SetPaused(true);
            dialog = UiPopup.Open(root, "PausePopup", Strings.Get("paused"), PrototypeArt.Hex("F3D2A5"), 1010,
                () => controller.Game.SetPaused(false), true);
            ActionButton(dialog, "ContinueButton", "continue", 272, UiSkin.Green, () =>
            {
                dialog.Close();
                controller.Game.SetPaused(false);
            }, "Play");
            ActionButton(dialog, "ReplayButton", "tryAgain", 101, UiSkin.Cream, Replay, "Restart");
            ActionButton(dialog, "PauseSettingsButton", "settings", -63, UiSkin.Cream,
                () => StartScreenUI.Settings(root, controller.Abandon), "Gear");
            ActionButton(dialog, "PauseMapButton", "backToMap", -227, UiSkin.Cream, Map, "Map");
        }

        private void OpenShop()
        {
            if (!PauseForMetaPage())
            {
                return;
            }

            notice = CampaignMetaUI.Shop(root, () =>
            {
                var progress = controller.Game.Progress;
                UpdateSeeds(progress.seeds);
                UpdateInventory(progress.hints, progress.extraMoves);
            }, ResumeAfterMetaPage);
        }

        private void OpenHelp()
        {
            if (PauseForMetaPage())
            {
                notice = CampaignMetaUI.Help(root, ResumeAfterMetaPage);
            }
        }

        private bool PauseForMetaPage()
        {
            if (controller.State?.Status != GameState.Playing || controller.Game.IsIntroPlaying)
            {
                return false;
            }

            controller.Game.SetPaused(true);
            return true;
        }

        private void ResumeAfterMetaPage()
        {
            if (controller.State?.Status == GameState.Paused)
            {
                controller.Game.SetPaused(false);
            }
        }

        private void UseHelp(bool isHint, Transform source = null)
        {
            if (!isHint)
            {
                movesFrom = (source ? source : bonus.transform).position;
            }
            var result = isHint ? controller.Game.UseHint() : controller.Game.UseExtraMoves();
            if (!isHint && result != HelpResult.Applied)
            {
                movesFrom = null;
            }
            if (result != HelpResult.NotEnoughSeeds)
            {
                return;
            }
            if (controller.State.Status == GameState.Playing)
            {
                controller.Game.SetPaused(true);
            }
            notice = CampaignMetaUI.MissingSeeds(root, isHint, ResumeAfterMetaPage);
        }

        private void Defeat(LevelRuntime level)
        {
            dialog = UiPopup.Open(root, "DefeatPopup", Strings.Get("loser"), PrototypeArt.Hex("B6C8DA"), 890);
            UiSkin.PottedPlant(dialog.Body, "SadPlant", "Sad", new Vector2(0, 155), 375);
            var fromBag = controller.Game.Progress.extraMoves > 0;
            var label = fromBag ? Strings.Get("addMoves") : Strings.Format("buyMoreMoves", PlayerProgress.ExtraMovesPrice);
            Button buy = null;
            buy = UiSkin.Button(dialog.Body, "ResultAddMovesButton", label, new Vector2(0, -141),
                new Vector2(640, 150), UiSkin.Green, () => UseHelp(false, buy ? buy.transform : null),
                trailingSpace: fromBag ? 0f : 108f);
            if (!fromBag)
            {
                UiSkin.Icon(buy.transform, "Seed", "Seed", new Vector2(246, 0), 54);
            }
            var badge = UiSkin.Badge(buy.transform);
            ((RectTransform)badge.transform.parent).anchoredPosition = new Vector2(280, 56);
            GardenHUD.ShowBadge(badge, controller.Game.Progress.extraMoves);
            buy.interactable = !level.Moves.BonusUsed;
            if (AdsEnabled)
            {
                ActionButton(dialog, "AdButton", "watchAd", -250, UiSkin.Cream, () => StartScreenUI.ComingSoon(root));
            }
            ResultButtons(dialog, Replay, Map);
        }

        private void OnVictory(LevelRuntime level)
        {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            if (controller.Game.Progress.settings.vibration)
            {
                Handheld.Vibrate();
            }
#endif
            // Hold the first-win gift back in the top bar until "Nhận" sends it flying in.
            var gift = FirstWinGift(level);
            pendingSeeds = gift;
            pendingHints = pendingMoves = gift > 0 && level.Definition.kind == LevelKind.Challenge ? 1 : 0;
            // GDD S08: the level's seeds wait in the victory popup and fly up to the bar after the stars.
            pendingLevelSeeds = Mathf.Max(0, level.SeedsAwarded - gift);
            ShowEconomy();
            victory = StartCoroutine(ShowVictory(level));
        }

        private IEnumerator ShowVictory(LevelRuntime level)
        {
            yield return null;
            while (controller.IsHintAnimating)
            {
                yield return null;
            }

            controller.CelebrateVictory();
            for (var time = 0f; time < 1.2f; time += Time.unscaledDeltaTime)
            {
                controller.SetVictoryBounce(Mathf.Abs(Mathf.Sin(time / 1.2f * Mathf.PI * 2f)) *
                    (1f - time / 1.2f) * .56f);
                yield return null;
            }
            controller.SetVictoryBounce(0);
            victory = null;

            var result = UiPopup.Open(root, "VictoryPopup", Strings.Get("winner"), UiSkin.Gold, 1110);
            dialog = result;
            for (var i = 0; i < 3; i++)
            {
                var at = new Vector2((i - 1) * 151, i == 1 ? 364 : 319);
                var star = UiSkin.Star(result.Body, "AwardedStar" + (i + 1), at, 142, i < level.Stars);
                StartCoroutine(DropStar(star, at, i * .4f, i < level.Stars ? AudioEvents.Stars[i] : null));
            }
            UiSkin.PottedPlant(result.Body, "HappyPlant", "Happy", new Vector2(0, 85), 330);
            var gift = FirstWinGift(level);
            var seedPill = UiSkin.Frame(result.Body, "RewardCounter", "Control/Seeds", new Vector2(0, -124),
                new Vector2(245, 91), PrototypeArt.Hex("E5EDBB"), 45);
            UiSkin.CounterContent(seedPill, "Seed", "SeedsAwarded", Strings.Format("plusNumber", level.SeedsAwarded - gift),
                false, 54);
            // Lift the bar's seed counter above the popup dimmer so the player sees the seeds land.
            UiFlight.Lift(SeedCounter, true);
            if (pendingLevelSeeds > 0)
            {
                var source = seedPill.transform.Find("Seed");
                var flights = UiFlight.Seeds(source.position, pendingLevelSeeds, SeedIcon, SeedCounter,
                    GameTuning.Current.levelSeedDelay, share =>
                    {
                        pendingLevelSeeds -= share;
                        ShowEconomy();
                    }, source);
                seedFlight = StartCoroutine(UiFlight.Play(root, flights, false, layer => seedLayer = layer, () =>
                {
                    seedFlight = null;
                    seedLayer = null;
                }));
            }

            void Next()
            {
                if (level.Definition.kind == LevelKind.Challenge)
                {
                    var destination = Mathf.Min(level.Definition.chapterIndex + 1, controller.Catalog.chapters.Length);
                    ChapterSelectUI.OpenMap(destination);
                }
                else if (!controller.LoadNextLevel(level.LevelId))
                {
                    Map();
                }
            }
            ActionButton(result, "NextLevelButton", "next", -280, UiSkin.Green,
                () => VictoryAction(level, gift, Next), "Play");
            ResultButtons(result, () => VictoryAction(level, gift, Replay), () => VictoryAction(level, gift, Map), -443);
        }

        private static IEnumerator DropStar(Image star, Vector2 at, float delay, string sound)
        {
            star.enabled = false;
            yield return new WaitForSecondsRealtime(delay);
            if (!star || !star.gameObject.activeInHierarchy)
            {
                yield break;
            }
            star.enabled = true;
            if (sound != null)
            {
                GameAudio.Instance?.Play(sound);
            }
            for (var elapsed = 0f; elapsed < .4f && star; elapsed += Time.unscaledDeltaTime)
            {
                star.rectTransform.anchoredPosition = at + Vector2.up * Mathf.Lerp(140, 0, Mathf.SmoothStep(0, 1, elapsed / .4f));
                yield return null;
            }
            if (star)
            {
                star.rectTransform.anchoredPosition = at;
            }
        }

        private static int FirstWinGift(LevelRuntime level)
        {
            if (level.Definition.kind == LevelKind.Challenge && level.SeedsAwarded >= 100)
            {
                return 100;
            }
            return level.Definition.kind == LevelKind.Bonus && level.SeedsAwarded >= 50 ? 50 : 0;
        }

        private void VictoryAction(LevelRuntime level, int gift, Action next)
        {
            SettleSeedFlight();
            if (gift == 0)
            {
                next();
                return;
            }
            dialog.Close();
            var challenge = level.Definition.kind == LevelKind.Challenge;
            dialog = UiPopup.Open(root, challenge ? "ChallengeRewardPopup" : "BonusRewardPopup",
                Strings.Get(challenge ? "challengeComplete" : "bonusReward"), challenge ? UiSkin.Orange : UiSkin.Gold, 970);
            if (challenge)
            {
                UiSkin.Icon(dialog.Body, "Crown", "Crown", new Vector2(0, 586), 146);
            }
            UiSkin.Label(dialog.Body, "RewardMessage", Strings.Get("youReceived"), new Vector2(0, 310),
                new Vector2(710, 76), 52);
            GiftTile(dialog.Body, "Seed", "seedName", Strings.Format("plusNumber", gift), challenge ? -270 : 0, challenge);
            if (challenge)
            {
                GiftTile(dialog.Body, "Hint", "hint", Strings.Get("oneItem"), 0, true);
                GiftTile(dialog.Body, "Moves", "addMoves", Strings.Get("oneItem"), 270, true);
            }
            ActionButton(dialog, "ClaimButton", "claim", -332, UiSkin.Green, () =>
            {
                var nextChapter = level.Definition.chapterIndex;
                var gifts = dialog.Body;
                Vector3 From(string tile) => gifts.Find(tile + "/GiftIcon").position;
                var seedFrom = From("SeedGift");
                Vector3? hintFrom = challenge ? From("HintGift") : (Vector3?)null;
                Vector3? movesFrom = challenge ? From("MovesGift") : (Vector3?)null;
                dialog.Close();
                dialog = null;
                giftFlight = StartCoroutine(FlyGifts(seedFrom, hintFrom, movesFrom, () =>
                {
                    if (!challenge || nextChapter >= controller.Catalog.chapters.Length)
                    {
                        next();
                    }
                    else if (DevSettings.UnlockAllLevels)
                    {
                        ShowAppearanceReward(nextChapter, next);
                    }
                    else
                    {
                        ChapterUnlocked(controller.Catalog.chapters[nextChapter], nextChapter);
                    }
                }));
            });
        }

        /// <summary>
        /// GDD S22/S23 "Nhận": the gifts burst out of their tiles and fly in an arc into the top-bar seed
        /// counter and the Hint / +3 moves buttons; each arrival adds its share and bumps the counter.
        /// </summary>
        private IEnumerator FlyGifts(Vector3 seedFrom, Vector3? hintFrom, Vector3? movesFrom, Action done)
        {
            var tuning = GameTuning.Current;
            var flights = UiFlight.Seeds(seedFrom, pendingSeeds, SeedIcon, SeedCounter, 0f, share =>
            {
                pendingSeeds -= share;
                ShowEconomy();
            });
            var itemDelay = flights.Count * tuning.rewardStagger * .5f;
            if (hintFrom.HasValue && pendingHints > 0)
            {
                flights.Add(UiFlight.Single("Hint", hintFrom.Value, hint.transform.Find("Icon"),
                    (RectTransform)hintBadge.transform.parent, itemDelay, 1f, () =>
                    {
                        pendingHints = 0;
                        ShowEconomy();
                    }));
            }
            if (movesFrom.HasValue && pendingMoves > 0)
            {
                flights.Add(UiFlight.Single("Moves", movesFrom.Value, bonus.transform.Find("Icon"),
                    (RectTransform)movesBadge.transform.parent, itemDelay + tuning.rewardStagger, -1f, () =>
                    {
                        pendingMoves = 0;
                        ShowEconomy();
                    }));
            }

            // Nothing else can be pressed until the gifts have landed. Returned (not nested) so stopping
            // giftFlight stops the flight itself.
            return UiFlight.Play(root, flights, true, layer => giftLayer = layer, () =>
            {
                // Clear the flight before moving on: the next step may load a level, which resets the bar.
                giftFlight = null;
                giftLayer = null;
                pendingSeeds = pendingHints = pendingMoves = 0;
                ShowEconomy();
                done();
            }, AudioEvents.S_reward);
        }

        private void ChapterUnlocked(ChapterDefinition chapter, int completedChapter)
        {
            dialog = UiPopup.Open(root, "ChapterUnlockedPopup", Strings.Get("chapterUnlocked"), UiSkin.Gold, 1000);
            var previewAt = new Vector2(0, 106);
            ChapterSelectUI.Scenery(dialog.Body, "ChapterPreview", chapter.index, chapter.dayBackground,
                previewAt, new Vector2(740, 503));
            UiSkin.Icon(dialog.Body, "Unlocked", "Unlocked", previewAt + new Vector2(278, 169), 132);
            UiSkin.SingleLine(dialog.Body, "UnlockedChapterName", Strings.ChapterTitle(chapter), new Vector2(0, -204),
                new Vector2(740, 108), 57);
            ActionButton(dialog, "GoChapterButton", "letsGo", -364, UiSkin.Green, () =>
            {
                dialog.Close();
                ShowAppearanceReward(completedChapter, () => ChapterSelectUI.OpenMap(chapter.index));
            });
        }

        private void ShowAppearanceReward(int completedChapter, Action next)
        {
            var progress = controller.Game.Progress;
            if ((completedChapter == 2 || completedChapter == 4) && progress.HasNewAppearance &&
                progress.UnlockedAppearanceTier == completedChapter / 2 + 1)
            {
                dialog = CampaignMetaUI.NewAppearance(root, next);
            }
            else
            {
                next();
            }
        }

        private static void GiftTile(Transform parent, string icon, string label, string amount, float x, bool compact)
        {
            var size = compact ? 246f : 416f;
            var tile = UiSkin.Frame(parent, icon + "Gift", "Card/Gift", new Vector2(x, 47),
                Vector2.one * size, PrototypeArt.Hex("FFF0BE"), 38);
            UiSkin.Icon(tile.transform, "GiftIcon", icon, Vector2.up * size * .18f, size * .54f);
            UiSkin.SingleLine(tile.transform, "Amount", amount, Vector2.down * size * .28f,
                new Vector2(size - 44, size * .35f), compact ? 68 : 104);
            UiSkin.SingleLine(parent, icon + "Name", Strings.Get(label), new Vector2(x, 4 - size * .5f),
                new Vector2(size, 64), 40);
        }

        private static Button ActionButton(UiPopup popup, string name, string key, float y, Color fill, Action onClick,
            string icon = null) => UiSkin.Button(popup.Body, name, Strings.Get(key), new Vector2(0, y),
                new Vector2(650, 150), fill, onClick, icon: icon);

        private static void ResultButtons(UiPopup popup, Action replay, Action map, float y = -330)
        {
            UiSkin.Button(popup.Body, "ReplayButton", Strings.Get("tryAgain"), new Vector2(-175, y),
                new Vector2(328, 120), UiSkin.Cream, replay, 44);
            UiSkin.Button(popup.Body, "ResultHomeButton", Strings.Get("map"), new Vector2(175, y),
                new Vector2(328, 120), UiSkin.Cream, map, 44);
        }

        private void Replay() => controller.LoadLevel(controller.State.LevelId);

        private void Map()
        {
            controller.SaveAttempt();
            ChapterSelectUI.OpenMap(controller.State.Definition.chapterIndex);
        }
    }
}
