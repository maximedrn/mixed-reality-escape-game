namespace Project.Tests.EditMode
{
    using NUnit.Framework;
    using Project.Monster;
    using UnityEngine;

    /// <summary>Verifies the generic two-segment contact solver.</summary>
    public sealed class MonsterLimbSolverTests
    {
        /// <summary>Keeps the knee forward through a straight pose.</summary>
        [Test]
        public void UsesForwardPoleAtLegExtension()
        {
            Assert.That(
                MonsterLimbSolver.TrySolveWithPole(
                    Vector3.up * 2f,
                    Vector3.up,
                    Vector3.zero,
                    (Vector3.up * .2f, Vector3.forward),
                    .001f,
                    out Vector3 knee,
                    out Vector3 foot
                ),
                Is.True
            );
            Assert.That(knee.z, Is.GreaterThan(0f));
            Assert.That(knee.x, Is.EqualTo(0f).Within(.001f));
            Assert.That(foot.y, Is.EqualTo(.2f).Within(.001f));
        }

        /// <summary>Reaches a surface with fixed segment lengths.</summary>
        [Test]
        public void ReachesTargetAtOriginalLengths()
        {
            Vector3 shoulder = Vector3.zero;
            Vector3 elbow = new(0f, -1f, 0f);
            Vector3 hand = new(1f, -1f, 0f);
            Vector3 target = new(0f, -1f, 1f);
            Assert.That(
                MonsterLimbSolver.TrySolve(
                    shoulder,
                    elbow,
                    hand,
                    target,
                    0.001f,
                    out Vector3 solvedElbow,
                    out Vector3 solvedHand
                ),
                Is.True
            );
            Assert.That(
                Vector3.Distance(shoulder, solvedElbow),
                Is.EqualTo(1f).Within(.001f)
            );
            Assert.That(
                Vector3.Distance(solvedElbow, solvedHand),
                Is.EqualTo(1f).Within(.001f)
            );
            Assert.That(
                Vector3.Distance(target, solvedHand),
                Is.LessThan(.001f)
            );
        }

        /// <summary>Clamps an unreachable surface to the arm reach.</summary>
        [Test]
        public void PreservesLengthBeyondReach()
        {
            Assert.That(
                MonsterLimbSolver.TrySolve(
                    Vector3.zero,
                    Vector3.down,
                    new Vector3(1f, -1f, 0f),
                    new Vector3(3f, 0f, 0f),
                    0.001f,
                    out Vector3 elbow,
                    out Vector3 hand
                ),
                Is.True
            );
            Assert.That(elbow.magnitude, Is.EqualTo(1f).Within(.001f));
            Assert.That(
                Vector3.Distance(elbow, hand),
                Is.EqualTo(1f).Within(.001f)
            );
            Assert.That(hand.magnitude, Is.LessThan(2f));
        }
    }
}
