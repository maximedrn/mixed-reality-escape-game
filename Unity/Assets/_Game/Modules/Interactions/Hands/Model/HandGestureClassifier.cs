namespace Project.Interactions
{
    using System;
    using Project.Interactions.Constants;

    /// <summary>
    /// Classifies normalized joint and movement features using K nearest
    /// neighbors.
    /// </summary>
    public static class HandGestureClassifier
    {
        /// <summary>Classifies a tracked finger configuration.</summary>
        /// <param name="features">
        /// Four normalized wrist-to-tip distances and four thumb-tip distances.
        /// </param>
        /// <param name="neighbors">
        /// The requested number of nearest examples.
        /// </param>
        /// <param name="maximumDistance">
        /// The distance beyond which the sample is rejected.
        /// </param>
        /// <param name="contactLimit">Maximum admissible pinch gap.</param>
        /// <returns>The recognized pose or an unknown pose.</returns>
        public static HandGesture ClassifyPose(
            ReadOnlySpan<float> features,
            int neighbors,
            float maximumDistance,
            float contactLimit
        )
        {
            HandGesture gesture = (HandGesture)Classify(
                features,
                HandGestureTrainingData.PoseExamples,
                neighbors,
                maximumDistance
            );

            // A KNN prediction can only select a pinch if the measured
            // contact belongs to that finger. Otherwise reject the pose.
            if (
                gesture >= HandGesture.PinchIndex
                && gesture <= HandGesture.PinchPinky
            )
            {
                int index =
                    HandGestureConstants.IndexDistance
                    + (int)gesture
                    - (int)HandGesture.PinchIndex;
                float contact = features[index];
                if (contact > contactLimit)
                {
                    return HandGesture.Unknown;
                }

                for (
                    int i = HandGestureConstants.IndexDistance;
                    i < features.Length;
                    i++
                )
                {
                    if (features[i] < contact)
                    {
                        return HandGesture.Unknown;
                    }
                }
            }

            return gesture;
        }

        /// <summary>Classifies the direction of wrist movement.</summary>
        /// <param name="features">
        /// The normalized head-relative velocity.
        /// </param>
        /// <param name="neighbors">
        /// The requested number of nearest examples.
        /// </param>
        /// <param name="maximumDistance">
        /// The distance beyond which the sample is rejected.
        /// </param>
        /// <returns>The recognized direction or an unknown movement.</returns>
        public static HandMotion ClassifyMotion(
            ReadOnlySpan<float> features,
            int neighbors,
            float maximumDistance
        ) =>
            (HandMotion)Classify(
                features,
                HandGestureTrainingData.MotionExamples,
                neighbors,
                maximumDistance
            );

        /// <summary>
        /// Finds the majority label among the closest valid training examples.
        /// </summary>
        /// <param name="features">The normalized measured features.</param>
        /// <param name="examples">The labeled training set.</param>
        /// <param name="neighbors">The configured neighbor count.</param>
        /// <param name="maximumDistance">
        /// The maximum acceptable distance.
        /// </param>
        /// <returns>
        /// The winning label, or zero when no example is close enough.
        /// </returns>
        private static int Classify(
            ReadOnlySpan<float> features,
            (int Label, float[] Features)[] examples,
            int neighbors,
            float maximumDistance
        )
        {
            if (
                features.Length != examples[0].Features.Length
                || !(maximumDistance > 0f)
                || float.IsInfinity(maximumDistance)
            )
            {
                return 0;
            }

            int count = Math.Clamp(
                neighbors,
                1,
                HandGestureConstants.MaxNeighbors
            );
            Span<int> labels = stackalloc int[count];
            Span<float> distances = stackalloc float[count];
            distances.Fill(float.PositiveInfinity);
            foreach ((int label, float[] sample) in examples)
            {
                float distance = SquaredDistance(features, sample);
                InsertNeighbor(labels, distances, label, distance);
            }

            double limit = (double)maximumDistance * maximumDistance;
            if (!(distances[0] <= limit))
            {
                return 0;
            }

            // The nearest label wins ties. Reject neighbors outside the radius.
            int winner = labels[0];
            int bestVotes = 0;
            for (int i = 0; i < count && distances[i] <= limit; i++)
            {
                int votes = CountVotes(labels, distances, labels[i], limit);
                if (votes > bestVotes)
                {
                    winner = labels[i];
                    bestVotes = votes;
                }
            }

            return winner;
        }

        /// <summary>
        /// Computes squared Euclidean distance without square roots.
        /// </summary>
        /// <param name="features">The measured feature vector.</param>
        /// <param name="sample">The labeled feature vector.</param>
        /// <returns>The squared distance.</returns>
        private static float SquaredDistance(
            ReadOnlySpan<float> features,
            float[] sample
        )
        {
            float distance = 0f;
            for (int i = 0; i < features.Length; i++)
            {
                float delta = features[i] - sample[i];
                distance += delta * delta;
            }

            return distance;
        }

        /// <summary>
        /// Inserts a sample into the sorted fixed-size nearest-neighbor list.
        /// </summary>
        /// <param name="labels">The labels of retained neighbors.</param>
        /// <param name="distances">The corresponding squared distances.</param>
        /// <param name="label">The candidate label.</param>
        /// <param name="distance">The candidate squared distance.</param>
        private static void InsertNeighbor(
            Span<int> labels,
            Span<float> distances,
            int label,
            float distance
        )
        {
            for (int i = 0; i < distances.Length; i++)
            {
                if (!(distance < distances[i]))
                {
                    continue;
                }

                for (int j = distances.Length - 1; j > i; j--)
                {
                    distances[j] = distances[j - 1];
                    labels[j] = labels[j - 1];
                }

                distances[i] = distance;
                labels[i] = label;
                return;
            }
        }

        /// <summary>
        /// Counts valid votes for one label within the rejection radius.
        /// </summary>
        /// <param name="labels">The retained neighbor labels.</param>
        /// <param name="distances">The sorted squared distances.</param>
        /// <param name="label">The label being counted.</param>
        /// <param name="limit">The maximum accepted squared distance.</param>
        /// <returns>The number of votes.</returns>
        private static int CountVotes(
            ReadOnlySpan<int> labels,
            ReadOnlySpan<float> distances,
            int label,
            double limit
        )
        {
            int votes = 0;
            for (int i = 0; i < labels.Length && distances[i] <= limit; i++)
            {
                if (labels[i] == label)
                {
                    votes++;
                }
            }

            return votes;
        }
    }
}
