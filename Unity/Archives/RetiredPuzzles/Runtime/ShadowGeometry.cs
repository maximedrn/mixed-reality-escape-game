namespace Project.Puzzles
{
    /// <summary>Unit quad of a planar silhouette in winding order.</summary>
    internal static class ShadowGeometry
    {
        /// <summary>Gets coordinates of the rectangular cutout.</summary>
        internal static readonly (float X, float Y)[] Corners =
        {
            (-.5f, -.5f),
            (-.5f, .5f),
            (.5f, .5f),
            (.5f, -.5f),
        };

        /// <summary>
        /// Triangles facing the player on the projection surface.
        /// </summary>
        internal static readonly int[] Indices = { 0, 1, 2, 0, 2, 3 };
    }
}
