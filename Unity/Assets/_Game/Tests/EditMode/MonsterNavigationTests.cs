namespace Project.Tests.EditMode
{
    using System.Collections.Generic;
    using NUnit.Framework;
    using Project.Monster;
    using UnityEngine;

    /// <summary>Tests the behavior of monster navigation.</summary>
    public sealed class MonsterNavigationTests
    {
        /// <summary>
        /// Verifies that a star and funnel follow the corridor around an
        /// obstacle.
        /// </summary>
        [Test]
        public void AStarAndFunnelFollowTheCorridorAroundAnObstacle()
        {
            // Three adjacent squares form an L. The direct segment crosses the
            // missing square.
            Vector3[] vertices =
            {
                V(0, 0),
                V(1, 0),
                V(1, 1),
                V(0, 1),
                V(1, 0),
                V(2, 0),
                V(2, 1),
                V(1, 1),
                V(1, 1),
                V(2, 1),
                V(2, 2),
                V(1, 2),
            };
            int[] indices =
            {
                0,
                1,
                2,
                0,
                2,
                3,
                4,
                5,
                6,
                4,
                6,
                7,
                8,
                9,
                10,
                8,
                10,
                11,
            };
            MonsterNavigation navigation = new MonsterNavigation(
                vertices,
                indices
            );
            List<Vector3> path = new List<Vector3>();
            Vector3 start = V(.2f, .8f),
                goal = V(1.2f, 1.8f);
            Assert.That(navigation.TryPath(start, goal, path, .01f), Is.True);
            Assert.That(path.Count, Is.GreaterThanOrEqualTo(2));
            foreach (Vector3 waypoint in path)
            {
                int samples = Mathf.Max(
                    1,
                    Mathf.CeilToInt(Vector3.Distance(start, waypoint) / .025f)
                );
                for (int i = 0; i <= samples; i++)
                {
                    Assert.That(
                        navigation.TryProject(
                            Vector3.Lerp(start, waypoint, (float)i / samples),
                            .001f,
                            out _
                        ),
                        Is.True
                    );
                }

                start = waypoint;
            }

            Assert.That(Vector3.Distance(start, goal), Is.LessThan(.001f));
        }

        /// <summary>
        /// Verifies that a star rejects disconnected and out of bounds
        /// destinations.
        /// </summary>
        [Test]
        public void AStarRejectsDisconnectedAndOutOfBoundsDestinations()
        {
            MonsterNavigation nav = new MonsterNavigation(
                new[] { V(0, 0), V(1, 0), V(0, 1), V(3, 0), V(4, 0), V(3, 1) },
                new[] { 0, 1, 2, 3, 4, 5 }
            );
            List<Vector3> path = new List<Vector3>();
            Assert.That(
                nav.TryPath(V(.2f, .2f), V(3.2f, .2f), path, .02f),
                Is.False
            );
            Assert.That(
                nav.TryPath(V(.2f, .2f), V(9, 9), path, .02f),
                Is.False
            );
            Assert.That(path, Is.Empty);
        }

        /// <summary>Computes v.</summary>
        /// <param name="x">The X coordinate.</param>
        /// <param name="z">The Z coordinate.</param>
        /// <returns>The resulting vector 3.</returns>
        private static Vector3 V(float x, float z) => new(x, 0, z);
    }
}
