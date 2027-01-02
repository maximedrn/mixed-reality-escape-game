namespace Project.Interface
{
    using System;
    using System.Collections.Generic;
    using Project.Core.Configuration;

    /// <summary>Exposes the game's modes and their localized labels.</summary>
    public static class DifficultyOptions
    {
        private static readonly Difficulty[] _values = (Difficulty[])
            Enum.GetValues(typeof(Difficulty));

        /// <summary>Gets the shared list in game difficulty order.</summary>
        public static IReadOnlyList<Difficulty> All { get; } =
            Array.AsReadOnly(_values);

        /// <summary>Finds the position of a mode in the shared list.</summary>
        /// <param name="value">The selected mode.</param>
        /// <returns>The position, or minus one for an unknown mode.</returns>
        public static int IndexOf(Difficulty value) =>
            Array.IndexOf(_values, value);

        /// <summary>Gets the menu and result label from the game language.</summary>
        /// <param name="value">The selected mode.</param>
        /// <returns>The localized difficulty label.</returns>
        public static string Name(Difficulty value) =>
            GameConfiguration.Text(
                value switch
                {
                    Difficulty.Peaceful => TextId.Difficulty_Peaceful_Name,
                    Difficulty.Easy => TextId.Difficulty_Easy_Name,
                    Difficulty.Hard => TextId.Difficulty_Hard_Name,
                    Difficulty.Hardcore => TextId.Difficulty_Hardcore_Name,
                    _ => TextId.Difficulty_Normal_Name,
                }
            );
    }
}
