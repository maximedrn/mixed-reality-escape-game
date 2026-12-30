namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the difficulties relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableDifficulties)]
    public sealed class DifficultyRow : VersionedRow
    {
        /// <summary>Gets or sets the id.</summary>
        [Column(DatabaseIdentifiers.ColumnId)]
        public string Id { get; set; }

        /// <summary>Gets or sets the label.</summary>
        [Column(DatabaseIdentifiers.ColumnLabel)]
        public string Label { get; set; }

        /// <summary>Gets or sets the display order.</summary>
        [Column(DatabaseIdentifiers.ColumnDisplayOrder)]
        public long DisplayOrder { get; set; }

        /// <summary>Gets or sets the allows monster.</summary>
        [Column(DatabaseIdentifiers.ColumnAllowsMonster)]
        public long AllowsMonster { get; set; }
    }
}
