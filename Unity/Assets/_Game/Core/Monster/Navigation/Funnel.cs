using System.Collections.Generic;
using UnityEngine;

namespace Tohannic.Core.Monster
{
    internal static class Funnel
    {
        public static void Build(
            Vector3 start,
            Vector3 goal,
            IReadOnlyList<NavMeshGraph.Portal> portals,
            List<Vector3> path
        )
        {
            path.Clear();
            path.Add(start);
            Vector3 apex = start;
            Vector3 left = start;
            Vector3 right = start;
            int leftIndex = -1;
            int rightIndex = -1;

            for (int i = 0; i <= portals.Count; i++)
            {
                var portal = i == portals.Count ? new NavMeshGraph.Portal(goal, goal) : portals[i];

                // Tighten each side. If the sides cross, emit the opposite corner and restart there.
                if (NavMeshGraph.Area(apex, right, portal.Right) >= 0f)
                {
                    if (apex == right || NavMeshGraph.Area(apex, left, portal.Right) < 0f)
                    {
                        right = portal.Right;
                        rightIndex = i;
                    }
                    else
                    {
                        Restart(left, leftIndex, ref i);
                        continue;
                    }
                }

                if (NavMeshGraph.Area(apex, left, portal.Left) <= 0f)
                {
                    if (apex == left || NavMeshGraph.Area(apex, right, portal.Left) > 0f)
                    {
                        left = portal.Left;
                        leftIndex = i;
                    }
                    else
                    {
                        Restart(right, rightIndex, ref i);
                    }
                }
            }

            if (path[^1] != goal)
            {
                path.Add(goal);
            }

            void Restart(Vector3 corner, int index, ref int portalIndex)
            {
                if (path[^1] != corner)
                {
                    path.Add(corner);
                }

                apex = left = right = corner;
                portalIndex = leftIndex = rightIndex = index;
            }
        }
    }
}
