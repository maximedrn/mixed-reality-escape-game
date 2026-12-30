namespace Project.Puzzles
{
    /// <summary>
    /// Stable order of the five physical and illustrated pigments.
    /// </summary>
    public static class AlchemyPalette
    {
        /// <summary>Number of vials on the apothecary table.</summary>
        public const int Count = 5;

        /// <summary>Distinct colors in one ordered recipe.</summary>
        public const int RecipeLength = 3;

        private static readonly (float, float, float)[] _pigments =
        {
            (.86f, .045f, .083f),
            (.97f, .49f, .031f),
            (.058f, .63f, .19f),
            (.065f, .21f, .95f),
            (.52f, .094f, .77f),
        };

        /// <summary>Looks up the dye shared by the glassware and mix.</summary>
        /// <param name="index">
        /// Index of the ingredient in the table set.
        /// </param>
        /// <returns>The dyed liquid color.</returns>
        internal static (float Red, float Green, float Blue) Pigment(
            int index
        ) => _pigments[index];
    }
}
