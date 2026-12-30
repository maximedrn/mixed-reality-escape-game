namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the puzzle_code_conditions relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TablePuzzleCodeConditions)]
    public sealed class PuzzleCodeConditionRow : VersionedRow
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

        /// <summary>Gets or sets the condition number.</summary>
        [Column(DatabaseIdentifiers.ColumnConditionNumber)]
        public long ConditionNumber { get; set; }

        /// <summary>Gets or sets the kind.</summary>
        [Column(DatabaseIdentifiers.ColumnKind)]
        public string Kind { get; set; }

        /// <summary>Gets or sets the keypad placement id.</summary>
        [Column(DatabaseIdentifiers.ColumnKeypadPlacementId)]
        public string KeypadPlacementId { get; set; }

        /// <summary>Gets or sets the expected code.</summary>
        [Column(DatabaseIdentifiers.ColumnExpectedCode)]
        public string ExpectedCode { get; set; }
    }
}
