using System;
using System.Collections.Generic;
using UnityEngine;

namespace SharedGazeLabyrinth.Labyrinth
{
    [Flags]
    public enum WallFlags
    {
        None = 0,
        North = 1 << 0,
        East = 1 << 1,
        South = 1 << 2,
        West = 1 << 3,
        All = North | East | South | West
    }

    public class MazeData
    {
        public int Width { get; }
        public int Height { get; }
        public float CellSize { get; }
        public WallFlags[,] Walls { get; }
        public Vector2Int StartCell { get; }
        public Vector2Int GoalCell { get; }

        public MazeData(int width, int height, float cellSize, Vector2Int start, Vector2Int goal)
        {
            Width = width;
            Height = height;
            CellSize = cellSize;
            StartCell = start;
            GoalCell = goal;
            Walls = new WallFlags[width, height];

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    Walls[x, y] = WallFlags.All;
                }
            }
        }

        public bool InBounds(Vector2Int cell)
        {
            return cell.x >= 0 && cell.x < Width && cell.y >= 0 && cell.y < Height;
        }

        public bool HasWall(int x, int y, WallFlags dir)
        {
            return (Walls[x, y] & dir) != 0;
        }

        public Vector3 CellToWorld(Vector2Int cell, float yHeight = 0f)
        {
            float originX = -(Width * CellSize) * 0.5f + CellSize * 0.5f;
            float originZ = -(Height * CellSize) * 0.5f + CellSize * 0.5f;
            return new Vector3(originX + cell.x * CellSize, yHeight, originZ + cell.y * CellSize);
        }

        public Vector2Int WorldToCell(Vector3 worldPos)
        {
            float originX = -(Width * CellSize) * 0.5f;
            float originZ = -(Height * CellSize) * 0.5f;
            int cx = Mathf.Clamp(Mathf.FloorToInt((worldPos.x - originX) / CellSize), 0, Width - 1);
            int cy = Mathf.Clamp(Mathf.FloorToInt((worldPos.z - originZ) / CellSize), 0, Height - 1);
            return new Vector2Int(cx, cy);
        }

        /// <summary>
        /// Computes shortest path from <paramref name="from"/> to <paramref name="to"/> using BFS.
        /// </summary>
        public List<Vector2Int> FindShortestPath(Vector2Int from, Vector2Int to)
        {
            var queue = new Queue<Vector2Int>();
            var cameFrom = new Dictionary<Vector2Int, Vector2Int>();
            var visited = new HashSet<Vector2Int> { from };
            queue.Enqueue(from);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                if (current == to)
                {
                    break;
                }

                foreach (var neighbor in GetAccessibleNeighbors(current))
                {
                    if (visited.Add(neighbor))
                    {
                        cameFrom[neighbor] = current;
                        queue.Enqueue(neighbor);
                    }
                }
            }

            var path = new List<Vector2Int>();
            if (!visited.Contains(to))
            {
                return path;
            }

            var step = to;
            while (step != from)
            {
                path.Add(step);
                step = cameFrom[step];
            }
            path.Add(from);
            path.Reverse();
            return path;
        }

        public List<Vector2Int> GetAccessibleNeighbors(Vector2Int cell)
        {
            var result = new List<Vector2Int>(4);
            if (!HasWall(cell.x, cell.y, WallFlags.North) && cell.y + 1 < Height)
                result.Add(new Vector2Int(cell.x, cell.y + 1));
            if (!HasWall(cell.x, cell.y, WallFlags.East) && cell.x + 1 < Width)
                result.Add(new Vector2Int(cell.x + 1, cell.y));
            if (!HasWall(cell.x, cell.y, WallFlags.South) && cell.y - 1 >= 0)
                result.Add(new Vector2Int(cell.x, cell.y - 1));
            if (!HasWall(cell.x, cell.y, WallFlags.West) && cell.x - 1 >= 0)
                result.Add(new Vector2Int(cell.x - 1, cell.y));
            return result;
        }
    }

    public static class MazeGenerator
    {
        private static readonly (Vector2Int offset, WallFlags currentWall, WallFlags neighborWall)[] Directions =
        {
            (new Vector2Int(0, 1), WallFlags.North, WallFlags.South),
            (new Vector2Int(1, 0), WallFlags.East, WallFlags.West),
            (new Vector2Int(0, -1), WallFlags.South, WallFlags.North),
            (new Vector2Int(-1, 0), WallFlags.West, WallFlags.East)
        };

        /// <summary>
        /// Generates a planar maze using iterative randomized depth-first search (Recursive Backtracker).
        /// </summary>
        public static MazeData Generate(int width, int height, float cellSize, int seed)
        {
            width = Mathf.Max(3, width);
            height = Mathf.Max(3, height);

            var start = new Vector2Int(0, 0);
            var goal = new Vector2Int(width - 1, height - 1);
            var maze = new MazeData(width, height, cellSize, start, goal);

            var rng = new System.Random(seed);
            var visited = new bool[width, height];
            var stack = new Stack<Vector2Int>();

            visited[start.x, start.y] = true;
            stack.Push(start);

            var candidates = new List<int>(4);

            while (stack.Count > 0)
            {
                var current = stack.Peek();
                candidates.Clear();

                for (int i = 0; i < Directions.Length; i++)
                {
                    var next = current + Directions[i].offset;
                    if (maze.InBounds(next) && !visited[next.x, next.y])
                    {
                        candidates.Add(i);
                    }
                }

                if (candidates.Count == 0)
                {
                    stack.Pop();
                    continue;
                }

                int chosenIdx = candidates[rng.Next(candidates.Count)];
                var dir = Directions[chosenIdx];
                var chosenCell = current + dir.offset;

                maze.Walls[current.x, current.y] &= ~dir.currentWall;
                maze.Walls[chosenCell.x, chosenCell.y] &= ~dir.neighborWall;

                visited[chosenCell.x, chosenCell.y] = true;
                stack.Push(chosenCell);
            }

            return maze;
        }
    }
}
