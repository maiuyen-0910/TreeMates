using System;

namespace TreeMates
{
    public sealed class SolverResult
    {
        public ReferencePlacement[] Solution { get; internal set; } = Array.Empty<ReferencePlacement>();
        public int SolutionCount { get; internal set; }
        public bool TimedOut { get; internal set; }
        public bool ReachedSolutionLimit { get; internal set; }
        public bool Solved => SolutionCount > 0;
    }
}
