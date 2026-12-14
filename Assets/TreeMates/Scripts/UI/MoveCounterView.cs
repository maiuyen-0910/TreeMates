using TMPro;
using UnityEngine;
namespace TreeMates
{
    public sealed class MoveCounterView : MonoBehaviour
    {
        [SerializeField] private GameplayController controller;
        [SerializeField] private TMP_Text movesUsed;
        [SerializeField] private TMP_Text moveLimit;
        private void OnEnable()
        {
            if(controller==null) controller=GetComponentInParent<GameplayController>();
            if(controller!=null) controller.Game.Events.MoveCountChanged+=OnMoveCountChanged;
        }
        private void OnDisable()
        {
            if(controller!=null) controller.Game.Events.MoveCountChanged-=OnMoveCountChanged;
        }
        private void OnMoveCountChanged(MoveCountEvent value)
        {
            if (movesUsed)
            {
                movesUsed.text = Strings.Format("movesUsed", value.Current);
            }
            if (moveLimit)
            {
                moveLimit.text = Strings.Format("moveLimit", value.Limit);
            }
        }
    }
}
