using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace TreeMates
{
    internal static class CampaignMetaUI
    {
        private static bool AdsEnabled => PlayerProgress.AdsEnabled;
        private static Color Paper => UiSkin.Paper;
        private static readonly string[] ModelKeys = { "modelBud", "modelBloom", "modelCrown" };
        private static readonly string[] EffectKeys = { "effectHeart", "effectPetal", "effectRainbow" };
        private static readonly string[] JournalEntryKeys =
            { "journalEntry1", "journalEntry2", "journalEntry3", "journalEntry4", "journalEntry5" };

        internal static GameObject NotificationDot(Transform parent)
        {
            var dot = UiSkin.Frame(parent, "NewDot", "Control/Badge", new Vector2(87, 87), Vector2.one * 40,
                UiSkin.Pink).gameObject;
            dot.SetActive(false);
            return dot;
        }

        internal static void SetNotification(GameObject dot, bool visible)
        {
            var wasVisible = dot.activeSelf;
            dot.SetActive(visible);
            if (visible && !wasVisible)
            {
                UiFeedbackPulse.Play(dot.transform);
            }
        }

        internal static UiPopup Settings(RectTransform root, Action beforeReset)
        {
            var tuning = GameTuning.Current;
            var popup = UiPopup.Open(root, "AudioSettingsPanel", Strings.Get("settings"), UiSkin.Orange,
                tuning.settingsPopupHeight,
                closable: true, titleFont: 82);
            popup.Body.Find("Close").name = "CloseSettingsButton";
            var profile = PlayerProgress.Shared;
            var audio = GameAudio.EnsureInitialized();
            var rows = new[] { "musicVolume", "effectsVolume", "plantVoice", "vibration", "language", "colorShapes", "masterVolume" };
            var icons = new[] { "Icons/music", "Icons/sound", "Icons/seed", "Icons/vibrate", "Icons/language", "Icons/theme", "Icons/sound" };
            // Hàng Âm lượng tổng đứng đầu bảng; các hàng khác xếp xuống dưới theo thứ tự.
            var order = new[] { 1, 2, 3, 4, 5, 6, 0 };
            for (var i = 0; i < rows.Length; i++)
            {
                var row = UiSkin.Frame(popup.Body, rows[i] + "Row", "Card/Meta", new Vector2(0, tuning.settingsRowTop - order[i] * tuning.settingsRowStep),
                    new Vector2(804, 113), Paper).transform;
                Art(row, "Icon", icons[i], new Vector2(-341, 0), Vector2.one * 73);
                var label = UiSkin.SingleLine(row, "Name", Strings.Get(rows[i]), new Vector2(-68, 0),
                    new Vector2(432, 96), 57);
                label.alignment = TMPro.TextAlignmentOptions.Left;
                switch (i)
                {
                    case 0:
                        UiSkin.Slider(row, "MusicSlider", new Vector2(225, 0), profile.settings.musicVolume, value =>
                        {
                            if (audio)
                            {
                                audio.SetMusicVolume(value);
                            }
                            else
                            {
                                profile.settings.musicVolume = value;
                                profile.Save();
                            }
                        }, 315);
                        break;
                    case 1:
                        UiSkin.Slider(row, "EffectsSlider", new Vector2(225, 0), profile.settings.effectsVolume, value =>
                        {
                            if (audio)
                            {
                                audio.SetEffectsVolume(value);
                            }
                            else
                            {
                                profile.settings.effectsVolume = value;
                                profile.Save();
                            }
                        }, 315);
                        break;
                    case 2:
                        UiSkin.Toggle(row, "PlantVoiceToggle", new Vector2(299, 0), profile.settings.plantVoice, value =>
                        {
                            profile.settings.plantVoice = value;
                            profile.Save();
                            if (audio)
                            {
                                audio.RefreshMix();
                            }
                        });
                        break;
                    case 3:
                        UiSkin.Toggle(row, "VibrationToggle", new Vector2(299, 0), profile.settings.vibration, value =>
                        {
                            profile.settings.vibration = value;
                            profile.Save();
                        });
                        break;
                    case 4:
                        var language = UiSkin.Frame(row, "LanguagePill", "Control/LevelTitle", new Vector2(225, 0),
                            new Vector2(315, 82), UiSkin.Cream);
                        UiSkin.FramedLabel(language.transform, "Label", Strings.Get("vietnamese"), Vector2.zero,
                            new Vector2(315, 74), 54);
                        break;
                    case 5:
                        UiSkin.Toggle(row, "ColorShapesToggle", new Vector2(299, 0), profile.settings.colorShapes, value =>
                        {
                            profile.settings.colorShapes = value;
                            profile.Save();
                        });
                        break;
                    case 6:
                        UiSkin.Slider(row, "MasterSlider", new Vector2(225, 0), profile.settings.masterVolume, value =>
                        {
                            if (audio)
                            {
                                audio.SetMasterVolume(value);
                            }
                            else
                            {
                                profile.settings.masterVolume = value;
                                profile.Save();
                            }
                        }, 315);
                        break;
                }
            }

            Button(popup.Body, "ResetProfileButton", "resetProfile", 0, tuning.settingsResetY, 690, 125, UiSkin.Pink,
                () => ConfirmReset(root, beforeReset), "Restart", font: 66);
            Button(popup.Body, "SettingsHelpButton", "howToPlay", -182, tuning.settingsHelpY, 344,
                CampaignLayout.TouchSize, UiSkin.Cream, () => Help(root));
            Button(popup.Body, "AboutButton", "aboutTitle", 182, tuning.settingsHelpY, 344,
                CampaignLayout.TouchSize, UiSkin.Cream, () => About(root));
            return popup;
        }

        private static void About(RectTransform root)
        {
            var popup = UiPopup.Open(root, "AboutPopup", Strings.Get("aboutTitle"), UiSkin.Gold, 1120, closable: true);
            var scroll = CampaignLayout.VerticalScroll((RectTransform)popup.Body, "CreditsViewport", "CreditsContent", 0);
            var content = scroll.content;
            var width = scroll.viewport.rect.width;
            var title = UiSkin.SingleLine(content, "GameName", Strings.Get("gameTitle"), Vector2.zero,
                new Vector2(width, CampaignLayout.TouchSize), 64);
            CampaignLayout.Anchor(title.rectTransform, new Vector2(.5f, 1f), Vector2.down * CampaignLayout.TouchSize * .5f);

            var keys = new[] { "aboutMusic", "aboutSound", "aboutTechnology" };
            var top = CampaignLayout.TouchSize + CampaignLayout.Gap;
            for (var i = 0; i < keys.Length; i++)
            {
                var row = UiSkin.Frame(content, "Credit" + i, "Card/Meta", Vector2.zero, Vector2.zero, Paper);
                var label = UiSkin.Paragraph(row.transform, "Label", Strings.Get(keys[i]), Vector2.zero,
                    new Vector2(width - 2 * CampaignLayout.Margin, 0));
                var measured = label.GetPreferredValues(label.text, label.rectTransform.rect.width, Mathf.Infinity).y;
                var height = Mathf.Max(CampaignLayout.TouchSize, measured + 2 * CampaignLayout.Gap);
                row.rectTransform.sizeDelta = new Vector2(width, height);
                label.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height - 2 * CampaignLayout.Gap);
                CampaignLayout.Anchor(row.rectTransform, new Vector2(.5f, 1f), Vector2.down * (top + height * .5f));
                top += height + CampaignLayout.Gap;
            }
            content.sizeDelta = new Vector2(width, top);
        }

        private static void ConfirmReset(RectTransform root, Action beforeReset)
        {
            var popup = UiPopup.Open(root, "ResetProfilePopup", Strings.Get("resetProfileTitle"), UiSkin.Pink, 840);
            Art(popup.Body, "Pot", "Pots/empty", new Vector2(0, 79), Vector2.one * 218);
            Plant(popup.Body, PlantColor.Purple, 1, new Vector2(0, 198), 288, "sad");
            UiSkin.Paragraph(popup.Body, "Warning", Strings.Get("resetProfileWarning"), new Vector2(0, -106),
                new Vector2(748, 175), 45);
            Button(popup.Body, "KeepProfileButton", "keepProfile", -202, -307, 390, 122, UiSkin.Green, popup.Close);
            Button(popup.Body, "ConfirmResetButton", "resetProfile", 202, -307, 390, 122, UiSkin.Pink, () =>
            {
                beforeReset?.Invoke();
                // Đặt lại = một người chơi mới: ghi mốc cuối cho người cũ rồi bỏ mã người chơi cũ.
                Telemetry.OnProfileReset();
                PlayerProgress.Shared.ResetAll();
                GameSession.ConsumeRequestedLevel();
                GameAudio.Instance?.RefreshMix();
                CampaignTransition.Load(GameSession.SplashScene);
            });
        }

        internal static UiPopup Shop(RectTransform root, Action changed = null, Action closed = null)
        {
            var popup = Page(root, "ShopPage", "shop", closed);
            var progress = PlayerProgress.Shared;
            var seeds = StartScreenUI.SeedCounter(popup.Body, new Vector2(349, 819), progress.seeds, width: 246, height: 82);
            var stall = ArtLibrary.Find("FigmaUI/ApprovedScreens/shop_stall", false);
            if (stall)
            {
                var artwork = TreeMatesArt.Picture(popup.Body, "ShopScenery", "", new Vector2(0, 451),
                    new Vector2(1016, 610));
                artwork.sprite = stall;
            }
            else
            {
                ChapterSelectUI.Scenery(popup.Body, "ShopScenery", 2, UiSkin.Cream,
                    new Vector2(0, 465), new Vector2(976, 550));
                Art(popup.Body, "ChuMa", "Characters/chu_ma", new Vector2(0, 421), new Vector2(440, 390));
            }

            UiSkin.SingleLine(popup.Body, "ItemsHeading", Strings.Get("shopItems"), new Vector2(0, 68), new Vector2(820, 92), 69);
            Item(true, -242);
            Item(false, 242);
            UiSkin.SingleLine(popup.Body, "BundleHeading", Strings.Get("shopSpecial"), new Vector2(0, -466), new Vector2(820, 72), 69);
            var bundle = UiSkin.Frame(popup.Body, "BundleCard", "Card/Meta", new Vector2(0, -604),
                new Vector2(948, 190), Paper).transform;
            UiSkin.Icon(bundle, "Bag", "Bag", new Vector2(-350, 0), 160);
            UiSkin.Paragraph(bundle, "BundleName", Strings.Get("shopBundle"), new Vector2(-52, 0), new Vector2(420, 166), 48);
            Button(bundle, "BuyBundleButton", "comingSoon", 310, 0, 290, 106, UiSkin.Orange,
                () => { }, font: 66).interactable = false;
            return popup;

            void Item(bool hint, float x)
            {
                var key = hint ? "hint" : "addMoves";
                var price = hint ? PlayerProgress.HintPrice : PlayerProgress.ExtraMovesPrice;
                var card = UiSkin.Frame(popup.Body, key + "Card", "Card/Meta", new Vector2(x, -180),
                    new Vector2(455, 465), Paper).transform;
                var tuning = GameTuning.Current;
                var icon = UiSkin.Icon(card, "Item", hint ? "Hint" : "Moves", new Vector2(0, 99), 207);
                // GDD 7.2: the red badge on the picture is how many the player owns.
                var badge = UiSkin.Badge(icon.transform);
                ((RectTransform)badge.transform.parent).anchoredPosition = tuning.shopBadgeOffset;
                var flying = 0;
                ShowOwned();
                UiSkin.SingleLine(card, "ItemName", Strings.Get(key), new Vector2(0, -43), new Vector2(402, 94), 69);
                Button buy = null;
                buy = UiSkin.Button(card, hint ? "BuyHintButton" : "BuyMovesButton", price.ToString(),
                    new Vector2(0, -136), new Vector2(302, 120), UiSkin.Green, () =>
                    {
                        if (!progress.BuyItem(hint))
                        {
                            MissingSeeds(root, hint);
                            return;
                        }

                        seeds.text = progress.seeds.ToString();
                        changed?.Invoke();
                        buy.interactable = false;
                        // The bought item hops out of the buy button and flies up into the picture; the badge
                        // counts it when it lands.
                        flying++;
                        ShowOwned();
                        var flight = UiFlight.Single(hint ? "Hint" : "Moves", buy.transform.position, icon.transform,
                            (RectTransform)badge.transform.parent, 0f, hint ? 1f : -1f, () =>
                            {
                                flying = Mathf.Max(0, flying - 1);
                                ShowOwned();
                            }, hint ? null : Strings.Format("plusNumber", PlayerProgress.ExtraMovesAmount));
                        popup.StartCoroutine(UiFlight.Play((RectTransform)popup.Body,
                            new System.Collections.Generic.List<UiFlight.Item> { flight }, false, null, () =>
                            {
                                if (buy)
                                {
                                    buy.interactable = true;
                                }
                            }));
                    }, 67, trailingSpace: 0, icon: "Seed");

                void ShowOwned() => GardenHUD.ShowBadge(badge, Mathf.Max(0, (hint ? progress.hints : progress.extraMoves) - flying));

                if (AdsEnabled)
                {
                    Button(card, key + "AdButton", "shopOrAd", 0, -201, 388, 62, UiSkin.Cream,
                        () => StartScreenUI.ComingSoon(root));
                }
            }
        }

        internal static UiPopup MissingSeeds(RectTransform root, bool hint, Action dismissed = null)
        {
            var popup = UiPopup.Open(root, "NotEnoughSeedsPopup", Strings.Get("notEnoughSeeds"), UiSkin.Gold,
                800, dismissed, true);
            if (!ArtLibrary.PlaceApprovedArtwork(popup.Body, "SeedBag", "UI14_insufficient_seed_bag",
                Vector2.up * 163, new Vector2(330, 270)))
            {
                UiSkin.Icon(popup.Body, "SeedBag", "Bag", new Vector2(0, 163), 270);
            }
            UiSkin.Paragraph(popup.Body, "MissingSeedsMessage", Strings.Format("needSeedsFor",
                    hint ? PlayerProgress.HintPrice : PlayerProgress.ExtraMovesPrice, Strings.Get(hint ? "hint" : "addMoves")),
                new Vector2(0, -39), new Vector2(714, 150), 48);
            if (AdsEnabled)
            {
                Button(popup.Body, "AdButton", "watchAd", 0, -158, 650, 110, UiSkin.Green,
                    () => StartScreenUI.ComingSoon(root));
            }
            Button(popup.Body, "LaterButton", "later", 0, -278, 650, 133, UiSkin.Cream, () =>
            {
                popup.Close();
                dismissed?.Invoke();
            });
            return popup;
        }

        internal static UiPopup Help(RectTransform root, Action closed = null)
        {
            var popup = FullPopup(root, "HowToPlayPage", "howToPlay", UiSkin.Green, closed, titleFont: 82);
            // GDD 4 / S24: wishes are shown with pictures only; tapping a row opens its met / not met example cards.
            var wishes = new[]
            {
                new PlantNeed { type = PlantNeedType.Soil, soil = SoilState.Wet },
                new PlantNeed { type = PlantNeedType.Soil, soil = SoilState.Dry },
                new PlantNeed { type = PlantNeedType.Light, light = LightState.Lit },
                new PlantNeed { type = PlantNeedType.Near, color = PlantColor.Red },
                new PlantNeed { type = PlantNeedType.Avoid, color = PlantColor.Red },
                new PlantNeed { type = PlantNeedType.Position, position = PositionNeed.Edge }
            };
            const float iconX = -60f;
            for (var i = 0; i <= wishes.Length; i++)
            {
                var frame = UiSkin.Frame(popup.Body, "HelpRow" + i, "Card/Meta", new Vector2(0, 691 - i * 197),
                    new Vector2(912, 154), Paper);
                var row = frame.transform;
                if (i == wishes.Length)
                {
                    var faces = new[] { "waiting", "happy", "sad", "cry" };
                    var colors = new[] { PlantColor.Orange, PlantColor.Red, PlantColor.Blue, PlantColor.Purple };
                    for (var j = 0; j < faces.Length; j++)
                    {
                        var example = Plant(row, colors[j], 1, new Vector2(-400 + j * 84, 0), 84, faces[j]);
                        example.name = "Example" + j;
                    }

                    var label = UiSkin.SingleLine(row, "Description", Strings.Get("helpMood"), new Vector2(205, 0),
                        new Vector2(480, 110), 62);
                    label.alignment = TMPro.TextAlignmentOptions.Left;
                    break;
                }

                var wish = wishes[i];
                switch (wish.type)
                {
                    case PlantNeedType.Position:
                        WishExampleArt.GlowPot(row, "PositionExample", new Vector2(iconX, 0), 125f, true);
                        break;
                    case PlantNeedType.Near:
                    case PlantNeedType.Avoid:
                        RelationshipIcon.Ui(row, "Example0", wish.type, wish.color, new Vector2(iconX, 0), 132);
                        break;
                    case PlantNeedType.Light:
                        WishExampleArt.LightIcon(row, "Example0", true, new Vector2(iconX - 70, 0), 128);
                        WishExampleArt.LightIcon(row, "Example1", false, new Vector2(iconX + 70, 0), 128);
                        break;
                    case PlantNeedType.Soil:
                        WishExampleArt.SoilIcon(row, "Example0", wish.soil, new Vector2(iconX, 0), 140);
                        break;
                }

                Art(row, "ShowExample", "Icons/play", new Vector2(370, 0), Vector2.one * 78);
                UiSkin.AttachButton(frame, () => WishExampleArt.Open(root, PlantColor.Yellow, wish));
            }

            UiSkin.SingleLine(popup.Body, "HelpGoal", Strings.Get("helpGoal"), new Vector2(0, -635), new Vector2(894, 94), 70);
            Button(popup.Body, "HelpDoneButton", "understood", 0, -779, 600, 132, UiSkin.Green, () =>
            {
                popup.Back();
                closed?.Invoke();
            }, font: 66);
            return popup;
        }

        internal static UiPopup PlantBook(RectTransform root, Action seen = null, Action closed = null)
        {
            var popup = FullPopup(root, "PlantBookPage", "plantBook", UiSkin.Orange, closed);
            var progress = PlayerProgress.Shared;
            progress.MarkAppearancesSeen();
            seen?.Invoke();
            var color = PlantColor.Red;
            RectTransform content = null;
            Draw(false);
            return popup;

            void Draw(bool previewEffect)
            {
                if (content)
                {
                    GameAudio.Instance?.Play(AudioEvents.U_page);
                    content.gameObject.SetActive(false);
                    UnityEngine.Object.Destroy(content.gameObject);
                }
                content = UiSkin.Rect(popup.Body, "BookContent", Vector2.zero, new Vector2(1000, 1680));
                var appearance = progress.appearances[(int)color];
                var highest = progress.UnlockedAppearanceTier;
                var model = Mathf.Clamp(appearance.model, 1, highest);
                var effect = Mathf.Clamp(appearance.effect, 1, highest);
                for (var i = 0; i < progress.appearances.Length; i++)
                {
                    var tabColor = (PlantColor)i;
                    var tab = UiSkin.Frame(content, "ColorTab" + i, tabColor == color ? "Button/Primary" : "Button/Circle",
                        new Vector2(-368 + i * 184, 681), Vector2.one * 152, UiSkin.Cream);
                    Plant(tab.transform, tabColor, 1, Vector2.zero, 118, "happy");
                    UiSkin.AttachButton(tab, () =>
                    {
                        color = tabColor;
                        Draw(false);
                    });
                }
                var preview = UiSkin.Rect(content, "PlantPreview", new Vector2(0, 352), new Vector2(500, 410));
                Art(preview, "Pot", "Pots/empty", new Vector2(0, -103), Vector2.one * 266);
                var plant = Plant(preview, color, model, new Vector2(0, 61), 330, previewEffect ? "cheer" : "happy");
                if (previewEffect)
                {
                    popup.StartCoroutine(PreviewEffect(preview, plant, effect));
                }
                DrawRow(false, 40, -128, model);
                DrawRow(true, -290, -459, effect);
                Button(content, "MyShopButton", "myShopTitle", 0, -695, 520, CampaignLayout.TouchSize,
                    UiSkin.Cream, () => MyShop(root), "Shop");

                void DrawRow(bool effects, float headingY, float tileY, int selected)
                {
                    var heading = UiSkin.Frame(content, effects ? "EffectsHeading" : "ModelsHeading", "Card/ActiveChip",
                        new Vector2(-228, headingY), new Vector2(475, 89), Paper);
                    UiSkin.FramedLabel(heading.transform, "Label", Strings.Get(effects ? "bookEffects" : "bookModels"),
                        Vector2.zero, new Vector2(465, 75), 48);
                    for (var index = 0; index < 3; index++)
                    {
                        var tier = index + 1;
                        var locked = tier > highest;
                        var active = tier == selected;
                        var tile = UiSkin.Frame(content, (effects ? "EffectTile" : "ModelTile") + tier,
                            locked ? "Card/ChapterLocked" : "Card/Meta",
                            new Vector2((index - 1) * 306, tileY), new Vector2(285, 245), UiSkin.Cream);
                        if (active)
                        {
                            var outline = tile.gameObject.AddComponent<Outline>();
                            outline.effectColor = PrototypeArt.Hex("85BA43");
                            outline.effectDistance = new Vector2(5, 5);
                        }
                        var icon = effects
                            ? Art(tile.transform, "Effect", ArtLibrary.EffectPath(tier), new Vector2(0, 34), Vector2.one * 135)
                            : Plant(tile.transform, color, tier, new Vector2(0, 34), 145, "happy");
                        if (locked)
                        {
                            icon.color = new Color(.65f, .65f, .65f);
                        }
                        if (locked || active)
                        {
                            Art(tile.transform, "Status", locked ? "Icons/lock" : "Icons/check",
                                new Vector2(100, 79), Vector2.one * 52);
                        }
                        var key = (effects ? EffectKeys : ModelKeys)[index];
                        UiSkin.SingleLine(tile.transform, "TileName",
                            locked ? Strings.Format("bookLocked", index * 2) : Strings.Get(key),
                            new Vector2(0, -76), new Vector2(249, 54), 42);
                        if (!locked)
                        {
                            UiSkin.AttachButton(tile, () =>
                            {
                                if (effects)
                                {
                                    appearance.effect = tier;
                                }
                                else
                                {
                                    appearance.model = tier;
                                }
                                progress.Save();
                                Draw(effects);
                            });
                        }
                    }
                }
            }
        }

        private static void MyShop(RectTransform root)
        {
            var popup = FullPopup(root, "MyShopPage", "myShopTitle", UiSkin.Green);
            var progress = PlayerProgress.Shared;
            ChapterSelectUI.Scenery(popup.Body, "ShopPreview", 1, UiSkin.Cream,
                new Vector2(0, 380), new Vector2(904, 576));
            UiSkin.SingleLine(popup.Body, "MyShopHeading", Strings.Get("myShopModels"),
                new Vector2(0, -6), new Vector2(840, 96), 52);

            var width = ((RectTransform)popup.Body).rect.width - 2 * CampaignLayout.Margin;
            var shelf = UiSkin.Rect(popup.Body, "CurrentModels", Vector2.down * 288, new Vector2(width, 352));
            var tier = progress.UnlockedAppearanceTier;
            for (var i = 0; i < progress.appearances.Length; i++)
            {
                var tile = UiSkin.Frame(shelf, "OwnedPlant" + i, "Card/Meta", Vector2.zero,
                    new Vector2(160, 240), Paper);
                CampaignLayout.SpaceEvenly(tile.rectTransform, i, progress.appearances.Length);
                Art(tile.transform, "Pot", "Pots/empty", Vector2.down * 51, Vector2.one * 116);
                Plant(tile.transform, (PlantColor)i, Mathf.Clamp(progress.appearances[i].model, 1, tier),
                    Vector2.up * 22, 138, "happy");
            }
            Button(popup.Body, "MyShopBackToBook", "done", 0, -635, 580,
                CampaignLayout.PrimaryHeight, UiSkin.Green, popup.Back);
        }

        private static IEnumerator PreviewEffect(RectTransform preview, Image plant, int effect)
        {
            var particles = new Image[5];
            for (var i = 0; i < particles.Length; i++)
            {
                particles[i] = Art(preview, "Joy" + i, ArtLibrary.EffectPath(effect, i), Vector2.zero,
                    Vector2.one * (effect == 3 && i == 0 ? 160 : 79));
            }
            var at = plant.rectTransform.anchoredPosition;
            for (var elapsed = 0f; elapsed < 1f && preview && preview.gameObject.activeInHierarchy; elapsed += Time.unscaledDeltaTime)
            {
                plant.rectTransform.anchoredPosition = at + Vector2.up * Mathf.Sin(elapsed * Mathf.PI) * 33;
                for (var i = 0; i < particles.Length; i++)
                {
                    particles[i].rectTransform.anchoredPosition = new Vector2((i - 2) * 104 * elapsed, 144 + elapsed * (105 + i * 12));
                    particles[i].color = new Color(1, 1, 1, 1 - elapsed);
                }
                yield return null;
            }
            if (preview && preview.gameObject.activeInHierarchy)
            {
                plant.rectTransform.anchoredPosition = at;
                plant.transform.Find("Face").GetComponent<Image>().sprite = ArtLibrary.Find("Faces/happy");
                foreach (var particle in particles)
                {
                    UnityEngine.Object.Destroy(particle.gameObject);
                }
            }
        }

        internal static UiPopup NewAppearance(RectTransform root, Action next)
        {
            var popup = UiPopup.Open(root, "NewAppearancePopup", Strings.Get("newAppearance"), UiSkin.Pink, 1030);
            var tier = PlayerProgress.Shared.UnlockedAppearanceTier;
            var card = UiSkin.Frame(popup.Body, "NewModelCard", "Card/Meta", new Vector2(0, 143), new Vector2(730, 503), Paper);
            Art(card.transform, "Pot", "Pots/empty", new Vector2(0, -94), Vector2.one * 305);
            Plant(card.transform, PlantColor.Red, tier, new Vector2(0, 60), 348, "cheer");
            Art(card.transform, "Unlocked", "Icons/unlock", new Vector2(264, 154), Vector2.one * 122);
            UiSkin.SingleLine(popup.Body, "NewModelName", Strings.Get(ModelKeys[tier - 1]), new Vector2(0, -157),
                new Vector2(760, 100), 63);
            Button(popup.Body, "ViewNewAppearanceButton", "viewAppearance", -195, -352, 356, 133, UiSkin.Green, () =>
            {
                popup.Close();
                PlantBook(root, closed: next);
            });
            Button(popup.Body, "LaterAppearanceButton", "later", 195, -352, 356, 133, UiSkin.Cream, () =>
            {
                popup.Close();
                next();
            });
            return popup;
        }

        internal static UiPopup Achievements(RectTransform root)
        {
            var popup = FullPopup(root, "AchievementsPage", "achievements", UiSkin.Gold, titleFont: 82);
            var catalog = Resources.Load<LevelCatalog>("GameCatalog");
            if (!catalog)
            {
                UiSkin.Paragraph(popup.Body, "UnavailableStats", Strings.Get("uiCatalogUnavailable"),
                    Vector2.zero, new Vector2(760, 200)).color = UiSkin.DangerInk;
                return popup;
            }

            var progress = PlayerProgress.Shared;
            var total = 0;
            using (var levels = new LevelProgressService(catalog, null))
            {
                for (var i = 0; i < catalog.chapters.Length; i++)
                {
                    var chapter = catalog.chapters[i];
                    var stars = 0;
                    foreach (var level in chapter.levels)
                    {
                        stars += progress.BestStars(level.levelId);
                    }
                    total += stars;
                    var unlocked = levels.IsChapterUnlockedByProgress(chapter.index);
                    var row = UiSkin.Frame(popup.Body, "AchievementChapter" + chapter.index,
                        unlocked ? "Card/Meta" : "Card/ChapterLocked", new Vector2(0, 301 - i * 211),
                        new Vector2(905, 186), Paper).transform;
                    Art(row, "ChapterIcon", unlocked ? "Icons/seed" : "Icons/lock", new Vector2(-350, 0), Vector2.one * 120);
                    UiSkin.SingleLine(row, "ChapterName", Strings.ChapterTitle(chapter),
                        new Vector2(-73, 41), new Vector2(383, 77), 49);
                    Art(row, "Star", unlocked ? "Icons/star_full" : "Icons/star_empty", new Vector2(188, 45), Vector2.one * 57);
                    UiSkin.SingleLine(row, "ChapterStars", Strings.Format("chapterStarCount", stars, chapter.levels.Length * 3),
                        new Vector2(334, 45), new Vector2(209, 98), 65);
                    ProgressBar(row, new Vector2(65, -40), new Vector2(661, 47), stars / (3f * chapter.levels.Length), unlocked);
                }
            }
            var summary = UiSkin.Frame(popup.Body, "TotalStarsCard", "Control/LevelTitle", new Vector2(0, 574),
                new Vector2(902, 190), Paper).transform;
            Art(summary, "Star", "Icons/star_full", new Vector2(40, 0), Vector2.one * 93);
            UiSkin.SingleLine(summary, "TotalTitle", Strings.Get("totalStars"), new Vector2(-199, 0), new Vector2(409, 138), 81);
            UiSkin.SingleLine(summary, "TotalStars", Strings.Format("totalStarCount", total, catalog.levels.Length * 3),
                new Vector2(262, 0), new Vector2(280, 138), 81);
            var footer = UiSkin.Frame(popup.Body, "HintlessCard", "Control/LevelTitle", new Vector2(0, -748),
                new Vector2(899, 100), UiSkin.Cream);
            UiSkin.FramedLabel(footer.transform, "Label", Strings.Format("winsWithoutHint", progress.WinsWithoutHint),
                Vector2.zero, new Vector2(899, 87), 60);
            return popup;
        }

        private static void ProgressBar(Transform parent, Vector2 at, Vector2 size, float fraction, bool unlocked)
        {
            var track = Art(parent, "ProgressTrack", "Widgets/progress_empty", at, size);
            track.type = track.sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            if (!unlocked)
            {
                track.color = new Color(.7f, .7f, .7f);
            }
            if (fraction <= 0)
            {
                return;
            }
            var width = size.x * Mathf.Clamp01(fraction);
            var fill = TreeMatesArt.Picture(track.transform, "ProgressFill", "",
                Vector2.left * ((size.x - width) * .5f), new Vector2(width, size.y));
            fill.sprite = ArtLibrary.ProgressFill();
            fill.type = fill.sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            if (fraction >= 1)
            {
                Art(track.transform, "Complete", "Icons/check", new Vector2(size.x * .5f - 12, 0), Vector2.one * 60);
            }
        }

        internal static UiPopup Journal(RectTransform root, Action changed = null)
        {
            var popup = Page(root, "JournalPage", "journal");
            var progress = PlayerProgress.Shared;
            var chapterNames = new[] { "chapterShop", "chapterGarden", "chapterBalcony", "chapterMarket", "chapterGreenhouse" };
            var page = progress.unlockedJournalPages.Find(pageNumber => !progress.readJournalPages.Contains(pageNumber));
            if (page == 0)
            {
                page = progress.unlockedJournalPages.Count > 0 ? Mathf.Max(progress.unlockedJournalPages.ToArray()) : 1;
            }
            RectTransform content = null;
            Draw(page);
            return popup;

            void Draw(int number)
            {
                if (content)
                {
                    GameAudio.Instance?.Play(AudioEvents.U_page);
                    content.gameObject.SetActive(false);
                    UnityEngine.Object.Destroy(content.gameObject);
                }

                progress.ReadJournalPage(number);
                changed?.Invoke();
                content = UiSkin.Rect(popup.Body, "JournalContent", Vector2.zero, new Vector2(1030, 1550));
                var cover = Art(content, "SpiralBook", "Widgets/journal",
                    new Vector2(0, 138), new Vector2(1020, 1150));
                cover.preserveAspect = false;
                var paper = UiSkin.Frame(content, "PagePaper", "Card/Meta", new Vector2(0, 122),
                    new Vector2(802, 1050), Paper).transform;
                var unlocked = progress.unlockedJournalPages.Contains(number);
                UiSkin.SingleLine(paper, "PageHeading", Strings.Format("journalPageTitle", number, Strings.Get(chapterNames[number - 1])),
                    new Vector2(0, 410), new Vector2(703, 104), 57);
                if (unlocked)
                {
                    var garden = number == 2 ? ArtLibrary.Find("FigmaUI/ApprovedScreens/journal_garden", false) : null;
                    var entry = UiSkin.Paragraph(paper, "Entry", Strings.Get(JournalEntryKeys[number - 1]), new Vector2(0, garden ? 176 : 120),
                        new Vector2(654, garden ? 310 : 440), 52);
                    entry.fontStyle = TMPro.FontStyles.Italic;
                    // The page box is shorter than the longest entry at 52pt; shrink instead of overflowing.
                    entry.enableAutoSizing = true;
                    entry.fontSizeMin = 38f;
                    entry.fontSizeMax = 52f;
                    entry.alignment = TMPro.TextAlignmentOptions.TopLeft;
                    if (garden)
                    {
                        var illustration = TreeMatesArt.Picture(paper, "Illustration", "",
                            new Vector2(0, -257), new Vector2(624, 445));
                        illustration.sprite = garden;
                    }
                    else
                    {
                        Art(paper, "Illustration", "Pots/empty", new Vector2(193, -288), Vector2.one * 174);
                        Art(paper, "Sprout", "Icons/seed", new Vector2(197, -202), Vector2.one * 142);
                    }
                }
                else
                {
                    Art(paper, "PageLock", "Icons/lock", new Vector2(0, 70), Vector2.one * 220);
                    if (progress.unlockedJournalPages.Count == 0)
                    {
                        UiSkin.Paragraph(paper, "EmptyJournal", Strings.Get("uiJournalEmpty"), Vector2.down * 258,
                            new Vector2(632, 104));
                    }
                    UiSkin.SingleLine(paper, "UnlockReason", Strings.Format("journalLocked", number),
                        new Vector2(0, -131), new Vector2(660, 105), 50);
                }

                var left = Arrow(content, "PreviousJournalPage", new Vector2(-414, 34), () => Draw(number - 1));
                left.interactable = number > 1;
                var right = Arrow(content, "NextJournalPage", new Vector2(414, 34), () => Draw(number + 1), true);
                right.interactable = number < 5;
                for (var i = 1; i <= 5; i++)
                {
                    var destination = i;
                    var known = progress.unlockedJournalPages.Contains(i);
                    var tab = UiSkin.Frame(content, "JournalTab" + i, i == number ? "Button/Primary" : "Button/Circle",
                        new Vector2((i - 3) * 150, -646), Vector2.one * 120, UiSkin.Cream);
                    UiSkin.FramedLabel(tab.transform, "Label", i.ToString(), new Vector2(0, known ? 0 : 24),
                        new Vector2(150, tab.rectTransform.rect.height * .5f), 59, UiSkin.LabelFrame.Circle);
                    if (!known)
                    {
                        tab.color = UiSkin.Gray;
                        Art(tab.transform, "Lock", "Icons/lock", new Vector2(0, -37), Vector2.one * 48);
                    }
                    UiSkin.AttachButton(tab, () => Draw(destination));
                }
            }
        }

        private static UiPopup FullPopup(RectTransform root, string name, string key, Color title, Action closed = null,
            int titleFont = 64) =>
            UiPopup.Open(root, name, Strings.Get(key), title, 1700, closed, true, 990, titleFont);

        private static UiPopup Page(RectTransform root, string name, string key, Action closed = null)
        {
            var popup = UiPopup.Open(root, name, Strings.Get(key), Paper, 1800, width: 1040);
            popup.Body.Find("TitleStrip").gameObject.SetActive(false);
            var shop = key == "shop";
            var width = shop ? 470 : 718;
            var header = UiSkin.Frame(popup.Body, "PageTitlePill", "Control/LevelTitle",
                new Vector2(shop ? -40 : 45, 820), new Vector2(width, 105), UiSkin.Cream);
            UiSkin.FramedLabel(header.transform, "Label", Strings.Get(key), Vector2.zero, new Vector2(width, 94), shop ? 81 : 63);
            Arrow(popup.Body, "PageBack", new Vector2(-441, 820), () =>
            {
                popup.Back();
                closed?.Invoke();
            });
            return popup;
        }

        private static Button Arrow(Transform parent, string name, Vector2 at, Action click, bool right = false)
        {
            var button = StartScreenUI.IconButton(parent, name, "Back", at, click, 120);
            if (right)
            {
                button.transform.Find("Icon").localScale = new Vector3(-1, 1, 1);
            }
            return button;
        }

        private static Image Plant(Transform parent, PlantColor color, int tier, Vector2 at, float size, string faceName)
        {
            var art = ArtLibrary.Plant(color, tier, PlayerProgress.Shared.settings.colorShapes);
            var plant = TreeMatesArt.Picture(parent, "Plant", "", at, Vector2.one * size);
            plant.sprite = art;
            plant.preserveAspect = true;
            Art(plant.transform, "Face", "Faces/" + faceName, Vector2.up * (size * .024f), Vector2.one * (size * .45f));
            return plant;
        }

        private static Image Art(Transform parent, string name, string path, Vector2 at, Vector2 size)
        {
            var image = TreeMatesArt.Picture(parent, name, "", at, size);
            image.sprite = ArtLibrary.Find(path);
            image.preserveAspect = true;
            return image;
        }

        private static Button Button(Transform parent, string name, string key, float x, float y, float width,
            float height, Color fill, Action click, string icon = null, int font = 52) =>
            UiSkin.Button(parent, name, Strings.Get(key), new Vector2(x, y), new Vector2(width, height), fill, click,
                font, icon);
    }
}
