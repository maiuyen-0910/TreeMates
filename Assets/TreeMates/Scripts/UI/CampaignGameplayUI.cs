using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TreeMates
{
    internal sealed class CampaignGameplayUI : MonoBehaviour
    {
        private const float HeaderRowGap = 132f;
        private const float HeaderCenter = 108f;
        internal static float HeaderBottomWorld =>
            (CampaignLayout.ReferenceSize.y * .5f - HeaderCenter - HeaderRowGap -
                GameTuning.Current.gameplaySeedCounterSize.y * .5f) / 100f;
        private GameplayController controller;
        private RectTransform root;
        private UiPopup dialog;
        private UiPopup notice;
        private Coroutine victory;
        private bool clearedBeforeAttempt;
        private TMP_Text title;
        private TMP_Text moves;
        private Image movesPill;
        private bool lowMoves;
        private TMP_Text seeds;
        private Image leftTrayArrow;
        private Image rightTrayArrow;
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
            var header = CampaignLayout.TopBar(root, "TopBar");
            var topSize = GameTuning.Current.hudTopButtonSize;
            var edge = (CampaignLayout.ContentWidth - topSize) * .5f;
            header.anchoredPosition = Vector2.down * HeaderCenter;
            pause = StartScreenUI.IconButton(header, "HomeButton", "Pause", Vector2.left * edge, Pause, topSize);
            var titlePill = UiSkin.Frame(header, "LevelTitlePill", "Control/LevelTitle",
                Vector2.zero, new Vector2(644, 118), UiSkin.Cream, 59);
            title = UiSkin.Label(titlePill.transform, "LevelName", "", Vector2.zero, new Vector2(370, 92), 49);
            movesPill = UiSkin.Frame(header, "MovesPill", "Control/Moves", Vector2.zero,
                new Vector2(442, GameTuning.Current.gameplaySeedCounterSize.y), UiSkin.Cream, 58);
            moves = UiSkin.Label(movesPill.transform, "MovesSummary", "", Vector2.zero, new Vector2(210, 92), 45);
            var seedSize = GameTuning.Current.gameplaySeedCounterSize;
            seeds = StartScreenUI.SeedCounter(header, Vector2.zero, owner.Game.Progress.seeds, OpenShop,
                width: Mathf.RoundToInt(seedSize.x), height: Mathf.RoundToInt(seedSize.y));
            help = UiSkin.Button(header, "HelpButton", Strings.Get("helpIcon"), Vector2.right * edge,
                Vector2.one * topSize, UiSkin.Cream, OpenHelp);
            ApplyHudArtwork(pause, "hud_pause");
            ApplyHudArtwork(help, "hud_help");

            leftTrayArrow = TrayArrow("TrayLeftArrow", -1);
            rightTrayArrow = TrayArrow("TrayRightArrow", 1);
            UpdateTrayGuide(false, false);
            reset = FooterAction("RestartButton", "resetBoard", "Restart", .20f, UiSkin.Cream, owner.Restart);
            hint = FooterAction("HintButton", "hint", "Hint", .5f, UiSkin.Cream, () => UseHelp(true));
            bonus = FooterAction("AddMovesButton", "addMoves", "Moves", .80f, UiSkin.Cream, () => UseHelp(false));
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

        private static void ApplyHudArtwork(Button button, string name)
        {
            var artwork = ArtLibrary.Find("FigmaUI/ApprovedScreens/" + name, false);
            if (!artwork || !(button.targetGraphic is Image image))
            {
                return;
            }

            button.transition = Selectable.Transition.ColorTint;
            image.overrideSprite = null;
            image.sprite = artwork;
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            foreach (Transform child in button.transform)
            {
                child.gameObject.SetActive(false);
            }
        }

        private Button FooterAction(string name, string label, string icon, float column, Color fill, Action action)
        {
            var diameter = GameTuning.Current.hudActionSize;
            var button = UiSkin.Circle(root, name, label, icon, Vector2.zero, fill, action, diameter);
            CampaignLayout.Anchor((RectTransform)button.transform, new Vector2(column, 0f),
                Vector2.up * 170f);
            var labelText = button.transform.Find("Label").GetComponent<TMP_Text>();
            var symbol = (RectTransform)button.transform.Find("Icon");
            symbol.sizeDelta = Vector2.one * (diameter * .33f);
            symbol.anchoredPosition = Vector2.up * (diameter * .14f);
            var padlock = UiSkin.Icon(button.transform, "BoosterLock", "Lock",
                new Vector2(.33f, .34f) * diameter, diameter * .33f);
            padlock.raycastTarget = false;
            padlock.gameObject.SetActive(false);
            UiSkin.FitLabel(labelText, GameTuning.Current.hudActionTextSize,
                Vector2.down * (diameter * .15f), new Vector2(diameter * .54f, diameter * .22f));
            return button;
        }

        internal void UpdateTrayGuide(bool left, bool right)
        {
            if (!leftTrayArrow || !rightTrayArrow)
            {
                return;
            }
            leftTrayArrow.gameObject.SetActive(left);
            rightTrayArrow.gameObject.SetActive(right);
        }

        private Image TrayArrow(string name, int side)
        {
            var tuning = GameTuning.Current;
            var plantSpan = tuning.trayPitch * (tuning.trayVisibleCount - 1);
            var offset = (tuning.trayWidth + plantSpan) * .25f;
            var at = new Vector2(side * offset, GameplayController.CampaignTrayY) * 100f;
            var arrow = UiSkin.Icon(root, name, "Arrow", at, tuning.trayArrowSize);
            arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 90f * side);
            return arrow;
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
            clearedBeforeAttempt = controller.Game.Progress.BestStars(level.LevelId) > 0;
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
            // Keep a separate line for chapter and level so move and resource values keep their width.
            title.text = StartScreenUI.LevelTitle(level.Definition);
            Refresh();
        }

        private void OnMoves(MoveCountEvent value) => Refresh();
        private void OnIntroFinished(LevelRuntime level) => Refresh();

        internal void ShowUnavailableLevel(string message = "uiLevelUnavailable")
        {
            pause.interactable = help.interactable = reset.interactable = hint.interactable = bonus.interactable = false;
            dialog = UiPopup.Error(root, message, "chooseChapter",
                () => CampaignTransition.Load(GameSession.ChapterScene));
        }

        private void OnState(GameStateEvent value)
        {
            if (value.Previous == GameState.Lost && value.Current == GameState.Playing && dialog)
            {
                dialog.Close();
                dialog = null;
            }
            Refresh();
        }

        private bool Unlocked(int milestone) =>
            controller.Game.Progress.BoosterUnlocked(controller.State?.Definition, milestone);

        private void SetBooster(Button button, string label, int milestone, bool enabled)
        {
            bool unlocked = Unlocked(milestone);
            button.interactable = enabled && unlocked;
            button.transform.Find("BoosterLock").gameObject.SetActive(!unlocked);
            button.transform.Find("Label").GetComponent<TMP_Text>().text = unlocked ?
                Strings.Get(label) : Strings.Format("boosterLocked", milestone);
        }

        private void Refresh()
        {
            var level = controller.State;
            if (level == null)
            {
                return;
            }
            var playing = level.Status == GameState.Playing && !controller.Game.IsIntroPlaying;
            pause.interactable = help.interactable = playing;
            SetBooster(reset, "resetBoard", PlayerProgress.ResetAt, playing);
            SetBooster(hint, "hint", PlayerProgress.HintAt, playing);
            SetBooster(bonus, "addMoves", PlayerProgress.ExtraAt, playing && !level.Moves.BonusUsed);
            // Moves bought with +3 are shown once the flying "+3" reaches the pill.
            var shown = Mathf.Max(0, level.Moves.Remaining - pendingAddedMoves);
            var remaining = Strings.Format("remainingShort", shown);
            moves.text = remaining;
            LayoutHeader();
            var isLow = shown <= GameTuning.Current.lowMovesThreshold;
            if (isLow != lowMoves)
            {
                lowMoves = isLow;
                if (isLow)
                {
                    FlashLowMoves();
                }
                UiSkin.StyleFrame(movesPill, lowMoves ? "Control/MovesLow" : "Control/Moves",
                    lowMoves ? UiSkin.Orange : UiSkin.Cream, 50);
            }
        }

        // Red warning: the whole screen flashes briefly when the moves drop to the warning threshold.
        private Image lowFlash;
        private Coroutine lowFlashRoutine;

        private void FlashLowMoves()
        {
            var tuning = GameTuning.Current;
            if (tuning.reduceUiMotion || tuning.lowMovesFlashSeconds <= 0f)
            {
                return;
            }
            if (lowFlash == null)
            {
                var rect = UiSkin.Rect(root, "LowMovesFlash", Vector2.zero, new Vector2(4000, 4000));
                lowFlash = rect.gameObject.AddComponent<Image>();
                lowFlash.raycastTarget = false;
                lowFlash.color = Color.clear;
            }
            lowFlash.transform.SetAsLastSibling();
            if (lowFlashRoutine != null)
            {
                StopCoroutine(lowFlashRoutine);
            }
            lowFlashRoutine = StartCoroutine(RunLowFlash(tuning.lowMovesFlashSeconds, tuning.lowMovesFlashColor));
        }

        private IEnumerator RunLowFlash(float seconds, Color color)
        {
            for (var t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                // Quick rise to full over the first quarter, then fade out.
                var k = t / seconds;
                var strength = k < .25f ? k / .25f : 1f - (k - .25f) / .75f;
                lowFlash.color = new Color(color.r, color.g, color.b, color.a * strength);
                yield return null;
            }
            lowFlash.color = Color.clear;
            lowFlashRoutine = null;
        }

        private void LayoutHeader()
        {
            var font = GameTuning.Current.hudTextSize;
            PlaceHeaderPill(title, font, 644f, -322f);
            var seedRect = (RectTransform)seeds.transform.parent;
            const float movesWidth = 442f;
            var left = -CampaignLayout.ContentWidth * .5f;
            PlaceHeaderPill(moves, font, movesWidth, left);
            movesPill.rectTransform.anchoredPosition += Vector2.down * HeaderRowGap;
            seedRect.anchoredPosition = new Vector2(-left - seedRect.rect.width * .5f, -HeaderRowGap);
        }

        private static void PlaceHeaderPill(TMP_Text label, float font, float width, float left)
        {
            var pill = (RectTransform)label.transform.parent;
            pill.sizeDelta = new Vector2(width, pill.sizeDelta.y);
            pill.anchoredPosition = Vector2.right * (left + width * .5f);
            UiSkin.FitFrameEnds(pill.GetComponent<Image>());
            UiSkin.FitLabel(label, font, Vector2.zero, new Vector2(width, pill.rect.height),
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
            GardenHUD.ShowBadge(hintBadge, Unlocked(PlayerProgress.HintAt) ? Mathf.Max(0, hints - pendingHints) : 0);
            GardenHUD.ShowBadge(movesBadge, Unlocked(PlayerProgress.ExtraAt) ? Mathf.Max(0, extraMoves - pendingMoves) : 0);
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
            const string art = "FigmaUI/ApprovedScreens/pause_";
            var resume = ArtLibrary.Find(art + "continue", false);
            var replay = ArtLibrary.Find(art + "replay", false);
            var settings = ArtLibrary.Find(art + "settings", false);
            var map = ArtLibrary.Find(art + "map", false);
            var hasArtwork = resume && replay && settings && map;
            dialog = UiPopup.Open(root, "PausePopup", Strings.Get("paused"), UiSkin.WarmTitle,
                hasArtwork ? 1150 : 1010,
                () => controller.Game.SetPaused(false), true);
            if (hasArtwork)
            {
                PauseArtwork("ContinueButton", resume, 303, 209, () =>
                {
                    dialog.Close();
                    controller.Game.SetPaused(false);
                });
                PauseArtwork("ReplayButton", replay, 53, 180, Replay);
                PauseArtwork("PauseSettingsButton", settings, -146, 180,
                    () => StartScreenUI.Settings(root, controller.Abandon));
                PauseArtwork("PauseMapButton", map, -345, 184, Map);
                return;
            }

            var nextY = ((RectTransform)dialog.Body).rect.height * .5f - CampaignLayout.TouchSize -
                CampaignLayout.Gap - CampaignLayout.PrimaryHeight * .5f;
            ActionButton(dialog, "ContinueButton", "continue", nextY, UiSkin.Green, () =>
            {
                dialog.Close();
                controller.Game.SetPaused(false);
            }, "Play");
            nextY -= (CampaignLayout.PrimaryHeight + CampaignLayout.TouchSize) * .5f + CampaignLayout.Gap;
            PauseOption(dialog, "ReplayButton", "tryAgain", nextY, Replay, "Restart");
            nextY -= CampaignLayout.TouchSize + CampaignLayout.Gap;
            PauseOption(dialog, "PauseSettingsButton", "settings", nextY,
                () => StartScreenUI.Settings(root, controller.Abandon), "Gear");
            nextY -= CampaignLayout.TouchSize + CampaignLayout.Gap;
            PauseOption(dialog, "PauseMapButton", "backToMap", nextY, Map, "Map");
        }

        private void PauseArtwork(string name, Sprite sprite, float y, float height, Action action)
        {
            var image = TreeMatesArt.Picture(dialog.Body, name, "", Vector2.up * y,
                new Vector2(750, height));
            image.sprite = sprite;
            image.preserveAspect = false;
            UiSkin.AttachButton(image, action);
        }

        private static void PauseOption(UiPopup popup, string name, string label, float y, Action action, string icon)
        {
            UiSkin.Button(popup.Body, name, Strings.Get(label), Vector2.up * y,
                new Vector2(650, CampaignLayout.TouchSize), UiSkin.Cream, action, 44, icon);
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
            if (!Unlocked(isHint ? PlayerProgress.HintAt : PlayerProgress.ExtraAt)) return;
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
            var canExtend = Unlocked(PlayerProgress.ExtraAt) && !level.Moves.BonusUsed;
            dialog = UiPopup.Open(root, "DefeatPopup", Strings.Get("loser"), UiSkin.DepletedTitle,
                canExtend && !AdsEnabled ? 890 : 1100);
            if (!ArtLibrary.PlaceApprovedArtwork(dialog.Body, "SadPlant", "UI09_lose_flower",
                Vector2.up * 155, new Vector2(320, 375)))
            {
                UiSkin.PottedPlant(dialog.Body, "SadPlant", "Sad", new Vector2(0, 155), 375);
            }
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
            buy.gameObject.SetActive(canExtend);
            if (AdsEnabled && canExtend)
            {
                ActionButton(dialog, "AdButton", "watchAd", -310, UiSkin.Cream, () => StartScreenUI.ComingSoon(root));
            }
            if (canExtend)
            {
                ResultButtons(dialog, Replay, Map, AdsEnabled ? -466 : -330);
            }
            else
            {
                ActionButton(dialog, "ReplayButton", "tryAgain", -300, UiSkin.Green, Replay, "Restart");
                UiSkin.Button(dialog.Body, "ResultHomeButton", Strings.Get("map"), new Vector2(0, -445),
                    new Vector2(328, CampaignLayout.TouchSize), UiSkin.Cream, Map, 44);
            }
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

            var tuning = GameTuning.Current;
            if (!tuning.reduceUiMotion)
            {
                controller.CelebrateVictory();
                var duration = tuning.victoryBounceSeconds;
                for (var time = 0f; time < duration; time += Time.unscaledDeltaTime)
                {
                    var phase = time / duration;
                    controller.SetVictoryBounce(Mathf.Abs(Mathf.Sin(phase * Mathf.PI * 2f)) * (1f - phase) * .56f);
                    yield return null;
                }
            }
            controller.SetVictoryBounce(0);
            victory = null;

            var result = UiPopup.Open(root, "VictoryPopup", Strings.Get("winner"), UiSkin.Gold, 1110);
            dialog = result;
            for (var i = 0; i < 3; i++)
            {
                var at = new Vector2((i - 1) * 151, i == 1 ? 364 : 319);
                var star = UiSkin.Star(result.Body, "AwardedStar" + (i + 1), at, 142, i < level.Stars);
                result.StartCoroutine(DropStar(star, at, i * tuning.starDropSeconds, i < level.Stars ? AudioEvents.Stars[i] : null));
            }
            if (!ArtLibrary.PlaceApprovedArtwork(result.Body, "HappyPlant", "UI08_win_flower",
                Vector2.up * 85, new Vector2(295, 330)))
            {
                UiSkin.PottedPlant(result.Body, "HappyPlant", "Happy", new Vector2(0, 85), 330);
            }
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
            var bottom = -((RectTransform)result.Body).rect.height * .5f + CampaignLayout.Margin;
            var secondaryY = bottom + CampaignLayout.TouchSize * .5f;
            var primaryY = bottom + CampaignLayout.TouchSize + CampaignLayout.Gap + CampaignLayout.PrimaryHeight * .5f;
            ActionButton(result, "NextLevelButton", "next", primaryY, UiSkin.Green,
                () => VictoryAction(level, gift, Next), "Play");
            ResultButtons(result, () => VictoryAction(level, gift, Replay), () => VictoryAction(level, gift, Map), secondaryY);
        }

        private static IEnumerator DropStar(Image star, Vector2 at, float delay, string sound)
        {
            var tuning = GameTuning.Current;
            star.enabled = false;
            yield return new WaitForSecondsRealtime(tuning.reduceUiMotion ? Mathf.Min(delay, .12f) : delay);
            if (!star || !star.gameObject.activeInHierarchy)
            {
                yield break;
            }
            star.enabled = true;
            if (sound != null)
            {
                GameAudio.Instance?.Play(sound);
            }
            var duration = Mathf.Max(.01f, tuning.starDropSeconds);
            for (var elapsed = 0f; !tuning.reduceUiMotion && elapsed < duration && star; elapsed += Time.unscaledDeltaTime)
            {
                star.rectTransform.anchoredPosition = at + Vector2.up * Mathf.Lerp(140, 0, Mathf.SmoothStep(0, 1, elapsed / duration));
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
            if (chapter.index != 2 || !ArtLibrary.PlaceApprovedArtwork(dialog.Body, "ChapterPreview",
                "UI19_unlock_garden_preview", previewAt, new Vector2(740, 503)))
            {
                ChapterSelectUI.Scenery(dialog.Body, "ChapterPreview", chapter.index, chapter.dayBackground,
                    previewAt, new Vector2(740, 503));
                var unlocked = UiSkin.Icon(dialog.Body, "Unlocked", "Unlocked", previewAt + new Vector2(278, 169), 132);
                UiFeedbackPulse.Play(unlocked.transform);
            }
            UiSkin.Paragraph(dialog.Body, "UnlockedChapterName", Strings.ChapterTitle(chapter), new Vector2(0, -204),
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
                Vector2.one * size, UiSkin.RewardSurface, 38);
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

        private void Replay() => controller.ReplayLevel();

        private void Map()
        {
            controller.SaveAttempt();
            var level = controller.State.Definition;
            string next = null;
            if (!clearedBeforeAttempt && controller.State.Status == GameState.Won && level.chapterIndex > 0 &&
                level.chapterIndex <= controller.Catalog.chapters.Length)
            {
                var levels = controller.Catalog.chapters[level.chapterIndex - 1].levels;
                var current = Array.IndexOf(levels, level);
                if (current >= 0 && current + 1 < levels.Length)
                {
                    next = levels[current + 1].levelId;
                }
            }
            ChapterSelectUI.OpenMap(level.chapterIndex, next);
        }
    }
}
