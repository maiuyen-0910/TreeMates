using System;
using System.Collections.Generic;

namespace TreeMates
{
    public sealed class GameManager
    {
        public GameplayEvents Events { get; } = new GameplayEvents();
        public LevelManager Levels { get; } = new LevelManager();
        public LevelRuntime Current => Levels.Current;
        public PlacementValidator Placements { get; } = new PlacementValidator();

        private readonly ConditionEvaluator evaluator = new ConditionEvaluator();
        private readonly WinLossController winLoss = new WinLossController();
        private readonly Queue<Action> commands = new Queue<Action>();
        private bool dispatching;

        public PlayerProgress Progress { get; set; }

        public bool PlayLevelIntros { get; set; }
        public bool IsIntroPlaying { get; private set; }

        /// <summary>Unlocks the current level after its presentation is ready.</summary>
        public void FinishLevelIntro(LevelRuntime level)
        {
            Dispatch(() =>
            {
                if (level == null || Current != level || !IsIntroPlaying)
                {
                    return;
                }

                IsIntroPlaying = false;
                Events.IntroFinished(level);
            });
        }

        private void Dispatch(Action command)
        {
            commands.Enqueue(command);
            if (dispatching)
            {
                return;
            }

            dispatching = true;
            try
            {
                while (commands.Count > 0)
                {
                    commands.Dequeue()();
                }
            }
            finally
            {
                dispatching = false;
                commands.Clear();
            }
        }

        /// <summary>Loads a validated level and starts a new session.</summary>
        public void LoadLevel(LevelDefinition definition)
        {
            Dispatch(() => Install(Levels.Create(definition)));
        }

        /// <summary>Restores an unfinished board without placement or intro events.</summary>
        public bool Resume(LevelDefinition definition)
        {
            if (dispatching || Progress == null || !Progress.TryGetUnfinished(out var snapshot) ||
                definition == null || snapshot.levelId != definition.levelId)
            {
                return false;
            }

            LevelRuntime level;
            try
            {
                level = Levels.Create(definition);
            }
            catch (ArgumentException)
            {
                return false;
            }

            if (!level.TryRestore(snapshot))
            {
                return false;
            }

            var conditions = evaluator.Evaluate(level);
            if (conditions.AllSatisfied)
            {
                return false;
            }

            Dispatch(() => Install(level, conditions));
            return true;
        }

        private void Install(LevelRuntime level, ConditionStateEvent restoredConditions = null)
        {
            var previous = Current?.Status;
            var previousMoves = Current?.MovesUsed ?? 0;
            Levels.Current = level;
            IsIntroPlaying = PlayLevelIntros && restoredConditions == null;
            var conditions = restoredConditions ?? evaluator.Evaluate(level);
            Events.Loaded(level);
            Events.Moves(new MoveCountEvent(level, previousMoves));
            Events.Conditions(conditions);
            if (restoredConditions != null)
            {
                PublishMoods(level);
            }

            Events.State(new GameStateEvent(level, previous));
            if (IsIntroPlaying)
            {
                Events.IntroStarted(level);
            }
        }

        /// <summary>Notifies observers that a plant was picked up.</summary>
        public bool PickUp(int plant)
        {
            if (dispatching || IsIntroPlaying || Current == null || Current.Status != GameState.Playing ||
                plant < 0 || plant >= Current.PlantCount)
            {
                return false;
            }

            Dispatch(() => Events.Picked(new PlacementEvent(Current, plant, Current.PositionOf(plant), PlacementRejection.None)));
            return true;
        }

        /// <summary>Attempts to place a plant in a pot, applying the usual move cost.</summary>
        public bool TryPlace(int plant, int slot)
        {
            return TryMove(plant, slot, false);
        }

        /// <summary>Commits the tray placements and single swap used by the board lessons.</summary>
        public bool PlaceDuringTutorial(LevelRuntime level, int plant, int slot)
        {
            var shapeLesson = level != null && (level.LevelId == "c2-l02" ||
                level.LevelId == "c2-l04" || level.LevelId == "c2-l06");
            if (!IsIntroPlaying || Current != level || level == null ||
                (level.LevelId != "c1-l01" && level.LevelId != "c1-l02" && level.LevelId != "c1-l04" && !shapeLesson) ||
                Placements.Validate(level, plant, slot) != PlacementRejection.None)
            {
                return false;
            }

            var planted = 0;
            for (var index = 0; index < level.PlantCount; index++)
            {
                if (level.PositionOf(index) >= 0)
                {
                    planted++;
                }
            }

            // Each lesson placement costs a move; any extra move means the lesson was left.
            if (level.MovesUsed != planted)
            {
                return false;
            }

            var fromTray = level.PositionOf(plant) < 0;
            var empty = level.OccupantOf(slot) < 0;
            var allowed = level.LevelId == "c1-l01" || level.LevelId == "c1-l02" ? planted == 0 :
                (fromTray && empty && planted < 2) || (!shapeLesson && !fromTray && !empty && planted == 2);
            return allowed && TryMove(plant, slot, false, allowDuringIntro: true);
        }

        /// <summary>Returns a potted plant to the tray for one move.</summary>
        public bool ReturnToTray(int plant)
        {
            return TryMove(plant, -1, true);
        }

        private bool TryMove(int plant, int slot, bool toTray, bool allowDuringIntro = false)
        {
            if (dispatching || (IsIntroPlaying && !allowDuringIntro) || Current == null)
            {
                return false;
            }

            var committed = false;
            Dispatch(() =>
            {
                var level = Current;
                var reason = toTray ? Placements.ValidateReturnToTray(level, plant) : Placements.Validate(level, plant, slot);
                var attempt = new PlacementEvent(level, plant, slot, reason);
                Events.Attempted(attempt);
                if (reason != PlacementRejection.None)
                {
                    Events.Rejected(attempt);
                    return;
                }

                // GDD 2.4 (changed 08/12/2026): every placement costs 1 move, from the tray or between pots.
                Commit(level, attempt, true, false);
                committed = true;
            });
            return committed;
        }

        private void Commit(LevelRuntime level, PlacementEvent placement, bool costsMove, bool isHint, bool paid = false)
        {
            var previous = level.Status;
            var previousMoves = level.MovesUsed;
            if (placement.TargetSlot < 0)
            {
                level.ReturnToTray(placement.PlantIndex);
            }
            else
            {
                level.Place(placement.PlantIndex, placement.TargetSlot);
            }

            if (costsMove)
            {
                level.Moves.Increment();
            }

            var previousMoods = new PlantMood[level.PlantCount];
            for (var plant = 0; plant < previousMoods.Length; plant++)
            {
                previousMoods[plant] = level.MoodOf(plant);
            }

            var conditions = evaluator.Evaluate(level);
            level.Status = winLoss.Evaluate(conditions.AllSatisfied, level.Moves);
            level.HintUsed |= isHint;
            if (level.Status == GameState.Won)
            {
                level.Stars = CalculateStars(level);
                if (Progress != null)
                {
                    level.SeedsAwarded = Progress.RecordVictory(level.Definition, level.Stars, level.HintUsed);
                }
            }

            Progress?.Checkpoint(level);
            if (Progress != null && (paid || level.Status == GameState.Won))
            {
                Events.EconomyChanged(Progress);
            }

            if (level.Status == GameState.Won)
            {
                Events.Reward(level.SeedsAwarded);
            }

            if (isHint)
            {
                Events.Hint(new HintEvent(placement, level.Definition.plants[placement.PlantIndex].displayName));
            }

            Events.Committed(placement);
            Events.Moves(new MoveCountEvent(level, previousMoves));
            Events.Conditions(conditions);
            PublishMoods(level, previousMoods);
            if (previous != level.Status)
            {
                Events.State(new GameStateEvent(level, previous));
            }

            if (level.Status == GameState.Won)
            {
                Events.AwardedStars(new StarsAwardedEvent(level.LevelId, level.Stars));
                Events.Completed(level);
            }
            else if (level.Status == GameState.Lost)
            {
                Events.Failed(level);
            }
        }

        /// <summary>Applies a move bonus and charges the active profile when one is attached.</summary>
        public bool AddMoves(int amount) => ApplyMoveBonus(amount, Progress != null) == HelpResult.Applied;

        /// <summary>Only the automatic first-use lesson is exempt from the star cap.</summary>
        public HelpResult AddMovesForTutorial() =>
            ApplyMoveBonus(PlayerProgress.ExtraMovesAmount, false, tutorial: true);

        /// <summary>Purchases and applies three moves to the active attempt.</summary>
        public HelpResult UseExtraMoves() => ApplyMoveBonus(PlayerProgress.ExtraMovesAmount, true);

        private HelpResult ApplyMoveBonus(int amount, bool paid, bool tutorial = false)
        {
            if (dispatching || IsIntroPlaying || Current == null || Current.Moves.BonusUsed || amount <= 0 ||
                (Current.Status != GameState.Playing && Current.Status != GameState.Lost) ||
                (paid && (Progress == null || amount != PlayerProgress.ExtraMovesAmount)))
            {
                return HelpResult.Unavailable;
            }

            var result = HelpResult.Unavailable;
            Dispatch(() =>
            {
                result = paid ? Progress.SpendExtraMoves() : HelpResult.Applied;
                if (result != HelpResult.Applied)
                {
                    return;
                }

                var level = Current;
                level.Moves.AddMoves(amount);
                level.TutorialBonusUsed = tutorial;
                var previous = level.Status;
                level.Status = GameState.Playing;
                Progress?.Checkpoint(level);
                if (paid)
                {
                    Events.EconomyChanged(Progress);
                }

                Events.AddedMoves(new MovesAddedEvent(level.LevelId, amount));
                Events.Moves(new MoveCountEvent(level, level.MovesUsed));
                if (previous != level.Status)
                {
                    Events.State(new GameStateEvent(level, previous));
                }
            });
            return result;
        }

        private void PublishMoods(LevelRuntime level, PlantMood[] previousMoods = null)
        {
            var occupancy = level.OccupancySnapshot();
            for (var plant = 0; plant < level.PlantCount; plant++)
            {
                var total = level.Definition.plants[plant].needs.Count;
                var satisfied = 0;
                if (level.PositionOf(plant) >= 0)
                {
                    foreach (var need in level.Definition.plants[plant].needs)
                    {
                        if (NeedEvaluator.EvaluateNeed(need, level.PositionOf(plant), level.Definition, occupancy))
                        {
                            satisfied++;
                        }
                    }
                }

                var mood = level.MoodOf(plant);
                var update = new PlantMoodChangedEvent(level.LevelId, level.PlantIdAt(plant), mood, satisfied, total);
                Events.MoodChanged(update);
                if (previousMoods != null && mood == PlantMood.Happy && previousMoods[plant] != PlantMood.Happy)
                {
                    Events.Cheered(update);
                }
            }
        }

        private static int CalculateStars(LevelRuntime level)
        {
            if (level.Moves.BonusUsed && !level.TutorialBonusUsed)
            {
                return 1;
            }

            if (level.MovesUsed <= level.Definition.threeStarMoves)
            {
                return 3;
            }

            if (level.MovesUsed <= level.Definition.twoStarMoves)
            {
                return 2;
            }

            return 1;
        }

        /// <summary>Places one plant according to a valid solution without spending a move.</summary>
        public bool RequestHint() => ApplyHint(Progress != null) == HelpResult.Applied;

        /// <summary>Purchases and applies a hint when the solver finds a valid placement.</summary>
        public HelpResult UseHint() => ApplyHint(true);

        public HelpResult TutorialHint() => ApplyHint(false);

        private HelpResult ApplyHint(bool paid)
        {
            if (dispatching || IsIntroPlaying || Current == null || Current.Status != GameState.Playing ||
                (paid && Progress == null))
            {
                return HelpResult.Unavailable;
            }

            var outcome = HelpResult.Unavailable;
            Dispatch(() =>
            {
                var level = Current;
                var result = LevelSolver.SolveClosest(level.Definition, level.OccupancySnapshot());
                if (!result.Solved)
                {
                    return;
                }

                for (var plant = 0; plant < result.Solution.Length; plant++)
                {
                    var targetId = result.Solution[plant].slotId;
                    for (var slot = 0; slot < level.SlotCount; slot++)
                    {
                        if (level.SlotIdAt(slot) != targetId || level.PositionOf(plant) == slot)
                        {
                            continue;
                        }

                        outcome = paid ? Progress.SpendHint() : HelpResult.Applied;
                        if (outcome == HelpResult.Applied)
                        {
                            var placement = new PlacementEvent(level, plant, slot, PlacementRejection.None);
                            Commit(level, placement, false, true, paid);
                        }

                        return;
                    }
                }
            });
            return outcome;
        }

        /// <summary>Returns all plants to the tray while retaining spent moves.</summary>
        public void Restart()
        {
            Dispatch(() =>
            {
                var level = Current;
                if (level == null || IsIntroPlaying)
                {
                    return;
                }

                var previous = level.Status;
                level.ResetBoard();
                var conditions = evaluator.Evaluate(level);
                level.Status = winLoss.Evaluate(conditions.AllSatisfied, level.Moves);
                Progress?.Checkpoint(level);
                Events.Moves(new MoveCountEvent(level, level.MovesUsed));
                Events.Conditions(conditions);
                PublishMoods(level);
                if (previous != level.Status)
                {
                    Events.State(new GameStateEvent(level, previous));
                }

                Events.Restarted(level);
            });
        }

        /// <summary>Changes the pause state of an active level.</summary>
        public void SetPaused(bool paused)
        {
            Dispatch(() =>
            {
                var level = Current;
                if (level == null || IsIntroPlaying || level.Status == GameState.Won || level.Status == GameState.Lost)
                {
                    return;
                }

                var previous = level.Status;
                level.Status = paused ? GameState.Paused : GameState.Playing;
                if (previous != level.Status)
                {
                    Events.State(new GameStateEvent(level, previous));
                }
            });
        }
    }
}
