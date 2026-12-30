namespace Project.Interactions
{
    using System;

    /// <summary>Checks thumb-index contact against competing fingers.</summary>
    public static class IndexPinchContact
    {
        /// <summary>
        /// Applies enter or retain thresholds to squared distances.
        /// </summary>
        /// <param name="distance">Squared thumb-to-index distance.</param>
        /// <param name="others">Squared gaps to the remaining pads.</param>
        /// <param name="gap">Largest accepted thumb-index distance.</param>
        /// <param name="margin">
        /// Required distinction from the other digits.
        /// </param>
        /// <returns>Whether the index owns the pinch.</returns>
        public static bool IsClosed(
            float distance,
            ReadOnlySpan<float> others,
            float gap,
            float margin
        )
        {
            if (!(distance <= gap * gap))
            {
                return false;
            }

            if (margin <= 0f)
            {
                return true;
            }

            float boundary = MathF.Sqrt(distance) + margin;
            foreach (float other in others)
            {
                if (other < boundary * boundary)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
