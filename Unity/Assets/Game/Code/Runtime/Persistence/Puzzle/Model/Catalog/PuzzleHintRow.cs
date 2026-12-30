namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the puzzle_hints relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TablePuzzleHints)]
    public sealed class PuzzleHintRow : VersionedRow
    {
        /// <summary>Gets or sets the scenario id.</summary>
        [Column(DatabaseIdentifiers.ColumnScenarioId)]
        public string ScenarioId { get; set; }

        /// <summary>Gets or sets the variant id.</summary>
        [Column(DatabaseIdentifiers.ColumnVariantId)]
        public string VariantId { get; set; }

        /// <summary>Gets or sets the step number.</summary>
        [Column(DatabaseIdentifiers.ColumnStepNumber)]
        public long StepNumber { get; set; }

        /// <summary>Gets or sets the hint number.</summary>
        [Column(DatabaseIdentifiers.ColumnHintNumber)]
        public long HintNumber { get; set; }

        /// <summary>Gets or sets the message.</summary>
        [Column(DatabaseIdentifiers.ColumnMessage)]
        public string Message { get; set; }

        /// <summary>Gets or sets the available after ms.</summary>
        [Column(DatabaseIdentifiers.ColumnAvailableAfterMs)]
        public long AvailableAfterMs { get; set; }
    }
}
