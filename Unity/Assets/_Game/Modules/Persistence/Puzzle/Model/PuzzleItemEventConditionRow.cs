namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>
    /// Maps a row from the puzzle_item_event_conditions relation.
    /// </summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TablePuzzleItemEventConditions)]
    public sealed class PuzzleItemEventConditionRow : VersionedRow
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

        /// <summary>Gets or sets the placement id.</summary>
        [Column(DatabaseIdentifiers.ColumnPlacementId)]
        public string PlacementId { get; set; }

        /// <summary>Gets or sets the event.</summary>
        [Column(DatabaseIdentifiers.ColumnEvent)]
        public string Event { get; set; }

        /// <summary>Gets or sets the required count.</summary>
        [Column(DatabaseIdentifiers.ColumnRequiredCount)]
        public long RequiredCount { get; set; }
    }
}
