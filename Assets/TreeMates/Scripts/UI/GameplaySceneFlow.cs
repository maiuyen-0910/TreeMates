using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
namespace TreeMates
{
    public sealed class GameplaySceneFlow : MonoBehaviour
    {
        private GameplayController controller;
        private Button homeButton;
        private Coroutine transition;
        private int awardedStars;
        private void OnEnable()
        {
            controller=GetComponent<GameplayController>(); if(controller==null) return;
            controller.Game.Events.StarsAwarded += OnStarsAwarded;
            controller.Game.Events.LevelCompleted+=Finish;
            controller.Game.Events.LevelLoaded+=Cancel;
            controller.Game.Events.LevelRestarted+=OnReset;
        }
        private void Start()
        {
            if (controller.UsesCampaignUI)
            {
                return;
            }
            var canvas=Object.FindObjectOfType<Canvas>();
            var home=canvas==null ? null : GameplayLayout.Element(canvas.transform,"HomeButton");
            if(home!=null) { homeButton=home.GetComponent<Button>(); homeButton.onClick.AddListener(Home); }
        }
        private void OnStarsAwarded(StarsAwardedEvent value) => awardedStars = value.Stars;

        private void Finish(LevelRuntime level)
        {
            Cancel(level); GameSession.CaptureResult(level, level.IsComplete ? awardedStars : 0);
            if (!controller.UsesCampaignUI)
            {
                transition = StartCoroutine(OpenResults(level));
            }
        }
        private IEnumerator OpenResults(LevelRuntime level)
        {
            yield return null;
            while (controller.State == level && controller.IsHintAnimating)
            {
                yield return null;
            }

            if (controller.State == level && level.Status == GameState.Won)
            {
                if (controller.Chapter != null)
                {
                    FindObjectOfType<WinLossPanel>().ShowChapterVictory(controller);
                }
                else
                {
                    SceneManager.LoadScene(GameSession.ResultsScene);
                }
            }

            transition=null;
        }
        private void OnReset(LevelRuntime level)
        {
            if (level.Status == GameState.Playing)
            {
                Cancel(level);
            }
        }

        private void Cancel(LevelRuntime unused) { if(transition!=null) { StopCoroutine(transition); transition=null; } }
        private void Home()
        {
            controller.SaveAttempt();
            SceneManager.LoadScene(controller.Chapter != null ? GameSession.ChapterScene : GameSession.StartScene);
        }
        private void OnDisable()
        {
            if(controller!=null)
            {
                controller.Game.Events.StarsAwarded -= OnStarsAwarded;
                controller.Game.Events.LevelCompleted-=Finish;
                controller.Game.Events.LevelLoaded-=Cancel; controller.Game.Events.LevelRestarted-=OnReset;
            }
            Cancel(null); if(homeButton!=null) homeButton.onClick.RemoveListener(Home);
        }
    }
}
