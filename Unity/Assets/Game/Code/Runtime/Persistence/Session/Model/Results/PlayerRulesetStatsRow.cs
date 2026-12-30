namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the player_ruleset_stats relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TablePlayerRulesetStats)]
    public sealed class PlayerRulesetStatsRow : VersionedRow
    {
        /// <summary>Gets or sets the ruleset id.</summary>
        [Column(DatabaseIdentifiers.ColumnRulesetId)]
        public string RulesetId { get; set; }

        /// <summary>Gets or sets the player id.</summary>
        [Column(DatabaseIdentifiers.ColumnPlayerId)]
        public string PlayerId { get; set; }

        /// <summary>Gets or sets the sessions played.</summary>
        [Column(DatabaseIdentifiers.ColumnSessionsPlayed)]
        public long SessionsPlayed { get; set; }

        /// <summary>Gets or sets the wins.</summary>
        [Column(DatabaseIdentifiers.ColumnWins)]
        public long Wins { get; set; }

        /// <summary>Gets or sets the losses.</summary>
        [Column(DatabaseIdentifiers.ColumnLosses)]
        public long Losses { get; set; }

        /// <summary>Gets or sets the best win duration ms.</summary>
        [Column(DatabaseIdentifiers.ColumnBestWinDurationMs)]
        public long? BestWinDurationMs { get; set; }
    }
}
