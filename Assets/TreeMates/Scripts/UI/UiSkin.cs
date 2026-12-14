using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TreeMates
{
    internal static class UiSkin
    {
        internal enum LabelFrame
        {
            Rectangle,
            Pill,
            Circle
        }

        internal static readonly Color Ink = PrototypeArt.Hex("5A3E2B");
        internal static readonly Color Cream = PrototypeArt.Hex("FFF6E5");
        internal static readonly Color Green = PrototypeArt.Hex("8CCB7E");
        internal static readonly Color Orange = PrototypeArt.Hex("F6A65A");
        internal static readonly Color Pink = PrototypeArt.Hex("F4A3A8");
        internal static readonly Color Gold = PrototypeArt.Hex("F7D978");
        internal static readonly Color Gray = PrototypeArt.Hex("D5D4CB");
        internal static readonly Color Paper = PrototypeArt.Hex("FCEAD3");
        internal static readonly Color WarmTitle = PrototypeArt.Hex("F3D2A5");
        internal static readonly Color DepletedTitle = PrototypeArt.Hex("B6C8DA");
        internal static readonly Color RewardSurface = PrototypeArt.Hex("FFF0BE");
        internal static readonly Color DangerInk = PrototypeArt.Hex("A83D3F");
        internal static readonly Color ModalShade = new Color(.13f, .086f, .06f, .55f);
        private static readonly Dictionary<string, Sprite> Frames = new Dictionary<string, Sprite>();

        internal static RectTransform Rect(Transform parent, string name, Vector2 at, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            TreeMatesArt.Place(rect, at, size);
            return rect;
        }

        internal static Image Image(Transform parent, string name, string skin, Vector2 at, Vector2 size,
            Color tint, string shape = "Square")
        {
            var image = TreeMatesArt.Picture(parent, name, "", at, size);
            image.sprite = TreeMatesArt.LoadCampaignSprite(skin);
            if (!image.sprite)
            {
                image.sprite = PrototypeArt.Shape(shape);
                image.color = tint;
            }
            image.preserveAspect = image.type == UnityEngine.UI.Image.Type.Simple;
            return image;
        }

        internal static Image Frame(Transform parent, string name, string skin, Vector2 at, Vector2 size,
            Color fill, int radius = 48)
        {
            var image = TreeMatesArt.Picture(parent, name, "", at, size);
            StyleFrame(image, skin, fill, radius);
            return image;
        }

        internal static void StyleFrame(Image image, string skin, Color fill, int radius)
        {
            // Select sprites from the design handoff.
            var approved = FramePath(skin);
            image.sprite = approved == null
                ? TreeMatesArt.LoadCampaignSprite(skin) ?? FrameSprite(fill, radius)
                : ArtLibrary.Load(approved, () => TreeMatesArt.LoadCampaignSprite(skin) ?? FrameSprite(fill, radius));
            image.color = skin.StartsWith("Popup/Title/", StringComparison.Ordinal) && image.sprite.name == "title"
                ? Color.Lerp(Color.white, fill, .4f)
                : Color.white;
            image.type = image.sprite.border.sqrMagnitude > 0f ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            image.preserveAspect = image.type == UnityEngine.UI.Image.Type.Simple;
            FigmaUiArt.PrepareFrame(image, skin);
            FitFrameEnds(image);
        }

        /// <summary>
        /// A sliced frame smaller than its corners used to squash them (a round-ended pill became a pointed
        /// lens and icons poked through its outline). Shrink the corners evenly instead so ends stay round.
        /// Call again after resizing a frame.
        /// </summary>
        internal static void FitFrameEnds(Image image)
        {
            if (!image || !image.sprite || image.type != UnityEngine.UI.Image.Type.Sliced)
            {
                return;
            }
            // CampaignCanvas keeps the default 100 reference pixels per unit.
            var border = image.sprite.border * (100f / image.sprite.pixelsPerUnit);
            var size = image.rectTransform.rect.size;
            if (size.x <= 0f || size.y <= 0f)
            {
                return;
            }
            image.pixelsPerUnitMultiplier = Mathf.Max(1f, (border.y + border.w) / size.y, (border.x + border.z) / size.x);
        }

        /// <summary>
        /// GDD 11 "Ô Hạt giống": the icon sits inside the round left end, the optional "+" inside the round right
        /// end and the number between them, so nothing crosses the outline. Ratios come from GameTuning.
        /// </summary>
        internal static TMP_Text CounterContent(Image pill, string icon, string labelName, string value, bool plus,
            int font = 0)
        {
            var tuning = GameTuning.Current;
            var size = pill.rectTransform.sizeDelta;
            var iconSize = size.y * tuning.counterIconSize;
            var iconX = -size.x * .5f + size.y * tuning.counterIconInset;
            Icon(pill.transform, icon, icon, new Vector2(iconX, 0), iconSize);
            var right = size.x * .5f - size.y * .5f;
            if (plus)
            {
                var plusSize = size.y * tuning.counterPlusSize;
                var plusX = size.x * .5f - size.y * tuning.counterPlusInset;
                var plusArt = ArtLibrary.Find("Widgets/plus");
                if (plusArt)
                {
                    TreeMatesArt.Picture(pill.transform, "Plus", "", new Vector2(plusX, 0), Vector2.one * plusSize).sprite = plusArt;
                }
                else
                {
                    var fallback = Frame(pill.transform, "Plus", "Button/CircleOrange", new Vector2(plusX, 0),
                        Vector2.one * plusSize, Orange, Mathf.RoundToInt(plusSize * .5f));
                    FramedLabel(fallback.transform, "Label", Strings.Get("plusIcon"), Vector2.zero,
                        new Vector2(plusSize, plusSize * .72f), Mathf.RoundToInt(plusSize * .66f), LabelFrame.Circle);
                }
                right = plusX - plusSize * .5f - tuning.counterGap;
            }
            var left = iconX + iconSize * .5f + tuning.counterGap;
            return FramedLabel(pill.transform, labelName, value,
                new Vector2((left + right) * .5f, 0), new Vector2(Mathf.Max(0f, right - left), size.y * .7f),
                font > 0 ? font : Mathf.RoundToInt(size.y * tuning.counterFontScale));
        }

        private static string FramePath(string skin)
        {
            if (skin.StartsWith("Popup/Title/", StringComparison.Ordinal))
            {
                return "Frames/title";
            }

            switch (skin)
            {
                case "Popup/Frame": return "Frames/popup";
                case "Button/Primary": return "Frames/green";
                case "Button/Secondary": return "Frames/cream";
                case "Button/Danger": return "Frames/pink";
                case "Button/Purchase":
                case "Control/MovesLow": return "Frames/orange";
                case "Button/Circle":
                case "Button/Icon":
                    return "Frames/circle";
                case "Control/Knob": return "Controls/control_slider_thumb";
                case "Button/CircleOrange": return "Frames/circle_orange";
                case "Button/Close": return "Frames/close";
                case "Control/Badge": return "Frames/badge";
                case "Control/LevelTitle":
                case "Control/Moves":
                case "Control/Seeds": return "Widgets/counter";
                case "Control/Track": return "Widgets/progress_empty";
                case "Control/SliderTrack": return "Controls/control_progress_track";
                case "Control/Speech": return "Widgets/speech";
                case "Control/Fill": return "Frames/green";
                case "Control/ToggleOn": return "Widgets/toggle_on";
                case "Control/ToggleOff": return "Widgets/toggle_off";
                case "Card/Meta":
                case "Card/Chapter":
                case "Card/Resume": return "Widgets/card";
                case "Card/ChapterLocked": return "Widgets/card_locked";
                case "Card/ActiveChip": return "Widgets/nameplate";
                case "Card/Gift": return "Widgets/square";
                default: return null;
            }
        }

        internal static Sprite FrameSprite(Color fill, int radius)
        {
            var key = ((Color32)fill).ToString() + radius;
            if (Frames.TryGetValue(key, out var cached))
            {
                return cached;
            }

            var length = radius * 2 + 4;
            var texture = new Texture2D(length, length, TextureFormat.RGBA32, false);
            var pixels = new Color32[length * length];
            var half = length * .5f;
            for (var y = 0; y < length; y++)
            {
                for (var x = 0; x < length; x++)
                {
                    var corner = new Vector2(
                        Mathf.Max(0, Mathf.Abs(x + .5f - half) - 2f),
                        Mathf.Max(0, Mathf.Abs(y + .5f - half) - 2f));
                    var distance = radius - corner.magnitude;
                    var color = Color.Lerp(Ink, fill, Mathf.Clamp01(distance - 5f));
                    color.a = Mathf.Clamp01(distance);
                    pixels[y * length + x] = color;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, length, length), Vector2.one * .5f,
                100f, 0, SpriteMeshType.FullRect, Vector4.one * radius);
            Frames.Add(key, sprite);
            return sprite;
        }

        internal static TMP_Text Label(Transform parent, string name, string value, Vector2 at, Vector2 size, int font = 42)
        {
            var text = TreeMatesArt.Text(parent, name, value, at, size, font);
            text.color = Ink;
            return text;
        }

        internal static TMP_Text SingleLine(Transform parent, string name, string value, Vector2 at, Vector2 size,
            int font = 42)
        {
            var text = Label(parent, name, value, at, size, font);
            FitLabel(text, font, at, size);
            return text;
        }

        // Preferred width at the requested size, before TMP reduces the font to fit.
        internal static float PreferredLabelWidth(TMP_Text text, float font)
        {
            text.enableAutoSizing = false;
            text.fontSize = font;
            text.margin = Vector4.zero;
            // Include the left/right margin FitLabel applies afterwards.
            return Mathf.Ceil(text.GetPreferredValues(text.text, Mathf.Infinity, Mathf.Infinity).x) + 4f +
                2f * LabelMargin;
        }

        // Inset inside every fitted label so diacritics overhanging the last glyph stay inside the box.
        private const float LabelMargin = 4f;

        // Reserve half the height and 10 UI units for the visible outline at each end.
        internal static float PillPadding(float height) => height + 20f;

        // Intersect the available label slot with the safe interior of its frame.
        internal static void FitLabel(TMP_Text text, float font, Vector2 at, Vector2 size,
            LabelFrame shape = LabelFrame.Rectangle)
        {
            if (shape != LabelFrame.Rectangle)
            {
                var frame = ((RectTransform)text.transform.parent).rect;
                var width = frame.width - PillPadding(frame.height);
                if (shape == LabelFrame.Circle)
                {
                    var radius = Mathf.Min(frame.width, frame.height) * .5f;
                    var distance = Mathf.Abs(at.y - frame.center.y) + size.y * .5f;
                    var chord = 2f * Mathf.Sqrt(Mathf.Max(0f, radius * radius - distance * distance));
                    // Leave room for glyph bearings beyond TMP's preferred line width.
                    width = chord * .75f - 4f;
                }
                var left = Mathf.Max(at.x - size.x * .5f, frame.center.x - width * .5f);
                var right = Mathf.Min(at.x + size.x * .5f, frame.center.x + width * .5f);
                at.x = (left + right) * .5f;
                size.x = Mathf.Max(0f, right - left);
            }

            TreeMatesArt.Place(text.rectTransform, at, size);
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Overflow;
            // Auto-size fits glyph advances; accents such as the acute on "ý" overhang them slightly.
            text.margin = new Vector4(LabelMargin, 0f, LabelMargin, 0f);
            text.fontSize = font;
            text.fontSizeMin = font * .6f;
            text.fontSizeMax = font;
            text.enableAutoSizing = true;
        }

        internal static TMP_Text FramedLabel(Transform parent, string name, string value, Vector2 at,
            Vector2 size, int font, LabelFrame shape = LabelFrame.Pill)
        {
            var text = Label(parent, name, value, at, size, font);
            FitLabel(text, font, at, size, shape);
            return text;
        }

        internal static TMP_Text Paragraph(Transform parent, string name, string value, Vector2 at, Vector2 size,
            int font = 42)
        {
            var label = FramedLabel(parent, name, value, at, size, font, LabelFrame.Rectangle);
            label.enableWordWrapping = true;
            label.fontSizeMin = 36;
            return label;
        }

        internal static void StyleLogo(TMP_Text logo)
        {
            logo.color = Green;
            logo.outlineColor = Ink;
            logo.outlineWidth = .19f;
        }

        internal static TMP_Text Badge(Transform parent)
        {
            var dot = Frame(parent, "InventoryBadge", "Control/Badge", new Vector2(68, 66), Vector2.one * 59,
                DangerInk, 29);
            dot.sprite = FrameSprite(DangerInk, 29);
            dot.type = UnityEngine.UI.Image.Type.Sliced;
            FitFrameEnds(dot);
            var count = FramedLabel(dot.transform, "Count", "", Vector2.zero, new Vector2(59, 42), 36, LabelFrame.Circle);
            count.color = Color.white;
            return count;
        }

        internal static Button Button(Transform parent, string name, string value, Vector2 at, Vector2 size,
            Color fill, Action click, int font = 52, string icon = null, float trailingSpace = 0f)
        {
            var image = Frame(parent, name, "Button/" + (fill == Green ? "Primary" :
                fill == Pink ? "Danger" : fill == Orange ? "Purchase" : "Secondary"),
                at, size, fill, Mathf.RoundToInt(Mathf.Min(size.x, size.y) * .5f));
            var button = AttachButton(image, click);
            var leadingSpace = 0f;
            if (!string.IsNullOrEmpty(icon))
            {
                Icon(image.transform, "ActionIcon", icon, new Vector2(-size.x * .5f + 63, 0), 66);
                leadingSpace = 104f;
            }
            var shape = size.x == size.y ? LabelFrame.Circle : LabelFrame.Pill;
            var labelHeight = shape == LabelFrame.Circle ? size.y * .64f : size.y - 20f;
            FramedLabel(image.transform, "Label", value,
                new Vector2((leadingSpace - trailingSpace) * .5f, size.x > size.y ? size.y * .055f : 0f),
                new Vector2(size.x - leadingSpace - trailingSpace, labelHeight), font, shape);
            return button;
        }

        internal static Button AttachButton(Image image, Action click)
        {
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() =>
            {
                if (button.isActiveAndEnabled && button.IsInteractable())
                {
                    click();
                }
            });
            image.gameObject.AddComponent<UIAudioFeedback>();
            image.gameObject.AddComponent<UiPressBounce>();
            FigmaUiArt.ApplyButtonState(button, image);
            return button;
        }

        internal static Button Circle(Transform parent, string name, string labelKey, string icon, Vector2 at,
            Color fill, Action click, int diameter, bool menu = false)
        {
            var image = Frame(parent, name, "Button/Circle" + (fill == Orange ? "Orange" : ""),
                at, Vector2.one * diameter, fill, diameter / 2);
            var button = AttachButton(image, click);
            var compact = menu || diameter <= CampaignLayout.ActionSize;
            var iconScale = compact ? .42f : menu ? .56f : .46f;
            var iconOffset = compact ? .20f : .15f;
            var labelOffset = compact ? -.14f : -.20f;
            Icon(image.transform, "Icon", icon, Vector2.up * diameter * iconOffset, diameter * iconScale);
            FramedLabel(image.transform, "Label", Strings.Get(labelKey),
                Vector2.up * diameter * labelOffset, new Vector2(diameter, compact ? 48 : 54),
                compact ? 38 : 43, LabelFrame.Circle);
            return button;
        }

        internal static Image Icon(Transform parent, string name, string icon, Vector2 at, float size)
        {
            var image = TreeMatesArt.Picture(parent, name, "", at, Vector2.one * size);
            var approved = CampaignArt.ApprovedIcon(icon);
            image.sprite = approved ?? CampaignArt.FallbackIcon(icon);
            image.preserveAspect = true;
            if (approved && icon == "LockedPot")
            {
                image.color = new Color(.64f, .64f, .64f);
            }

            switch (icon)
            {
                case "Happy":
                case "Sad":
                case "PinkFlower":
                case "BlueFlower":
                    var face = approved ? ArtLibrary.Find("Faces/" +
                        (icon == "Happy" ? "cheer" : icon == "Sad" ? "sad" : "happy")) : null;
                    if (face)
                    {
                        var features = TreeMatesArt.Picture(image.transform, "Face", "",
                            Vector2.up * (size * .025f), new Vector2(size * .45f, size * .26f));
                        features.sprite = face;
                    }
                    break;
            }
            return image;
        }

        internal static void PottedPlant(Transform parent, string name, string icon, Vector2 at, float size)
        {
            Icon(parent, name + "Pot", "Pot", at + Vector2.down * (size * .27f), size * .63f);
            Icon(parent, name, icon, at + Vector2.up * (size * .14f), size * .83f);
        }

        internal static void Logo(Transform parent, string name, Vector2 at, Vector2 size, int font)
        {
            var logo = ArtLibrary.Find("Characters/logo");
            if (logo)
            {
                TreeMatesArt.Picture(parent, name, "", at, size).sprite = logo;
                return;
            }

            var label = SingleLine(parent, name, Strings.Get("gameTitle"), at, size, font);
            StyleLogo(label);
        }

        internal static Image Star(Transform parent, string name, Vector2 at, float size, bool earned) =>
            Icon(parent, name, earned ? "Star" : "EmptyStar", at, size);

        internal static Image Progress(Transform parent, string name, Vector2 at, Vector2 size, float fraction)
        {
            var track = Frame(parent, name, "Control/Track", at, size, Gray, (int)(size.y * .5f));
            var fill = Frame(track.transform, "Fill", "Control/Fill",
                Vector2.zero, new Vector2(0, size.y - 12), Green, 24);
            SetProgress(fill, fraction);
            return fill;
        }

        internal static void SetProgress(Image fill, float fraction)
        {
            var rect = fill.rectTransform;
            var available = Mathf.Max(0, ((RectTransform)rect.parent).rect.width - 12);
            var amount = Mathf.Clamp01(fraction) * available;
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, amount);
            rect.anchoredPosition = Vector2.left * ((available - amount) * .5f);
        }

        internal static void Slider(Transform parent, string name, Vector2 at, float value, Action<float> changed, float width = 420)
        {
            var host = Rect(parent, name, at, new Vector2(width, 120));
            var track = Frame(host, "Track", "Control/SliderTrack", Vector2.zero, new Vector2(width - 30, 42), Gray, 24);
            var fillArea = Rect(track.transform, "FillArea", Vector2.zero, new Vector2(width - 68, 34));
            var fill = Frame(fillArea, "Fill", "Control/Fill", Vector2.zero, Vector2.zero, Green, 18);
            Stretch(fill.rectTransform);
            var handleArea = Rect(host, "HandleArea", Vector2.zero, new Vector2(width - 68, 62));
            var handle = Frame(handleArea, "Handle", "Control/Knob", Vector2.zero, new Vector2(62, 0), Color.white, 31);
            var hit = host.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var slider = host.gameObject.AddComponent<Slider>();
            slider.targetGraphic = handle;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.SetValueWithoutNotify(value);
            slider.onValueChanged.AddListener(v =>
            {
                changed(v);
                GameAudio.Instance?.Tick(AudioEvents.U_slider, .08f);
                if (v <= slider.minValue || v >= slider.maxValue)
                {
                    UiFeedbackPulse.Play(handle.transform);
                }
            });
        }

        internal static void Toggle(Transform parent, string name, Vector2 at, bool value, Action<bool> changed)
        {
            var track = TreeMatesArt.Picture(parent, name, "", at, new Vector2(150, 120));
            track.preserveAspect = true;
            var knob = Frame(track.transform, "Knob", "Control/Knob", Vector2.zero, Vector2.one * 72, Color.white, 36);
            void RefreshToggle()
            {
                var sprite = ArtLibrary.Find(FramePath(value ? "Control/ToggleOn" : "Control/ToggleOff"));
                track.sprite = sprite ? sprite : FrameSprite(value ? Green : Gray, 60);
                track.type = sprite ? UnityEngine.UI.Image.Type.Simple : UnityEngine.UI.Image.Type.Sliced;
                knob.gameObject.SetActive(!sprite);
                knob.rectTransform.anchoredPosition = new Vector2(value ? 24 : -24, 0);
            }

            RefreshToggle();
            AttachButton(track, () =>
            {
                GameAudio.Instance?.Play(AudioEvents.U_toggle);
                value = !value;
                RefreshToggle();
                if (knob.gameObject.activeSelf)
                {
                    UiFeedbackPulse.Play(knob.transform);
                }
                changed(value);
            });
        }

        internal static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
