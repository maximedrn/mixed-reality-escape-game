namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the puzzle_item_actions relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TablePuzzleItemActions)]
    public sealed class PuzzleItemActionRow : VersionedRow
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

        /// <summary>Gets or sets the action number.</summary>
        [Column(DatabaseIdentifiers.ColumnActionNumber)]
        public long ActionNumber { get; set; }

        /// <summary>Gets or sets the kind.</summary>
        [Column(DatabaseIdentifiers.ColumnKind)]
        public string Kind { get; set; }

        /// <summary>Gets or sets the placement id.</summary>
        [Column(DatabaseIdentifiers.ColumnPlacementId)]
        public string PlacementId { get; set; }

        /// <summary>Gets or sets the operation.</summary>
        [Column(DatabaseIdentifiers.ColumnOperation)]
        public string Operation { get; set; }
    }
}
