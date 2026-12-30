namespace Project.Tests.PlayMode
{
    using NUnit.Framework;
    using Project.Spatial.Infrastructure;
    using UnityEngine;

    /// <summary>Tests the behavior of fixed room furniture LOD.</summary>
    public sealed class FixedRoomFurnitureLodTests
    {
        /// <summary>
        /// Verifies that hysteresis prevents switching when the player moves
        /// near the boundary.
        /// </summary>
        [Test]
        public void LodHysteresisPreventsBoundarySwitching()
        {
            LOD[] levels = new[]
            {
                new LOD(.42f, null),
                new LOD(.17f, null),
                new LOD(0f, null),
            };

            Assert.That(
                FixedRoomFurnitureLod.SelectLevel(levels, -1, .6f),
                Is.EqualTo(0)
            );
            Assert.That(
                FixedRoomFurnitureLod.SelectLevel(levels, 0, .40f),
                Is.EqualTo(0)
            );
            Assert.That(
                FixedRoomFurnitureLod.SelectLevel(levels, 0, .36f),
                Is.EqualTo(1)
            );
            Assert.That(
                FixedRoomFurnitureLod.SelectLevel(levels, 1, .44f),
                Is.EqualTo(1)
            );
            Assert.That(
                FixedRoomFurnitureLod.SelectLevel(levels, 1, .48f),
                Is.EqualTo(0)
            );
            Assert.That(
                FixedRoomFurnitureLod.SelectLevel(levels, 0, .10f),
                Is.EqualTo(2)
            );
            Assert.That(
                FixedRoomFurnitureLod.SelectLevel(levels, 2, .70f),
                Is.EqualTo(0)
            );
        }
    }
}
