using System;
using System.Collections.Generic;
using UnityEngine;

namespace RoomGeneration.Architecture.Decoration
{
    internal sealed class DecorationPassages
    {
        private const float Step = 0.25f;
        public const float PlayerRadius = 0.35f;
        public const float PlayerHeight = 1.8f;

        private readonly Rect _floor;
        private readonly int _width;
        private readonly int _depth;
        private readonly int _spawn;
        private readonly List<int> _accessPoints = new();
        private bool[] _blocked;
        private bool[] _reachable;

        public DecorationPassages(Rect floor, Vector3 spawn, Predicate<Vector3> inside, List<Bounds> obstacles)
        {
            _floor = floor;
            _width = Mathf.CeilToInt(floor.width / Step);
            _depth = Mathf.CeilToInt(floor.height / Step);
            _spawn = Cell(spawn);
            _blocked = new bool[_width * _depth];
            for (int i = 0; i < _blocked.Length; i++)
            {
                _blocked[i] = !inside(Center(i));
            }

            foreach (Bounds obstacle in obstacles)
            {
                Block(_blocked, obstacle);
            }

            _reachable = Flood(_blocked);
        }

        public bool ProtectAccess(Vector3 position)
        {
            int cell = Cell(position);
            if (cell < 0 || !_reachable[cell])
            {
                return false;
            }

            _accessPoints.Add(cell);
            return true;
        }

        public bool TryPlace(Bounds volume)
        {
            bool[] blocked = (bool[])_blocked.Clone();
            Block(blocked, volume);
            bool[] reachable = Flood(blocked);

            // Furniture may occupy floor cells, but it may not split the remaining walkable area.
            for (int i = 0; i < blocked.Length; i++)
            {
                if (_reachable[i] && !blocked[i] && !reachable[i])
                {
                    return false;
                }
            }

            foreach (int point in _accessPoints)
            {
                if (!reachable[point])
                {
                    return false;
                }
            }

            if (_spawn < 0 || !reachable[_spawn])
            {
                return false;
            }

            _blocked = blocked;
            _reachable = reachable;
            return true;
        }

        private void Block(bool[] blocked, Bounds volume)
        {
            // Half a cell of padding keeps continuous steps between adjacent centers clear.
            float padding = PlayerRadius + (Step * 0.5f);
            for (int i = 0; i < blocked.Length; i++)
            {
                Vector3 point = Center(i);
                if (
                    point.x >= volume.min.x - padding
                    && point.x <= volume.max.x + padding
                    && point.z >= volume.min.z - padding
                    && point.z <= volume.max.z + padding
                )
                {
                    blocked[i] = true;
                }
            }
        }

        private bool[] Flood(bool[] blocked)
        {
            bool[] reached = new bool[blocked.Length];
            if (_spawn < 0 || blocked[_spawn])
            {
                return reached;
            }

            var queue = new Queue<int>();
            Visit(_spawn);
            while (queue.TryDequeue(out int cell))
            {
                int column = cell % _width;
                int row = cell / _width;
                if (column > 0)
                {
                    Visit(cell - 1);
                }

                if (column + 1 < _width)
                {
                    Visit(cell + 1);
                }

                if (row > 0)
                {
                    Visit(cell - _width);
                }

                if (row + 1 < _depth)
                {
                    Visit(cell + _width);
                }
            }

            return reached;

            void Visit(int cell)
            {
                if (!blocked[cell] && !reached[cell])
                {
                    reached[cell] = true;
                    queue.Enqueue(cell);
                }
            }
        }

        private int Cell(Vector3 position)
        {
            int column = Mathf.FloorToInt((position.x - _floor.xMin) / Step);
            int row = Mathf.FloorToInt((position.z - _floor.yMin) / Step);
            return column >= 0 && column < _width && row >= 0 && row < _depth ? (row * _width) + column : -1;
        }

        private Vector3 Center(int cell) =>
            new(_floor.xMin + (((cell % _width) + 0.5f) * Step), 0f, _floor.yMin + (((cell / _width) + 0.5f) * Step));
    }
}
