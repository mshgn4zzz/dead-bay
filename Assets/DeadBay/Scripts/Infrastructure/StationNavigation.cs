using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeadBay.Infrastructure
{
    public class StationNavigation
    {
        public const int SolidLayer = 8;
        public const int SolidMask = 1 << SolidLayer;

        private const float Step = 1f;
        private const int Columns = 23;
        private const int Rows = 153;
        private const int Count = Columns * Rows;
        private const int OriginX = -11;
        private const int OriginZ = -15;

        private readonly bool[] _isWalkable = new bool[Count];
        private readonly int[] _parent = new int[Count];
        private readonly int[] _queue = new int[Count];

        public void Rebuild()
        {
            for (int cell = 0; cell < Count; cell++)
            {
                Vector3 point = GetPosition(cell);
                bool isFloor = Physics.Raycast(point + Vector3.up, Vector3.down, 2f, StationFloor.Mask);
                _isWalkable[cell] = isFloor && Physics.CheckBox(point + Vector3.up * 0.83f,
                    new Vector3(0.39f, 0.75f, 0.39f), Quaternion.identity, SolidMask) == false;
            }
        }

        public void FindPath(Vector3 origin, Vector3 destination, List<Vector3> waypoints)
        {
            waypoints.Clear();
            int first = FindClosestCell(origin);
            int last = FindClosestCell(destination);
            if (first < 0 || last < 0)
            {
                return;
            }

            Array.Fill(_parent, -1);
            _parent[first] = first;
            _queue[0] = first;
            int write = 1;
            for (int read = 0; read < write && _parent[last] < 0; read++)
            {
                int cell = _queue[read];
                int column = cell % Columns;
                int row = cell / Columns;
                AddNeighbor(column + 1, row, cell, ref write);
                AddNeighbor(column - 1, row, cell, ref write);
                AddNeighbor(column, row + 1, cell, ref write);
                AddNeighbor(column, row - 1, cell, ref write);
            }

            if (_parent[last] == -1)
            {
                return;
            }

            for (int cell = last; cell != first; cell = _parent[cell])
            {
                waypoints.Add(GetPosition(cell));
            }

            waypoints.Reverse();
        }

        private static Vector3 GetPosition(int cell)
        {
            return new Vector3(OriginX + (cell % Columns) * Step, 0f, OriginZ + (cell / Columns) * Step);
        }

        private int FindClosestCell(Vector3 point)
        {
            int column = Mathf.RoundToInt((point.x - OriginX) / Step);
            int row = Mathf.RoundToInt((point.z - OriginZ) / Step);
            float bestDistance = float.PositiveInfinity;
            int closest = -1;
            for (int z = Mathf.Max(0, row - 3); z <= Mathf.Min(Rows - 1, row + 3); z++)
            {
                for (int x = Mathf.Max(0, column - 3); x <= Mathf.Min(Columns - 1, column + 3); x++)
                {
                    int cell = z * Columns + x;
                    float distance = (GetPosition(cell) - point).sqrMagnitude;
                    if (_isWalkable[cell] && distance < bestDistance)
                    {
                        bestDistance = distance;
                        closest = cell;
                    }
                }
            }

            return closest;
        }

        private void AddNeighbor(int column, int row, int from, ref int write)
        {
            if (column < 0 || column >= Columns || row < 0 || row >= Rows)
            {
                return;
            }

            int cell = row * Columns + column;
            if (_isWalkable[cell] == false || _parent[cell] != -1)
            {
                return;
            }

            _parent[cell] = from;
            _queue[write] = cell;
            write++;
        }
    }
}
