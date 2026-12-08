using System;
using UnityEngine;
using UnityEngine.UI;

namespace TreeMates
{
    public sealed class StartScreenUI : MonoBehaviour
    {
        [SerializeField] private Button playButton;
        private RectTransform root;
        private TMPro.TMP_Text seedLabel;
        private GameObject bookDot;
        private GameObject journalDot;

        private void Start()
        {
            if (playButton)
            {
                var legacy = playButton.GetComponentInParent<Canvas>().gameObject;
                legacy.SetActive(false);
                Destroy(legacy);
            }

            root = CampaignCanvas.Create("MainMenuCanvas").Root;
            var sky = ChapterSelectUI.CoverScenery(root.parent, "MenuBackground", ArtLibrary.CurrentChapter(), UiSkin.Cream);
            sky.transform.SetAsFirstSibling();
            var progress = PlayerProgress.Shared;
            var tuning = GameTuning.Current;
            UiSkin.Logo(root, "MenuLogo", tuning.menuLogoPosition, tuning.menuLogoSize, 154);
            var npc = UiSkin.Icon(root, "CoLua", "Npc", new Vector2(-250, 12), 690);
            var flowers = new[] { "PinkFlower", "Happy", "BlueFlower" };
            var flowerViews = new Transform[flowers.Length];
            for (var i = 0; i < flowers.Length; i++)
            {
                flowerViews[i] = UiSkin.Icon(root, "ShopPlant" + i, flowers[i],
                    new Vector2(80 + i * 106, -85), 122).transform;
            }

            seedLabel = SeedCounter(root, new Vector2(-390, 859), progress.seeds, () => CampaignMetaUI.Shop(root, RefreshBadges),
                Mathf.RoundToInt(tuning.menuSeedCounterSize.x), Mathf.RoundToInt(tuning.menuSeedCounterSize.y));
            IconButton(root, "SettingsButton", "Gear", new Vector2(463, 859), () => Settings(root));
            var play = UiSkin.Button(root, "PlayButton", Strings.Get("play"), new Vector2(0, -440),
                new Vector2(700, 158), UiSkin.Green, Play, 80);

            var labels = new[] { "shop", "plantBook", "achievements", "journal" };
            var actions = new Action[]
            {
                () => CampaignMetaUI.Shop(root, RefreshBadges),
                () => CampaignMetaUI.PlantBook(root, RefreshBadges),
                () => CampaignMetaUI.Achievements(root),
                () => CampaignMetaUI.Journal(root, RefreshBadges)
            };
            var icons = new[] { "Shop", "PlantBook", "Star", "Journal" };
            var circles = new Transform[labels.Length];
            for (var i = 0; i < labels.Length; i++)
            {
                var button = UiSkin.Circle(root, labels[i] + "Button", labels[i], icons[i],
                    new Vector2(-393 + i * 262, -729), UiSkin.Cream, actions[i], 250, menu: true);
                circles[i] = button.transform;
                if (i == 1)
                {
                    bookDot = CampaignMetaUI.NotificationDot(button.transform);
                }
                if (i == 3)
                {
                    journalDot = CampaignMetaUI.NotificationDot(button.transform);
                }
            }

            RefreshBadges();
            // GDD S02: the menu comes alive (logo drop and float, Cô Lúa sways, plants hop, petals drift).
            MenuAnimator.Attach(root, root.Find("MenuLogo"), npc.transform, flowerViews, play.transform, circles);
        }

        private void RefreshBadges()
        {
            var progress = PlayerProgress.Shared;
            seedLabel.text = progress.seeds.ToString();
            bookDot.SetActive(progress.HasNewAppearance);
            journalDot.SetActive(progress.unlockedJournalPages.Exists(page => !progress.readJournalPages.Contains(page)));
        }

        private void Play()
        {
            var progress = PlayerProgress.Shared;
            if (!progress.TryGetUnfinished(out var saved))
            {
                CampaignTransition.Load(GameSession.ChapterScene);
                return;
            }

            var catalog = Resources.Load<LevelCatalog>("GameCatalog");
            var index = catalog ? Array.FindIndex(catalog.levels, item => item && item.levelId == saved.levelId) : -1;
            using (var levels = new LevelProgressService(catalog, null, progress))
            {
                if (index >= 0 && !levels.IsUnlocked(index))
                {
                    CampaignTransition.Load(GameSession.ChapterScene);
                    return;
                }
            }

            var level = index >= 0 ? catalog.levels[index] : null;
            var popup = UiPopup.Open(root, "ResumePopup", Strings.Get("continue"), UiSkin.Green, 830, closable: true);
            var card = UiSkin.Frame(popup.Body, "ResumeCard", "Card/Resume", new Vector2(0, 195),
                new Vector2(740, 245), UiSkin.Cream);
            UiSkin.Icon(card.transform, "Pot", "Pot", new Vector2(-282, 0), 125);
            UiSkin.SingleLine(card.transform, "ResumeLevel", level ? LevelTitle(level) : Strings.Get("unfinishedLevel"),
                new Vector2(62, 57), new Vector2(560, 90), 52);
            for (var i = 0; i < 3; i++)
            {
                UiSkin.Star(card.transform, "ResumeStar" + i, new Vector2(62 + (i - 1) * 79, -50), 70, false);
            }

            var remaining = level ? Mathf.Max(0, level.moveLimit - saved.movesUsed +
                (saved.bonusUsed ? PlayerProgress.ExtraMovesAmount : 0)) : 0;
            UiSkin.Label(popup.Body, "ResumeMoves", level ? Strings.Format("remainingShort", remaining) : "",
                new Vector2(0, 24), new Vector2(720, 76), 46);
            UiSkin.Button(popup.Body, "ResumePlayButton", Strings.Get("play"), new Vector2(0, -143),
                new Vector2(650, 150), UiSkin.Green, () =>
                {
                    if (GameSession.RequestResume())
                    {
                        CampaignTransition.Load(GameSession.GameplayScene);
                    }
                    popup.Close();
                }, icon: "Play");
            UiSkin.Button(popup.Body, "AbandonButton", Strings.Get("abandonLevel"), new Vector2(0, -302),
                new Vector2(470, 120), UiSkin.Cream, () =>
                {
                    progress.Abandon();
                    popup.Close();
                    CampaignTransition.Load(GameSession.ChapterScene);
                });
        }

        internal static string LevelTitle(LevelDefinition level) =>
            level.chapterIndex > 0 ? Strings.Format("shortLevelTitle", level.chapterIndex, level.levelIndex) : level.displayName;

        internal static Button IconButton(Transform parent, string name, string icon, Vector2 at, Action click, int diameter = 120)
        {
            var image = UiSkin.Frame(parent, name, "Button/Icon", at, Vector2.one * diameter, UiSkin.Cream, diameter / 2);
            UiSkin.Icon(image.transform, "Icon", icon, Vector2.zero, diameter * .625f);
            return UiSkin.AttachButton(image, click);
        }

        internal static TMPro.TMP_Text SeedCounter(Transform parent, Vector2 at, int seeds, Action onShop = null, int width = 242, int height = 120)
        {
            var image = UiSkin.Frame(parent, "SeedCounter", "Control/Seeds", at, new Vector2(width, height), UiSkin.Cream, height / 2);
            // The seed and the plus sit inside the round ends of the pill (GDD S02 "Ô Hạt giống").
            var label = UiSkin.CounterContent(image, "Seed", "SeedsSummary", seeds.ToString(), onShop != null);
            if (onShop != null)
            {
                UiSkin.AttachButton(image, onShop);
            }
            return label;
        }

        internal static void ComingSoon(RectTransform parent)
        {
            var popup = UiPopup.Open(parent, "ComingSoonPopup", Strings.Get("comingSoon"), UiSkin.Gold, 380, closable: true);
            UiSkin.Button(popup.Body, "DoneButton", Strings.Get("done"), Vector2.down * 40,
                new Vector2(580, 150), UiSkin.Green, popup.Close);
        }

        internal static void Settings(RectTransform parent, Action beforeReset = null) =>
            CampaignMetaUI.Settings(parent, beforeReset);
    }
}
