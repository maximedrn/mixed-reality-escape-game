namespace Project.Puzzles
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using static Project.Puzzles.EscapeMechanicConstants;
    using Random = System.Random;

    /// <summary>
    /// A procedural perfect maze with traps off its solution path.
    /// </summary>
    public sealed class BallMazeLayout
    {
        private static readonly (int X, int Y)[] _directions =
        {
            (1, 0),
            (0, 1),
            (-1, 0),
            (0, -1),
        };

        private readonly int[] _open = new int[MazeSide * MazeSide];
        private readonly int[] _parents = new int[MazeSide * MazeSide];

        /// <summary>
        /// Initializes a new instance of the
        /// <see cref="BallMazeLayout"/> class.
        /// </summary>
        /// <param name="random">The random state of the current run.</param>
        public BallMazeLayout(Random random)
        {
            Array.Fill(this._parents, -1);
            this._parents[0] = 0;
            this.Carve(random);
            List<int>[] choices = Enumerable
                .Range(1, this._open.Length - 1)
                .Select(index => this.RouteTo(index))
                .Where(route => route.Count <= this._open.Length - MazePits)
                .OrderByDescending(route => route.Count)
                .ToArray();
            this.Solution = choices[0];
            this.Traps = Enumerable
                .Range(1, this._open.Length - 1)
                .Where(index => !this.Solution.Contains(index))
                .OrderBy(_ => random.Next())
                .Take(MazePits)
                .ToArray();
        }

        /// <summary>
        /// Gets the complete route from the start to the exit.
        /// </summary>
        public IReadOnlyList<int> Solution { get; }

        /// <summary>Gets the off-route trap cells.</summary>
        public IReadOnlyList<int> Traps { get; }

        /// <summary>Gets the exit cell.</summary>
        public int Exit => this.Solution[^1];

        /// <summary>Checks an internal east or north partition.</summary>
        /// <param name="cell">The coordinate in row-major order.</param>
        /// <param name="north">
        /// Whether to test the north rather than east wall.
        /// </param>
        /// <returns>Whether a solid wall separates the cells.</returns>
        public bool Wall(int cell, bool north) =>
            (this._open[cell] & (1 << (north ? 1 : 0))) == 0;

        /// <summary>Returns the grid neighbors within the tray.</summary>
        /// <param name="cell">The currently visited tile.</param>
        /// <returns>The adjacent cells and their direction indices.</returns>
        private static IEnumerable<Direction> Neighbors(int cell)
        {
            for (int i = 0; i < _directions.Length; i++)
            {
                int x = (cell % MazeSide) + _directions[i].X;
                int y = (cell / MazeSide) + _directions[i].Y;
                if (x >= 0 && y >= 0 && x < MazeSide && y < MazeSide)
                {
                    yield return new Direction(i, (y * MazeSide) + x);
                }
            }
        }

        /// <summary>
        /// Carves a connected graph by depth-first expansion.
        /// </summary>
        /// <param name="random">
        /// The generator choosing unexplored edges.
        /// </param>
        private void Carve(Random random)
        {
            Stack<int> path = new();
            path.Push(0);
            while (path.TryPeek(out int cell))
            {
                Direction[] next = Neighbors(cell)
                    .Where(edge => this._parents[edge.Cell] < 0)
                    .ToArray();
                if (next.Length == 0)
                {
                    path.Pop();
                    continue;
                }

                Direction chosen = next[random.Next(next.Length)];
                this._open[cell] |= 1 << chosen.Outward;
                this._open[chosen.Cell] |=
                    1
                    << (
                        (
                            chosen.Outward
                            + Project
                                .Core
                                .Constants
                                .UnitConstants
                                .DiameterFactor
                        ) % _directions.Length
                    );
                this._parents[chosen.Cell] = cell;
                path.Push(chosen.Cell);
            }
        }

        /// <summary>
        /// Reconstructs the unique carved path to a candidate exit.
        /// </summary>
        /// <param name="cell">The proposed destination.</param>
        /// <returns>The route from the starting tile.</returns>
        private List<int> RouteTo(int cell)
        {
            List<int> route = new();
            while (cell != 0)
            {
                route.Add(cell);
                cell = this._parents[cell];
            }

            route.Add(0);
            route.Reverse();
            return route;
        }

        /// <summary>One grid edge in cardinal order.</summary>
        private readonly struct Direction
        {
            /// <summary>
            /// Initializes a new instance of the
            /// <see cref="Direction"/> struct.
            /// </summary>
            /// <param name="outward">The direction index.</param>
            /// <param name="cell">The neighboring cell.</param>
            internal Direction(int outward, int cell)
            {
                this.Outward = outward;
                this.Cell = cell;
            }

            /// <summary>Gets the edge direction.</summary>
            internal int Outward { get; }

            /// <summary>Gets the adjacent cell index.</summary>
            internal int Cell { get; }
        }
    }
}
