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
        private static int requestedMap;
        private RectTransform root;
        private RectTransform page;
        private Image backdrop;
        private LevelCatalog catalog;

        internal static void OpenMap(int chapter)
        {
            requestedMap = chapter;
            CampaignTransition.Load(GameSession.ChapterScene);
        }

        private void Start()
        {
            var layout = CampaignCanvas.Create("ChapterCanvas");
            root = layout.Root;
            backdrop = CoverScenery(layout.transform, "PageBackground", ArtLibrary.CurrentChapter(), UiSkin.Cream);
            backdrop.transform.SetAsFirstSibling();
            catalog = Resources.Load<LevelCatalog>("GameCatalog");
            if (!catalog)
            {
                Debug.LogError("The GameCatalog resource is missing.", this);
                return;
            }

            var chapter = requestedMap;
            requestedMap = 0;
            using (var progress = new LevelProgressService(catalog, null))
            {
                if (chapter > 0 && chapter <= catalog.chapters.Length && progress.IsChapterUnlocked(chapter))
                {
                    ShowMap(catalog.chapters[chapter - 1]);
                    return;
                }
            }
            ShowChapters();
        }

        private void Header(string title, Action back)
        {
            StartScreenUI.IconButton(page, "ChapterBackButton", "Back", new Vector2(-438, 826), back);
            var heading = UiSkin.Frame(page, "ChapterTitlePill", "Control/LevelTitle", new Vector2(-76, 826),
                new Vector2(580, 120), UiSkin.Cream, 60);
            UiSkin.FramedLabel(heading.transform, "ChapterTitle", title, Vector2.zero, new Vector2(580, 104), 56);
            StartScreenUI.SeedCounter(page, new Vector2(392, 826), PlayerProgress.Shared.seeds);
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
            SetCoverSprite(backdrop, ArtLibrary.CurrentChapter(), UiSkin.Cream);
            StartScreenUI.IconButton(page, "ChapterBackButton", "Back", new Vector2(-460, 849),
                () => CampaignTransition.Load(GameSession.StartScene));
            // GDD S03: the title sits in a cream pill so it reads over the scenery.
            var tuning = GameTuning.Current;
            var pill = UiSkin.Frame(page, "ChapterTitlePill", "Control/LevelTitle", tuning.chapterTitlePosition,
                tuning.chapterTitleSize, UiSkin.Cream, Mathf.RoundToInt(tuning.chapterTitleSize.y * .5f));
            UiSkin.FramedLabel(pill.transform, "ChapterTitle", Strings.Get("chooseChapter"), Vector2.zero,
                new Vector2(tuning.chapterTitleSize.x - tuning.chapterTitleSize.y, tuning.chapterTitleSize.y * .86f),
                tuning.chapterTitleFont);
            StartScreenUI.SeedCounter(page, new Vector2(392, 849), PlayerProgress.Shared.seeds);
            var viewport = UiSkin.Image(page, "ChapterViewport", "Viewport/Chapter", new Vector2(0, -70),
                new Vector2(1000, 1560), Color.clear);
            viewport.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            var count = catalog.chapters.Length;
            var lastCardBottom = FirstCardCenter + Mathf.Max(0, count - 1) * CardPitch + CardHeight * .5f;
            var footerTop = lastCardBottom + FooterGap;
            var content = UiSkin.Rect(viewport.transform, "ChapterList", Vector2.zero,
                new Vector2(1000, footerTop + FooterHeight + 24f));
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(.5f, 1);
            content.anchoredPosition = Vector2.zero;
            scroll.viewport = viewport.rectTransform;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 120f;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            viewport.gameObject.AddComponent<ScrollAudio>();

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

            var scrollRange = content.rect.height - viewport.rectTransform.rect.height;
            if (scrollRange > 0f)
            {
                var offset = CardCenter(active) - viewport.rectTransform.rect.height * .5f;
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
            Scenery(card.transform, "Preview", chapter.index, chapter.dayBackground, previewAt, previewSize,
                cropOffset: chapter.index == 1 ? .12f : .085f);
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

        private void ShowMap(ChapterDefinition chapter)
        {
            NewPage("LevelMap");
            SetCoverSprite(backdrop, chapter.index, chapter.dayBackground);
            var path = UiSkin.Image(page, "GardenPath", "Map/Path", new Vector2(0, -85), new Vector2(1080, 1300),
                UiSkin.Cream);
            if (!TreeMatesArt.LoadCampaignSprite("Map/Path"))
            {
                path.sprite = CampaignArt.Path;
                path.color = Color.white;
            }
            Header(Strings.ChapterTitle(chapter), ShowChapters);
            using (var progress = new LevelProgressService(catalog, null))
            {
                var current = Array.FindIndex(chapter.levels, level => PlayerProgress.Shared.BestStars(level.levelId) == 0);
                for (var i = 0; i < chapter.levels.Length; i++)
                {
                    var level = chapter.levels[i];
                    var unlocked = progress.IsUnlocked(Array.IndexOf(catalog.levels, level));
                    CreatePot(level, i, unlocked, i == current && unlocked);
                }
            }
        }

        private void CreatePot(LevelDefinition level, int index, bool unlocked, bool active)
        {
            var row = index / 4;
            var column = row % 2 == 0 ? index % 4 : 3 - index % 4;
            var size = level.kind == LevelKind.Challenge ? 196f : 170f;
            var at = new Vector2((column - 1.5f) * 198, 415 - row * 256);
            if (active)
            {
                UiSkin.Image(page, "CurrentOutline", "Map/CurrentOutline", at + Vector2.down * 13,
                    new Vector2(size * .98f, size * 1.02f), UiSkin.Gold, "Ring");
            }
            var pot = UiSkin.Icon(page, "LevelPot" + level.levelIndex, unlocked ? "Pot" : "LockedPot", at, size);
            if (ArtLibrary.Find("Pots/empty"))
            {
                var sprout = UiSkin.Icon(pot.transform, "Sprout", "Seed", Vector2.up * (size * .32f), size * .46f);
                sprout.color = pot.color;
            }
            if (active)
            {
                UiSkin.Icon(pot.transform, "CurrentArrow", "Arrow", new Vector2(0, 128), 75);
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
