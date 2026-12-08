using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace TreeMates
{
    public sealed class GameplayHudPresenter : MonoBehaviour
    {
        [SerializeField] private GameplayController controller;
        [SerializeField] private TMP_Text status;
        [SerializeField] private Button restartButton;
        private void OnEnable()
        {
            if(controller==null) controller=GetComponent<GameplayController>();
            controller.Game.Events.MoveCountChanged+=OnMoves;
            controller.Game.Events.GameStateChanged+=OnState;
            controller.Game.Events.LevelLoaded+=OnLevel;
            controller.Game.Events.LevelRestarted+=OnLevel;
            if(restartButton!=null) restartButton.onClick.AddListener(controller.Restart);
            Refresh();
        }
        private void OnMoves(MoveCountEvent value) { Refresh(); }
        private void OnState(GameStateEvent value) { Refresh(); }
        private void OnLevel(LevelRuntime value) { Refresh(); }
        private void Refresh()
        {
            var state=controller.Game.Current; if(state==null || status==null) return;
            status.text=state.Status==GameState.Won ? Strings.Get("winner") : state.Status==GameState.Lost ? Strings.Get("loser")
                : state.Status==GameState.Paused ? Strings.Get("paused") : Strings.Format("movesSummary", state.Moves.Remaining, state.MoveLimit);
        }
        private void OnDisable()
        {
            if(controller==null) return;
            controller.Game.Events.MoveCountChanged-=OnMoves; controller.Game.Events.GameStateChanged-=OnState;
            controller.Game.Events.LevelLoaded-=OnLevel; controller.Game.Events.LevelRestarted-=OnLevel;
            if(restartButton!=null) restartButton.onClick.RemoveListener(controller.Restart);
        }
    }
}
