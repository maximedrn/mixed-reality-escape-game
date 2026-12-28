namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the game_sessions relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableGameSessions)]
    public sealed class GameSessionRow : VersionedRow
    {
        /// <summary>Gets or sets the id.</summary>
        [PrimaryKey]
        [Column(DatabaseIdentifiers.ColumnId)]
        public string Id { get; set; }

        /// <summary>Gets or sets the player id.</summary>
        [Column(DatabaseIdentifiers.ColumnPlayerId)]
        public string PlayerId { get; set; }

        /// <summary>Gets or sets the ruleset id.</summary>
        [Column(DatabaseIdentifiers.ColumnRulesetId)]
        public string RulesetId { get; set; }

        /// <summary>Gets or sets the room id.</summary>
        [Column(DatabaseIdentifiers.ColumnRoomId)]
        public string RoomId { get; set; }

        /// <summary>Gets or sets the started at utc ms.</summary>
        [Column(DatabaseIdentifiers.ColumnStartedAtUtcMs)]
        public long StartedAtUtcMs { get; set; }

        /// <summary>Gets or sets the finished at utc ms.</summary>
        [Column(DatabaseIdentifiers.ColumnFinishedAtUtcMs)]
        public long FinishedAtUtcMs { get; set; }

        /// <summary>Gets or sets the duration ms.</summary>
        [Column(DatabaseIdentifiers.ColumnDurationMs)]
        public long DurationMs { get; set; }

        /// <summary>Gets or sets the outcome.</summary>
        [Column(DatabaseIdentifiers.ColumnOutcome)]
        public string Outcome { get; set; }

        /// <summary>Gets or sets the leaderboard eligible.</summary>
        [Column(DatabaseIdentifiers.ColumnLeaderboardEligible)]
        public long LeaderboardEligible { get; set; }
    }
}
