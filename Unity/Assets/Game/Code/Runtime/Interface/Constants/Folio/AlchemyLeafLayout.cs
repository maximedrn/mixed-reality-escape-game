namespace Project.Interface.Constants
{
    /// <summary>
    /// Relative layout for three painted recipe illustrations.
    /// </summary>
    internal static class AlchemyLeafLayout
    {
        /// <summary>
        /// Number of columns in the spot illustration artwork.
        /// </summary>
        internal const int AtlasColumns = 4;

        /// <summary>Number of rows in the spot illustration artwork.</summary>
        internal const int AtlasRows = 2;

        /// <summary>Text size of the handwritten recipe heading.</summary>
        internal const int HeadingSize = 69;

        /// <summary>Text size of the handwritten quantity.</summary>
        internal const int DoseSize = 70;

        /// <summary>Horizontal page fraction of the vial engraving.</summary>
        internal const float DrawingX = .13f;

        /// <summary>Horizontal page fraction of the dose entry.</summary>
        internal const float DoseX = .307f;

        /// <summary>Relative width of the recipe drawing.</summary>
        internal const float DrawingSize = .112f;

        /// <summary>Relative height of the recipe drawing.</summary>
        internal const float DrawingHeight = .139f;

        /// <summary>Relative width of the dose entry.</summary>
        internal const float DoseWidth = .16f;

        /// <summary>Height of the top ingredient on the right leaf.</summary>
        internal const float First = .155f;

        /// <summary>Distance between two lines of the recipe.</summary>
        internal const float Step = .146f;

        /// <summary>Title above the three vial drawings.</summary>
        internal static readonly (float, float, float, float) Heading = (
            .225f,
            .30f,
            .35f,
            .124f
        );

        /// <summary>
        /// Gets the cropped image for one color of ingredient.
        /// </summary>
        /// <param name="pigment">
        /// Index shared with the physical bottle set.
        /// </param>
        /// <returns>
        /// Texture coordinates of the correct illustrated vial.
        /// </returns>
        internal static (float X, float Y, float W, float H) Cell(int pigment)
        {
            float w = 1f / AtlasColumns;
            float h = 1f / AtlasRows;
            int column = pigment % AtlasColumns;
            int row = pigment / AtlasColumns;
            return (column * w, 1f - ((row + 1) * h), w, h);
        }
    }
}
