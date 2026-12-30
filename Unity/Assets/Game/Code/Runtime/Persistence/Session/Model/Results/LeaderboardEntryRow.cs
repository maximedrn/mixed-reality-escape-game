namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>
    /// Maps a read-only result from the leaderboard_entries view.
    /// </summary>
    [UnityEngine.Scripting.Preserve]
    [Table(LeaderboardEntryRowConstants.TableLeaderboardEntries)]
    public sealed class LeaderboardEntryRow
    {
        /// <summary>
        /// Gets or sets the published version used to play the session.
        /// </summary>
        [Column(LeaderboardEntryRowConstants.ColumnContentVersionId)]
        public string ContentVersionId { get; set; }

        /// <summary>Gets or sets the ruleset identifier.</summary>
        [Column(LeaderboardEntryRowConstants.ColumnRulesetId)]
        public string RulesetId { get; set; }

        /// <summary>
        /// Gets or sets the player's position on the leaderboard.
        /// </summary>
        [Column(LeaderboardEntryRowConstants.ColumnRank)]
        public long Rank { get; set; }

        /// <summary>Gets or sets the identifier of the ranked player.</summary>
        [Column(LeaderboardEntryRowConstants.ColumnPlayerId)]
        public string PlayerId { get; set; }

        /// <summary>Gets or sets the player's current display name.</summary>
        [Column(LeaderboardEntryRowConstants.ColumnDisplayName)]
        public string DisplayName { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the ranked session.
        /// </summary>
        [Column(LeaderboardEntryRowConstants.ColumnSessionId)]
        public string SessionId { get; set; }

        /// <summary>
        /// Gets or sets the winning elapsed time in milliseconds.
        /// </summary>
        [Column(LeaderboardEntryRowConstants.ColumnDurationMs)]
        public long DurationMs { get; set; }

        /// <summary>
        /// Gets or sets the completion timestamp in Unix milliseconds.
        /// </summary>
        [Column(LeaderboardEntryRowConstants.ColumnFinishedAtUtcMs)]
        public long FinishedAtUtcMs { get; set; }
    }
}
