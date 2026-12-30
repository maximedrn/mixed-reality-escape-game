namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the ruleset_monsters relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableRulesetMonsters)]
    public sealed class RulesetMonsterRow : VersionedRow
    {
        /// <summary>Gets or sets the ruleset id.</summary>
        [Column(DatabaseIdentifiers.ColumnRulesetId)]
        public string RulesetId { get; set; }

        /// <summary>Gets or sets the id.</summary>
        [Column(DatabaseIdentifiers.ColumnId)]
        public string Id { get; set; }

        /// <summary>Gets or sets the monster id.</summary>
        [Column(DatabaseIdentifiers.ColumnMonsterId)]
        public string MonsterId { get; set; }

        /// <summary>Gets or sets the difficulty id.</summary>
        [Column(DatabaseIdentifiers.ColumnDifficultyId)]
        public string DifficultyId { get; set; }

        /// <summary>Gets or sets the room id.</summary>
        [Column(DatabaseIdentifiers.ColumnRoomId)]
        public string RoomId { get; set; }

        /// <summary>Gets or sets the spawn anchor id.</summary>
        [Column(DatabaseIdentifiers.ColumnSpawnAnchorId)]
        public string SpawnAnchorId { get; set; }
    }
}
