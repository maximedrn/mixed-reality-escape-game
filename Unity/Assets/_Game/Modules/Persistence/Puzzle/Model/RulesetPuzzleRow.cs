namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the ruleset_puzzles relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableRulesetPuzzles)]
    public sealed class RulesetPuzzleRow : VersionedRow
    {
        /// <summary>Gets or sets the ruleset id.</summary>
        [Column(DatabaseIdentifiers.ColumnRulesetId)]
        public string RulesetId { get; set; }

        /// <summary>Gets or sets the scenario id.</summary>
        [Column(DatabaseIdentifiers.ColumnScenarioId)]
        public string ScenarioId { get; set; }

        /// <summary>Gets or sets the puzzle id.</summary>
        [Column(DatabaseIdentifiers.ColumnPuzzleId)]
        public string PuzzleId { get; set; }

        /// <summary>Gets or sets the variant id.</summary>
        [Column(DatabaseIdentifiers.ColumnVariantId)]
        public string VariantId { get; set; }

        /// <summary>Gets or sets the display order.</summary>
        [Column(DatabaseIdentifiers.ColumnDisplayOrder)]
        public long DisplayOrder { get; set; }

        /// <summary>Gets or sets the required for exit.</summary>
        [Column(DatabaseIdentifiers.ColumnRequiredForExit)]
        public long RequiredForExit { get; set; }
    }
}
