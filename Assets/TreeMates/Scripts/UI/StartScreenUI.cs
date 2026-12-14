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
        private Image referenceSeedCount;
        private const int ReferenceSeeds = 120;
        private GameObject bookDot;
        private GameObject journalDot;
        private bool useApprovedMenu;

        private void Start()
        {
            if (playButton)
            {
                var legacy = playButton.GetComponentInParent<Canvas>().gameObject;
                legacy.SetActive(false);
                Destroy(legacy);
            }

            root = CampaignCanvas.Create("MainMenuCanvas").Root;
            var sky = TreeMatesArt.Picture(root.parent, "MenuBackground", "", Vector2.zero, Vector2.zero);
            sky.sprite = ArtLibrary.Find("Backgrounds/main_menu_figma", warnIfMissing: false);
            if (sky.sprite)
            {
                root.parent.GetComponent<CampaignCanvas>().Cover(sky);
            }
            else
            {
                sky = ChapterSelectUI.CoverScenery(root.parent, "MenuBackgroundFallback", ArtLibrary.CurrentChapter(),
                    UiSkin.Cream);
            }
            sky.transform.SetAsFirstSibling();
            useApprovedMenu = BuildReferenceMenu();
            if (useApprovedMenu)
            {
                RefreshBadges();
                return;
            }
            var progress = PlayerProgress.Shared;
            var npc = UiSkin.Icon(root, "CoLua", "Npc", new Vector2(-285, 80), 540);
            var flowers = new[] { "Happy", "BlueFlower", "PinkFlower" };
            var flowerViews = new Transform[flowers.Length];
            for (var i = 0; i < flowers.Length; i++)
            {
                UiSkin.PottedPlant(root, "ShopPlant" + i, flowers[i],
                    new Vector2(40 + i * 130, 250), 145);
                flowerViews[i] = root.Find("ShopPlant" + i);
            }

            var header = CampaignLayout.TopBar(root, "MenuTopBar");
            seedLabel = SeedCounter(header, Vector2.zero, progress.seeds, () => OpenMenuPage("shop"),
                300, 120);
            var seedRect = (RectTransform)seedLabel.transform.parent;
            CampaignLayout.Anchor(seedRect, new Vector2(0f, .5f), Vector2.right * seedRect.rect.width * .5f);
            var settings = IconButton(header, "SettingsButton", "Gear", Vector2.zero, () => Settings(root));
            CampaignLayout.Anchor((RectTransform)settings.transform, new Vector2(1f, .5f),
                Vector2.left * CampaignLayout.TouchSize * .5f);

            var play = UiSkin.Button(root, "PlayButton", Strings.Get("play"), Vector2.down * 315,
                new Vector2(744, 202), UiSkin.Green, Play, 102);
            var navButtons = BuildNavigation(root);

            RefreshBadges();
            MenuAnimator.Attach(root, null, npc.transform, flowerViews, play.transform, navButtons);
        }

        private bool BuildReferenceMenu()
        {
            const string path = "FigmaUI/ApprovedMenu/";
            var backdrop = ArtLibrary.Find(path + "backdrop", false);
            var shopfront = ArtLibrary.Find(path + "shopfront", false);
            var counter = ArtLibrary.Find(path + "seed_counter", false);
            var settings = ArtLibrary.Find(path + "settings", false);
            var play = ArtLibrary.Find(path + "play", false);
            var navigation = ArtLibrary.Find(path + "navigation", false);
            if (!backdrop || !shopfront || !counter || !settings || !play || !navigation)
            {
                return false;
            }

            PlaceArtwork("MenuBackdrop", backdrop, new Rect(0, 0, 941, 1672));
            PlaceArtwork("Shopfront", shopfront, new Rect(0, 279, 941, 820));
            var seedCounter = PlaceArtwork("SeedCounter", counter, new Rect(17, 10, 282, 95));
            seedLabel = UiSkin.SingleLine(seedCounter.transform, "SeedsSummary", "",
                new Vector2(11, 4), new Vector2(103, 66), 52);
            var sampleCount = ArtLibrary.Find(path + "seed_120", false);
            if (sampleCount)
            {
                referenceSeedCount = PlaceArtwork("SeedCountReference", sampleCount, new Rect(127, 35, 83, 43));
                referenceSeedCount.transform.SetParent(seedCounter.transform, true);
            }
            UiSkin.AttachButton(seedCounter, () => OpenMenuPage("shop"));
            UiSkin.AttachButton(PlaceArtwork("SettingsButton", settings, new Rect(797, 8, 120, 121)),
                () => Settings(root));
            UiSkin.AttachButton(PlaceArtwork("PlayButton", play, new Rect(132, 1123, 676, 203)), Play);

            var bar = PlaceArtwork("MainNavigation", navigation, new Rect(17, 1391, 907, 227));
            var keys = new[] { "shop", "plantBook", "achievements", "journal" };
            var width = bar.rectTransform.rect.width / keys.Length;
            for (var i = 0; i < keys.Length; i++)
            {
                var key = keys[i];
                var tab = UiSkin.Rect(bar.transform, key + "Button", new Vector2((i - 1.5f) * width, 0),
                    new Vector2(width, bar.rectTransform.rect.height));
                if (key != "homeTab")
                {
                    var hit = tab.gameObject.AddComponent<Image>();
                    hit.color = Color.clear;
                    UiSkin.AttachButton(hit, () => OpenMenuPage(key));
                }
                if (key == "plantBook") bookDot = CampaignMetaUI.NotificationDot(tab);
                if (key == "journal") journalDot = CampaignMetaUI.NotificationDot(tab);
            }
            return true;
        }

        private Image PlaceArtwork(string name, Sprite sprite, Rect source)
        {
            var scale = new Vector2(root.rect.width / 941f, root.rect.height / 1672f);
            var offset = source.center - new Vector2(470.5f, 836f);
            var position = Vector2.Scale(new Vector2(offset.x, -offset.y), scale);
            var image = TreeMatesArt.Picture(root, name, "", position, Vector2.Scale(source.size, scale));
            image.sprite = sprite;
            image.preserveAspect = false;
            return image;
        }

        private void OpenMenuPage(string key)
        {
            UiPopup page;
            switch (key)
            {
                case "shop":
                    page = CampaignMetaUI.Shop(root, RefreshBadges);
                    break;
                case "plantBook":
                    page = CampaignMetaUI.PlantBook(root, RefreshBadges);
                    break;
                case "journal":
                    page = CampaignMetaUI.Journal(root, RefreshBadges);
                    break;
                case "achievements":
                    CampaignMetaUI.Achievements(root);
                    return;
                default:
                    return;
            }
            if (!useApprovedMenu)
            {
                BuildNavigation((RectTransform)page.Body, key, page);
            }
        }

        private Transform[] BuildNavigation(RectTransform parent, string selected = "homeTab", UiPopup page = null)
        {
            var nav = UiSkin.Frame(parent, "MainNavigation", "Popup/Frame", Vector2.down * 824,
                new Vector2(1040, 214), UiSkin.Cream).rectTransform;
            var labels = new[] { "shop", "plantBook", "homeTab", "achievements", "journal" };
            var icons = new[] { "Navigation/icon_nav_stall", "Navigation/icon_nav_collection", "Icons/home",
                "Navigation/icon_nav_achievement", "Navigation/icon_nav_journal" };
            var buttons = new Transform[labels.Length];
            for (var i = 0; i < labels.Length; i++)
            {
                var key = labels[i];
                var active = key == selected;
                var tab = UiSkin.Frame(nav, key == "homeTab" ? "HomeTab" : key + "Button",
                    "Card/Meta", new Vector2((i - 2) * 203, active ? 10 : 0),
                    new Vector2(200, active ? 222 : 200), UiSkin.Cream);
                if (active)
                {
                    tab.color = PrototypeArt.Hex("FFF1BE");
                }
                else
                {
                    UiSkin.AttachButton(tab, () =>
                    {
                        // Achievements is a dialog above the current page.
                        if (page && key != "achievements")
                        {
                            page.Back();
                        }
                        OpenMenuPage(key);
                    });
                }
                var iconSize = key == "homeTab" ? new Vector2(181, 153) : new Vector2(124, 94);
                var icon = TreeMatesArt.Picture(tab.transform, "Icon", "", Vector2.up * 31, iconSize);
                icon.sprite = ArtLibrary.Load(icons[i]);
                UiSkin.SingleLine(tab.transform, "Label", Strings.Get(key), Vector2.down * 50,
                    new Vector2(185, 52), 34);
                buttons[i] = tab.transform;
                if (!page && key == "plantBook") bookDot = CampaignMetaUI.NotificationDot(tab.transform);
                if (!page && key == "journal") journalDot = CampaignMetaUI.NotificationDot(tab.transform);
            }

            return buttons;
        }

        private void RefreshBadges()
        {
            var progress = PlayerProgress.Shared;
            seedLabel.text = progress.seeds.ToString();
            var useReferenceCount = referenceSeedCount && progress.seeds == ReferenceSeeds;
            seedLabel.enabled = !useReferenceCount;
            if (referenceSeedCount)
            {
                referenceSeedCount.gameObject.SetActive(useReferenceCount);
            }
            CampaignMetaUI.SetNotification(bookDot, progress.HasNewAppearance);
            CampaignMetaUI.SetNotification(journalDot,
                progress.unlockedJournalPages.Exists(page => !progress.readJournalPages.Contains(page)));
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
            var index = catalog && catalog.levels != null
                ? Array.FindIndex(catalog.levels, item => item && item.levelId == saved.levelId)
                : -1;
            if (index < 0)
            {
                UiPopup.Error(root, "uiSaveUnavailable", "chooseChapter",
                    () => CampaignTransition.Load(GameSession.ChapterScene));
                return;
            }
            using (var levels = new LevelProgressService(catalog, null, progress))
            {
                if (index >= 0 && !levels.IsUnlocked(index))
                {
                    CampaignTransition.Load(GameSession.ChapterScene);
                    return;
                }
            }

            var level = catalog.levels[index];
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
            const string artwork = "UI29_coming_soon_flower";
            var hasArtwork = ArtLibrary.Find("FigmaUI/ApprovedReplacements/" + artwork, false);
            var popup = UiPopup.Open(parent, "ComingSoonPopup", Strings.Get("comingSoon"), UiSkin.Gold,
                hasArtwork ? 600 : 380, closable: true);
            if (hasArtwork)
            {
                ArtLibrary.PlaceApprovedArtwork(popup.Body, "ComingSoonFlower", artwork,
                    Vector2.up * 56, new Vector2(330, 255));
            }
            UiSkin.Button(popup.Body, "DoneButton", Strings.Get("done"), Vector2.down * (hasArtwork ? 175 : 40),
                new Vector2(580, 150), UiSkin.Green, popup.Close);
        }

        internal static void Settings(RectTransform parent, Action beforeReset = null) =>
            CampaignMetaUI.Settings(parent, beforeReset);
    }
}
