namespace Project.Interface.Constants
{
    using Project.Core.Configuration;

    /// <summary>Layout of the puzzle practice fixtures and guide.</summary>
    internal static class PuzzlePracticeConstants
    {
        /// <summary>Padding from the game view edge.</summary>
        internal const float GuideInset = 12f;

        /// <summary>Maximum width of the readable guide.</summary>
        internal const float GuideWidth = 340f;

        /// <summary>Maximum height of the readable guide.</summary>
        internal const float GuideHeight = 440f;

        /// <summary>Preview eye height until the floor pose is available.</summary>
        internal const float PreviewEyeHeight = 1.65f;

        /// <summary>Lower bound of a usable floor-relative head pose.</summary>
        internal const float MinTrackedEyeHeight = .65f;

        /// <summary>Upper bound of a usable floor-relative head pose.</summary>
        internal const float MaxTrackedEyeHeight = 2.45f;

        /// <summary>Distance below eye level for a workbench.</summary>
        internal const float BenchDrop = .60f;

        /// <summary>Distance below eye level for the chain hook.</summary>
        internal const float HookDrop = .48f;

        /// <summary>Minimum workbench height for seated play.</summary>
        internal const float MinBenchHeight = .58f;

        /// <summary>Maximum workbench height above the floor.</summary>
        internal const float MaxBenchHeight = 1.30f;

        /// <summary>Minimum hook height allowing weight travel.</summary>
        internal const float MinHookHeight = .65f;

        /// <summary>Maximum starting height for the hook.</summary>
        internal const float MaxHookHeight = 1.42f;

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
