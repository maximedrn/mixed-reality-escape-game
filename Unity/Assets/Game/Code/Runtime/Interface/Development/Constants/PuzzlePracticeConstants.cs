namespace Project.Interface.Constants
{
    using Project.Core.Configuration;

    /// <summary>Layout of the editor-only puzzle guide.</summary>
    internal static class PuzzlePracticeConstants
    {
        /// <summary>Padding from the game view edge.</summary>
        internal const float GuideInset = 12f;

        /// <summary>Maximum width of the readable guide.</summary>
        internal const float GuideWidth = 340f;

        /// <summary>Maximum height of the readable guide.</summary>
        internal const float GuideHeight = 440f;

        /// <summary>
        /// Names in the same order as the five authored vials.
        /// </summary>
        internal static readonly TextId[] PracticePigments =
        {
            TextId.Escape_Carmine,
            TextId.Escape_Amber,
            TextId.Escape_Emerald,
            TextId.Escape_Cobalt,
            TextId.Escape_Violet,
        };
    }
}
