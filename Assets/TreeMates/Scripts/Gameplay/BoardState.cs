namespace TreeMates
{
    public sealed class BoardState
    {
        private readonly GameManager game;
        public int MovesUsed => game.Current.MovesUsed;
        public int MoveLimit => game.Current.MoveLimit;
        public GameState Status => game.Current.Status;
        public bool IsComplete => game.Current.IsComplete;
        public bool IsFailed => game.Current.IsFailed;
        /// <summary>Creates a board from authored level data.</summary>
        public BoardState(LevelDefinition definition)
        {
            game = new GameManager();
            game.LoadLevel(definition);
        }
        public int PositionOf(int plant) => game.Current.PositionOf(plant);
        public bool TryPlace(int plant,int slot) => game.TryPlace(plant,slot);
        public void SetPaused(bool value) { game.SetPaused(value); }
        public void Reset() { game.Restart(); }
    }
}
