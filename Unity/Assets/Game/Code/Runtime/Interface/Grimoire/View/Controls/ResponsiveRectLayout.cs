namespace Project.Interface
{
    using Project.Core.Constants;
    using UnityEngine;

    /// <summary>
    /// Converts a reference layout into proportional RectTransform anchors.
    /// </summary>
    public static class ResponsiveRectLayout
    {
        /// <summary>
        /// Places a child proportionally within a parent's reference
        /// dimensions.
        /// </summary>
        /// <param name="child">The child rectangle, already parented.</param>
        /// <param name="referenceSize">
        /// The parent size used to define the original layout.
        /// </param>
        /// <param name="layout">
        /// The reference rectangle, with X and Y denoting the center.
        /// </param>
        /// <param name="pivot">
        /// The child pivot within its own rectangle.
        /// </param>
        public static void Apply(
            RectTransform child,
            Vector2 referenceSize,
            Rect layout,
            Vector2 pivot
        )
        {
            // Fixed design units are converted once to fractions of the parent.
            // Zero offsets allow both the position and size to follow resizing.
            Vector2 size = new Vector2(
                layout.width / referenceSize.x,
                layout.height / referenceSize.y
            );
            Vector2 center = new Vector2(
                UnitConstants.Half + (layout.x / referenceSize.x),
                UnitConstants.Half + (layout.y / referenceSize.y)
            );
            child.pivot = pivot;
            child.anchorMin = center - (size * UnitConstants.Half);
            child.anchorMax = center + (size * UnitConstants.Half);
            child.offsetMin = Vector2.zero;
            child.offsetMax = Vector2.zero;
        }

        /// <summary>
        /// Gets the normalized center of a child within its parent rectangle.
        /// </summary>
        /// <param name="child">The child using proportional anchors.</param>
        /// <returns>The proportional center of the child.</returns>
        public static Vector2 Center(RectTransform child) =>
            (child.anchorMin + child.anchorMax) * UnitConstants.Half;

        /// <summary>
        /// Determines which half of the grimoire contains the child.
        /// </summary>
        /// <param name="child">The page control.</param>
        /// <returns>
        /// Negative for the left side and positive for the right side.
        /// </returns>
        public static int PageSide(RectTransform child) =>
            (int)Mathf.Sign(Center(child).x - UnitConstants.Half);
    }
}
