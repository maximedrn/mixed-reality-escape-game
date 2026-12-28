namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the leaderboards relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableLeaderboards)]
    public sealed class LeaderboardRow : VersionedRow
    {
        /// <summary>Gets or sets the ruleset id.</summary>
        [Column(DatabaseIdentifiers.ColumnRulesetId)]
        public string RulesetId { get; set; }

        /// <summary>Gets or sets the room id.</summary>
        [Column(DatabaseIdentifiers.ColumnRoomId)]
        public string RoomId { get; set; }

        /// <summary>Gets or sets the ranked layout id.</summary>
        [Column(DatabaseIdentifiers.ColumnRankedLayoutId)]
        public string RankedLayoutId { get; set; }

        /// <summary>Gets or sets the display limit.</summary>
        [Column(DatabaseIdentifiers.ColumnDisplayLimit)]
        public long DisplayLimit { get; set; }
    }
}
