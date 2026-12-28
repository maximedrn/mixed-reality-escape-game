namespace Project.Interactions
{
    /// <summary>
    /// Recognized wrist movement relative to the player's head.
    /// </summary>
    public enum HandMotion
    {
        /// <summary>Tracking or classification is unavailable.</summary>
        Unknown,

        /// <summary>
        /// The wrist is moving below the configured speed threshold.
        /// </summary>
        Stationary,

        /// <summary>Movement toward the player's left.</summary>
        Left,

        /// <summary>Movement toward the player's right.</summary>
        Right,

        /// <summary>Movement upward.</summary>
        Up,

        /// <summary>Movement downward.</summary>
        Down,

        /// <summary>Movement away from the head.</summary>
        Forward,

        /// <summary>Movement toward the head.</summary>
        Backward,
    }
}
