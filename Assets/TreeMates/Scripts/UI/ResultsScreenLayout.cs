using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TreeMates
{
    public static class ResultsScreenLayout
    {
        /// <summary>Styles the existing results scene as a result card.</summary>
        public static void Apply(Canvas canvas, LevelResult result, TMP_Text title, TMP_Text summary, TMP_Text message,
            Button replay, Button next, Button home)
        {
            if (!canvas)
            {
                return;
            }

            TreeMatesArt.ConfigurePortrait(canvas);
            if (!canvas.GetComponent<GardenScreenFit>())
            {
                canvas.gameObject.AddComponent<GardenScreenFit>();
            }

            var root = canvas.transform;
            var won = result != null && result.State == GameState.Won;
            var theme = won ? "WIN" : "LOSE";
            var background = TreeMatesArt.Picture(root, "ResultsArtBackground", "Results/Backgrounds/BG_" + theme,
                Vector2.zero, new Vector2(1080, 1440));
            var fit = background.GetComponent<AspectRatioFitter>();
            if (!fit)
            {
                fit = background.gameObject.AddComponent<AspectRatioFitter>();
            }

            var approved = ArtLibrary.Background(ArtLibrary.CurrentChapter());
            if (approved)
            {
                background.sprite = approved;
                background.color = won ? Color.white : PrototypeArt.Hex("B8AFC0");
            }

            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = approved ? approved.rect.width / approved.rect.height : .75f;
            background.transform.SetAsFirstSibling();
            SetActive(root, "TreeMatesArtBackground", false);
            SetActive(root, "Brand", false);

            var card = GameplayLayout.Element(root, "ResultCard").GetComponent<Image>();
            TreeMatesArt.Place(card.rectTransform, Vector2.zero, new Vector2(830, 860));
            UiSkin.StyleFrame(card, "Popup/Frame", UiSkin.Cream, 48);
            card.raycastTarget = false;
            card.transform.SetAsLastSibling();

            StyleText(title, card.transform, new Vector2(0, 325), 70);
            StyleText(summary, card.transform, new Vector2(0, 235), 42);
            StyleText(message, card.transform, new Vector2(0, -30), 42);

            StyleButton(replay, card.transform, Strings.Get("tryAgain"), new Vector2(-185, -245));
            StyleButton(home, card.transform, Strings.Get("backToMenu"), new Vector2(185, -245));
            StyleButton(next, card.transform, Strings.Get("next"), new Vector2(0, -110));
            var reward = TreeMatesArt.Text(card.transform, "SeedsReward",
                won ? Strings.Format("seedsReward", result.SeedsAwarded) : string.Empty,
                new Vector2(0, 42), new Vector2(740, 56), 42);
            reward.gameObject.SetActive(won);
            if (!won && result != null)
            {
                UiSkin.PottedPlant(card.transform, "ResultSadPlant", "Sad", new Vector2(0, 127), 167);
            }
        }

        internal static IEnumerator DropStars(Transform root, int count)
        {
            var card = GameplayLayout.Element(root, "ResultCard").transform;
            var tuning = GameTuning.Current;
            var duration = Mathf.Max(.01f, tuning.starDropSeconds);
            for (var i = 0; i < count; i++)
            {
                var name = "AwardedStar" + (i + 1);
                var star = UiSkin.Star(card, name, Vector2.zero, 128, true);
                GameAudio.Instance?.Play(AudioEvents.Stars[i]);
                var destination = new Vector2((i - (count - 1) * .5f) * 150f, 115);
                for (var elapsed = 0f; !tuning.reduceUiMotion && elapsed < duration; elapsed += Time.unscaledDeltaTime)
                {
                    var progress = elapsed / duration;
                    star.rectTransform.anchoredPosition = destination + Vector2.up * (140f * (1f - progress * progress));
                    yield return null;
                }

                star.rectTransform.anchoredPosition = destination;
            }
        }

        private static void SetActive(Transform root, string name, bool active)
        {
            var element = GameplayLayout.Element(root, name);
            if (element)
            {
                element.SetActive(active);
            }
        }

        private static void StyleText(TMP_Text text, Transform card, Vector2 position, float fontSize)
        {
            text.transform.SetParent(card, false);
            text.enabled = true;
            UiSkin.FitLabel(text, fontSize, position, new Vector2(740f, 100f));
            text.color = PrototypeArt.Hex("5A3E2B");
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
        }

        internal static void StyleButton(Button button, Transform card, string title, Vector2 position)
        {
            if (!button)
            {
                return;
            }

            button.transform.SetParent(card, false);
            TreeMatesArt.Place(button.GetComponent<RectTransform>(), position, new Vector2(330, 120));
            var image = button.GetComponent<Image>();
            UiSkin.StyleFrame(image, "Button/Primary", UiSkin.Green, 60);
            image.raycastTarget = true;
            button.targetGraphic = image;
            var label = button.GetComponentInChildren<TMP_Text>(true);
            if (!label)
            {
                label = TreeMatesArt.Text(button.transform, "Label", title, Vector2.zero, new Vector2(300, 100), 48);
            }

            label.enabled = true;
            label.text = title;
            StyleText(label, button.transform, Vector2.zero, 48);
            UiSkin.FitLabel(label, 48, Vector2.zero, new Vector2(330, 100), UiSkin.LabelFrame.Pill);
        }
    }
}
