using TMPro;
using UnityEngine;
namespace TreeMates
{
    public sealed class ConditionProgressView : MonoBehaviour
    {
        [SerializeField] private GameplayController controller;
        [SerializeField] private TMP_Text completed;
        [SerializeField] private TMP_Text total;
        private void OnEnable()
        {
            if(controller==null) controller=GetComponentInParent<GameplayController>();
            if(controller!=null) controller.Game.Events.ConditionStateChanged+=OnConditionStateChanged;
        }
        private void OnDisable()
        {
            if(controller!=null) controller.Game.Events.ConditionStateChanged-=OnConditionStateChanged;
        }
        private void OnConditionStateChanged(ConditionStateEvent value)
        {
            int satisfied=0;
            foreach(var condition in value.Conditions) if(condition.IsSatisfied) satisfied++;
            if (completed)
            {
                completed.text = Strings.Format("conditionsCompleted", satisfied);
            }
            if (total)
            {
                total.text = Strings.Format("conditionsTotal", value.Conditions.Count);
            }
        }
    }
}
