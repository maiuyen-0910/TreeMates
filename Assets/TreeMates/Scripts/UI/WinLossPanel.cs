using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
namespace TreeMates
{
    public sealed class WinLossPanel : MonoBehaviour
    {
        [SerializeField] private GameObject victoryPanel;
        [SerializeField] private GameObject defeatPanel;
        [SerializeField] private TMP_Text victoryMessage;
        [SerializeField] private TMP_Text defeatMessage;
        private Button bonusButton;
        private Button nextChapterButton;
        private TMP_Text chapterTitle;
        private TMP_Text chapterReward;
        private TMP_Text defeatMovesBadge;
        private Image[] chapterStars;
        /// <summary>Shows the result over a prototype board.</summary>
        public void ShowVictory(int seedsAwarded)
        {
            if (victoryMessage)
            {
                victoryMessage.text = Strings.Get("winner") + "\n" + Strings.Format("seedsReward", seedsAwarded);
            }
            if(victoryPanel!=null) victoryPanel.SetActive(true);
            if(defeatPanel!=null) defeatPanel.SetActive(false);
        }

        /// <summary>Shows the chapter result and navigation over the completed board.</summary>
        public void ShowChapterVictory(GameplayController controller)
        {
            if (nextChapterButton == null)
            {
                BuildChapterVictory(controller);
            }

            var state = controller.State;
            chapterTitle.text = Strings.ChapterTitle(controller.Chapter);
            chapterReward.text = Strings.Format("seedsReward", state.SeedsAwarded);
            nextChapterButton.GetComponentInChildren<TMP_Text>(true).text = Strings.Get(
                controller.Chapter.levels.Length > 1 && state.Definition.levelIndex < controller.Chapter.levels.Length ? "nextLevel" : "nextChapter");
            nextChapterButton.gameObject.SetActive(controller.CanLoadNextLevel(state.LevelId));
            for (var i = 0; i < chapterStars.Length; i++)
            {
                chapterStars[i].sprite = CampaignArt.Icon(i < state.Stars ? "Star" : "EmptyStar");
            }

            defeatPanel.SetActive(false);
            victoryPanel.transform.SetAsLastSibling();
            victoryPanel.SetActive(true);
        }

        private void BuildChapterVictory(GameplayController controller)
        {
            var overlay = ConfigureOverlay(victoryPanel);
            var card = UiSkin.Frame(overlay, "ChapterVictoryCard", "Popup/Frame", Vector2.zero,
                new Vector2(830, 690), UiSkin.Cream);
            victoryMessage.gameObject.SetActive(false);
            TreeMatesArt.Text(card.transform, "ChapterVictoryTitle", Strings.Get("winner"), new Vector2(0, 250),
                new Vector2(740, 100), 72);
            chapterTitle = TreeMatesArt.Text(card.transform, "CompletedChapter", "", new Vector2(0, 157),
                new Vector2(740, 74), 50);
            chapterStars = new Image[3];
            for (var i = 0; i < chapterStars.Length; i++)
            {
                chapterStars[i] = UiSkin.Star(card.transform, $"ChapterStar{i + 1}",
                    new Vector2((i - 1) * 145, 43), 114, false);
            }

            chapterReward = TreeMatesArt.Text(card.transform, "SeedsReward", "", new Vector2(0, -33),
                new Vector2(740, 54), 40);
            nextChapterButton = CreateButton(card.transform, "NextChapterButton", Strings.Get("nextChapter"), new Vector2(0, -115));
            nextChapterButton.onClick.AddListener(() => controller.LoadNextLevel(controller.State.LevelId));
            var replay = CreateButton(card.transform, "ReplayChapterButton", Strings.Get("tryAgain"), new Vector2(-188, -254));
            replay.onClick.AddListener(() => controller.LoadLevel(controller.State.LevelId));
            var select = CreateButton(card.transform, "SelectChapterButton", Strings.Get("chooseChapter"), new Vector2(188, -254));
            select.onClick.AddListener(() => SceneManager.LoadScene(GameSession.ChapterScene));
        }

        /// <summary>Shows the defeat actions over the current board.</summary>
        public void ShowDefeat(GameplayController controller)
        {
            if (victoryPanel != null)
            {
                victoryPanel.SetActive(false);
            }

            if (defeatPanel == null)
            {
                return;
            }

            if (bonusButton == null)
            {
                BuildDefeatPanel(controller);
            }

            bonusButton.interactable = !controller.State.Moves.BonusUsed;
            GardenHUD.ShowBadge(defeatMovesBadge, controller.Game.Progress.extraMoves);
            defeatPanel.transform.SetAsLastSibling();
            defeatPanel.SetActive(true);
        }

        private void BuildDefeatPanel(GameplayController controller)
        {
            var rect = ConfigureOverlay(defeatPanel);
            var card = UiSkin.Frame(rect, "DefeatCard", "Popup/Frame", Vector2.zero,
                new Vector2(830, 680), UiSkin.Cream);

            if (defeatMessage != null)
            {
                defeatMessage.transform.SetParent(card.transform, false);
                TreeMatesArt.Text(card.transform, defeatMessage.name, Strings.Get("loser"),
                    new Vector2(0, 235), new Vector2(740, 100), 70);
            }

            UiSkin.PottedPlant(card.transform, "ResultSadPlant", "Sad", new Vector2(0, 67), 180);

            bonusButton = CreateButton(card.transform, "ResultAddMovesButton", Strings.Get("addMoves"), new Vector2(0, -95));
            defeatMovesBadge = GardenHUD.CreateBadge(bonusButton.transform);
            defeatMovesBadge.transform.parent.GetComponent<RectTransform>().anchoredPosition = new Vector2(130, 39);
            bonusButton.onClick.AddListener(() => controller.Game.UseExtraMoves());
            var replay = CreateButton(card.transform, "ReplayButton", Strings.Get("tryAgain"), new Vector2(-185, -230));
            replay.onClick.AddListener(() => controller.Game.LoadLevel(controller.State.Definition));
            var chapter = controller.Chapter != null;
            var home = CreateButton(card.transform, "ResultHomeButton", chapter ? Strings.Get("chooseChapter") : Strings.Get("backToMenu"),
                new Vector2(185, -230));
            home.onClick.AddListener(() => SceneManager.LoadScene(chapter ? GameSession.ChapterScene : GameSession.StartScene));
        }

        private static RectTransform ConfigureOverlay(GameObject panel)
        {
            var overlay = panel.GetComponent<Image>();
            overlay.sprite = null;
            overlay.color = new Color(.06f, .14f, .10f, .62f);
            overlay.raycastTarget = true;
            var rect = overlay.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static Button CreateButton(Transform card, string name, string title, Vector2 position)
        {
            var control = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            var button = control.GetComponent<Button>();
            ResultsScreenLayout.StyleButton(button, card, title, position);
            control.AddComponent<UIAudioFeedback>();
            return button;
        }
        public void Hide()
        {
            if(victoryPanel!=null) victoryPanel.SetActive(false);
            if(defeatPanel!=null) defeatPanel.SetActive(false);
        }
    }
}
