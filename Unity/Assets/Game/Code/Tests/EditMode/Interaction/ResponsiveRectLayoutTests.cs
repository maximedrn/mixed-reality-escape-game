namespace Project.Tests.EditMode
{
    using NUnit.Framework;
    using Project.Interface;
    using UnityEngine;

    /// <summary>
    /// Checks the proportional layout independently of headset rendering.
    /// </summary>
    public sealed class ResponsiveRectLayoutTests
    {
        /// <summary>
        /// Verifies that child positions and sizes follow a parent's
        /// dimensions.
        /// </summary>
        [Test]
        public void ChildResizesWithParent()
        {
            GameObject parentObject = new GameObject(
                "Parent",
                typeof(RectTransform)
            );
            GameObject childObject = new GameObject(
                "Child",
                typeof(RectTransform)
            );
            try
            {
                RectTransform parent = (RectTransform)parentObject.transform;
                RectTransform child = (RectTransform)childObject.transform;
                parent.sizeDelta = new Vector2(1000f, 800f);
                child.SetParent(parent, false);

                ResponsiveRectLayout.Apply(
                    child,
                    parent.sizeDelta,
                    new Rect(200f, 100f, 300f, 80f),
                    new Vector2(.5f, .5f)
                );

                Assert.That(child.rect.width, Is.EqualTo(300f).Within(.01f));
                Assert.That(
                    ResponsiveRectLayout.PageSide(child),
                    Is.EqualTo(1)
                );
                parent.sizeDelta = new Vector2(500f, 400f);

                Assert.That(child.rect.width, Is.EqualTo(150f).Within(.01f));
                Assert.That(child.rect.height, Is.EqualTo(40f).Within(.01f));
                Assert.That(
                    child.localPosition.x,
                    Is.EqualTo(100f).Within(.01f)
                );
                Assert.That(
                    child.localPosition.y,
                    Is.EqualTo(50f).Within(.01f)
                );
            }
            finally
            {
                Object.DestroyImmediate(parentObject);
            }
        }
    }
}
