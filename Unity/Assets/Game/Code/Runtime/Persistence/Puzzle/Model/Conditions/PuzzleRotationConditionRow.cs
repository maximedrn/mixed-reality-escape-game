namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>
    /// Maps a row from the puzzle_rotation_conditions relation.
    /// </summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TablePuzzleRotationConditions)]
    public sealed class PuzzleRotationConditionRow : VersionedRow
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

        /// <summary>Gets or sets the item id.</summary>
        [Column(DatabaseIdentifiers.ColumnItemId)]
        public string ItemId { get; set; }

        /// <summary>Gets or sets the point id.</summary>
        [Column(DatabaseIdentifiers.ColumnPointId)]
        public string PointId { get; set; }

        /// <summary>Gets or sets the target angle deg.</summary>
        [Column(DatabaseIdentifiers.ColumnTargetAngleDeg)]
        public double TargetAngleDeg { get; set; }

        /// <summary>Gets or sets the tolerance deg.</summary>
        [Column(DatabaseIdentifiers.ColumnToleranceDeg)]
        public double ToleranceDeg { get; set; }
    }
}
