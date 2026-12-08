using TMPro;
using UnityEngine;
namespace TreeMates
{
    public sealed class GameStateView : MonoBehaviour
    {
        [SerializeField] private GameplayController controller;
        [SerializeField] private TMP_Text gameState;
        [SerializeField] private WinLossPanel winLossPanel;
        private void OnEnable()
        {
            if(controller==null) controller=GetComponentInParent<GameplayController>();
            if(controller==null) return;
            controller.Game.Events.LevelLoaded+=OnLevelLoaded;
            controller.Game.Events.GameStateChanged+=OnGameStateChanged;
            controller.Game.Events.LevelCompleted+=OnLevelCompleted;
            controller.Game.Events.LevelFailed+=OnLevelFailed;
            controller.Game.Events.LevelRestarted+=OnLevelRestarted;
        }
        private void OnDisable()
        {
            if(controller==null) return;
            controller.Game.Events.LevelLoaded-=OnLevelLoaded;
            controller.Game.Events.GameStateChanged-=OnGameStateChanged;
            controller.Game.Events.LevelCompleted-=OnLevelCompleted;
            controller.Game.Events.LevelFailed-=OnLevelFailed;
            controller.Game.Events.LevelRestarted-=OnLevelRestarted;
        }
        private void OnLevelLoaded(LevelRuntime value) { Render(value.Status); if(winLossPanel!=null) winLossPanel.Hide(); }
        private void OnGameStateChanged(GameStateEvent value)
        {
            Render(value.Current);
            if (value.Previous == GameState.Lost && value.Current == GameState.Playing && winLossPanel != null)
            {
                winLossPanel.Hide();
            }
        }
        private void OnLevelCompleted(LevelRuntime value)
        {
            Render(GameState.Won);
            if (winLossPanel != null && controller.Chapter == null)
            {
                winLossPanel.ShowVictory(value.SeedsAwarded);
            }
        }
        private void OnLevelFailed(LevelRuntime value)
        {
            Render(GameState.Lost);
            if (winLossPanel != null)
            {
                winLossPanel.ShowDefeat(controller);
            }
        }
        private void OnLevelRestarted(LevelRuntime value) { Render(GameState.Playing); if(winLossPanel!=null) winLossPanel.Hide(); }
        private void Render(GameState value)
        {
            if (!gameState)
            {
                return;
            }

            var state = value == GameState.Won ? Strings.Get("won") :
                value == GameState.Lost ? Strings.Get("lost") :
                value == GameState.Paused ? Strings.Get("paused") : Strings.Get("playing");
            gameState.text = Strings.Format("state", state);
        }
    }
}
