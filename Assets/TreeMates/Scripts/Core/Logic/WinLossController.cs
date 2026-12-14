namespace TreeMates
{
    public sealed class WinLossController
    {
        public GameState Evaluate(bool allConditionsSatisfied,MoveCounter moves)
        { return allConditionsSatisfied ? GameState.Won : moves.Exhausted ? GameState.Lost : GameState.Playing; }
    }
}
