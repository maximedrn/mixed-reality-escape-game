namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>
    /// Maps a row from the puzzle_assembly_conditions relation.
    /// </summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TablePuzzleAssemblyConditions)]
    public sealed class PuzzleAssemblyConditionRow : VersionedRow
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

        /// <summary>Gets or sets the first placement id.</summary>
        [Column(DatabaseIdentifiers.ColumnFirstPlacementId)]
        public string FirstPlacementId { get; set; }

        /// <summary>Gets or sets the second placement id.</summary>
        [Column(DatabaseIdentifiers.ColumnSecondPlacementId)]
        public string SecondPlacementId { get; set; }

        /// <summary>Gets or sets the position tolerance m.</summary>
        [Column(DatabaseIdentifiers.ColumnPositionToleranceM)]
        public double PositionToleranceM { get; set; }

        /// <summary>Gets or sets the rotation tolerance deg.</summary>
        [Column(DatabaseIdentifiers.ColumnRotationToleranceDeg)]
        public double RotationToleranceDeg { get; set; }
    }
}
