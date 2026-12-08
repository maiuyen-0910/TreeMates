using System.Collections;
using UnityEngine;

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
            UiSkin.Logo(layout.Root, "SplashLogo", new Vector2(0, 470), new Vector2(960, 250), 154);
            GameAudio.Instance?.Play(AudioEvents.U_splash);
            var flower = UiSkin.Icon(layout.Root, "SplashFlower", "PinkFlower", Vector2.zero, 580);
            var bar = UiSkin.Progress(layout.Root, "LoadingBar", new Vector2(0, -440), new Vector2(630, 70), 0);
            UiSkin.SingleLine(layout.Root, "LoadingText", Strings.Get("watering"), new Vector2(0, -550),
                new Vector2(820, 90), 52);

            var progress = PlayerProgress.Shared;
            var catalog = Resources.Load<LevelCatalog>("GameCatalog");
            for (var elapsed = 0f; elapsed < 1.5f; elapsed += Time.unscaledDeltaTime)
            {
                var width = Mathf.Clamp01(elapsed / 1.5f) * 618f;
                bar.rectTransform.sizeDelta = new Vector2(width, 58);
                bar.rectTransform.anchoredPosition = new Vector2((width - 618f) * .5f, 0);
                flower.rectTransform.anchoredPosition = Vector2.up * Mathf.Abs(Mathf.Sin(elapsed * 7f)) * 65f;
                yield return null;
            }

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
    }
}
