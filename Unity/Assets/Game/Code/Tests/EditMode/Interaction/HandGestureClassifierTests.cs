namespace Project.Tests.EditMode
{
    using NUnit.Framework;
    using Project.Interactions;

    /// <summary>
    /// Exercises the embedded KNN with representative normalized hand samples.
    /// </summary>
    public sealed class HandGestureClassifierTests
    {
        /// <summary>
        /// Checks measured dataset examples for all gesture classes.
        /// The scarce middle-finger example comes from the training set.
        /// </summary>
        /// <param name="expected">The expected class.</param>
        /// <param name="features">The normalized joint measurements.</param>
        [TestCase(
            HandGesture.OpenHand,
            new[]
            {
                0.90072f,
                0.94909f,
                0.89948f,
                0.78253f,
                0.94093f,
                1f,
                1f,
                1f,
            }
        )]
        [TestCase(
            HandGesture.ClosedHand,
            new[]
            {
                0.44983f,
                0.37768f,
                0.32323f,
                0.30201f,
                0.51278f,
                0.53217f,
                0.62639f,
                0.71987f,
            }
        )]
        [TestCase(
            HandGesture.Point,
            new[]
            {
                1f,
                0.80566f,
                0.56829f,
                0.50909f,
                0.99736f,
                0.36990f,
                0.53695f,
                0.64332f,
            }
        )]
        [TestCase(
            HandGesture.PinchIndex,
            new[]
            {
                0.66913f,
                0.63650f,
                0.60086f,
                0.58231f,
                0.14550f,
                0.29134f,
                0.39192f,
                0.50242f,
            }
        )]
        [TestCase(
            HandGesture.PinchMiddle,
            new[]
            {
                0.78625f,
                0.66318f,
                0.49806f,
                0.41982f,
                0.42890f,
                0.28001f,
                0.49693f,
                0.68635f,
            }
        )]
        [TestCase(
            HandGesture.PinchRing,
            new[]
            {
                0.91845f,
                0.95315f,
                0.56050f,
                0.79864f,
                1f,
                1f,
                0.12895f,
                0.84501f,
            }
        )]
        [TestCase(
            HandGesture.PinchPinky,
            new[]
            {
                0.92024f,
                0.95720f,
                0.89885f,
                0.57365f,
                1f,
                1f,
                0.87121f,
                0.15072f,
            }
        )]
        public void RecognizesPose(HandGesture expected, float[] features)
        {
            Assert.That(
                HandGestureClassifier.ClassifyPose(features, 3, .45f, .4f),
                Is.EqualTo(expected)
            );
        }

        /// <summary>Classify an unambiguous webcam pinch.</summary>
        [Test]
        public void RecognizesWebcamIndexPinch()
        {
            float[] features =
            {
                .66761f,
                1f,
                1f,
                .99667f,
                .15341f,
                1f,
                1f,
                1f,
            };
            Assert.That(
                HandGestureClassifier.ClassifyWebcamPose(
                    features,
                    3,
                    .30f,
                    .4f
                ),
                Is.EqualTo(HandGesture.PinchIndex)
            );
            features[5] = .17341f;
            Assert.That(
                HandGestureClassifier.ClassifyWebcamPose(
                    features,
                    3,
                    .30f,
                    .4f
                ),
                Is.EqualTo(HandGesture.Unknown)
            );
        }

        /// <summary>
        /// Checks the classification of head-relative movement directions.
        /// </summary>
        /// <param name="expected">The expected motion class.</param>
        /// <param name="features">The normalized velocity.</param>
        [TestCase(HandMotion.Left, new[] { -1f, 0f, 0f })]
        [TestCase(HandMotion.Right, new[] { 1f, 0f, 0f })]
        [TestCase(HandMotion.Up, new[] { 0f, 1f, 0f })]
        [TestCase(HandMotion.Down, new[] { 0f, -1f, 0f })]
        [TestCase(HandMotion.Forward, new[] { 0f, 0f, 1f })]
        [TestCase(HandMotion.Backward, new[] { 0f, 0f, -1f })]
        public void RecognizesMotion(HandMotion expected, float[] features)
        {
            Assert.That(
                HandGestureClassifier.ClassifyMotion(features, 3, .85f),
                Is.EqualTo(expected)
            );
        }

        /// <summary>
        /// Ensures malformed and out-of-distribution samples do not produce
        /// gestures.
        /// </summary>
        [Test]
        public void RejectsUnknownSamples()
        {
            Assert.That(
                HandGestureClassifier.ClassifyPose(new float[8], 3, .1f, .4f),
                Is.EqualTo(HandGesture.Unknown)
            );
            Assert.That(
                HandGestureClassifier.ClassifyPose(
                    new[] { float.NaN },
                    3,
                    1f,
                    .4f
                ),
                Is.EqualTo(HandGesture.Unknown)
            );
        }
    }
}
