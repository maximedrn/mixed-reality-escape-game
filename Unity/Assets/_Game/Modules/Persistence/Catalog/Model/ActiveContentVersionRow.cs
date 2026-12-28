namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the active_content_version relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableActiveContentVersion)]
    internal sealed class ActiveContentVersionRow
    {
        /// <summary>Gets or sets the slot.</summary>
        [PrimaryKey]
        [Column(DatabaseIdentifiers.ColumnSlot)]
        public long Slot { get; set; }

        /// <summary>Gets or sets the content version id.</summary>
        [Column(DatabaseIdentifiers.ColumnContentVersionId)]
        public string ContentVersionId { get; set; }
    }
}
