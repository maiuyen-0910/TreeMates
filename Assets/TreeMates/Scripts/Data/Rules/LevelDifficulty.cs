using System;
using System.Linq;

namespace TreeMates
{
    public sealed class LevelDifficulty
    {
        public const int SolutionLimit = 50;
        public SolverResult Search { get; private set; }
        public double AverageNeeds { get; private set; }
        public int EstimatedMinimumMoves { get; private set; }
        public double Score { get; private set; }

        /// <summary>Scores a solvable level from the empty tray using a capped solution count.</summary>
        public static LevelDifficulty Analyze(LevelDefinition level, int timeoutMilliseconds = 500,
            int maximumNodes = int.MaxValue)
        {
            var search = LevelSolver.Solve(level, SolutionLimit, null, timeoutMilliseconds, maximumNodes);
            var average = (level?.plants?.Length ?? 0) == 0 ? 0 :
                level.plants.Average(plant => (double)(plant?.needs?.Count ?? 0));
            // From an empty tray every solution places each plant once: one move per plant (GDD 2.4).
            // Those moves are the same for every layout, so they do not change the difficulty score.
            var moves = search.Solved ? level.plants.Length : -1;
            var score = search.Solved
                ? level.slots.Length * average + 2 * Math.Log(SolutionLimit / (double)search.SolutionCount, 2)
                : double.NaN;
            return new LevelDifficulty
            {
                Search = search,
                AverageNeeds = average,
                EstimatedMinimumMoves = moves,
                Score = score
            };
        }
    }
}
