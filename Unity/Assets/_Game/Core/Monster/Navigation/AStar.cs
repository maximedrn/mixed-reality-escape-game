using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tohannic.Core.Monster
{
    internal static class AStar
    {
        public static bool TryFind(NavMeshGraph graph, int start, int goal, List<int> corridor)
        {
            corridor.Clear();
            var triangles = graph.Triangles;
            var costs = new float[triangles.Count];
            var previous = new int[triangles.Count];
            var closed = new bool[triangles.Count];
            Array.Fill(costs, float.PositiveInfinity);
            costs[start] = 0f;

            // Node ID breaks priority ties without losing nodes that share a score.
            var open = new SortedSet<(float Priority, int Node)> { (Estimate(start), start) };
            while (open.Count != 0)
            {
                var next = open.Min;
                open.Remove(next);
                int current = next.Node;
                if (current == goal)
                {
                    for (int node = goal; node != start; node = previous[node])
                    {
                        corridor.Add(node);
                    }

                    corridor.Add(start);
                    corridor.Reverse();
                    return true;
                }

                closed[current] = true;
                foreach (NavMeshGraph.Link link in triangles[current].Links)
                {
                    int neighbor = link.Neighbor;
                    float cost = costs[current] + link.Cost;
                    if (closed[neighbor] || cost >= costs[neighbor])
                    {
                        continue;
                    }

                    float estimate = Estimate(neighbor);
                    open.Remove((costs[neighbor] + estimate, neighbor));
                    costs[neighbor] = cost;
                    previous[neighbor] = current;
                    open.Add((cost + estimate, neighbor));
                }
            }

            return false;

            float Estimate(int triangle) => Vector3.Distance(triangles[triangle].Center, triangles[goal].Center);
        }
    }
}
