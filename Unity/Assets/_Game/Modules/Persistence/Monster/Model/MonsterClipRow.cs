namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the monster_clips relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableMonsterClips)]
    public sealed class MonsterClipRow : VersionedRow
    {
        /// <summary>Gets or sets the monster id.</summary>
        [Column(DatabaseIdentifiers.ColumnMonsterId)]
        public string MonsterId { get; set; }

        /// <summary>Gets or sets the id.</summary>
        [Column(DatabaseIdentifiers.ColumnId)]
        public string Id { get; set; }

        /// <summary>Gets or sets the clip name.</summary>
        [Column(DatabaseIdentifiers.ColumnClipName)]
        public string ClipName { get; set; }

        /// <summary>Gets or sets the clip asset id.</summary>
        [Column(DatabaseIdentifiers.ColumnClipAssetId)]
        public string ClipAssetId { get; set; }
    }
}
