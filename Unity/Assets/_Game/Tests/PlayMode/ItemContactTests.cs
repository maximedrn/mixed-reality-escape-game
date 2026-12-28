namespace Project.Tests.PlayMode
{
    using NUnit.Framework;
    using Project.Interactions;
    using UnityEngine;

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
                point.BindLight(light);
                Assert.IsTrue(point.Accepts(false));
                Assert.IsFalse(point.Accepts(true));
                point.Press();
                Assert.IsFalse(light.enabled);
                point.Press();
                Assert.IsTrue(light.enabled);
            }
            finally
            {
                Object.Destroy(obj);
            }
        }
    }
}
