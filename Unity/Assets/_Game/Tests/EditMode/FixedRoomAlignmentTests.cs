namespace Project.Tests.EditMode
{
    using NUnit.Framework;
    using Project.Spatial.Infrastructure;
    using UnityEngine;

    /// <summary>Tests the behavior of fixed room alignment.</summary>
    public sealed class FixedRoomAlignmentTests
    {
        private static readonly Vector3[] _source =
        {
            new(0, 0, 0),
            new(2, 0, 0),
            new(0, 2, 3),
            new(2, 1, 3),
        };

        /// <summary>
        /// Verifies that rigid yaw and translation keep all anchor
        /// correspondences aligned.
        /// </summary>
        [Test]
        public void RigidYawAndTranslationKeepAllAnchorCorrespondencesAligned()
        {
            Quaternion rotation = Quaternion.Euler(0, 73f, 0);
            Vector3 translation = new(1.7f, -.3f, 2.4f);
            Vector3[] target = System.Array.ConvertAll(
                _source,
                point => (rotation * point) + translation
            );
            Assert.That(
                FixedRoomAlignment.TrySolve(
                    _source,
                    target,
                    out Pose pose,
                    out float error
                ),
                Is.True
            );
            Assert.That(error, Is.LessThan(.0001f));
            Assert.That(
                Vector3.Distance(pose.position, translation),
                Is.LessThan(.0001f)
            );
            Assert.That(
                Quaternion.Angle(pose.rotation, rotation),
                Is.LessThan(.01f)
            );
        }

        /// <summary>
        /// Verifies that invalid or inconsistent anchors do not authorize a
        /// room snap.
        /// </summary>
        [Test]
        public void InvalidOrInconsistentAnchorsDoNotAuthorizeARoomSnap()
        {
            Vector3[] target = (Vector3[])_source.Clone();
            target[0] += Vector3.right * 2f;
            Assert.That(
                FixedRoomAlignment.TrySolve(_source, target, out _, out _),
                Is.False
            );
            target[0] = new Vector3(float.NaN, 0, 0);
            Assert.That(
                FixedRoomAlignment.TrySolve(
                    _source,
                    target,
                    out _,
                    out float error
                ),
                Is.False
            );
            Assert.That(float.IsPositiveInfinity(error), Is.True);
            Assert.That(
                FixedRoomAlignment.TrySolve(_source, null, out _, out _),
                Is.False
            );
        }
    }
}
