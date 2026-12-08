using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
namespace TreeMates
{
    public sealed class ResultsScreenUI : MonoBehaviour
    {
        [SerializeField] private LevelCatalog catalog;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text summary;
        [SerializeField] private TMP_Text message;
        [SerializeField] private Button replayButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button homeButton;
        private string nextLevelId;
        private Coroutine starAnimation;
        private void OnEnable()
        {
            var result=GameSession.Result;
            if (title)
            {
                title.text = result == null ? Strings.Get("gameTitle") : result.State == GameState.Won ? Strings.Get("winner") : Strings.Get("loser");
            }

            if (summary)
            {
                summary.text = Strings.DemoTitle(result?.LevelId, result?.DisplayName ?? string.Empty);
            }

            if (message)
            {
                message.text = result == null ? Strings.Get("resultEmpty") : Strings.Format("resultMoves", result.MovesUsed, result.MoveLimit);
            }

            nextLevelId=null;
            if(result!=null && result.State==GameState.Won && catalog!=null && catalog.levels!=null)
                for(int i=0;i<catalog.levels.Length-1;i++)
                    if(catalog.levels[i]!=null && catalog.levels[i].levelId==result.LevelId && catalog.levels[i+1]!=null) { nextLevelId=catalog.levels[i+1].levelId; break; }
            if(replayButton!=null) { replayButton.interactable=result!=null; replayButton.onClick.AddListener(Replay); }
            if(nextButton!=null) { nextButton.gameObject.SetActive(!string.IsNullOrEmpty(nextLevelId)); nextButton.onClick.AddListener(Next); }
            if(homeButton!=null) homeButton.onClick.AddListener(Home);
            if (title)
            {
                var canvas = title.GetComponentInParent<Canvas>();
                ResultsScreenLayout.Apply(canvas, result, title, summary, message, replayButton, nextButton, homeButton);
                if (result != null && result.State == GameState.Won)
                {
                    starAnimation = StartCoroutine(ResultsScreenLayout.DropStars(canvas.transform, result.Stars));
                }
            }
        }
        private void OnDisable()
        {
            if (starAnimation != null)
            {
                StopCoroutine(starAnimation);
                starAnimation = null;
            }

            if(replayButton!=null) replayButton.onClick.RemoveListener(Replay);
            if(nextButton!=null) nextButton.onClick.RemoveListener(Next);
            if(homeButton!=null) homeButton.onClick.RemoveListener(Home);
        }
        private void Replay() { if(GameSession.Result!=null) Load(GameSession.Result.LevelId); }
        private void Next() { if(!string.IsNullOrEmpty(nextLevelId)) Load(nextLevelId); }
        private static void Load(string id) { GameSession.RequestLevel(id); SceneManager.LoadScene(GameSession.GameplayScene); }
        private void Home() { SceneManager.LoadScene(GameSession.StartScene); }
    }
}
