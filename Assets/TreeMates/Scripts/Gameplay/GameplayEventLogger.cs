using System;
using UnityEngine;
namespace TreeMates
{
    public sealed class GameplayEventLogger : MonoBehaviour
    {
        [SerializeField] private GameplayController controller;
        [SerializeField] private bool enableLogs=true;
        public Action<string> LogSink { get; set; }
        private GameplayEvents events;
        private void OnEnable()
        {
            if(controller==null) controller=GetComponent<GameplayController>();
            events=controller.Game.Events;
            events.LevelLoaded+=Loaded; events.PlantPickedUp+=Picked; events.PlacementAttempted+=Attempted;
            events.PlacementCommitted+=Committed; events.PlacementRejected+=Rejected; events.MoveCountChanged+=Moves;
            events.ConditionStateChanged+=Conditions; events.LevelCompleted+=Completed; events.LevelFailed+=Failed;
            events.LevelRestarted+=Restarted; events.GameStateChanged+=State;
            events.HintProvided+=Hint;
            events.PlantMoodChanged+=MoodChanged; events.StarsAwarded+=Stars; events.MovesAdded+=MovesAdded;
        }
        private void Log(string id,string message)
        {
            if(!enableLogs) return;
            string entry="[TreeMates]["+id+"] "+message;
            if(LogSink!=null) LogSink(entry); else Debug.Log(entry,this);
        }
        private void Loaded(LevelRuntime e) { Log(e.LevelId,"LevelLoaded plants="+e.PlantCount+" slots="+e.SlotCount+" moveLimit="+e.MoveLimit); }
        private void Picked(PlacementEvent e) { Log(e.LevelId,"PlantPickedUp plant="+e.PlantId); }
        private void Attempted(PlacementEvent e) { Log(e.LevelId,"PlacementAttempted plant="+e.PlantId+" from="+e.SourceSlot+" target="+e.TargetSlotId); }
        private void Committed(PlacementEvent e) { Log(e.LevelId,"PlacementCommitted plant="+e.PlantId+" target="+e.TargetSlotId+(e.DisplacedPlantIndex>=0 ? " swaps="+e.DisplacedPlantId : "")); }
        private void Rejected(PlacementEvent e) { Log(e.LevelId,"PlacementRejected plant="+e.PlantId+" target="+e.TargetSlotId+" reason="+e.Reason); }
        private void Moves(MoveCountEvent e) { Log(e.LevelId,"MoveCountChanged "+e.Previous+" -> "+e.Current+" / "+e.Limit); }
        private void Conditions(ConditionStateEvent e)
        {
            int correct=0; foreach(var c in e.Conditions) if(c.IsSatisfied) correct++;
            Log(e.LevelId,"ConditionStateChanged satisfied="+correct+"/"+e.Conditions.Count+" all="+e.AllSatisfied);
        }
        private void Completed(LevelRuntime e) { Log(e.LevelId,"LevelCompleted moves="+e.MovesUsed+"/"+e.MoveLimit); }
        private void Failed(LevelRuntime e) { Log(e.LevelId,"LevelFailed moves="+e.MovesUsed+"/"+e.MoveLimit); }
        private void Restarted(LevelRuntime e) { Log(e.LevelId,"LevelRestarted all plants -> Waiting Area"); }
        private void State(GameStateEvent e) { Log(e.LevelId,"GameStateChanged "+e.Previous+" -> "+e.Current); }
        private void Hint(HintEvent e) { Log(e.LevelId,"HintProvided plant="+e.PlantId+" target="+e.SlotId); }
        private void MoodChanged(PlantMoodChangedEvent e) { Log(e.LevelId,"PlantMoodChanged plant="+e.PlantId+" mood="+e.Mood+" satisfied="+e.SatisfiedCount+"/"+e.NeedCount); }
        private void Stars(StarsAwardedEvent e) { Log(e.LevelId,"StarsAwarded stars="+e.Stars); }
        private void MovesAdded(MovesAddedEvent e) { Log(e.LevelId,"MovesAdded amount="+e.Amount); }
        private void OnDisable()
        {
            if(events==null) return;
            events.LevelLoaded-=Loaded; events.PlantPickedUp-=Picked; events.PlacementAttempted-=Attempted;
            events.PlacementCommitted-=Committed; events.PlacementRejected-=Rejected; events.MoveCountChanged-=Moves;
            events.ConditionStateChanged-=Conditions; events.LevelCompleted-=Completed; events.LevelFailed-=Failed;
            events.LevelRestarted-=Restarted; events.GameStateChanged-=State;
            events.HintProvided-=Hint;
            events.PlantMoodChanged-=MoodChanged; events.StarsAwarded-=Stars; events.MovesAdded-=MovesAdded;
        }
    }
}
