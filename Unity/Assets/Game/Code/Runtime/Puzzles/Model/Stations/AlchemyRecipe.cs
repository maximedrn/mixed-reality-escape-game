namespace Project.Puzzles
{
    using System.Linq;
    using Random = System.Random;

    /// <summary>An ordered recipe selected anew each session.</summary>
    public sealed class AlchemyRecipe
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="AlchemyRecipe"/> class.
        /// </summary>
        /// <param name="random">
        /// The random state for the current escape.
        /// </param>
        public AlchemyRecipe(Random random)
        {
            this.Ingredients = Enumerable
                .Range(0, AlchemyPalette.Count)
                .OrderBy(_ => random.Next())
                .Take(AlchemyPalette.RecipeLength)
                .ToArray();
        }

        /// <summary>Gets ingredients in pouring order.</summary>
        public int[] Ingredients { get; }
    }
}
