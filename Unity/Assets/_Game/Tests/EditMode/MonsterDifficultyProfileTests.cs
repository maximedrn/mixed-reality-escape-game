namespace Project.Tests.EditMode
{
    using NUnit.Framework;
    using Project.Monster;

    /// <summary>Tests the behavior of monster difficulty profile.</summary>
    public sealed class MonsterDifficultyProfileTests
    {
        /// <summary>
        /// Verifies that existing difficulty tuning is preserved.
        /// </summary>
        /// <param name="level">The level.</param>
        /// <param name="vision">The vision.</param>
        /// <param name="chase">The chase.</param>
        /// <param name="cooldown">The cooldown.</param>
        [TestCase(0, 58f, .58f, 3.5f)]
        [TestCase(1, 58f, .58f, 3.5f)]
        [TestCase(2, 70.33333f, .6866667f, 2.9666667f)]
        [TestCase(3, 82.66667f, .7933333f, 2.4333333f)]
        [TestCase(4, 95f, .9f, 1.9f)]
        public void ExistingDifficultyTuningIsPreserved(
            int level,
            float vision,
            float chase,
            float cooldown
        )
        {
            DifficultyProfile profile = DifficultyProfile.Create(level);
            Assert.That(profile.VisionFov, Is.EqualTo(vision).Within(.0001f));
            Assert.That(profile.ChaseSpeed, Is.EqualTo(chase).Within(.0001f));
            Assert.That(
                profile.AttackCooldown,
                Is.EqualTo(cooldown).Within(.0001f)
            );
            Assert.That(profile.AttackRange, Is.EqualTo(1.15f));
            Assert.That(
                profile.AttackDistance,
                Is.LessThanOrEqualTo(profile.ChaseDistance)
            );
            Assert.That(
                profile.ChaseDistance,
                Is.LessThanOrEqualTo(profile.InvestigateDistance)
            );
        }

        /// <summary>
        /// Verifies that monster activation defaults are preserved.
        /// </summary>
        /// <param name="level">The level.</param>
        /// <param name="enabled">Whether the feature is enabled.</param>
        [TestCase(0, false)]
        [TestCase(1, true)]
        [TestCase(2, true)]
        [TestCase(3, true)]
        [TestCase(4, true)]
        public void MonsterActivationDefaultsArePreserved(
            int level,
            bool enabled
        )
        {
            Assert.That(
                DifficultyProfile.AllowsMonster(level),
                Is.EqualTo(enabled)
            );
        }
    }
}
