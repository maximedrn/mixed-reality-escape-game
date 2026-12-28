namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the session_puzzle_stats relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableSessionPuzzleStats)]
    public sealed class SessionPuzzleStatsRow : RulesetStatisticRow
    {
        /// <summary>Gets or sets the puzzle id.</summary>
        [Column(DatabaseIdentifiers.ColumnPuzzleId)]
        public string PuzzleId { get; set; }

        /// <summary>Gets or sets the attempt count.</summary>
        [Column(DatabaseIdentifiers.ColumnAttemptCount)]
        public long AttemptCount { get; set; }

        /// <summary>Gets or sets the hints used.</summary>
        [Column(DatabaseIdentifiers.ColumnHintsUsed)]
        public long HintsUsed { get; set; }

        /// <summary>Gets or sets the available at elapsed ms.</summary>
        [Column(DatabaseIdentifiers.ColumnAvailableAtElapsedMs)]
        public long? AvailableAtElapsedMs { get; set; }

        /// <summary>Gets or sets the solved at elapsed ms.</summary>
        [Column(DatabaseIdentifiers.ColumnSolvedAtElapsedMs)]
        public long? SolvedAtElapsedMs { get; set; }
    }
}
