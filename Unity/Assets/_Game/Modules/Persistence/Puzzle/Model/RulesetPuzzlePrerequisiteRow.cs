namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>
    /// Maps a row from the ruleset_puzzle_prerequisites relation.
    /// </summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableRulesetPuzzlePrerequisites)]
    public sealed class RulesetPuzzlePrerequisiteRow : VersionedRow
    {
        /// <summary>Gets or sets the ruleset id.</summary>
        [Column(DatabaseIdentifiers.ColumnRulesetId)]
        public string RulesetId { get; set; }

        /// <summary>Gets or sets the puzzle id.</summary>
        [Column(DatabaseIdentifiers.ColumnPuzzleId)]
        public string PuzzleId { get; set; }

        /// <summary>Gets or sets the required puzzle id.</summary>
        [Column(DatabaseIdentifiers.ColumnRequiredPuzzleId)]
        public string RequiredPuzzleId { get; set; }
    }
}
