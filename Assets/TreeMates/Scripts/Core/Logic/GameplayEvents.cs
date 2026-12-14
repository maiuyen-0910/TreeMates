using System;
using System.Collections.Generic;
namespace TreeMates
{
    public enum PlacementRejection { None, NotPlaying, InvalidPlant, InvalidSlot, Locked, Unchanged }
    public sealed class PlacementEvent
    {
        public string LevelId { get; }
        public int PlantIndex { get; }
        public string PlantId { get; }
        public int SourceSlot { get; }
        public int TargetSlot { get; }
        public int DisplacedPlantIndex { get; }
        public string DisplacedPlantId { get; }
        public string TargetSlotId { get; }
        public PlacementRejection Reason { get; }
        internal PlacementEvent(LevelRuntime level,int plant,int target,PlacementRejection reason)
        {
            LevelId=level.LevelId; PlantIndex=plant; TargetSlot=target; Reason=reason;
            PlantId=plant>=0 && plant<level.PlantCount ? level.PlantIdAt(plant) : "<invalid>";
            SourceSlot=plant>=0 && plant<level.PlantCount ? level.PositionOf(plant) : -1;
            TargetSlotId=target>=0 && target<level.SlotCount ? level.SlotIdAt(target) : "<outside>";
            int occupant=target>=0 && target<level.SlotCount ? level.OccupantOf(target) : -1;
            DisplacedPlantIndex=occupant>=0 && occupant!=plant ? occupant : -1;
            DisplacedPlantId=DisplacedPlantIndex>=0 ? level.PlantIdAt(DisplacedPlantIndex) : string.Empty;
        }
    }
    public sealed class MoveCountEvent
    {
        public string LevelId { get; }
        public int Previous { get; }
        public int Current { get; }
        public int Limit { get; }
        internal MoveCountEvent(LevelRuntime level,int previous) { LevelId=level.LevelId; Previous=previous; Current=level.MovesUsed; Limit=level.MoveLimit; }
    }
    public sealed class PlantConditionState
    {
        public string PlantId { get; }
        public bool IsPlaced { get; }
        public bool IsSatisfied { get; }
        internal PlantConditionState(string id,bool placed,bool satisfied) { PlantId=id; IsPlaced=placed; IsSatisfied=satisfied; }
    }
    public sealed class ConditionStateEvent
    {
        public string LevelId { get; }
        public IReadOnlyList<PlantConditionState> Conditions { get; }
        public bool AllSatisfied { get; }
        internal ConditionStateEvent(LevelRuntime level,PlantConditionState[] conditions,bool all)
        { LevelId=level.LevelId; Conditions=Array.AsReadOnly(conditions); AllSatisfied=all; }
    }
    public sealed class GameStateEvent
    {
        public string LevelId { get; }
        public GameState? Previous { get; }
        public GameState Current { get; }
        internal GameStateEvent(LevelRuntime level,GameState? previous) { LevelId=level.LevelId; Previous=previous; Current=level.Status; }
    }
    public sealed class PlantMoodChangedEvent
    {
        public string LevelId { get; }
        public string PlantId { get; }
        public PlantMood Mood { get; }
        public int SatisfiedCount { get; }
        public int NeedCount { get; }
        internal PlantMoodChangedEvent(string levelId, string plantId, PlantMood mood, int satisfiedCount, int needCount)
        { LevelId = levelId; PlantId = plantId; Mood = mood; SatisfiedCount = satisfiedCount; NeedCount = needCount; }
    }
    public sealed class StarsAwardedEvent
    {
        public string LevelId { get; }
        public int Stars { get; }
        internal StarsAwardedEvent(string levelId, int stars) { LevelId = levelId; Stars = stars; }
    }
    public sealed class MovesAddedEvent
    {
        public string LevelId { get; }
        public int Amount { get; }
        internal MovesAddedEvent(string levelId, int amount) { LevelId = levelId; Amount = amount; }
    }
    public sealed class GameplayEvents
    {
        public event Action<int> SeedsChanged;
        public event Action<int, int> InventoryChanged;
        public event Action<int> RewardGranted;

        internal void EconomyChanged(PlayerProgress progress)
        {
            SeedsChanged?.Invoke(progress.seeds);
            InventoryChanged?.Invoke(progress.hints, progress.extraMoves);
        }

        internal void Reward(int seeds) => RewardGranted?.Invoke(seeds);

        public event Action<LevelRuntime> LevelLoaded;
        public event Action<LevelRuntime> LevelIntroStarted;
        public event Action<LevelRuntime> LevelIntroFinished;

        internal void IntroStarted(LevelRuntime level)
        {
            LevelIntroStarted?.Invoke(level);
        }

        internal void IntroFinished(LevelRuntime level)
        {
            LevelIntroFinished?.Invoke(level);
        }
        public event Action<PlacementEvent> PlantPickedUp;
        public event Action<PlacementEvent> PlacementAttempted;
        public event Action<PlacementEvent> PlacementCommitted;
        public event Action<PlacementEvent> PlacementRejected;
        public event Action<MoveCountEvent> MoveCountChanged;
        public event Action<ConditionStateEvent> ConditionStateChanged;
        public event Action<LevelRuntime> LevelCompleted;
        public event Action<LevelRuntime> LevelFailed;
        public event Action<LevelRuntime> LevelRestarted;
        public event Action<GameStateEvent> GameStateChanged;
        public event Action<HintEvent> HintProvided;
        public event Action<PlantMoodChangedEvent> PlantMoodChanged;
        public event Action<PlantMoodChangedEvent> PlantCheered;

        internal void Cheered(PlantMoodChangedEvent value)
        {
            PlantCheered?.Invoke(value);
        }

        public event Action<StarsAwardedEvent> StarsAwarded;
        public event Action<MovesAddedEvent> MovesAdded;
        internal void Loaded(LevelRuntime v) { LevelLoaded?.Invoke(v); }
        internal void Picked(PlacementEvent v) { PlantPickedUp?.Invoke(v); }
        internal void Attempted(PlacementEvent v) { PlacementAttempted?.Invoke(v); }
        internal void Committed(PlacementEvent v) { PlacementCommitted?.Invoke(v); }
        internal void Rejected(PlacementEvent v) { PlacementRejected?.Invoke(v); }
        internal void Moves(MoveCountEvent v) { MoveCountChanged?.Invoke(v); }
        internal void Conditions(ConditionStateEvent v) { ConditionStateChanged?.Invoke(v); }
        internal void Completed(LevelRuntime v) { LevelCompleted?.Invoke(v); }
        internal void Failed(LevelRuntime v) { LevelFailed?.Invoke(v); }
        internal void Restarted(LevelRuntime v) { LevelRestarted?.Invoke(v); }
        internal void State(GameStateEvent v) { GameStateChanged?.Invoke(v); }
        internal void Hint(HintEvent v) { HintProvided?.Invoke(v); }
        internal void MoodChanged(PlantMoodChangedEvent v) { PlantMoodChanged?.Invoke(v); }
        internal void AwardedStars(StarsAwardedEvent v) { StarsAwarded?.Invoke(v); }
        internal void AddedMoves(MovesAddedEvent v) { MovesAdded?.Invoke(v); }
    }
}
