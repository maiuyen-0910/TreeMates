using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace TreeMates
{
    public sealed class Bootstrap : MonoBehaviour
    {
        private const string FirstLaunch = "campaignStarted";

        private IEnumerator Start()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            Application.targetFrameRate = 60;
#endif

            if (Application.isMobilePlatform)
            {
                Screen.orientation = ScreenOrientation.Portrait;
            }

            var layout = CampaignCanvas.Create("SplashCanvas");
            var background = UiSkin.Image(layout.transform, "SplashBackground", "Background/Splash",
                Vector2.zero, Vector2.zero, UiSkin.Cream);
            if (TreeMatesArt.LoadCampaignSprite("Background/Splash"))
            {
                layout.Cover(background);
            }
            else
            {
                background.sprite = null;
                UiSkin.Stretch(background.rectTransform);
            }
            background.transform.SetAsFirstSibling();
            var scene = ArtLibrary.Find("FigmaUI/ApprovedScreens/loading_scene", false);
            var footer = ArtLibrary.Find("FigmaUI/ApprovedScreens/loading_footer", false);
            UnityEngine.UI.Image flower = null;
            if (scene && footer)
            {
                var top = TreeMatesArt.Picture(layout.Root, "LoadingScene", "", new Vector2(0, 311),
                    new Vector2(1080, 1298));
                top.sprite = scene;
                var bottom = TreeMatesArt.Picture(layout.Root, "LoadingFooter", "", new Vector2(0, -883),
                    new Vector2(1080, 154));
                bottom.sprite = footer;
            }
            else
            {
                UiSkin.Logo(layout.Root, "SplashLogo", new Vector2(0, 470), new Vector2(960, 250), 154);
                flower = UiSkin.Icon(layout.Root, "SplashFlower", "PinkFlower", Vector2.zero, 580);
            }
            GameAudio.Instance?.Play(AudioEvents.U_splash);
            var bar = UiSkin.Progress(layout.Root, "LoadingBar", new Vector2(0, -685), new Vector2(925, 132), 0);
            UiSkin.SingleLine(layout.Root, "LoadingText", Strings.Get("uiLoading"), new Vector2(0, -476),
                new Vector2(900, 128), 102);

            var progress = PlayerProgress.Shared;
            var catalog = Resources.Load<LevelCatalog>("GameCatalog");
            for (var elapsed = 0f; elapsed < 1.5f; elapsed += Time.unscaledDeltaTime)
            {
                UiSkin.SetProgress(bar, elapsed / 1.5f);
                if (flower && !GameTuning.Current.reduceUiMotion)
                {
                    flower.rectTransform.anchoredPosition = Vector2.up * Mathf.Abs(Mathf.Sin(elapsed * 7f)) * 65f;
                }
                yield return null;
            }

            UiSkin.SetProgress(bar, 1f);
            if (!catalog || catalog.levels == null || catalog.levels.Length == 0 || !catalog.levels[0])
            {
                bar.transform.parent.gameObject.SetActive(false);
                layout.Root.Find("LoadingText").gameObject.SetActive(false);
                UiPopup.Error(layout.Root, "uiCatalogUnavailable", "tryAgain",
                    () => CampaignTransition.Load(GameSession.SplashScene));
                yield break;
            }

            // Existing profiles keep their previous opt-in and are not prompted again on upgrade.
            if (progress.settings.dataConsent != 0 && !progress.settings.surveyComplete &&
                progress.HasSeen(FirstLaunch) && progress.settings.ageBand != 0 && progress.settings.genderBand != 0)
            {
                progress.settings.surveyComplete = true;
                progress.Save();
            }
            if (Telemetry.NeedsConsent)
            {
                var decided = false;
                var popup = UiPopup.Open(layout.Root, "DataConsentPopup", Strings.Get("consentTitle"), UiSkin.Green, 900);
                UiSkin.Paragraph(popup.Body, "ConsentBody", Strings.Get("consentBody"), new Vector2(0, 90),
                    new Vector2(760, 440), 44);
                UiSkin.Button(popup.Body, "ConsentYes", Strings.Get("consentYes"), new Vector2(0, -190),
                    new Vector2(650, 140), UiSkin.Green, () =>
                    {
                        Telemetry.SetConsent(true);
                        popup.Close();
                        decided = true;
                    });
                UiSkin.Button(popup.Body, "ConsentNo", Strings.Get("consentNo"), new Vector2(0, -350),
                    new Vector2(650, 120), UiSkin.Cream, () =>
                    {
                        Telemetry.SetConsent(false);
                        popup.Close();
                        decided = true;
                    }, 44);
                while (!decided)
                {
                    yield return null;
                }
            }
            if (Telemetry.Active && !progress.settings.surveyComplete)
            {
                yield return Survey(layout.Root, progress);
            }

            Telemetry.StartSession();

            var first = catalog != null && catalog.levels.Length > 0 &&
                !progress.HasSeen(FirstLaunch) && !progress.TryGetUnfinished(out _) &&
                progress.BestStars(catalog.levels[0].levelId) == 0;
            progress.MarkSeen(FirstLaunch);
            if (first)
            {
                GameSession.RequestLevel(catalog.levels[0].levelId);
            }

            CampaignTransition.Load(first ? GameSession.GameplayScene : GameSession.StartScene);
        }

        private static IEnumerator Survey(RectTransform root, PlayerProgress progress)
        {
            var popup = UiPopup.Open(root, "PlayerSurvey", Strings.Get("surveyTitle"), UiSkin.Green,
                1670, width: 996, titleFont: 57);
            var options = new[]
            {
                new[] { "age1", "age2", "age3", "age4", "age5", "age6" },
                new[] { "gender1", "gender2", "gender3" },
                new[] { "exp1", "exp2", "exp3" },
                new[] { "freq1", "freq2", "freq3" },
                new[] { "prior1", "prior2", "prior3" }
            };
            var answers = new int[options.Length];
            var finished = false;
            UiSkin.Paragraph(popup.Body, "SurveyNote", Strings.Get("surveyNote"), new Vector2(0, 676),
                new Vector2(880, 138), 36);
            var y = 559f;
            for (var row = 0; row < options.Length; row++)
            {
                var field = row;
                var buttons = new Button[options[row].Length];
                UiSkin.SingleLine(popup.Body, "Question" + row, Strings.Get("question" + row),
                    new Vector2(0, y), new Vector2(884, 68), 43);
                for (var col = 0; col < buttons.Length; col++)
                {
                    var value = col + 1;
                    var at = new Vector2((col % 3 - 1) * 297, y - 99 - col / 3 * 121);
                    buttons[col] = UiSkin.Button(popup.Body, $"Answer{row}_{value}",
                        Strings.Get(options[row][col]), at, new Vector2(286, 116), UiSkin.Cream, () =>
                        {
                            answers[field] = answers[field] == value ? 0 : value;
                            for (var j = 0; j < buttons.Length; j++)
                            {
                                var selected = answers[field] == j + 1;
                                buttons[j].image.color = selected ? new Color(.62f, .92f, .61f) : Color.white;
                                buttons[j].transform.Find("Selected").gameObject.SetActive(selected);
                            }
                        }, 39);
                    var mark = TreeMatesArt.Picture(buttons[col].transform, "Selected", "",
                        new Vector2(113, 37), Vector2.one * 48);
                    mark.sprite = ArtLibrary.Load("Icons/check");
                    mark.raycastTarget = false;
                    mark.gameObject.SetActive(false);
                }
                y -= 217 + (buttons.Length > 3 ? 121 : 0);
            }

            void Finish(bool skip)
            {
                if (finished)
                {
                    return;
                }
                finished = true;
                if (skip)
                {
                    Array.Clear(answers, 0, answers.Length);
                }
                Telemetry.CompleteSurvey(progress, answers);
                popup.Close();
            }

            UiSkin.Button(popup.Body, "SurveySkip", Strings.Get("skipIntro"), new Vector2(-224, -705),
                new Vector2(412, 134), UiSkin.Cream, () => Finish(true), 45);
            UiSkin.Button(popup.Body, "SurveySubmit", Strings.Get("surveySubmit"), new Vector2(224, -705),
                new Vector2(412, 134), UiSkin.Green, () => Finish(false), 45);
            yield return new WaitUntil(() => finished);
        }
    }
}
