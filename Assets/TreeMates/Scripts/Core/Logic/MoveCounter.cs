using System;
namespace TreeMates
{
    public sealed class MoveCounter
    {
        public int Count { get; private set; }
        public int Limit { get; private set; }
        public int Remaining => Math.Max(0,Limit-Count);
        public bool Exhausted => Count>=Limit;
        public bool BonusUsed { get; private set; }
        internal MoveCounter(int limit) { if(limit<1) throw new ArgumentOutOfRangeException(nameof(limit)); Limit=limit; }
        internal void Restore(int count, bool bonusUsed)
        {
            Count = count;
            if (bonusUsed)
            {
                AddMoves(PlayerProgress.ExtraMovesAmount);
            }
        }

        internal void Increment() { Count++; }
        internal void Reset() { Count=0; BonusUsed=false; }
        internal void AddLimit(int amount) { if(amount>0) Limit += amount; }
        internal bool AddMoves(int amount)
        {
            if (BonusUsed || amount <= 0)
            {
                return false;
            }

            BonusUsed = true;
            AddLimit(amount);
            return true;
        }
    }
}



