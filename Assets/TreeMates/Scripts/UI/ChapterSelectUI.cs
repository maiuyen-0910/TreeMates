using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TreeMates
{
    public sealed class ChapterSelectUI : MonoBehaviour
    {
        private const float CardPitch = 397f;
        private const float CardHeight = 374f;
        private const float FirstCardCenter = 200f;
        private const float FooterHeight = 92f;
        private const float FooterGap = 60f;
        private const int MapColumns = 4;
        private const float MapRowHeight = 256f;
        private static int requestedMap;
        private static string requestedLevelReveal;
        private RectTransform root;
        private RectTransform page;
        private Image backdrop;
        private LevelCatalog catalog;

        internal static void OpenMap(int chapter, string newlyUnlocked = null)
        {
            requestedMap = chapter;
            requestedLevelReveal = newlyUnlocked;
            CampaignTransition.Load(GameSession.ChapterScene);
        }

        private void Start()
        {
            var layout = CampaignCanvas.Create("ChapterCanvas");
            root = layout.Root;
            backdrop = CoverScenery(layout.transform, "PageBackground", ArtLibrary.CurrentChapter(), UiSkin.Cream);
            backdrop.transform.SetAsFirstSibling();
            catalog = Resources.Load<LevelCatalog>("GameCatalog");
            if (!catalog || catalog.chapters == null || catalog.chapters.Length == 0 ||
                catalog.levels == null || catalog.levels.Length == 0)
            {
                requestedMap = 0;
                requestedLevelReveal = null;
                UiPopup.Error(root, "uiCatalogUnavailable", "backToMenu",
                    () => CampaignTransition.Load(GameSession.StartScene));
                return;
            }

            var chapter = requestedMap;
            var reveal = requestedLevelReveal;
            requestedMap = 0;
            requestedLevelReveal = null;
            using (var progress = new LevelProgressService(catalog, null))
            {
                if (chapter > 0 && chapter <= catalog.chapters.Length && progress.IsChapterUnlocked(chapter))
                {
                    ShowMap(catalog.chapters[chapter - 1], reveal);
                    return;
                }
            }
            ShowChapters();
        }

        private void Header(string title, Action back)
        {
            var bar = CampaignLayout.TopBar(page, "ChapterTopBar");
            var button = StartScreenUI.IconButton(bar, "ChapterBackButton", "Back", Vector2.zero, back);
            CampaignLayout.Anchor((RectTransform)button.transform, new Vector2(0f, .5f),
                Vector2.right * CampaignLayout.TouchSize * .5f);
            var seeds = (RectTransform)StartScreenUI.SeedCounter(bar, Vector2.zero, PlayerProgress.Shared.seeds).transform.parent;
            CampaignLayout.Anchor(seeds, new Vector2(1f, .5f), Vector2.left * seeds.rect.width * .5f);
            var width = bar.rect.width - CampaignLayout.TouchSize - seeds.rect.width - 2 * CampaignLayout.Gap;
            var heading = UiSkin.Frame(bar, "ChapterTitlePill", "Control/LevelTitle",
                Vector2.right * (CampaignLayout.TouchSize - seeds.rect.width) * .5f,
                new Vector2(width, CampaignLayout.TouchSize), UiSkin.Cream, CampaignLayout.TouchSize / 2);
            UiSkin.FramedLabel(heading.transform, "ChapterTitle", title, Vector2.zero, new Vector2(width, 104), 56);
        }

        private void NewPage(string name)
        {
            if (page)
            {
                page.gameObject.SetActive(false);
                Destroy(page.gameObject);
            }
            page = UiSkin.Rect(root, name, Vector2.zero, root.sizeDelta);
        }

        private void ShowChapters()
        {
            NewPage("ChaptersPage");
            SetPaperBackdrop();
            Header(Strings.Get("chooseChapter"), () => CampaignTransition.Load(GameSession.StartScene));
            var count = catalog.chapters.Length;
            var lastCardBottom = FirstCardCenter + Mathf.Max(0, count - 1) * CardPitch + CardHeight * .5f;
            var footerTop = lastCardBottom + FooterGap;
            var scroll = CampaignLayout.VerticalScroll(page, "ChapterViewport", "ChapterList",
                footerTop + FooterHeight + 24f);
            var content = scroll.content;

            var cards = UiSkin.Rect(content, "ChapterCards", Vector2.zero, new Vector2(1000, lastCardBottom));
            cards.anchorMin = cards.anchorMax = cards.pivot = new Vector2(.5f, 1);
            cards.anchoredPosition = Vector2.zero;

            var active = ArtLibrary.CurrentChapter();
            using (var progress = new LevelProgressService(catalog, null))
            {
                if (PlayerProgress.Shared.TryGetUnfinished(out var saved))
                {
                    var index = Array.FindIndex(catalog.levels, level => level && level.levelId == saved.levelId);
                    if (progress.IsUnlocked(index))
                    {
                        active = catalog.levels[index].chapterIndex;
                    }
                }

                foreach (var chapter in catalog.chapters)
                {
                    var card = CreateCard(cards, chapter, progress.IsChapterUnlocked(chapter.index), active == chapter.index);
                    card.anchorMin = card.anchorMax = new Vector2(.5f, 1);
                    card.anchoredPosition = new Vector2(0, -CardCenter(chapter.index));
                }
            }
            var footer = UiSkin.Label(content, "ChapterFooter", Strings.Get("moreChapters"), Vector2.zero,
                new Vector2(950, FooterHeight));
            footer.rectTransform.anchorMin = footer.rectTransform.anchorMax = new Vector2(.5f, 1);
            footer.rectTransform.anchoredPosition = new Vector2(0, -footerTop - FooterHeight * .5f);

            var scrollRange = content.rect.height - scroll.viewport.rect.height;
            if (scrollRange > 0f)
            {
                var offset = CardCenter(active) - scroll.viewport.rect.height * .5f;
                scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(offset / scrollRange);
            }
        }

        private static float CardCenter(int index) => FirstCardCenter + (index - 1) * CardPitch;

        private RectTransform CreateCard(Transform list, ChapterDefinition chapter, bool unlocked, bool active)
        {
            var card = UiSkin.Frame(list, "ChapterCard" + chapter.index, "Card/Chapter",
                Vector2.zero, new Vector2(980, CardHeight), UiSkin.Cream);
            if (active)
            {
                var border = card.gameObject.AddComponent<Outline>();
                border.effectColor = PrototypeArt.Hex("76AD3B");
                border.effectDistance = new Vector2(7, 7);
            }

            var previewAt = new Vector2(0, 43);
            var previewSize = new Vector2(940, 249);
            var approvedPreview = ArtLibrary.Find("FigmaUI/ApprovedScreens/chapter" + chapter.index + "_preview", false);
            if (approvedPreview)
            {
                var frame = UiSkin.Rect(card.transform, "PreviewFrame", previewAt, previewSize);
                frame.gameObject.AddComponent<RectMask2D>();
                var full = approvedPreview.rect.size;
                var scale = Mathf.Max(previewSize.x / full.x, previewSize.y / full.y);
                var preview = TreeMatesArt.Picture(frame, "Preview", "", Vector2.zero, full * scale);
                preview.sprite = approvedPreview;
                preview.preserveAspect = true;
            }
            else
            {
                Scenery(card.transform, "Preview", chapter.index, chapter.dayBackground, previewAt, previewSize,
                    cropOffset: chapter.index == 1 ? .12f : .085f);
            }
            if (!unlocked)
            {
                var veil = UiSkin.Rect(card.transform, "LockedPreviewVeil", previewAt, previewSize)
                    .gameObject.AddComponent<Image>();
                veil.color = new Color(1f, .97f, .88f, .33f);
                veil.raycastTarget = false;
                UiSkin.Icon(card.transform, "Lock", "Lock", new Vector2(0, 63), 142);
                var reason = UiSkin.Frame(card.transform, "LockReasonPill", "Control/LevelTitle",
                    new Vector2(0, -48), new Vector2(620, 54), UiSkin.Cream, 27);
                SizeChapterPill(reason, "LockReason", Strings.Get("chapterLock"), 34, 840);
            }

            var stars = 0;
            foreach (var level in chapter.levels)
            {
                stars += PlayerProgress.Shared.BestStars(level.levelId);
            }

            var nameWidth = 688f;
            if (active)
            {
                const float chipRight = 253f;
                var chip = UiSkin.Frame(card.transform, "ActiveChapter", "Button/Primary", new Vector2(148, -124),
                    new Vector2(204, 55), UiSkin.Green, 26);
                var width = SizeChapterPill(chip, "Label", Strings.Get("playing"), 36, 275);
                var chipLeft = chipRight - width;
                chip.rectTransform.anchoredPosition = new Vector2(chipLeft + width * .5f, -124);
                nameWidth = chipLeft - 16f + 450f;
            }
            var chapterName = UiSkin.SingleLine(card.transform, "ChapterName", Strings.ChapterTitle(chapter),
                new Vector2(-450 + nameWidth * .5f, -124), new Vector2(nameWidth, 68), 48);
            chapterName.alignment = TextAlignmentOptions.MidlineLeft;
            UiSkin.Star(card.transform, "ChapterStar", new Vector2(296, -124), 54, stars > 0);
            UiSkin.SingleLine(card.transform, "ChapterProgress", Strings.Format("starFraction", stars, chapter.levels.Length * 3),
                new Vector2(389, -124), new Vector2(126, 68), 42);
            var button = UiSkin.AttachButton(card, () =>
            {
                if (unlocked)
                {
                    ShowMap(chapter);
                }
            });
            var colors = button.colors;
            colors.disabledColor = Color.white;
            button.colors = colors;
            button.interactable = unlocked;
            if (!unlocked)
            {
                button.GetComponent<UIAudioFeedback>().SetLocked();
            }

            return card.rectTransform;
        }

        private static float SizeChapterPill(Image pill, string name, string value, int font, float maxWidth)
        {
            var size = pill.rectTransform.sizeDelta;
            var label = UiSkin.Label(pill.transform, name, value, Vector2.zero, size, font);
            size.x = Mathf.Min(maxWidth, Mathf.Max(size.x,
                UiSkin.PreferredLabelWidth(label, font) + UiSkin.PillPadding(size.y)));
            pill.rectTransform.sizeDelta = size;
            UiSkin.FitLabel(label, font, Vector2.zero, new Vector2(size.x, size.y - 6f), UiSkin.LabelFrame.Pill);
            return size.x;
        }

        private void SetPaperBackdrop()
        {
            backdrop.sprite = PrototypeArt.Shape("Square");
            backdrop.color = PrototypeArt.Hex("FFF0DA");
            backdrop.GetComponentInParent<CampaignCanvas>().Cover(backdrop);
        }

        private void ShowMap(ChapterDefinition chapter, string reveal = null)
        {
            NewPage("LevelMap");
            SetPaperBackdrop();
            var hero = chapter.index == 1 ? ArtLibrary.Find("FigmaUI/ApprovedScreens/shop_map_hero", false) : null;
            var rowHeight = hero ? 201f : MapRowHeight;
            var rows = Mathf.CeilToInt(chapter.levels.Length / (float)MapColumns);
            var scroll = CampaignLayout.VerticalScroll(page, "LevelViewport", "LevelNodes", (rows + 1) * rowHeight);
            var nodes = scroll.content;
            if (hero)
            {
                var art = TreeMatesArt.Picture(page, "ShopMapHero", "", new Vector2(0, 507), new Vector2(1080, 517));
                art.sprite = hero;
                UiSkin.Logo(page, "MapLogo", new Vector2(0, 780), new Vector2(585, 151), 84);
                var top = scroll.viewport.offsetMax;
                scroll.viewport.offsetMax = new Vector2(top.x, -745f);
            }
            var path = UiSkin.Image(nodes, "GardenPath", "Map/Path", Vector2.zero,
                new Vector2(nodes.rect.width, rows * rowHeight),
                UiSkin.Cream);
            if (!TreeMatesArt.LoadCampaignSprite("Map/Path"))
            {
                path.sprite = CampaignArt.Path;
                path.color = Color.white;
            }
            Header(Strings.ChapterTitle(chapter), ShowChapters);
            if (hero && page.Find("ChapterTopBar") is RectTransform header)
            {
                header.anchoredPosition = Vector2.down * 663f;
            }
            using (var progress = new LevelProgressService(catalog, null))
            {
                var current = Array.FindIndex(chapter.levels, level => PlayerProgress.Shared.BestStars(level.levelId) == 0);
                for (var i = 0; i < chapter.levels.Length; i++)
                {
                    var level = chapter.levels[i];
                    var unlocked = progress.IsUnlocked(Array.IndexOf(catalog.levels, level));
                    CreatePot(nodes, level, i, unlocked, i == current && unlocked, level.levelId == reveal, rowHeight);
                }
            }
        }

        private void CreatePot(RectTransform nodes, LevelDefinition level, int index, bool unlocked, bool active,
            bool reveal, float rowHeight)
        {
            var row = index / MapColumns;
            var column = row % 2 == 0 ? index % MapColumns : MapColumns - 1 - index % MapColumns;
            var size = level.kind == LevelKind.Challenge ? 196f : 170f;
            var at = new Vector2(((column + .5f) / MapColumns - .5f) * nodes.rect.width,
                nodes.rect.height * .5f - (row + .77f) * rowHeight);
            if (active)
            {
                UiSkin.Image(nodes, "CurrentOutline", "Map/CurrentOutline", at + Vector2.down * 13,
                    new Vector2(size * .98f, size * 1.02f), UiSkin.Gold, "Ring");
            }
            var pot = UiSkin.Icon(nodes, "LevelPot" + level.levelIndex, unlocked ? "Pot" : "LockedPot", at, size);
            if (ArtLibrary.Find("Pots/empty"))
            {
                var sprout = UiSkin.Icon(pot.transform, "Sprout", "Seed", Vector2.up * (size * .32f), size * .46f);
                sprout.color = pot.color;
            }
            if (active)
            {
                var arrow = UiSkin.Icon(pot.transform, "CurrentArrow", "Arrow", new Vector2(0, 128), 75);
                if (reveal)
                {
                    UiFeedbackPulse.Play(arrow.transform);
                    GameAudio.Instance?.Play(AudioEvents.U_unlock);
                }
            }
            UiSkin.SingleLine(pot.transform, "Number", level.levelIndex.ToString(), new Vector2(0, -44),
                new Vector2(120, 88), 57).color = UiSkin.Cream;
            if (!unlocked)
            {
                UiSkin.Icon(pot.transform, "Lock", "Lock", new Vector2(66, -53), 62);
            }
            var stars = PlayerProgress.Shared.BestStars(level.levelId);
            for (var i = 0; i < stars; i++)
            {
                UiSkin.Star(pot.transform, "Star" + i, new Vector2(i * 46 - (stars - 1) * 23, 97), 48, true);
            }
            if (level.IsNight)
            {
                UiSkin.Icon(pot.transform, "Moon", "Moon", new Vector2(-67, 47), 48);
            }
            if (level.kind == LevelKind.Challenge)
            {
                UiSkin.Icon(pot.transform, "Crown", "Crown", new Vector2(53, 65), 66);
            }

            var button = UiSkin.AttachButton(pot, () =>
            {
                if (unlocked)
                {
                    GameSession.RequestLevel(level.levelId);
                    CampaignTransition.Load(GameSession.GameplayScene);
                }
            });
            button.interactable = unlocked;
            if (!unlocked)
            {
                button.GetComponent<UIAudioFeedback>().SetLocked();
            }
        }

        internal static Image CoverScenery(Transform parent, string name, int chapter, Color tint)
        {
            var image = TreeMatesArt.Picture(parent, name, "", Vector2.zero, Vector2.zero);
            SetCoverSprite(image, chapter, tint);
            return image;
        }

        private static Sprite ScenerySprite(int chapter, Color tint) =>
            ArtLibrary.Background(chapter) ?? TreeMatesArt.LoadCampaignSprite("Background/Chapter" + chapter) ??
            CampaignArt.Scene(chapter, tint);

        private static void SetCoverSprite(Image image, int chapter, Color tint)
        {
            image.sprite = ScenerySprite(chapter, tint);
            image.GetComponentInParent<CampaignCanvas>().Cover(image);
        }

        internal static Image Scenery(Transform parent, string name, int chapter, Color tint, Vector2 at, Vector2 size,
            float cropOffset = 0f)
        {
            var image = TreeMatesArt.Picture(parent, name, "", at, size);
            var approved = ArtLibrary.Background(chapter);
            image.sprite = ScenerySprite(chapter, tint);
            if (approved && size.x > size.y)
            {
                // Chapter thumbnails show the scenery above the gameplay floor.
                image.gameObject.AddComponent<RectMask2D>();
                var previewHeight = size.x * approved.rect.height / approved.rect.width;
                var preview = TreeMatesArt.Picture(image.transform, "SceneryCrop", "",
                    Vector2.up * (previewHeight * cropOffset - (previewHeight - size.y) * .5f), new Vector2(size.x, previewHeight));
                preview.sprite = approved;
                image.color = new Color(1f, 1f, 1f, 0f);
                return preview;
            }
            return image;
        }
    }
}
