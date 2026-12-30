namespace Project.Tests.PlayMode
{
    using System.Collections;
    using NUnit.Framework;
    using Project.Interactions;
    using UnityEngine;
    using UnityEngine.TestTools;

    /// <summary>Validates ownership and limits of item controls.</summary>
    public sealed class ItemContactTests
    {
        /// <summary>Only the owning hand moves the slider.</summary>
        [Test]
        public void KeepsExclusiveSlide()
        {
            GameObject root = new GameObject(nameof(ItemContact));
            try
            {
                Transform lid = new GameObject(nameof(Transform)).transform;
                lid.SetParent(root.transform, false);
                ItemContact point = lid.gameObject.AddComponent<ItemContact>();
                point.BindSlide(lid, .08f);
                object left = new object();
                object right = new object();
                Assert.IsTrue(point.Begin(left, Vector3.zero));
                Assert.IsFalse(point.Begin(right, Vector3.zero));
                point.Slide(Vector3.up);
                Assert.That(
                    lid.localPosition.y,
                    Is.EqualTo(.08f).Within(.0001f)
                );
                point.Release(right);
                Assert.IsFalse(point.Begin(right, Vector3.up));
                point.Release(left);
                Assert.IsTrue(point.Begin(right, Vector3.up));
                point.Slide(Vector3.zero);
                Assert.That(lid.localPosition.y, Is.Zero);
            }
            finally
            {
                Object.Destroy(root);
            }
        }

        /// <summary>A press toggles the fixture light.</summary>
        [Test]
        public void TogglesFixture()
        {
            GameObject obj = new GameObject(nameof(Light));
            try
            {
                Light light = obj.AddComponent<Light>();
                ItemContact point = obj.AddComponent<ItemContact>();
                GameObject flame = new GameObject("Flame");
                flame.transform.SetParent(obj.transform, false);
                point.BindLight(light, flame);
                Assert.IsTrue(point.Accepts(false));
                Assert.IsFalse(point.Accepts(true));
                point.Press();
                Assert.IsFalse(light.enabled);
                Assert.IsFalse(flame.activeSelf);
                point.ResetForSession();
                Assert.IsTrue(light.enabled);
                Assert.IsTrue(flame.activeSelf);
            }
            finally
            {
                Object.Destroy(obj);
            }
        }

        /// <summary>
        /// Reset a broken thrown prop and play its lure again.
        /// </summary>
        /// <returns>Simulation frames through two landings.</returns>
        [UnityTest]
        public IEnumerator ReplaysTheLureAfterReset()
        {
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.localScale = new Vector3(3f, .1f, 3f);
            GameObject bottle = GameObject.CreatePrimitive(
                PrimitiveType.Sphere
            );
            Vector3 initial = Vector3.up;
            bottle.transform.position = initial;
            bottle.transform.localScale = Vector3.one * .12f;
            Rigidbody body = bottle.AddComponent<Rigidbody>();
            body.collisionDetectionMode =
                CollisionDetectionMode.ContinuousDynamic;
            ItemImpactEmitter item = bottle.AddComponent<ItemImpactEmitter>();
            item.Configure(true, default);
            int landings = 0;
            void Hear(NoiseEvent noise)
            {
                if (
                    noise.Source == bottle
                    && noise.Kind == NoiseKind.ThrownItem
                )
                {
                    landings++;
                }
            }

            PhysicalItemEvents.Noise += Hear;
            try
            {
                for (int attempt = 1; attempt <= 2; attempt++)
                {
                    body.linearVelocity = Vector3.down * 4f;
                    item.MarkRelease(body.linearVelocity);
                    yield return new WaitForSeconds(.4f);
                    Assert.IsFalse(bottle.activeSelf);
                    Assert.That(landings, Is.EqualTo(attempt));
                    item.ResetForSession();
                    Assert.IsTrue(bottle.activeSelf);
                    Assert.That(body.position, Is.EqualTo(initial));
                    Assert.That(body.linearVelocity, Is.EqualTo(Vector3.zero));
                }
            }
            finally
            {
                PhysicalItemEvents.Noise -= Hear;
                Object.Destroy(bottle);
                Object.Destroy(floor);
            }
        }
    }
}
