using System.Collections.Generic;
using UnityEngine;

namespace TreeMates
{
    public sealed class BoardConditions
    {
        public bool IsWet { get; }
        public bool IsLit { get; }
        public bool IsEdge { get; }
        public bool IsTop { get; }
        public bool IsBottom { get; }
        public IReadOnlyList<int> Neighbours { get; }

        /// <summary>Computes environment, location and orthogonal neighbours for a pot.</summary>
        public BoardConditions(LevelDefinition level, int slot)
        {
            var position = level.slots[slot].gridPosition;
            var rows = new List<int>();
            var columns = new List<int>();
            var neighbours = new List<int>();
            foreach (var item in level.slots)
            {
                rows.Add(item.gridPosition.y);
                columns.Add(item.gridPosition.x);
            }

            var top = Min(rows);
            var bottom = Max(rows);
            // GDD 4: the edge frame is the pots' own bounds; lamps and sprayers do not widen it.
            IsEdge = position.x == Min(columns) || position.x == Max(columns) || position.y == top || position.y == bottom;
            IsTop = position.y == top;
            IsBottom = position.y == bottom;
            for (var index = 0; index < level.slots.Length; index++)
            {
                var other = level.slots[index].gridPosition;
                if (Mathf.Abs(other.x - position.x) + Mathf.Abs(other.y - position.y) == 1)
                {
                    neighbours.Add(index);
                }
            }

            Neighbours = neighbours.AsReadOnly();
            IsWet = level.environment == EnvironmentType.Rain && !Contains(level.rainCovered, position)
                || level.environment == EnvironmentType.Spray && InCells(level.sprayCells, position);
            IsLit = level.environment == EnvironmentType.Night && InCells(level.lampCells, position);
        }

        private static int Min(List<int> values)
        {
            var result = values[0];
            foreach (var value in values)
            {
                result = Mathf.Min(result, value);
            }

            return result;
        }

        private static int Max(List<int> values)
        {
            var result = values[0];
            foreach (var value in values)
            {
                result = Mathf.Max(result, value);
            }

            return result;
        }

        private static bool Contains(GridCellReference[] cells, Vector2Int position)
        {
            if (cells == null)
            {
                return false;
            }

            foreach (var cell in cells)
            {
                if (cell != null && cell.gridPosition == position)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool InCells(GridCellReference[] cells, Vector2Int position)
        {
            if (cells == null)
            {
                return false;
            }

            foreach (var cell in cells)
            {
                if (cell != null && Mathf.Max(Mathf.Abs(cell.gridPosition.x - position.x), Mathf.Abs(cell.gridPosition.y - position.y)) <= 1)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
